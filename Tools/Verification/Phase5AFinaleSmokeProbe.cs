using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Fusion;
using Newtonsoft.Json;
using UnityEngine;

// TEST BUILD ONLY. Real Fusion peers and HTTP pipeline, controlled transcripts/results/clocks.
public sealed class Phase5AFinaleSmokeProbe : MonoBehaviour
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
    static void Boot(){if(Arg("-warehouseRole")!=null)new GameObject("REMOVABLE WAREHOUSE FIXTURE").AddComponent<Phase5AFinaleSmokeProbe>();}
    void Start()
    {
        role=Arg("-warehouseRole");folder=Arg("-warehouseOutput");mode=Arg("-warehouseMode");began=Time.realtimeSinceStartup;
        Application.runInBackground=true;Application.targetFrameRate=60;QualitySettings.vSyncCount=0;
        launcher=FindFirstObjectByType<FusionLauncher>();Field(launcher,"playerName",role=="host"?"\u00c7a\u011fr\u0131 \u0130pek":"\u00d6zg\u00fcr \u015eule");Field(launcher,"roomName",Arg("-warehouseRoom"));
        Write("CONTROLLED fixture: Fusion peers, synthetic snapshots/quality history/transcripts, actual dedicated PCM transport, accelerated clocks; no physical microphone/Ollama.");
        Call(launcher,"StartConnection",role=="host"?GameMode.Host:GameMode.Client);
    }
    void Update(){if(!done)try{Check();}catch(Exception e){Finish(false,e.ToString());}}
    void Check()
    {
        Require(Time.realtimeSinceStartup-began<100,"Fixture deadline");
        runner=Field(launcher,"runner") as NetworkRunner;
        if(leaving && runner==null)
        {
            if((bool)Field(launcher,"stopping"))return;
            if(mode=="disconnect") { Finish(true,"Client clean shutdown");return; }
            Require(!FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None).Any(b=>b.GetType().Name=="FinaleBalconyPresentation"),"Orphan balcony presentation");
            Require(Field(launcher,"completedMatch")==null && !(bool)Field(launcher,"locallyCancelled") && Field(launcher,"localPlayer")==null && launcher.Arena==null && Field(launcher,"warehouse")==null,"Menu cleanup");
            Require(FindObjectsByType<NetworkRunner>(FindObjectsSortMode.None).Length==0,"Orphan Runner");
            Require(FindObjectsByType<WarehouseFallPresentation>(FindObjectsSortMode.None).Length==0,"Orphan fall/camera");
            Require((string)Field(launcher,"playerName")== (role=="host"?"\u00c7a\u011fr\u0131 \u0130pek":"\u00d6zg\u00fcr \u015eule"),"Lost chosen name");
            if(Once("returned")){Capture("main-menu");Write("PASS menu cleanup; no Runner/avatar/warehouse; name retained");Publish(Path.Combine(folder,role+"-returned"),"ok");}
            if(!File.Exists(Path.Combine(folder,"host-returned"))||!File.Exists(Path.Combine(folder,"client-returned")))return;
            if(role=="host"||File.Exists(Path.Combine(folder,"new-host")))
            { leaving=false;restarting=true;match=null;Field(launcher,"roomName",Arg("-warehouseRoom")+"-new");Call(launcher,"StartConnection",role=="host"?GameMode.Host:GameMode.Client); }
            return;
        }
        if(restarting)
        {
            if(runner==null||!runner.IsRunning)return;
            if(role=="host")Publish(Path.Combine(folder,"new-host"),"ok");
            match=runner.GetAllBehaviours<MatchController>().FirstOrDefault();
            if(match!=null&&match.IsUsable&&runner.ActivePlayers.Count()==2&&match.HasDisplayName(match.PlayerOne)&&match.HasDisplayName(match.PlayerTwo))
            {
                Require(match.Phase==MatchPhase.Lobby&&match.ElectionWinner==PlayerRef.None&&match.FinalizedElectionCities==0&&match.WarehouseStartTick==0,"Old finale state in new session");
                Require(FindObjectsByType<NetworkRunner>(FindObjectsSortMode.None).Length==1,"Duplicate Runner");
                Publish(Path.Combine(folder,role+"-new-session"),"ok");Write("PASS fresh lobby, two original names, one Runner, empty finale/election state");
                if(File.Exists(Path.Combine(folder,"host-new-session"))&&File.Exists(Path.Combine(folder,"client-new-session")))Finish(true,"Warehouse multiplayer complete");
            }
            return;
        }
        if((runner==null||!runner.IsRunning) && Field(launcher,"completedMatch")!=null)
        {
            Require(!(bool)Field(launcher,"locallyCancelled"),"Completed match shown as cancelled");
            if(Once("peer-left")){Capture("completed-after-host-left");Write("PASS public completed results retained after Host shutdown");}
            leaving=true;Call(launcher,"ReturnToMainMenu");return;
        }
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
        if(match.Phase==MatchPhase.CityPreparation && match.CanReadyForTransition(runner.LocalPlayer))match.ReadyForTransition();
        if(match.Phase==MatchPhase.RallySpeech)
        {if(!runner.TryGetPlayerObject(runner.LocalPlayer,out var avatar))return;Publish(Path.Combine(folder,role+"-avatar"),avatar.Id.ToString());if(role=="host"&&File.Exists(Path.Combine(folder,"client-avatar"))&&Once("seed"))Seed();return;}
        if(!match.InVictory)return;
        if(role=="host")Require(((System.Collections.ICollection)Field(match.Evaluator,"requests")).Count==0&&match.Evaluator.Records.Count==0,"AI request during victory");
        var stt=launcher.GetComponent<RallyMicrophone>();Require(!stt.IsCapturing,"STT capture during victory");
        var rows=match.ElectionResults.ToArray();
        Require(MatchVictoryRules.TryWinner(rows,match.PlayerOne,match.PlayerTwo,out var winner,out int a,out int b)&&winner==match.ElectionWinner&&a==match.FirstCitiesWon&&b==match.SecondCitiesWon,"Same valid winner/tally");
        Require(runner.TryGetPlayerObject(runner.LocalPlayer,out var own)&&own.Id.ToString()==File.ReadAllText(Path.Combine(folder,role+"-avatar"))&&own.InputAuthority==runner.LocalPlayer,"Avatar ownership changed");
        Require(!match.CapturePhaseActive&&!match.LocalCaptureWindowOpen&&!match.CanSetReady(runner.LocalPlayer),"STT/Ready reopened");
        if(role=="host")Require(Fingerprint()==original&&Protected()==protectedState,"Result/Overall/donation/NPC mutation");
        if(Once("result")) { Publish(Path.Combine(folder,role+"-winner.json"),JsonConvert.SerializeObject(new{winner=winner.PlayerId,a,b,rows}));Write("PASS winner "+winner.PlayerId+" tally "+a+"-"+b); }
        if(role=="host"&&File.Exists(Path.Combine(folder,"client-winner.json")))Require(File.ReadAllText(Path.Combine(folder,"host-winner.json"))==File.ReadAllText(Path.Combine(folder,"client-winner.json")),"Peer result mismatch");
        if(match.Phase==MatchPhase.VictoryAnnouncement)
        {
            if(age>.25f&&Once(key+"capture"))Capture("announcement");
            if(role=="host"&&age>1.2f&&Once(key))Set("PhaseTimer",TickTimer.CreateFromTicks(runner,2));
        }
        if(match.Phase==MatchPhase.BalconySpeech)
        {
            if(Once("balcony-duration"))Require(match.PhaseTimer.TargetTick.Value-match.BalconyStartTick==60*runner.TickRate,"Balcony timer changed");
            if(age>.3f && Once("balcony-spawn")) {
                Require(Vector3.Distance(own.transform.position,RallyBalcony.Seat(runner.LocalPlayer==winner))<.25f,"Balcony spawn mismatch");
                Require(own.GetComponent<RallyPlayer>().Role==(runner.LocalPlayer==winner?RallyRole.BalconyWinner:RallyRole.BalconyObserver),"Balcony role mismatch");
                Write("PASS balcony original spawn, owned avatar and winner/observer roles");
            }
            if(age>.65f && Once("politicians")) {
                foreach(var id in new[]{match.PlayerOne,match.PlayerTwo}) {
                    Require(runner.TryGetPlayerObject(id,out var actor),"Missing politician");
                    var body=actor.transform.Find("Visible Avatar"); var appearance=body.GetComponent<PoliticianAvatarPresentation>();
                    Require(appearance!=null && appearance.AppearanceIndex==(id==match.PlayerOne?0:1),"Appearance identity mismatch");
                    Require(body.GetComponent<Renderer>().enabled==(id!=runner.LocalPlayer),"Own FPS body or remote hidden");
                    Require(body.GetComponent<MeshFilter>().sharedMesh.name.StartsWith(id==match.PlayerOne?"PoliticianA":"PoliticianB"),"Wrong mesh");
                    Require(actor.GetComponentsInChildren<Animator>(true).Length==0,"Unexpected root motion");
                    Write("PASS cosmetic identity="+id+" appearance="+appearance.AppearanceIndex+" renderer="+body.GetComponent<Renderer>().enabled+" one renderer, existing FPS visibility and no Animator");
                }
            }
            if(age>.7f && Once("bad-balcony-end")) {
                Call(match,"RPC_EndBalcony",match.BalconyStartTick-1,default(RpcInfo));
                if(runner.LocalPlayer!=winner)match.EndLocalSpeech();
            }
            if(age>1f && Once("balcony-ui")){Call(launcher,"ReleaseGameplayInput");Capture("balcony-ui");}
            if(age>1.5f && Once("balcony-fps")){Call(launcher,"ToggleInteractiveUI");Require((bool)Field(launcher,"gameplayCaptured"),"Balcony FPS toggle");}
            if(age>3f && Once("balcony-view"))Capture("balcony-fps");
            if(age>5f && Once("balcony-art"))StartCoroutine(RoomCapture("balcony-art"));
            if(age>10.1f && role=="host" && Once("peer-sightline")) {
                foreach(var player in new[]{match.PlayerOne,match.PlayerTwo}) {
                    Require(runner.TryGetPlayerObject(player,out var actor),"Missing peer avatar");
                    var look=actor.GetComponent<RallyPlayer>();
                    typeof(RallyPlayer).GetProperty("Yaw").SetValue(look,player==winner?90f:270f);
                    typeof(RallyPlayer).GetProperty("Pitch").SetValue(look,0f);
                }
            }
            if(age>11f && Once("balcony-peer-view"))StartCoroutine(RoomCapture("balcony-peer-view"));
            CheckArt(age,true);
            if(age>12f)
            {
                if(mode=="auto"&&role=="host"&&Once("balcony-expire"))Set("PhaseTimer",TickTimer.CreateFromTicks(runner,2));
                else if(mode!="auto"&&runner.LocalPlayer==winner&&Once("balcony-end"))match.EndLocalSpeech();
            }
        }
        if(match.Phase==MatchPhase.WarehouseInteraction)
        {
            Require(match.BalconyEndedEarly==(mode!="auto"),"Balcony early/timeout flag");
            var avatar=own.GetComponent<RallyPlayer>();
            bool isWinner=runner.LocalPlayer==winner;
            Require(avatar.Role==(isWinner?RallyRole.WarehouseWinner:RallyRole.WarehouseObserver),"Warehouse roles");
            Require(match.CanMovePlayer(runner.LocalPlayer)==isWinner && match.CanLookPlayer(runner.LocalPlayer),"Winner movement/observer look");
            if(!isWinner)Require(Vector3.Distance(own.transform.position,RallyWarehouse.Seat(false))<.2f,"Observer left mark");
            if(Once("warehouse-timer"))Require(match.PhaseTimer.TargetTick.Value-match.WarehouseStartTick==30*runner.TickRate,"No bounded interaction timer");
            if(age>.2f&&Once("warehouse-ui")){Call(launcher,"ReleaseGameplayInput");Capture("warehouse-ui");}
            if(age>.5f&&Once("warehouse-fps")){Call(launcher,"ToggleInteractiveUI");Require((bool)Field(launcher,"gameplayCaptured"),"Warehouse FPS toggle");Capture("warehouse-fps");}
            if(age>.8f&&Once("invalid"))
            {
                Call(match,"RPC_ActivateWarehouse",match.WarehouseStartTick-1,default(RpcInfo));
                match.ActivateLocalWarehouse(); // both outside reach or wrong owner
                Call(match,"RPC_EndBalcony",match.BalconyStartTick,default(RpcInfo));
            }
            var voice=launcher.GetComponent<BalconyVoice>();
            if(age>.7f&&voiceFrames<4)
            {
                if((bool)Call(voice,"SendFrame",Enumerable.Range(0,BalconyVoice.FrameSamples).Select(i=>(float)Math.Sin(i*.12)*.02f).ToArray()))voiceFrames++;
            }
            if(voice.ReceivedFrames==4)Publish(Path.Combine(folder,role+"-duplex"),"4");
            Require(voice.ReceivedFrames<=4,"Unexpected voice frames");
            if(age>1.8f&&Once("invalid-passed")){Write("PASS distant/wrong-owner/stale activation rejected; same warehouse interaction");Publish(Path.Combine(folder,role+"-warehouse"),"ok");}
            CheckArt(age,false);
            if(age>4f && Once("warehouse-art"))StartCoroutine(RoomCapture("warehouse-art"));
            if(age>12 && File.Exists(Path.Combine(folder,"host-duplex"))&&File.Exists(Path.Combine(folder,"client-duplex")))
            {
                if(mode=="auto")
                { if(role=="host"&&Once("auto")){Write("PASS duplex PCM, no microphone/STT dependency");Set("PhaseTimer",TickTimer.CreateFromTicks(runner,2));} }
                else
                {
                    if(role=="host"&&Once("approach"))
                    {
                        Require(runner.TryGetPlayerObject(winner,out var actor),"Missing winner");
                        actor.GetComponent<NetworkCharacterController>().Teleport(RallyWarehouse.InteractionPoint+Vector3.back,Quaternion.identity);
                    }
                    if(isWinner&&match.CanActivateWarehouse(runner.LocalPlayer)&&Once("activate"))
                    {
                        // UI blocks E, then explicit FPS interaction uses existing handler.
                        Call(launcher,"ReleaseGameplayInput");Call(launcher,"HandleWarehouseClick");Require(match.Phase==MatchPhase.WarehouseInteraction,"UI E activation");
                        Call(launcher,"ToggleInteractiveUI");
                    }
                    if(isWinner&&once.Contains("activate")&&Time.frameCount>(int)Field(launcher,"uiToggleFrame")&&Once("trigger"))
                    { Call(launcher,"EnterGameplayInput");Call(launcher,"HandleWarehouseClick");match.ActivateLocalWarehouse();match.ActivateLocalWarehouse(); }
                }
            }
        }
        if(match.Phase==MatchPhase.WarehouseAction && phase==MatchPhase.WarehouseAction.ToString())
        {
            Require(match.WarehouseAutomatic==(mode=="auto"),"Manual/fallback marker");
            Require(!match.CanMovePlayer(runner.LocalPlayer)&&!match.CanEndSpeech(runner.LocalPlayer),"Controls during script");
            if(Once("action"))
            {
                actionTick=match.WarehouseActionTick;
                Require(match.PhaseTimer.TargetTick.Value-actionTick==6*runner.TickRate,"Script duration");
                Publish(Path.Combine(folder,role+"-action"),actionTick.ToString());
                Call(match,"RPC_ActivateWarehouse",match.WarehouseStartTick,default(RpcInfo));
                Call(match,"RPC_ActivateWarehouse",match.WarehouseStartTick-1,default(RpcInfo));
            }
            Require(actionTick==match.WarehouseActionTick,"Action retriggered");
            if(File.Exists(Path.Combine(folder,"host-action"))&&File.Exists(Path.Combine(folder,"client-action")))Require(File.ReadAllText(Path.Combine(folder,"host-action"))==File.ReadAllText(Path.Combine(folder,"client-action")),"Script epoch mismatch");
            if(age>1.15f&&Once("bang")){Capture("theatrical-action");Write("PASS same action epoch, six-second deadline, duplicate rejected, unchanged outcomes");}
            if(mode=="disconnect"&&role=="client"&&age>1.8f){Leave();return;}
            if(age>3.5f&&Once("fade"))Capture("fade");
            // Six seconds actually elapse; expensive sixty-second balcony/30-second idle use accelerated clocks.
        }
        if(match.Phase==MatchPhase.MatchComplete)
        {
            if(completedAt==0)completedAt=Time.realtimeSinceStartup;
            Require(!match.PhaseTimer.IsRunning&&match.MatchCompleteTick-actionTick==6*runner.TickRate,"Terminal at exact host deadline");
            if(age>.3f&&Once("complete"))
            {
                Require(FindFirstObjectByType<WarehouseFallPresentation>().Settled,"WIN before fall settled");
                FlushMetrics();
                var voice=launcher.GetComponent<BalconyVoice>();Require(Field(voice,"input")==null&&Field(voice,"output")==null,"Final audio cleanup");
                Require(!(bool)Call(voice,"SendFrame",new float[BalconyVoice.FrameSamples]),"Audio after completion");
                Require(Field(launcher,"completedMatch")!=null,"Public result cache missing");
                Call(match,"RPC_ActivateWarehouse",match.WarehouseStartTick,default(RpcInfo));
                if(role=="host")match.CancelMatch("Must not cancel a completed match");
                Require(match.Phase==MatchPhase.MatchComplete&&match.ElectionWinner==winner,"Terminal cancellation");
                Capture("match-complete");Write("PASS terminal results preserved, no AI/STT/finance/vote effects, audio stopped");
                Publish(Path.Combine(folder,role+"-complete"),"ok");
            }
            bool firstLeave = mode=="client" ? role=="client" : role=="host";
            if(age>1.15f&&File.Exists(Path.Combine(folder,"host-complete"))&&File.Exists(Path.Combine(folder,"client-complete"))&&match.CanReturnFromComplete &&
                (firstLeave||File.Exists(Path.Combine(folder,mode=="client"?"client-returned":"host-returned"))))
            { leaving=true;Call(launcher,"ReturnToMainMenu"); }
        }
    }

    void OnEnable(){Application.logMessageReceived+=RuntimeLog;}
    void OnDisable(){Application.logMessageReceived-=RuntimeLog;}
    void RuntimeLog(string condition,string stack,UnityEngine.LogType type){if(!done && (type==UnityEngine.LogType.Exception || type==UnityEngine.LogType.Error))Finish(false,"Runtime error: "+condition);}
    void LateUpdate()
    {
        if(done || match==null || !match.IsUsable)return;
        if(match.Phase==MatchPhase.WarehouseInteraction){
            // Two windows cannot own OS focus together. Presentation-only override in this fixture;
            // this does not establish physical mouse/input acceptance.
            if(Time.realtimeSinceStartup-entered>2)Call(launcher,"EnterGameplayInput");
            if(Time.realtimeSinceStartup-entered>3 && Once("hand-view")){
                var held=FindFirstObjectByType<HeldFinalePistol>();Require(held!=null&&held.Attached,"Pistol attachment absent");
                Require(held.Hand.GetComponentInParent<RallyPlayer>().Object.InputAuthority==match.ElectionWinner,"Wrong pistol owner");
                Capture("pistol-in-hand");Write("PASS winner hand socket and original identity");
            }
            return;
        }
        if(match.Phase!=MatchPhase.WarehouseAction)return;
        float t=(runner.Tick.Raw-match.WarehouseActionTick)/(float)runner.TickRate;
        var visual=FindFirstObjectByType<FinaleShotPresentation>();
        if(t>=1.01f && t<1.08f && Once("flash-frame"))
        {
            Require(visual!=null && visual.Initialized && visual.transform.Find("Single muzzle flash").gameObject.activeSelf,"Muzzle missing");
            Capture("muzzle-flash");Write("PASS visible muzzle window at synchronized time "+t);
        }
        if(t>=1.18f && t<1.45f && Once("impact-frame"))
        {
            Require(visual!=null && visual.transform.Find("Brief restrained impact").gameObject.activeSelf,"Impact missing");
            Capture("brief-impact");Write("PASS brief impact and hit reaction at synchronized time "+t);
        }
        var fall=FindFirstObjectByType<WarehouseFallPresentation>();
        if(t>=1.3f) {
            Require(fall!=null&&fall.Started&&fall.Starts==1,"Fall missing/repeated");
            Require(fall.Body.GetComponentInParent<RallyPlayer>().Object.InputAuthority!=match.ElectionWinner,"Winner fell");
            Require(!fall.Body.GetComponent<PoliticianMotion>().enabled&&fall.Body.GetComponent<Renderer>().enabled,"Idle conflicting/body hidden");
            float min=float.PositiveInfinity,max=float.NegativeInfinity;
            foreach(var v in fall.Body.GetComponent<MeshFilter>().sharedMesh.vertices){float y=fall.Body.TransformPoint(v).y;min=Mathf.Min(min,y);max=Mathf.Max(max,y);}
            Require(min>=WarehouseFallPresentation.FloorHeight-.002f,"Floor penetration");
            if(t>=2.5f)Require(fall.Settled&&max<.7f&&Mathf.Abs(min-WarehouseFallPresentation.FloorHeight)<.002f,"Body not settled on floor");
            if(t>=2.6f&&Once("settled")) {
                Capture("fallen-rest");
                var pose=new{identity=fall.Body.GetComponentInParent<RallyPlayer>().Object.InputAuthority.PlayerId,position=new[]{fall.Body.position.x,fall.Body.position.y,fall.Body.position.z},rotation=new[]{fall.Body.rotation.x,fall.Body.rotation.y,fall.Body.rotation.z,fall.Body.rotation.w},min,max,starts=fall.Starts,epoch=fall.Epoch};
                Publish(Path.Combine(folder,role+"-fall.json"),JsonConvert.SerializeObject(pose,new JsonSerializerSettings{ReferenceLoopHandling=ReferenceLoopHandling.Ignore}));
                Write("PASS grounded final pose, correct loser, no idle, one fall; min="+min+" max="+max);
            }
            if(t>=1.7f&&t<2&&Once("fall-mid"))Capture("fall-mid");
            if(t>=2.9f&&Once("held")){Capture("fallen-held");Write("PASS held fallen pose before fade; WIN not yet visible");}
            if(t>1.3f&&t<2.9f){if(!frameTimes.ContainsKey("fall"))frameTimes["fall"]=new List<double>();frameTimes["fall"].Add(Time.unscaledDeltaTime*1000);}
        }
        if(t<1.6f)return;
        var shot=FindFirstObjectByType<FinaleShotPresentation>();
        if(shot==null || !shot.Initialized || shot.ShotCount!=1){Finish(false,"Duplicate/missing shot");return;}
        if(Once("single-shot"))Write("PASS exactly one scripted shot on replicated action epoch; duplicate activation cannot replay");
    }
    string Protected()=>JsonConvert.SerializeObject(new{results=match.ElectionResults.ToArray(),balance=((RallyPoliticalProgress)Field(match,"politicalProgress")).Balances,visuals=match.AudienceVisuals.ToArray(),adjusted=Adjusted});
    void Seed()
    {
        int firstWins=mode=="client"?1:mode=="auto"?3:2;
        for(int i=0;i<3;i++)
        {
            var city=match.Cities[i];int first=i<firstWins?51:0;
            var snapshot=new RallyCityVoteSnapshot(city.CityId,city.Voters,first,Enumerable.Range(0,100).Select(n=>n<first?0:1).ToArray());Votes.Add(i,snapshot);
            match.ElectionResults.Set(i,new ElectionFinalResult{Revealed=true,CityId=city.CityId,Population=city.Voters,BeforeFirst=snapshot.FirstVotes,FinalFirst=snapshot.FirstVotes,FinalSecond=snapshot.SecondVotes,Winner=i<firstWins?match.PlayerOne:match.PlayerTwo,Method=1});
        }
        Set("FirstCitiesWon",firstWins);Set("SecondCitiesWon",3-firstWins);Set("FinalizedElectionCities",3);Set("ElectionWinner",firstWins>=2?match.PlayerOne:match.PlayerTwo);
        Set("CurrentCityIndex",2);Set("CompletedCities",3);Set("CurrentSpeechIndex",1);Set("ElectionCityIndex",2);
        match.Transcripts?.Expire(TranscriptStatus.Cancelled);Set("PhaseTimer",TickTimer.None);Set("Phase",MatchPhase.ElectionNightComplete);
        original=Fingerprint();protectedState=Protected();
        // Restore evaluator to prove the new phases don't issue requests. No service required.
        match.Evaluator.enabled=true;Write("PASS seeded 3 immutable finalized city records; service-independent boundary");
    }

    readonly Dictionary<string,List<double>> frameTimes=new Dictionary<string,List<double>>();
    float nextArtCheck;
    void CheckArt(float age,bool balcony)
    {
        string key=balcony?"balcony":"warehouse";
        if(age>2&&age<10) {
            if(!frameTimes.ContainsKey(key))frameTimes[key]=new List<double>();
            frameTimes[key].Add(Time.unscaledDeltaTime*1000);
        }
        if(age<.3f || Time.unscaledTime<nextArtCheck)return; nextArtCheck=Time.unscaledTime+1;
        var root=balcony?FindFirstObjectByType<RallyBalcony>().gameObject:FindFirstObjectByType<RallyWarehouse>().gameObject;
        Require(root.GetComponentsInChildren<NetworkObject>(true).Length==0,"Networked decoration");
        if(Once(key+"-path")) {
            var positions=balcony?new[]{RallyBalcony.Seat(true),RallyBalcony.Seat(false),new Vector3(0,4.05f,140)}:new[]{RallyWarehouse.Seat(true),new Vector3(0,.1f,202),new Vector3(0,.1f,203),new Vector3(0,.1f,204),RallyWarehouse.Seat(false)};
            foreach(var at in positions)Require(Physics.OverlapCapsule(at+Vector3.up*.4f,at+Vector3.up*1.4f,.3f).All(c=>c is CharacterController),"Blocked original player path");
            Write("PASS "+key+" original spawn/walk/interaction path clear");
        }
        if(Arg("-finaleArt")=="baseline")return;
        if(!balcony)Require(!FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Any(b=>b.GetType().Name=="FinaleBalconyPresentation"),"Balcony art/sign/light still visible in warehouse");
        var wrapper=root.transform.Cast<Transform>().FirstOrDefault(t=>t.name.Contains(balcony?"VictoryBalconyArt":"WarehouseArt"));
        Require(wrapper!=null,"Missing finale wrapper");
        Require(wrapper.GetComponentsInChildren<Collider>(true).Length==0&&wrapper.GetComponentsInChildren<Animator>(true).Length==0&&wrapper.GetComponentsInChildren<Camera>(true).Length==0,"Unexpected expensive/control component");
        foreach(var renderer in wrapper.GetComponentsInChildren<Renderer>(true))foreach(var m in renderer.sharedMaterials)Require(m!=null&&m.shader!=null&&m.shader.isSupported,"Invalid material");
        if(balcony) {
            var presenter=wrapper.GetComponents<MonoBehaviour>().Single(b=>b.GetType().Name=="FinaleBalconyPresentation");
            Require((bool)presenter.GetType().GetProperty("Celebrating").GetValue(presenter),"Cheering stopped without speech content");
            Require((int)presenter.GetType().GetProperty("Spectators").GetValue(presenter)==100,"Wrong crowd count");
            Require((int)presenter.GetType().GetProperty("DrawCalls").GetValue(presenter)==18,"Unexpected crowd batching");
            Require(((AudioSource)Field(PresentationAudio.Instance,"celebration")).isPlaying,"Imported applause stopped");
        }
        if(Once(key+"-art-checked"))Write("PASS "+key+" imported art, valid materials, no colliders/cameras/Animators; public-only presentation");
    }
    void FlushMetrics()
    {
        foreach(var pair in frameTimes) {
            var values=pair.Value.OrderBy(x=>x).ToArray();
            File.WriteAllText(Path.Combine(folder,role+"-"+pair.Key+"-metrics.json"),JsonConvert.SerializeObject(new {samples=values.Length,fps=1000/pair.Value.Average(),meanMs=pair.Value.Average(),p95Ms=values[(int)((values.Length-1)*.95)],maxMs=values.Last(),managedBytes=UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong(),cpu=SystemInfo.processorType,gpu=SystemInfo.graphicsDeviceName,width=Screen.width,height=Screen.height}));
        }
    }
    System.Collections.IEnumerator RoomCapture(string label){launcher.enabled=false;yield return new WaitForSeconds(.15f);Capture(label);yield return new WaitForSeconds(.2f);launcher.enabled=true;}

    void Capture(string name){ScreenCapture.CaptureScreenshot(Path.Combine(folder,role+"-"+name+".png"));Write("CAPTURE "+name+" "+Screen.width+"x"+Screen.height);}
    void Leave(){if(leaving)return;leaving=true;Publish(Path.Combine(folder,"client-left"),"ok");Call(launcher,"LeaveSession");}
    void Finish(bool pass,string reason){if(done)return;done=true;Write((pass?"PASS ":"FAIL ")+reason);Application.Quit(pass?0:1);}
}
