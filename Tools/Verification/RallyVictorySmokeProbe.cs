using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Fusion;
using Newtonsoft.Json;
using UnityEngine;

// TEST BUILD ONLY. Real Fusion peers and HTTP pipeline, controlled transcripts/results/clocks.
public sealed class RallyVictorySmokeProbe : MonoBehaviour
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    FusionLauncher launcher; MatchController match; NetworkRunner runner;
    string role,folder,mode,phase,original; float began,entered; bool done,leaving;
    int voiceFrames; string protectedState;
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
    Dictionary<int,RallyCityVoteSnapshot> Votes=>(Dictionary<int,RallyCityVoteSnapshot>)Field(match,"cityVoteSnapshots");
    Dictionary<int,AdjustedCityResult> Adjusted=>(Dictionary<int,AdjustedCityResult>)Field(match,"adjustedCityResults");
    string Fingerprint()=>JsonConvert.SerializeObject(new {votes=Votes.OrderBy(p=>p.Key).Select(p=>new{p.Key,p.Value.CityId,p.Value.Population,p.Value.FirstVotes,p.Value.SecondVotes,a=Enumerable.Range(0,100).Select(p.Value.Allegiance).ToArray()}),progress=typeof(RallyPoliticalProgress).GetFields(Hidden).Where(f=>f.Name!="Balances").ToDictionary(f=>f.Name,f=>f.GetValue(Field(match,"politicalProgress"))),first=match.FirstOverall,second=match.SecondOverall});
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){if(Arg("-victoryRole")!=null)new GameObject("REMOVABLE VICTORY FIXTURE").AddComponent<RallyVictorySmokeProbe>();}
    void Start()
    {
        role=Arg("-victoryRole");folder=Arg("-victoryOutput");mode=Arg("-victoryMode");began=Time.realtimeSinceStartup;
        Application.runInBackground=true;Application.targetFrameRate=60;
        launcher=FindFirstObjectByType<FusionLauncher>();Field(launcher,"playerName",role=="host"?"\u00c7a\u011fr\u0131 \u0130pek":"\u00d6zg\u00fcr \u015eule");Field(launcher,"roomName",Arg("-victoryRoom"));
        Write("CONTROLLED fixture: Fusion peers, synthetic snapshots/quality history/transcripts, actual dedicated PCM transport, accelerated clocks; no physical microphone/Ollama.");
        Call(launcher,"StartConnection",role=="host"?GameMode.Host:GameMode.Client);
    }
    void Update(){if(!done)try{Check();}catch(Exception e){Finish(false,e.ToString());}}
    void Check()
    {
        Require(Time.realtimeSinceStartup-began<100,"Fixture deadline");
        runner=Field(launcher,"runner") as NetworkRunner;
        if(leaving&&runner==null){Finish(true,"Client clean shutdown");return;}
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
        if(match.Phase==MatchPhase.RallySpeech)
        {if(!runner.TryGetPlayerObject(runner.LocalPlayer,out var avatar))return;File.WriteAllText(Path.Combine(folder,role+"-avatar"),avatar.Id.ToString());if(role=="host"&&File.Exists(Path.Combine(folder,"client-avatar"))&&Once("seed"))Seed();return;}
        if(!match.InVictory)return;
        if(role=="host")Require(((System.Collections.ICollection)Field(match.Evaluator,"requests")).Count==0&&match.Evaluator.Records.Count==0,"AI request during victory");
        var stt=launcher.GetComponent<RallyMicrophone>();Require(!stt.IsCapturing,"STT capture during victory");
        var rows=match.ElectionResults.ToArray();
        Require(MatchVictoryRules.TryWinner(rows,match.PlayerOne,match.PlayerTwo,out var winner,out int a,out int b)&&winner==match.ElectionWinner&&a==match.FirstCitiesWon&&b==match.SecondCitiesWon,"Same valid winner/tally");
        Require(runner.TryGetPlayerObject(runner.LocalPlayer,out var own)&&own.Id.ToString()==File.ReadAllText(Path.Combine(folder,role+"-avatar"))&&own.InputAuthority==runner.LocalPlayer,"Avatar ownership changed");
        Require(!match.CapturePhaseActive&&!match.LocalCaptureWindowOpen&&!match.CanSetReady(runner.LocalPlayer),"STT/Ready reopened");
        if(role=="host")Require(Fingerprint()==original&&Protected()==protectedState,"Result/Overall/donation/NPC mutation");
        if(Once("result")) { File.WriteAllText(Path.Combine(folder,role+"-winner.json"),JsonConvert.SerializeObject(new{winner=winner.PlayerId,a,b,rows}));Write("PASS winner "+winner.PlayerId+" tally "+a+"-"+b); }
        if(role=="host"&&File.Exists(Path.Combine(folder,"client-winner.json")))Require(File.ReadAllText(Path.Combine(folder,"host-winner.json"))==File.ReadAllText(Path.Combine(folder,"client-winner.json")),"Peer result mismatch");
        if(match.Phase==MatchPhase.VictoryAnnouncement)
        {
            if(age>.25f&&Once(key+"capture"))Capture("announcement");
            if(role=="host"&&age>1.2f&&Once(key))Set("PhaseTimer",TickTimer.CreateFromTicks(runner,2));
        }
        if(match.Phase==MatchPhase.BalconySpeech)
        {
            if(Once("timer"))Require(match.PhaseTimer.TargetTick.Value-match.BalconyStartTick==60*runner.TickRate,"Not 60 seconds");
            Require(match.CanEndSpeech(runner.LocalPlayer)==(runner.LocalPlayer==winner),"End authorization");
            if(age>.3f&&Once("ui"))Capture("balcony-ui");
            if(age>.7f&&Once("fps"))
            { Call(launcher,"ToggleInteractiveUI");Require((bool)Field(launcher,"gameplayCaptured"),"FPS toggle failed");Capture("balcony-fps"); }
            if(age>1.1f&&Once("toggle-back"))
            { Call(launcher,"ReleaseGameplayInput");Require(!(bool)Field(launcher,"gameplayCaptured")&&(Vector2)Field(launcher,"moveInput")==Vector2.zero,"UI did not suspend movement"); }
            if(age>1.4f&&Once("view")) { Call(launcher,"ToggleInteractiveUI");Capture("crowd-cheering"); }
            var voice=launcher.GetComponent<BalconyVoice>();
            if(age>.8f&&runner.LocalPlayer==winner&&voiceFrames<4)
            {
                float[] pcm=Enumerable.Range(0,BalconyVoice.FrameSamples).Select(i=>(float)Math.Sin(i*.12)*.02f).ToArray();
                if((bool)Call(voice,"SendFrame",pcm)) { voiceFrames++;Write("PCM sent frame "+voiceFrames); }
            }
            if(runner.LocalPlayer==winner && voiceFrames==4 && Once("bad-audio"))
            {
                var other=runner.LocalPlayer==match.PlayerOne?match.PlayerTwo:match.PlayerOne;
                foreach(int id in new[]{0,599})
                {
                    var audioKey=Fusion.Sockets.ReliableKey.FromInts(BalconyVoice.Magic,match.BalconyStartTick,id,id==599?runner.Tick.Raw-3*runner.TickRate:runner.Tick.Raw);
                    if(runner.IsServer)runner.SendReliableDataToPlayer(other,audioKey,new byte[3200]);else runner.SendReliableDataToServer(audioKey,new byte[3200]);
                }
                Write("INJECTED duplicate and 3-second-old audio; both must be discarded");
            }
            if(runner.LocalPlayer!=winner&&voice.ReceivedFrames>=4)
            { Require(voice.ReceivedFrames==4,"Stale/duplicate audio played");File.WriteAllText(Path.Combine(folder,"voice-received"),voice.ReceivedFrames.ToString()); }
            if(age>.5f&&Once("forged"))
            {
                // RPC always derives source; wrong epoch and loser requests cannot finish speech.
                Call(match,"RPC_EndBalcony",match.BalconyStartTick-1,default(RpcInfo));
                if(runner.LocalPlayer!=winner)Call(match,"RPC_EndBalcony",match.BalconyStartTick,default(RpcInfo));
            }
            if(age>1.6f&&Once("unauthorized-checked"))Write("PASS stale/wrong-owner End ignored; still speaking");
            if(mode=="disconnect"&&role=="client"&&age>2.5f){Leave();return;}
            if(age>2.5f&&File.Exists(Path.Combine(folder,"voice-received")))
            {
                if(mode=="5-timeout"&&role=="host"&&Once("expire"))Set("PhaseTimer",TickTimer.CreateFromTicks(runner,2));
                else if(mode!="5-timeout"&&mode!="disconnect"&&runner.LocalPlayer==winner&&Once("end")){match.EndLocalSpeech();match.EndLocalSpeech();}
            }
        }
        if(match.Phase==MatchPhase.WarehouseFinalPending)
        {
            Require(!match.PhaseTimer.IsRunning&&!match.CanEndSpeech(runner.LocalPlayer)&&match.BalconyEndedEarly==(mode!="5-timeout"),"Pending boundary/early flag");
            if(age>.2f&&Once("pending"))
            {
                Require(File.Exists(Path.Combine(folder,"voice-received")),"PCM never received");
                var voice=launcher.GetComponent<BalconyVoice>();Require(Field(voice,"input")==null&&Field(voice,"output")==null,"Voice cleanup");
                Call(match,"RPC_EndBalcony",match.BalconyStartTick,default(RpcInfo));
                Require(!(bool)Call(voice,"SendFrame",new float[BalconyVoice.FrameSamples]),"Late audio emitted");
                Call(launcher,"ReleaseGameplayInput");Capture("pending");Write("PASS WarehouseFinalPending; audio delivered, no STT/AI/score mutations; cleanup complete");
                File.WriteAllText(Path.Combine(folder,role+"-pending"),"ok");
            }
            if(role=="client"&&age>1.8f&&File.Exists(Path.Combine(folder,"host-pending"))){Leave();return;}
        }
    }
    string Protected()=>JsonConvert.SerializeObject(new{results=match.ElectionResults.ToArray(),balance=((RallyPoliticalProgress)Field(match,"politicalProgress")).Balances,visuals=match.AudienceVisuals.ToArray(),adjusted=Adjusted});
    void Seed()
    {
        int firstWins=mode=="4-client"?1:mode=="5-timeout"?5:3;
        for(int i=0;i<5;i++)
        {
            var city=match.Cities[i];int first=i<firstWins?51:0;
            var snapshot=new RallyCityVoteSnapshot(city.CityId,city.Voters,first,Enumerable.Range(0,100).Select(n=>n<first?0:1).ToArray());Votes.Add(i,snapshot);
            match.ElectionResults.Set(i,new ElectionFinalResult{Revealed=true,CityId=city.CityId,Population=city.Voters,BeforeFirst=snapshot.FirstVotes,FinalFirst=snapshot.FirstVotes,FinalSecond=snapshot.SecondVotes,Winner=i<firstWins?match.PlayerOne:match.PlayerTwo,Method=1});
        }
        Set("FirstCitiesWon",firstWins);Set("SecondCitiesWon",5-firstWins);Set("FinalizedElectionCities",5);Set("ElectionWinner",firstWins>=3?match.PlayerOne:match.PlayerTwo);
        Set("CurrentCityIndex",4);Set("CompletedCities",5);Set("CurrentSpeechIndex",5);Set("ElectionCityIndex",4);
        match.Transcripts?.Expire(TranscriptStatus.Cancelled);Set("PhaseTimer",TickTimer.None);Set("Phase",MatchPhase.ElectionNightComplete);
        original=Fingerprint();protectedState=Protected();
        // Restore evaluator to prove the new phases don't issue requests. No service required.
        match.Evaluator.enabled=true;Write("PASS seeded 5 immutable finalized city records; service-independent boundary");
    }
    void Capture(string name){ScreenCapture.CaptureScreenshot(Path.Combine(folder,role+"-"+name+".png"));Write("CAPTURE "+name+" "+Screen.width+"x"+Screen.height);}
    void Leave(){if(leaving)return;leaving=true;File.WriteAllText(Path.Combine(folder,"client-left"),"ok");Call(launcher,"LeaveSession");}
    void Finish(bool pass,string reason){if(done)return;done=true;Write((pass?"PASS ":"FAIL ")+reason);Application.Quit(pass?0:1);}
}
