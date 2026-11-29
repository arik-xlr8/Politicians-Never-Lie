using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Fusion;
using UnityEngine;

// Isolated UI verification only. Never placed in a deliverable build.
public sealed class RallyPreGameBackgroundSmokeProbe : MonoBehaviour
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    FusionLauncher launcher; NetworkRunner runner; MatchController match;
    string role, folder, output, lastPhase;
    float began, connectedAt, phaseAt, bothAt = -1;
    bool started, menuShot, connectingShot, lobbyShot, waitingShot, countdownShot, preparationShot, done;
    int preGameFrames, gameplayFrames;
    static string Arg(string name) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, name); return i < 0 ? null : a[i + 1]; }
    static object Field(object o, string n) => o.GetType().GetField(n, Hidden).GetValue(o);
    static void Field(object o, string n, object value) => o.GetType().GetField(n, Hidden).SetValue(o, value);
    static object Call(object o, string n, params object[] args) => o.GetType().GetMethod(n, Hidden).Invoke(o, args);
    void Require(bool ok, string reason) { if (!ok) throw new Exception(reason); }
    void Write(string text) => File.AppendAllText(output, text + "\n");
    void Capture(string name) { ScreenCapture.CaptureScreenshot(Path.Combine(folder, role + "-" + name + ".png")); Write("CAPTURE " + name); }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { if (Arg("-phaseHBackgroundRole") != null) new GameObject("REMOVABLE PRE-GAME BACKGROUND PROBE").AddComponent<RallyPreGameBackgroundSmokeProbe>(); }
    void Start()
    {
        role = Arg("-phaseHBackgroundRole"); folder = Arg("-phaseHBackgroundOutput");
        output = Path.Combine(folder, role + "-result.txt"); began = Time.realtimeSinceStartup;
        launcher = FindFirstObjectByType<FusionLauncher>(); Field(launcher, "roomName", Arg("-phaseHBackgroundRoom"));
    }
    void Update()
    {
        if (done) return;
        try { Check(); } catch (Exception e) { Write("FAIL " + e); done = true; Application.Quit(1); }
    }
    void Check()
    {
        float now = Time.realtimeSinceStartup;
        Require(now - began < 100, "Fixture deadline");
        bool connecting = (bool)Field(launcher, "connecting");
        var active = launcher.ActiveMatch; bool usable = active != null && active.IsUsable;
        bool visible = FusionLauncher.ShowLoadingBackground(connecting, usable, usable ? active.Phase : MatchPhase.Cancelled, usable && active.CitiesGenerated);
        bool gameplay = usable && active.Phase == MatchPhase.CityPreparation;
        Require(visible == !gameplay, "Background continuity or gameplay boundary failed");
        if (gameplay) gameplayFrames++; else preGameFrames++;
        if (!menuShot && now - began > .7f)
        {
            Require(!connecting && !usable && Field(launcher, "loadingBackground") != null, "Initial menu missing artwork");
            Capture("initial-menu"); menuShot = true;
        }
        if (!started && now - began > 2)
        {
            started = true; connectedAt = now;
            Call(launcher, "StartConnection", role == "host" ? GameMode.Host : GameMode.Client);
        }
        if (connecting && !connectingShot && now - connectedAt > .1f) { Capture(role == "host" ? "create-connecting" : "join-connecting"); connectingShot = true; }
        runner = Field(launcher, "runner") as NetworkRunner;
        if (runner == null || !runner.IsRunning) return;
        if (match == null)
        {
            match = runner.GetAllBehaviours<MatchController>().FirstOrDefault(); if (match == null || !match.IsUsable) { match = null; return; }
            launcher.GetComponent<RallyMicrophone>().StopCaptureAndDiscard(); launcher.GetComponent<RallyMicrophone>().enabled = false;
            if (role == "host")
            {
                match.Evaluator.enabled = false; Call(match.Evaluator, "StopRequests");
                Call(match, "ReportAIReadiness", true, "UI FIXTURE ONLY: readiness without inference");
            }
        }
        Require(match.IsUsable && match.Phase != MatchPhase.Cancelled, "Unexpected disconnect");
        string phase = match.Phase.ToString();
        if (lastPhase != phase) { lastPhase = phase; phaseAt = now; Write("PHASE " + phase + " tick=" + runner.Tick.Raw); }
        if (match.Phase == MatchPhase.Lobby)
        {
            if (!lobbyShot && now - phaseAt > .5f) { Capture("lobby"); lobbyShot = true; }
            if (match.PlayerOne != PlayerRef.None && match.PlayerTwo != PlayerRef.None)
            {
                if (bothAt < 0) bothAt = now;
                if (!waitingShot && now - bothAt > .7f) { Capture("two-player-waiting-ready"); waitingShot = true; }
                if (now - bothAt > (role == "host" ? 2 : 4) && !match.ReadyFor(runner.LocalPlayer)) match.SetLocalReady(true);
            }
        }
        if (match.Phase == MatchPhase.StartingCountdown && !countdownShot && now - phaseAt > .5f)
        { Capture("initial-countdown"); countdownShot = true; }
        if (match.Phase == MatchPhase.CityPreparation)
        {
            if (!preparationShot && now - phaseAt > .7f)
            {
                Require(menuShot && connectingShot && lobbyShot && waitingShot && countdownShot, "Missing pre-game evidence");
                Require(match.CurrentCityIndex == 0 && !visible, "First preparation still covered");
                Capture("first-preparation"); preparationShot = true;
                File.WriteAllText(Path.Combine(folder, role + "-prepared"), "ready");
            }
            if (preparationShot && now - phaseAt > 1.5f && File.Exists(Path.Combine(folder, (role == "host" ? "client" : "host") + "-prepared")))
            {
                Write("PASS pre-game continuous frames=" + preGameFrames + "; gameplay without backdrop frames=" + gameplayFrames + "; Host/Client boundary complete");
                done = true; Application.Quit(0);
            }
        }
    }
}
