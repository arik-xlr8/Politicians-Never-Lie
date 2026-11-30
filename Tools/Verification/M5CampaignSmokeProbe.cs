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
public sealed class M5CampaignSmokeProbe : MonoBehaviour
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private FusionLauncher launcher;
    private MatchController match;
    private NetworkRunner runner;
    private string role, mode, output, signals, phaseKey, cityData;
    private float started, entered;
    private bool ready, done, leaving, sealedStream;
    private int turn = -1, lastCity = -1, rendererId, runnerId, phaseFrame;
    private readonly HashSet<string> visitedTurns = new HashSet<string>(), summaries = new HashSet<string>(), shortened = new HashSet<string>();
    private readonly Dictionary<int, NetworkId> avatars = new Dictionary<int, NetworkId>();
    private readonly Dictionary<int, string> locked = new Dictionary<int, string>();
    private readonly Dictionary<int, double[]> expectedOverall = new Dictionary<int, double[]>();
    private int readyCity = -1; private bool captured, purchased, phoneRequested; private int beforePurchase;
    private RallyEvaluationRecord stale;
    private RallyEvaluationTicket staleTicket;
    private readonly System.Random expectedFirst = new System.Random(705);
    private static string Arg(string key) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, key); return i < 0 ? null : a[i + 1]; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot() { if (Arg("-task7Role") != null) new GameObject("TASK 7 REMOVABLE DEVELOPMENT FIXTURE").AddComponent<M5CampaignSmokeProbe>(); }
    private static object Field(object target, string name) => target.GetType().GetField(name, Hidden).GetValue(target);
    private static void SetField(object target, string name, object value) => target.GetType().GetField(name, Hidden).SetValue(target, value);
    private static object Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, Hidden).Invoke(target, args);
    private void Require(bool ok, string message) { if (!ok) throw new Exception(message); }
    private void Write(string message) => File.AppendAllText(output, message + "\n");
    private void Start()
    {
        role = Arg("-task7Role"); mode = Arg("-task7Mode"); output = Arg("-task7Output"); signals = Arg("-task7Signals");
        started = Time.realtimeSinceStartup; Application.runInBackground = true; Application.targetFrameRate = 60;
        launcher = FindFirstObjectByType<FusionLauncher>(); SetField(launcher, "playerName", role == "host" ? "M5 Host" : "M5 Client"); SetField(launcher, "roomName", Arg("-task7Session"));
        Write("TEST ONLY " + mode + ": explicit transcript fixtures; no microphone. Simulated results are labeled SIMULATED DEVELOPMENT FIXTURE.");
        Call(launcher, "StartConnection", role == "host" ? GameMode.Host : GameMode.Client);
    }
    private void Update() { if (!done) try { Check(); } catch (Exception e) { Finish(false, e.ToString()); } }
    private bool RealTurn => mode == "boundary" && (match.CurrentCityIndex > 0 || match.CurrentSpeechIndex == 5);
    private RallyAudienceState Audience => (RallyAudienceState)Field(match, "audienceState");
    private Dictionary<int, RallyCityVoteSnapshot> Votes => (Dictionary<int, RallyCityVoteSnapshot>)Field(match, "cityVoteSnapshots");
    private List<RallyEvaluationRecord> Records => (List<RallyEvaluationRecord>)Field(match.Evaluator, "records");
    private void Check()
    {
        Require(Time.realtimeSinceStartup - started < 360, "Campaign verification deadline.");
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
            if (!ready && match.CanSetReady(runner.LocalPlayer) && (mode != "boundary" || match.AIReady))
            { ready = true; match.SetLocalReady(true); }
            return;
        }
        string key = match.CurrentCityIndex + "/" + match.Phase + "/" + match.CurrentSpeechIndex;
        if (phaseKey != key)
        {
            phaseKey = key; entered = Time.realtimeSinceStartup; phaseFrame = Time.frameCount; Write("PHASE " + key + " completed=" + match.CompletedCities);
            if (role == "host" && mode == "boundary" && match.Phase == MatchPhase.StartingCountdown) match.Evaluator.enabled = false;
        }
        bool accelerate = mode != "boundary" || (match.CurrentCityIndex <= 0 && match.CurrentSpeechIndex < 5);
        if (role == "host" && accelerate && shortened.Add(key) &&
            (match.Phase == MatchPhase.StartingCountdown || match.Phase == MatchPhase.CityPreparation ||
             match.Phase == MatchPhase.RoleTransition || match.Phase == MatchPhase.CityReadyCountdown || match.Phase == MatchPhase.RallyComplete))
            typeof(MatchController).GetProperty("PhaseTimer").SetValue(match, TickTimer.CreateFromSeconds(runner,
                mode == "disconnect-summary" && match.Phase == MatchPhase.RallyComplete ? 3 : 1));
        if (match.Phase == MatchPhase.WaitingForBothPlayersReady && Time.realtimeSinceStartup - entered > (role == "host" ? .3f : 1f) && readyCity != lastCity)
        { readyCity = lastCity; match.ReadyForNextCity(); match.ReadyForNextCity(); Write("READY " + lastCity); }
        if (match.Phase == MatchPhase.CityPreparation) Require(!match.CityPlayerOneReady && !match.CityPlayerTwoReady, "Ready reset");
        if (match.Phase == MatchPhase.RoleTransition) Require(match.CurrentSpeechIndex == 0, "Extra review after second slot");
        if (match.Phase == MatchPhase.ElectionCounting && role == "host" && Time.realtimeSinceStartup - entered > 2)
        {
            typeof(MatchController).GetProperty("ElectionStartTick").SetValue(match, runner.Tick.Raw - match.ElectionDurationTicks);
            typeof(MatchController).GetProperty("PhaseTimer").SetValue(match, TickTimer.CreateFromTicks(runner, 1));
        }
        if (match.Phase == MatchPhase.PhoneSpending && match.OwnPhoneStateAvailable && !purchased && Time.realtimeSinceStartup - entered > .4f)
        {
            if (!match.PhoneInUseFor(runner.LocalPlayer)) { if (!phoneRequested) { Call(launcher,"SelectPanel",RallyHudPanel.None); phoneRequested = (bool)Call(launcher,"HandlePhoneKey"); } }
            else { beforePurchase = match.OwnPartyCredits; match.BuyLocalPhoneAction(0); purchased = true; }
        }
        if (match.Phase == MatchPhase.PhoneSpending && purchased && match.OwnPhonePurchased(0) && !captured)
        {
            Require(match.OwnPartyCredits == beforePurchase - 300, "Purchase HUD balance");
            Call(launcher,"ClosePhoneMenu",false); ScreenCapture.CaptureScreenshot(Path.Combine(signals,role+"-credits-purchased.png")); captured=true; File.WriteAllText(Path.Combine(signals,role+"-purchased"),"ok");
            Write("PURCHASE_BALANCE " + beforePurchase + " -> " + match.OwnPartyCredits);
        }
        if (match.CitiesGenerated)
        {
            string value = JsonConvert.SerializeObject(match.Cities.ToArray());
            if (cityData == null) { cityData = value; Write("CITY_ORDER_AND_DISTRIBUTIONS " + value); }
            Require(value == cityData && match.Cities.Select(c => c.CityId).Distinct().Count() == 5, "City order/distribution regenerated.");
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
                string hash = JsonConvert.SerializeObject(new { saved.Value.CityId, saved.Value.Population,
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
            match.OwnDonationReceipts.Sum(r => r.Earned) == match.OwnPartyCredits + (match.OwnPhonePurchased(0) ? 300 : 0), "Duplicate donation / lost persistent credits.");
        if (Time.frameCount > phaseFrame + 1 && Time.realtimeSinceStartup - entered > .15f && match.CurrentCityIndex >= 0 && !match.InElectionRoom)
            Require(match.GetComponent<RallyCrowdRenderer>().VisibleSpectators == (match.Phase == MatchPhase.ElectionNightPending ? 0 : 100),
                "Active city NPC count: " + match.GetComponent<RallyCrowdRenderer>().VisibleSpectators);
        if (match.Phase == MatchPhase.RallySpeech)
        {
            if (turn != match.SpeechStartTick)
            {
                Require(match.SpeechDeadline.TargetTick.Value - match.SpeechStartTick == 90 * runner.TickRate, "90 second host deadline");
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
            if (runner.LocalPlayer == match.CurrentSpeaker && Time.realtimeSinceStartup - entered > (RealTurn ? 2 : .8f)) match.EndLocalSpeech();
        }
        if (match.Phase == MatchPhase.AwaitingFinalEvaluation)
        {
            if (!sealedStream)
            {
                string text = "Belediye bütçesini halka açık yayınlayacağız. Eğitim ve ulaşım hizmetlerini geliştireceğiz.";
                match.SubmitLocalTranscript(match.EvaluationTicket, match.TranscriptSession.ToString(),
                    runner.LocalPlayer == match.CurrentSpeaker ? TranscriptRole.Speaker : TranscriptRole.Counterpropagandist, 0, match.SpeechDurationMs, 0, text);
                match.SealLocalTranscript(match.EvaluationTicket, match.TranscriptSession.ToString(), 1, TranscriptStatus.Complete); sealedStream = true;
                if (role == "client") staleTicket = match.EvaluationTicket;
            }
            if (role == "host" && !RealTurn && match.Transcripts.Ready && Records.Count == 0) SimulateValidatedFinals();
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
        if (match.Phase == MatchPhase.PhoneSpending && Time.realtimeSinceStartup - entered > 3f && File.Exists(Path.Combine(signals,"host-purchased")) && File.Exists(Path.Combine(signals,"client-purchased")))
        {
            Require(visitedTurns.Count == 10 && summaries.Count == 5 && match.CompletedCities == 5 &&
                match.FirstOverall.CompletedSpeeches == 5 && match.SecondOverall.CompletedSpeeches == 5 &&
                match.OwnDonationReceipts.Count == 5, "Campaign final totals.");
            if (role == "host") Require(locked.Count == 5 && Votes.Values.Sum(v => v.Population) == 495000, "Private election boundary incomplete.");
            Require(purchased && captured && match.OwnPhonePurchased(0), "Actual owner purchase receipt"); Checkpoint("FIVE_CITY_10_SPEECH_CAMPAIGN_ELECTION");
        }
    }
    private string StateFingerprint() => JsonConvert.SerializeObject(new { a = Audience.Balance(0), b = Audience.Balance(1),
        x = Audience.Overall(0, 0), y = Audience.Overall(1, 0), visual = Enumerable.Range(0, 100).Select(Audience.Visual).ToArray() });
    private void SimulateValidatedFinals()
    {
        Require(match.Transcripts.StatusFor(match.PlayerOne.PlayerId) == TranscriptStatus.Complete &&
            !match.Transcripts.TextFor(match.PlayerOne.PlayerId).Contains("STALE"), "Transcript fixture identity failed.");
        foreach (bool final in new[] { false, true }) foreach (var player in new[] { match.CurrentSpeaker, match.Counterpropagandist })
        {
            int score = 60 + (match.CurrentCityIndex * 5 + match.CurrentSpeechIndex) % 30;
            var id = new RallyAIIdentity { requestId = Guid.NewGuid().ToString("N"), match = match.TranscriptSession.ToString(),
                city = match.CurrentCityIndex, speech = match.CurrentSpeechIndex, startTick = match.SpeechStartTick, player = player.PlayerId,
                role = player == match.CurrentSpeaker ? "Speaker" : "Counterpropagandist", segment = final ? -1 : 0, final = final };
            var record = new RallyEvaluationRecord(id, "SIMULATED DEVELOPMENT FIXTURE", "", Time.realtimeSinceStartup) { Status = RallyAIStatus.Complete,
                Result = new RallyAIResult(score, Enumerable.Repeat(score, 6).ToArray(), Enumerable.Repeat(score, 5).ToArray(),
                    "SIMULATED DEVELOPMENT FIXTURE", Enumerable.Repeat("SIMULATED", 6).ToArray(), "SIMULATED", 0, 0) };
            Records.Add(record); Call(match.Evaluator, "Publish", record);
            if (final && player == match.CurrentSpeaker) { stale = record; staleTicket = match.EvaluationTicket; }
        }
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
        if (expectedOverall.TryGetValue(p, out var previous)) for (int a = 0; a < 6; a++) expected[a] = .8 * previous[a] + .2 * expected[a];
        expectedOverall[p] = expected;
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
