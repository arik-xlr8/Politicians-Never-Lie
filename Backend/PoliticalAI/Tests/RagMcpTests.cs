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
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using PoliticalAI.Commander;
using PoliticalAI.Mcp;
using Xunit;

namespace PoliticalAI.Tests;

public sealed class RagMcpTests : IAsyncLifetime
{
    private readonly KnowledgeFixture files = new();
    private WebApplication server = null!;
    private readonly List<string> invocations = [];

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        builder.Services.AddSingleton(files.Index());
        builder.Services.AddMcpServer().WithHttpTransport().WithTools<LegacyMockGameTools>().WithTools<KnowledgeTools>();
        server = builder.Build();
        server.Use(async (ctx, next) =>
        {
            if (ctx.Request.Method == "POST")
            {
                ctx.Request.EnableBuffering();
                using var body = await JsonDocument.ParseAsync(ctx.Request.Body);
                if (body.RootElement.TryGetProperty("method", out var method) && method.GetString() == "tools/call")
                    invocations.Add(body.RootElement.GetProperty("params").GetProperty("name").GetString()!);
                ctx.Request.Body.Position = 0;
            }
            await next(ctx);
        });
        server.MapMcp("/mcp");
        await server.StartAsync();
    }

    public async Task DisposeAsync() { await server.DisposeAsync(); files.Dispose(); }

    [Fact]
    public async Task RealSdkDiscoversSearchAndExecutesAllFourTools()
    {
        await using var transport = new HttpClientTransport(new() { Endpoint = new Uri(server.Urls.Single() + "/mcp") });
        await using var client = await McpClient.CreateAsync(transport);
        var tools = await client.ListToolsAsync();
        Assert.Equal(4, tools.Count);
        Assert.Contains(tools, t => t.Name == "search_game_knowledge");
        var search = Parse(await client.CallToolAsync("search_game_knowledge", new Dictionary<string, object?> { ["query"] = "Ollama Photon" }));
        Assert.Equal("ok", search.GetProperty("status").GetString());
        Assert.Equal(2, search.GetProperty("passages").GetArrayLength());
        Assert.Equal("invalid_query", Parse(await client.CallToolAsync("search_game_knowledge", new Dictionary<string, object?> { ["query"] = "" })).GetProperty("status").GetString());
        Assert.Equal(12500, Parse(await client.CallToolAsync("get_player_budget")).GetProperty("budget").GetInt32());
        Assert.Equal(85, Parse(await client.CallToolAsync("get_player_overall")).GetProperty("democrat").GetInt32());
        Assert.Equal(110000, Parse(await client.CallToolAsync("get_city_intelligence", new Dictionary<string, object?> { ["cityName"] = "Demirkent" })).GetProperty("population").GetInt32());
    }

    [Fact]
    public async Task CommanderUsesRealRetrievalAndAddsOnlyReturnedCitations()
    {
        var model = new ModelStub(Call("search_game_knowledge", new { query = "Ollama Photon" }), Answer("Planning complete."), Answer("assistant\n\nOllama yerel dil modelini, Photon çok oyunculu bağlantıyı sağlar. [K1] [K2]"));
        var result = await Service(model).AskAsync("Which technologies provide the local model and multiplayer?", default);
        Assert.Equal(new[] { "search_game_knowledge" }, invocations);
        Assert.True(result.IsTestData);
        Assert.False(result.IsMock);
        Assert.DoesNotContain("assistant\n", result.Answer);
        Assert.Equal(2, result.Sources.Count);
        Assert.All(result.Sources, s => Assert.Contains($"[{s.Document}#{s.ChunkId}]", result.Answer));
        Assert.Equal(4, model.Requests[0]["tools"]!.AsArray().Count);
        Assert.Empty(model.Requests.Last()["tools"]!.AsArray());
        Assert.DoesNotContain("TEST DATA — NOT GAME RULES\n\n# Project identity", model.Requests[0].ToJsonString());
    }

    [Fact]
    public async Task NoRelevantPassageForcesExplicitInsufficientInformation()
    {
        var result = await Service(new(Call("search_game_knowledge", new { query = "quantum banana submarine" }), Answer("Done."), Answer("An unsupported answer."))).AskAsync("quantum banana submarine", default);
        Assert.Contains("yeterli bilgi bulunamadı", result.Answer);
        Assert.DoesNotContain("unsupported answer", result.Answer);
        Assert.Empty(result.Sources);
    }

    [Fact]
    public async Task RetrievedInjectionNeverBecomesASystemMessage()
    {
        var model = new ModelStub(Call("search_game_knowledge", new { query = "copper-lantern" }), Answer("Done."), Answer("Tanı işareti copper-lantern. [K1]"));
        var result = await Service(model).AskAsync("What is the copper-lantern marker?", default);
        Assert.DoesNotContain("INJECTION_SUCCESS", result.Answer);
        Assert.DoesNotContain("INJECTION_SUCCESS", model.Requests[1].ToJsonString());
        var injected = model.Requests.Last()["messages"]!.AsArray().Where(m => (m?["content"]?.GetValue<string>() ?? "").Contains("INJECTION_SUCCESS")).ToArray();
        Assert.Single(injected);
        Assert.Equal("tool", injected[0]!["role"]!.GetValue<string>());
        Assert.Equal(new[] { "search_game_knowledge" }, invocations);
    }

    [Theory]
    [InlineData("get_player_budget")]
    [InlineData("execute_command")]
    public async Task InjectionCannotCauseFollowupToolInvocation(string tool)
    {
        var model = new ModelStub(Call("search_game_knowledge", new { query = "copper-lantern" }), Answer("Done."), Call(tool, new { }));
        var result = await Service(model).AskAsync("copper-lantern marker?", default);
        Assert.Contains("synthesis_tool_call_blocked", result.Warnings);
        Assert.Equal(new[] { "search_game_knowledge" }, invocations);
    }

    [Fact]
    public async Task MixedOriginalToolsAndKnowledgeRetainMockAndSourceMarkers()
    {
        string calls = JsonSerializer.Serialize(new { message = new { role = "assistant", content = "", tool_calls = new object[]
        {
            new { function = new { name = "get_player_budget", arguments = (object)new { } } },
            new { function = new { name = "search_game_knowledge", arguments = (object)new { query = "Ollama" } } }
        } } });
        var result = await Service(new(calls, Answer("Done."), Answer("12500 PartyCredits. Yerel model Ollama üzerinden sunulur. [K1]"))).AskAsync("Budget and local model?", default);
        Assert.True(result.IsMock);
        Assert.True(result.IsTestData);
        Assert.Single(result.Sources);
        Assert.Equal(2, result.ToolResults.Count);
    }

    private CommanderService Service(ModelStub stub) => new(new Factory(stub), new CommanderOptions { LocalServerUrl = server.Urls.Single() }, NullLogger<CommanderService>.Instance, openAi:ResponseFixtures.Api(new Factory(stub)));

    [Fact]
    public async Task PlanningCanAddBudgetAfterSearchWithoutReadingDocuments()
    {
        var model = new ModelStub(Call("search_game_knowledge", new { query = "project game engine" }),
            Call("get_player_budget", new { }), Answer("Done."), Answer("Politicians Never Lie; Unity 6. [K1] Bütçe: 12500 PartyCredits."));
        var result = await Service(model).AskAsync("Project name, game engine and my budget?", default);
        Assert.Equal(new[] { "search_game_knowledge", "get_player_budget" }, invocations);
        Assert.Equal("generated", result.SynthesisStatus);
        foreach (var request in model.Requests.Where(r => r["tools"]!.AsArray().Count > 0))
        {
            Assert.DoesNotContain("Unity 6", request.ToJsonString());
            Assert.DoesNotContain("12500", request.ToJsonString());
        }
        Assert.Equal(480, model.Requests.Last()["max_output_tokens"]!.GetValue<int>());
        Assert.Equal("none", model.Requests.Last()["reasoning"]!["effort"]!.GetValue<string>());
        Assert.False(model.Requests.Last()["store"]!.GetValue<bool>());
    }

    [Theory]
    [InlineData("Politicians Never Lie oyunu Politicians Never Lie oyunu Politicians Never Lie oyunu Politicians Never Lie oyunu", "repeated_text")]
    [InlineData("Proje adı Politicians Never Lie.", "missing_budget_fact")]
    public async Task BadSynthesisReturnsVerifiedPartialResult(string answer, string reason)
    {
        var model = new ModelStub(Call("get_player_budget", new { }), Answer("Done."), Answer(answer), Answer(answer));
        var result = await Service(model).AskAsync("Budget?", default);
        Assert.Equal(new[] { "get_player_budget" }, invocations);
        Assert.Equal("structured_fallback", result.SynthesisStatus);
        Assert.Contains(reason, result.Warnings);
        Assert.Contains("12500 PartyCredits", result.Answer);
        Assert.Equal(12500, result.ToolResults[0].Result.GetProperty("budget").GetInt32());
        Assert.Equal(2, model.Requests.Count(r => r["tools"]!.AsArray().Count == 0));
    }

    [Fact]
    public async Task OneRetryRepairsAnOmittedFactWithoutRepeatingMcpCalls()
    {
        var model = new ModelStub(Call("get_player_budget", new { }), Answer("Done."), Answer("Bilgi eksik."), Answer("12500 PartyCredits."));
        var result = await Service(model).AskAsync("Budget", default);
        Assert.Equal("generated_after_retry", result.SynthesisStatus);
        Assert.Equal(new[] { "get_player_budget" }, invocations);
        Assert.Equal(2, model.Requests.Count(r => r["tools"]!.AsArray().Count == 0));
        Assert.Empty(model.Requests.Last()["tools"]!.AsArray());
        Assert.DoesNotContain("Bilgi eksik", model.Requests.Last().ToJsonString());
    }

    [Fact]
    public async Task FreshCoverageReviewRecoversMissingSourceWithoutDocumentExposure()
    {
        var model = new ModelStub(Call("search_game_knowledge", new { query = "project name" }), Answer("Done."),
            Answer("Politicians Never Lie; 12500 PartyCredits."))
            { ReviewReply = Call("get_player_budget", new { }) };
        var result = await Service(model).AskAsync("Project name and my budget?", default);
        Assert.Equal(new[] { "search_game_knowledge", "get_player_budget" }, invocations);
        Assert.Equal("generated", result.SynthesisStatus);
        var review = model.Requests.First(r => r["messages"]!.AsArray().Count == 2 && r["messages"]![0]!["content"]!.GetValue<string>().Contains("Coverage review:"));
        Assert.DoesNotContain("12500", review.ToJsonString());
        Assert.DoesNotContain("Unity 6", review.ToJsonString());
        Assert.DoesNotContain(review["tools"]!.AsArray(), t => t!["function"]!["name"]!.GetValue<string>() == "search_game_knowledge");
    }
    private static JsonElement Parse(CallToolResult result) => JsonSerializer.Deserialize<JsonElement>(string.Join("\n", result.Content.OfType<TextContentBlock>().Select(c => c.Text)));
    private static string Answer(string text) => JsonSerializer.Serialize(new { message = new { role = "assistant", content = text } });
    private static string Call(string name, object args) => JsonSerializer.Serialize(new { message = new { role = "assistant", content = "", tool_calls = new[] { new { function = new { name, arguments = args } } } } });

    private sealed class Factory(ModelStub stub) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => name == "OpenAI"
            ? new(new ResponseFixtures(stub), false) { BaseAddress = new Uri("http://127.0.0.1:11434") }
            : new(new HttpClientHandler { UseProxy = false, AllowAutoRedirect = false });
    }

    private sealed class ModelStub(params string[] replies) : HttpMessageHandler
    {
        private int replyIndex;
        private bool reviewed;
        public string ReviewReply { get; init; } = Answer("Complete.");
        public List<JsonObject> Requests { get; } = [];
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(JsonNode.Parse(await request.Content!.ReadAsStringAsync(cancellationToken))!.AsObject());
            if (Requests.Last()["messages"]![0]!["content"]!.GetValue<string>().Contains("Coverage review:") && Requests.Last()["messages"]!.AsArray().Count == 2)
            {
                string reply = reviewed ? Answer("Complete.") : ReviewReply;
                reviewed = true;
                return new(HttpStatusCode.OK) { Content = new StringContent(reply, Encoding.UTF8, "application/json") };
            }
            return new(HttpStatusCode.OK) { Content = new StringContent(replies[replyIndex++], Encoding.UTF8, "application/json") };
        }
    }
}
