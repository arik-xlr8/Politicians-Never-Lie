using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Security.Cryptography;

public sealed class ServiceSupervisor : IDisposable
{
    public const int StartupSeconds=300;
    readonly string root, session, work; readonly bool hostPackage; readonly string digest,manifestDigest; readonly ServicePorts ports;
    readonly HttpClient http = new(new HttpClientHandler{UseProxy=false}){Timeout=Timeout.InfiniteTimeSpan};
    OwnedJob? job; bool sttReady,hostReady; int revision=-1;
    public ServiceSupervisor(string root,string session,ServicePorts? testPorts=null)
    {
        this.root=Path.GetFullPath(root);this.session=session;ports=testPorts??new ServicePorts();work=Path.Combine(session,"work");Directory.CreateDirectory(work);
        using var config=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"deployment.json")));
        hostPackage=config.RootElement.GetProperty("role").GetString()=="Host";
        digest=config.RootElement.GetProperty("modelDigest").GetString()!;
        manifestDigest=config.RootElement.GetProperty("manifestDigest").GetString()!;
    }
    public static bool Identity(string service, JsonElement data, string digest,string? manifestDigest=null)
    {
        try { return service switch {
            "STT" => data.GetProperty("ready").GetBoolean() && data.GetProperty("engine").GetString()=="faster-whisper" && data.GetProperty("model").GetString()=="small" && data.GetProperty("language").GetString()=="tr" && data.GetProperty("compute").GetString()=="cpu/int8",
            "PoliticalAI" => data.GetProperty("service").GetString()=="PoliticalAI" && data.GetProperty("game").GetString()=="Politicians Never Lie" && data.GetProperty("model").GetString()=="llama3.1:8b" && data.GetProperty("deploymentContract").GetString()=="M6.1",
            "Ollama" => data.GetProperty("models").EnumerateArray().Any(m=>m.GetProperty("name").GetString()=="llama3.1:8b" && (m.GetProperty("digest").GetString()==digest || (manifestDigest!=null&&m.GetProperty("digest").GetString()==manifestDigest))),
            "Warmup" => data.GetProperty("ready").GetBoolean() && data.GetProperty("model").GetString()=="llama3.1:8b" && data.GetProperty("criticalTimeoutSeconds").GetInt32()==120,
            _=>false}; }catch{return false;}
    }
    public void Status(string code,bool failed=false)
    {
        var value=new{code,failed,sttReady,hostReady,revision,utc=DateTime.UtcNow};
        string tmp=Path.Combine(session,"status.tmp"), path=Path.Combine(session,"status.json");
        File.WriteAllText(tmp,JsonSerializer.Serialize(value));File.Move(tmp,path,true);
        File.AppendAllText(Path.Combine(session,"lifecycle.log"),$"{DateTime.UtcNow:O} {code} revision={revision} owned={job?.Children.Count??0}\n");
    }
    async Task<bool> Healthy(string service,int port,string path,CancellationToken token)
    {
        try { using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);timeout.CancelAfter(TimeSpan.FromSeconds(2));
            using var request=new HttpRequestMessage(HttpMethod.Get,$"http://127.0.0.1:{port}{path}");
            if(service=="PoliticalAI")request.Headers.Add("X-PNL-Host-Key",Environment.GetEnvironmentVariable("PNL_MCP_HOST_KEY")??"");
            using var response=await http.SendAsync(request,timeout.Token);
            if(!response.IsSuccessStatusCode)return false;
            var bytes=await response.Content.ReadAsByteArrayAsync(timeout.Token);if(bytes.Length>1000000)return false;
            using var json=JsonDocument.Parse(bytes);return Identity(service,json.RootElement,digest,manifestDigest);
        }catch{return false;}
    }
    public static bool PortFree(int port)
    {var listener=new TcpListener(IPAddress.Loopback,port);try{listener.Start();return true;}catch(SocketException){return false;}finally{listener.Stop();}}
    async Task Ensure(string service,int port,string health,string executable,string[] arguments,Dictionary<string,string> extra,CancellationToken token)
    {
        if(await Healthy(service,port,health,token)){Status("reuse-"+service);return;}
        if(!PortFree(port))throw new DeploymentException("port-"+service);
        var env=new Dictionary<string,string>{["TEMP"]=work,["TMP"]=work,["HOME"]=work,["USERPROFILE"]=work,["DOTNET_CLI_HOME"]=work,["DOTNET_BUNDLE_EXTRACT_BASE_DIR"]=work,["PYTHONDONTWRITEBYTECODE"]="1",["HF_HOME"]=Path.Combine(work,"huggingface"),["HF_HUB_OFFLINE"]="1",["HF_HUB_DISABLE_TELEMETRY"]="1",["OLLAMA_DEBUG"]="false"};
        foreach(var p in extra)env[p.Key]=p.Value;
        job??=new OwnedJob();var process=job.Start(Path.Combine(root,executable),arguments,work,env);
        File.AppendAllText(Path.Combine(session,"lifecycle.log"),$"{DateTime.UtcNow:O} owned {service} pid={process.Id}\n");
        var end=DateTime.UtcNow.AddSeconds(service=="STT"?90:45);
        while(DateTime.UtcNow<end){token.ThrowIfCancellationRequested();if(process.HasExited)throw new DeploymentException("start-"+service);if(await Healthy(service,port,health,token))return;await Task.Delay(300,token);}
        throw new DeploymentException("timeout-"+service);
    }
    public async Task Prepare(bool host,CancellationToken token)
    {
        if(host&&!hostPackage)throw new DeploymentException("client-package");
        sttReady=false;hostReady=false;Status("preparing-STT");
        await Ensure("STT",ports.Stt,"/health","Runtime/STT/python/pythonw.exe",new[]{"-I","-B",Path.Combine(root,"Runtime/STT/server.py"),"--port",ports.Stt.ToString()},new(){["PNL_STT_MODEL"]=Path.Combine(root,"Runtime/STT/model")},token);
        sttReady=true;Status("ready-client");if(!host)return;
        Status("preparing-Ollama");
        // Exact model contents are checked during packaging; size/manifest checks fail early on missing dependencies.
        var models=Path.Combine(root,"Runtime/Ollama/models");var manifest=Path.Combine(models,"manifests/registry.ollama.ai/library/llama3.1/8b");
        if(!File.Exists(manifest)||Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(manifest))).ToLowerInvariant()!=manifestDigest)throw new DeploymentException("model-missing");
        using(var doc=JsonDocument.Parse(File.ReadAllText(manifest)))foreach(var layer in doc.RootElement.GetProperty("layers").EnumerateArray()){
            var file=Path.Combine(models,"blobs",layer.GetProperty("digest").GetString()!.Replace(':','-'));
            if(!File.Exists(file)||new FileInfo(file).Length!=layer.GetProperty("size").GetInt64())throw new DeploymentException("model-missing");}
        await Ensure("Ollama",ports.Ollama,"/api/tags","Runtime/Ollama/ollama.exe",new[]{"serve"},new(){["OLLAMA_HOST"]="127.0.0.1:"+ports.Ollama,["OLLAMA_MODELS"]=models,["OLLAMA_NO_CLOUD"]="1"},token);
        Status("preparing-PoliticalAI");
        if((Environment.GetEnvironmentVariable("PNL_MCP_HOST_KEY")??"").Length<64)throw new DeploymentException("host-key");
        await Ensure("PoliticalAI",ports.Backend,"/api/live/health","Runtime/PoliticalAI/PoliticalAI.exe",new[]{"--contentRoot",Path.Combine(root,"Runtime/PoliticalAI")},new(){["ASPNETCORE_ENVIRONMENT"]="Production",["Commander__LocalServerUrl"]="http://127.0.0.1:"+ports.Backend},token);
        Status("warming");using var warm=CancellationTokenSource.CreateLinkedTokenSource(token);warm.CancelAfter(TimeSpan.FromSeconds(150));
        using var response=await http.PostAsync("http://127.0.0.1:"+ports.Backend+"/api/speech/warmup",new StringContent("{}",System.Text.Encoding.UTF8,"application/json"),warm.Token);
        using var json=JsonDocument.Parse(await response.Content.ReadAsStringAsync(warm.Token));
        if(!response.IsSuccessStatusCode||!Identity("Warmup",json.RootElement,digest))throw new DeploymentException("warmup");
        hostReady=true;Status("ready-host");
    }
    public async Task Run(CancellationToken token)
    {
        int last=-1;double nextHealth=0;
        while(!token.IsCancellationRequested&&!File.Exists(Path.Combine(session,"stop")))
        {
            int requested=0;bool host=false;
            try{using var d=JsonDocument.Parse(File.ReadAllText(Path.Combine(session,"request.json")));requested=d.RootElement.GetProperty("revision").GetInt32();host=d.RootElement.GetProperty("host").GetBoolean();}catch{}
            if(requested!=last){last=requested;revision=requested;
                try{using var limit=CancellationTokenSource.CreateLinkedTokenSource(token);limit.CancelAfter(TimeSpan.FromSeconds(StartupSeconds));await Prepare(host,limit.Token);}
                catch(Exception e)when(!token.IsCancellationRequested){job?.Dispose();job=null;sttReady=hostReady=false;Status(e is DeploymentException de?de.Code:e is OperationCanceledException?"startup-timeout":"dependency-error",true);}
            }
            if((sttReady||hostReady)&&Environment.TickCount64>nextHealth){nextHealth=Environment.TickCount64+5000;
                if(!await Healthy("STT",ports.Stt,"/health",token)||(hostReady&&(!await Healthy("Ollama",ports.Ollama,"/api/tags",token)||!await Healthy("PoliticalAI",ports.Backend,"/api/live/health",token)))){sttReady=hostReady=false;Status("service-lost",true);}}
            await Task.Delay(250,token);
        }
    }
    public void Dispose(){job?.Dispose();http.Dispose();}
}
public sealed class DeploymentException(string code):Exception(code){public string Code=>code;}
// Only the test harness supplies alternate ports; the shipped entrypoint always uses these defaults.
public sealed record ServicePorts(int Stt=8765,int Ollama=11434,int Backend=5166);
