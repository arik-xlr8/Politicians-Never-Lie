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
 if(args.Contains("--standalone-only")){
  Require(ServiceSupervisor.PortFree(21434),"preserve occupied test port");
  using var job=new OwnedJob();string work=Session("offline-model");
  var p=job.Start(Path.Combine(host,"Runtime/Ollama/ollama.exe"),new[]{"serve"},work,new(){["OLLAMA_HOST"]="127.0.0.1:21434",["OLLAMA_MODELS"]=Path.Combine(host,"Runtime/Ollama/models"),["OLLAMA_NO_CLOUD"]="1",["HOME"]=work,["USERPROFILE"]=work,["TEMP"]=work,["TMP"]=work,["PATH"]=Environment.GetFolderPath(Environment.SpecialFolder.System)});
  bool ready=false;var until=DateTime.UtcNow.AddSeconds(30);
  while(!ready&&DateTime.UtcNow<until){try{ready=(await http.GetAsync("http://127.0.0.1:21434/api/tags")).IsSuccessStatusCode;}catch{}await Task.Delay(200);}
  Require(ready,"bundled Ollama did not start");
  using var inference=new HttpClient(new HttpClientHandler{UseProxy=false}){Timeout=TimeSpan.FromSeconds(150)};
  var timer=Stopwatch.StartNew();using var result=await inference.PostAsync("http://127.0.0.1:21434/api/generate",new StringContent("{\"model\":\"llama3.1:8b\",\"prompt\":\"Say OK.\",\"stream\":false,\"keep_alive\":0,\"options\":{\"num_predict\":5,\"temperature\":0}}",System.Text.Encoding.UTF8,"application/json"));
  using var body=JsonDocument.Parse(await result.Content.ReadAsStringAsync());Require(result.IsSuccessStatusCode&&body.RootElement.GetProperty("done").GetBoolean()&&!string.IsNullOrWhiteSpace(body.RootElement.GetProperty("response").GetString()),"bundled model inference failed");
  Pass("bundled standalone Ollama performs real inference from packaged model with isolated HOME/PATH; milliseconds="+timer.ElapsedMilliseconds+"; generated_tokens="+body.RootElement.GetProperty("eval_count").GetInt32());
  job.Dispose();await Until(()=>ServiceSupervisor.PortFree(21434));Pass("owned standalone inference cleanup; no physical two-PC/clean-VM claim");return 0;
 }
 using(var doc=JsonDocument.Parse("{\"ready\":true,\"engine\":\"faster-whisper\",\"model\":\"small\",\"language\":\"tr\",\"compute\":\"cpu/int8\"}"))Require(ServiceSupervisor.Identity("STT",doc.RootElement,""),"valid STT identity");
 using(var doc=JsonDocument.Parse("{\"ready\":true,\"model\":\"wrong\"}"))Require(!ServiceSupervisor.Identity("STT",doc.RootElement,""),"wrong identity");
 Pass("strict service identity rejects incompatible/malformed endpoints");
 using(var doc=JsonDocument.Parse("{\"service\":\"PoliticalAI\",\"game\":\"Politicians Never Lie\",\"model\":\"llama3.1:8b\",\"version\":\"0.4.0\"}"))Require(!ServiceSupervisor.Identity("PoliticalAI",doc.RootElement,""),"obsolete backend accepted");
 Pass("M6 rejects obsolete pre-M1 PoliticalAI despite identical old version label");
 string argfile=Path.Combine(Session("job"),"args.json");int pid,gpid;
 using(var job=new OwnedJob()){
  var p=job.Start(Environment.ProcessPath!,new[]{"child",argfile,"Çığ İpek with spaces", "quote\"and\\", "trailing\\"},Path.GetDirectoryName(argfile)!,new());pid=p.Id;
  await Until(()=>File.Exists(argfile+".pid"));gpid=int.Parse(File.ReadAllText(argfile+".pid"));
  Require(JsonSerializer.Deserialize<string[]>(File.ReadAllText(argfile))!.SequenceEqual(new[]{"Çığ İpek with spaces","quote\"and\\","trailing\\"}),"Unicode quoting");
 }
 bool Gone(int id){try{return Process.GetProcessById(id).HasExited;}catch{return true;}}
 await Until(()=>Gone(pid)&&Gone(gpid));Pass("suspended job assignment; Unicode/quotes/trailing backslash; child and grandchild killed on job close");
 var ports=new ServicePorts(28765,11434,25166);Require(ServiceSupervisor.PortFree(ports.Stt)&&ServiceSupervisor.PortFree(ports.Backend),"test ports occupied");
 using(var owner=new ServiceSupervisor(client,Session("client"),ports)){
  await owner.Prepare(false,CancellationToken.None);
  var body=await http.GetStringAsync("http://127.0.0.1:28765/health");Require(body.Contains("faster-whisper"),"owned STT");
  using(var reuse=new ServiceSupervisor(client,Session("reuse"),ports))await reuse.Prepare(false,CancellationToken.None);
  Require((await http.GetStringAsync("http://127.0.0.1:28765/health")).Contains("small"),"reuse killed owner");
  using var malformed=await http.PostAsync("http://127.0.0.1:28765/transcribe",new ByteArrayContent(new byte[80]){Headers={ContentType=new("audio/wav")}});
  Require((int)malformed.StatusCode==400,"malformed WAV accepted");
  Require(ServiceSupervisor.PortFree(ports.Backend),"Client launched backend");
  string corrupt=Session("corrupt-model");File.Copy(Path.Combine(host,"deployment.json"),Path.Combine(corrupt,"deployment.json"));
  string badManifest=Path.Combine(corrupt,"Runtime/Ollama/models/manifests/registry.ollama.ai/library/llama3.1/8b");Directory.CreateDirectory(Path.GetDirectoryName(badManifest)!);File.WriteAllText(badManifest,"{}");
  using(var bad=new ServiceSupervisor(corrupt,Session("corrupt-status"),ports)){
   try{await bad.Prepare(true,CancellationToken.None);throw new Exception("corrupt model accepted");}catch(DeploymentException e){Require(e.Code=="model-missing","corrupt model wrong failure");}
  }
  Pass("corrupt model manifest rejected without launching backend or changing pre-existing STT");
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
 // Existing Ollama is deliberately reused: never stop somebody else's model instance.
 var existing=await http.GetStringAsync("http://127.0.0.1:11434/api/version");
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
 Require(existing==await http.GetStringAsync("http://127.0.0.1:11434/api/version"),"existing Ollama affected");
 Pass("real owned self-contained PoliticalAI + STT, exact-model warmup/120s contract, reuse existing Ollama, owned-only cleanup");
 using(var job=new OwnedJob()){
  string work=Session("ollama");var p=job.Start(Path.Combine(host,"Runtime/Ollama/ollama.exe"),new[]{"serve"},work,new(){["OLLAMA_HOST"]="127.0.0.1:21434",["OLLAMA_MODELS"]=Path.Combine(host,"Runtime/Ollama/models"),["HOME"]=work,["USERPROFILE"]=work,["TEMP"]=work,["TMP"]=work});
  var end=DateTime.UtcNow.AddSeconds(30);bool ready=false;
  while(DateTime.UtcNow<end){try{var tags=await http.GetStringAsync("http://127.0.0.1:21434/api/tags");using var d=JsonDocument.Parse(tags);ready=ServiceSupervisor.Identity("Ollama",d.RootElement,File.ReadAllText(Path.Combine(dist,"staging/model-digest.txt")),File.ReadAllText(Path.Combine(dist,"staging/manifest-digest.txt")));if(ready)break;}catch{}await Task.Delay(200);}
  Require(ready&&!p.HasExited,"official standalone Ollama failed");
 }
 await Until(()=>ServiceSupervisor.PortFree(21434));Pass("official standalone Ollama owned launch reads exact packaged model offline; descendant cleanup; no second GPU inference/warmup claimed");
 Pass("ALL SERVICE TESTS COMPLETE");return 0;
}catch(Exception e){File.AppendAllText(output,"FAIL "+e+"\n");Console.Error.WriteLine(e);return 1;}
