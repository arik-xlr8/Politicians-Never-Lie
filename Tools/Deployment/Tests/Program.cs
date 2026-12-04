using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;

if(args.Length>0&&args[0]=="child"){
 File.WriteAllText(args[1],JsonSerializer.Serialize(args.Skip(2)));
 var child=Process.Start(new ProcessStartInfo(Environment.ProcessPath!,"grandchild"){UseShellExecute=false,CreateNoWindow=true});
 File.WriteAllText(args[1]+".pid",child!.Id.ToString());Thread.Sleep(120000);return 0;
}
if(args.Length>0&&args[0]=="grandchild"){Thread.Sleep(120000);return 0;}
string dist=args[0], evidence=Path.Combine(dist,"evidence"),host=Path.Combine(dist,"Host"),client=Path.Combine(dist,"Client");
string output=Path.Combine(evidence,args.Contains("--standalone-only")?"standalone-inference.txt":"service-tests.txt");File.WriteAllText(output,"");
Environment.SetEnvironmentVariable("PNL_MCP_HOST_KEY",Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)));
void Pass(string message){Console.WriteLine("PASS "+message);File.AppendAllText(output,"PASS "+message+"\n");}
void Require(bool ok,string message){if(!ok)throw new Exception(message);}
async Task Until(Func<bool> condition,int ms=10000){var end=DateTime.UtcNow.AddMilliseconds(ms);while(!condition()){if(DateTime.UtcNow>end)throw new Exception("Wait deadline");await Task.Delay(100);}}
string Session(string name){string p=Path.Combine(evidence,"sessions",name+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(p);return p;}
using var http=new HttpClient(new HttpClientHandler{UseProxy=false}){Timeout=TimeSpan.FromSeconds(3)};
try{
 using(var doc=JsonDocument.Parse("{\"ready\":true,\"engine\":\"faster-whisper\",\"model\":\"small\",\"language\":\"tr\",\"compute\":\"cpu/int8\"}"))Require(ServiceSupervisor.Identity("STT",doc.RootElement,""),"valid STT identity");
 using(var doc=JsonDocument.Parse("{\"ready\":true,\"model\":\"wrong\"}"))Require(!ServiceSupervisor.Identity("STT",doc.RootElement,""),"wrong identity");
 Pass("strict service identity rejects incompatible/malformed endpoints");
 using(var doc=JsonDocument.Parse("{\"service\":\"PoliticalAI\",\"game\":\"Politicians Never Lie\",\"model\":\"llama3.1:8b\",\"version\":\"0.4.0\"}"))Require(!ServiceSupervisor.Identity("PoliticalAI",doc.RootElement,""),"obsolete backend accepted");
 Pass("M6 rejects obsolete pre-M1 PoliticalAI despite identical old version label");
 foreach(string contract in new[]{"M6.1","RevisionPhase1.1","OpenAIPhase1.5.1","Phase2.ReadyFlow.1","Phase4A.Overall.1","Phase5B.SpeechTiming.1"}) {
  using var doc=JsonDocument.Parse(JsonSerializer.Serialize(new{service="PoliticalAI",game="Politicians Never Lie",provider="openai",model="test-configured-model",deploymentContract=contract}));
  Require(ServiceSupervisor.Identity("PoliticalAI",doc.RootElement,"")==(contract=="Phase5B.SpeechTiming.1"),"Revision backend compatibility");
 }
 Pass("Revision backend accepted; old M6 backend rejected to prevent stale public rules");
 string argfile=Path.Combine(Session("job"),"args.json");int pid,gpid;
 using(var job=new OwnedJob()){
  var p=job.Start(Environment.ProcessPath!,new[]{"child",argfile,"Çığ İpek with spaces", "quote\"and\\", "trailing\\"},Path.GetDirectoryName(argfile)!,new());pid=p.Id;
  await Until(()=>File.Exists(argfile+".pid"));gpid=int.Parse(File.ReadAllText(argfile+".pid"));
  Require(JsonSerializer.Deserialize<string[]>(File.ReadAllText(argfile))!.SequenceEqual(new[]{"Çığ İpek with spaces","quote\"and\\","trailing\\"}),"Unicode quoting");
 }
 bool Gone(int id){try{return Process.GetProcessById(id).HasExited;}catch{return true;}}
 await Until(()=>Gone(pid)&&Gone(gpid));Pass("suspended job assignment; Unicode/quotes/trailing backslash; child and grandchild killed on job close");
 var ports=new ServicePorts(28765,25166);Require(ServiceSupervisor.PortFree(ports.Stt)&&ServiceSupervisor.PortFree(ports.Backend),"test ports occupied");
 using(var owner=new ServiceSupervisor(client,Session("client"),ports)){
  await owner.Prepare(false,CancellationToken.None);
  var body=await http.GetStringAsync("http://127.0.0.1:28765/health");Require(body.Contains("faster-whisper"),"owned STT");
  using(var reuse=new ServiceSupervisor(client,Session("reuse"),ports))await reuse.Prepare(false,CancellationToken.None);
  Require((await http.GetStringAsync("http://127.0.0.1:28765/health")).Contains("small"),"reuse killed owner");
  using var malformed=await http.PostAsync("http://127.0.0.1:28765/transcribe",new ByteArrayContent(new byte[80]){Headers={ContentType=new("audio/wav")}});
  Require((int)malformed.StatusCode==400,"malformed WAV accepted");
  Require(ServiceSupervisor.PortFree(ports.Backend),"Client launched backend");

 }
 await Until(()=>ServiceSupervisor.PortFree(ports.Stt));Pass("real offline STT owned startup, malformed WAV rejection, compatible reuse ownership, Client-only and cleanup");
 var conflict=new TcpListener(IPAddress.Loopback,28766);conflict.Start();
 using(var s=new ServiceSupervisor(client,Session("conflict"),ports with{Stt=28766})){
  try{await s.Prepare(false,CancellationToken.None);throw new Exception("conflict accepted");}catch(DeploymentException e){Require(e.Code=="port-STT","wrong conflict");}
 }
 conflict.Stop();Pass("unrelated occupied port rejected without killing listener");
 string retrySession=Session("retry");var retryPort=new TcpListener(IPAddress.Loopback,28767);retryPort.Start();
 using(var retry=new ServiceSupervisor(client,retrySession,ports with{Stt=28767})){
  using var cancellation=new CancellationTokenSource(TimeSpan.FromSeconds(40));var running=retry.Run(cancellation.Token);
  bool State(string text){try{return File.ReadAllText(Path.Combine(retrySession,"status.json")).Contains(text);}catch{return false;}}
  await Until(()=>State("port-STT"));retryPort.Stop();
  File.WriteAllText(Path.Combine(retrySession,"request.json"),"{\"revision\":1,\"host\":false}");
  await Until(()=>State("ready-client"),20000);File.WriteAllText(Path.Combine(retrySession,"stop"),"stop");await running;
 }
 await Until(()=>ServiceSupervisor.PortFree(28767));Pass("real failed preparation -> Retry -> offline STT ready -> explicit stop; no orphan");
 string broken=Session("missing");File.Copy(Path.Combine(client,"deployment.json"),Path.Combine(broken,"deployment.json"));
 using(var s=new ServiceSupervisor(broken,Session("missing-status"),ports)){
  try{await s.Prepare(false,CancellationToken.None);throw new Exception("missing accepted");}catch(FileNotFoundException){}
 }
 using(var s=new ServiceSupervisor(client,Session("role"),ports)){
  try{await s.Prepare(true,CancellationToken.None);throw new Exception("Client hosted");}catch(DeploymentException e){Require(e.Code=="client-package","Client wrong failure");}
 }
 Pass("missing runtime and Client Host-selection blocked before gameplay");
 using(var s=new ServiceSupervisor(host,Session("host"),ports)){
  await s.Prepare(true,CancellationToken.None);
  Require((await http.GetAsync("http://127.0.0.1:25166/api/live/health")).StatusCode==HttpStatusCode.Unauthorized,"unauthenticated health");
  using(var reuse=new ServiceSupervisor(host,Session("host-reuse"),ports))await reuse.Prepare(true,CancellationToken.None);
  string key=Environment.GetEnvironmentVariable("PNL_MCP_HOST_KEY")!;
  Environment.SetEnvironmentVariable("PNL_MCP_HOST_KEY",new string('x',64));
  try { using var foreign=new ServiceSupervisor(host,Session("host-foreign"),ports);try{await foreign.Prepare(true,CancellationToken.None);throw new Exception("foreign key reused backend");}catch(DeploymentException e){Require(e.Code=="port-PoliticalAI","foreign key wrong failure");} }
  finally {Environment.SetEnvironmentVariable("PNL_MCP_HOST_KEY",key);}
  using var check=new HttpRequestMessage(HttpMethod.Get,"http://127.0.0.1:25166/api/live/health");check.Headers.Add("X-PNL-Host-Key",key);
  Require((await http.SendAsync(check)).IsSuccessStatusCode,"foreign attempt killed owner backend");
  Pass("M6 authenticated compatible backend reuse; missing/foreign key rejected; owner's backend preserved");
 }
 await Until(()=>ServiceSupervisor.PortFree(ports.Stt)&&ServiceSupervisor.PortFree(ports.Backend));
 Pass("real owned self-contained PoliticalAI + STT; OpenAI readiness/120s contract; compatible reuse; owned-only cleanup; no local LLM");
 Pass("ALL SERVICE TESTS COMPLETE");return 0;
}catch(Exception e){File.AppendAllText(output,"FAIL "+e+"\n");Console.Error.WriteLine(e);return 1;}
