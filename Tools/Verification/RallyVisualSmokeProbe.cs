using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Fusion;
using Newtonsoft.Json;
using UnityEngine;

// TEST BUILD ONLY. Real Fusion peers; controlled public reactions and accelerated setup. No AI inference.
public sealed class RallyVisualSmokeProbe : MonoBehaviour
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    FusionLauncher launcher; MatchController match; NetworkRunner runner;
    string role,folder,mode,phase,original; float began,entered; bool done,leaving;
    int voiceFrames; string protectedState; bool restarting; int actionTick; float completedAt;
    readonly HashSet<string> once=new HashSet<string>();
    readonly Dictionary<int,string> finalized=new Dictionary<int,string>();
    static string Arg(string n){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,n);return i<0?null:a[i+1];}
    static object Field(object o,string n)=>o.GetType().GetField(n,Hidden|BindingFlags.Public).GetValue(o);
    static void Field(object o,string n,object v)=>o.GetType().GetField(n,Hidden|BindingFlags.Public).SetValue(o,v);
    static object Call(object o,string n,params object[] a)=>o.GetType().GetMethod(n,Hidden).Invoke(o,a);
    void Set(string n,object v)=>typeof(MatchController).GetProperty(n).SetValue(match,v);
    void Require(bool ok,string s){if(!ok)throw new Exception(s);}
    void Write(string s)=>File.AppendAllText(Path.Combine(folder,role+"-result.txt"),s+"\n");
    bool Once(string s)=>once.Add(s);
    void Publish(string path,string value)
    {
        if(File.Exists(path))return;
        string temporary=path+"."+role+".tmp";
        File.WriteAllText(temporary,value);File.Move(temporary,path);
    }
    Dictionary<int,RallyCityVoteSnapshot> Votes=>(Dictionary<int,RallyCityVoteSnapshot>)Field(match,"cityVoteSnapshots");
    Dictionary<int,AdjustedCityResult> Adjusted=>(Dictionary<int,AdjustedCityResult>)Field(match,"adjustedCityResults");
    string Fingerprint()=>JsonConvert.SerializeObject(new {votes=Votes.OrderBy(p=>p.Key).Select(p=>new{p.Key,p.Value.CityId,p.Value.Population,p.Value.FirstVotes,p.Value.SecondVotes,a=Enumerable.Range(0,100).Select(p.Value.Allegiance).ToArray()}),progress=typeof(RallyPoliticalProgress).GetFields(Hidden).Where(f=>f.Name!="Balances").ToDictionary(f=>f.Name,f=>f.GetValue(Field(match,"politicalProgress"))),first=match.FirstOverall,second=match.SecondOverall});
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){if(Arg("-visualRole")!=null)new GameObject("REMOVABLE VISUAL FIXTURE").AddComponent<RallyVisualSmokeProbe>();}
    void Start()
    {
        role=Arg("-visualRole");folder=Arg("-visualOutput");mode=Arg("-visualMode");began=Time.realtimeSinceStartup;
        Application.runInBackground=true;Application.targetFrameRate=60;QualitySettings.vSyncCount=0;
        launcher=FindFirstObjectByType<FusionLauncher>();Field(launcher,"playerName",role=="host"?"\u00c7a\u011fr\u0131 \u0130pek":"\u00d6zg\u00fcr \u015eule");Field(launcher,"roomName",Arg("-visualRoom"));
        Write("CONTROLLED visual fixture: two local Fusion peers, 100 public reactions; 60fps cap/vsync off; no physical microphone/STT/Ollama.");
        Call(launcher,"StartConnection",role=="host"?GameMode.Host:GameMode.Client);
    }
    void Update(){if(!done)try{Check();}catch(Exception e){Finish(false,e.ToString());}}
    void Check()
    {
        Require(Time.realtimeSinceStartup-began<100,"Fixture deadline");
        runner=Field(launcher,"runner") as NetworkRunner;
        if(runner==null||!runner.IsRunning)return;
        if(match==null){match=runner.GetAllBehaviours<MatchController>().FirstOrDefault();if(match==null)return; if(role=="host"){match.Evaluator.enabled=false;Call(match.Evaluator,"StopRequests");}}
        if(!match.IsUsable)return;
        if(match.Phase==MatchPhase.Cancelled)
        {
            Require(role=="host"&&File.Exists(Path.Combine(folder,"client-left")),"Unexpected cancellation: "+match.CancellationReason);
            Require(match.ElectionWinner==PlayerRef.None&&!match.PhaseTimer.IsRunning&&Fingerprint()==original,"Disconnect mutated campaign");
            Finish(true,"Disconnect cancels; immutable campaign preserved");return;
        }
        if(role=="client")Require(Votes.Count==0&&Adjusted.Count==0&&Field(match,"phoneLedger")==null,"Private data leak");
        if(match.Phase==MatchPhase.Lobby){if(role=="host")Call(match,"ReportAIReadiness",true,"CONTROLLED");if(match.CanSetReady(runner.LocalPlayer)&&!match.ReadyFor(runner.LocalPlayer))match.SetLocalReady(true);return;}
        string key=match.Phase.ToString();
        if(phase!=key){phase=key;entered=Time.realtimeSinceStartup;Write("PHASE "+key+" tick="+runner.Tick.Raw+" deadline="+match.PhaseTimer.TargetTick);}
        float age=Time.realtimeSinceStartup-entered;
        if(role=="host"&&(match.Phase==MatchPhase.StartingCountdown||match.Phase==MatchPhase.CityPreparation)&&Once(key))Set("PhaseTimer",TickTimer.CreateFromTicks(runner,2));
        if(match.Phase!=MatchPhase.RallySpeech)return;
        var crowd=match.GetComponent<RallyCrowdRenderer>();Require(crowd.VisibleSpectators==100,"Not 100 spectators");
        Require(runner.TryGetPlayerObject(runner.LocalPlayer,out var own)&&own.InputAuthority==runner.LocalPlayer,"Owner avatar missing");
        if(Once("avatar")){
            Call(launcher,"ReleaseGameplayInput");
            Require(!own.transform.Find("Visible Avatar").GetComponent<Renderer>().enabled,"Owner body obstructs FPS camera");
            if(mode!="baseline") {
                Require(crowd.UsesImportedModels && crowd.ImportedDrawCalls>0 && crowd.ImportedDrawCalls<=36,"Imported crowd not rendered");
                Require(FindObjectsByType<Animator>(FindObjectsSortMode.None).Length==0,"Runtime Animator added");
                Require(own.GetComponents<NetworkBehaviour>().Length==2,"Player network architecture changed");
            }
            Write("PASS owned avatar hidden / original two movement network behaviours; imported="+crowd.UsesImportedModels+" draws="+crowd.ImportedDrawCalls);
        }
        if(age>.5f&&Once("fps"))Call(launcher,"ToggleInteractiveUI");
        if(role=="host")for(int i=0;i<100;i++)match.AudienceVisuals.Set(i,(byte)((int)(age/7)%3 | (age>14?4:0)));
        int sample=(int)(age/7);
        if(sample>=3)
        {
            if(Once("done")){Flush();Capture("rally-final");Publish(Path.Combine(folder,role+"-measured"),"ok");Write("PASS 100 spectators, idle/negative/positive reactions, same ownership; no AI campaign");}
            if(File.Exists(Path.Combine(folder,"host-measured"))&&File.Exists(Path.Combine(folder,"client-measured"))&&age>22)Finish(true,"Visual scope complete");
            return;
        }
        if(sample!=measureStage){Flush();measureStage=sample;frames.Clear();crowdTimes.Clear();gcStart=GC.CollectionCount(0);}
        if(age%7>1&&age%7<6){frames.Add(Time.unscaledDeltaTime*1000);crowdTimes.Add(crowd.LastRenderCpuMs);}
        if(age%7>5&&Once("capture"+sample))Capture("reaction-"+sample);
    }
    int measureStage=-1,gcStart;
    readonly System.Collections.Generic.List<double> frames=new System.Collections.Generic.List<double>();
    readonly System.Collections.Generic.List<double> crowdTimes=new System.Collections.Generic.List<double>();
    void Flush()
    {
        if(frames.Count==0)return;
        var sorted=frames.OrderBy(v=>v).ToArray();
        var data=new {stage=measureStage,samples=frames.Count,fps=1000/frames.Average(),meanMs=frames.Average(),p95Ms=sorted[(int)((sorted.Length-1)*.95)],maxMs=sorted.Last(),crowdCpuMs=crowdTimes.Average(),gc0=GC.CollectionCount(0)-gcStart,managedBytes=UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong(),gpu=SystemInfo.graphicsDeviceName,cpu=SystemInfo.processorType,width=Screen.width,height=Screen.height,importedDrawCalls=match.GetComponent<RallyCrowdRenderer>().ImportedDrawCalls};
        File.AppendAllText(Path.Combine(folder,role+"-metrics.jsonl"),JsonConvert.SerializeObject(data)+"\n");frames.Clear();crowdTimes.Clear();
    }

    void Capture(string name){ScreenCapture.CaptureScreenshot(Path.Combine(folder,role+"-"+name+".png"));Write("CAPTURE "+name+" "+Screen.width+"x"+Screen.height);}
    void Leave(){if(leaving)return;leaving=true;Publish(Path.Combine(folder,"client-left"),"ok");Call(launcher,"LeaveSession");}
    void Finish(bool pass,string reason){if(done)return;done=true;Write((pass?"PASS ":"FAIL ")+reason);Application.Quit(pass?0:1);}
}
