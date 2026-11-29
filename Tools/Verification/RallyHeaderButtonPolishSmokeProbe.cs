using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Fusion;
using UnityEngine;

// Isolated UI verification only. Never placed in a deliverable build.
public sealed class RallyHeaderButtonPolishSmokeProbe : MonoBehaviour
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    FusionLauncher launcher; NetworkRunner runner; MatchController match;
    string role, folder, output, lastPhase;
    float began, connectedAt, phaseAt, bothAt = -1;
    bool started, menuShot, connectingShot, lobbyShot, waitingShot, countdownShot, preparationShot, done;
    int preGameFrames, gameplayFrames; bool rallyShot, gallery;
    static string Arg(string name) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, name); return i < 0 ? null : a[i + 1]; }
    static object Field(object o, string n) => o.GetType().GetField(n, Hidden).GetValue(o);
    static void Field(object o, string n, object value) => o.GetType().GetField(n, Hidden).SetValue(o, value);
    static object Call(object o, string n, params object[] args) => o.GetType().GetMethod(n, Hidden).Invoke(o, args);
    void Require(bool ok, string reason) { if (!ok) throw new Exception(reason); }
    void Write(string text) => File.AppendAllText(output, text + "\n");
    void Capture(string name) { ScreenCapture.CaptureScreenshot(Path.Combine(folder, role + "-" + name + ".png")); Write("CAPTURE " + name); }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { if (Arg("-phaseHBackgroundRole") != null) new GameObject("REMOVABLE PRE-GAME BACKGROUND PROBE").AddComponent<RallyHeaderButtonPolishSmokeProbe>(); }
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
        bool gameplay = usable && (active.Phase == MatchPhase.CityPreparation || active.Phase == MatchPhase.RallySpeech);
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
        if (match.Phase == MatchPhase.RallySpeech && !rallyShot) { rallyShot = true; StartCoroutine(RallyCaptures()); }
        if (match.Phase == MatchPhase.CityPreparation)
        {
            if (!preparationShot && now - phaseAt > .7f)
            {
                Require(menuShot && connectingShot && lobbyShot && waitingShot && countdownShot, "Missing pre-game evidence");
                Require(match.CurrentCityIndex == 0 && !visible, "First preparation still covered");
                Capture("first-preparation"); preparationShot = true;
                File.WriteAllText(Path.Combine(folder, role + "-prepared"), "ready");
            }

        }
    }
    System.Collections.IEnumerator RallyCaptures()
    {
        yield return new WaitForSeconds(.5f);
        Capture("rally-interactive");
        yield return new WaitForSeconds(.3f);
        Call(launcher, "SelectPanel", RallyHudPanel.None);
        Call(launcher, "ToggleInteractiveUI");
        Require((bool)Field(launcher, "gameplayCaptured"), "FPS mode failed");
        yield return new WaitForSeconds(.3f);
        Capture("rally-fps");
        yield return new WaitForSeconds(.3f);
        // OS focus can change between two visible windows; re-establish the precondition.
        // Production must continue releasing capture on focus loss.
        Call(launcher, "EnterGameplayInput");
        Call(launcher, "ToggleInteractiveUI");
        Require(!(bool)Field(launcher, "gameplayCaptured"), "UI mode failed");
        var primary = (GUIStyle)Call(launcher, "ButtonStyle", "create-room", true, false);
        var title = (GUIStyle)Field(launcher, "cityHeading");
        foreach (var city in new[] { "\u0130zmir", "Konya", "Silivri", "Erzincan", "Merk\u00fcr", "Campaign lobby" })
            Require(title.CalcSize(new GUIContent(city)).x <= FusionLauncher.HudCityCard.width - 36, "City name exceeds card: " + city);
        var timer = (GUIStyle)Field(launcher, "timerStyle");
        Require(!timer.wordWrap && timer.CalcHeight(new GUIContent("120s"), 120) <= 42, "Timer would wrap or clip");
        Write("PASS all five city names fit; timer no-wrap/single-line height");
        var disabled = (GUIStyle)Call(launcher, "ButtonStyle", "create-room", false, false);
        Require(primary.normal.background != disabled.normal.background, "Disabled action retained primary color");
        Require(primary.normal.background != primary.hover.background && primary.hover.background != primary.active.background, "Button states identical");
        gallery = true;
        yield return new WaitForSeconds(.3f); Capture("button-states");
        yield return new WaitForSeconds(.3f); gallery = false;
        File.WriteAllText(Path.Combine(folder, role + "-visual-complete"), "ready");
        yield return new WaitUntil(() => File.Exists(Path.Combine(folder, (role == "host" ? "client" : "host") + "-visual-complete")));
        Write("PASS pre-game continuous frames=" + preGameFrames + "; gameplay without backdrop frames=" + gameplayFrames + "; three-card Host/Client rally, FPS/UI toggles, button state captures complete");
        done = true; Application.Quit(0);
    }
    void OnGUI()
    {
        if (!gallery || Event.current.type != EventType.Repaint) return;
        var previous = GUI.matrix;
        float scale = FusionLauncher.HudScale(Screen.width, Screen.height);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        GUI.depth = -100;
        GUI.color = Color.white; GUI.DrawTexture(new Rect(310, 128, 946, 466), Texture2D.whiteTexture);
        var skin = (GUISkin)Field(launcher, "hudSkin");
        GUI.Label(new Rect(330, 144, 900, 30), "ISOLATED VISUAL FIXTURE - production styles / explicit Draw states", skin.label);
        string[] states = { "Normal", "Hover / focus", "Pressed", "Disabled" };
        string[] ids = { "create-room", "lobby-ready", "end-speech", "history-city-0", "history-stage" };
        string[] names = { "Primary / Create", "Confirm / Ready", "Warm / End speech", "Neutral / History", "Selected history" };
        for (int col = 0; col < 4; col++) GUI.Label(new Rect(330 + col * 224, 182, 218, 26), states[col], skin.label);
        for (int row = 0; row < 5; row++)
        {
            for (int col = 0; col < 4; col++)
            {
                bool enabled = col != 3;
                var style = (GUIStyle)Call(launcher, "ButtonStyle", ids[row], enabled, row == 4);
                GUI.enabled = enabled;
                style.Draw(new Rect(330 + col * 224, 220 + row * 62, 210, 42), new GUIContent(names[row]), col == 1 || col == 2, col == 2, row == 4, false);
                GUI.enabled = true;
            }
        }
        GUI.matrix = previous; GUI.depth = 0;
    }

}
