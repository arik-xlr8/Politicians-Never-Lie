using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Fusion;
using Newtonsoft.Json;
using UnityEngine;

// ISOLATED VERIFICATION ASSET ONLY. Explicit Turkish test text, never microphone input.
public sealed class RallyEvaluationSmokeProbe : MonoBehaviour
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private FusionLauncher launcher;
    private MatchController match;
    private NetworkRunner runner;
    private string role, output, signals, mode, phaseKey;
    private float started, entered, firstRequestAt;
    private bool ready, done, leaving;
    private int submitted, lastSpeech = -1, segmentEvents, finalEvents;
    private bool sealedStream;
    private readonly HashSet<string> seen = new HashSet<string>();
    private readonly Dictionary<int, int> turns = new Dictionary<int, int>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    { if (Environment.GetCommandLineArgs().Contains("-task5Role")) new GameObject("Task 5 isolated test").AddComponent<RallyEvaluationSmokeProbe>(); }
    private static string Arg(string key) { var args = Environment.GetCommandLineArgs(); int i = Array.IndexOf(args, key); return i >= 0 ? args[i + 1] : null; }
    private void Start()
    {
        role = Arg("-task5Role"); output = Arg("-task5Output"); signals = Arg("-task5Signals"); mode = Arg("-task5Mode"); started = Time.realtimeSinceStartup;
        launcher = FindFirstObjectByType<FusionLauncher>();
        typeof(FusionLauncher).GetField("roomName", Private).SetValue(launcher, Arg("-task5Session"));
        typeof(FusionLauncher).GetMethod("StartConnection", Private).Invoke(launcher, new object[] { role == "host" ? GameMode.Host : GameMode.Client });
    }
    private void Update()
    { if (done) return; try { Check(); } catch (Exception error) { Finish(false, error.ToString()); } }
    private void Write(string text) => File.AppendAllText(output, text + "\n");
    private void Require(bool value, string message) { if (!value) throw new Exception(message); }
    private string Signal(string name) => Path.Combine(signals, name);
    private void Check()
    {
        Require(Time.realtimeSinceStartup - started < 600, "Integration deadline exceeded.");
        var mic = launcher.GetComponent<RallyMicrophone>(); if (mic != null) mic.enabled = false;
        runner = (NetworkRunner)typeof(FusionLauncher).GetField("runner", Private).GetValue(launcher);
        if (leaving && runner == null) { Finish(true, "Client shutdown complete."); return; }
        if (runner == null || !runner.IsRunning) return;
        if (match == null)
        {
            match = runner.GetAllBehaviours<MatchController>().FirstOrDefault(); if (match == null) return;
            if (role == "host")
            {
                match.Evaluator.SegmentEvaluated += record => { CheckResult(record); segmentEvents++; };
                match.Evaluator.FinalEvaluated += record => { CheckResult(record); finalEvents++; };
            }
        }
        if (!match.IsUsable) return;
        Require(!match.TestEvaluationEnabled, "Real AI test enabled manual acknowledgment.");
        string key = match.Phase + "/" + match.CurrentSpeechIndex;
        if (key != phaseKey)
        {
            phaseKey = key; entered = Time.realtimeSinceStartup;
            Write("PHASE " + key + " tick=" + runner.Tick.Raw + " AI=" + match.AIState.ToString());
            if (match.Phase == MatchPhase.RoleTransition || match.Phase == MatchPhase.RallyComplete)
            {
                if (role == "host")
                {
                    Require(match.Evaluator.Records.Count(r => r.Identity.final && r.Succeeded) == 2, "Advanced without both finals.");
                    foreach (var record in match.Evaluator.Records.Where(r => r.Result != null))
                        Require(!record.TryApply(record.Identity, record.Result, Time.realtimeSinceStartup), "Duplicate/old result applied.");
                    Write("BOTH_FINALS_BEFORE_ADVANCE " + finalEvents);
                }
                Require(!match.SpeechWindowOpen && !match.CounterpropagandaWindowOpen, "Capture window active during transition.");
            }
        }
        if (match.Phase == MatchPhase.Lobby)
        {
            if (seen.Add("readiness/" + match.AIState.ToString())) Write("READINESS " + match.AIReady + " " + match.AIState.ToString());
            if (!ready && match.CanSetReady(runner.LocalPlayer)) { match.SetLocalReady(true); ready = true; }
            if (mode == "readiness" && Time.realtimeSinceStartup - entered > 10)
            {
                Require(!match.AIReady && !match.CitiesGenerated && match.PlayerOneReady && match.PlayerTwoReady, "Readiness failure did not block match.");
                Checkpoint("READINESS_FAILURE_BLOCKED_MATCH");
            }
            return;
        }
        if (match.Phase == MatchPhase.Cancelled)
        {
            if (mode == "timeout")
            {
                float age = Time.realtimeSinceStartup - firstRequestAt;
                Require(firstRequestAt > 0 && age >= 19.5f && age < 23, "Wrong critical timeout: " + age);
                Require(match.CancellationReason.ToString().Contains("20 seconds"), "Wrong cancellation reason.");
                Require(finalEvents == 0, "Timeout applied a final result.");
                Checkpoint("TWENTY_SECOND_CANCELLATION_NO_WINNER " + age);
            }
            else if (File.Exists(Signal("client-checkpoint")))
            { Require(role == "host", "Unexpected local cancellation."); Finish(true, "Host observed disconnect cancellation."); }
            else throw new Exception("Unexpected cancellation: " + match.CancellationReason.ToString());
            return;
        }
        if (match.Phase == MatchPhase.RallySpeech)
        {
            Require(match.AIReady, "Started without AI readiness.");
            if (lastSpeech != match.CurrentSpeechIndex)
            {
                lastSpeech = match.CurrentSpeechIndex; submitted = 0; sealedStream = false;
                turns[lastSpeech] = match.CurrentSpeaker.PlayerId;
            }
            int elapsed = (int)Math.Floor((runner.Tick.Raw - match.SpeechStartTick) * 1000.0 / runner.TickRate);
            while (submitted < 3 && elapsed >= (submitted + 1) * 15000 + 100) Submit((submitted + 1) * 15000);
            float endAt = mode == "timeout" ? 3.2f : (lastSpeech == 1 ? 20 : lastSpeech == 2 ? 61 : 3.2f);
            if (runner.LocalPlayer == match.CurrentSpeaker && Time.realtimeSinceStartup - entered > endAt && seen.Add(key + "/end")) match.EndLocalSpeech();
        }
        if (match.Phase == MatchPhase.AwaitingFinalEvaluation && !sealedStream)
        {
            while (submitted < (match.SpeechDurationMs + 14999) / 15000) Submit(Math.Min((submitted + 1) * 15000, match.SpeechDurationMs));
            match.SealLocalTranscript(match.EvaluationTicket, match.TranscriptSession.ToString(), submitted, TranscriptStatus.Complete);
            sealedStream = true;
            Require(!match.TestOnlyCompleteFinalEvaluation(), "Manual bypass active.");
        }
        if (Debug.isDebugBuild && match.LocalEvaluation != null)
        {
            Require(match.LocalEvaluation.player == runner.LocalPlayer.PlayerId, "Private evaluation leaked to opponent.");
            if (match.LocalEvaluation.quality >= 0 && seen.Add("private-view")) Write("PRIVATE_OWN_RESULT_RECEIVED " + match.LocalEvaluation.player);
        }
        if (mode == "short" && match.Phase == MatchPhase.RoleTransition && Time.realtimeSinceStartup - entered > 1)
        {
            if (Debug.isDebugBuild) Require(match.LocalEvaluation != null && match.LocalEvaluation.final &&
                match.LocalEvaluation.status == "Complete" && match.LocalEvaluation.player == runner.LocalPlayer.PlayerId,
                "Owning client did not receive its final private result across transition.");
            Checkpoint("REAL_FINALS_AND_PRIVATE_DISPLAY_PASSED");
            return; // LeaveSession can synchronously despawn the match.
        }
        if (match.Phase == MatchPhase.RallyComplete)
        {
            Require(turns.Count == 6 && turns.Values.Count(v => v == match.PlayerOne.PlayerId) == 3 &&
                turns.Values.Count(v => v == match.PlayerTwo.PlayerId) == 3, "Six-turn role balance failed.");
            if (role == "host") Require(finalEvents == 12 && segmentEvents == 20, "Evaluation contribution/final counts incorrect: " + segmentEvents + "/" + finalEvents);
            if (Time.realtimeSinceStartup - entered > 1) Checkpoint("SIX_TURN_REAL_OLLAMA_RALLY_PASSED");
        }
    }
    private void Submit(int end)
    {
        if (firstRequestAt == 0) firstRequestAt = Time.realtimeSinceStartup;
        string text = runner.LocalPlayer == match.PlayerOne
            ? "Belediye bütçesini halka açık yayınlayacağız. Mahalle meclisleri yatırımları oylayacak. Özgür basın kararları denetleyecek."
            : "Özel girişimlerin rekabetini destekleyerek istihdam yaratmalıyız. Küçük işletmeler için ruhsat işlemlerini sadeleştireceğiz.";
        text += " Bu konuşmanın " + (submitted + 1) + ". bölümüdür.";
        match.SubmitLocalTranscript(match.EvaluationTicket, match.TranscriptSession.ToString(),
            runner.LocalPlayer == match.CurrentSpeaker ? TranscriptRole.Speaker : TranscriptRole.Counterpropagandist,
            submitted, end, 0, text);
        Write("EXPLICIT_TEST_TRANSCRIPT " + runner.LocalPlayer.PlayerId + "/" + submitted + " end=" + end);
        submitted++;
    }
    private void CheckResult(RallyEvaluationRecord record)
    {
        Require(record.Status == RallyAIStatus.Complete && record.Result != null && record.Result.Model == "llama3.1:8b", "Not an actual model result.");
        Require(record.Identity.player == match.CurrentSpeaker.PlayerId ? record.Identity.role == "Speaker" : record.Identity.role == "Counterpropagandist", "Role mixed.");
        Require(record.Latency < 20 && record.Result.Ideologies.Length == 6 && record.Result.Ideologies.All(v => v >= 0 && v <= 100), "Invalid latency/scores.");
        File.AppendAllText(output + ".evaluations.jsonl", JsonConvert.SerializeObject(new { record.Identity, record.Text, record.Context,
            record.Status, record.Latency, record.ReusedSegment, record.Result }) + "\n");
        Write("REAL_RESULT " + record.Identity.player + "/" + record.Identity.speech + "/" + record.Identity.segment +
            " final=" + record.Identity.final + " latency=" + record.Latency + " reused=" + record.ReusedSegment);
    }
    private void Checkpoint(string message)
    {
        if (seen.Add(message)) { Write(message); File.WriteAllText(Signal(role + "-checkpoint"), "ok"); }
        if (role == "client" && File.Exists(Signal("host-checkpoint")) && !leaving)
        { leaving = true; typeof(FusionLauncher).GetMethod("LeaveSession", Private).Invoke(launcher, null); }
        if (role == "host" && mode != "real" && File.Exists(Signal("client-checkpoint"))) Finish(true, message);
    }
    private void Finish(bool success, string message)
    { if (done) return; done = true; Write((success ? "PASS " : "FAIL ") + message); Application.Quit(success ? 0 : 1); }
}
