using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Fusion;
using Fusion.Sockets;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Profiling;
using Unity.Profiling;

// ISOLATED PROFILING BUILD ONLY. No files from this driver ship in deliverables.
public sealed class FinalPerformanceSmokeProbe : MonoBehaviour, INetworkRunnerCallbacks
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static FinalPerformanceSmokeProbe instance;
    public static string Arg(string n){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,n);return i<0?null:a[i+1];}
    static object Get(object o,string n)=>o.GetType().GetField(n,Flags).GetValue(o);
    static void Put(object o,string n,object v)=>o.GetType().GetField(n,Flags).SetValue(o,v);
    static object Call(object o,string n,params object[] a)=>o.GetType().GetMethod(n,Flags).Invoke(o,a);
    void Set(string n,object v)=>typeof(MatchController).GetProperty(n).SetValue(match,v);
    FusionLauncher launcher;NetworkRunner runner;MatchController match;
    string role,folder;int stage=-1,configured=-1,reaction=-1;float entered,began,nextPoll;bool done,flushed,measuring,connected,ready,hostPublished;
    int gcStart;long memoryStart;bool allocationSupported;double windowUnixMs;float maxTransition;
    readonly List<double>[] samples=Enumerable.Range(0,9).Select(_=>new List<double>(65536)).ToArray();
    readonly double[] sectionMs=new double[8],sectionMax=new double[8];readonly long[] sectionBytes=new long[8],sectionCalls=new long[8];
    readonly FrameTiming[] frameTiming=new FrameTiming[1];
    ProfilerRecorder gc,draws,batches,main,render;
    static readonly string[] names={"main_menu","lobby","preparation_100","stage_counter","reactions_100","evaluation_pending","notebook","transcript_popup","city_2","city_3","city_4","city_5","election_counting_tv","confidential_phone","balcony_100","warehouse","fall","win","menu_after"};
    static readonly string[] sectionNames={"OnGUI","Launcher.Update","Crowd.LateUpdate","Politician.LateUpdate","Audio.Update","TV.Present","Microphone.Update","Fall.LateUpdate"};
    public struct Scope:IDisposable {
        int section;long start,bytes;
        public Scope(int n){section=n;start=System.Diagnostics.Stopwatch.GetTimestamp();bytes=GC.GetAllocatedBytesForCurrentThread();}
        public void Dispose(){if(instance==null||!instance.measuring)return;double ms=(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/System.Diagnostics.Stopwatch.Frequency;instance.sectionMs[section]+=ms;instance.sectionMax[section]=Math.Max(instance.sectionMax[section],ms);instance.sectionBytes[section]+=GC.GetAllocatedBytesForCurrentThread()-bytes;instance.sectionCalls[section]++;}
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){if(Arg("-perfRole")!=null)new GameObject("REMOVABLE PERFORMANCE DRIVER").AddComponent<FinalPerformanceSmokeProbe>();}
    void Write(object o)=>File.AppendAllText(Path.Combine(folder,role+"-profile.jsonl"),JsonConvert.SerializeObject(o)+"\n");
    void Start(){
        instance=this;role=Arg("-perfRole");folder=Arg("-perfOutput");began=Time.realtimeSinceStartup;
        Application.runInBackground=true;Application.targetFrameRate=SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null?60:-1;QualitySettings.vSyncCount=0;
        launcher=FindFirstObjectByType<FusionLauncher>();Put(launcher,"playerName",role=="host"?"Profil Host":"Profil Client");Put(launcher,"roomName",Arg("-perfRoom"));
        gc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame",1);draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count",1);batches=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Batches Count",1);
        main=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread",1);render=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Render Thread",1);
        long allocated=GC.GetAllocatedBytesForCurrentThread();var allocationProbe=new byte[1024];GC.KeepAlive(allocationProbe);allocationSupported=GC.GetAllocatedBytesForCurrentThread()>allocated;
        Write(new{kind="conditions",allocationSupported,version=RallyBuildInfo.Version,development=Debug.isDebugBuild,cpu=SystemInfo.processorType,gpu=SystemInfo.graphicsDeviceName,width=Screen.width,height=Screen.height,cap=Application.targetFrameRate,vsync=QualitySettings.vSyncCount,frameTiming=FrameTimingManager.IsFeatureEnabled(),gcRecorder=gc.Valid,drawRecorder=draws.Valid,batchRecorder=batches.Valid,mainRecorder=main.Valid,renderRecorder=render.Valid,diagnosticMovement=Arg("-perfDiagnostic")=="yes",workload="One rendered peer plus one headless local Fusion peer; controlled states; no physical microphone/STT; external AI load recorded separately if requested"});
        if(role=="host")Advance(0);
    }
    void Advance(int n){File.WriteAllText(Path.Combine(folder,"stage.txt"),n.ToString());Enter(n);}
    void Enter(int n){if(stage>=0&&!flushed)Flush();stage=n;entered=Time.realtimeSinceStartup;configured=-1;flushed=measuring=false;maxTransition=0;foreach(var a in samples)a.Clear();Array.Clear(sectionMs,0,8);Array.Clear(sectionMax,0,8);Array.Clear(sectionBytes,0,8);Array.Clear(sectionCalls,0,8);Write(new{kind="stage",stage=names[n],time=entered});}
    void Update(){if(done)return;try{Step();}catch(Exception e){Write(new{kind="FAIL",error=e.ToString()});done=true;Application.Quit(1);}}
    void Step(){
        if(Time.realtimeSinceStartup-began>420)throw new Exception("Profiling deadline");
        if(role=="client"&&Time.unscaledTime>=nextPoll){nextPoll=Time.unscaledTime+.2f;string p=Path.Combine(folder,"stage.txt");if(File.Exists(p)){int n=int.Parse(File.ReadAllText(p));if(n!=stage)Enter(n);}}
        if(stage<0)return;float age=Time.realtimeSinceStartup-entered;
        if(stage==0){if(role=="host"&&age>12)Advance(1);return;}
        if(!connected){if(role=="client"&&!File.Exists(Path.Combine(folder,"host-connected")))return;connected=true;Call(launcher,"StartConnection",role=="host"?GameMode.Host:GameMode.Client);}
        runner=Get(launcher,"runner") as NetworkRunner;
        if(stage==18){if(runner==null)match=null;if(runner!=null&&runner.IsRunning&&Get(launcher,"completedMatch")!=null)Call(launcher,"ReturnToMainMenu");if(age>10){Flush();Write(new{kind="PASS",result="Profile complete",managedAfter=Profiler.GetMonoUsedSizeLong(),runners=FindObjectsByType<NetworkRunner>(FindObjectsSortMode.None).Length,warehouses=FindObjectsByType<RallyWarehouse>(FindObjectsSortMode.None).Length});done=true;Application.Quit();}return;}
        if(runner==null||!runner.IsRunning)return;
        if(role=="host"&&!hostPublished){File.WriteAllText(Path.Combine(folder,"host-connected"),"ready");hostPublished=true;}
        if(match==null){match=runner.GetAllBehaviours<MatchController>().FirstOrDefault();if(match==null)return;if(Arg("-perfDiagnostic")=="yes")runner.AddCallbacks(this);var mic=launcher.GetComponent<RallyMicrophone>();mic.StopCaptureAndDiscard();mic.enabled=false;if(role=="host"){match.Evaluator.enabled=false;Call(match.Evaluator,"StopRequests");Call(match,"ReportAIReadiness",true,"CONTROLLED");}}
        if(!match.IsUsable)return;if(match.Phase==MatchPhase.Cancelled)throw new Exception("Unexpected cancellation "+match.CancellationReason);
        if(stage==1){
            if(runner.ActivePlayers.Count()!=2||!match.HasDisplayName(match.PlayerOne)||!match.HasDisplayName(match.PlayerTwo)){entered=Time.realtimeSinceStartup;return;}
            if(age>12){if(!ready){ready=true;match.SetLocalReady(true);}if(role=="host"&&match.Phase==MatchPhase.StartingCountdown){Set("PhaseTimer",TickTimer.CreateFromTicks(runner,2));Advance(2);}}return;
        }
        if(configured!=stage&&Configure())configured=stage;
        if(configured!=stage){entered=Time.realtimeSinceStartup;return;}
        if(stage==4&&role=="host"&&(int)age!=reaction){reaction=(int)age;for(int i=0;i<100;i++)match.AudienceVisuals.Set(i,(byte)((i+reaction)%3));}
        if(stage==13&&age>1&&!match.PhoneInUseFor(runner.LocalPlayer)){match.UseLocalPhone(true);Put(launcher,"phoneOpenRequested",true);}
        if(stage==16){if(role=="host"&&match.Phase==MatchPhase.MatchComplete)Advance(17);return;}
        if(stage==17){if(age>12&&match.CanReturnFromComplete){Call(launcher,"ReturnToMainMenu");if(role=="host")Advance(18);}return;}
        if(role=="host"&&age>12)Advance(stage+1);
    }
    bool Configure(){
        if(stage==2){if(match.Phase!=MatchPhase.CityPreparation)return false;if(role=="host")Set("PhaseTimer",TickTimer.CreateFromSeconds(runner,120));return true;}
        if(stage==3){if(role=="host"&&match.Phase==MatchPhase.CityPreparation)Set("PhaseTimer",TickTimer.CreateFromTicks(runner,1));if(match.Phase!=MatchPhase.RallySpeech)return false;if(role=="host"){Set("SpeechDeadline",TickTimer.CreateFromSeconds(runner,120));Set("PhaseTimer",match.SpeechDeadline);}return true;}
        if(stage==4)return true;
        if(stage==5){if(role=="host")Call(match,"ReportAIState","Evaluation pending");return true;}
        if(stage==6){
            var history=(List<RallyEvaluationView>)Get(match,"ownEvaluationHistory");
            if(history.Count==0){for(int i=0;i<6;i++)history.Add(new RallyEvaluationView{player=runner.LocalPlayer.PlayerId,city=0,speech=i,startTick=match.SpeechStartTick,role=i%2==0?"Speaker":"Counterpropagandist",final=true,status="Complete",quality=75,criteria=new[]{75,70,80,75,75},ideology=new[]{20,40,60,30,70,10},summary="CONTROLLED presentation fixture",reasons=Enumerable.Repeat("CONTROLLED textual evidence",6).ToArray(),text=string.Concat(Enumerable.Repeat("Yerel test: egitim, ulasim ve seffaf yonetim icin somut planlarimizi paylasiyoruz. ",40))});}
            Call(launcher,"SelectPanel",RallyHudPanel.SpeechResults);Put(launcher,"historyCity",0);Put(launcher,"historyOrdinal",0);Put(launcher,"historyCounter",false);return true;
        }
        if(stage==7){Call(launcher,"OpenSpeechDetail",true);return true;}
        if(stage>=8&&stage<=11){
            int city=stage-7;
            if(role=="host"&&match.CurrentCityIndex<city){Set("CompletedCities",city);Set("Phase",MatchPhase.CityReadyCountdown);Set("CityPlayerOneReady",(NetworkBool)true);Set("CityPlayerTwoReady",(NetworkBool)true);Set("PhaseTimer",TickTimer.CreateFromTicks(runner,-1));Call(match,"BeginCity",city);Set("PhaseTimer",TickTimer.CreateFromSeconds(runner,120));}
            if(match.CurrentCityIndex!=city)return false;Call(launcher,"SelectPanel",RallyHudPanel.None);return true;
        }
        if(stage==12){
            if(role=="host"&&match.Phase==MatchPhase.CityPreparation){SeedVotes();Set("CompletedCities",5);Set("Phase",MatchPhase.ElectionNightPending);Call(match,"BeginElectionNight");}
            if(match.Phase!=MatchPhase.ElectionCounting)return false;Call(launcher,"SelectPanel",RallyHudPanel.None);Call(launcher,"EnterGameplayInput");return true;
        }
        if(stage==13){if(role=="host"&&match.Phase==MatchPhase.ElectionCounting){Set("PhaseTimer",TickTimer.CreateFromTicks(runner,1));}if(match.Phase!=MatchPhase.PhoneSpending)return false;return true;}
        if(stage==14){
            if(role=="host"&&match.Phase!=MatchPhase.VictoryAnnouncement&&match.Phase!=MatchPhase.BalconySpeech){Set("FirstPhoneInUse",(NetworkBool)false);Set("SecondPhoneInUse",(NetworkBool)false);SeedWinner();}
            if(role=="host"&&match.Phase==MatchPhase.VictoryAnnouncement)Set("PhaseTimer",TickTimer.CreateFromTicks(runner,1));
            if(match.Phase!=MatchPhase.BalconySpeech)return false;Call(launcher,"SelectPanel",RallyHudPanel.None);return true;
        }
        if(stage==15){if(match.Phase==MatchPhase.BalconySpeech){if(runner.LocalPlayer==match.ElectionWinner)match.EndLocalSpeech();return false;}return match.Phase==MatchPhase.WarehouseInteraction;}
        if(stage==16){if(role=="host"&&match.Phase==MatchPhase.WarehouseInteraction){runner.TryGetPlayerObject(match.ElectionWinner,out var actor);actor.GetComponent<NetworkCharacterController>().Teleport(RallyWarehouse.InteractionPoint+Vector3.back,Quaternion.identity);match.ActivateLocalWarehouse();}return match.Phase==MatchPhase.WarehouseAction||match.Phase==MatchPhase.MatchComplete;}
        if(stage==17)return match.Phase==MatchPhase.MatchComplete;
        return true;
    }
    void SeedVotes(){var votes=(Dictionary<int,RallyCityVoteSnapshot>)Get(match,"cityVoteSnapshots");for(int i=0;i<5;i++)if(!votes.ContainsKey(i))votes.Add(i,new RallyCityVoteSnapshot(match.Cities[i].CityId,match.Cities[i].Voters,60,Enumerable.Range(0,100).Select(n=>n<60?0:1).ToArray()));}
    void SeedWinner(){SeedVotes();for(int i=0;i<5;i++){var c=match.Cities[i];int a=c.Voters*60/100;match.ElectionResults.Set(i,new ElectionFinalResult{Revealed=true,CityId=c.CityId,Population=c.Voters,BeforeFirst=a,FinalFirst=a,FinalSecond=c.Voters-a,Winner=match.PlayerOne,Method=1});}Set("FirstCitiesWon",5);Set("SecondCitiesWon",0);Set("FinalizedElectionCities",5);Set("ElectionWinner",match.PlayerOne);Set("Phase",MatchPhase.ElectionNightComplete);Call(match,"AnnounceVictory");}
    void LateUpdate(){
        if(done||stage<0)return;float age=Time.realtimeSinceStartup-entered;double dt=Time.unscaledDeltaTime*1000;
        if(age<2)maxTransition=Math.Max(maxTransition,(float)dt);
        bool window=age>=2&&age<10&&(stage<2||stage==18||configured==stage);
        if(stage==1&&(match==null||!match.IsUsable||runner.ActivePlayers.Count()!=2||!match.HasDisplayName(match.PlayerOne)||!match.HasDisplayName(match.PlayerTwo)))window=false;
        if(stage==16)window=age>=.1f&&age<5.8f&&configured==stage;
        if(!window){if(measuring)Flush();return;}
        if(flushed)return;
        if(!measuring){measuring=true;gcStart=GC.CollectionCount(0);memoryStart=Profiler.GetMonoUsedSizeLong();windowUnixMs=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();}
        samples[0].Add(dt);FrameTimingManager.CaptureFrameTimings();
        if(FrameTimingManager.GetLatestTimings(1,frameTiming)>0){var f=frameTiming[0];if(f.cpuMainThreadFrameTime>0)samples[1].Add(f.cpuMainThreadFrameTime);if(f.cpuRenderThreadFrameTime>0)samples[2].Add(f.cpuRenderThreadFrameTime);if(f.gpuFrameTime>0)samples[3].Add(f.gpuFrameTime);}
        if(gc.Valid)samples[4].Add(gc.LastValue);if(draws.Valid)samples[5].Add(draws.LastValue);if(batches.Valid)samples[6].Add(batches.LastValue);if(main.Valid&&main.LastValue>0)samples[7].Add(main.LastValue/1e6);if(render.Valid&&render.LastValue>0)samples[8].Add(render.LastValue/1e6);
    }
    static object Stats(List<double> values){if(values.Count==0)return null;var v=values.OrderBy(x=>x).ToArray();return new{samples=v.Length,mean=v.Average(),median=v[(int)((v.Length-1)*.5)],p95=v[(int)((v.Length-1)*.95)],p99=v[(int)((v.Length-1)*.99)],max=v[v.Length-1]};}
    void Flush(){
        measuring=false;flushed=true;if(samples[0].Count==0)return;
        var sections=Enumerable.Range(0,8).Select(i=>new{name=sectionNames[i],calls=sectionCalls[i],meanMsPerFrame=sectionMs[i]/samples[0].Count,maxCallMs=sectionMax[i],bytesPerFrame=allocationSupported?(double?)(sectionBytes[i]/(double)samples[0].Count):null}).ToArray();
        var crowd=FindFirstObjectByType<RallyCrowdRenderer>();
        Write(new{kind="measurement",stage=names[stage],fps=1000/samples[0].Average(),frameMs=Stats(samples[0]),cpuMainMs=Stats(samples[1]),cpuRenderMs=Stats(samples[2]),gpuMs=Stats(samples[3]),gcBytes=Stats(samples[4]),drawCalls=Stats(samples[5]),batches=Stats(samples[6]),mainMarkerMs=Stats(samples[7]),renderMarkerMs=Stats(samples[8]),gc0=GC.CollectionCount(0)-gcStart,managedStart=memoryStart,managedEnd=Profiler.GetMonoUsedSizeLong(),transitionMaxMs=maxTransition,renderers=FindObjectsByType<Renderer>(FindObjectsSortMode.None).Count(r=>r.enabled&&r.gameObject.activeInHierarchy),animators=FindObjectsByType<Animator>(FindObjectsSortMode.None).Length,audioSources=FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Length,logicalNPCs=crowd!=null?crowd.VisibleSpectators:0,instancedCrowdCalls=crowd!=null?crowd.ImportedDrawCalls:0,sections});
        if(Arg("-perfDiagnostic")=="yes"){
            GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();
            var actors=FindObjectsByType<PoliticianMotion>(FindObjectsSortMode.None);
            Write(new{kind="retained_checkpoint",stage=names[stage],managed=Profiler.GetMonoUsedSizeLong(),actorCount=actors.Length,footsteps=actors.Sum(a=>a.Footsteps),balconyNPCs=FindFirstObjectByType<FinaleBalconyPresentation>()?.Spectators??0});
        }
        if(stage==5)File.WriteAllText(Path.Combine(folder,role+"-pending-frames.json"),JsonConvert.SerializeObject(new{windowUnixMs,frameMs=samples[0]}));
        if(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)ScreenCapture.CaptureScreenshot(Path.Combine(folder,role+"-"+names[stage]+".png"));
    }
    void OnDestroy(){gc.Dispose();draws.Dispose();batches.Dispose();main.Dispose();render.Dispose();}

    public void OnInput(NetworkRunner r,NetworkInput input){
        if(match==null||!match.IsUsable||stage<3||stage>5||!match.CanMovePlayer(r.LocalPlayer))return;
        float age=Time.realtimeSinceStartup-entered;
        input.Set(new RallyPlayerInput{GameplayActive=true,Move=new Vector2((int)age%2==0?.3f:-.3f,0),SpeechStartTick=match.MovementInputTick});
    }
    public void OnPlayerJoined(NetworkRunner r, PlayerRef p) { }
    public void OnPlayerLeft(NetworkRunner r, PlayerRef p) { }
    public void OnInputMissing(NetworkRunner r, PlayerRef p, NetworkInput i) { }
    public void OnShutdown(NetworkRunner r, ShutdownReason reason) { }
    public void OnConnectedToServer(NetworkRunner r) { }
    public void OnDisconnectedFromServer(NetworkRunner r, NetDisconnectReason reason) { }
    public void OnConnectRequest(NetworkRunner r, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnConnectFailed(NetworkRunner r, NetAddress address, NetConnectFailedReason reason) { }
    public void OnSessionListUpdated(NetworkRunner r, List<SessionInfo> sessions) { }
    public void OnCustomAuthenticationResponse(NetworkRunner r, Dictionary<string, object> data) { }
    public void OnHostMigration(NetworkRunner r, HostMigrationToken token) { }
    public void OnReliableDataReceived(NetworkRunner r, PlayerRef p, ReliableKey key, ReadOnlySpan<byte> data) { }
    public void OnReliableDataProgress(NetworkRunner r, PlayerRef p, ReliableKey key, float progress) { }
    public void OnSceneLoadDone(NetworkRunner r) { }
    public void OnSceneLoadStart(NetworkRunner r) { }
    public void OnObjectEnterAOI(NetworkRunner r, NetworkObject obj, PlayerRef p) { }
    public void OnObjectExitAOI(NetworkRunner r, NetworkObject obj, PlayerRef p) { }
}
