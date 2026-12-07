using System.Net;using System.Net.Http.Json;using System.Text.Json;using PoliticalAI.Live;using PoliticalAI.Commander;using PoliticalAI.Retrieval;using PoliticalAI.OpenAI;
var b=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=Path.GetFullPath(args[0])});
b.Logging.ClearProviders();b.WebHost.ConfigureKestrel(o=>o.Listen(IPAddress.Loopback,5166));
OpenAiResponses.Register(b);b.Services.AddSingleton(sp=>new OpenAiResponses(sp.GetRequiredService<IHttpClientFactory>(),sp.GetRequiredService<OpenAiOptions>(),()=>"CONTROLLED-NOT-A-REAL-KEY"));
b.AddLocalCommander();b.AddLocalKnowledge();b.AddLiveMcp();b.Services.AddHttpClient("OpenAI").ConfigurePrimaryHttpMessageHandler(()=>new Model());
var app=b.Build();app.MapLiveMcp();app.MapLocalCommander();Console.WriteLine("CONTROLLED fixture: genuine MCP SDK; model replaced in memory; no internet inference.");await app.RunAsync();
sealed class Model:HttpMessageHandler{
 static readonly HashSet<string> seen=new();
 protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r,CancellationToken ct){
  string body=await r.Content!.ReadAsStringAsync(ct);using var d=JsonDocument.Parse(body);
  string evidence=d.RootElement.GetProperty("input").EnumerateArray().Last().GetProperty("content").GetString()!;using var e=JsonDocument.Parse(evidence);
  string id=e.RootElement.GetProperty("preparationId").GetString()!;lock(seen){if(!seen.Add(id))throw new Exception("duplicate inference");}
  if(e.RootElement.TryGetProperty("opponentBalance",out _)||e.RootElement.TryGetProperty("futureVotes",out _))throw new Exception("private leak");
  Console.WriteLine("PASS UNITY_TO_MCP_TO_CONTROLLED_MODEL call="+seen.Count+" ownVotes="+e.RootElement.GetProperty("ownReportedVotes").GetInt32()+" option="+e.RootElement.GetProperty("selectedAction").GetInt32());
  return new(HttpStatusCode.OK){Content=JsonContent.Create(new{status="completed",output=new[]{new{type="message",content=new[]{new{type="output_text",text="{\"explanation\":\"Başkanım, önerilen seçenek desteğimizi artırabilir. Sonuç kesin değildir.\"}"}}}},usage=new{input_tokens=1,output_tokens=1}})};
 }
}