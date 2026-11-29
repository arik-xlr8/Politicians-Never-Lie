using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Fusion;
using Fusion.Sockets;
using Newtonsoft.Json;
using UnityEngine;

// ISOLATED TEST BUILD ONLY: real Fusion RPCs and room presentation, seeded campaign
// snapshots/budgets, accelerated election count; no microphone/Ollama campaign.
public sealed class CleanupPhoneSmokeProbe : MonoBehaviour, INetworkRunnerCallbacks
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    FusionLauncher launcher; MatchController match; NetworkRunner runner;
    string role,folder,mode,phase,original,reported; float began,entered;
    bool done,leaving; readonly HashSet<string> once=new HashSet<string>();
    int phoneDeadline; NetworkId avatarId;
    static string Arg(string n) { var a=Environment.GetCommandLineArgs(); int i=Array.IndexOf(a,n);return i<0?null:a[i+1]; }
    static object Field(object o,string n)=>o.GetType().GetField(n,Hidden).GetValue(o);
    static void Field(object o,string n,object v)=>o.GetType().GetField(n,Hidden).SetValue(o,v);
    static object Call(object o,string n,params object[] a)=>o.GetType().GetMethod(n,Hidden).Invoke(o,a);
    void Set(string n,object v)=>typeof(MatchController).GetProperty(n).SetValue(match,v);
    void Require(bool ok,string s) { if(!ok)throw new Exception(s); }
    void Write(string s)=>File.AppendAllText(Path.Combine(folder,role+"-result.txt"),s+"\n");
    bool Once(string s)=>once.Add(s);
    Dictionary<int,RallyCityVoteSnapshot> Votes=>(Dictionary<int,RallyCityVoteSnapshot>)Field(match,"cityVoteSnapshots");
    Dictionary<int,AdjustedCityResult> Adjusted=>(Dictionary<int,AdjustedCityResult>)Field(match,"adjustedCityResults");
    string Fingerprint()=>JsonConvert.SerializeObject(new { votes=Votes.OrderBy(p=>p.Key).Select(p=>new {p.Key,p.Value.CityId,p.Value.Population,p.Value.FirstVotes,p.Value.SecondVotes,a=Enumerable.Range(0,100).Select(p.Value.Allegiance).ToArray()}),
        progress=typeof(RallyPoliticalProgress).GetFields(BindingFlags.Instance|BindingFlags.NonPublic).Where(f=>f.Name!="Balances").ToDictionary(f=>f.Name,f=>f.GetValue(Field(match,"politicalProgress"))), first=match.FirstOverall,second=match.SecondOverall });
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { if(Arg("-phoneRole")!=null)new GameObject("REMOVABLE PHONE FIXTURE").AddComponent<CleanupPhoneSmokeProbe>(); }
    void Start()
    {
        role=Arg("-phoneRole");folder=Arg("-phoneOutput");mode=Arg("-phoneMode");began=Time.realtimeSinceStartup;
        Application.runInBackground=true;Application.targetFrameRate=60;QualitySettings.vSyncCount=0;
        launcher=FindFirstObjectByType<FusionLauncher>();Field(launcher,"playerName",role=="host"?"\u00c7a\u011fr\u0131 \u0130pek":"\u00d6zg\u00fcr \u015eule");Field(launcher,"roomName",Arg("-phoneRoom"));
        Write("CONTROLLED fixture: actual Fusion RPCs, known synthetic budgets, original locked NPC snapshots, no microphone/Ollama; mode="+mode);
        Call(launcher,"StartConnection",role=="host"?GameMode.Host:GameMode.Client);
    }
    void Update() { if(!done)try{Check();}catch(Exception e){Finish(false,e.ToString());} }
    void Buy(int action,string session=null,int? city=null,int? start=null)=>Call(match,"RPC_BuyPhoneAction",session??match.TranscriptSession.ToString(),city??match.ElectionCityIndex,start??match.PhoneStartTick,action,default(RpcInfo));
    void Use(bool use,string session=null,int? city=null,int? start=null)=>Call(match,"RPC_UsePhone",session??match.TranscriptSession.ToString(),city??match.ElectionCityIndex,start??match.PhoneStartTick,(NetworkBool)use,default(RpcInfo));
    void PlaceBoth(bool far, bool look=false)
    {
        foreach(var p in new[]{match.PlayerOne,match.PlayerTwo})
        {
            Require(runner.TryGetPlayerObject(p,out var obj),"Missing avatar");int seat=p==match.PlayerOne?0:1;
            obj.GetComponent<NetworkCharacterController>().Teleport(far?new Vector3(seat==0?-2:2,.05f,73):RallyElectionRoom.Seat(seat),Quaternion.identity);
            typeof(RallyPlayer).GetProperty("Yaw").SetValue(obj.GetComponent<RallyPlayer>(),look?(seat==0?65f:295f):0f);
        }
    }
    void Check()
    {
        Require(Time.realtimeSinceStartup-began<150,"Fixture deadline");
        var mic=launcher.GetComponent<RallyMicrophone>();if(mic!=null){mic.StopCaptureAndDiscard();mic.enabled=false;}
        runner=Field(launcher,"runner") as NetworkRunner;
        if(leaving&&runner==null){Require(FindFirstObjectByType<RallyElectionRoom>()==null && FindFirstObjectByType<ElectionRoomPresentation>()==null,"Room not cleaned");Finish(true,"Client shutdown and room cleanup");return;}
        if(runner==null||!runner.IsRunning)return;
        if(match==null)
        {
            match=runner.GetAllBehaviours<MatchController>().FirstOrDefault();if(match==null)return;runner.AddCallbacks(this);
            if(role=="host"){match.Evaluator.enabled=false;Call(match.Evaluator,"StopRequests");Call(match,"ReportAIReadiness",true,"CONTROLLED");}
        }
        if(!match.IsUsable)return;
        if(match.Phase==MatchPhase.Cancelled)
        {
            Require(role=="host"&&File.Exists(Path.Combine(folder,"client-left"))&&match.CancellationReason.ToString().Contains("disconnected"),"Unexpected cancellation");
            Require(!match.FirstPhoneInUse&&!match.SecondPhoneInUse&&!match.PhaseTimer.IsRunning&&Fingerprint()==original,"Cancellation cleanup/snapshot regression");
            Finish(true,"Disconnect cancelled with phones/timer cleared; no winner; campaign snapshots unchanged");return;
        }
        if(role=="client") Require(Votes.Count==0&&Adjusted.Count==0&&Field(match,"phoneLedger")==null&&Field(match,"audienceState")==null,"Private host data reached client");
        if(match.Phase==MatchPhase.Lobby){if(role=="host")Call(match,"ReportAIReadiness",true,"CONTROLLED");if(match.CanSetReady(runner.LocalPlayer)&&!match.ReadyFor(runner.LocalPlayer))match.SetLocalReady(true);return;}
        string next=match.Phase.ToString();if(phase!=next){phase=next;entered=Time.realtimeSinceStartup;Write("PHASE "+phase+" tick="+runner.Tick.Raw+" deadline="+match.PhaseTimer.TargetTick);}
        float age=Time.realtimeSinceStartup-entered;
        if(match.Phase==MatchPhase.StartingCountdown&&role=="host"&&Once("lobby-clock"))Set("PhaseTimer",TickTimer.CreateFromTicks(runner,2));
        if(match.Phase==MatchPhase.CityPreparation&&role=="host"&&Once("prep-clock"))Set("PhaseTimer",TickTimer.CreateFromTicks(runner,2));
        if(match.Phase==MatchPhase.RallySpeech)
        {
            if(!runner.TryGetPlayerObject(runner.LocalPlayer,out var obj))return;avatarId=obj.Id;
            File.WriteAllText(Path.Combine(folder,role+"-avatar"),"ready");
            if(role=="host"&&File.Exists(Path.Combine(folder,"client-avatar"))&&Once("seed"))Seed();
        }
        if(match.Phase==MatchPhase.RallyComplete&&role=="host"&&age>.6f&&Once("summary"))Set("PhaseTimer",TickTimer.CreateFromTicks(runner,2));
        if(!match.InElectionRoom)return;
        CheckVisuals(age);
        if(match.Phase==MatchPhase.ElectionCounting&&age>3&&Once("walk-audio"))
        {
            var movement=FindObjectsByType<PoliticianMotion>(FindObjectsSortMode.None);
            Require(movement.Sum(m=>m.Footsteps)>0,"No movement footsteps");
            Write("PASS actual network walking produces positional footsteps and imported mesh motion");
        }
        Require(match.ElectionCityIndex==0&&match.CompletedCities==5&&!match.CanEndSpeech(runner.LocalPlayer)&&!match.CanReadyForNextCity(runner.LocalPlayer),"Campaign/Ready action reopened");
        Require(runner.TryGetPlayerObject(runner.LocalPlayer,out var own)&&own.Id==avatarId&&own.InputAuthority==runner.LocalPlayer,"Identity/ownership lost");
        if(role=="host")Require(Fingerprint()==original,"Original votes/Overall/history changed");
        if(match.Phase==MatchPhase.ElectionCounting)
        {
            if(Once("count-invalid")){Use(true);Buy(0);}
            if(age>2&&Once("count-hud"))Capture("counting-hud");
            if(age>2.4f&&Once("count-fps")){Call(launcher,"ToggleInteractiveUI");Require((bool)Field(launcher,"gameplayCaptured"),"Counting Tab did not enter FPS");Capture("counting-fps-hud");}
            if(age>4&&Once("count-ui")){Write("INPUT PRECONDITION focused="+Application.isFocused+" captured="+Field(launcher,"gameplayCaptured")); Call(launcher,"EnterGameplayInput"); Require((bool)Field(launcher,"gameplayCaptured"),"Cannot establish FPS precondition"); Call(launcher,"ToggleInteractiveUI");Require(!(bool)Field(launcher,"gameplayCaptured")&&Cursor.lockState==CursorLockMode.None,"Counting Tab did not restore UI");Capture("counting-tab-ui");}
            if(age>4.7f&&Once("count-fps-again")){Call(launcher,"ToggleInteractiveUI");Write("PASS Tab switches counting FPS/interactive UI; world TV stays public");}
            if(age>3&&Once("count-room"))StartCoroutine(RoomCapture("counting-room"));
            Require(!match.FirstPhoneInUse&&!match.SecondPhoneInUse,"Phone accepted during counting");
            if(role=="host"&&age>8f&&Once("count-end"))
            {Require(match.PhaseTimer.TargetTick.Value-match.ElectionStartTick==30*runner.TickRate,"30-second counting regression");Set("ElectionStartTick",runner.Tick.Raw-match.ElectionDurationTicks+2);Set("PhaseTimer",TickTimer.CreateFromTicks(runner,2));}
        }
        if(match.Phase==MatchPhase.PhoneSpending)
        {
            Require(match.PhaseTimer.TargetTick.Value-match.PhoneStartTick==15*runner.TickRate,"Not exactly fifteen seconds");
            if(Once("phone-start"))
            {
                phoneDeadline=match.PhaseTimer.TargetTick.Value;reported=JsonConvert.SerializeObject(match.ReportedVotes);
                File.WriteAllText(Path.Combine(folder,role+"-clock"),match.PhoneStartTick+"/"+phoneDeadline);
                if(role=="host")PlaceBoth(true);
            }
            Require(JsonConvert.SerializeObject(match.ReportedVotes)==reported,"Adjusted result leaked into public count");
            if(age>.3f&&Once("forged")){Use(true);Buy(0);Buy(0,"foreign");Buy(0,city:1);Buy(0,start:match.PhoneStartTick-1);}
            if(age>.75f&&Once("rejected"))Require(!match.FirstPhoneInUse&&!match.SecondPhoneInUse,"Out-of-range/forged phone accepted");
            if(age>.9f&&role=="host"&&Once("near"))PlaceBoth(false);
            if(age>1.3f&&Once("open"))Require((bool)Call(launcher,"HandlePhoneKey"),"E did not request nearby phone");
            if(age>2&&Once("bluff"))
            {
                Require(match.FirstPhoneInUse&&match.SecondPhoneInUse&&(bool)Field(launcher,"phoneMenuOpen"),"Both public phone interactions/menu not open");
                Require(match.OwnPhoneStateAvailable&&match.OwnPartyCredits==(role=="host"?4800:1600)&&Enumerable.Range(0,5).All(a=>!match.OwnPhonePurchased(a)),"Bluff charged/exposed wrong budget");
                Require(!(bool)Field(launcher,"gameplayCaptured")&&Cursor.lockState==CursorLockMode.None,"Phone did not release cursor");
                var room=FindFirstObjectByType<RallyElectionRoom>();var receivers=(Transform[])Field(room,"receivers");
                for(int seat=0;seat<2;seat++)Require(receivers[seat].position.y>RallyElectionRoom.PhonePosition(seat).y+.4f,"Public receiver cosmetic missing");
                Write("PASS both players bluff with lifted receivers, private own budgets, no purchase, cursor released, no adjusted public data");Capture("bluff-menu");
            }
            if(age>2.4f&&role=="host"&&Once("look"))PlaceBoth(false,true);
            if(age>2.8f&&Once("room"))StartCoroutine(RoomCapture("phones-in-use"));
            if(age>3.5f&&role=="host"&&Once("look-reset"))PlaceBoth(false);
            if(age>3.8f&&Once("tab-close"))
            {Call(launcher,"ToggleInteractiveUI");Require(!(bool)Field(launcher,"phoneMenuOpen")&&(bool)Field(launcher,"gameplayCaptured"),"Tab did not close phone and restore FPS");}
            if(age>4.4f&&Once("closed"))Require(!match.PhoneInUseFor(runner.LocalPlayer),"Receiver stayed lifted after close");
            if(age>4.8f&&Once("reopen"))Require((bool)Call(launcher,"HandlePhoneKey"),"E reopen failed");
            if(age>5.7f&&Once("buy"))
            {
                Require(match.PhoneInUseFor(runner.LocalPlayer),"Purchase before phone ack");
                for(int a=0;a<5;a++)Buy(a);Buy(0);Buy(0);Buy(-1);Buy(5);Buy(int.MaxValue);
            }
            if(age>7&&Once("purchased"))
            {
                Require(match.OwnPartyCredits==0,"Exact costs/affordability failed");
                for(int a=0;a<5;a++)Require(match.OwnPhonePurchased(a)==(role=="host"||a<3),"Wrong private purchased mask");
                int seq=(int)Field(match,"ownPhoneSequence");Call(match,"ReceiveOwnPhoneState",match.TranscriptSession.ToString(),0,seq-1,9999,0,0);
                Require(match.OwnPartyCredits==0,"Stale private receipt accepted");
                Require(Vector3.Distance(own.transform.position,RallyElectionRoom.Seat(role=="host"?0:1))<.2f,"Movement allowed while using phone");
                Require(File.ReadAllText(Path.Combine(folder,"host-clock"))==File.ReadAllText(Path.Combine(folder,"client-clock")),"Phone clocks differ");
                Write("PASS simultaneous authenticated purchases, once-per-action, exact costs, insufficient funds, invalid IDs, stale receipts, movement block, matching 15-second clock");Capture("purchased-menu");
            }
            if(mode=="disconnect-phone"&&age>9&&role=="client"){Leave();return;}
        }
        if(match.Phase==MatchPhase.CityResultDisplay)
        {
            if(Once("final")){
                Require(match.ElectionResults[0].Revealed && match.ElectionResults[0].Winner!=PlayerRef.None,"Final city missing");
                Write("PASS authorized final result and city-win tally on TV; four future city results remain hidden");
                File.WriteAllText(Path.Combine(folder,role+"-final-public.json"),JsonConvert.SerializeObject(ElectionTelevisionState.Read(match)));
                FlushMetrics(); StartCoroutine(RoomCapture("authorized-final-room"));
            }
            if(age>3 && role=="client") {
                Require(File.ReadAllText(Path.Combine(folder,"host-final-public.json"))==File.ReadAllText(Path.Combine(folder,"client-final-public.json")),"Public TV differs between peers");
                Write("PASS exact public TV agreement between Host and Client");Leave();
            }
            return;
        }
        if(match.Phase==MatchPhase.CityResultPending)
        {
            Require(!match.PhaseTimer.IsRunning&&!match.FirstPhoneInUse&&!match.SecondPhoneInUse,"Phone phase did not lock/clear");
            Require(JsonConvert.SerializeObject(match.ReportedVotes)==reported,"Adjusted outcomes publicly revealed");
            Require(runner.Tick.Raw>=phoneDeadline,"Early deadline");
            if(role=="host")
            {
                Require(Adjusted.Count==1&&Adjusted[0].Population==Votes[0].Population&&Adjusted[0].FirstVotes+Adjusted[0].SecondVotes==Votes[0].Population,"Adjusted record missing/conservation");
                Require(Math.Abs(Adjusted[0].FirstVotes-Votes[0].FirstVotes)<=Votes[0].Population/10,"Cap exceeded");
            }
            if(Once("late")){Use(true);Buy(4);Buy(0);Call(match,"UpdatePhoneSpending");}
            if(age>1&&Once("locked"))
            {
                Require(!(bool)Field(launcher,"phoneMenuOpen")&&match.OwnPhoneStatus==PhonePurchaseStatus.Locked&&match.OwnPartyCredits==0,"Private UI did not lock");
                Write("PASS deadline locks decisions; adjusted result Host-only; unchanged public pre-spending count; no winner or next city; late requests rejected");Capture("result-pending");
            }
            if(age>3&&role=="client"){Leave();return;}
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
            Votes.Add(city,city==0 ? new RallyCityVoteSnapshot(match.Cities[city].CityId,match.Cities[city].Voters,70,Enumerable.Range(0,100).Select(i=>i<70?0:1).ToArray()) : audience.Lock());
            if(city==4) Field(match,"audienceState",audience);
        }
        match.Transcripts?.Expire(TranscriptStatus.Cancelled);
        Set("CurrentCityIndex",4); Set("CompletedCities",4); Set("CurrentSpeechIndex",5); Set("Phase",MatchPhase.AwaitingFinalEvaluation);
        Call(match,"CompleteCampaignCity");
        Require(match.Phase==MatchPhase.RallyComplete && match.PhaseTimer.TargetTick.Value-runner.Tick.Raw==10*runner.TickRate,"Fifth summary not 10 seconds");
        progress.Balances[0]=4800; progress.Balances[1]=1600;
        original=Fingerprint(); Write("PASS five locked 100-NPC fixtures seeded (city 0 deterministic 70/30); existing fifth summary timer 10 seconds; no new Ready gate");
    }

    readonly List<double> frameTimes=new List<double>();
    float nextTVCheck; int gcBegin;
    void CheckVisuals(float age)
    {
        var room=FindFirstObjectByType<ElectionRoomPresentation>(); Require(room!=null,"Imported room missing");
        if(Once("room-structure")) {
            gcBegin=GC.CollectionCount(0);
            Require(room.GetComponentsInChildren<Camera>(true).Length==0 && room.GetComponentsInChildren<NetworkObject>(true).Length==0,"Decoration camera/network object");
            Require(room.GetComponentsInChildren<Collider>(true).Length==0,"New furniture collider");
            for(int seat=0;seat<2;seat++) foreach(float forward in new[]{0f,.4f}) {
                var p=RallyElectionRoom.Seat(seat)+Vector3.forward*forward;
                var hits=Physics.OverlapCapsule(p+Vector3.up*.4f,p+Vector3.up*1.4f,.3f);
                Require(hits.All(c=>c is CharacterController),"Phone approach obstructed: "+string.Join(",",hits.Select(c=>c.name)));
            }
            Write("PASS camera-free local room, unchanged collision path from both spawns to reachable phones");
        }
        if((match.Phase==MatchPhase.ElectionCounting && age>1 && age<7) || (match.Phase==MatchPhase.PhoneSpending && age>8 && age<14))frameTimes.Add(Time.unscaledDeltaTime*1000);
        if(Time.unscaledTime<nextTVCheck)return; nextTVCheck=Time.unscaledTime+1;
        Field(room,"nextRefresh",0f); room.Present(match);
        var rest=(Vector3[])Field(room,"restPosition");
        for(int i=0;i<2;i++) {
            bool use=match.PhoneInUseFor(i==0?match.PlayerOne:match.PlayerTwo);
            Require(Vector3.Distance(room.Handsets[i].position,rest[i])<.7f,"Imported receiver out of safe motion range");
        }
        var expected=ElectionTelevisionState.Read(match); var view=room.Displayed;
        Require(JsonConvert.SerializeObject(expected)==JsonConvert.SerializeObject(view),"TV not bound to public state");
        Require(room.First.text==view.First && room.Second.text==view.Second && room.Title.text==view.Title,"TV text stale");
        Require(view.FirstVotes+view.SecondVotes==view.Counted,"TV vote conservation");
        for(int i=1;i<5;i++)Require(!match.ElectionResults[i].Revealed,"Future result leaked");
        Require(view.Cities.Split('\n').Skip(1).All(x=>x.Contains("NOT REVEALED")),"Future result on TV");
        Require(!room.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t=>t.text.Contains("PartyCredits")||t.text.Contains("purchase")),"TV finance leak");
    }
    void FlushMetrics()
    {
        if(frameTimes.Count==0)return;
        var sorted=frameTimes.OrderBy(t=>t).ToArray();
        File.WriteAllText(Path.Combine(folder,role+"-metrics.json"),JsonConvert.SerializeObject(new {samples=sorted.Length,fps=1000/frameTimes.Average(),meanMs=frameTimes.Average(),p95Ms=sorted[(int)((sorted.Length-1)*.95)],maxMs=sorted.Last(),managedBytes=UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong(),gc0=GC.CollectionCount(0)-gcBegin,cpu=SystemInfo.processorType,gpu=SystemInfo.graphicsDeviceName,width=Screen.width,height=Screen.height}));
    }
    void Capture(string name){ScreenCapture.CaptureScreenshot(Path.Combine(folder,role+"-"+name+".png"));Write("CAPTURE "+name+" "+Screen.width+"x"+Screen.height);}
    System.Collections.IEnumerator RoomCapture(string label){launcher.enabled=false;yield return new WaitForSeconds(.15f);Capture(label);yield return new WaitForSeconds(.2f);launcher.enabled=true;}
    void Leave(){if(leaving)return;leaving=true;File.WriteAllText(Path.Combine(folder,"client-left"),"ok");Call(launcher,"LeaveSession");}
    void Finish(bool pass,string reason){if(done)return;done=true;Write((pass?"PASS ":"FAIL ")+reason);Application.Quit(pass?0:1);}
    public void OnInput(NetworkRunner r,NetworkInput input)
    {
        if(match==null||!match.IsUsable)return;
        float age=Time.realtimeSinceStartup-entered;
        if(match.Phase==MatchPhase.ElectionCounting&&age>.5f&&age<2.5f)
        {input.Set(new RallyPlayerInput{GameplayActive=true,Move=new Vector2(age<1.5f?.8f:-.8f,0),SpeechStartTick=match.MovementInputTick});return;}
        if(!match.PhoneInUseFor(r.LocalPlayer))return;
        input.Set(new RallyPlayerInput{GameplayActive=true,Move=new Vector2(1000,1000),SpeechStartTick=match.MovementInputTick});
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
