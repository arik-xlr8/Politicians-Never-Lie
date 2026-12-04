#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Fusion;
using Newtonsoft.Json;
using UnityEngine;

// COPY ONLY INTO AN ISOLATED VERIFICATION PROJECT. Simulated assessments and
// accelerated timers are injected by this removable driver, never production.
public sealed class RevisionCampaignSmokeProbe : MonoBehaviour
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private FusionLauncher launcher;
    private MatchController match;
    private NetworkRunner runner;
    private string role, mode, output, signals, phaseKey, cityData;
    private float started, entered;
    private bool ready, done, leaving, sealedStream;
    private bool uiTest => Arg("-phase5aUI") != null;
    readonly HashSet<string> uiOnce = new HashSet<string>();
    private int prepDeadline=-1; private string prepFingerprint; private readonly HashSet<string> preparations=new HashSet<string>();
    private int turn = -1, lastCity = -1, rendererId, runnerId, phaseFrame;
    private readonly HashSet<string> visitedTurns = new HashSet<string>(), summaries = new HashSet<string>(), shortened = new HashSet<string>();
    private readonly Dictionary<int, NetworkId> avatars = new Dictionary<int, NetworkId>();
    private readonly Dictionary<int, string> locked = new Dictionary<int, string>();
    private readonly Dictionary<int, double[]> expectedOverall = new Dictionary<int, double[]>();
    private readonly int[] validCounts = new int[2];
    private bool captured, purchased, phoneRequested; private int beforePurchase;
    private int spent, electionCity = -1, actionTick; private string finalFingerprint;
    private RallyEvaluationRecord stale;
    private RallyEvaluationTicket staleTicket;
    private readonly System.Random expectedFirst = new System.Random(705);
    private static string Arg(string key) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, key); return i < 0 ? null : a[i + 1]; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot() { if (Arg("-task7Role") != null) new GameObject("TASK 7 REMOVABLE DEVELOPMENT FIXTURE").AddComponent<RevisionCampaignSmokeProbe>(); }
    private static object Field(object target, string name) => target.GetType().GetField(name, Hidden).GetValue(target);
    private static void SetField(object target, string name, object value) => target.GetType().GetField(name, Hidden).SetValue(target, value);
    private static object Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, Hidden).Invoke(target, args);
    private void Require(bool ok, string message) { if (!ok) throw new Exception(message); }
    private void Write(string message) => File.AppendAllText(output, message + "\n");
    private void Start()
    {
        role = Arg("-task7Role"); mode = Arg("-task7Mode"); output = Arg("-task7Output"); signals = Arg("-task7Signals");
        started = Time.realtimeSinceStartup; Application.runInBackground = true; Application.targetFrameRate = 60;
        launcher = FindFirstObjectByType<FusionLauncher>(); SetField(launcher, "playerName", role == "host" ? "Çağrı Öztürk" : "Şule İpek"); SetField(launcher, "roomName", Arg("-task7Session"));
        Write("TEST ONLY " + mode + ": explicit transcript fixtures; no microphone. Simulated results are labeled SIMULATED DEVELOPMENT FIXTURE.");
        StartCoroutine(BeginConnection());
    }
    private void Update() { if (!done) try { Check(); } catch (Exception e) { Finish(false, e.ToString()); } }
    private bool RealTurn => mode == "boundary" && (match.CurrentCityIndex > 0 || match.CurrentSpeechIndex == 5);
    private RallyAudienceState Audience => (RallyAudienceState)Field(match, "audienceState");
    private Dictionary<int, RallyCityVoteSnapshot> Votes => (Dictionary<int, RallyCityVoteSnapshot>)Field(match, "cityVoteSnapshots");
    private List<RallyEvaluationRecord> Records => (List<RallyEvaluationRecord>)Field(match.Evaluator, "records");
    private void Check()
    {
        Require(Time.realtimeSinceStartup - started < 600, "Campaign verification deadline.");
        var mic = launcher.GetComponent<RallyMicrophone>(); if (mic != null) mic.enabled = false;
        runner = (NetworkRunner)Field(launcher, "runner");
        if (leaving && runner == null) { Finish(true, "Client shutdown complete."); return; }
        if (runner == null || !runner.IsRunning) return;
        if (match == null)
        {
            match = runner.GetAllBehaviours<MatchController>().FirstOrDefault(); if (match == null) return;
            runnerId = runner.GetInstanceID(); rendererId = match.GetComponent<RallyCrowdRenderer>().GetInstanceID();
            if (role == "host")
            {
                SetField(match, "campaignRandom", new System.Random(705));
                match.Evaluator.FinalEvaluated += ObserveFinal;
                if (mode != "boundary") { match.Evaluator.enabled = false; Call(match, "ReportAIReadiness", true, "SIMULATED DEVELOPMENT FIXTURE readiness"); }
            }
        }
        if (!match.IsUsable) return;
        if (match.Phase == MatchPhase.Cancelled)
        {
            Require(role == "host" && File.Exists(Path.Combine(signals, "client-checkpoint")) &&
                match.CancellationReason.ToString().Contains("disconnected"), "Unexpected cancellation: " + match.CancellationReason);
            if (mode == "disconnect-summary") Require(lastCity == 0 && phaseKey.Contains("/RallyComplete/"), "Disconnect missed summary.");
            if (mode == "disconnect-preparation") Require(lastCity == 1 && phaseKey.Contains("/CityPreparation/"), "Disconnect missed preparation.");
            Finish(true, "Host disconnect cancellation without winner; locked historical results preserved."); return;
        }
        Require(!match.TestEvaluationEnabled && runner.GetInstanceID() == runnerId &&
            match.GetComponents<RallyCrowdRenderer>().Length == 1 && match.GetComponent<RallyCrowdRenderer>().GetInstanceID() == rendererId,
            "Duplicate runner/crowd presenter or manual bypass.");
        if (role == "client") Require(Audience == null && Votes.Count == 0, "Host secrets exist on client.");
        if (match.Phase == MatchPhase.Lobby)
        {
            if (uiTest && Time.realtimeSinceStartup-started>5) Shot("lobby-ready");
            if ((!uiTest || Time.realtimeSinceStartup-started>7) && !ready && match.CanSetReady(runner.LocalPlayer) && (mode != "boundary" || match.AIReady))
            { ready = true; match.SetLocalReady(true); }
            return;
        }
        string key = match.CurrentCityIndex + "/" + match.ElectionCityIndex + "/" + match.Phase + "/" + match.CurrentSpeechIndex;
        if (phaseKey != key)
        {
            phaseKey = key; entered = Time.realtimeSinceStartup; phaseFrame = Time.frameCount; Write("PHASE " + key + " completed=" + match.CompletedCities);
            if (role == "host" && mode == "boundary" && match.Phase == MatchPhase.StartingCountdown) match.Evaluator.enabled = false;
        }
        if(uiTest)CheckUI();
        if(match.OwnSecretaryCallOpen&&!match.SecretaryDecisionPending&&Time.realtimeSinceStartup-entered>.25f)
        { Call(launcher,"RespondSecretaryCall",false);Write("SECRETARY_REJECT_CONTINUE_DESK "+match.ElectionCityIndex); }
        Require(match.Phase != MatchPhase.WaitingForBothPlayersReady && match.Phase != MatchPhase.CityReadyCountdown && match.Phase != MatchPhase.StartingCountdown, "Obsolete passive gate");
        if (match.TransitionReadyOpen)
        {
            Require(!match.PhaseTimer.IsRunning, "Passive timer running");
            float gateAge = Time.realtimeSinceStartup - entered - (uiTest && match.CurrentCityIndex==0 ? 9 : 0);
            string gate = match.ReadyRevision.ToString();
            if (gateAge < .7f) Require(!match.CityPlayerOneReady && !match.CityPlayerTwoReady, "Readiness was not reset");
            if (gateAge > .8f && role == "host" && shortened.Add("stale/"+gate))
            {
                Call(match,"RPC_TransitionReady",match.TranscriptSession.ToString(),match.CurrentCityIndex,match.CurrentSpeechIndex,match.Phase,match.ReadyRevision-1,RpcInfo.FromLocal(runner, RpcChannel.Reliable, RpcHostMode.SourceIsHostPlayer));
                Require(!match.CityReadyFor(runner.LocalPlayer), "Stale revision accepted");
                Call(match,"RPC_TransitionReady","forged-session",match.CurrentCityIndex,match.CurrentSpeechIndex,match.Phase,match.ReadyRevision,RpcInfo.FromLocal(runner, RpcChannel.Reliable, RpcHostMode.SourceIsHostPlayer));
                Require(!match.CityReadyFor(runner.LocalPlayer), "Forged session accepted");
                Write("READY_RESET_NONE_STALE_REJECT "+gate);
            }
            if (gateAge > (role == "host" ? 1f : 2.4f) && shortened.Add("ready/"+gate))
            {
                Call(launcher,"SelectPanel",RallyHudPanel.SpeechResults);
                Require(!(bool)launcher.GetType().GetProperty("CanClickTransitionReady",Hidden).GetValue(launcher),"Ready clickable under notebook");
                Call(launcher,"SelectPanel",RallyHudPanel.None);
                match.ReadyForTransition(); match.ReadyForTransition();
                Write("READY_DUPLICATE "+gate+" phase="+match.Phase+" tick="+runner.Tick.Raw);
            }
            if(role=="host" && gateAge>1.5f && gateAge<2.2f)
                Require(match.CityPlayerOneReady && !match.CityPlayerTwoReady,"Single-player Ready did not hold gate");
        }
        if (match.TransitionReadyOpen && Time.realtimeSinceStartup - entered > .5f)
        {
            string publicKey = match.ReadyRevision.ToString();
            string ownPath = Path.Combine(signals, role + "-overall-" + publicKey);
            string publicOverall = JsonConvert.SerializeObject(new { first = match.FirstOverall, second = match.SecondOverall });
            if (!File.Exists(ownPath)) { File.WriteAllText(ownPath+".tmp", publicOverall); File.Move(ownPath+".tmp",ownPath); }
            string otherPath = Path.Combine(signals, (role == "host" ? "client" : "host") + "-overall-" + publicKey);
            if (File.Exists(otherPath)) Require(File.ReadAllText(otherPath) == publicOverall, "Peer public Overall mismatch");
        }
        if (match.Phase == MatchPhase.RoleTransition) Require(match.CurrentSpeechIndex == 0, "Extra review after second slot");
        if (match.ElectionCityIndex >= 0 && match.ElectionCityIndex != electionCity) { electionCity = match.ElectionCityIndex; purchased=captured=phoneRequested=false; }
        if (match.Phase == MatchPhase.ElectionCounting && role == "host" && Time.realtimeSinceStartup - entered > (uiTest?6:2) && shortened.Add("count/"+key))
        {
            typeof(MatchController).GetProperty("ElectionStartTick").SetValue(match, runner.Tick.Raw - match.ElectionDurationTicks);
            typeof(MatchController).GetProperty("PhaseTimer").SetValue(match, TickTimer.CreateFromTicks(runner, 1));
        }
        if (match.Phase == MatchPhase.PhoneSpending && match.OwnPhoneStateAvailable && !purchased && Time.realtimeSinceStartup - entered > .4f)
        {
            if (!match.PhoneInUseFor(runner.LocalPlayer)) { if (!phoneRequested) { Call(launcher,"SelectPanel",RallyHudPanel.None); phoneRequested = (bool)Call(launcher,"HandlePhoneKey"); } }
            else { if(uiTest && Time.realtimeSinceStartup-entered<2){Shot("phone-"+match.ElectionCityIndex);return;} beforePurchase = match.OwnPartyCredits; match.BuyLocalPhoneAction(0); purchased = true; }
        }
        if (match.Phase == MatchPhase.PhoneSpending && purchased && match.OwnPhonePurchased(0) && !captured)
        {
            Require(match.OwnPartyCredits == beforePurchase - 300, "Purchase HUD balance");
            Call(launcher,"ClosePhoneMenu",false); ScreenCapture.CaptureScreenshot(Path.Combine(signals,role+"-credits-purchased.png")); captured=true; spent+=300; File.WriteAllText(Path.Combine(signals,role+"-purchased-"+match.ElectionCityIndex),"ok");
            Write("PURCHASE_BALANCE " + beforePurchase + " -> " + match.OwnPartyCredits);
        }
        if (match.CitiesGenerated)
        {
            string value = JsonConvert.SerializeObject(match.Cities.ToArray());
            if (cityData == null) { cityData = value; Write("CITY_ORDER_AND_DISTRIBUTIONS " + value); }
            Require(value == cityData && match.Cities.Select(c => c.CityId).Distinct().Count() == 3, "City order/distribution regenerated.");
        }
        if (match.CurrentCityIndex >= 0 && lastCity != match.CurrentCityIndex)
        {
            lastCity = match.CurrentCityIndex;
            if (role == "host")
            {
                int selected = expectedFirst.Next(2) == 0 ? match.PlayerOne.PlayerId : match.PlayerTwo.PlayerId;
                Require(match.FirstSpeaker.PlayerId == selected, "First speaker did not use an independent draw for this city.");
                Require(Audience.Recipients(0) == 0 && Audience.Recipients(1) == 0 &&
                    Enumerable.Range(0, 100).All(n => Audience.Visual(n) == 0), "City influence/reactions did not reset.");
                if (stale != null)
                {
                    string before = StateFingerprint(); Records.Add(stale); Call(match.Evaluator, "Publish", stale); Records.Remove(stale);
                    Require(before == StateFingerprint() && !match.TryCompleteFinalEvaluation(staleTicket), "Old city result/completion changed current city.");
                }
                Write("CITY_RESET_PERSISTENCE_AND_STALE_REJECTION " + lastCity);
            }
        }
        if (role == "host")
        {
            foreach (var saved in Votes)
            {
                string hash = JsonConvert.SerializeObject(new { saved.Value.CityId, saved.Value.Population, saved.Value.FirstVotes, saved.Value.SecondVotes, saved.Value.SpecializationTransfer,
                    choices = Enumerable.Range(0, 100).Select(saved.Value.Allegiance).ToArray() });
                if (locked.ContainsKey(saved.Key)) Require(locked[saved.Key] == hash, "Historical city votes changed."); else locked.Add(saved.Key, hash);
            }
            Require(Votes.Count == match.CompletedCities, "City not locked exactly once.");
        }
        foreach (var receipt in match.OwnDonationReceipts)
        {
            var first = match.CityFirstSpeakers[receipt.City];
            var owner = receipt.Speech % 2 == 0 ? first : first == match.PlayerOne ? match.PlayerTwo : match.PlayerOne;
            Require(owner == runner.LocalPlayer && receipt.Earned >= 0 && receipt.Earned <= 1000, "Opponent receipt / invalid donation.");
        }
        Require(match.OwnDonationReceipts.Select(r => r.City + "/" + r.Speech).Distinct().Count() == match.OwnDonationReceipts.Count &&
            match.OwnDonationReceipts.Sum(r => r.Earned) == match.OwnPartyCredits + spent, "Duplicate donation / lost persistent credits.");
        if (Time.frameCount > phaseFrame + 1 && Time.realtimeSinceStartup - entered > .15f && match.CurrentCityIndex >= 0 && !match.InElectionRoom && !match.InVictory)
            Require(match.GetComponent<RallyCrowdRenderer>().VisibleSpectators == (match.Phase == MatchPhase.ElectionNightPending ? 0 : 100),
                "Active city NPC count: " + match.GetComponent<RallyCrowdRenderer>().VisibleSpectators);
        // Mute is session-local, persists across roles/cities, and cannot touch
        // the campaign fixture's permitted deterministic transcript submissions.
        var localMic=launcher.GetComponent<RallyMicrophone>();
        if(match.Phase==MatchPhase.CityPreparation){
            if(match.CurrentCityIndex==0 && shortened.Add("mute-initial"))localMic.SetMuted(true);
            if(match.CurrentCityIndex>0)Require(localMic.IsMuted,"Mute lost across city");
        }
        if(match.Phase==MatchPhase.SpeechPreparation){
            string prep=match.CurrentCityIndex+"/"+match.CurrentSpeechIndex;
            if(preparations.Add(prep)){
                prepDeadline=match.PhaseTimer.TargetTick.Value;
                Require(prepDeadline-runner.Tick.Raw<=5*runner.TickRate && prepDeadline-runner.Tick.Raw>=4*runner.TickRate,"Five-second synchronized preparation");
                if(role=="host")prepFingerprint=StateFingerprint();
                Write("PREP "+prep+" target="+prepDeadline+" tick="+runner.Tick.Raw+" speaker="+match.CurrentSpeaker+" counter="+match.Counterpropagandist);
                Shot("countdown-"+prep.Replace('/','-'));
            }
            Require(prepDeadline==match.PhaseTimer.TargetTick && !match.SpeechDeadline.IsRunning && match.SpeechStartTick==0 && !match.LocalCaptureWindowOpen && !match.CounterpropagandaWindowOpen,"Preparation consumed live window");
            Require(!mic.IsCapturing && !match.CanEndSpeech(runner.LocalPlayer)&&!match.CanReadyForTransition(runner.LocalPlayer)&&!match.CityPlayerOneReady&&!match.CityPlayerTwoReady,"Countdown input/capture guard");
            match.ReadyForTransition();match.EndLocalSpeech();
            if(role=="host"){
                Require(match.Transcripts==null&&Field(match,"audienceTurn")==null&&StateFingerprint()==prepFingerprint,"Preparation scoring/influence/money mutation");
                Call(match,"BeginSpeechPreparation");Call(match,"BeginSpeech");
                Require(match.Phase==MatchPhase.SpeechPreparation&&match.PhaseTimer.TargetTick==prepDeadline,"Repeated/early start accepted");
            }
            if(mode=="disconnect-countdown"&&Time.realtimeSinceStartup-entered>1) {Checkpoint("DISCONNECT_DURING_COUNTDOWN");return;}
        }
        if (match.Phase == MatchPhase.RallySpeech)
        {
            if (turn != match.SpeechStartTick)
            {
                Require(match.SpeechDeadline.TargetTick.Value - match.SpeechStartTick == 40 * runner.TickRate, "40 second host deadline");
                Require(preparations.Contains(match.CurrentCityIndex+"/"+match.CurrentSpeechIndex)&&match.SpeechStartTick==prepDeadline,"Live did not start exactly at prepared target tick");
                Write("LIVE tick="+match.SpeechStartTick+" prepTarget="+prepDeadline+" deadline="+match.SpeechDeadline.TargetTick);
                turn = match.SpeechStartTick; sealedStream = false; visitedTurns.Add(match.CurrentCityIndex + "/" + match.CurrentSpeechIndex);
                Require(match.CurrentSpeaker == (match.CurrentSpeechIndex % 2 == 0 ? match.FirstSpeaker :
                    match.FirstSpeaker == match.PlayerOne ? match.PlayerTwo : match.PlayerOne), "Alternating turn ownership failed.");
                if (role == "host") { Records.Clear(); SetField(match.Evaluator, "turnTick", turn); match.Evaluator.enabled = RealTurn; }
                if (lastCity > 0) match.SubmitLocalTranscript(staleTicket, match.TranscriptSession.ToString(), TranscriptRole.Speaker, 0, 100, 0, "STALE CITY");
            }
            if (Time.realtimeSinceStartup - entered > .2f)
            {
                Require(runner.GetAllBehaviours<RallyPlayer>().Count() == 2, "Avatar accumulation.");
                foreach (var player in new[] { match.PlayerOne, match.PlayerTwo })
                {
                    Require(runner.TryGetPlayerObject(player, out var obj), "Missing player object.");
                    if (avatars.ContainsKey(player.PlayerId)) Require(avatars[player.PlayerId] == obj.Id, "Avatar replaced between cities."); else avatars.Add(player.PlayerId, obj.Id);
                    Require(obj.GetComponent<RallyPlayer>().Role == (player == match.CurrentSpeaker ? RallyRole.Speaker : RallyRole.Audience), "Stale role positioning.");
                }
            }
            if (lastCity == 1 && match.CurrentSpeechIndex == 0 && !File.Exists(Path.Combine(signals,role+"-credits-rally.png")) && Time.realtimeSinceStartup - entered > .5f)
                ScreenCapture.CaptureScreenshot(Path.Combine(signals,role+"-credits-rally.png"));
            if (runner.LocalPlayer == match.CurrentSpeaker && Time.realtimeSinceStartup - entered > new[]{100f,31.5f,16.5f,.8f,.8f,100f}[match.CurrentCityIndex*2+match.CurrentSpeechIndex]) match.EndLocalSpeech();
        }
        if (match.Phase == MatchPhase.AwaitingFinalEvaluation)
        {
            if (!sealedStream)
            {
                int count=(match.SpeechDurationMs+14999)/15000;
                for(int i=0;i<count;i++){
                    string text="Oyuncu "+runner.LocalPlayer.PlayerId+" bölüm "+i+". Eğitim ve ulaşım için somut sözüm.";
                    match.SubmitLocalTranscript(match.EvaluationTicket,match.TranscriptSession.ToString(),runner.LocalPlayer==match.CurrentSpeaker?TranscriptRole.Speaker:TranscriptRole.Counterpropagandist,i,Math.Min((i+1)*15000,match.SpeechDurationMs),0,text);
                }
                match.SealLocalTranscript(match.EvaluationTicket,match.TranscriptSession.ToString(),count,TranscriptStatus.Complete);sealedStream=true;
                Write("TRANSCRIPT_FINAL segments="+count+" endMs="+match.SpeechDurationMs+" early="+match.SpeechEndedEarly);
                if (role == "client") staleTicket = match.EvaluationTicket;
            }
            Require(!match.CanReadyForTransition(runner.LocalPlayer), "Ready accepted before AI");
            match.ReadyForTransition();
            if (shortened.Add("early-rpc/"+key)) Call(match,"RPC_TransitionReady",match.TranscriptSession.ToString(),match.CurrentCityIndex,match.CurrentSpeechIndex,match.Phase,match.ReadyRevision, RpcInfo.FromLocal(runner,RpcChannel.Reliable,RpcHostMode.SourceIsHostPlayer));
            Require(!match.CityPlayerOneReady && !match.CityPlayerTwoReady,"Pending AI retained Ready");
            if (role == "host" && !RealTurn && match.Transcripts.Ready && Records.Count == 0 && Time.realtimeSinceStartup-entered > 1.5f) { Write("AI_BARRIER_BOTH_ROLES "+key); SimulateValidatedFinals(); }
        }
        if (match.Phase == MatchPhase.RallyComplete && Time.realtimeSinceStartup - entered > .4f && summaries.Add(lastCity.ToString()))
        {
            Require(visitedTurns.Count(v => v.StartsWith(lastCity + "/")) == 2 &&
                match.OwnDonationReceipts.Count(r => r.City == lastCity) == 1, "Two speeches / one own receipt per city.");
            Write("SUMMARY_PRIVATE_ONE_RECEIPT " + lastCity);
        }
        if (mode == "disconnect-summary" && lastCity == 0 && match.Phase == MatchPhase.RallyComplete && Time.realtimeSinceStartup - entered > .4f)
        { Checkpoint("DISCONNECT_DURING_SUMMARY"); return; }
        if (mode == "disconnect-preparation" && lastCity == 1 && match.Phase == MatchPhase.CityPreparation && Time.realtimeSinceStartup - entered > .3f)
        { Checkpoint("DISCONNECT_DURING_NEXT_PREPARATION"); return; }
        if (mode == "boundary" && lastCity == 1 && match.Phase == MatchPhase.RoleTransition && Time.realtimeSinceStartup - entered > .6f)
        { Require(match.OwnDonationReceipts.Count >= 3, "Boundary lost own history."); Checkpoint("REAL_OLLAMA_ACROSS_CITY_BOUNDARY"); return; }
        float age=Time.realtimeSinceStartup-entered;
        if (match.Phase == MatchPhase.PhoneSpending && age > 2f && File.Exists(Path.Combine(signals,"host-purchased-"+match.ElectionCityIndex)) && File.Exists(Path.Combine(signals,"client-purchased-"+match.ElectionCityIndex)))
        {
            Require(visitedTurns.Count == 6 && summaries.Count == 3 && match.CompletedCities == 3 &&
                match.FirstOverall.CompletedSpeeches == 3 && match.SecondOverall.CompletedSpeeches == 3 && match.OwnDonationReceipts.Count == 3,"Campaign final totals");
            if(role=="host" && shortened.Add("phone/"+key)){
                Require(locked.Count==3 && Votes.Values.Sum(v=>v.Population)==345000,"Three immutable snapshots");
                Require(match.PhaseTimer.TargetTick.Value-match.PhoneStartTick==15*runner.TickRate,"Phone timer changed");
            }
        }
        if(role=="host" && match.Phase==MatchPhase.RunoffSpeech && age>.6f && shortened.Add("runoff/"+key)) typeof(MatchController).GetProperty("PhaseTimer").SetValue(match,TickTimer.CreateFromTicks(runner,1));
        if(role=="host" && match.Phase==MatchPhase.RunoffEvaluation){
            var result=new RallyAIResult(60,Enumerable.Repeat(60,6).ToArray(),Enumerable.Repeat(60,5).ToArray(),"CONTROLLED RUNOFF",Enumerable.Repeat("CONTROLLED",6).ToArray(),"SIMULATED",0,0);
            Require(match.CompleteRunoff(match.CaptureTicket,result,1),"Controlled runoff gate");
        }
        if(role=="host" && (match.Phase==MatchPhase.CityResultDisplay || match.Phase==MatchPhase.VictoryAnnouncement) && age>1 && shortened.Add("result/"+key))
            typeof(MatchController).GetProperty("PhaseTimer").SetValue(match,TickTimer.CreateFromTicks(runner,1));
        if(match.InVictory){
            Require(match.FinalizedElectionCities==3 && match.FirstCitiesWon+match.SecondCitiesWon==3 && Math.Max(match.FirstCitiesWon,match.SecondCitiesWon)>=2,"Two of three majority");
            string fingerprint=JsonConvert.SerializeObject(new{results=match.ElectionResults.ToArray(),first=match.FirstOverall,second=match.SecondOverall,credits=match.OwnPartyCredits});
            if(finalFingerprint==null)finalFingerprint=fingerprint;Require(finalFingerprint==fingerprint,"Finale changed public results/Overall or private credits");
            if(match.Phase==MatchPhase.BalconySpeech){
                Require(match.PhaseTimer.TargetTick.Value-match.BalconyStartTick==60*runner.TickRate,"Balcony unchanged");
                var finale=launcher.GetComponent<BalconyVoice>();
                var pcm=Enumerable.Repeat(.02f,1600).ToArray();
                Require(!(bool)Call(finale,"SendFrame",pcm),"Muted balcony sent audio");
                if(age>1 && runner.LocalPlayer==match.ElectionWinner)match.EndLocalSpeech();
            }
            if(match.Phase==MatchPhase.WarehouseInteraction){
                var finale=launcher.GetComponent<BalconyVoice>();
                Require(localMic.IsMuted && !(bool)Call(finale,"SendFrame",new float[1600]),"Muted warehouse sent audio");
                if(role=="host" && age>.5f && runner.TryGetPlayerObject(match.ElectionWinner,out var winnerObject))winnerObject.GetComponent<NetworkCharacterController>().Teleport(RallyWarehouse.InteractionPoint+Vector3.back,Quaternion.identity);
                if(uiTest && age>1 && age<4 && runner.LocalPlayer!=match.ElectionWinner){
                    match.ActivateLocalWarehouse();Require(!match.CanActivateWarehouse(runner.LocalPlayer),"Loser allowed to fire");
                }
                if(age>(uiTest?4:1)){
                    if(uiTest && runner.LocalPlayer==match.ElectionWinner){
                        Call(launcher,"SelectPanel",RallyHudPanel.None);SetField(launcher,"uiToggleFrame",Time.frameCount-2);
                        Call(launcher,"EnterGameplayInput");Call(launcher,"HandleWarehouseClick");
                    }else match.ActivateLocalWarehouse();
                }
            }
            if(match.Phase==MatchPhase.WarehouseAction){
                if(actionTick==0)actionTick=match.WarehouseActionTick;
                Require(actionTick==match.WarehouseActionTick && match.PhaseTimer.TargetTick.Value-actionTick==6*runner.TickRate,"Script single event and duration");
                match.ActivateLocalWarehouse();
            }
            if(match.Phase==MatchPhase.MatchComplete && age>.5f){
                Require(actionTick>0 && match.MatchCompleteTick-actionTick==6*runner.TickRate,"Match completion deadline");
                string completePath=Path.Combine(signals,role+"-full-complete");
                if(!File.Exists(completePath)) { File.WriteAllText(completePath+".tmp",JsonConvert.SerializeObject(new{winner=match.ElectionWinner.PlayerId,first=match.FirstCitiesWon,second=match.SecondCitiesWon})); File.Move(completePath+".tmp",completePath); }
                if(File.Exists(Path.Combine(signals,"host-full-complete"))&&File.Exists(Path.Combine(signals,"client-full-complete"))){
                    Require(File.ReadAllText(Path.Combine(signals,"host-full-complete"))==File.ReadAllText(Path.Combine(signals,"client-full-complete")),"Peer winner differs");
                    Require(preparations.Count==6&&shortened.Count(x=>x.StartsWith("ready/"))==9,"Expected preparation/review/summary gates for all 3 cities");done=true;Write("PASS THREE_CITY_SIX_SPEECH_FULL_MATCH: nine Ready gates, three elections/purchases, majority, balcony, warehouse, MatchComplete");StartCoroutine(ExitComplete());
                }
            }
        }
    }
    private System.Collections.IEnumerator ExitComplete(){
        if(uiTest){
            yield return new WaitForSeconds(1);Shot("final-results");yield return new WaitForSeconds(1);
            Call(launcher,"ReturnToMainMenu");float until=Time.realtimeSinceStartup+15;
            while((Field(launcher,"runner")!=null || (bool)Field(launcher,"stopping"))&&Time.realtimeSinceStartup<until)yield return null;
            if(Field(launcher,"runner")!=null||Field(launcher,"completedMatch")!=null){Write("FAIL Return menu runner cleanup");Application.Quit(1);yield break;}
            Require(!(bool)Field(launcher,"electionUiHidden")&&!launcher.GetComponent<RallyMicrophone>().IsMuted,"New-session local reset");
            yield return new WaitForSeconds(1);Shot("returned-menu");Write("PASS RETURN_MENU_CLEANUP");
        }yield return new WaitForSeconds(1);Application.Quit(0);
    }
    private System.Collections.IEnumerator BeginConnection(){
        if(uiTest){yield return new WaitForSeconds(1);Shot("initial-menu");yield return new WaitForSeconds(1);}
        Call(launcher,"StartConnection",role=="host"?GameMode.Host:GameMode.Client);
    }
    private void Shot(string name){if(uiOnce.Add("shot/"+name))StartCoroutine(Capture(name));}
    private System.Collections.IEnumerator Capture(string name){yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(signals,role+"-"+name+".png"));Write("SCREEN "+name+" "+Screen.width+"x"+Screen.height);}
    private void CheckUI(){
        float age=Time.realtimeSinceStartup-entered;
        if(match.CurrentCityIndex==0 && match.Phase==MatchPhase.CityPreparation){
            if(age>1)Shot("preparation");
            if(age>2 && uiOnce.Add("audio-open"))Call(launcher,"SelectPanel",RallyHudPanel.Audio);
            if(age>3)Shot("audio-settings");
            if(age>4 && uiOnce.Add("audio-levels"))CheckAudio();
            if(age>6 && uiOnce.Add("audio-close"))Call(launcher,"SelectPanel",RallyHudPanel.None);
        }
        if(match.CurrentCityIndex==0 && match.Phase==MatchPhase.RoleTransition){
            if(age>1)Shot("speech-history");
            if(age>2 && uiOnce.Add("transcript-open"))Call(launcher,"OpenSpeechDetail",true);
            if(age>3)Shot("exact-transcript");
            if(age>4 && uiOnce.Add("transcript-close"))Call(launcher,"CloseDetail");
            if(age>5 && uiOnce.Add("secretary-open"))Call(launcher,"SelectPanel",RallyHudPanel.Assistant);
            if(age>6)Shot("sekreter");
            if(age>7 && uiOnce.Add("secretary-close"))Call(launcher,"SelectPanel",RallyHudPanel.None);
        }
        if(match.CurrentCityIndex==0 && match.Phase==MatchPhase.RallyComplete && age>1)Shot("city-summary");
        if(match.Phase==MatchPhase.RallySpeech && age>.4f)Shot("rally-"+match.CurrentCityIndex+"-"+match.CurrentSpeechIndex);
        if(match.Phase==MatchPhase.ElectionCounting && match.ElectionCityIndex==0){
            if(age>1 && uiOnce.Add("election-default")){Require((bool)Field(launcher,"electionUiHidden"),"Election UI did not start hidden");Shot("election-default-tv");Write("PASS ELECTION_DEFAULT_HIDDEN");}
            if(age>2 && uiOnce.Add("election-tab-show")){Call(launcher,"ToggleInteractiveUI");Require(!(bool)Field(launcher,"electionUiHidden")&&!(bool)Field(launcher,"gameplayCaptured"),"Tab did not open");}
            if(age>3)Shot("election-tab-open");
            if(age>4 && uiOnce.Add("election-tab-hide")){Call(launcher,"ToggleInteractiveUI");Require((bool)Field(launcher,"electionUiHidden"),"Tab did not close");Write("PASS ELECTION_TAB_TOGGLE");}
        }
        if(match.Phase==MatchPhase.WarehouseInteraction && age>1){
            var held=FindFirstObjectByType<HeldFinalePistol>();Require(held!=null&&held.Attached,"Winner hand not attached");
            Require(held.Hand.GetComponentInParent<RallyPlayer>().Object.InputAuthority==match.ElectionWinner,"Pistol on wrong identity");
            if(age>1 && uiOnce.Add("warehouse-ui-guard")){
                Call(launcher,"SelectPanel",RallyHudPanel.Audio);Call(launcher,"HandleWarehouseClick");
                Require(match.Phase==MatchPhase.WarehouseInteraction,"UI click fired");Call(launcher,"SelectPanel",RallyHudPanel.None);
                SetField(launcher,"uiToggleFrame",Time.frameCount-2);Call(launcher,"EnterGameplayInput");
            }
            if(age>2){Shot("pistol-in-hand");if(uiOnce.Add("hand-measure"))Write("HAND " + held.Hand.position+" camera="+((RallyPlayer)Field(launcher,"localPlayer")).ViewCamera.transform.position);}
        }
        if(match.Phase==MatchPhase.WarehouseAction){
            float elapsed=(runner.Tick.Raw-match.WarehouseActionTick)/(float)runner.TickRate;
            if(elapsed>1.02f)Shot("shot-impact");
            if(elapsed>2.5f){
                var fall=FindFirstObjectByType<WarehouseFallPresentation>();var shot=FindFirstObjectByType<FinaleShotPresentation>();
                Require(fall!=null&&fall.Settled&&fall.Starts==1&&shot.ShotCount==1,"Duplicate shot or unsettled fall");
                Require(fall.Body.GetComponentInParent<RallyPlayer>().Object.InputAuthority!=match.ElectionWinner,"Wrong player fell");
                Require(fall.BodyBounds.min.y>=.025f&&fall.BodyBounds.min.y<.07f,"Fallen body floor contact");
                Shot("fallen-body");if(uiOnce.Add("fall-pass"))Write("PASS SINGLE_HOST_SHOT_FALL_FLOOR");
            }
        }
    }
    private void CheckAudio(){
        var audio=launcher.GetComponent<PresentationAudio>();var saved=Enum.GetValues(typeof(PresentationAudio.Bus)).Cast<PresentationAudio.Bus>().Select(audio.Level).ToArray();
        try{
            audio.SetLevel(PresentationAudio.Bus.Master,0);audio.SetLevel(PresentationAudio.Bus.SFX,1);
            audio.Effect(9,Vector3.zero,.5f);var sources=(AudioSource[])Field(audio,"effects");var played=sources.First(x=>x.clip!=null&&x.clip.name=="step0");
            Require(played.volume==0,"Master zero did not mute SFX");audio.SetLevel(PresentationAudio.Bus.Master,1);
            Require(played.volume>0,"Sound started at zero cannot recover");
            foreach(PresentationAudio.Bus bus in Enum.GetValues(typeof(PresentationAudio.Bus))){audio.SetLevel(bus,.37f);Require(Mathf.Abs(audio.Level(bus)-.37f)<.001f&&Mathf.Abs(PlayerPrefs.GetFloat("PNL.Audio."+bus)-.37f)<.001f,"Gain/persistence");}
            var voiceSource=new GameObject("TEMP AUDIO ASSERT").AddComponent<AudioSource>();audio.BindVoice(voiceSource,.5f);
            Require(Mathf.Abs(voiceSource.volume-.37f*.37f*.5f)<.001f&&voiceSource.outputAudioMixerGroup==audio.Group(PresentationAudio.Bus.Voice),"Voice bus gain/routing");Destroy(voiceSource.gameObject);
            Require(launcher.GetComponent<RallyMicrophone>().IsMuted,"Playback slider changed microphone routing");
            audio.ResetLevels();float[] defaults={.85f,1,.3f,.45f,.35f,.2f};for(int i=0;i<6;i++)Require(Mathf.Abs(audio.Level((PresentationAudio.Bus)i)-defaults[i])<.001f,"Explicit reset defaults");
            Write("PASS AUDIO_ZERO_START_RECOVERY_SIX_GAINS_PERSISTENCE_VOICE_BUS_STT_UNCHANGED");
        }finally{for(int i=0;i<saved.Length;i++)audio.SetLevel((PresentationAudio.Bus)i,saved[i]);}
    }
    private string StateFingerprint() => JsonConvert.SerializeObject(new { a = Audience.Balance(0), b = Audience.Balance(1),
        x = Audience.Overall(0, 0), y = Audience.Overall(1, 0), visual = Enumerable.Range(0, 100).Select(Audience.Visual).ToArray() });
    private void SimulateValidatedFinals()
    {
        Require(match.Transcripts.StatusFor(match.PlayerOne.PlayerId) == TranscriptStatus.Complete &&
            !match.Transcripts.TextFor(match.PlayerOne.PlayerId).Contains("STALE"), "Transcript fixture identity failed.");
        foreach (var player in new[] { match.CurrentSpeaker, match.Counterpropagandist }) foreach(int segment in Enumerable.Range(0,match.Transcripts.SegmentsFor(player.PlayerId).Count).Concat(new[]{-1}))
        {
            bool final=segment==-1;
            int score = 60 + (match.CurrentCityIndex * 5 + match.CurrentSpeechIndex) % 30;
            var id = new RallyAIIdentity { requestId = Guid.NewGuid().ToString("N"), match = match.TranscriptSession.ToString(),
                city = match.CurrentCityIndex, speech = match.CurrentSpeechIndex, startTick = match.SpeechStartTick, player = player.PlayerId,
                role = player == match.CurrentSpeaker ? "Speaker" : "Counterpropagandist", segment = segment, final = final };
            var record = new RallyEvaluationRecord(id, final?match.Transcripts.TextFor(player.PlayerId):match.Transcripts.SegmentsFor(player.PlayerId)[segment].Text, "", Time.realtimeSinceStartup) { Status = RallyAIStatus.Complete,
                Result = new RallyAIResult(score, player == match.PlayerOne ? new[] { score, 0, 0, 0, 0, 0 } : Enumerable.Repeat(score, 6).ToArray(), Enumerable.Repeat(score, 5).ToArray(),
                    "SIMULATED DEVELOPMENT FIXTURE", Enumerable.Repeat("SIMULATED", 6).ToArray(), "SIMULATED", 0, 0) };
            Records.Add(record); Call(match.Evaluator, "Publish", record);
            if (final && player == match.CurrentSpeaker) { stale = record; staleTicket = match.EvaluationTicket; }
        }
        Require(Records.Count==2*((match.SpeechDurationMs+14999)/15000+1)&&Records.Count<=8,"Full capacity/final records missing");
        Write("EVALUATION_BARRIER records="+Records.Count+" lastText="+match.Transcripts.TextFor(match.CurrentSpeaker.PlayerId));
        Require(match.TryCompleteFinalEvaluation(match.EvaluationTicket) && !match.TryCompleteFinalEvaluation(match.EvaluationTicket), "Final gate or duplicate completion.");
        // Phase F publishes final views only after both finals commit atomically.
        foreach (var record in Records.Where(r => r.Identity.final)) { match.SendEvaluationView(record); ObserveFinal(record); }
    }
    private void ObserveFinal(RallyEvaluationRecord record)
    {
        if (record.Identity.role != "Speaker" || record.Identity.city != match.CurrentCityIndex) return;
        Require(record.Result != null, "Expected nonempty scored fixture.");
        int p = record.Identity.player == match.PlayerOne.PlayerId ? 0 : 1;
        double[] expected = record.Result.Ideologies.Select(v => (double)v).ToArray();
        if (expectedOverall.TryGetValue(p, out var previous)) for (int a = 0; a < 6; a++) expected[a] = (previous[a] * validCounts[p] + expected[a]) / (validCounts[p] + 1);
        expectedOverall[p] = expected; validCounts[p]++;
        for (int a = 0; a < 6; a++) Require(Math.Abs(Audience.Overall(p, a) - expected[a]) < 1e-7, "Persistent Overall mismatch.");
        int balance = Audience.Balance(p); Call(match, "OnAudienceFinal", record);
        Require(Audience.Balance(p) == balance, "Duplicate final awarded money.");
        Write((record.Result.Model == "SIMULATED" ? "SIMULATED" : "REAL_OLLAMA") + "_FINAL " + JsonConvert.SerializeObject(new {
            record.Identity, record.Result.Quality, record.Result.Ideologies, record.Latency, record.Result.Model, record.Context }));
    }
    private void Checkpoint(string text)
    {
        Write(text); File.WriteAllText(Path.Combine(signals, role + "-checkpoint"), text);
        if (role == "client" && File.Exists(Path.Combine(signals, "host-checkpoint"))) { leaving = true; Call(launcher, "LeaveSession"); }
    }
    private void Finish(bool success, string text) { done = true; Write((success ? "PASS " : "FAIL ") + text); Application.Quit(success ? 0 : 1); }
}
#endif

