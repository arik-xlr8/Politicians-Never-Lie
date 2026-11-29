using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Fusion;
using Fusion.Sockets;
using Newtonsoft.Json;
using UnityEngine;

// ISOLATED TEST BUILD ONLY: seed real immutable NPC snapshots and accelerate clocks.
// No microphone, Ollama, purchases, production bypass or full campaign replay.
public sealed class RallyElectionSmokeProbe : MonoBehaviour, INetworkRunnerCallbacks
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    FusionLauncher launcher; MatchController match; NetworkRunner runner;
    string role, folder, mode, phase, original; float began, entered;
    bool done, leaving; readonly HashSet<string> once = new HashSet<string>();
    NetworkId localAvatar; int initialBalance; RallyEvaluationTicket oldTicket;
    int previousCount, previousFirst, previousSecond; Vector3 afterMovement;
    static string Arg(string n) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a,n); return i < 0 ? null : a[i+1]; }
    static object Field(object o,string n) => o.GetType().GetField(n,Hidden).GetValue(o);
    static void Field(object o,string n,object v) => o.GetType().GetField(n,Hidden).SetValue(o,v);
    static object Call(object o,string n,params object[] a) => o.GetType().GetMethod(n,Hidden).Invoke(o,a);
    void Set(string n,object v) => typeof(MatchController).GetProperty(n).SetValue(match,v);
    void Require(bool ok,string s) { if (!ok) throw new Exception(s); }
    void Write(string s) => File.AppendAllText(Path.Combine(folder,role+"-result.txt"),s+"\n");
    bool Once(string key) => once.Add(key);
    Dictionary<int,RallyCityVoteSnapshot> Votes => (Dictionary<int,RallyCityVoteSnapshot>)Field(match,"cityVoteSnapshots");
    string Fingerprint() => JsonConvert.SerializeObject(new { votes = Votes.OrderBy(p=>p.Key).Select(p=>new {p.Key,p.Value.CityId,p.Value.Population,p.Value.FirstVotes,p.Value.SecondVotes,a=Enumerable.Range(0,100).Select(p.Value.Allegiance).ToArray()}),
        progress = typeof(RallyPoliticalProgress).GetFields(BindingFlags.Instance|BindingFlags.NonPublic).ToDictionary(f=>f.Name,f=>f.GetValue(Field(match,"politicalProgress"))), first=match.FirstOverall, second=match.SecondOverall });
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { if (Arg("-electionRole") != null) new GameObject("REMOVABLE ELECTION FIXTURE").AddComponent<RallyElectionSmokeProbe>(); }
    void Start()
    {
        role=Arg("-electionRole"); folder=Arg("-electionOutput"); mode=Arg("-electionMode"); began=Time.realtimeSinceStartup;
        Application.runInBackground=true; Application.targetFrameRate=60;
        launcher=FindFirstObjectByType<FusionLauncher>();
        Field(launcher,"playerName",role=="host"?"\u00c7a\u011fr\u0131 \u0130pek":"\u00d6zg\u00fcr \u015eule"); Field(launcher,"roomName",Arg("-electionRoom"));
        Write("TEST ONLY real Fusion / seeded NPC campaign snapshots / accelerated clock / no microphone or Ollama; mode="+mode);
        Call(launcher,"StartConnection",role=="host"?GameMode.Host:GameMode.Client);
    }
    void Update() { if (!done) try { Check(); } catch(Exception e) { Finish(false,e.ToString()); } }
    void Check()
    {
        Require(Time.realtimeSinceStartup-began<130,"Fixture deadline");
        var mic=launcher.GetComponent<RallyMicrophone>(); if (mic!=null) { mic.StopCaptureAndDiscard(); mic.enabled=false; }
        runner=Field(launcher,"runner") as NetworkRunner;
        if(leaving && runner==null) { Require(FindFirstObjectByType<RallyElectionRoom>()==null,"Election room survived cleanup"); Finish(true,"Client left requested session"); return; }
        if(runner==null || !runner.IsRunning) return;
        if(match==null)
        {
            match=runner.GetAllBehaviours<MatchController>().FirstOrDefault(); if(match==null) return;
            runner.AddCallbacks(this);
            if(role=="host") { match.Evaluator.enabled=false; Call(match.Evaluator,"StopRequests"); Call(match,"ReportAIReadiness",true,"CONTROLLED FIXTURE"); }
        }
        if(!match.IsUsable) return;
        if(match.Phase==MatchPhase.Cancelled)
        {
            Require(role=="host" && File.Exists(Path.Combine(folder,"client-left")) && match.CancellationReason.ToString().Contains("disconnected"),"Unexpected cancellation");
            Require(!match.PhaseTimer.IsRunning && Fingerprint()==original,"Disconnect mutated records or left timer running");
            Finish(true,"Disconnect cancels; all five immutable snapshots, Overall and finances preserved; no winner"); return;
        }
        if(role=="client") Require(Votes.Count==0 && Field(match,"audienceState")==null && Field(match,"electionPlan")==null,"Private data reached client");
        if(match.Phase==MatchPhase.Lobby)
        {
            if (Once("lobby/"+(int)((Time.realtimeSinceStartup-began)/3))) {
                Write("LOBBY own="+runner.LocalPlayer+" names="+match.PlayerOneName+"/"+match.PlayerTwoName+" ready="+match.PlayerOneReady+"/"+match.PlayerTwoReady+" AI="+match.AIReady+" state="+match.AIState);
            }
            if(role=="host") Call(match,"ReportAIReadiness",true,"CONTROLLED FIXTURE");
            if(match.CanSetReady(runner.LocalPlayer) && !match.ReadyFor(runner.LocalPlayer)) match.SetLocalReady(true); return;
        }
        string next=match.Phase.ToString();
        if(phase!=next) { phase=next; entered=Time.realtimeSinceStartup; Write("PHASE "+phase+" tick="+runner.Tick.Raw+" deadline="+match.PhaseTimer.TargetTick); }
        float age=Time.realtimeSinceStartup-entered;
        if(match.Phase==MatchPhase.StartingCountdown && role=="host" && Once("start")) Set("PhaseTimer",TickTimer.CreateFromTicks(runner,2));
        if(match.Phase==MatchPhase.CityPreparation && role=="host" && Once("prep")) Set("PhaseTimer",TickTimer.CreateFromTicks(runner,2));
        if(match.Phase==MatchPhase.RallySpeech)
        {
            if(!runner.TryGetPlayerObject(runner.LocalPlayer,out var avatar)) return;
            localAvatar=avatar.Id; initialBalance=match.OwnPartyCredits; oldTicket=match.EvaluationTicket;
            File.WriteAllText(Path.Combine(folder,role+"-avatar"),"ok");
            if(role=="host" && File.Exists(Path.Combine(folder,"client-avatar")) && Once("seed")) Seed();
        }
        if(match.Phase==MatchPhase.RallyComplete && role=="host" && age>1 && Once("summary"))
        {
            Require(match.PhaseTimer.TargetTick.Value-runner.Tick.Raw<=10*runner.TickRate,"Summary timing");
            Set("PhaseTimer",TickTimer.CreateFromTicks(runner,2));
        }
        if(!match.InElectionRoom) return;
        Require(match.ElectionCityIndex==0 && match.CompletedCities==5 && match.CurrentCityIndex==4,"Election altered campaign or advanced city");
        Require(!match.SpeechWindowOpen && !match.CanEndSpeech(runner.LocalPlayer) && !match.CanReadyForNextCity(runner.LocalPlayer),"Campaign action active during election");
        Require(match.ElectionDurationTicks==30*runner.TickRate,"Not exactly 30 seconds");
        Require(match.PlayerOneName.ToString()=="\u00c7a\u011fr\u0131 \u0130pek" && match.PlayerTwoName.ToString()=="\u00d6zg\u00fcr \u015eule","Names mismatched");
        Require(runner.TryGetPlayerObject(runner.LocalPlayer,out var own) && own.Id==localAvatar && own.InputAuthority==runner.LocalPlayer,"Avatar identity/ownership replaced");
        Require(own.GetComponent<RallyPlayer>().Role==RallyRole.ElectionGuest && own.transform.position.z>70,"Not in shared election room");
        Require(match.OwnPartyCredits==initialBalance,"Private donation changed");
        if(role=="host") Require(Fingerprint()==original,"Locked votes/progress changed");
        var v=match.ReportedVotes; int pop=match.Cities[0].Voters;
        Require(v.First+v.Second==v.Counted && v.First>=0 && v.Second>=0 && v.Counted<=pop,"Impossible replicated count");
        Require(v.Counted>=previousCount && v.First>=previousFirst && v.Second>=previousSecond,"Replicated count regressed");
        previousCount=v.Counted; previousFirst=v.First; previousSecond=v.Second;
        if(Once("auth"))
        {
            Require(!match.TryCompleteFinalEvaluation(oldTicket),"Stale evaluation accepted");
            Call(match,"BeginElectionNight");
            if(role=="client") { Call(match,"UpdateElectionCount"); Call(match,"StartCityReadyCountdown"); }
            Call(launcher,"ToggleInteractiveUI"); Require((bool)Field(launcher,"gameplayCaptured"),"Election FPS not authorized");
            Call(launcher,"ToggleInteractiveUI"); Require(!(bool)Field(launcher,"gameplayCaptured") && Cursor.lockState==CursorLockMode.None,"Tab did not release");
            Write("PASS retained network avatar/input owner, Turkish names, Tab capture/release, no Ready/End Speech, stale AI and client state-mutation guards");
        }
        if(match.Phase==MatchPhase.ElectionCounting)
        {
            Require(match.PhaseTimer.TargetTick.Value-match.ElectionStartTick==match.ElectionDurationTicks,"Deadline/start mismatch");
            if(age>1 && Once("count-check"))
            {
                File.WriteAllText(Path.Combine(folder,role+"-clock"),match.ElectionStartTick+"/"+match.PhaseTimer.TargetTick+"/"+match.ElectionDurationTicks);
                Write("PASS live count "+v.Counted+"/"+pop+" host deadline="+match.PhaseTimer.TargetTick);
            }
            if(age>2 && Once("count-capture")) Capture("counting");
            if(mode=="disconnect-count")
            {
                if(age>.8f && Once("stale-move")) Require(Mathf.Abs(own.transform.position.z-76)<.15f,"Old rally epoch moved election avatar");
                if(age>2.4f && Once("moved")) { Require(own.transform.position.z>77.5f,"Authorized election input did not move"); afterMovement=own.transform.position; Write("PASS owned election movement after stale epoch rejected; z="+afterMovement.z); }
                if(age>4 && Once("stopped")) { Require(Vector3.Distance(afterMovement,own.transform.position)<.2f,"Inactive UI input moved player"); Write("PASS UI-inactive input blocked / own avatar stops"); }
                if(age>5 && role=="client") { Leave(); return; }
            }
            if(role=="host" && mode!="disconnect-count" && age>5 && File.Exists(Path.Combine(folder,"client-clock")) && Once("advance"))
            {
                Require(File.ReadAllText(Path.Combine(folder,"host-clock"))==File.ReadAllText(Path.Combine(folder,"client-clock")),"Peers disagree on clock");
                // Jump the clock, retaining an exactly 30-second start/deadline interval.
                int start=runner.Tick.Raw-match.ElectionDurationTicks+2;
                Set("ElectionStartTick",start); Set("PhaseTimer",TickTimer.CreateFromTicks(runner,2));
                Write("PASS same replicated start/deadline/duration; accelerate to final two ticks");
            }
        }
        if(match.Phase==MatchPhase.PhoneSpendingPending)
        {
            Require(!match.PhaseTimer.IsRunning && v.Counted==pop,"Incomplete count or fake spending timer");
            if(role=="host") Require(v.First==Votes[0].FirstVotes && v.Second==Votes[0].SecondVotes,"Wrong pre-spending totals");
            if(Once("final"))
            {
                Write("PASS final current-city votes="+v.First+"+"+v.Second+"="+pop+"; no winner/spending/next city");
                File.WriteAllText(Path.Combine(folder,role+"-final"),JsonConvert.SerializeObject(v));
            }
            if(age>1 && Once("final-capture")) Capture("phone-pending");
            if(age>2 && Once("room-capture")) StartCoroutine(RoomCapture());
            if(age>18 && role=="client")
            {
                Require(File.ReadAllText(Path.Combine(folder,"host-final"))==File.ReadAllText(Path.Combine(folder,"client-final")),"Peers disagree on final votes");
                Write("PASS >15 seconds at pending boundary, no auto advance, same final reported votes on both peers, no private snapshot/seed/plan on client"); Leave();
            }
        }
    }
    void Seed()
    {
        var progress=(RallyPoliticalProgress)Field(match,"politicalProgress");
        for(int city=0;city<5;city++)
        {
            var audience=new RallyAudienceState(match.Cities[city],808+city,progress,city);
            for(int speech=0;speech<6;speech++)
            {
                int score=70;
                int[] axes=speech%2==0?new[]{80,20,70,20,60,10}:new[]{20,80,20,70,20,60};
                var result=new RallyAIResult(score,axes,Enumerable.Repeat(score,5).ToArray(),"CONTROLLED",Enumerable.Repeat("CONTROLLED",6).ToArray(),"llama3.1:8b",0,0);
                audience.ApplySegment("fixture/"+speech,speech%2,false,result,null); audience.CompleteStage(speech,speech%2,result);
            }
            Votes.Add(city,audience.Lock());
            if(city==4) Field(match,"audienceState",audience);
        }
        match.Transcripts?.Expire(TranscriptStatus.Cancelled);
        Set("CurrentCityIndex",4); Set("CompletedCities",4); Set("CurrentSpeechIndex",5); Set("Phase",MatchPhase.AwaitingFinalEvaluation);
        Call(match,"CompleteCampaignCity");
        Require(match.Phase==MatchPhase.RallyComplete && match.PhaseTimer.TargetTick.Value-runner.Tick.Raw==10*runner.TickRate,"Fifth summary not 10 seconds");
        original=Fingerprint(); Write("PASS five real NPC-derived immutable fixtures seeded; existing fifth summary timer 10 seconds; no new Ready gate");
    }
    void Capture(string name) { ScreenCapture.CaptureScreenshot(Path.Combine(folder,role+"-"+name+".png")); Write("CAPTURE "+name+" "+Screen.width+"x"+Screen.height); }
    System.Collections.IEnumerator RoomCapture()
    {
        launcher.enabled=false; yield return new WaitForSeconds(.2f); Capture("room-only");
        yield return new WaitForSeconds(.3f); launcher.enabled=true;
    }
    void Leave() { if(leaving)return; leaving=true; File.WriteAllText(Path.Combine(folder,"client-left"),"ok"); Call(launcher,"LeaveSession"); }
    void Finish(bool pass,string why) { if(done)return; done=true; Write((pass?"PASS ":"FAIL ")+why); Application.Quit(pass?0:1); }

    public void OnInput(NetworkRunner source, NetworkInput input)
    {
        if(mode!="disconnect-count" || match==null || !match.InElectionRoom) return;
        float age=Time.realtimeSinceStartup-entered;
        // Synthetic intent, not a physical keyboard test. Invalid epoch first, then
        // valid owner intent, then UI-inactive intent with nonzero movement payload.
        input.Set(new RallyPlayerInput { GameplayActive=age<2.2f, Move=new Vector2(0,1000),
            SpeechStartTick=age<1.2f?match.SpeechStartTick:match.MovementInputTick });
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
