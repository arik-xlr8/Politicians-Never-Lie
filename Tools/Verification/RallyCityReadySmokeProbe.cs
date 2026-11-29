#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Fusion;
using Newtonsoft.Json;
using UnityEngine;

// Removable isolated-build fixture. Seeds completed city data; never calls Ollama
// or captures audio. All summary, Ready, countdown and preparation timers are real.
public sealed class RallyCityReadySmokeProbe : MonoBehaviour
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private FusionLauncher launcher;
    private MatchController match;
    private NetworkRunner runner;
    private string role, mode, output, signals, key, cities;
    private float started, entered;
    private bool done, leaving, lobbyReady;
    private int previousCountdown;
    private readonly HashSet<string> once = new HashSet<string>();
    private readonly Dictionary<int, string> frozen = new Dictionary<int, string>();
    private readonly HashSet<int> gates = new HashSet<int>();
    private string progress;
    private static string Arg(string name) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, name); return i < 0 ? null : a[i + 1]; }
    private static object Field(object target, string name) => target.GetType().GetField(name, Hidden).GetValue(target);
    private static object Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, Hidden).Invoke(target, args);
    private void Set(string name, object value) => typeof(MatchController).GetProperty(name).SetValue(match, value);
    private void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
    private float Age => Time.realtimeSinceStartup - entered;
    private bool Once(string name) => once.Add(key + "/" + name);
    private string Signal(string name) => Path.Combine(signals, match.CurrentCityIndex + "-" + name);
    private void Write(string text) => File.AppendAllText(output, text + "\n");
    private Dictionary<int, RallyCityVoteSnapshot> Votes => (Dictionary<int, RallyCityVoteSnapshot>)Field(match, "cityVoteSnapshots");
    private RallyAudienceState Audience => (RallyAudienceState)Field(match, "audienceState");
    private string Progress() => JsonConvert.SerializeObject(new { a = Audience.Balance(0), b = Audience.Balance(1),
        x = Enumerable.Range(0, 6).Select(a => Audience.Overall(0, a)).ToArray(),
        y = Enumerable.Range(0, 6).Select(a => Audience.Overall(1, a)).ToArray() });
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot() { if (Arg("-cityReadyRole") != null) new GameObject("REMOVABLE CITY READY FIXTURE").AddComponent<RallyCityReadySmokeProbe>(); }
    private void Start()
    {
        role = Arg("-cityReadyRole"); mode = Arg("-cityReadyMode"); output = Arg("-cityReadyOutput"); signals = Arg("-cityReadySignals");
        started = Time.realtimeSinceStartup; Application.runInBackground = true; Application.targetFrameRate = 60;
        launcher = FindFirstObjectByType<FusionLauncher>();
        launcher.GetType().GetField("roomName", Hidden).SetValue(launcher, Arg("-cityReadySession"));
        Write("TEST ONLY: seeded completed-city fixtures; real 10/3/15 timers and authenticated Ready RPCs; no speech/STT/Ollama. Mode=" + mode);
        Call(launcher, "StartConnection", role == "host" ? GameMode.Host : GameMode.Client);
    }
    private void Update() { if (!done) try { Check(); } catch (Exception e) { Finish(false, e.ToString()); } }
    private void ReadyRpc(string session, int city) => Call(match, "RPC_CityReady", session, city, default(RpcInfo));
    private void Check()
    {
        Require(Time.realtimeSinceStartup - started < 280, "Focused Ready fixture deadline.");
        var mic = launcher.GetComponent<RallyMicrophone>(); if (mic != null) mic.enabled = false;
        runner = (NetworkRunner)Field(launcher, "runner");
        if (leaving && runner == null) { Finish(true, "Client shutdown."); return; }
        if (runner == null || !runner.IsRunning) return;
        if (match == null)
        {
            match = runner.GetAllBehaviours<MatchController>().FirstOrDefault(); if (match == null) return;
            if (role == "host") { match.Evaluator.enabled = false; Call(match, "ReportAIReadiness", true, "REMOVABLE READY FIXTURE"); }
        }
        if (!match.IsUsable) return;
        if (match.Phase == MatchPhase.Cancelled)
        {
            Require(role == "host" && File.Exists(Path.Combine(signals, "client-checkpoint")) &&
                match.CancellationReason.ToString().Contains("disconnected"), "Unexpected cancellation.");
            if (mode == "disconnect-wait") Require(key.Contains("WaitingForBothPlayersReady"), "Missed wait disconnect.");
            if (mode == "disconnect-countdown") Require(key.Contains("CityReadyCountdown"), "Missed countdown disconnect.");
            Require(!match.CityPlayerOneReady && !match.CityPlayerTwoReady && !match.PhaseTimer.IsRunning, "Cancelled Ready/timer not cleared.");
            CheckVotes(); Finish(true, "Disconnect cancelled, ready flags/timer cleared, locked votes retained; no winner."); return;
        }
        Require(!match.TestEvaluationEnabled, "Manual evaluation bypass unexpectedly enabled.");
        if (role == "client") Require(Audience == null && Votes.Count == 0, "Private city data on client.");
        if (match.Phase == MatchPhase.Lobby)
        {
            if (!lobbyReady && match.CanSetReady(runner.LocalPlayer)) { lobbyReady = true; match.SetLocalReady(true); }
            return;
        }
        string next = match.CurrentCityIndex + "/" + match.Phase;
        if (key != next)
        {
            key = next; entered = Time.realtimeSinceStartup;
            Write("PHASE " + key + " tick=" + runner.Tick.Raw + " deadline=" + match.PhaseTimer.TargetTick + " completed=" + match.CompletedCities);
            if (match.Phase == MatchPhase.CityReadyCountdown)
            {
                Require((match.PhaseTimer.RemainingTime(runner) ?? 0) > 2.8f, "Countdown shorter than three seconds.");
                previousCountdown = match.PhaseTimer.TargetTick ?? -1;
                File.WriteAllText(Signal(role + "-deadline"), previousCountdown.ToString());
            }
        }
        if (match.CitiesGenerated)
        {
            string current = JsonConvert.SerializeObject(match.Cities.ToArray());
            if (cities == null) { cities = current; Write("CITY_ORDER " + current); }
            Require(cities == current, "City data regenerated.");
            CheckVotes();
        }
        if (match.Phase == MatchPhase.CityPreparation)
        {
            Require(!match.CityPlayerOneReady && !match.CityPlayerTwoReady, "Readiness carried into new city.");
            if (Once("prep"))
            {
                if (match.CurrentCityIndex > 0)
                    Require((match.PhaseTimer.TargetTick ?? 0) - previousCountdown == 15 * runner.TickRate, "Preparation not exactly 15 seconds after countdown.");
                Require((match.PhaseTimer.RemainingTime(runner) ?? 0) > 14.5f, "Preparation skipped or shortened.");
                Write("READY_RESET_AND_PREPARATION_15S " + match.CurrentCityIndex);
                if (role == "host" && progress != null) Require(progress == Progress(), "Progression changed at Ready boundary.");
                ReadyRpc(match.TranscriptSession.ToString(), match.CurrentCityIndex);
            }
            return;
        }
        float captureDelay = match.CurrentCityIndex == 0 && Environment.GetCommandLineArgs().Contains("-cityReadyCaptureDelay") ? 22f : .4f;
        if (match.Phase == MatchPhase.RallySpeech && role == "host" && Age > captureDelay && Once("seed"))
        {
            // Skip the already verified expensive six-speech pipeline. Populate the
            // real host audience, then enter the existing sixth-final city boundary.
            Require(runner.GetAllBehaviours<RallyPlayer>().Count() == 2, "Missing persistent avatars.");
            for (int speech = 0; speech < 6; speech++) Audience.CompleteStage(speech, speech % 2,
                new RallyAIResult(70, Enumerable.Repeat(70, 6).ToArray(), Enumerable.Repeat(70, 5).ToArray(),
                    "SIMULATED READY FIXTURE", Enumerable.Repeat("SIMULATED", 6).ToArray(), "SIMULATED", 0, 0));
            match.Transcripts?.Expire(TranscriptStatus.Cancelled);
            Set("CurrentSpeechIndex", 5); Set("FinalEvaluationPending", (NetworkBool)false);
            Set("Phase", MatchPhase.AwaitingFinalEvaluation); Call(match, "CompleteCampaignCity");
            Require(match.Phase == MatchPhase.RallyComplete && (match.PhaseTimer.TargetTick ?? 0) - runner.Tick.Raw == 10 * runner.TickRate,
                "Summary timer not exactly 10 seconds.");
            progress = Progress(); Write("SEEDED_SIX_FINALS_BOUNDARY " + match.CurrentCityIndex); return;
        }
        if (match.Phase == MatchPhase.RallyComplete)
        {
            Require(!match.CityPlayerOneReady && !match.CityPlayerTwoReady && !match.SpeechWindowOpen, "Ready or speech active in summary.");
            if (Once("early-ready")) ReadyRpc(match.TranscriptSession.ToString(), match.CurrentCityIndex);
            return;
        }
        if (match.Phase == MatchPhase.WaitingForBothPlayersReady)
        {
            Require(match.CurrentCityIndex < 4 && !match.PhaseTimer.IsRunning && !match.SpeechWindowOpen, "Invalid wait/timer/window.");
            gates.Add(match.CurrentCityIndex);
            if (Once("invalid"))
            {
                ReadyRpc("wrong-session", match.CurrentCityIndex);
                ReadyRpc(match.TranscriptSession.ToString(), match.CurrentCityIndex - 1);
                ReadyRpc(match.TranscriptSession.ToString(), match.CurrentCityIndex + 1);
                if (role == "client") { Call(match, "StartCityReadyCountdown"); Call(match, "BeginCity", match.CurrentCityIndex + 1); }
            }
            if (Age > .7f && Age < 1f) Require(!match.CityPlayerOneReady && !match.CityPlayerTwoReady, "Early/stale/foreign Ready accepted.");
            if (Age > 1 && Once("initial-check"))
            { Write("INVALID_READY_REJECTED " + match.CurrentCityIndex); File.WriteAllText(Signal(role + "-invalid"), "ok"); }
            bool first = (match.CurrentCityIndex % 2 == 0) == (role == "host");
            if (Age > 1.3f && first && File.Exists(Signal("host-invalid")) && File.Exists(Signal("client-invalid")) && Once("first"))
            { match.ReadyForNextCity(); ReadyRpc(match.TranscriptSession.ToString(), match.CurrentCityIndex); ReadyRpc(match.TranscriptSession.ToString(), match.CurrentCityIndex); }
            if (Age > 2 && Once("single"))
            {
                Require((bool)match.CityPlayerOneReady != (bool)match.CityPlayerTwoReady, "One Ready did not remain waiting.");
                Require(match.CityReadyFor(runner.LocalPlayer) == first, "RPC source readied wrong player.");
                Write("SINGLE_READY_AND_DUPLICATES_WAIT " + match.CurrentCityIndex);
                File.WriteAllText(Signal(role + "-single"), "ok");
            }
            if (mode == "disconnect-wait" && Age > 2.2f) { Checkpoint(); return; }
            if (Age > 3 && !first && File.Exists(Signal("host-single")) && File.Exists(Signal("client-single")) && Once("second"))
            { match.ReadyForNextCity(); ReadyRpc(match.TranscriptSession.ToString(), match.CurrentCityIndex); }
            return;
        }
        if (match.Phase == MatchPhase.CityReadyCountdown)
        {
            Require(match.CityPlayerOneReady && match.CityPlayerTwoReady && !match.SpeechWindowOpen &&
                match.PhaseTimer.TargetTick == previousCountdown && (match.PhaseTimer.RemainingTime(runner) ?? 0) <= 3,
                "Countdown flags, window, duration or duplicate timer reset.");
            if (Once("spam")) for (int i = 0; i < 3; i++) ReadyRpc(match.TranscriptSession.ToString(), match.CurrentCityIndex);
            if (Age > .4f && Once("synced"))
            {
                Require(File.ReadAllText(Signal("host-deadline")) == File.ReadAllText(Signal("client-deadline")), "Countdown deadlines differ.");
                Write("BOTH_READY_SYNCHRONIZED_3S_DUPLICATES_REJECTED " + match.CurrentCityIndex);
            }
            if (mode == "disconnect-countdown" && Age > .6f) Checkpoint();
            return;
        }
        if (match.Phase == MatchPhase.ElectionNightPending && Age > .5f)
        {
            Require(gates.Count == 4 && match.CompletedCities == 5 && !match.PhaseTimer.IsRunning &&
                !match.CityPlayerOneReady && !match.CityPlayerTwoReady && !match.CanReadyForNextCity(runner.LocalPlayer), "Final checkpoint incorrectly gated.");
            if (role == "host") Require(Votes.Count == 5 && Votes.Values.Sum(v => v.Population) == 495000, "Missing private history.");
            if (Once("final")) Write("FOUR_READY_GATES_FIVE_PRIVATE_IMMUTABLE_CITIES_NO_FINAL_GATE");
            Checkpoint();
        }
    }
    private void CheckVotes()
    {
        if (role != "host") return;
        foreach (var pair in Votes)
        {
            string value = JsonConvert.SerializeObject(new { pair.Value.CityId, pair.Value.Population,
                choices = Enumerable.Range(0, 100).Select(pair.Value.Allegiance).ToArray() });
            if (frozen.TryGetValue(pair.Key, out var old)) Require(value == old, "Locked votes mutated.");
            else frozen.Add(pair.Key, value);
        }
        Require(Votes.Count == match.CompletedCities, "Snapshot count mismatch.");
        if (progress != null && (match.Phase == MatchPhase.WaitingForBothPlayersReady || match.Phase == MatchPhase.CityReadyCountdown))
            Require(progress == Progress(), "Ready changed money/Overall.");
    }
    private void Checkpoint()
    {
        File.WriteAllText(Path.Combine(signals, role + "-checkpoint"), key);
        if (role == "client" && File.Exists(Path.Combine(signals, "host-checkpoint"))) { leaving = true; Call(launcher, "LeaveSession"); }
    }
    private void Finish(bool success, string text) { done = true; Write((success ? "PASS " : "FAIL ") + text); Application.Quit(success ? 0 : 1); }
}
#endif
