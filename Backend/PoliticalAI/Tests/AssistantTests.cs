using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PoliticalAI.Commander;
using PoliticalAI.Live;
using PoliticalAI.Retrieval;
using Xunit;

namespace PoliticalAI.Tests;

public sealed class AssistantTests : IAsyncLifetime
{
    WebApplication app = null!;
    HttpClient http = null!;
    readonly string session = Guid.NewGuid().ToString("N");
    SessionCredentials caps = null!;
    readonly Model model = new();
    LiveStateStore Store => app.Services.GetRequiredService<LiveStateStore>();
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    static string[] Documents
    {
        get { using var configuration=JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"appsettings.json")));
            return configuration.RootElement.GetProperty("KnowledgeRetrieval").GetProperty("Documents").EnumerateArray().Select(d=>d.GetString()!).ToArray(); }
    }
    static KnowledgeIndex Index() => new(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar), Documents, true);
    SafeSnapshot Snapshot(long revision) => new(session, revision, new(0,"İzmir",150000,new(10,20,15,25,25,5)),
        [new(1,"Çağrı",true,new(11,12,13,14,15,16)),new(2,"Şule",false,new(0,0,0,0,0,0))],
        new("WaitingForBothPlayersReady",0,0,0,1),[]);
    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder(); builder.Logging.ClearProviders();
        builder.AddLocalCommander(); builder.AddLiveMcp();
        builder.WebHost.ConfigureKestrel(k=>k.Listen(IPAddress.Loopback,0));
        builder.Services.AddSingleton(Index());
        builder.Services.AddHttpClient("CommanderOllama").ConfigurePrimaryHttpMessageHandler(()=>model);
        app=builder.Build(); app.MapLiveMcp(); app.MapLocalCommander(); await app.StartAsync();
        var url=app.Urls.Single(); app.Services.GetRequiredService<CommanderOptions>().LocalServerUrl=url;
        http=new HttpClient { BaseAddress=new Uri(url) };
        caps=Store.Open(new(session,1,2)); Store.Publish(Snapshot(1));
        http.DefaultRequestHeaders.Authorization=new("Bearer",caps.One);
    }
    public async Task DisposeAsync(){http.Dispose();await app.DisposeAsync();}
    [Theory]
    [InlineData("Overall güncelleme 80", "overall-v1.md", "0.80")]
    [InlineData("Telefon harcamaları maliyet çiğ köfte", "phone-v1.md", "300 PartyCredits")]
    [InlineData("AI timeout geçersiz tur", "timeout-v1.md", "120")]
    [InlineData("Sosyalizm socialism", "socialism-v1.md", "çalışanların katılımı")]
    public void ApprovedCorpusUsesStableCitationsAndCurrentRules(string query,string document,string expected)
    {
        var result=Index().Search(query); Assert.True(result.GameplayRulesApproved);Assert.False(result.IsTestData);
        var passage=Assert.Single(result.Passages.Where(p=>p.Document.EndsWith(document)));
        Assert.Contains(expected,passage.Text); Assert.StartsWith("chunk-",passage.ChunkId);
        Assert.Equal(JsonSerializer.Serialize(result),JsonSerializer.Serialize(Index().Search(query)));
        Assert.All(result.Passages,p=>Assert.StartsWith("Approved/",p.Document));
    }
    [Fact]
    public void ProductionIndexCannotIncludeTestDocuments()
    {
        Assert.Throws<InvalidOperationException>(()=>new KnowledgeIndex(AppContext.BaseDirectory,["Fixtures/prompt-injection.txt"],true));
        var chunks=(System.Collections.IEnumerable)typeof(KnowledgeIndex).GetField("chunks",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.GetValue(Index())!;
        var results=chunks.Cast<object>().Select(c=>(KnowledgePassage)c.GetType().GetProperty("Passage")!.GetValue(c)!).ToArray();
        Assert.Equal(16,Documents.Length);Assert.Equal(Documents.Order(),results.Select(p=>p.Document).Distinct().Order());
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"m2-kb-inventory.json"),JsonSerializer.Serialize(results,Json));
    }
    [Fact]
    public void EvidenceViewsRequireFreshSessionAndInvalidateOnChanges()
    {
        var views=app.Services.GetRequiredService<AssistantViews>();var caller=Store.Authorize(caps.One);string key=views.Open(caller);
        Store.Publish(Snapshot(2));Assert.Equal(1,views.Read(key,caller).Revision);
        Assert.Throws<LiveException>(()=>views.Read(key,Store.Authorize(caps.Two)));
        Assert.Throws<LiveException>(()=>views.Read("forged",caller));
        Store.Publish(Snapshot(3) with { Phase=new("RallySpeech",1,2,60,0) });
        Assert.Throws<LiveException>(()=>views.Read(key,caller));Assert.Throws<LiveException>(()=>views.Open(caller));
        views.Close(key);Store.Close(session);Assert.Throws<LiveException>(()=>views.Read(key,caller));
    }
    [Fact]
    public void FrozenEvidenceNeverBypassesHeartbeatTtlOrNinetySecondLease()
    {
        var clock=new Clock();var store=new LiveStateStore(clock,new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        var caps=store.Open(new(session,1,2));store.Publish(Snapshot(1));var caller=store.Authorize(caps.One);
        var views=new AssistantViews(store,clock);var key=views.Open(caller);
        clock.Now+=TimeSpan.FromSeconds(6);Assert.Throws<LiveException>(()=>views.Read(key,caller));
        store.Publish(Snapshot(2));Assert.Equal(1,views.Read(key,caller).Revision);
        clock.Now+=TimeSpan.FromSeconds(84);store.Publish(Snapshot(3));Assert.Throws<LiveException>(()=>views.Read(key,caller));
        views.Close(key);Assert.Throws<LiveException>(()=>views.Read(key,caller));
    }
    [Fact]
    public void UnestablishedPublicProfileDoesNotSendFakeZeroScoresToSynthesis()
    {
        var trace=new CommanderToolResult("get_public_overall_profiles",JsonSerializer.SerializeToElement(new {}),
            JsonSerializer.SerializeToElement(new ProfilesResult(session,1,Snapshot(1).Players),Json));
        var facts=CommanderSynthesis.GameFacts(trace);
        Assert.Null(facts["players"]![1]!["overall"]);Assert.Null(facts["sessionId"]);Assert.Null(facts["revision"]);
    }
    [Fact]
    public async Task PhaseChangeCannotReturnStaleAdvice()
    {
        model.Block=true;using var abort=new CancellationTokenSource();
        var pending=http.PostAsJsonAsync("/api/commander/ask",new {question="rules"},abort.Token);
        await model.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Store.Publish(Snapshot(2) with {Phase=new("CityReadyCountdown",0,0,3,1)});
        Assert.Equal(HttpStatusCode.Conflict,(await pending.WaitAsync(TimeSpan.FromSeconds(3))).StatusCode);
        using var next=new CancellationTokenSource();using var lease=app.Services.GetRequiredService<AssistantAdmission>().Begin(next);
    }
    [Fact]
    public async Task AbortedGatewayHttpCancelsInferenceAndReleasesAdmission()
    {
        model.Block=true;using var abort=new CancellationTokenSource();
        var pending=http.PostAsJsonAsync("/api/commander/ask",new {question="rules"},abort.Token);
        await model.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));abort.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async()=>await pending);
        await model.Cancelled.Task.WaitAsync(TimeSpan.FromSeconds(3));
    }
    [Fact]
    public async Task AuthorizedRuntimeUsesRealMcpAndActualEvidenceForSynthesis()
    {
        var response=await http.PostAsJsonAsync("/api/commander/ask",new {question="Şehir ve iki Overall profiline göre hangi kurallar yararlı?"});
        Assert.Equal(HttpStatusCode.OK,response.StatusCode);
        var result=(await response.Content.ReadFromJsonAsync<CommanderResponse>())!;
        Assert.Equal(3,result.ToolsUsed.Count);Assert.False(result.IsMock);Assert.False(result.IsTestData);
        Assert.NotEmpty(result.Sources);Assert.Equal(1,result.EvidenceRevision);
        Assert.All(result.ToolResults,t=>Assert.True(t.DurationMilliseconds>=0&&t.StartedAt.Year>=2026));
        string synthesis=model.Bodies.Last();Assert.Contains("150000",synthesis);Assert.Contains("0.80",synthesis);Assert.DoesNotContain(caps.One,synthesis);
        Assert.DoesNotContain("847193",synthesis);Assert.DoesNotContain("privatePurchase",synthesis);
    }
    [Fact]
    public async Task ForgedDirectAndUnsupportedPhaseRequestsFailClosed()
    {
        using var unauthorized=new HttpClient {BaseAddress=http.BaseAddress};
        Assert.Equal(HttpStatusCode.Unauthorized,(await unauthorized.PostAsJsonAsync("/api/commander/ask",new {question="hi"})).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await http.PostAsJsonAsync("/api/commander/ask",new {question="hi",playerId=2})).StatusCode);
        Store.Publish(Snapshot(2) with {Phase=new("RallySpeech",1,2,60,0)});
        Assert.Equal(HttpStatusCode.Conflict,(await http.PostAsJsonAsync("/api/commander/ask",new {question="hi"})).StatusCode);
        Assert.Empty(model.Bodies);
    }
    [Fact]
    public async Task CriticalScoringCancelsOptionalRequestWithoutWaitingAndRejectsDuplicates()
    {
        model.Block=true;
        var pending=http.PostAsJsonAsync("/api/commander/ask",new {question="rules"});
        await model.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(HttpStatusCode.TooManyRequests,(await http.PostAsJsonAsync("/api/commander/ask",new {question="duplicate"})).StatusCode);
        var gate=app.Services.GetRequiredService<AssistantAdmission>();
        using(var priority=gate.Critical())
        {
            Assert.Equal(HttpStatusCode.Conflict,(await pending.WaitAsync(TimeSpan.FromSeconds(3))).StatusCode);
            using var attempt=new CancellationTokenSource();Assert.Throws<CommanderException>(()=>gate.Begin(attempt));
        }
        using var next=new CancellationTokenSource();using var admitted=gate.Begin(next);
        Assert.Equal(120,PoliticalAI.Speech.SpeechEvaluator.CriticalTimeoutSeconds);
    }
    [Fact]
    public async Task DisconnectCancelsModelAndReleasesAdmission()
    {
        model.Block=true;var pending=http.PostAsJsonAsync("/api/commander/ask",new {question="rules"});
        await model.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));Store.Close(session);
        Assert.Equal(HttpStatusCode.Conflict,(await pending.WaitAsync(TimeSpan.FromSeconds(3))).StatusCode);
        using var next=new CancellationTokenSource();using var lease=app.Services.GetRequiredService<AssistantAdmission>().Begin(next);
    }
    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task PhonePlanIsBoundToAuthenticatedPlayerAndActualRetrievedEvidence(bool client)
    {
        model.PlanMode=true;
        Store.Publish(Snapshot(2) with {Phase=new("ElectionCounting",0,0,30,1)});
        http.DefaultRequestHeaders.Authorization=new("Bearer",client?caps.Two:caps.One);
        var response=await http.PostAsJsonAsync("/api/commander/propose-phone",new {question="Ucuz telefon seçeneği öner"});
        Assert.Equal(HttpStatusCode.OK,response.StatusCode);
        var json=await response.Content.ReadFromJsonAsync<JsonElement>();
        var plan=json.GetProperty("plan").Deserialize<BoundPhonePlan>(Json)!;
        Assert.Equal(client?2:1,plan.Actor);Assert.Equal(session,plan.SessionId);Assert.Equal(2,plan.Revision);Assert.Equal(0,plan.City);
        Assert.Equal("PhoneSpending",plan.Phase);Assert.True(Guid.TryParseExact(plan.ProposalId,"N",out _));
        Assert.InRange((plan.ExpiresAt-DateTimeOffset.UtcNow).TotalSeconds,35,46);
        Assert.Equal(0,PhonePlanContract.Parse(json.GetProperty("plan").GetProperty("draft").GetRawText(),[PhonePlanTests.Source]).Actions[0].Parameters.Option);
        Assert.Contains("phone-v1.md",model.Bodies.Last());Assert.DoesNotContain(caps.One,string.Join("",model.Bodies));
        Assert.DoesNotContain("847193",string.Join("",model.Bodies));Assert.DoesNotContain("futureVotes",string.Join("",model.Bodies));
    }
    [Theory] [InlineData("unknown")] [InlineData("range")]
    public async Task InvalidPlansNeverReachActionableResponse(string issue)
    {
        model.PlanMode=true;model.InvalidPlan=issue;
        Store.Publish(Snapshot(2) with {Phase=new("ElectionCounting",0,0,30,1)});
        var response=await http.PostAsJsonAsync("/api/commander/propose-phone",new {question="Telefon öner"});
        Assert.Equal((HttpStatusCode)422,response.StatusCode);Assert.DoesNotContain("proposalId",await response.Content.ReadAsStringAsync());
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"m3-http-invalid-"+issue+".json"),await response.Content.ReadAsStringAsync());
    }
    [Fact] public async Task PlanPhaseExpiryIdentityAndCriticalPriorityFailClosed()
    {
        model.PlanMode=true;
        Assert.Equal(HttpStatusCode.Conflict,(await http.PostAsJsonAsync("/api/commander/propose-phone",new{question="phone"})).StatusCode);
        Store.Publish(Snapshot(2) with {Phase=new("ElectionCounting",0,0,4,1)});
        Assert.Equal(HttpStatusCode.Conflict,(await http.PostAsJsonAsync("/api/commander/propose-phone",new{question="phone"})).StatusCode);
        Store.Publish(Snapshot(3) with {Phase=new("ElectionCounting",0,0,30,1)});
        Assert.Equal(HttpStatusCode.BadRequest,(await http.PostAsJsonAsync("/api/commander/propose-phone",new{question="phone",actor=2})).StatusCode);
        using(var priority=app.Services.GetRequiredService<AssistantAdmission>().Critical())
            Assert.Equal(HttpStatusCode.TooManyRequests,(await http.PostAsJsonAsync("/api/commander/propose-phone",new{question="phone"})).StatusCode);
        using var anonymous=new HttpClient{BaseAddress=http.BaseAddress};
        Assert.Equal(HttpStatusCode.Unauthorized,(await anonymous.PostAsJsonAsync("/api/commander/propose-phone",new{question="phone"})).StatusCode);
        Assert.Empty(model.Bodies);
    }
    [Theory] [InlineData(false)] [InlineData(true)]
    public async Task PlanInferenceCancelsOnTransitionOrDisconnect(bool disconnect)
    {
        model.PlanMode=true;model.Block=true;
        Store.Publish(Snapshot(2) with{Phase=new("ElectionCounting",0,0,30,1)});
        var pending=http.PostAsJsonAsync("/api/commander/propose-phone",new{question="phone"});
        await model.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        if(disconnect)Store.Close(session);else Store.Publish(Snapshot(3) with{Phase=new("PhoneSpending",0,0,15,1)});
        Assert.Equal(HttpStatusCode.Conflict,(await pending.WaitAsync(TimeSpan.FromSeconds(3))).StatusCode);
    }
    sealed class Model : HttpMessageHandler
    {
        public bool Block, PlanMode; public string? InvalidPlan; public List<string> Bodies=[]; public TaskCompletionSource Started=new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Cancelled=new(TaskCreationOptions.RunContinuationsAsynchronously);
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
        {
            Bodies.Add(await request.Content!.ReadAsStringAsync(ct));Started.TrySetResult();
            if(Block) { using var registration=ct.Register(()=>Cancelled.TrySetResult()); await Task.Delay(Timeout.Infinite,ct); }
            using var body=JsonDocument.Parse(Bodies.Last());
            if(PlanMode&&body.RootElement.TryGetProperty("format",out _))
            {
                string plan=PhonePlanTests.Valid;
                if(InvalidPlan=="unknown")plan=plan.Replace("phone_purchase","grant_votes");
                if(InvalidPlan=="range")plan=plan.Replace("\"option\":0","\"option\":-1");
                return new(HttpStatusCode.OK){Content=JsonContent.Create(new{message=new{role="assistant",content=plan},done_reason="stop"})};
            }
            object message=Bodies.Count==1 ? new {role="assistant",content="",tool_calls=new[]{
                new {function=new {name="get_current_city_public",arguments=(object)new {}}},
                new {function=new {name="get_public_overall_profiles",arguments=(object)new {}}},
                new {function=new {name="search_game_knowledge",arguments=(object)new {query=PlanMode?"Telefon harcamaları çiğ köfte":"Overall güncelleme"}}}}} :
                new {role="assistant",content="Durum: İzmir nüfusu 150000. Öneri: Overall güncelleme ve siyasi tutarlılık kurallarını dikkate alın. [K1]"};
            return new(HttpStatusCode.OK){Content=JsonContent.Create(new {message,done_reason="stop"})};
        }
    }
    sealed class Clock : TimeProvider { public DateTimeOffset Now=DateTimeOffset.UtcNow; public override DateTimeOffset GetUtcNow()=>Now; }
}
