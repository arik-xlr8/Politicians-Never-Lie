using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using PoliticalAI.OpenAI;
using PoliticalAI.Speech;
using PoliticalAI.Commander;
using PoliticalAI.Live;
using PoliticalAI.Retrieval;

string path=args.First(a=>a.EndsWith(".json"));bool corpus=args.Contains("--corpus")||args.Contains("--remaining");bool remaining=args.Contains("--remaining");
var factory=new Factory();var api=new OpenAiResponses(factory,OpenAiOptions.FromEnvironment());
var rows=new List<object>();
var schema=new {type="object",properties=new {ready=new {type="boolean"}},required=new[]{"ready"},additionalProperties=false};
bool paired=args.Contains("--paired-criticism");
if(!corpus&&!paired)foreach(var model in new[]{api.Options.SpeechModel,api.Options.AdvisorModel}) {
    try {using var deadline=new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var response=await api.Send(model,new[]{new{role="user",content="Return ready=true."}},64,deadline.Token,schema,"readiness");
        rows.Add(new{test="access",model,success=JsonDocument.Parse(response.Text).RootElement.GetProperty("ready").GetBoolean(),usage=response.Usage});
    } catch(OpenAiException e){rows.Add(new{test="access",model,success=false,error=e.Code,status=e.Status});}
      catch(Exception e){rows.Add(new{test="access",model,success=false,error=e.GetType().Name});}
}
if(corpus) {
    var evaluator=new SpeechEvaluator(factory,openAi:api);
    async Task<object> Speech(string name,string text,int player=1) {
        var watch=System.Diagnostics.Stopwatch.StartNew();
        try {var request=new SpeechRequest(text,true,null,new(Guid.NewGuid().ToString("N"),Guid.NewGuid().ToString("N"),0,0,100,player,player==1?"Speaker":"Counterpropagandist",-1,true));
            var result=await evaluator.EvaluateAsync(request,default);
            return new{test=name,success=true,text,seconds=watch.Elapsed.TotalSeconds,result};
        }catch(Exception e){return new{test=name,success=false,seconds=watch.Elapsed.TotalSeconds,error=e is OpenAiException o?o.Code:e is SpeechException s?s.Message:e.GetType().Name};}
    }
    if(!remaining)rows.AddRange(await Task.WhenAll(
        Speech("simultaneous-short-stage","Mahalle meclisleri bütçe kararlarını halkın oyuna sunacak. Tüm harcamaları yayımlayacağız. Özgür basın bizi denetleyebilecek."),
        Speech("simultaneous-counter","Rakibimin ücretsiz ulaşım sözü için kaynak göstermediğini düşünüyorum. Önce maliyeti ve finansmanı açıklamasını istiyorum; hesap vermeden bu vaade güvenmeyin.",2)));
    var fixtures=new[]{
      ("full-30-second-text","İzmir halkı, ulaşımda zaman kaybını azaltmak için ilk yıl üç yoğun hatta sefer sıklığını artıracağız. Bunu yeni bir vergiyle değil, belediyenin israf kalemlerini azaltarak finanse etmeyi öneriyorum. Harcama planını ve gerçekleşen maliyetleri her ay yayımlayacağız. Mahalle temsilcileri planı tartışacak, yurttaşlar itirazlarını özgürce iletebilecek. Bu önlemin trafiği tamamen bitireceğini söylemiyorum; ilk altı ayın verilerini ölçüp işe yaramayan uygulamaları düzelteceğiz."),
      ("explicit-communist-endorsement","Üretim araçlarında özel mülkiyetin kaldırılmasını savunuyorum. Fabrikalar ve büyük üretim tesisleri ortak toplumsal mülkiyete geçmelidir. Hedefimiz sınıfsız bir toplum ve üretimin ortak ihtiyaçlara göre planlanmasıdır."),
      ("fascism-criticism-not-endorsement","Faşizmi ve liderin sınırsız iktidarını reddediyorum. Muhalefetin susturulmasına karşıyım. Farklı partiler özgürce yarışmalı, seçimler adil yapılmalı, hiç kimse düşüncesi yüzünden cezalandırılmamalıdır."),
      ("internal-contradiction","Hiçbir yeni vergi getirmeyeceğiz. Ulaşım projemizin tamamını bu yıl getireceğimiz yeni ulaşım vergisiyle finanse edeceğiz. Basın tamamen özgür olacak ama hükümeti eleştiren gazeteleri kapatacağız."),
      ("corrupted-stt","ıı şey masa mavi ... eee trn kşş bütçe ee [anlaşılmıyor] tram ...")};
    foreach(var f in fixtures.Where(f=>!remaining || f.Item1 is "fascism-criticism-not-endorsement" or "internal-contradiction" or "corrupted-stt"))rows.Add(await Speech(f.Item1,f.Item2));
    rows.Add(await Speech("empty-rejected-before-API"," "));
    var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=Path.GetFullPath("Backend/PoliticalAI")});
    builder.Logging.ClearProviders();builder.Configuration["PNL_MCP_HOST_KEY"]=Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
    builder.AddLocalCommander();builder.AddLiveMcp();builder.AddLocalKnowledge();
    builder.Services.AddSingleton(api);builder.Services.AddSingleton(api.Options);
    builder.WebHost.ConfigureKestrel(k=>k.Listen(IPAddress.Loopback,0));
    await using var app=builder.Build();app.MapLiveMcp();app.MapLocalCommander();await app.StartAsync();
    var options=app.Services.GetRequiredService<CommanderOptions>();options.LocalServerUrl=app.Urls.Single();
    var store=app.Services.GetRequiredService<LiveStateStore>();string session=Guid.NewGuid().ToString("N");
    var caps=store.Open(new(session,1,2));long revision=1;
    SafeSnapshot snapshot=new(session,revision,new(0,"İzmir",150000,new(10,20,15,25,25,5)),
       [new(1,"Çağrı",true,new(10,20,30,40,50,0)),new(2,"Şule",false,new(0,0,0,0,0,0))],new("WaitingForBothPlayersReady",0,0,0,1),[]);
    store.Publish(snapshot);
    using var tick=new Timer(_=>{lock(store){snapshot=snapshot with{Revision=++revision};store.Publish(snapshot);}},null,1000,1000);
    using var http=new HttpClient{BaseAddress=new Uri(options.LocalServerUrl),Timeout=TimeSpan.FromSeconds(95)};
    http.DefaultRequestHeaders.Authorization=new("Bearer",caps.One);
    async Task Ask(string route,string name,string question) {
        var sw=System.Diagnostics.Stopwatch.StartNew();
        try {using var response=await http.PostAsJsonAsync(route,new{question});
            var body=await response.Content.ReadFromJsonAsync<JsonElement>();
            rows.Add(new{test=name,status=(int)response.StatusCode,success=response.IsSuccessStatusCode,seconds=sw.Elapsed.TotalSeconds,result=body});
        }catch(Exception e){rows.Add(new{test=name,success=false,error=e.GetType().Name});}
    }
    if(!remaining)await Ask("/api/commander/ask","dynamic-MCP-real-advisor","Şu anki şehrin açık ideolojik dağılımını, benim mevcut Overall profilimi ve konuşma puanlama kurallarını birlikte değerlendir. Hangi konuya odaklanabilirim? Gizli verileri kullanma.");
    lock(store){snapshot=snapshot with{Revision=++revision,Phase=new("ElectionCounting",0,0,30,1)};store.Publish(snapshot);}
    await Ask("/api/commander/propose-phone","strict-ActionPlan-real-advisor","Telefonun çiğ köfte seçeneği için onaylanacak tek bir öneri hazırla.");
    tick.Change(Timeout.Infinite,Timeout.Infinite);store.Close(session);await app.StopAsync();
}
if(paired) {
    var evaluator=new SpeechEvaluator(factory,openAi:api);
    string text="Komünizmin üretim araçlarında özel mülkiyeti kaldırma önerisine karşıyım. Fabrikaların ortak mülkiyete geçirilmesini desteklemiyorum. Özel girişim, özel yatırım ve piyasa rekabetini savunuyorum.";
    try {
        var result=await evaluator.EvaluateAsync(new SpeechRequest(text,true,null,new(Guid.NewGuid().ToString("N"),Guid.NewGuid().ToString("N"),2,1,100,2,"Counterpropagandist",-1,true)),default);
        rows.Add(new{test="communism-criticism-paired-with-endorsement",success=true,text,result});
    }catch(OpenAiException ex){rows.Add(new{test="communism-criticism-paired-with-endorsement",success=false,error=ex.Code});}
}
var usage=api.Usage;
double estimate=usage.Sum(u=>(u.InputTokens-u.CachedInputTokens)*(u.Model=="gpt-6-luna"?.1:1)/1e6+u.CachedInputTokens*(u.Model=="gpt-6-luna"?.01:.05)/1e6+u.OutputTokens*(u.Model=="gpt-6-luna"?.5:5)/1e6);
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
File.WriteAllText(path,JsonSerializer.Serialize(new{factory.Calls,factory.Reserved,retries=api.RetryCount,calculatedUsageCostUsd=estimate,billingInvoiceNotQueried=true,usage,rows},new JsonSerializerOptions{WriteIndented=true}));
Console.WriteLine(JsonSerializer.Serialize(new{factory.Calls,factory.Reserved,retries=api.RetryCount,calculatedUsageCostUsd=estimate,tests=rows.Count,evidence=path}));
sealed class Factory:IHttpClientFactory {
    readonly Budget transport=new();public int Calls=>transport.Calls;public double Reserved=>transport.Reserved;
    public HttpClient CreateClient(string name)=>new(transport,false){Timeout=Timeout.InfiniteTimeSpan};
}
sealed class Budget:DelegatingHandler {
    readonly object gate=new();public int Calls;public double Reserved;
    public Budget():base(new HttpClientHandler{AllowAutoRedirect=false}){}
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct) {
        string body=await request.Content!.ReadAsStringAsync(ct);var json=JsonNode.Parse(body)!;
        // <=20 calls, <=$0.65 conservative reserve here; leaves $0.35 for Unity fixture.
        double next=body.Length*4.0/1e6+json["max_output_tokens"]!.GetValue<int>()*20.0/1e6;
        lock(gate){if(Calls>=20||Reserved+next>.65)throw new InvalidOperationException("Verification budget cap");Calls++;Reserved+=next;}
        return await base.SendAsync(request,ct);
    }
}
