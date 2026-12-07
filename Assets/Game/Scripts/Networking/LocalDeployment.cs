using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using UnityEngine;
// Only local service lifecycle. No network state, authority, transcript or scoring decisions.
public sealed class LocalDeployment:MonoBehaviour
{
    [Serializable]class Package{public string role;public string version;}
    [Serializable]class Request{public int revision;public bool host;public bool active;}
    [Serializable]class Snapshot{public string code;public bool failed,sttReady,hostReady;public int revision;}
    public bool Packaged{get;private set;} public bool HostPackage{get;private set;}
    public bool Failed{get;private set;} public bool Busy{get;private set;}
    public string Message{get;private set;}="";
    Process supervisor;string session,root;int revision;bool requestedHost,active,disposed;float nextPoll;double requestedAt;Snapshot state;
    void Awake()
    {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        root=Path.GetFullPath(Path.Combine(Application.dataPath,"Resources","PNL"));
#else
        root=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
#endif
        string config=Path.Combine(root,"deployment.json");Packaged=File.Exists(config);
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        if(!Packaged){Packaged=true;Fail("dependency-error");return;}
#endif
        if(!Packaged)return;
        try{var p=JsonUtility.FromJson<Package>(File.ReadAllText(config));HostPackage=p.role=="Unified"||p.role=="Host";Message=Friendly("idle");}
        catch{Fail("dependency-error");}
    }
    static string Quote(string text)=>"\""+text.Replace("\"","\\\"")+"\"";
    void StartSupervisor()
    {
        if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("PNL_MCP_HOST_KEY")))
        {var bytes=new byte[32];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(bytes);Environment.SetEnvironmentVariable("PNL_MCP_HOST_KEY",BitConverter.ToString(bytes).Replace("-",""));}
        session=Path.Combine(Application.persistentDataPath,"Deployment",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(session);
        var parent=Process.GetCurrentProcess();string exe="PNL.ServiceHost";
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        exe+=".exe";
#endif
        supervisor=Process.Start(new ProcessStartInfo{FileName=Path.Combine(root,"Runtime/Services",exe),Arguments=parent.Id+" "+parent.StartTime.ToUniversalTime().Ticks+" "+Path.GetFileName(session)+" "+Quote(session),WorkingDirectory=session,UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden});
    }
    void RequestServices(bool host,bool enabled=true)
    {
        requestedHost=host;active=enabled;revision++;state=null;Failed=false;Busy=enabled;requestedAt=Time.realtimeSinceStartupAsDouble;
        string tmp=Path.Combine(session,"request.tmp"),path=Path.Combine(session,"request.json");
        File.WriteAllText(tmp,JsonUtility.ToJson(new Request{revision=revision,host=host,active=enabled}));
        if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
        Message=Friendly(!enabled?"idle":host?"preparing-PoliticalAI":"preparing-STT");
    }
    void Update()
    {
        if(!Packaged||disposed||!active||Time.unscaledTime<nextPoll)return;nextPoll=Time.unscaledTime+.5f;
        try{
            string path=Path.Combine(session??"","status.json");
            if(File.Exists(path)){var incoming=JsonUtility.FromJson<Snapshot>(File.ReadAllText(path));if(incoming.revision==revision){state=incoming;Failed=state.failed;Message=Friendly(state.code);Busy=!Failed&&!(requestedHost?state.hostReady:state.sttReady);}}
            if(supervisor==null||supervisor.HasExited){if(!Failed)Fail("dependency-error");}
            else if(Busy&&Time.realtimeSinceStartupAsDouble-requestedAt>310)Fail("startup-timeout");
        }catch{if(Busy&&Time.realtimeSinceStartupAsDouble-requestedAt>310)Fail("startup-timeout");}
    }
    public async Task<bool> Ensure(bool host)
    {
        if(!Packaged)return true;if(disposed)return false;
        if(host&&!HostPackage){Fail("client-package");return false;}
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        if(!Application.HasUserAuthorization(UserAuthorization.Microphone)){
            var permission=Application.RequestUserAuthorization(UserAuthorization.Microphone);
            while(!disposed&&!permission.isDone)await Task.Delay(100);
            if(disposed)return false;
        }
        if(!Application.HasUserAuthorization(UserAuthorization.Microphone)){Fail("microphone-permission");return false;}
        if(Microphone.devices.Length==0){Fail("microphone-missing");return false;}
#endif
        try{
            if(supervisor==null||supervisor.HasExited){supervisor?.Dispose();StartSupervisor();state=null;}
            if(!active||host!=requestedHost||Failed||state==null||!(host?state.hostReady:state.sttReady))RequestServices(host);
        }catch{Fail("dependency-error");return false;}
        int request=revision;
        while(!disposed&&active&&Busy&&revision==request)await Task.Delay(100);
        return !disposed&&active&&revision==request&&!Failed&&state!=null&&(host?state.hostReady:state.sttReady);
    }
    public async void Retry(){if(!Busy)await Ensure(requestedHost);}
    public void ReturnToMenu(){if(!Packaged||disposed)return;try{if(supervisor!=null&&!supervisor.HasExited)RequestServices(false,false);}catch{}active=false;Busy=false;Failed=false;Message=Friendly("idle");}
    void Fail(string code){Busy=false;Failed=true;Message=Friendly(code);}
    public static string Friendly(string code)
    {
        if(code=="idle")return "Ev Sahibi veya Katıl seçerek devam edin.";
        if(code=="microphone-permission")return "Mikrofon izni gerekli. Sistem Ayarları > Gizlilik ve Güvenlik > Mikrofon bölümünden oyuna izin verip tekrar deneyin.";
        if(code=="microphone-missing")return "Mikrofon bulunamadı. Mikrofon bağlayıp tekrar deneyin.";
        if(code=="ready-host")return "Mikrofon ve yapay zekâ hazır.";
        if(code=="ready-client")return "Mikrofon konuşma hizmeti hazır.";
        if(code=="already-running")return "Oyun zaten açık. Diğer pencereyi kapatıp tekrar deneyin.";
        if(code=="client-package")return "Oda kurmak için Ev Sahibi paketini açın. Bu paket odaya katılabilir.";
        if(code=="openai_key_missing")return "Ev Sahibi için OPENAI_API_KEY gerekli. Windows: ortam değişkenini ayarlayıp oyunu yeniden açın. macOS: anahtarı uygulamanın başlatıldığı ortama tanımlayın. Ayrıntılar paket kılavuzunda. Katıl seçeneği anahtar istemez.";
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
