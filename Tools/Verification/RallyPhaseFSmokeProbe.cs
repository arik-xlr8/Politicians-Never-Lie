using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using Fusion;
using Newtonsoft.Json;
using UnityEngine;

// ISOLATED TEST BUILD ONLY. Controlled evaluator records and simulated clock;
// never microphone evidence or a model benchmark. No production bypass.
public sealed class RallyPhaseFSmokeProbe : MonoBehaviour
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    FusionLauncher launcher; MatchController match; NetworkRunner runner;
    string role, output, folder, key; float began, entered, readySince = -1, clock = 1000;
    bool done, ready, leaving; readonly HashSet<string> once = new HashSet<string>();
    string permanent; RallyEvaluationRecord late; RallyEvaluationTicket oldTicket;
    static string Arg(string n) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i < 0 ? null : a[i + 1]; }
    static object Field(object o, string n) => o.GetType().GetField(n, Hidden).GetValue(o);
    static void Field(object o, string n, object v) => o.GetType().GetField(n, Hidden).SetValue(o, v);
    static object Call(object o, string n, params object[] a) => o.GetType().GetMethod(n, Hidden).Invoke(o, a);
    bool Once(string n) => once.Add(key + "/" + n);
    void Require(bool ok, string s) { if (!ok) throw new Exception(s); }
    void Write(string s) => File.AppendAllText(output, s + "\n");
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { if (Arg("-task5Role") != null) new GameObject("REMOVABLE PHASE F FIXTURE").AddComponent<RallyPhaseFSmokeProbe>(); }
    void Start()
    {
        role = Arg("-task5Role"); output = Arg("-task5Output"); folder = Arg("-task5Signals"); began = Time.realtimeSinceStartup;
        launcher = FindFirstObjectByType<FusionLauncher>(); Field(launcher, "roomName", Arg("-task5Session"));
        Call(launcher, "StartConnection", role == "host" ? GameMode.Host : GameMode.Client);
    }
    void Update() { if (done) return; try { Check(); } catch (Exception e) { Finish(false, e.ToString()); } }
    string Fingerprint()
    {
        object Fields(object o) => o.GetType().GetFields(Hidden).Where(f => f.Name != "progress" && !f.Name.Contains("LockedVotes")).ToDictionary(f => f.Name, f => f.GetValue(o));
        return JsonConvert.SerializeObject(new { audience = Fields(Field(match, "audienceState")), progress = Fields(Field(match, "politicalProgress")) });
    }
    static RallyAIResult Score() => new RallyAIResult(75, Enumerable.Repeat(75, 6).ToArray(), Enumerable.Repeat(75, 5).ToArray(),
        "CONTROLLED TEST", Enumerable.Repeat("CONTROLLED TEST", 6).ToArray(), "llama3.1:8b", 1, 1);
    void Check()
    {
        Require(Time.realtimeSinceStartup - began < 240, "Fixture deadline");
        runner = Field(launcher, "runner") as NetworkRunner;
        if (leaving && runner == null) { Finish(true, "Client shutdown"); return; }
        if (runner == null || !runner.IsRunning) return;
        if (match == null)
        {
            match = runner.GetAllBehaviours<MatchController>().FirstOrDefault(); if (match == null) return;
            if (role == "host") { match.Evaluator.enabled = false; Call(match.Evaluator, "StopRequests"); Field(match.Evaluator, "clock", (Func<float>)(() => clock)); Call(match, "ReportAIReadiness", false, "CONTROLLED readiness unavailable"); }
        }
        if (!match.IsUsable) return;
        if (match.Phase == MatchPhase.Cancelled)
        {
            Require(role == "host" && File.Exists(Path.Combine(folder, "client-checkpoint")) && match.CancellationReason.ToString().Contains("disconnected"), "Unexpected match cancellation");
            Finish(true, "Disconnect still cancels; prior locked city preserved"); return;
        }
        string next = match.CurrentCityIndex + "/" + match.CurrentSpeechIndex + "/" + match.Phase;
        if (next != key) { key = next; entered = Time.realtimeSinceStartup; Write("PHASE " + key + " tick=" + runner.Tick.Raw); }
        float age = Time.realtimeSinceStartup - entered;
        if (Once("tab"))
        {
            Call(launcher, "ToggleInteractiveUI"); Call(launcher, "ToggleInteractiveUI");
            Require((Vector2)Field(launcher, "moveInput") == Vector2.zero && (Vector2)Field(launcher, "pendingLook") == Vector2.zero, "Tab did not clear input");
            if (match.Phase != MatchPhase.RallySpeech) Require(!(bool)Field(launcher, "gameplayCaptured"), "Tab granted unauthorized FPS");
            Write("TAB phase-authority/input-clear " + match.Phase);
        }
        if (role == "client") Require(Field(match, "audienceState") == null && ((System.Collections.IDictionary)Field(match, "cityVoteSnapshots")).Count == 0, "Host secret state on client");
        if (match.Phase == MatchPhase.Lobby)
        {
            if (!ready && match.CanSetReady(runner.LocalPlayer)) { ready = true; match.SetLocalReady(true); }
            if (role == "host" && match.PlayerOneReady && match.PlayerTwoReady && readySince < 0) readySince = Time.realtimeSinceStartup;
            if (role == "host" && readySince >= 0 && Time.realtimeSinceStartup - readySince > 2 && Once("retry"))
            { Require(match.PlayerOneReady && match.PlayerTwoReady && !match.CitiesGenerated, "Unready AI failed to block start"); Write("PASS lobby blocked until readiness retry"); Call(match, "ReportAIReadiness", true, "CONTROLLED retry success"); }
            return;
        }
        if (match.CitiesGenerated) Require(Enumerable.Range(0, 6).Sum(i => FusionLauncher.CityPercentage(match.Cities[match.CurrentCityIndex], i)) == 100, "City HUD total");
        if (match.CurrentCityIndex == 1)
        {
            Require(Enumerable.Range(0, 6).Select(i => match.SlotOutcome(0, i)).SequenceEqual(new[] { RallySlotOutcome.Valid, RallySlotOutcome.Invalid, RallySlotOutcome.Invalid, RallySlotOutcome.Valid, RallySlotOutcome.Valid, RallySlotOutcome.Invalid }), "Six-slot outcomes changed");
            if (age > 1 && role == "client") { File.WriteAllText(Path.Combine(folder, "client-checkpoint"), "done"); leaving = true; Call(launcher, "LeaveSession"); }
            return;
        }
        if (match.Phase == MatchPhase.RallySpeech && age > 1)
        {
            if (role == "host" && Once("snapshot")) permanent = Fingerprint();
            if (runner.LocalPlayer == match.CurrentSpeaker && age > 2 && Once("end")) { match.EndLocalSpeech(); match.EndLocalSpeech(); }
            else if (runner.LocalPlayer != match.CurrentSpeaker && Once("unauthorized-end")) { Require(!match.CanEndSpeech(runner.LocalPlayer), "Opponent authorized to end"); match.EndLocalSpeech(); }
        }
        if (match.Phase == MatchPhase.AwaitingFinalEvaluation)
        {
            if (Once("seal"))
            {
                match.SubmitLocalTranscript(match.EvaluationTicket, match.TranscriptSession.ToString(), runner.LocalPlayer == match.CurrentSpeaker ? TranscriptRole.Speaker : TranscriptRole.Counterpropagandist,
                    0, match.SpeechDurationMs, 0, "CONTROLLED TRANSCRIPT ONLY");
                match.SealLocalTranscript(match.EvaluationTicket, match.TranscriptSession.ToString(), 1, TranscriptStatus.Complete);
            }
            if (role == "host" && match.Transcripts.Ready && Once("evaluate")) Evaluate();
        }
        if (match.Phase == MatchPhase.RoleTransition || match.Phase == MatchPhase.RallyComplete)
        {
            int slot = match.Phase == MatchPhase.RallyComplete ? 5 : match.CurrentSpeechIndex - 1;
            bool invalid = slot == 1 || slot == 2 || slot == 5;
            if (age > .5f && Once("result"))
            {
                Require(match.SlotOutcome(0, slot) == (invalid ? RallySlotOutcome.Invalid : RallySlotOutcome.Valid), "Peer slot mismatch");
                Require(match.LocalEvaluation != null && match.LocalEvaluation.player == runner.LocalPlayer.PlayerId && match.LocalEvaluation.speech == slot, "Missing private final");
                Require(match.LocalEvaluation.status == (invalid ? "Invalid" : "Complete") && match.LocalEvaluation.quality == (invalid ? -1 : 75), "Wrong private result");
                if (role == "host" && invalid)
                {
                    Require(Fingerprint() == permanent, "Permanent effects survived invalid turn");
                    Require(!late.TryApply(late.Identity, Score(), 1001) && !match.TryCompleteFinalEvaluation(oldTicket), "Late response applied");
                    Call(match, "OnAudienceSegment", late); Require(Fingerprint() == permanent, "Late segment applied");
                }
                Write("PASS slot=" + slot + " outcome=" + match.SlotOutcome(0, slot) + " own-only=" + match.LocalEvaluation.player + " effects=" + (invalid ? "unchanged" : "committed"));
            }
        }
        if (match.Phase == MatchPhase.WaitingForBothPlayersReady && age > 1 && Once("ready")) { match.ReadyForNextCity(); match.ReadyForNextCity(); }
    }
    void Evaluate()
    {
        var ai = match.Evaluator; var list = (List<RallyEvaluationRecord>)Field(ai, "records"); list.Clear(); clock = 1000;
        Field(ai, "turnTick", match.SpeechStartTick); Field(ai, "acknowledged", false); oldTicket = match.EvaluationTicket;
        foreach (var player in new[] { match.CurrentSpeaker, match.Counterpropagandist })
        foreach (bool final in new[] { false, true })
        {
            var record = new RallyEvaluationRecord(new RallyAIIdentity { requestId = Guid.NewGuid().ToString("N"), match = match.TranscriptSession.ToString(), city = 0,
                speech = match.CurrentSpeechIndex, startTick = match.SpeechStartTick, player = player.PlayerId,
                role = player == match.CurrentSpeaker ? "Speaker" : "Counterpropagandist", segment = final ? -1 : 0, final = final }, "CONTROLLED TRANSCRIPT ONLY", "", 1000)
            { Status = RallyAIStatus.Complete, Result = Score() };
            list.Add(record);
            if (!final) Call(ai, "Publish", record);
        }
        Require(permanent == Fingerprint(), "Segment changed lasting effects before both finals");
        int slot = match.CurrentSpeechIndex;
        if (slot == 1 || slot == 2 || slot == 5)
        {
            late = list.Last(); late.Status = RallyAIStatus.Running; late.Result = null;
            clock = 1119.99f; Call(ai, "Update");
            Require(match.CurrentSlotOutcome == RallySlotOutcome.Pending && permanent == Fingerprint(), "Premature deadline or partial commit");
            if (slot == 2) Call(ai, "Fail", late, "CONTROLLED HTTP 502");
            else { clock = 1120; Call(ai, "Update"); Require(match.AIState.ToString() == AIManager.TimeoutMessage, "Timeout text"); }
            Require(match.CurrentSlotOutcome == RallySlotOutcome.Invalid && permanent == Fingerprint(), "Atomic invalidation failed");
            Require(!match.TryInvalidateTurn(oldTicket, "duplicate"), "Duplicate invalidation accepted");
            Write("PASS simulated " + (slot == 2 ? "service failure" : "119.99 pending / 120 invalid") + "; partial stage final discarded");
        }
        else
        {
            clock = 1119.99f; Call(ai, "Update");
            Require(match.CurrentSlotOutcome == RallySlotOutcome.Valid && permanent != Fingerprint(), "Valid atomic commit missing");
            Require(!match.TryCompleteFinalEvaluation(oldTicket), "Duplicate commit accepted");
        }
    }
    void Finish(bool ok, string text) { done = true; Write((ok ? "PASS " : "FAIL ") + text); Application.Quit(ok ? 0 : 1); }
}
