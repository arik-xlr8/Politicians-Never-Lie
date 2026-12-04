using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using UnityEngine;

// Local process preparation only: no network/gameplay state or transcript handling.
public sealed class LocalDeployment : MonoBehaviour
{
    [Serializable] class Package { public string role; }
    [Serializable] class Request { public int revision; public bool host; }
    [Serializable] class Snapshot { public string code;public bool failed,sttReady,hostReady;public int revision; }
    public bool Packaged { get; private set; }
    public bool HostPackage { get; private set; }
    public bool Failed { get; private set; }
    public bool Busy { get; private set; }
    public string Message { get; private set; } = "";
    Process supervisor; string session,root; int revision; bool requestedHost,disposed; float nextPoll; double requestedAt;
    Snapshot state;
    void Awake()
    {
        root=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
        string config=Path.Combine(root,"deployment.json");Packaged=File.Exists(config);if(!Packaged)return;
        try{HostPackage=JsonUtility.FromJson<Package>(File.ReadAllText(config)).role=="Host";StartSupervisor();}
        catch{Fail("dependency-error");}
    }
    void StartSupervisor()
    {
        // Process-local bootstrap only; never serialize this credential into a package or log.
        // Respect an explicitly configured key for compatible externally owned service reuse.
        if (HostPackage && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("PNL_MCP_HOST_KEY")))
        {
            var bytes = new byte[32];
            using (var random = RandomNumberGenerator.Create()) random.GetBytes(bytes);
            Environment.SetEnvironmentVariable("PNL_MCP_HOST_KEY", BitConverter.ToString(bytes).Replace("-", ""));
        }
        session=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PoliticiansNeverLie","Deployment",Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(session);
        var parent=Process.GetCurrentProcess();string token=Path.GetFileName(session);
        supervisor=Process.Start(new ProcessStartInfo{FileName=Path.Combine(root,"Runtime/Supervisor/PNL.ServiceHost.exe"),Arguments=parent.Id+" "+parent.StartTime.ToUniversalTime().Ticks+" "+token,WorkingDirectory=session,UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden});
        RequestServices(false);
    }
    void RequestServices(bool host)
    {
        requestedHost=host;revision++;state=null;Failed=false;Busy=true;requestedAt=Time.realtimeSinceStartupAsDouble;
        string tmp=Path.Combine(session,"request.tmp"),path=Path.Combine(session,"request.json");
        File.WriteAllText(tmp,JsonUtility.ToJson(new Request{revision=revision,host=host}));
        if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
        Message=Friendly(host?"preparing-PoliticalAI":"preparing-STT");
    }
    void Update()
    {
        if(!Packaged||disposed||Time.unscaledTime<nextPoll)return;nextPoll=Time.unscaledTime+.5f;
        try{
            string file=Path.Combine(session??"","status.json");
            if(File.Exists(file)){var incoming=JsonUtility.FromJson<Snapshot>(File.ReadAllText(file));
                if(incoming.code=="already-running"||incoming.revision==revision){state=incoming;Failed=state.failed;Message=Friendly(state.code);Busy=!Failed&&!(requestedHost?state.hostReady:state.sttReady);}}
            if(supervisor==null||supervisor.HasExited){if(!Failed)Fail("dependency-error");}
            else if(Busy&&Time.realtimeSinceStartupAsDouble-requestedAt>310)Fail("startup-timeout");
        }catch{if(Busy&&Time.realtimeSinceStartupAsDouble-requestedAt>310)Fail("startup-timeout");}
    }
    public async Task<bool> Ensure(bool host)
    {
        if(!Packaged)return true;
        if(host&&!HostPackage){Fail("client-package");return false;}
        if(Failed||state==null||!(host?state.hostReady:state.sttReady)){
            try{if(supervisor==null||supervisor.HasExited)StartSupervisor();RequestServices(host);}catch{Fail("dependency-error");return false;}
        }
        while(!disposed&&Busy)await Task.Delay(100);
        return !disposed&&!Failed&&state!=null&&(host?state.hostReady:state.sttReady);
    }
    public async void Retry(){if(!Busy)await Ensure(requestedHost);}
    void Fail(string code){Busy=false;Failed=true;Message=Friendly(code);}
    public static string Friendly(string code)
    {
        if(code=="ready-host")return "Mikrofon ve yapay zekâ hazır.";
        if(code=="ready-client")return "Mikrofon konuşma hizmeti hazır.";
        if(code=="already-running")return "Oyun zaten açık. Diğer pencereyi kapatıp tekrar deneyin.";
        if(code=="client-package")return "Oda kurmak için Ev Sahibi paketini açın. Bu paket odaya katılabilir.";
        if(code=="openai_key_missing")return "Ev sahibi bilgisayarında OPENAI_API_KEY kullanıcı ortam değişkenini ayarlayın ve tekrar deneyin.";
        if(code=="openai_rate_or_quota_limit"||code=="openai_insufficient_quota"||code=="openai_rate_limit_exceeded")return "OpenAI API kotası veya kullanım sınırı aşıldı. Ev sahibi hesabını kontrol edip tekrar deneyin.";
        if(code!=null&&code.StartsWith("openai_"))return "OpenAI bağlantısı doğrulanamadı. Ev sahibinin API erişimini ve internet bağlantısını kontrol edin.";
        if(code=="warming")return "Yapay zekâ hazırlanıyor… İlk açılış biraz sürebilir.";
        if(code!=null&&code.StartsWith("port-"))return "Gerekli yerel bağlantı başka bir uygulama tarafından kullanılıyor. Kontrol edip tekrar deneyin.";
        if(code=="service-lost")return "Yerel konuşma hizmeti durdu. Tekrar deneyin.";
        if(code=="startup-timeout"||code=="warmup"||(code!=null&&code.StartsWith("timeout-")))return "Hizmet hazırlığı tamamlanamadı. Tekrar deneyin; sürücüleri ve paket dosyalarını kontrol edin.";
        if(code!=null&&(code.StartsWith("preparing-")||code.StartsWith("reuse-")))return code.EndsWith("STT")?"Mikrofon konuşma hizmeti hazırlanıyor…":"Yapay zekâ bağlantısı hazırlanıyor…";
        return "Yerel hizmet başlatılamadı. Paket dosyalarını kontrol edip tekrar deneyin.";
    }
    void OnDestroy(){disposed=true;try{if(session!=null)File.WriteAllText(Path.Combine(session,"stop"),"stop");}catch{}supervisor?.Dispose();}
}
