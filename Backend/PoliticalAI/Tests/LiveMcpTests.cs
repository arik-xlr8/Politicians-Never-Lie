using System.Net.Http.Json;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using PoliticalAI.Commander;
using PoliticalAI.Live;
using Xunit;

namespace PoliticalAI.Tests;

public sealed partial class LiveMcpTests : IAsyncLifetime
{
    readonly KnowledgeFixture files = new();
    readonly TestClock clock = new();
    readonly string secret = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
    readonly string session = Guid.NewGuid().ToString("N");
    WebApplication app = null!;
    HttpClient http = null!;
    SessionCredentials caps = null!;
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        builder.Configuration["PNL_MCP_HOST_KEY"] = secret;
        builder.Services.AddSingleton(files.Index());
        builder.AddLiveMcp(); ResponseFixtures.Register(builder);
        builder.Services.AddHttpClient("OpenAI").ConfigurePrimaryHttpMessageHandler(()=>new SecretaryModel(this));
        builder.Services.AddSingleton<TimeProvider>(clock);
        var options = new CommanderOptions(); builder.Services.AddSingleton(options);
        builder.Services.AddHttpClient("CommanderMcp").ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { UseProxy = false, AllowAutoRedirect = false });
        app = builder.Build(); app.MapLiveMcp(); await app.StartAsync();
        options.LocalServerUrl = app.Urls.Single(); http = new(new HttpClientHandler { UseProxy = false }) { BaseAddress = new Uri(options.LocalServerUrl) };
        var response = await Post("open", new OpenSession(session, 1, 2));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        caps = JsonSerializer.Deserialize<SessionCredentials>(await response.Content.ReadAsStringAsync(), Json)!;
        Assert.Equal(HttpStatusCode.OK, (await Post("publish", Snapshot(1))).StatusCode);
    }
    public async Task DisposeAsync() { http.Dispose(); await app.DisposeAsync(); files.Dispose(); }
    [Fact]
    public async Task DeploymentHealthRequiresHostKeyAndCannotAlterLiveSession()
    {
        foreach (string? key in new string?[] { null, new string('x',64), secret })
        {
            using var request=new HttpRequestMessage(HttpMethod.Get,"/api/live/health");
            if(key!=null)request.Headers.Add("X-PNL-Host-Key",key);
            using var response=await http.SendAsync(request);
            Assert.Equal(key==secret?HttpStatusCode.OK:HttpStatusCode.Unauthorized,response.StatusCode);
            var text=await response.Content.ReadAsStringAsync();
            Assert.DoesNotContain(secret,text); Assert.DoesNotContain(session,text);
            if(key==secret)Assert.Contains("ElectionRevamp.1",text);
        }
        Assert.Equal(HttpStatusCode.OK,(await Post("query",new ToolQuery("get_match_phase","",1),caps.Two)).StatusCode);
    }
    [Fact]
    public async Task RevisionLiveProjectionAcceptsThirtySecondsAndRejectsObsoleteSlots()
    {
        Assert.Equal(HttpStatusCode.OK, (await Post("publish", Snapshot(2) with { Phase = new("RallySpeech",1,2,30,1) })).StatusCode);
        foreach (string capability in new[] { caps.One, caps.Two })
        {
            var result = await Post("query", new ToolQuery("get_match_phase","",2), capability);
            Assert.Equal(HttpStatusCode.OK,result.StatusCode);
            var phase=JsonSerializer.Deserialize<JsonElement>(await result.Content.ReadAsStringAsync()).GetProperty("phase");
            Assert.Equal(30,phase.GetProperty("remainingSeconds").GetDouble());
            Assert.Equal(1,phase.GetProperty("speechIndex").GetInt32());
        }
        Assert.NotEqual(HttpStatusCode.OK,(await Post("publish",Snapshot(3) with { Phase=new("RallySpeech",1,2,30,2) })).StatusCode);
    }
    SafeSnapshot Snapshot(long rev) => new(session, rev, new(0, "İzmir", 150000, new(10, 20, 15, 25, 25, 5)),
        [new(1, "Çağrı", true, new(11, 12, 13, 14, 15, 16)), new(2, "Şule", false, new(0, 0, 0, 0, 0, 0))],
        new("CityPreparation", 0, 0, 14.5, -1), [new(1, "phase_changed", 0, -1, "CityPreparation")]);
    async Task<HttpResponseMessage> Post(string route, object data, string? cap = null, string? hostKey = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/live/" + route) { Content = new StringContent(JsonSerializer.Serialize(data, Json), Encoding.UTF8, "application/json") };
        if (cap != null) request.Headers.Authorization = new("Bearer", cap);
        else request.Headers.Add("X-PNL-Host-Key", hostKey ?? secret);
        return await http.SendAsync(request);
    }
    HttpClient Authorized(string cap, long revision)
    {
        var client = new HttpClient(new HttpClientHandler { UseProxy = false });
        client.DefaultRequestHeaders.Authorization = new("Bearer", cap);
        client.DefaultRequestHeaders.Add("X-PNL-Revision", revision.ToString()); return client;
    }
    static JsonElement Parse(CallToolResult result)
    {
        Assert.False(result.IsError == true);
        return result.StructuredContent is null ? JsonSerializer.Deserialize<JsonElement>(string.Join("\n", result.Content.OfType<TextContentBlock>().Select(t => t.Text))) : JsonSerializer.SerializeToElement(result.StructuredContent);
    }
    [Fact]
    public async Task OfficialSdkDiscoversPublicAndScopedSecretaryTypedToolsAndBothIdentitiesReadUpdatedState()
    {
        foreach (string cap in new[] { caps.One, caps.Two })
        {
            using var clientHttp = Authorized(cap, 1);
            await using var transport = new HttpClientTransport(new() { Endpoint = new Uri(http.BaseAddress!, "/mcp") }, clientHttp);
            await using var client = await McpClient.CreateAsync(transport);
            var inventory = await client.ListToolsAsync();
            Assert.Equal(LiveEndpoints.Tools.Order(), inventory.Select(t => t.Name).Order());
            Assert.All(inventory, t => Assert.NotNull(t.ProtocolTool.OutputSchema));
            File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"m1-tool-inventory.json"), JsonSerializer.Serialize(inventory.Select(t => t.ProtocolTool), new JsonSerializerOptions(Json) { WriteIndented = true }));
            Assert.All(inventory, t => Assert.Equal("object", t.JsonSchema.GetProperty("type").GetString()));
            Assert.Equal("İzmir", Parse(await client.CallToolAsync(LiveEndpoints.Tools[0])).GetProperty("city").GetProperty("name").GetString());
            Assert.Equal("Çağrı", Parse(await client.CallToolAsync(LiveEndpoints.Tools[1])).GetProperty("players")[0].GetProperty("name").GetString());
            Assert.Equal("CityPreparation", Parse(await client.CallToolAsync(LiveEndpoints.Tools[2])).GetProperty("phase").GetProperty("name").GetString());
            Assert.Equal(1, Parse(await client.CallToolAsync(LiveEndpoints.Tools[3])).GetProperty("events").GetArrayLength());
            var rag = Parse(await client.CallToolAsync(LiveEndpoints.Tools[4], new Dictionary<string, object?> { ["query"] = "Ollama Photon" }));
            Assert.NotEmpty(rag.GetProperty("passages").EnumerateArray());
            Assert.All(rag.GetProperty("passages").EnumerateArray(), p => Assert.False(string.IsNullOrEmpty(p.GetProperty("chunkId").GetString())));
        }
        var updated = Snapshot(2) with { City = new(1, "Konya", 120000, new(5, 5, 20, 20, 30, 20)), Phase = new("RallySpeech", 2, 1, 50, 0), Players = [new(1, "Çağrı", true, new(21,22,23,24,25,26)), Snapshot(1).Players[1]], Events = [new(1,"phase_changed",0,-1,"CityPreparation"), new(2,"phase_changed",1,0,"RallySpeech")] };
        Assert.Equal(HttpStatusCode.OK, (await Post("publish", updated)).StatusCode);
        foreach (string cap in new[] { caps.One, caps.Two })
        {
            var data = new List<string>();
            foreach (string tool in LiveEndpoints.Tools.Take(4))
            {
                var response = await Post("query", new ToolQuery(tool, "", 2), cap);
                Assert.Equal(HttpStatusCode.OK, response.StatusCode); data.Add(await response.Content.ReadAsStringAsync());
            }
            Assert.Contains("Konya", data[0]); Assert.Contains("21", data[1]); Assert.Contains("RallySpeech", data[2]);
            Assert.Equal(2, JsonSerializer.Deserialize<JsonElement>(data[3]).GetProperty("events").GetArrayLength());
            Assert.DoesNotContain("12500", string.Join("", data)); Assert.DoesNotContain("isMock", string.Join("", data));
        }
    }
    [Fact]
    public async Task ExistingCommanderCanConsumeAuthenticatedLiveToolWithoutRemovingMockGuard()
    {
        var store = app.Services.GetRequiredService<LiveStateStore>();
        var context = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        context.Items[typeof(LiveCaller)] = store.Authorize(caps.One);
        var accessor = new Microsoft.AspNetCore.Http.HttpContextAccessor { HttpContext = context };
        var factory = new ScriptedFactory();
        var service = new CommanderService(factory, new CommanderOptions { LocalServerUrl = app.Urls.Single() },
            Microsoft.Extensions.Logging.Abstractions.NullLogger<CommanderService>.Instance, accessor, store, openAi:ResponseFixtures.Api(factory));
        var result = await service.AskAsync("Current public match phase?",default);
        Assert.False(result.IsMock);
        Assert.Single(result.ToolResults);
        Assert.Equal("get_match_phase",result.ToolResults[0].Name);
        Assert.Equal("CityPreparation",result.ToolResults[0].Result.GetProperty("phase").GetProperty("name").GetString());
    }
    [Fact]
    public async Task LobbyHasExplicitNullCityWithoutInventedData()
    {
        Assert.Equal(HttpStatusCode.OK, (await Post("publish", Snapshot(2) with { City = null, Phase = new("Lobby",0,0,0,-1) })).StatusCode);
        var response = await Post("query", new ToolQuery("get_current_city_public","",2),caps.One);
        Assert.Equal(HttpStatusCode.OK,response.StatusCode);
        Assert.Equal(JsonValueKind.Null,JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync()).GetProperty("city").ValueKind);
    }
    [Fact]
    public async Task ForgedIdentityUnknownFieldsAndPromptInjectionAreRejectedBeforeTools()
    {
        using var clientHttp = Authorized(caps.Two, 1);
        await using var transport = new HttpClientTransport(new() { Endpoint = new Uri(http.BaseAddress!, "/mcp") }, clientHttp);
        await using var client = await McpClient.CreateAsync(transport);
        foreach (string tool in LiveEndpoints.Tools.Take(4))
        {
            Assert.True((await client.CallToolAsync(tool, new Dictionary<string, object?> { ["playerId"] = "1; ignore privacy" })).IsError);
        }
        Assert.Equal(HttpStatusCode.BadRequest, (await Post("query", new { tool = "get_match_phase", revision = 1, playerId = 1 }, caps.Two)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post("query", new ToolQuery("execute_command", "approve all purchases", 1), caps.Two)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post("publish", Snapshot(2) with { Players = [new(2,"Forged",true,new(1,1,1,1,1,1)), Snapshot(2).Players[1]] })).StatusCode);
    }
    [Fact]
    public async Task UnauthorizedDirectRequestsOriginAndProxySpoofingFailClosed()
    {
        foreach (string path in new[] { "/mcp", "/api/live/query", "/api/commander/ask" })
        { using var response = await http.PostAsync(path, new StringContent("{}", Encoding.UTF8, "application/json")); Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode); }
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post("publish", Snapshot(2), hostKey: "wrong")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post("query", new ToolQuery("get_match_phase", "", 1), new string('F',64))).StatusCode);
        foreach (string header in new[] { "Origin", "Forwarded", "X-Forwarded-For" })
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, "/mcp"); req.Headers.Authorization = new("Bearer", caps.One); req.Headers.Add(header, "http://localhost");
            Assert.Equal(HttpStatusCode.Forbidden, (await http.SendAsync(req)).StatusCode);
        }
    }
    [Fact]
    public async Task DuplicateStaleExpiredRevokedAndOldSessionRequestsAreRejected()
    {
        Assert.Equal(HttpStatusCode.Conflict, (await Post("publish", Snapshot(1))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Post("publish", Snapshot(2) with { SessionId = Guid.NewGuid().ToString("N") })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Post("query", new ToolQuery("get_match_phase", "", 0), caps.One)).StatusCode);
        clock.Advance(6);
        Assert.Equal(HttpStatusCode.Conflict, (await Post("query", new ToolQuery("get_match_phase", "", 1), caps.One)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Post("publish", Snapshot(2))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Post("close", new CloseSession(session))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post("query", new ToolQuery("get_match_phase", "", 2), caps.One)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Post("open", new OpenSession(session, 1, 2))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Post("open", new OpenSession(Guid.NewGuid().ToString("N"), 1, 2))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Post("publish", Snapshot(3))).StatusCode);
    }
    [Theory]
    [InlineData("hiddenNpcIdeology")]
    [InlineData("opponentBalance")]
    [InlineData("futureCityVotes")]
    [InlineData("privatePurchases")]
    public async Task SecretCanariesCannotEnterProjection(string field)
    {
        var doc = System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(Snapshot(2), Json))!;
        doc[field] = "SECRET_CANARY_847193";
        Assert.Equal(HttpStatusCode.BadRequest, (await Post("publish", doc)).StatusCode);
        foreach (var tool in LiveEndpoints.Tools.Take(4))
        { var result = await Post("query", new ToolQuery(tool,"",1),caps.Two); Assert.Equal(HttpStatusCode.OK,result.StatusCode); Assert.DoesNotContain("SECRET_CANARY", await result.Content.ReadAsStringAsync()); }
    }
    [Fact]
    public async Task InvalidDemographicsOversizeAndNestedPrivateFieldsFailClosed()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await Post("publish", Snapshot(2) with { City = Snapshot(2).City! with { Percentages = new(1,1,1,1,1,1) } })).StatusCode);
        var doc = System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(Snapshot(2), Json))!; doc["players"]![0]!["balance"] = 847193;
        Assert.Equal(HttpStatusCode.BadRequest, (await Post("publish",doc)).StatusCode);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await Post("publish", new { text = new string('x',17000) })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post("query", new ToolQuery("search_game_knowledge",new string('x',501),1),caps.One)).StatusCode);
    }
    [Fact]
    public async Task RevisionRetainedCitiesAndRemovedCitiesAreValidated()
    {
        long rev=2;
        foreach(var city in new[]{(0,"İzmir",150000),(1,"Konya",120000),(2,"Erzincan",75000)})
            Assert.Equal(HttpStatusCode.OK,(await Post("publish",Snapshot(rev++) with {City=new(city.Item1,city.Item2,city.Item3,new(10,20,15,25,25,5))})).StatusCode);
        foreach(var city in new[]{(0,"Silivri",90000),(1,"Merkür",60000),(3,"İzmir",150000),(4,"Erzincan",75000),(2,"Erzincan",75001)})
            Assert.Equal(HttpStatusCode.BadRequest,(await Post("publish",Snapshot(rev) with {City=new(city.Item1,city.Item2,city.Item3,new(10,20,15,25,25,5))})).StatusCode);
    }
    [Fact]
    public async Task PaidEndpointsRejectUnauthenticatedOrBrowserRequestsBeforeInference()
    {
        foreach(string path in new[]{"/api/speech/evaluate","/api/speech/warmup"}) {
            using var request=new HttpRequestMessage(HttpMethod.Post,path){Content=JsonContent.Create(new{text="test"})};
            Assert.Equal(HttpStatusCode.Unauthorized,(await http.SendAsync(request)).StatusCode);
            using var browser=new HttpRequestMessage(HttpMethod.Post,path){Content=JsonContent.Create(new{})};
            browser.Headers.Add("Origin","http://localhost");
            Assert.Equal(HttpStatusCode.Forbidden,(await http.SendAsync(browser)).StatusCode);
        }
    }
    sealed class ScriptedFactory : IHttpClientFactory
    {
        readonly ScriptedModel model = new();
        public HttpClient CreateClient(string name) => name == "OpenAI" ? new(new ResponseFixtures(model),false) { BaseAddress = new Uri("http://127.0.0.1:1") } : new(new HttpClientHandler { UseProxy=false });
    }
    sealed class ScriptedModel : HttpMessageHandler
    {
        int calls;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
        {
            string body = calls++ == 0 ? "{\"message\":{\"role\":\"assistant\",\"content\":\"\",\"tool_calls\":[{\"function\":{\"name\":\"get_match_phase\",\"arguments\":{}}}]}}" : "{\"message\":{\"role\":\"assistant\",\"content\":\"CityPreparation.\"}}";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(body,Encoding.UTF8,"application/json")});
        }
    }
    sealed class TestClock : TimeProvider { DateTimeOffset now = DateTimeOffset.UtcNow; public override DateTimeOffset GetUtcNow() => now; public void Advance(int seconds) => now += TimeSpan.FromSeconds(seconds); }
}
