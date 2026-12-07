using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
string root=args[0],evidence=args[1];Directory.CreateDirectory(evidence);
void Need(bool b,string text){if(!b)throw new Exception(text);}
void Pass(string s){Console.WriteLine("PASS "+s);File.AppendAllText(Path.Combine(evidence,"results.txt"),"PASS "+s+"\n");}
async Task Until(Func<bool> f,int ms=15000){long end=Environment.TickCount64+ms;while(!f()){if(Environment.TickCount64>end)throw new Exception("Wait timeout");await Task.Delay(100);}}
string Session(string name){string p=Path.Combine(evidence,name+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(p);return p;}
bool Gone(int pid){try{using var p=Process.GetProcessById(pid);return p.HasExited;}catch{return true;}}
using var http=new HttpClient(new HttpClientHandler{UseProxy=false}){Timeout=TimeSpan.FromSeconds(5)};
Environment.SetEnvironmentVariable("PNL_MCP_HOST_KEY",Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)));
var ports=new ServicePorts(28765,25166);
Environment.SetEnvironmentVariable("OPENAI_API_KEY",null);
try{
 Need(ServiceSupervisor.PortFree(ports.Stt)&&ServiceSupervisor.PortFree(ports.Backend),"test ports occupied");
 foreach(string c in new[]{"Phase5B.SpeechTiming.1","ElectionRevamp.1","bad"}){using var d=JsonDocument.Parse(JsonSerializer.Serialize(new{service="PoliticalAI",game="Politicians Never Lie",provider="openai",deploymentContract=c}));Need(ServiceSupervisor.Identity("PoliticalAI",d.RootElement)==(c==ServiceSupervisor.Contract),"service version gate");}
 Pass("strict backend identity; obsolete services rejected");
 string session=Session("roles");
 using(var sup=new ServiceSupervisor(root,session,ports)){
  await sup.Prepare(false,default);Need(ServiceSupervisor.PortFree(ports.Backend),"Client launched backend");
  using(var d=JsonDocument.Parse(await http.GetStringAsync("http://127.0.0.1:28765/health")))Need(ServiceSupervisor.Identity("STT",d.RootElement),"real small STT health");
  Pass("same Unified package Client starts real offline Small CPU INT8 STT only; no API key required by Client");
  using(var reuse=new ServiceSupervisor(root,Session("reuse"),ports)){await reuse.Prepare(false,default);reuse.Idle();}
  Need(!ServiceSupervisor.PortFree(ports.Stt),"reuse terminated owner");
  using var wav=await http.PostAsync("http://127.0.0.1:28765/transcribe",new ByteArrayContent(new byte[80]){Headers={ContentType=new("audio/wav")}});Need((int)wav.StatusCode==400,"malformed WAV");
  Pass("compatible STT reuse never kills foreign owner; malformed WAV rejected");
  try{await sup.Prepare(true,default);throw new Exception("Actual missing-key Host accepted");}catch(DeploymentException ex){Need(ex.Code=="openai_key_missing","actual missing-key status");}
  sup.Idle();await Until(()=>ServiceSupervisor.PortFree(ports.Backend)&&ServiceSupervisor.PortFree(ports.Stt));
  Pass("actual packaged backend: absent process key blocks Host; idle/menu cleanup remains available");
  Environment.SetEnvironmentVariable("OPENAI_API_KEY","fixture-not-a-real-api-key");
  await sup.Prepare(true,default);Need(!ServiceSupervisor.PortFree(ports.Backend),"Host backend missing");
  Need((await http.GetAsync("http://127.0.0.1:25166/api/live/health")).StatusCode==HttpStatusCode.Unauthorized,"private health unauthenticated");
  string key=Environment.GetEnvironmentVariable("PNL_MCP_HOST_KEY")!;
  using(var req=new HttpRequestMessage(HttpMethod.Get,"http://127.0.0.1:25166/api/live/health")){req.Headers.Add("X-PNL-Host-Key",key);using var response=await http.SendAsync(req);using var d=JsonDocument.Parse(await response.Content.ReadAsStringAsync());Need(ServiceSupervisor.Identity("PoliticalAI",d.RootElement),"backend contract");}
  Pass("same Unified package switches to Host; real self-contained PoliticalAI + STT; authenticated health; bootstrap performs no inference");
  Environment.SetEnvironmentVariable("PNL_MCP_HOST_KEY",new string('x',64));
  try{using var foreign=new ServiceSupervisor(root,Session("foreign"),ports);try{await foreign.Prepare(true,default);throw new Exception("foreign backend reused");}catch(DeploymentException ex){Need(ex.Code=="port-PoliticalAI","foreign key rejection");}}
  finally{Environment.SetEnvironmentVariable("PNL_MCP_HOST_KEY",key);}
  Need(!ServiceSupervisor.PortFree(ports.Backend),"foreign attempt killed owner");
  await sup.Prepare(false,default);await Until(()=>ServiceSupervisor.PortFree(ports.Backend));Need(!ServiceSupervisor.PortFree(ports.Stt),"STT lost on Client switch");
  Pass("Host-to-Client stops only owned backend, retains STT; foreign key cannot claim running backend");
  await sup.Prepare(true,default);sup.Idle();await Until(()=>ServiceSupervisor.PortFree(ports.Backend)&&ServiceSupervisor.PortFree(ports.Stt));
  Pass("Host restart and return-to-menu release all owned services without orphan");
 }
 var occupied=new TcpListener(IPAddress.Loopback,28766);occupied.Start();
 using(var sup=new ServiceSupervisor(root,Session("conflict"),ports with{Stt=28766})){
  try{await sup.Prepare(false,default);throw new Exception("foreign listener accepted");}catch(DeploymentException ex){Need(ex.Code=="port-STT","wrong port error");}
  Need(!ServiceSupervisor.PortFree(28766),"foreign listener killed");
 }occupied.Stop();Pass("unrelated occupied STT port is preserved and rejected");
 string runSession=Session("requests");
 using(var sup=new ServiceSupervisor(root,runSession,ports)){
  using var stop=new CancellationTokenSource(TimeSpan.FromSeconds(60));var task=sup.Run(stop.Token);
  await Task.Delay(600);Need(ServiceSupervisor.PortFree(ports.Stt)&&ServiceSupervisor.PortFree(ports.Backend),"idle started services");
  void Request(int rev,bool active,bool host)=>File.WriteAllText(Path.Combine(runSession,"request.json"),JsonSerializer.Serialize(new{revision=rev,active,host}));
  bool Status(string code){try{using var d=JsonDocument.Parse(File.ReadAllText(Path.Combine(runSession,"status.json")));return d.RootElement.GetProperty("code").GetString()==code;}catch{return false;}}
  Request(1,true,false);await Until(()=>Status("ready-client"),60000);Request(2,false,false);await Until(()=>Status("idle"));
  Request(1,true,true);await Task.Delay(800);Need(Status("idle")&&ServiceSupervisor.PortFree(ports.Backend),"stale revision restarted services");
  Request(3,true,false);await Until(()=>Status("ready-client"),60000);
  string line=File.ReadAllLines(Path.Combine(runSession,"lifecycle.log")).Last(x=>x.Contains("owned STT pid="));int child=int.Parse(line.Split("pid=")[1]);using(var crashed=Process.GetProcessById(child)){Need(crashed.MainModule!.FileName.StartsWith(root,StringComparison.OrdinalIgnoreCase),"foreign child");crashed.Kill(true);}
  await Until(()=>Status("service-lost"),12000);Need(ServiceSupervisor.PortFree(ports.Stt),"failed service did not close");Request(4,true,false);await Until(()=>Status("ready-client"),60000);Pass("real STT child failure detected; owned cleanup; explicit retry restarts service");File.WriteAllText(Path.Combine(runSession,"stop"),"stop");await task;
 }
 await Until(()=>ServiceSupervisor.PortFree(ports.Stt));Pass("idle no children; revisioned role requests; duplicate/stale requests ignored; new-session retry; explicit stop cleanup");
 using(var fake=new HttpListener()){
  fake.Prefixes.Add("http://127.0.0.1:28765/");fake.Prefixes.Add("http://127.0.0.1:25166/");fake.Start();using var fakeStop=new CancellationTokenSource();
  var server=Task.Run(async()=>{while(!fakeStop.IsCancellationRequested){HttpListenerContext c;try{c=await fake.GetContextAsync();}catch{return;}string json=c.Request.LocalEndPoint.Port==28765?"{\"ready\":true,\"engine\":\"faster-whisper\",\"model\":\"small\",\"language\":\"tr\",\"compute\":\"cpu/int8\"}":"{\"service\":\"PoliticalAI\",\"game\":\"Politicians Never Lie\",\"provider\":\"openai\",\"deploymentContract\":\"ElectionRevamp.1\",\"configured\":false}";byte[] data=System.Text.Encoding.UTF8.GetBytes(json);c.Response.ContentLength64=data.Length;await c.Response.OutputStream.WriteAsync(data);c.Response.Close();}});
  try{using var missing=new ServiceSupervisor(root,Session("missing-key"),ports);try{await missing.Prepare(true,default);throw new Exception("Missing key accepted");}catch(DeploymentException ex){Need(ex.Code=="openai_key_missing","missing key error");}Need(fake.IsListening,"foreign fixture killed");}
  finally{fakeStop.Cancel();fake.Stop();await server;}
 }Pass("controlled missing-key health blocks Host without inference; preserves unrelated service owner");
 Pass("ALL ELECTION REVAMP SERVICE TESTS COMPLETE");return 0;
}catch(Exception ex){Console.WriteLine("FAIL "+ex);return 1;}
