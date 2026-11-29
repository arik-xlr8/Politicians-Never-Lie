using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Fusion;
using UnityEngine;



// Copied ONLY into the isolated verification project; absent from deliverables.
// Synthetic scores exercise production owner-targeted presentation, not scoring.
public sealed class RallyHudSmokeProbe : MonoBehaviour
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    FusionLauncher launcher; MatchController match; NetworkRunner runner;
    string role, folder; float began = -1; int step = -1; bool seeded, verified;


    readonly System.Collections.Generic.HashSet<string> captures = new System.Collections.Generic.HashSet<string>();
    static string Arg(string name) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, name); return i < 0 ? null : a[i + 1]; }
    static object Field(object o, string name) => o.GetType().GetField(name, Hidden).GetValue(o);
    static void Field(object o, string name, object v) => o.GetType().GetField(name, Hidden).SetValue(o, v);
    static object Call(object o, string name, params object[] a) => o.GetType().GetMethod(name, Hidden).Invoke(o, a);
    void Write(string s) => File.AppendAllText(Path.Combine(folder, role + "-hud.txt"), s + "\n");
    void Require(bool ok, string message) { if (!ok) throw new Exception(message); }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { if (Arg("-cityReadyRole") != null) new GameObject("REMOVABLE HUD FIXTURE").AddComponent<RallyHudSmokeProbe>(); }
    void Start()
    {
        role = Arg("-cityReadyRole"); folder = Arg("-cityReadySignals"); launcher = FindFirstObjectByType<FusionLauncher>();
        Write("SYNTHETIC UI RESULTS ONLY; no microphone/Ollama; release=" + !Debug.isDebugBuild);
        Invoke(nameof(CaptureConnection), .5f);
    }
    void CaptureConnection() => Capture("connection");
    void Capture(string name)
    {
        if (!captures.Add(name)) return;
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, role + "-" + name + ".png"));
        Write("CAPTURE " + name + " " + Screen.width + "x" + Screen.height);
    }
    void Update()
    {
        try { Check(); }
        catch (Exception e) { Write("FAIL " + e); enabled = false; Application.Quit(1); }
    }
    void Check()
    {
        runner = Field(launcher, "runner") as NetworkRunner;
        if (runner == null || !runner.IsRunning) return;
        match = runner.GetAllBehaviours<MatchController>().FirstOrDefault();
        if (match == null || !match.IsUsable) return;
        if (captures.Add("tab-check-" + match.Phase))
        {
            bool allowed = (bool)Call(launcher, "CanPlayFPS");
            Call(launcher, "SelectPanel", RallyHudPanel.Overall);
            Call(launcher, "ToggleInteractiveUI");
            Require((bool)Field(launcher, "gameplayCaptured") == allowed, "Tab capture authorization mismatch");
            Require((RallyHudPanel)Field(launcher, "selectedPanel") == RallyHudPanel.None, "Tab retained secondary panel");
            if (allowed) Require(!Cursor.visible && Cursor.lockState == CursorLockMode.Locked, "Tab failed cursor lock");
            Call(launcher, "ToggleInteractiveUI");
            Require(!(bool)Field(launcher, "gameplayCaptured") && Cursor.visible && Cursor.lockState == CursorLockMode.None, "Tab failed cursor release");
            Write("PASS Tab toggle/cursor/panel/authority " + match.Phase + " fps=" + allowed);
        }
        if (match.Phase == MatchPhase.CityPreparation) Capture("preparation");
        if (match.Phase == MatchPhase.RallySpeech && match.CurrentCityIndex == 0)
        {
            if (began < 0) began = Time.realtimeSinceStartup;
            float age = Time.realtimeSinceStartup - began;
            if (role == "host" && !seeded && age > .5f) { seeded = true; Seed(); }
            if (age < 2) return;
            if (!verified)
            {
                Require(match.LocalEvaluation != null && match.LocalEvaluation.player == runner.LocalPlayer.PlayerId, "Missing/wrong owner result.");
                Require(match.LocalEvaluation.quality == 60 + runner.LocalPlayer.PlayerId, "Wrong owner's quality.");
                Require(match.LocalEvaluation.reasons.Length == 6 && match.LocalEvaluation.summary.Contains("OWNER " + runner.LocalPlayer.PlayerId), "Private explanations lost.");
                Require(match.OwnEvaluationHistory.Count == 1 && match.OwnEvaluationHistory.All(v => v.player == runner.LocalPlayer.PlayerId), "Owner history leak/duplicate.");
                if (!Debug.isDebugBuild) Require(match.LocalEvaluation.text == null, "Release transmitted raw transcript.");
                var previous = match.LocalEvaluation;
                Call(match, "RememberOwnEvaluation", new RallyEvaluationView { player = 999, final = true, city = 0, speech = 0 });
                Require(ReferenceEquals(previous, match.LocalEvaluation), "Foreign owner accepted locally.");
                Require(match.OwnPartyCredits == runner.LocalPlayer.PlayerId * 300, "Private finance delivery mismatch.");
                verified = true; Write("PASS owner-targeted results/reasons/history, duplicate replacement, foreign-owner rejection, private finance; role=" + previous.role);
            }
            int next = Mathf.FloorToInt((age - 2) / 2);
            if (next > 7) return;
            if (step != next)
            {
                step = next;
                var panels = new[] { RallyHudPanel.None, RallyHudPanel.Overall, RallyHudPanel.SpeechResults, RallyHudPanel.Economy,
                    RallyHudPanel.CitySummary, RallyHudPanel.None, RallyHudPanel.SpeechResults, RallyHudPanel.None };
                Field(launcher, "moveInput", Vector2.one); Field(launcher, "pendingLook", Vector2.one);
                Call(launcher, "SelectPanel", panels[step]);
                if (step == 5 && Debug.isDebugBuild) Field(launcher, "showDebug", true);
                Require((Vector2)Field(launcher, "moveInput") == Vector2.zero && (Vector2)Field(launcher, "pendingLook") == Vector2.zero &&
                    !(bool)Field(launcher, "gameplayCaptured"), "Panel retained gameplay input.");
                Write("PASS panel action " + step + " movement/look/capture cleared");
            }
            if (age - 2 - next * 2 > .5f) Capture(new[] { "hud", "overall", "results", "economy", "summary", "debug", "results-return", "closed" }[step]);
        }
        if (match.Phase == MatchPhase.RallyComplete) Capture("city-complete");
        if (match.Phase == MatchPhase.WaitingForBothPlayersReady)
        {
            Capture("ready-none");
            if ((bool)match.CityPlayerOneReady != (bool)match.CityPlayerTwoReady) Capture("ready-single");
        }
        if (match.Phase == MatchPhase.CityReadyCountdown) Capture("ready-countdown");
        if (match.Phase == MatchPhase.CityPreparation && match.CurrentCityIndex == 1)
        {
            Require(match.OwnEvaluationHistory.Count == 1 && !match.CityPlayerOneReady && !match.CityPlayerTwoReady, "History/reset failed across city.");
            if (captures.Add("history-check")) Write("PASS history retained locally across city; Ready reset; no extra private history");
        }
        if (match.Phase == MatchPhase.ElectionNightPending) Capture("campaign-complete");
    }
    void Seed()
    {
        foreach (var player in new[] { match.PlayerOne, match.PlayerTwo })
        {
            var record = new RallyEvaluationRecord(new RallyAIIdentity { player = player.PlayerId, city = 0, speech = 0, final = true,
                role = player == match.CurrentSpeaker ? "Speaker" : "Counterpropagandist", match = match.TranscriptSession.ToString(), startTick = match.SpeechStartTick },
                new string('\u015f', 8192), "", 0) { Status = RallyAIStatus.Complete,
                Result = new RallyAIResult(60 + player.PlayerId, new[] { 5, 30, 50, 40, 55, 2 }, new[] { 65, 60, 55, 70, 60 },
                    "SYNTHETIC OWNER " + player.PlayerId + ": E\u011fitim ve ula\u015f\u0131m planlar\u0131 a\u00e7\u0131k; uygulama ayr\u0131nt\u0131lar\u0131 geli\u015ftirilebilir.",
                    Enumerable.Range(0, 6).Select(i => "SYNTHETIC OWNER " + player.PlayerId + ": Bu eksen i\u00e7in konu\u015fmadaki kan\u0131t\u0131n a\u00e7\u0131klamas\u0131.").ToArray(), "FIXTURE", 0, 0) };
            match.SendEvaluationView(record); match.SendEvaluationView(record);
            int balance = 0;
            for (int i = 0; i < 3; i++)
            {
                int speech = i * 2 + (player == match.CityFirstSpeakers[0] ? 0 : 1); balance += player.PlayerId * 100;
                Call(match, "RPC_OwnDonation", player, match.TranscriptSession.ToString(), 0, speech, 60 + player.PlayerId, player.PlayerId * 100, balance);
            }
        }
        var profile = new RallyPublicOverall { Established = true, Communist = 5, Capitalist = 30, Liberal = 50, Socialist = 40, Democrat = 55, Fascist = 2, CompletedSpeeches = 1, LastQuality = 61 };
        typeof(MatchController).GetProperty("FirstOverall").SetValue(match, profile);
        profile.Communist = 20; profile.Capitalist = 45; profile.Democrat = 25;
        typeof(MatchController).GetProperty("SecondOverall").SetValue(match, profile);
    }
}
