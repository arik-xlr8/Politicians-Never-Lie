using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using PoliticalAI.OpenAI;
using Xunit;

namespace PoliticalAI.Tests;

public sealed class DynamicProviderTests
{
    private sealed class CaptureHandler(Func<HttpRequestMessage, string, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }
        public string? LastBody { get; private set; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            LastBody = request.Content == null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return responder(request, LastBody ?? "");
        }
    }

    private sealed class SingleClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    [Fact]
    public void ConfigureRuntimeSwitchesProviderModelsAndIncrementsVersion()
    {
        using var http = new HttpClient(new CaptureHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)));
        var api = new OpenAiResponses(new SingleClientFactory(http), new OpenAiOptions(), () => null);
        Assert.Equal("openai", api.Provider);
        Assert.Equal("gpt-6.1-terra", api.ActiveSpeechModel);
        Assert.Equal("gpt-6-luna", api.ActiveAdvisorModel);

        api.ConfigureRuntime("gemini", "AIzaSyTestFakeKeyForUnitTest12345");
        Assert.Equal("gemini", api.Provider);
        Assert.True(api.Configured);
        Assert.Equal("gemini-3.5-flash-lite", api.ActiveSpeechModel);
        Assert.Equal("gemini-3.5-flash-lite", api.ActiveAdvisorModel);
        Assert.Equal(1, api.ConfigurationVersion);

        api.ConfigureRuntime("openai", "sk-test-fake-openai-key-1234567890");
        Assert.Equal("openai", api.Provider);
        Assert.Equal("gpt-6.1-terra", api.ActiveSpeechModel);
        Assert.Equal("gpt-6-luna", api.ActiveAdvisorModel);
        Assert.Equal(2, api.ConfigurationVersion);
    }

    [Fact]
    public async Task GeminiStructuredOutputAndToolCallsTranslateCleanly()
    {
        var handler = new CaptureHandler((req, _) =>
        {
            Assert.Contains("generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash-lite:generateContent", req.RequestUri!.ToString());
            Assert.True(req.Headers.TryGetValues("x-goog-api-key", out var vals));
            Assert.Equal("AIzaSyTestFakeKeyForUnitTest12345", vals.Single());
            var json = """
            {
              "candidates": [{
                "content": {
                  "role": "model",
                  "parts": [
                    { "text": "{\"ready\":true}" },
                    { "functionCall": { "name": "get_current_city_public", "args": {} } }
                  ]
                }
              }],
              "usageMetadata": { "promptTokenCount": 12, "candidatesTokenCount": 8 }
            }
            """;
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        });
        using var http = new HttpClient(handler);
        var api = new OpenAiResponses(new SingleClientFactory(http), new OpenAiOptions(), () => null);
        api.ConfigureRuntime("gemini", "AIzaSyTestFakeKeyForUnitTest12345");

        var schema = new { type = "object", properties = new { ready = new { type = "boolean" } }, required = new[] { "ready" }, additionalProperties = false };
        var tools = new object[] { new { type = "function", name = "get_current_city_public", description = "City info", parameters = new { type = "object", properties = new { }, additionalProperties = false } } };
        var res = await api.Send(api.ActiveAdvisorModel, new object[] { new { role = "system", content = "Sys" }, new { role = "user", content = "Hi" } }, 128, default, schema, "readiness", tools);

        Assert.Equal("{\"ready\":true}", res.Text);
        Assert.Equal("gemini-3.5-flash-lite", res.Usage.Model);
        var fc = res.Output.First(n => n?["type"]?.GetValue<string>() == "function_call")!.AsObject();
        Assert.Equal("get_current_city_public", fc["name"]!.GetValue<string>());
        Assert.Equal("{}", fc["arguments"]!.GetValue<string>());

        using var sent = JsonDocument.Parse(handler.LastBody!);
        Assert.Equal("application/json", sent.RootElement.GetProperty("generationConfig").GetProperty("responseMimeType").GetString());
        Assert.Equal("Sys", sent.RootElement.GetProperty("systemInstruction").GetProperty("parts")[0].GetProperty("text").GetString());
    }
}
