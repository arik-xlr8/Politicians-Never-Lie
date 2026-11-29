using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Fusion;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Profiling;

// Isolated measurement builds only. Never copy into deliverable Assets.
public sealed class RallyPerformanceSmokeProbe : MonoBehaviour
{
    static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    static RallyPerformanceSmokeProbe instance;
    FusionLauncher launcher; MatchController match; NetworkRunner runner;
    string role, folder; float speechAt = -1; int stage = -1, visualSecond = -1;
    readonly List<double> frames = new List<double>(4096);
    readonly FrameTiming[] timing = new FrameTiming[1];
    double uiMs, uiBytes, crowdMs, crowdMax, gpuMs; int uiCalls, gpuSamples, gcStart;
    long memoryStart; bool measuring, flushed, ownershipChecked;
    static string Arg(string name) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a,name); return i < 0 ? null : a[i+1]; }
    static object Field(object o,string name) => o.GetType().GetField(name,Hidden).GetValue(o);
    static void Call(object o,string name,params object[] args) => o.GetType().GetMethod(name,Hidden).Invoke(o,args);
    void Write(object value) => File.AppendAllText(Path.Combine(folder,role+"-performance.jsonl"),JsonConvert.SerializeObject(value)+"\n");
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { if(Arg("-cityReadyRole") != null) new GameObject("REMOVABLE PERFORMANCE FIXTURE").AddComponent<RallyPerformanceSmokeProbe>(); }
    void Start()
    {
        instance=this; role=Arg("-cityReadyRole"); folder=Arg("-cityReadySignals"); launcher=FindFirstObjectByType<FusionLauncher>();
        QualitySettings.vSyncCount=0; Application.targetFrameRate=60;
        Write(new {kind="conditions",cpu=SystemInfo.processorType,gpu=SystemInfo.graphicsDeviceName,ramMB=SystemInfo.systemMemorySize,
            width=Screen.width,height=Screen.height,development=Debug.isDebugBuild,targetFPS=60,vsync=0,
            load="Two local peers; synthetic UI/results/reactions; no microphone, STT inference or Ollama; 100 NPCs"});
    }
    public static void ObserveUI(double ms,long bytes)
    { if(instance!=null && instance.measuring) { instance.uiMs+=ms; instance.uiBytes+=bytes; instance.uiCalls++; } }
    void LateUpdate()
    {
        runner=Field(launcher,"runner") as NetworkRunner;
        if(runner==null || !runner.IsRunning) return;
        match=runner.GetAllBehaviours<MatchController>().FirstOrDefault();
        if(match==null || !match.IsUsable || match.CurrentCityIndex!=0) return;
        if(match.Phase!=MatchPhase.RallySpeech) { if(measuring) Flush(); return; }
        if (!ownershipChecked)
        {
            if (runner.transform.parent != null || runner.GetComponent<RallySessionLink>()?.Launcher != launcher ||
                Field(launcher,"localPlayer") == null || runner.IsSceneManagerBusy)
                throw new Exception("Runner root/owner/scene/local presentation initialization failed.");
            ownershipChecked=true;
            Write(new {kind="ownership",rootRunner=true,sceneReady=true,localPlayerAttached=true,version=RallyBuildInfo.Label});
        }
        if(speechAt<0) speechAt=Time.realtimeSinceStartup;
        float age=Time.realtimeSinceStartup-speechAt;
        int second=(int)age;
        if(runner.IsServer && second!=visualSecond)
        {
            visualSecond=second;
            for(int i=0;i<100;i++) match.AudienceVisuals.Set(i,(byte)((i+second)%3));
        }
        // Existing HUD fixture exercises privacy/panels first. Measure stable frames later.
        int next=age<20 ? -1 : Math.Min(3,(int)((age-20)/8));
        if(next<0 || next>2) { if(measuring) Flush(); return; }
        if(next!=stage)
        {
            if(measuring) Flush(); stage=next; flushed=false;
            Call(launcher,"SelectPanel",next==1 ? RallyHudPanel.Overall : RallyHudPanel.None);
            if(next==2) typeof(FusionLauncher).GetField("showDebug",Hidden).SetValue(launcher,true);
        }
        float inStage=age-20-next*8;
        if(inStage<1 || inStage>=7) { if(measuring) Flush(); return; }
        if(!measuring && !flushed)
        {
            measuring=true; frames.Clear(); uiMs=uiBytes=crowdMs=crowdMax=gpuMs=0; uiCalls=gpuSamples=0;
            gcStart=GC.CollectionCount(0); memoryStart=Profiler.GetMonoUsedSizeLong();
        }
        if(!measuring) return;
        var crowd=match.GetComponent<RallyCrowdRenderer>();
        if(crowd.VisibleSpectators!=100) throw new Exception("Performance sample missing 100 NPCs.");
        frames.Add(Time.unscaledDeltaTime*1000); crowdMs+=crowd.LastRenderCpuMs; crowdMax=Math.Max(crowdMax,crowd.LastRenderCpuMs);
        FrameTimingManager.CaptureFrameTimings();
        if(FrameTimingManager.GetLatestTimings(1,timing)>0 && timing[0].gpuFrameTime>0) { gpuSamples++; gpuMs+=timing[0].gpuFrameTime; }
    }
    void Flush()
    {
        measuring=false; flushed=true; if(frames.Count==0) return;
        var sorted=frames.OrderBy(x=>x).ToArray(); double mean=frames.Average();
        Write(new {kind="measurement",panel=new[]{"HUD","Overall","Debug"}[stage],samples=frames.Count,seconds=frames.Sum()/1000,
            fps=1000/mean,meanMs=mean,p95Ms=sorted[(int)((sorted.Length-1)*.95)],maxMs=sorted.Last(),spikesOver33=frames.Count(x=>x>33.333),
            gc0=GC.CollectionCount(0)-gcStart,managedStart=memoryStart,managedEnd=Profiler.GetMonoUsedSizeLong(),
            uiCalls,uiMeanMs=uiCalls==0?0:uiMs/uiCalls,uiAllocatedBytesPerCall=uiBytes==0?(double?)null:uiBytes/uiCalls,
            crowdMeanMs=crowdMs/frames.Count,crowdMaxMs=crowdMax,gpuSamples,gpuMeanMs=gpuSamples==0?(double?)null:gpuMs/gpuSamples});
        ScreenCapture.CaptureScreenshot(Path.Combine(folder,role+"-performance-"+stage+".png"));
    }
}
