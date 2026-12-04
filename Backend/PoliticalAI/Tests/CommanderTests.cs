using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ModelContextProtocol.Server;
using PoliticalAI.Commander;
using PoliticalAI.Mcp;
using Xunit;

namespace PoliticalAI.Tests;

// Deterministic protocol integration tests: REAL SDK client + REAL HTTP MCP server.
// Only Ollama is scripted here. The separate live script uses the real local LLM.
public sealed class CommanderTests : IAsyncLifetime
{
    private WebApplication server = null!;
    private CommanderOptions options = null!;
    private int mcpCalls;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        builder.Services.AddMcpServer().WithHttpTransport().WithTools<LegacyMockGameTools>();
        server = builder.Build();
        server.Use(async (ctx, next) =>
        {
            if (ctx.Request.Method == "POST")
            {
                ctx.Request.EnableBuffering();
                using var body = await JsonDocument.ParseAsync(ctx.Request.Body);
                if (body.RootElement.TryGetProperty("method", out var method) && method.GetString() == "tools/call")
                    Interlocked.Increment(ref mcpCalls);
                ctx.Request.Body.Position = 0;
            }
            await next(ctx);
        });
        server.MapMcp("/mcp");
        await server.StartAsync();
        options = new() { LocalServerUrl = server.Urls.Single(), RequestTimeoutSeconds = 10, ToolTimeoutSeconds = 3 };
    }

    public async Task DisposeAsync() => await server.DisposeAsync();

    [Fact]
    public async Task DiscoversAndInvokesThreeRealMcpToolsAndReturnsResultsToModel()
    {
        var model = new ScriptedModel(
            Calls(("get_player_budget", new { }), ("get_player_overall", new { }), ("get_city_intelligence", new { cityName = "Demirkent" })),
            Answer("Planning complete."),
            Answer("Bütçeniz 12500 PartyCredits; Demirkent nüfusu 110000."),
            Answer("Bütçeniz 12500 PartyCredits; Demirkent nüfusu 110000."));
        var result = await Service(model).AskAsync("My budget, Overall and Demirkent?", default);
        Assert.Equal(3, mcpCalls);
        Assert.True(result.IsMock);
        Assert.Equal(12500, result.ToolResults[0].Result.GetProperty("budget").GetInt32());
        Assert.Equal(85, result.ToolResults[1].Result.GetProperty("democrat").GetInt32());
        Assert.Equal(110000, result.ToolResults[2].Result.GetProperty("population").GetInt32());
        Assert.Equal(3, model.Requests[0]["tools"]!.AsArray().Count);
        var returned = model.Requests.Last()["messages"]!.AsArray().Where(m => m!["role"]!.GetValue<string>() == "tool").ToArray();
        Assert.Equal(3, returned.Length);
        Assert.Contains("12500", returned[0]!["content"]!.GetValue<string>());
        Assert.Equal("get_player_budget", returned[0]!["tool_name"]!.GetValue<string>());
    }

    [Fact]
    public async Task NoToolAnswerDoesNotInvokeMcp()
    {
        var result = await Service(new(Answer("Merhaba!"))).AskAsync("Merhaba", default);
        Assert.Empty(result.ToolsUsed);
        Assert.False(result.IsMock);
        Assert.Equal(0, mcpCalls);
    }

    [Fact]
    public async Task ProseToolCallsAreNotReportedAsSuccessfulInvocations()
    {
        var result = await Service(new(Answer("Call get_player_budget with {}."))).AskAsync("My budget?", default);
        Assert.Equal(0, mcpCalls);
        Assert.Empty(result.ToolResults);
        Assert.True(result.IsPartial);
        Assert.Contains("tool_calls_not_emitted", result.Warnings);
        Assert.Contains("doğrulanmış veri alınmadı", result.Answer);
    }

    [Fact]
    public async Task UnknownToolIsNeverInvoked()
    {
        var result = await Service(new(Calls(("execute_command", new { command = "whoami" })))).AskAsync("Run command", default);
        Assert.Empty(result.ToolsUsed);
        Assert.Contains("erişimim yok", result.Answer);
        Assert.Equal(0, mcpCalls);
    }

    [Fact]
    public async Task ModelCannotChooseAnUnmentionedCity()
    {
        var result = await Service(new(Calls(("get_city_intelligence", new { cityName = "invented city" })))).AskAsync("Who won the election?", default);
        Assert.Empty(result.ToolsUsed);
        Assert.Equal(0, mcpCalls);
    }

    [Theory]
    [InlineData("get_city_intelligence", "{}")]
    [InlineData("get_city_intelligence", "{\"cityName\":123}")]
    [InlineData("get_city_intelligence", "{\"cityName\":\"Demirkent; rm -rf\"}")]
    [InlineData("get_city_intelligence", "{\"cityName\":\"\"}")]
    public async Task RejectsInvalidArgumentsBeforeAnyCall(string tool, string json)
    {
        var args = JsonSerializer.Deserialize<JsonElement>(json);
        var service = Service(new(Calls(("get_player_overall", new { }), (tool, args))));
        var error = await Assert.ThrowsAsync<CommanderException>(() => service.AskAsync("Demirkent", default));
        Assert.Equal("invalid_tool_arguments", error.Code);
        Assert.Equal(0, mcpCalls); // validates the entire batch, including late invalid calls
    }

    [Fact]
    public async Task RejectsModelSuppliedPlayerSelectorWithMissingInformationAnswer()
    {
        var result = await Service(new(Calls(("get_player_budget", new { playerId = "player_2" })))).AskAsync("Opponent budget", default);
        Assert.Equal(0, mcpCalls);
        Assert.Empty(result.ToolsUsed);
        Assert.Contains("gizli verilerine erişim yok", result.Answer);
    }

    [Fact]
    public async Task RejectsOversizedBatchWithoutExecutingAnyCalls()
    {
        var model = new ScriptedModel(Calls(Enumerable.Range(0, 6).Select(_ => ("get_player_budget", (object)new { })).ToArray()));
        var error = await Assert.ThrowsAsync<CommanderException>(() => Service(model).AskAsync("Budget", default));
        Assert.Equal("tool_call_limit", error.Code);
        Assert.Equal(0, mcpCalls);
    }

    [Fact]
    public async Task EnforcesFiveCallsAcrossRoundsAndRemovesToolsForFinalAnswer()
    {
        var replies = Enumerable.Range(0, 5).Select(i => Calls(("get_city_intelligence", new { cityName = "City " + i }))).Concat(new[] { Answer("Veriler mevcut."), Answer("Veriler mevcut.") }).ToArray();
        var model = new ScriptedModel(replies);
        var result = await Service(model).AskAsync("City 0 City 1 City 2 City 3 City 4", default);
        Assert.Equal(5, mcpCalls);
        Assert.Equal(5, result.ToolResults.Count);
        Assert.Empty(model.Requests.Last()["tools"]!.AsArray());
    }

    [Fact]
    public async Task SixthCallDuringSynthesisIsBlockedAndVerifiedDataIsRetained()
    {
        var model = new ScriptedModel(Enumerable.Range(0, 6).Select(i => Calls(("get_city_intelligence", new { cityName = "City " + i }))).ToArray());
        var result = await Service(model).AskAsync("City 0 City 1 City 2 City 3 City 4 City 5", default);
        Assert.Contains("synthesis_tool_call_blocked", result.Warnings);
        Assert.Equal(5, mcpCalls);
    }

    [Fact]
    public async Task DuplicateCallsDoNotConsumeBudgetOrLoop()
    {
        var model = new ScriptedModel(Calls(("get_player_budget", new { })), Calls(("get_player_budget", new { })), Answer("12500 PartyCredits."));
        var result = await Service(model).AskAsync("Budget", default);
        Assert.Equal(1, mcpCalls);
        Assert.Equal("generated", result.SynthesisStatus);
    }

    [Fact]
    public async Task TimeoutIsBoundedAndReported()
    {
        options.RequestTimeoutSeconds = 1;
        var error = await Assert.ThrowsAsync<CommanderException>(() => Service(new() { Delay = true }).AskAsync("Budget", default));
        Assert.Equal("commander_timeout", error.Code);
        Assert.Equal(504, error.StatusCode);
    }

    [Fact]
    public async Task SynthesisTimeoutReturnsAlreadyVerifiedOutputs()
    {
        options.RequestTimeoutSeconds = 1;
        var model = new ScriptedModel(Calls(("get_player_budget", new { })), Answer("Done.")) { DelayFinal = true };
        var result = await Service(model).AskAsync("Budget", default);
        Assert.True(result.IsPartial);
        Assert.Contains("commander_timeout_after_tools", result.Warnings);
        Assert.Contains("12500 PartyCredits", result.Answer);
        Assert.Equal(1, mcpCalls);
    }

    [Fact]
    public async Task SynthesisConnectionFailureReturnsAlreadyVerifiedOutputs()
    {
        var model = new ScriptedModel(Calls(("get_player_budget", new { })), Answer("Done.")) { FailFinal = true };
        var result = await Service(model).AskAsync("Budget", default);
        Assert.True(result.IsPartial);
        Assert.Contains("synthesis_unavailable", result.Warnings);
        Assert.Contains("12500 PartyCredits", result.Answer);
    }

    [Fact]
    public async Task CallerCancellationIsPropagated()
    {
        using var cancel = new CancellationTokenSource(300);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Service(new() { Delay = true }).AskAsync("Budget", cancel.Token));
    }

    [Fact]
    public async Task OllamaConnectionFailureIsReported()
    {
        var error = await Assert.ThrowsAsync<CommanderException>(() => Service(new() { Fail = true }).AskAsync("Budget", default));
        Assert.Equal("dependency_unavailable", error.Code);
    }

    [Fact]
    public async Task MalformedModelReplyIsReported()
    {
        var error = await Assert.ThrowsAsync<CommanderException>(() => Service(new("{\"message\":{\"role\":\"assistant\",\"tool_calls\":42}}")).AskAsync("Budget", default));
        Assert.Equal("invalid_model_response", error.Code);
    }

    [Theory]
    [InlineData("http://0.0.0.0:5166")]
    [InlineData("http://192.168.1.4:5166")]
    [InlineData("https://example.com")]
    [InlineData("http://user:password@localhost:5166")]
    public void RejectsNonlocalConfiguration(string url) => Assert.False(CommanderOptions.IsLoopbackUrl(url));

    [Fact]
    public void RejectsUnexpectedDiscoveredSchemaConstraints()
    {
        var schema = JsonSerializer.SerializeToElement(new { type = "object", properties = new { }, required = Array.Empty<string>(), anyOf = new[] { new { } } });
        var error = Assert.Throws<CommanderException>(() => CommanderToolPolicy.Validate("get_player_budget", schema, JsonSerializer.SerializeToElement(new { })));
        Assert.Equal("unsupported_tool_schema", error.Code);
    }

    private CommanderService Service(ScriptedModel model) => new(new ClientFactory(model), options, NullLogger<CommanderService>.Instance, openAi:ResponseFixtures.Api(new ClientFactory(model)));
    private static string Answer(string content) => JsonSerializer.Serialize(new { message = new { role = "assistant", content } });
    private static string Calls(params (string Name, object Arguments)[] calls) => JsonSerializer.Serialize(new
    {
        message = new { role = "assistant", content = "", tool_calls = calls.Select(c => new { function = new { name = c.Name, arguments = c.Arguments } }) }
    });

    private sealed class ClientFactory(ScriptedModel model) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => name == "OpenAI"
            ? new(new ResponseFixtures(model), disposeHandler: false) { BaseAddress = new Uri("http://127.0.0.1:11434"), Timeout = Timeout.InfiniteTimeSpan }
            : new(new HttpClientHandler { UseProxy = false, AllowAutoRedirect = false }) { Timeout = Timeout.InfiniteTimeSpan };
    }

    private sealed class ScriptedModel(params string[] replies) : HttpMessageHandler
    {
        private int replyIndex;
        public List<JsonObject> Requests { get; } = [];
        public bool Delay { get; init; }
        public bool Fail { get; init; }
        public bool DelayFinal { get; init; }
        public bool FailFinal { get; init; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(JsonNode.Parse(await request.Content!.ReadAsStringAsync(cancellationToken))!.AsObject());
            if (Requests.Last()["messages"]![0]!["content"]!.GetValue<string>().Contains("Coverage review:"))
                return new(HttpStatusCode.OK) { Content = new StringContent(Answer("Complete."), Encoding.UTF8, "application/json") };
            if (Delay) await Task.Delay(Timeout.Infinite, cancellationToken);
            if (Fail) throw new HttpRequestException("Fixture connection failure");
            bool final = Requests.Last()["tools"]!.AsArray().Count == 0;
            if (DelayFinal && final) await Task.Delay(Timeout.Infinite, cancellationToken);
            if (FailFinal && final) throw new HttpRequestException("Fixture synthesis failure");
            return new(HttpStatusCode.OK) { Content = new StringContent(replies[replyIndex++], Encoding.UTF8, "application/json") };
        }
    }
}
