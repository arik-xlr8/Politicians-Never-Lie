using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Fusion;
using Fusion.Sockets;
using UnityEngine;

// Copy into Assets ONLY in an isolated verification project. Never ship this driver.
// It injects hostile input and RPCs through the same Fusion transport as the real UI.
public sealed class RallyTurnSmokeProbe : MonoBehaviour, INetworkRunnerCallbacks
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private FusionLauncher launcher;
    private NetworkRunner runner;
    private MatchController match;
    private string role, output, signals, phaseKey, cityState;
    private float deadline, enteredAt;
    private bool ready, complete, leaving, noBypass, reachedCheckpoint;
    private int evaluationEvents, completions, transitionDeadline;
    private bool transcriptFixtures, silencePipeline;
    private bool serviceFailure, quickSpeeches;
    private int transcriptEvents;
    private readonly HashSet<string> steps = new HashSet<string>();
    private readonly Dictionary<int, PlayerRef> speeches = new Dictionary<int, PlayerRef>();
    private readonly Dictionary<int, RallyEvaluationTicket> tickets = new Dictionary<int, RallyEvaluationTicket>();
    private readonly Dictionary<int, NetworkId> avatars = new Dictionary<int, NetworkId>();
    private readonly Dictionary<int, Vector3> frozen = new Dictionary<int, Vector3>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Environment.GetCommandLineArgs().Contains("-task3Role"))
            new GameObject("Task 3 isolated verification").AddComponent<RallyTurnSmokeProbe>();
    }

    private static string Arg(string name)
    {
        var args = Environment.GetCommandLineArgs(); int i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    private void Start()
    {
        role = Arg("-task3Role"); output = Arg("-task3Output"); signals = Arg("-task3Signals");
        noBypass = Environment.GetCommandLineArgs().Contains("-task3NoBypass");
        transcriptFixtures = Environment.GetCommandLineArgs().Contains("-task4Transcripts");
        silencePipeline = Environment.GetCommandLineArgs().Contains("-task4Pipeline");
        serviceFailure = Environment.GetCommandLineArgs().Contains("-task4ServiceFailure");
        quickSpeeches = Environment.GetCommandLineArgs().Contains("-task7QuickSpeeches");
        if (quickSpeeches)
        {
            Require(Debug.isDebugBuild, "Quick fixture requires a Development build.");
            Write("TEST ONLY focused follow-up: all six speeches end early; prior full-duration evidence is retained separately.");
        }
        deadline = Time.realtimeSinceStartup + 300;
        launcher = FindFirstObjectByType<FusionLauncher>();
        typeof(FusionLauncher).GetField("roomName", Private).SetValue(launcher, Arg("-task3Session"));
        typeof(FusionLauncher).GetMethod("StartConnection", Private).Invoke(launcher,
            new object[] { role == "host" ? GameMode.Host : GameMode.Client });
    }

    private void Update()
    {
        if (complete) return;
        try { Check(); }
        catch (Exception ex) { Finish(false, ex.ToString()); }
    }

    private float Age => Time.realtimeSinceStartup - enteredAt;
    private bool Once(string step) => steps.Add(phaseKey + "/" + step);
    private string Signal(string name) => Path.Combine(signals, name);
    private void Check()
    {
        Require(Time.realtimeSinceStartup < deadline, "Timeout: " + typeof(FusionLauncher).GetField("error", Private).GetValue(launcher));
        var currentRunner = (NetworkRunner)typeof(FusionLauncher).GetField("runner", Private).GetValue(launcher);
        if (transcriptFixtures && launcher.GetComponent<RallyMicrophone>() != null)
            launcher.GetComponent<RallyMicrophone>().enabled = false;
        if (runner == null && currentRunner != null) { runner = currentRunner; runner.AddCallbacks(this); }
        if (leaving && currentRunner == null)
        {
            Require(FindObjectsByType<RallyPlayer>(FindObjectsSortMode.None).Length == 0 && launcher.Arena == null,
                "Client shutdown left avatars or arena.");
            CheckPresentation(); Finish(true, "Client checkpoint and shutdown checks passed."); return;
        }
        if (runner == null || !runner.IsRunning) return;
        if (match == null)
        {
            match = runner.GetAllBehaviours<MatchController>().FirstOrDefault();
            if (match == null) return;
            match.FinalEvaluationRequested += ticket => { evaluationEvents++; Write("EVALUATION_REQUEST " + ticket.SpeechIndex); };
            match.FinalTranscriptsReady += (ticket, ledger) =>
            {
                transcriptEvents++;
                Write("TRANSCRIPTS_READY " + ticket.SpeechIndex + " player1=" + ledger.StatusFor(match.PlayerOne.PlayerId) +
                    " player2=" + ledger.StatusFor(match.PlayerTwo.PlayerId));
            };
        }
        if (!match.IsUsable) return;
        // Task 1-4 regression isolation: this copied test driver deliberately owns
        // the evaluation boundary. No production launch flag bypasses Task 5.
        if (role == "host" && match.Evaluator != null)
        {
            match.Evaluator.enabled = false;
            typeof(MatchController).GetMethod("ReportAIReadiness", Private).Invoke(match, new object[] { true, "TEST ONLY: Task 1-4 isolation" });
        }
        string key = match.Phase + "-" + match.CurrentSpeechIndex;
        if (key != phaseKey)
        {
            phaseKey = key; enteredAt = Time.realtimeSinceStartup; frozen.Clear();
            Write("PHASE " + key + " tick=" + runner.Tick.Raw + " start=" + match.SpeechStartTick +
                " deadline=" + match.SpeechDeadline.TargetTick + " phaseDeadline=" + match.PhaseTimer.TargetTick +
                " speaker=" + match.CurrentSpeaker.PlayerId);
            if (match.Phase == MatchPhase.RallyComplete) completions++;
            if (match.Phase == MatchPhase.RoleTransition)
            {
                transitionDeadline = match.PhaseTimer.TargetTick ?? 0;
                Require(Math.Abs(transitionDeadline - runner.Tick.Raw - 5 * runner.TickRate) < runner.TickRate / 2,
                    "Transition did not start with a five-second timer.");
            }
            if (match.Phase == MatchPhase.RallySpeech && match.CurrentSpeechIndex > 0)
                Require(match.SpeechStartTick == transitionDeadline, "Speech did not start at synchronized transition deadline.");
        }
        var players = runner.GetAllBehaviours<RallyPlayer>().Where(p => p.IsUsable).ToArray();
        Require(FindObjectsByType<NetworkRunner>(FindObjectsSortMode.None).Count(r => r.IsRunning) == 1, "Duplicate runner.");
        if (match.Phase == MatchPhase.Lobby)
        {
            Require(players.Length == 0, "Spawn in lobby.");
            if (!ready && match.CanSetReady(runner.LocalPlayer))
            {
                Require(!match.TestOnlyCompleteFinalEvaluation(), "Bypass usable outside pending evaluation.");
                if (role == "host") Require(!match.TestEvaluationEnabled, "Bypass enabled by default.");
                if (role == "host" && noBypass && !Debug.isDebugBuild)
                    Require(!match.SetTestEvaluationEnabled(true), "Release build enabled the test bypass.");
                if (role == "host" && !noBypass) Require(match.SetTestEvaluationEnabled(true), "Host opt-in failed.");
                if (role == "client") Require(!match.SetTestEvaluationEnabled(true), "Client enabled bypass.");
                match.SetLocalReady(true); ready = true;
            }
            return;
        }
        if (match.Phase == MatchPhase.StartingCountdown || match.Phase == MatchPhase.CityPreparation)
        {
            Require(players.Length == 0, "Spawn before preparation ends.");
            if (Age > 0.5f) CompareState();
            return;
        }
        if (match.Phase == MatchPhase.Cancelled)
        {
            if (players.Length != 0) return;
            Require(role == "host" && reachedCheckpoint, "Unexpected cancellation.");
            Require(!match.FinalEvaluationPending && !match.PhaseTimer.IsRunning && !match.PlayerOneReady && !match.PlayerTwoReady,
                "Cancellation did not clear active state.");
            CheckPresentation(); Finish(true, "Host checkpoint, disconnect cancellation, avatar cleanup, menu camera/audio passed."); return;
        }
        if (players.Length < 2 && Age < 1) return;
        Require(players.Length == 2, "Expected two avatars.");
        string cities = Cities();
        if (cityState == null) cityState = cities;
        Require(cities == cityState && match.CurrentCityIndex == 0, "Public city data changed or advanced.");
        Require(match.CurrentSpeechIndex >= 0 && match.CurrentSpeechIndex < 6, "Invalid speech index.");
        Require(match.CurrentSpeaker == (match.CurrentSpeechIndex % 2 == 0 ? match.FirstSpeaker :
            match.FirstSpeaker == match.PlayerOne ? match.PlayerTwo : match.PlayerOne), "Alternation broken.");
        Require(match.CurrentSpeaker != match.Counterpropagandist &&
            (match.Counterpropagandist == match.PlayerOne || match.Counterpropagandist == match.PlayerTwo), "Invalid other role.");
        if (Age > 0.6f)
        {
            CheckPlayers(players);
            CompareState();
        }
        if (role == "client")
            Require(!match.TryCompleteFinalEvaluation(match.EvaluationTicket) && !match.TestOnlyCompleteFinalEvaluation(),
                "Client acknowledged evaluation.");
        Require(!match.SetTestEvaluationEnabled(!match.TestEvaluationEnabled), "Test setting changed after lobby.");

        switch (match.Phase)
        {
            case MatchPhase.RallySpeech:
                if (silencePipeline && Age > 0.2f && Once("inject-silence")) InjectGeneratedSilence();
                if (!speeches.ContainsKey(match.CurrentSpeechIndex))
                {
                    Require(match.CurrentSpeechIndex == speeches.Count, "A speech was skipped or repeated.");
                    speeches.Add(match.CurrentSpeechIndex, match.CurrentSpeaker);
                    tickets.Add(match.CurrentSpeechIndex, match.EvaluationTicket);
                }
                Require(!match.FinalEvaluationPending, "Active speech still pending.");
                Require(match.SpeechDeadline.TargetTick - match.SpeechStartTick == 60 * runner.TickRate, "Speech timer not 60 seconds.");
                if (Age > 0.2f && Once("attacks"))
                {
                    // Both peers send wrong tokens. The opponent also sends the correct token.
                    EndRpc(match.CurrentSpeechIndex - 1, match.SpeechStartTick);
                    EndRpc(match.CurrentSpeechIndex, match.SpeechStartTick - 1);
                    if (runner.LocalPlayer != match.CurrentSpeaker) EndRpc(match.CurrentSpeechIndex, match.SpeechStartTick);
                    if (match.CurrentSpeechIndex >= 2)
                    {
                        var old = tickets[match.CurrentSpeechIndex - 2]; EndRpc(old.SpeechIndex, old.StartTick);
                    }
                }
                if (Age > 0.8f && Age < 1 && Once("stale-input"))
                {
                    foreach (var p in players) Require(FlatDistance(p.transform.position, Spawn(p).position) < 0.15f,
                        "Old-turn movement accepted at speech start.");
                    Write("STALE_INPUT_REJECTED " + match.CurrentSpeechIndex);
                }
                if (Age > 2.5f && Once("movement"))
                {
                    foreach (var p in players) Require(FlatDistance(p.transform.position, Spawn(p).position) > 0.5f,
                        "Movement did not resume for both players.");
                    Write("AUTH_ATTACKS_REJECTED_AND_MOVEMENT_RESUMED " + match.CurrentSpeechIndex);
                }
                float remaining = match.SpeechDeadline.RemainingTime(runner) ?? 0;
                bool shouldEnd = quickSpeeches || noBypass || (match.CurrentSpeechIndex != 1 && match.CurrentSpeechIndex != 4);
                if (runner.LocalPlayer == match.CurrentSpeaker &&
                    ((shouldEnd && Age > 3.2f) || (match.CurrentSpeechIndex == 4 && remaining <= 0.02f)) && Once("end"))
                {
                    for (int i = 0; i < 3; i++) EndRpc(match.CurrentSpeechIndex, match.SpeechStartTick);
                    Write("END_TRIPLE " + match.CurrentSpeechIndex + " remaining=" + remaining);
                }
                break;
            case MatchPhase.AwaitingFinalEvaluation:
                if (transcriptFixtures && Age > 0.2f && Once("fixture-send")) SendTranscriptFixtures();
                if ((transcriptFixtures || silencePipeline) && role == "host" && Age > 1.5f)
                {
                    // A refused Windows connection can take the full HTTP timeout.
                    // Wait for delivery, bounded below the host's 30-second deadline.
                    if (match.Transcripts.Ready && transcriptEvents == match.CurrentSpeechIndex + 1) CheckTranscripts();
                    else Require(Age < 29, "Final transcript delivery did not complete within its deadline.");
                }
                Require(match.FinalEvaluationPending && !match.CounterpropagandaWindowOpen && !match.PhaseTimer.IsRunning,
                    "Evaluation did not stop both windows.");
                if (match.CurrentSpeechIndex == 1 && !quickSpeeches) Require(!match.SpeechEndedEarly, "Natural expiry reported early.");
                if (quickSpeeches) Require(match.SpeechEndedEarly, "Focused fixture did not end early.");
                if (match.CurrentSpeechIndex != 1 && match.CurrentSpeechIndex != 4) Require(match.SpeechEndedEarly, "Manual end not early.");
                if (Age > 0.2f && Once("pending-attacks")) EndRpc(match.CurrentSpeechIndex, match.SpeechStartTick);
                if (noBypass && Age > 2 && (!silencePipeline || role != "host" ||
                    (match.Transcripts.Ready && transcriptEvents == match.CurrentSpeechIndex + 1)))
                {
                    if (role == "host" && !silencePipeline)
                        Require(match.Transcripts.Ready && match.Transcripts.StatusFor(match.PlayerOne.PlayerId) == TranscriptStatus.MicrophoneFailed &&
                            match.Transcripts.StatusFor(match.PlayerTwo.PlayerId) == TranscriptStatus.MicrophoneFailed, "Missing microphone handling failed.");
                    Require(!match.TestEvaluationEnabled && !match.TestOnlyCompleteFinalEvaluation(), "Disabled bypass advanced evaluation.");
                    reachedCheckpoint = true;
                    if (Once("guard-pass")) { Write("DISABLED_BYPASS_PENDING_GUARD_PASSED"); File.WriteAllText(Signal(role + "-checkpoint"), "ok"); }
                    MaybeLeave();
                }
                else if (!noBypass && role == "host" && Age > 2 && Once("ack"))
                {
                    var wrong = new RallyEvaluationTicket(match.Object.Id, 0, match.CurrentSpeechIndex, match.SpeechStartTick - 1);
                    Require(!match.TryCompleteFinalEvaluation(wrong), "Stale evaluation accepted.");
                    Require(match.TestOnlyCompleteFinalEvaluation(), "Host test acknowledgment rejected.");
                    Require(!match.TestOnlyCompleteFinalEvaluation() && !match.TryCompleteFinalEvaluation(match.EvaluationTicket),
                        "Duplicate acknowledgment accepted.");
                    Write("ACK_ONCE " + match.CurrentSpeechIndex);
                }
                break;
            case MatchPhase.RoleTransition:
                Require(!match.FinalEvaluationPending && !match.CounterpropagandaWindowOpen, "Window active during swap.");
                if (Age > 0.6f)
                {
                    foreach (var p in players) Require(FlatDistance(p.transform.position, Spawn(p).position) < 0.15f, "Role swap position mismatch.");
                    if (Once("swap")) Write("SWAP_AND_FREEZE_PASSED " + match.CurrentSpeechIndex);
                }
                break;
            case MatchPhase.RallyComplete:
                Require(speeches.Count == 6 && speeches.Values.Count(p => p == match.PlayerOne) == 3 &&
                    speeches.Values.Count(p => p == match.PlayerTwo) == 3 && completions == 1, "Wrong speech counts/completion count.");
                Require(!match.FinalEvaluationPending && !match.SpeechWindowOpen && !match.CounterpropagandaWindowOpen,
                    "City summary retains an active speech window.");
                Require(match.CompletedCities == 1 && match.PhaseTimer.IsRunning &&
                    (match.PhaseTimer.RemainingTime(runner) ?? -1) >= 0 &&
                    (match.PhaseTimer.RemainingTime(runner) ?? float.MaxValue) <= MatchController.CitySummarySeconds,
                    "City summary timer/completion incorrect.");
                Require(evaluationEvents == (role == "host" ? 6 : 0), "Wrong evaluation request count.");
                if (Age > 2)
                {
                    reachedCheckpoint = true;
                    if (Once("complete")) { Write("SIX_SPEECHES_THREE_EACH_ONE_COMPLETION_PASSED"); File.WriteAllText(Signal(role + "-checkpoint"), "ok"); }
                    MaybeLeave();
                }
                break;
        }
    }

    private void MaybeLeave()
    {
        if (role == "client" && !leaving && File.Exists(Signal("host-checkpoint")))
        { leaving = true; typeof(FusionLauncher).GetMethod("LeaveSession", Private).Invoke(launcher, null); }
    }

    private static string Fixture(int player, int index) => "TEST FIXTURE ONLY player=" + player + " segment=" + index + " " +
        string.Concat(Enumerable.Repeat("Türkçe aktarım doğrulaması. ", 20));

    private void SendTranscriptFixtures()
    {
        int own = runner.LocalPlayer.PlayerId;
        int roleValue = runner.LocalPlayer == match.CurrentSpeaker ? 0 : 1;
        var method = typeof(MatchController).GetMethod("RPC_TranscriptPart", Private);
        string session = match.TranscriptSession.ToString();
        int end = Math.Min(15000, match.SpeechDurationMs);
        Action<string, int, int, int, string> attack = (nonce, speech, claimedRole, endMs, text) => method.Invoke(match,
            new object[] { nonce, 0, speech, match.SpeechStartTick, claimedRole, 0, endMs, 0, 0, 1, text, default(RpcInfo) });
        attack("wrong-session", match.CurrentSpeechIndex, roleValue, end, "REJECT");
        attack(session, match.CurrentSpeechIndex - 1, roleValue, end, "REJECT");
        attack(session, match.CurrentSpeechIndex, 1 - roleValue, end, "REJECT");
        attack(session, match.CurrentSpeechIndex, roleValue, end + 1, "REJECT");
        attack(session, match.CurrentSpeechIndex, roleValue, end, new string('x', 181));
        int count = (match.SpeechDurationMs + 14999) / 15000;
        for (int i = 0; i < count; i++)
        {
            string text = Fixture(own, i);
            match.SubmitLocalTranscript(match.EvaluationTicket, session, (TranscriptRole)roleValue, i,
                Math.Min((i + 1) * 15000, match.SpeechDurationMs), 0, text);
            match.SubmitLocalTranscript(match.EvaluationTicket, session, (TranscriptRole)roleValue, i,
                Math.Min((i + 1) * 15000, match.SpeechDurationMs), 0, text); // duplicate must not append
        }
        match.SealLocalTranscript(match.EvaluationTicket, session, count, TranscriptStatus.Complete);
        match.SealLocalTranscript(match.EvaluationTicket, session, count, TranscriptStatus.Complete);
        Write("TEST_FIXTURE_TRANSCRIPT_SUBMITTED " + count);
    }

    private void CheckTranscripts()
    {
        var ledger = match.Transcripts;
        Require(ledger != null && ledger.Ready, "Final transcript delivery did not complete.");
        foreach (var player in new[] { match.PlayerOne, match.PlayerTwo })
        {
            int id = player.PlayerId;
            Require(ledger.StatusFor(id) == (serviceFailure ? TranscriptStatus.RecognitionFailed : TranscriptStatus.Complete), "Transcript failed: " + ledger.StatusFor(id));
            var segments = ledger.SegmentsFor(id);
            Require(segments.Count == (serviceFailure ? 0 : (match.SpeechDurationMs + 14999) / 15000), "Wrong transcript segment count.");
            for (int i = 0; i < segments.Count; i++)
                Require(segments[i].Text == (transcriptFixtures ? Fixture(id, i).Trim() : "") &&
                    segments[i].Player == id && segments[i].Speech == match.CurrentSpeechIndex &&
                    segments[i].Role == (player == match.CurrentSpeaker ? TranscriptRole.Speaker : TranscriptRole.Counterpropagandist),
                    "Transcript mixed, duplicated, forged, or misattributed.");
        }
        Require(transcriptEvents == match.CurrentSpeechIndex + 1, "Transcript boundary emitted wrong number of times.");
        if (Once("transcript-check")) Write("TRANSCRIPT_VALIDATION_PASSED " + match.CurrentSpeechIndex);
    }

    private void InjectGeneratedSilence()
    {
        // Isolated test only. No hardware is opened. Exercise the real Unity WAV,
        // HTTP, recognizer, segmentation, RPC, and final delivery paths with zeros.
        var recorder = launcher.GetComponent<RallyMicrophone>();
        Require(recorder != null && !recorder.IsCapturing, "Test unexpectedly opened a microphone.");
        Action<string, object> set = (name, value) => typeof(RallyMicrophone).GetField(name, Private).SetValue(recorder, value);
        set("clip", AudioClip.Create("TEST GENERATED SILENCE", 61 * 16000, 1, 16000, false));
        set("samples", new float[61 * 16000]); set("rate", 16000); set("channels", 1);
        set("captureStartMs", 0); set("lastPosition", 60 * 16000);
        set("failure", TranscriptStatus.Pending); set("captureStopped", true); set("sealedStream", false);
        Write("GENERATED_SILENCE_INJECTED_NOT_PHYSICAL_MICROPHONE");
    }

    private string Cities() => string.Join(";", Enumerable.Range(0, 5).Select(i =>
    {
        var c = match.Cities[i]; return $"{c.CityId},{c.Voters},{c.Communism},{c.Capitalism},{c.Liberalism},{c.Socialism},{c.Democrat},{c.Fascist}";
    }));

    private void CompareState()
    {
        string value = $"{match.Phase}|{match.CurrentSpeechIndex}|{match.CurrentSpeaker.PlayerId}|{match.Counterpropagandist.PlayerId}|{match.SpeechStartTick}|{match.SpeechDeadline.TargetTick}|{match.PhaseTimer.TargetTick}|{match.SpeechEndedEarly}|{match.FinalEvaluationPending}|{match.TestEvaluationEnabled}|{Cities()}";
        string path = Signal(phaseKey + ".state");
        if (role == "host" && Once("snapshot")) File.WriteAllText(path, value);
        if (role == "client" && File.Exists(path) && Once("snapshot"))
        { Require(File.ReadAllText(path) == value, "Peers disagree on authoritative state/timers: " + phaseKey); Write("MATCHING_STATE " + phaseKey); }
    }

    private void CheckPlayers(RallyPlayer[] players)
    {
        Require(players.Count(p => p.HasInputAuthority) == 1, "Wrong input authority.");
        foreach (var p in players)
        {
            int id = p.Object.InputAuthority.PlayerId;
            if (!avatars.ContainsKey(id)) avatars.Add(id, p.Object.Id);
            Require(avatars[id] == p.Object.Id, "Avatar replaced during turns.");
            Require(p.Role == (p.Object.InputAuthority == match.CurrentSpeaker ? RallyRole.Speaker : RallyRole.Audience), "Wrong role.");
            Require(FlatDistance(p.transform.position, RallyArena.ConstrainPosition(p.Role, p.transform.position)) < 0.1f,
                "Role boundary escaped.");
            var velocity = p.GetComponent<NetworkCharacterController>().Velocity;
            Require(new Vector2(velocity.x, velocity.z).magnitude <= 4.2f, "Speed limit exceeded.");
            Require(p.ViewCamera.enabled == p.HasInputAuthority && p.GetComponentsInChildren<Renderer>().All(r => r.enabled != p.HasInputAuthority),
                "Camera or visibility ownership failed.");
            if (role == "client") Require(!p.PositionPlayerOnStage() && !p.PositionPlayerInAudience(), "Client teleported avatar.");
            if (match.Phase != MatchPhase.RallySpeech)
            {
                if (!frozen.ContainsKey(id)) frozen[id] = p.transform.position;
                Require(FlatDistance(frozen[id], p.transform.position) < 0.1f, "Movement accepted outside speech.");
            }
        }
        CheckPresentation();
    }

    private Transform Spawn(RallyPlayer p) => p.Role == RallyRole.Speaker ? launcher.Arena.StageSpawn : launcher.Arena.AudienceSpawn;
    private static float FlatDistance(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    private static void CheckPresentation()
    {
        Require(FindObjectsByType<Camera>(FindObjectsSortMode.None).Count(c => c.enabled && c.gameObject.activeInHierarchy) == 1, "Camera count.");
        Require(FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(c => c.enabled && c.gameObject.activeInHierarchy) == 1, "AudioListener count.");
    }
    private void EndRpc(int speech, int tick) => typeof(MatchController).GetMethod("RPC_EndSpeech", Private).Invoke(match,
        new object[] { 0, speech, tick, default(RpcInfo) });
    private void Write(string value) => File.AppendAllText(output, value + "\n");
    private static void Require(bool ok, string message) { if (!ok) throw new Exception(message); }
    private void Finish(bool pass, string message)
    { if (complete) return; Write((pass ? "PASS " : "FAIL ") + message); complete = true; Application.Quit(pass ? 0 : 1); }

    public void OnInput(NetworkRunner source, NetworkInput input)
    {
        if (match == null || !match.IsUsable) return;
        // Intentionally submit movement even while pending / repositioning / complete.
        input.Set(new RallyPlayerInput
        {
            GameplayActive = true, Move = new Vector2(1000, 0),
            SpeechStartTick = match.SpeechStartTick - (match.Phase == MatchPhase.RallySpeech && Age < 1 ? 1 : 0)
        });
    }
    public void OnPlayerJoined(NetworkRunner r, PlayerRef p) { }
    public void OnPlayerLeft(NetworkRunner r, PlayerRef p) { }
    public void OnInputMissing(NetworkRunner r, PlayerRef p, NetworkInput i) { }
    public void OnShutdown(NetworkRunner r, ShutdownReason reason) { }
    public void OnConnectedToServer(NetworkRunner r) { }
    public void OnDisconnectedFromServer(NetworkRunner r, NetDisconnectReason reason) { }
    public void OnConnectRequest(NetworkRunner r, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnConnectFailed(NetworkRunner r, NetAddress address, NetConnectFailedReason reason) { }
    public void OnSessionListUpdated(NetworkRunner r, List<SessionInfo> sessions) { }
    public void OnCustomAuthenticationResponse(NetworkRunner r, Dictionary<string, object> data) { }
    public void OnHostMigration(NetworkRunner r, HostMigrationToken token) { }
    public void OnReliableDataReceived(NetworkRunner r, PlayerRef p, ReliableKey key, ReadOnlySpan<byte> data) { }
    public void OnReliableDataProgress(NetworkRunner r, PlayerRef p, ReliableKey key, float progress) { }
    public void OnSceneLoadDone(NetworkRunner r) { }
    public void OnSceneLoadStart(NetworkRunner r) { }
    public void OnObjectEnterAOI(NetworkRunner r, NetworkObject obj, PlayerRef p) { }
    public void OnObjectExitAOI(NetworkRunner r, NetworkObject obj, PlayerRef p) { }
}
