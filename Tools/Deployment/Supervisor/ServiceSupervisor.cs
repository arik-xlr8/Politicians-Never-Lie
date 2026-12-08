using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;

// Local services only. Capability files never confer Fusion authority.
public sealed class ServiceSupervisor : IDisposable
{
    public const int StartupSeconds=300;
    public const string Contract="Phase5D.Unified.1";
    readonly string root,session,work; readonly bool hostPackage,unified; readonly ServicePorts ports;
    readonly HttpClient http=new(new HttpClientHandler{UseProxy=false}){Timeout=TimeSpan.FromSeconds(3)};
    OwnedJob? sttJob,backendJob; bool sttReady,hostReady; int revision=-1;
    public ServiceSupervisor(string root,string session,ServicePorts? testPorts=null)
    {
        this.root=Path.GetFullPath(root);this.session=session;ports=testPorts??new();
        work=Path.Combine(session,"work");Directory.CreateDirectory(work);
        using var config=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"deployment.json")));
        string? role=config.RootElement.GetProperty("role").GetString();unified=role=="Unified";hostPackage=unified||role=="Host";
    }
    public static bool Identity(string service,JsonElement d,string unused="",string? unusedManifest=null)
    {
        try{return service switch {
            "STT"=>d.GetProperty("ready").GetBoolean()&&d.GetProperty("engine").GetString()=="faster-whisper"&&d.GetProperty("model").GetString()=="small"&&d.GetProperty("language").GetString()=="tr"&&d.GetProperty("compute").GetString()=="cpu/int8",
            "PoliticalAI"=>d.GetProperty("service").GetString()=="PoliticalAI"&&d.GetProperty("game").GetString()=="Politicians Never Lie"&&d.GetProperty("provider").GetString() is "openai" or "gemini"&&d.GetProperty("deploymentContract").GetString()==Contract,
            "Warmup"=>d.GetProperty("ready").GetBoolean()&&d.GetProperty("provider").GetString() is "openai" or "gemini"&&d.GetProperty("criticalTimeoutSeconds").GetInt32()==120,
            _=>false};}catch{return false;}
    }
    public void Status(string code,bool failed=false)
    {
        string tmp=Path.Combine(session,"status.tmp");
        File.WriteAllText(tmp,JsonSerializer.Serialize(new{code,failed,sttReady,hostReady,revision,utc=DateTime.UtcNow}));
        File.Move(tmp,Path.Combine(session,"status.json"),true);
        File.AppendAllText(Path.Combine(session,"lifecycle.log"),$"{DateTime.UtcNow:O} {code} revision={revision} owned={(sttJob?.Children.Count??0)+(backendJob?.Children.Count??0)}\n");
    }
    async Task<JsonDocument?> Health(string service,int port,string path,CancellationToken ct)
    {
        try {
            using var req=new HttpRequestMessage(HttpMethod.Get,$"http://127.0.0.1:{port}{path}");
            if(service=="PoliticalAI")req.Headers.Add("X-PNL-Host-Key",Environment.GetEnvironmentVariable("PNL_MCP_HOST_KEY")??"");
            using var res=await http.SendAsync(req,ct);if(!res.IsSuccessStatusCode)return null;
            byte[] bytes=await res.Content.ReadAsByteArrayAsync(ct);if(bytes.Length>1000000)return null;
            var d=JsonDocument.Parse(bytes);if(Identity(service,d.RootElement))return d;d.Dispose();
        }catch(OperationCanceledException)when(ct.IsCancellationRequested){throw;}catch{}
        return null;
    }
    async Task<bool> Healthy(string service,int port,string path,CancellationToken ct){using var d=await Health(service,port,path,ct);return d!=null;}
    public static bool PortFree(int port){var l=new TcpListener(IPAddress.Loopback,port);try{l.Start();return true;}catch(SocketException){return false;}finally{l.Stop();}}
    string ServiceExe(string name)=>"Runtime/Services/"+name+(OperatingSystem.IsWindows()?".exe":"");
    async Task Ensure(string service,int port,string path,string exe,string[] args,Dictionary<string,string> extra,CancellationToken ct)
    {
        if(await Healthy(service,port,path,ct)){Status("reuse-"+service);return;}
        if(!PortFree(port))throw new DeploymentException("port-"+service);
        var env=new Dictionary<string,string>{["TEMP"]=work,["TMP"]=work,["TMPDIR"]=work,["DOTNET_BUNDLE_EXTRACT_BASE_DIR"]=work,["PYTHONDONTWRITEBYTECODE"]="1",["HF_HOME"]=Path.Combine(work,"huggingface"),["HF_HUB_OFFLINE"]="1",["HF_HUB_DISABLE_TELEMETRY"]="1",
            ["PNL_SERVICE_PARENT"]=Environment.ProcessId.ToString(),["PNL_SERVICE_PARENT_START"]=Process.GetCurrentProcess().StartTime.ToUniversalTime().Ticks.ToString()};
        foreach(var e in extra)env[e.Key]=e.Value;
        OwnedJob job;
        if(service=="STT"){sttJob?.Dispose();job=sttJob=new();}else{backendJob?.Dispose();job=backendJob=new();}
        var p=job.Start(Path.Combine(root,exe),args,work,env);
        File.AppendAllText(Path.Combine(session,"lifecycle.log"),$"{DateTime.UtcNow:O} owned {service} pid={p.Id}\n");
        long end=Environment.TickCount64+(service=="STT"?90000:45000);
        while(Environment.TickCount64<end){ct.ThrowIfCancellationRequested();if(p.HasExited)throw new DeploymentException("start-"+service);if(await Healthy(service,port,path,ct))return;await Task.Delay(300,ct);}
        throw new DeploymentException("timeout-"+service);
    }
    public async Task Prepare(bool host,CancellationToken ct)
    {
        if(host&&!hostPackage)throw new DeploymentException("client-package");
        // Switching to Client can never retain an owned backend from a previous Host session.
        if(!host){backendJob?.Dispose();backendJob=null;}
        sttReady=hostReady=false;Status("preparing-STT");
        string python=OperatingSystem.IsWindows()?"Runtime/STT/python/pythonw.exe":"Runtime/STT/python/bin/python3.12";
        await Ensure("STT",ports.Stt,"/health",python,new[]{"-I","-B",Path.Combine(root,"Runtime/STT/stt_entry.py"),"--port",ports.Stt.ToString()},new(){["PNL_STT_MODEL"]=Path.Combine(root,"Runtime/STT/model")},ct);
        sttReady=true;if(!host){Status("ready-client");return;}
        if((Environment.GetEnvironmentVariable("PNL_MCP_HOST_KEY")??"").Length<64)throw new DeploymentException("host-key");
        Status("preparing-PoliticalAI");
        var env=new Dictionary<string,string>{["ASPNETCORE_ENVIRONMENT"]="Production",["ASPNETCORE_URLS"]="http://127.0.0.1:"+ports.Backend,["Commander__LocalServerUrl"]="http://127.0.0.1:"+ports.Backend};
        // Development / session env fallback reaches the backend only, never STT. Windows user env / OS vault is read there.
        if(Environment.GetEnvironmentVariable("PNL_AI_PROVIDER") is {Length:>0} prov)env["PNL_AI_PROVIDER"]=prov;
        if(Environment.GetEnvironmentVariable("OPENAI_API_KEY") is {Length:>0} key)env["OPENAI_API_KEY"]=key;
        if(Environment.GetEnvironmentVariable("GEMINI_API_KEY") is {Length:>0} gkey)env["GEMINI_API_KEY"]=gkey;
        await Ensure("PoliticalAI",ports.Backend,"/api/live/health",ServiceExe("PoliticalAI"),new[]{"--contentRoot",Path.Combine(root,"Runtime/Services")},env,ct);
        using var health=await Health("PoliticalAI",ports.Backend,"/api/live/health",ct);
        if(health==null)throw new DeploymentException("service-lost");
        if(!health.RootElement.TryGetProperty("configured",out var configured)||!configured.GetBoolean())
        {
            string? p=health.RootElement.TryGetProperty("provider",out var pe)?pe.GetString():"openai";
            throw new DeploymentException(p=="gemini"?"gemini_key_missing":"openai_key_missing");
        }
        // No inference in the service bootstrap. Existing explicit Host lobby readiness owns API validation.
        hostReady=true;Status("ready-host");
    }
    public void Idle(){backendJob?.Dispose();backendJob=null;sttJob?.Dispose();sttJob=null;sttReady=hostReady=false;Status("idle");}
    public async Task Run(CancellationToken ct)
    {
        int last=-1;long next=0;
        while(!ct.IsCancellationRequested&&!File.Exists(Path.Combine(session,"stop")))
        {
            int requested=-1;bool host=false,active=false;
            try{using var d=JsonDocument.Parse(File.ReadAllText(Path.Combine(session,"request.json")));requested=d.RootElement.GetProperty("revision").GetInt32();host=d.RootElement.GetProperty("host").GetBoolean();active=d.RootElement.TryGetProperty("active",out var a)?a.GetBoolean():true;}catch{}
            if(requested>last){last=requested;revision=requested;
                try{if(!active)Idle();else{using var limit=CancellationTokenSource.CreateLinkedTokenSource(ct);limit.CancelAfter(TimeSpan.FromSeconds(StartupSeconds));await Prepare(host,limit.Token);}}
                catch(Exception e)when(!ct.IsCancellationRequested){Idle();Status(e is DeploymentException de?de.Code:e is OperationCanceledException?"startup-timeout":"dependency-error",true);}
            }
            if((sttReady||hostReady)&&Environment.TickCount64>next){next=Environment.TickCount64+5000;
                if(!await Healthy("STT",ports.Stt,"/health",ct)||(hostReady&&!await Healthy("PoliticalAI",ports.Backend,"/api/live/health",ct))){Idle();Status("service-lost",true);}}
            await Task.Delay(250,ct);
        }
    }
    public void Dispose(){backendJob?.Dispose();sttJob?.Dispose();http.Dispose();}
}
public sealed class DeploymentException(string code):Exception(code){public string Code=>code;}
public sealed record ServicePorts(int Stt=8765,int Backend=5166);
