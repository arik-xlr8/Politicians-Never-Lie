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
        builder.Configuration["PNL_MCP_HOST_KEY"] = new string('h',64);
        builder.AddLocalCommander(); builder.AddLiveMcp(); ResponseFixtures.Register(builder);
        builder.WebHost.ConfigureKestrel(k=>k.Listen(IPAddress.Loopback,0));
        builder.Services.AddSingleton(Index());
        builder.Services.AddHttpClient("OpenAI").ConfigurePrimaryHttpMessageHandler(()=>new ResponseFixtures(model));
        app=builder.Build(); app.MapLiveMcp(); app.MapLocalCommander(); await app.StartAsync();
        var url=app.Urls.Single(); app.Services.GetRequiredService<CommanderOptions>().LocalServerUrl=url;
        http=new HttpClient { BaseAddress=new Uri(url) };
        caps=Store.Open(new(session,1,2)); Store.Publish(Snapshot(1));
        http.DefaultRequestHeaders.Authorization=new("Bearer",caps.One);
    }
    public async Task DisposeAsync(){http.Dispose();await app.DisposeAsync();}
    [Theory]
    [InlineData("Overall eşit ağırlıklı ortalama", "overall-v1.md", "aritmetik ortalama")]
    [InlineData("Telefon harcamaları maliyet çiğ köfte", "phone-v1.md", "$150")]
    [InlineData("AI timeout geçersiz tur", "timeout-v1.md", "120")]
    [InlineData("Sosyalizm socialism", "socialism-v1.md", "çalışanların katılımı")]
    public void ApprovedCorpusUsesStableCitationsAndCurrentRules(string query,string document,string expected)
    {
        var result=Index().Search(query); Assert.True(result.GameplayRulesApproved);Assert.False(result.IsTestData);
        var passage=result.Passages.First(p=>p.Document.EndsWith(document)&&p.Text.Contains(expected));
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
        string synthesis=model.Bodies.Last();Assert.Contains("150000",synthesis);Assert.Contains("aritmetik ortalama",synthesis);Assert.DoesNotContain(caps.One,synthesis);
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
        Assert.InRange((plan.ExpiresAt-DateTimeOffset.UtcNow).TotalSeconds,45,56);
        Assert.Equal(0,PhonePlanContract.Parse(json.GetProperty("plan").GetProperty("draft").GetRawText(),[PhoneEvidence]).Actions[0].Parameters.Option);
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
    [Theory]
    [InlineData("CityPreparation")] [InlineData("RoleTransition")] [InlineData("RallyComplete")]
    public async Task Phase4CurrentReadyGatesAllowAdvice(string phase)
    {
        Store.Publish(Snapshot(2) with { Phase = new(phase,0,0,0,0) });
        var response = await http.PostAsJsonAsync("/api/commander/ask",new { question="Şehir, Overall ve güncelleme kuralına göre öneri?" });
        Assert.Equal(HttpStatusCode.OK,response.StatusCode);
        Assert.False((await response.Content.ReadFromJsonAsync<CommanderResponse>())!.IsPartial);
    }
    [Fact]
    public async Task Phase4FeedbackIsHostBoundStrictAndUsesAuthenticatedSelfEvenOnRepair()
    {
        Store.Publish(Snapshot(2) with { Phase=new("RoleTransition",0,0,0,1) });
        var feedback = new AdvisorFeedback(0,1,"Counterpropagandist",62,60,70,40,80,50,"Kaynak gösterilmemiş; somut bir gerekçe ekle.");
        var request = new CommanderRequest("Son değerlendirmemden ne öğrenebilirim?",2,feedback);
        Assert.Equal(HttpStatusCode.Unauthorized,(await http.PostAsJsonAsync("/api/commander/ask",request)).StatusCode);
        http.DefaultRequestHeaders.Add("X-PNL-Host-Key",new string('h',64));
        Assert.Equal(HttpStatusCode.Conflict,(await http.PostAsJsonAsync("/api/commander/ask",request with {ExpectedRevision=1})).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await http.PostAsJsonAsync("/api/commander/ask",request with {Feedback=feedback with {CityIndex=2}})).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await http.PostAsJsonAsync("/api/commander/ask",new {question="test",feedback=new {playerId=1}})).StatusCode);
        Assert.Empty(model.Bodies);
        http.DefaultRequestHeaders.Authorization=new("Bearer",caps.Two);
        model.Repair=true;
        var response=await http.PostAsJsonAsync("/api/commander/ask",request);
        Assert.Equal(HttpStatusCode.OK,response.StatusCode);
        var result=(await response.Content.ReadFromJsonAsync<CommanderResponse>())!;
        Assert.False(result.IsPartial); Assert.Equal("generated_after_retry",result.SynthesisStatus);
        var bodies=model.Bodies.Select(b=>JsonDocument.Parse(b).RootElement.GetProperty("messages").EnumerateArray()
            .Where(m=>m.TryGetProperty("content",out var c)&&c.ValueKind==JsonValueKind.String).Select(m=>m.GetProperty("content").GetString()!).ToArray()).ToArray();
        foreach(var message in bodies.TakeLast(2))
        {
            Assert.Contains("Authenticated asking player networkId: 2",message[0]);
            string data=Assert.Single(message.Where(m=>m.StartsWith("Authenticated current context")));
            using var context=JsonDocument.Parse(data[(data.IndexOf(": ")+2)..]);
            var self=context.RootElement.GetProperty("self");
            Assert.Equal("Şule",self.GetProperty("name").GetString()); Assert.Equal(JsonValueKind.Null,self.GetProperty("overall").ValueKind);
            Assert.Equal(62,context.RootElement.GetProperty("ownLatestFinalFeedback").GetProperty("quality").GetInt32());
            Assert.DoesNotContain("transcript",data); Assert.DoesNotContain("847193",data);
        }
    }
    [Theory] [InlineData("city")] [InlineData("overall")] [InlineData("ready-phase")]
    public async Task Phase4InflightContextChangesAbortImmediately(string change)
    {
        Store.Publish(Snapshot(2) with { Phase=new("CityPreparation",0,0,0,0) });
        model.Block=true;var pending=http.PostAsJsonAsync("/api/commander/ask",new{question="Öneri?"});
        await model.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var next=Snapshot(3) with {Phase=new("CityPreparation",0,0,0,0)};
        if(change=="city")next=next with {City=new(1,"Konya",120000,new(20,10,20,10,30,10))};
        if(change=="overall")next=next with {Players=[next.Players[0] with {Overall=new(99,12,13,14,15,16)},next.Players[1]]};
        if(change=="ready-phase")next=next with {Phase=new("RoleTransition",0,0,0,0)};
        Store.Publish(next);
        Assert.Equal(HttpStatusCode.Conflict,(await pending.WaitAsync(TimeSpan.FromSeconds(3))).StatusCode);
        await model.Cancelled.Task.WaitAsync(TimeSpan.FromSeconds(3));
    }
    [Fact]
    public void Phase4EvidenceNumbersLengthAndFeedbackValidation()
    {
        var snapshot=Snapshot(1) with {Phase=new("RoleTransition",0,0,0,1)};
        var caller=Store.Authorize(caps.One);var context=AdvisorContext.Create(snapshot,caller,null);
        Assert.Null(CommanderSynthesis.Check("Overall geçerli sahne puanlarının eşit ağırlıklı ortalamasıdır. Uzmanlaşma avantajı en fazla 3 yüzde puandır.","stop",[],context.Facts));
        Assert.Equal("unsupported_number",CommanderSynthesis.Check("Kazanç 847193 olur. Kesin kazanırsın.","stop",[],context.Facts));
        var fractional=AdvisorContext.Create(snapshot with {Players=[snapshot.Players[0] with {Overall=new(65.4000015258789,12,13,14,15,16)},snapshot.Players[1]]},caller,null);
        Assert.Contains("65.4",fractional.Facts);
        Assert.Null(CommanderSynthesis.Check("Overall komünist 65,4 puan. Tutarlı kalın.","stop",[],fractional.Facts));
        Assert.Equal("unsupported_number",CommanderSynthesis.Check("Overall 65,5 puan. Tutarlı kalın.","stop",[],fractional.Facts));
        Assert.Null(AdvisorContext.CheckLength("Bir gerekçe seç. Somut vaadini açıkla. Kısa bitir."));
        Assert.Equal("advisor_length",AdvisorContext.CheckLength("Tek cümle."));
        Assert.Throws<LiveException>(()=>AdvisorContext.Create(snapshot,caller,new(0,1,"Speaker",101,50,50,50,50,50,"test")));
        Assert.Throws<LiveException>(()=>AdvisorContext.Create(snapshot with {Phase=new("CityPreparation",0,0,0,1)},caller,new(0,1,"Speaker",50,50,50,50,50,50,"test")));
    }
    [Fact]
    public void Phase4ANewRulesAreTheOnlyActiveOverallGuidance()
    {
        Assert.Contains("arithmetic mean",AdvisorContext.Guidance);
        Assert.Contains("Invalid/empty",AdvisorContext.Guidance);
        Assert.Contains("3 percentage points",AdvisorContext.Guidance);
        Assert.Contains("Both bonuses are netted symmetrically once",AdvisorContext.Guidance);
        Assert.DoesNotContain("80% previous",AdvisorContext.Guidance);
        Assert.DoesNotContain("20% new",AdvisorContext.Guidance);
        string overall=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Approved","overall-v1.md"));
        string election=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Approved","election-v1.md"));
        Assert.Contains("aritmetik ortalama",overall);Assert.Contains("Counterpropaganda",overall);
        Assert.DoesNotContain("0.80",overall);Assert.DoesNotContain("0.20",overall);
        Assert.Contains("3 × C × S² × A²",election);Assert.Contains("rakipten",election);
        Assert.Contains("Gizli oylar/aktarım asistan bağlamına açılmaz",election);
    }
    static string PhoneEvidence { get {var p=Index().Search("Telefon harcamaları çiğ köfte").Passages.First(p=>p.Document=="Approved/phone-v1.md");return p.Document+"#"+p.ChunkId;} }
    sealed class Model : HttpMessageHandler
    {
        public bool Block, PlanMode, Repair; public string? InvalidPlan; public List<string> Bodies=[]; public TaskCompletionSource Started=new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Cancelled=new(TaskCreationOptions.RunContinuationsAsynchronously);
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
        {
            Bodies.Add(await request.Content!.ReadAsStringAsync(ct));Started.TrySetResult();
            if(Block) { using var registration=ct.Register(()=>Cancelled.TrySetResult()); await Task.Delay(Timeout.Infinite,ct); }
            using var body=JsonDocument.Parse(Bodies.Last());
            if(PlanMode&&body.RootElement.TryGetProperty("format",out _))
            {
                string plan=PhonePlanTests.Valid.Replace(PhonePlanTests.Source,PhoneEvidence);
                if(InvalidPlan=="unknown")plan=plan.Replace("phone_purchase","grant_votes");
                if(InvalidPlan=="range")plan=plan.Replace("\"option\":0","\"option\":-1");
                return new(HttpStatusCode.OK){Content=JsonContent.Create(new{message=new{role="assistant",content=plan},done_reason="stop"})};
            }
            object message=Bodies.Count==1 ? new {role="assistant",content="",tool_calls=new[]{
                new {function=new {name="get_current_city_public",arguments=(object)new {}}},
                new {function=new {name="get_public_overall_profiles",arguments=(object)new {}}},
                new {function=new {name="search_game_knowledge",arguments=(object)new {query=PlanMode?"Telefon harcamaları çiğ köfte":"Overall güncelleme"}}}}} :
                new {role="assistant",content=Repair&&Bodies.Count==3?"İzmir 999999. Yanlış bilgi.":"Durum: İzmir nüfusu 150000. Öneri: Overall güncelleme ve siyasi tutarlılık kurallarını dikkate alın. [K1]"};
            return new(HttpStatusCode.OK){Content=JsonContent.Create(new {message,done_reason="stop"})};
        }
    }
    sealed class Clock : TimeProvider { public DateTimeOffset Now=DateTimeOffset.UtcNow; public override DateTimeOffset GetUtcNow()=>Now; }
}
