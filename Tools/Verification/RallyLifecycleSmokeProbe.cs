using System;
using System.Collections;
using System.IO;
using System.Reflection;
using Fusion;
using UnityEngine;

// Isolated verification only: two fresh Host sessions, then launcher destruction.
public sealed class RallyLifecycleSmokeProbe : MonoBehaviour
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    string output; FusionLauncher launcher;
    static string Arg(string name) { var a=Environment.GetCommandLineArgs(); int i=Array.IndexOf(a,name); return i<0?null:a[i+1]; }
    static object Field(object o,string n) => o.GetType().GetField(n,Hidden).GetValue(o);
    void Call(string name,params object[] args) => typeof(FusionLauncher).GetMethod(name,Hidden).Invoke(launcher,args);
    void Write(string s) => File.AppendAllText(output,s+"\n");
    void Require(bool ok,string s) { if(!ok) { Write("FAIL "+s); Application.Quit(1); throw new Exception(s); } }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { if(Arg("-lifecycleOutput")!=null) new GameObject("REMOVABLE LIFECYCLE FIXTURE").AddComponent<RallyLifecycleSmokeProbe>(); }
    IEnumerator Start()
    {
        output=Arg("-lifecycleOutput"); launcher=FindFirstObjectByType<FusionLauncher>();
        Write("Version "+RallyBuildInfo.Label+"; no microphone, STT inference or Ollama.");
        yield return null;
        // Synthetic segment conversion only, never records or writes audio.
        var samples=new float[16000*61];
        TranscriptAudio.Wav(samples,1,16000,0,16000*17); // JIT warmup
        var watch=System.Diagnostics.Stopwatch.StartNew();
        int bytes=0;
        for(int i=0;i<10;i++) { var wav=TranscriptAudio.Wav(samples,1,16000,0,16000*17); bytes=wav.Length; Array.Clear(wav,0,wav.Length); }
        watch.Stop(); Array.Clear(samples,0,samples.Length);
        Write("SYNTHETIC_WAV 17s/16000Hz/mono meanMs="+(watch.Elapsed.TotalMilliseconds/10)+" outputBytes="+bytes+" captureArrayBytes="+(samples.Length*4));
        for(int round=0;round<3;round++)
        {
            float idleDeadline=Time.realtimeSinceStartup+15;
            while (((bool)Field(launcher,"connecting") || (bool)Field(launcher,"stopping")) && Time.realtimeSinceStartup<idleDeadline) yield return null;
            Require(!(bool)Field(launcher,"connecting") && !(bool)Field(launcher,"stopping"),"Launcher still busy before fresh session");
            typeof(FusionLauncher).GetField("roomName",Hidden).SetValue(launcher,"Lifecycle-"+Guid.NewGuid().ToString("N").Substring(0,12));
            Call("StartConnection",GameMode.Host); float deadline=Time.realtimeSinceStartup+45;
            NetworkRunner runner;
            do { yield return null; runner=Field(launcher,"runner") as NetworkRunner; }
            while((runner==null || !runner.IsRunning || runner.IsSceneManagerBusy || (bool)Field(launcher,"connecting")) && Time.realtimeSinceStartup<deadline);
            Require(runner!=null && runner.IsRunning && !runner.IsSceneManagerBusy,"Host scene startup");
            Require(runner.transform.parent==null && runner.GetComponent<RallySessionLink>()?.Launcher==launcher,"Runner ownership");
            Require(FindObjectsByType<NetworkRunner>(FindObjectsSortMode.None).Length==1,"Duplicate runner");
            Require(launcher.Arena!=null,"Arena absent");
            if(round<2) Call("LeaveSession"); else Destroy(launcher.gameObject);
            deadline=Time.realtimeSinceStartup+15;
            while(FindObjectsByType<NetworkRunner>(FindObjectsSortMode.None).Length!=0 && Time.realtimeSinceStartup<deadline) yield return null;
            yield return null;
            Require(FindObjectsByType<NetworkRunner>(FindObjectsSortMode.None).Length==0,"Orphan runner after cleanup");
            Require(FindObjectsByType<RallyArena>(FindObjectsSortMode.None).Length==0,"Orphan arena after cleanup");
            if(round<2) Require(launcher!=null && ((Camera)Field(launcher,"menuCamera")).enabled,"Menu/camera not preserved");
            Write("PASS "+(round<2?"fresh session "+round+" leave/menu/runner/arena cleanup":"launcher destruction cleans root runner and arena"));
        }
        Write("PASS lifecycle regression"); Application.Quit(0);
    }
}
