using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Fusion;
using UnityEngine;

// Isolated test driver: never included in deliverable builds.
public sealed class RallyNamesLifecycleSmokeProbe : MonoBehaviour
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    FusionLauncher launcher; NetworkRunner runner; MatchController match;
    string role, folder, room, output, chosen, firstSession; bool done; float began;
    static string Arg(string n) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i < 0 ? null : a[i + 1]; }
    static object Field(object o, string n) => o.GetType().GetField(n, Hidden).GetValue(o);
    static void Field(object o, string n, object v) => o.GetType().GetField(n, Hidden).SetValue(o, v);
    static object Call(object o, string n, params object[] a) => o.GetType().GetMethod(n, Hidden).Invoke(o, a);
    static readonly string HostName = "İpek Çığ Öşü";
    static readonly string ClientName = new string('W', 20);
    void Require(bool ok, string reason) { if (!ok) { File.AppendAllText(output, "FAIL " + reason + "\n"); done = true; Application.Quit(1); throw new Exception(reason); } }
    void Log(string s) => File.AppendAllText(output, s + "\n");
    string Marker(string suffix) => Path.Combine(folder, suffix);
    void Capture(string s) => ScreenCapture.CaptureScreenshot(Marker(role + "-" + s + ".png"));
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { if (Arg("-namesLifecycleRole") != null) new GameObject("REMOVABLE NAMES LIFECYCLE").AddComponent<RallyNamesLifecycleSmokeProbe>(); }
    void Start()
    {
        role = Arg("-namesLifecycleRole"); folder = Arg("-namesLifecycleOutput"); room = Arg("-namesLifecycleRoom");
        output = Marker(role + "-result.txt"); chosen = role == "host" ? HostName : ClientName; began = Time.realtimeSinceStartup;
        launcher = FindFirstObjectByType<FusionLauncher>(); Field(launcher, "playerName", chosen);
        StartCoroutine(Run());
    }
    void Update() { if (!done && Time.realtimeSinceStartup - began > 100) Require(false, "Lifecycle deadline"); }
    bool Connected()
    {
        runner = Field(launcher, "runner") as NetworkRunner;
        match = launcher.ActiveMatch;
        return runner != null && runner.IsRunning && match != null && match.IsUsable;
    }
    void Connect(string name, bool pauseName)
    {
        Field(launcher, "roomName", name); Call(launcher, "StartConnection", role == "host" ? GameMode.Host : GameMode.Client);
        if (pauseName) Field(launcher, "nextNameSubmitAt", float.MaxValue);
    }
    void VerifyNames()
    {
        Require(match.PlayerOneName.ToString() == HostName && match.PlayerTwoName.ToString() == ClientName, "Names/owners differ across peers");
        Require(match.DisplayLabelFor(match.PlayerOne).EndsWith("[1]") && match.DisplayLabelFor(match.PlayerTwo).EndsWith("[2]"), "Seat badges incorrect");
        Require(match.DisplayNameFor(PlayerRef.None) == "", "None has a name");
    }
    System.Collections.IEnumerator Run()
    {
        yield return new WaitForSeconds(.8f); Capture("pre-connection");
        Connect(room, role == "client");
        yield return new WaitUntil(Connected);
        firstSession = match.TranscriptSession.ToString();
        if (role == "host") { match.Evaluator.enabled = false; Call(match.Evaluator, "StopRequests"); }
        yield return new WaitUntil(() => match.PlayerOne != PlayerRef.None && match.PlayerTwo != PlayerRef.None && match.HasDisplayName(match.PlayerOne));
        if (role == "client")
        {
            Require(!match.HasDisplayName(runner.LocalPlayer) && !match.CanSetReady(runner.LocalPlayer), "Unregistered name permitted Ready");
            Call(match, "RPC_SetReady", (NetworkBool)true, default(RpcInfo));
            foreach (var bad in new[] { "", "<b>Bad</b>", "Fake[1]", new string('W', 21), "a\u202eb" })
                Call(match, "RPC_SubmitDisplayName", (NetworkString<_32>)bad, default(RpcInfo));
            yield return new WaitForSeconds(.8f);
            Require(!match.HasDisplayName(runner.LocalPlayer) && !match.ReadyFor(runner.LocalPlayer), "Host accepted invalid name or premature Ready");
            // RpcInfo is local metadata, not a serialized target identity. A supplied
            // Host source must not let this client write the Host's name.
            object forgedInfo = default(RpcInfo);
            typeof(RpcInfo).GetField("Source").SetValue(forgedInfo, match.PlayerOne);
            Call(match, "RPC_SubmitDisplayName", (NetworkString<_32>)chosen, (RpcInfo)forgedInfo);
            Log("PASS raw invalid name RPCs/premature Ready rejected; attempted forged local RpcInfo.Source");
        }
        yield return new WaitUntil(() => match.HasDisplayName(match.PlayerOne) && match.HasDisplayName(match.PlayerTwo));
        VerifyNames();
        Call(match, "RPC_SubmitDisplayName", (NetworkString<_32>)"Changed", default(RpcInfo));
        Call(match, "RPC_SubmitDisplayName", (NetworkString<_32>)chosen, default(RpcInfo));
        yield return new WaitForSeconds(.6f); VerifyNames(); Capture("registered-lobby");
        Log("PASS distinct long/Turkish names, authenticated source, immutable and duplicate RPCs");
        File.WriteAllText(Marker(role + "-checked"), "ready");
        yield return new WaitUntil(() => File.Exists(Marker("host-checked")) && File.Exists(Marker("client-checked")));
        yield return new WaitForSeconds(.5f);
        if (role == "client") yield return new WaitUntil(() => (bool)Field(launcher, "locallyCancelled") || !match.IsUsable || match.Phase == MatchPhase.Cancelled);
        Call(launcher, "LeaveSession");
        yield return new WaitUntil(() => Field(launcher, "runner") == null && !(bool)Field(launcher, "stopping"));
        Require((string)Field(launcher, "playerName") == chosen, "Local choice lost on cleanup");
        Require(Field(launcher, "sessionDisplayName") == null, "Session name binding survived cleanup");
        Log("PASS disconnect cleanup; local typed name retained without re-entry");
        Capture("disconnected");
        if (role == "client") yield return new WaitUntil(() => File.Exists(Marker("host-new-open")));
        Connect(room + "-new", false);
        yield return new WaitUntil(Connected);
        if (role == "host")
        {
            match.Evaluator.enabled = false; Call(match.Evaluator, "StopRequests");
            Require(match.PlayerTwo == PlayerRef.None && match.PlayerTwoName.ToString() == "", "Prior peer name leaked into new lobby");
            File.WriteAllText(Marker("host-new-open"), "ready");
        }
        Require(match.TranscriptSession.ToString() != firstSession, "Reused old match session");
        yield return new WaitUntil(() => match.HasDisplayName(match.PlayerOne) && match.HasDisplayName(match.PlayerTwo));
        VerifyNames();
        Require(!match.PlayerOneReady && !match.PlayerTwoReady && match.CurrentCityIndex == -1 && match.OwnEvaluationHistory.Count == 0, "Old ready/history survived new session");
        yield return new WaitForSeconds(.6f); Capture("new-session-lobby");
        File.WriteAllText(Marker(role + "-done"), "ready");
        yield return new WaitUntil(() => File.Exists(Marker("host-done")) && File.Exists(Marker("client-done")));
        yield return new WaitForSeconds(.3f);
        Log("PASS lifecycle complete: fresh name bindings, retained local choice, no old peer/Ready/history state");
        done = true; Application.Quit(0);
    }
}
