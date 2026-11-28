using System;
using System.Collections.Generic;
using System.Linq;
using Fusion;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-100)]
public class FusionLauncher : MonoBehaviour, INetworkRunnerCallbacks
{
    [SerializeField] private NetworkObject matchPrefab;
    [SerializeField] private RallyArena arenaPrefab;
    [SerializeField] private Camera menuCamera;
    public RallyArena Arena { get; private set; }
    private RallyPlayer localPlayer;
    private AudioListener menuListener;
    private bool menuCameraWasEnabled;
    private bool menuListenerWasEnabled;
    private bool gameplayCaptured;
    private Vector2 moveInput;
    private Vector2 pendingLook;
    private NetworkRunner runner;
    private MatchController match;
    private string roomName = "PoliticalRoom01";
    private string status = "Not connected";
    private string error;
    private bool connecting;
    private bool stopping;
    private bool sessionConnected;
    private bool locallyCancelled;
    private bool showAITools;
    private Vector2 lobbyScroll;
    private Vector2 campaignScroll, audienceScroll;
    private SpeechEvaluationClient speechPanel;
    private CommanderClient commanderPanel;
    private bool speechWasEnabled;
    private bool commanderWasEnabled;
    private RallyMicrophone rallyMicrophone;
    public MatchController ActiveMatch => !locallyCancelled && runner != null && runner.IsRunning ? match : null;

    private void Start()
    {
        Application.runInBackground = true;
        rallyMicrophone = GetComponent<RallyMicrophone>();
        if (rallyMicrophone == null) rallyMicrophone = gameObject.AddComponent<RallyMicrophone>();
        if (menuCamera == null) menuCamera = Camera.main;
        if (menuCamera != null)
        {
            menuCameraWasEnabled = menuCamera.enabled;
            menuListener = menuCamera.GetComponent<AudioListener>();
            menuListenerWasEnabled = menuListener != null && menuListener.enabled;
        }
        speechPanel = FindFirstObjectByType<SpeechEvaluationClient>();
        commanderPanel = FindFirstObjectByType<CommanderClient>();
        speechWasEnabled = speechPanel != null && speechPanel.enabled;
        commanderWasEnabled = commanderPanel != null && commanderPanel.enabled;
        SetAIToolsVisible(false);
    }

    private void SetAIToolsVisible(bool visible)
    {
        showAITools = visible;
        if (speechPanel != null) speechPanel.enabled = visible && speechWasEnabled;
        if (commanderPanel != null) commanderPanel.enabled = visible && commanderWasEnabled;
    }

    private async void StartConnection(GameMode mode)
    {
        if (connecting || stopping || runner != null) return;
        if (matchPrefab == null || arenaPrefab == null)
        {
            error = "Match or arena prefab is missing on NetworkManager / FusionLauncher.";
            return;
        }
        if (string.IsNullOrWhiteSpace(roomName))
        {
            error = "Enter a room name.";
            return;
        }

        connecting = true;
        sessionConnected = false;
        locallyCancelled = false;
        error = null;
        match = null;
        status = "Connecting...";
        Arena = Instantiate(arenaPrefab, Vector3.zero, Quaternion.identity);
        Arena.name = "Prototype Rally Arena";
        Physics.SyncTransforms();
        // Exactly one runner per session. Its disposable child keeps the menu alive
        // when Fusion destroys the runner after a transport failure or shutdown.
        var sessionObject = new GameObject("Fusion Session");
        sessionObject.transform.SetParent(transform);
        var sessionRunner = sessionObject.AddComponent<NetworkRunner>();
        runner = sessionRunner;
        runner.ProvideInput = true;
        runner.AddCallbacks(this);
        try
        {
            var result = await sessionRunner.StartGame(new StartGameArgs
            {
                GameMode = mode,
                SessionName = roomName.Trim(),
                PlayerCount = 2,
                EnableClientSessionCreation = false,
                SceneManager = sessionObject.AddComponent<NetworkSceneManagerDefault>()
            });
            if (result.Ok && runner == sessionRunner && sessionRunner.IsRunning)
            {
                sessionConnected = true;
                status = "Connected: " + mode;
                Debug.Log("Photon connection successful!");
            }
            else
            {
                error = "Connection failed: " + result.ShutdownReason;
                status = "Not connected";
                Debug.LogError(error);
                if (runner == sessionRunner) runner = null;
                if (sessionObject != null) Destroy(sessionObject);
                CleanupRallyPresentation();
            }
        }
        catch (Exception ex)
        {
            error = "Connection error: " + ex.Message;
            Debug.LogException(ex);
            if (sessionRunner != null) await sessionRunner.Shutdown();
            if (runner == sessionRunner) runner = null;
            if (sessionObject != null) Destroy(sessionObject);
            CleanupRallyPresentation();
        }
        finally { connecting = false; }
    }

    private async void LeaveSession()
    {
        if (runner == null || stopping) return;
        stopping = true;
        rallyMicrophone?.StopCaptureAndDiscard();
        ReleaseGameplayInput();
        var departing = runner;
        locallyCancelled = sessionConnected;
        error = "You left the session. Match cancelled; no winner.";
        if (match != null && match.IsUsable && departing.IsServer) match.CancelMatch(error);
        try { await departing.Shutdown(); }
        catch (Exception ex) { error = "Disconnect error: " + ex.Message + ". No winner."; }
        finally
        {
            if (runner == departing) runner = null;
            if (departing != null) Destroy(departing.gameObject);
            match = null;
            stopping = false;
            status = "Disconnected";
        }
    }

    private void Update()
    {
        if (runner != null && runner.IsRunning && (match == null || !match.IsUsable))
            match = runner.GetAllBehaviours<MatchController>().FirstOrDefault();

        if (!CanPlayFPS() || !Application.isFocused || Cursor.lockState != CursorLockMode.Locked ||
            (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame))
        {
            ReleaseGameplayInput();
            return;
        }
        if (!gameplayCaptured) return;
        var keyboard = Keyboard.current;
        moveInput = keyboard == null ? Vector2.zero : new Vector2(
            (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0),
            (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0));
        if (Mouse.current != null)
        {
            Vector2 delta = Mouse.current.delta.ReadValue();
            pendingLook += new Vector2(delta.x, -delta.y) * 0.12f;
        }
    }

    private bool CanPlayFPS() => !locallyCancelled && runner != null && runner.IsRunning &&
        match != null && match.SpeechWindowOpen &&
        localPlayer != null && localPlayer.IsUsable;

    private void EnterGameplayInput()
    {
        if (!CanPlayFPS() || showAITools) return;
        // The only capture action is this explicit button. Never capture by clicking
        // the world behind an IMGUI text field, or automatically while AI tools are open.
        GUI.FocusControl(null);
        GUIUtility.keyboardControl = 0;
        moveInput = pendingLook = Vector2.zero;
        gameplayCaptured = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void ReleaseGameplayInput()
    {
        moveInput = pendingLook = Vector2.zero;
        if (!gameplayCaptured) return;
        gameplayCaptured = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) ReleaseGameplayInput();
    }

    public void AttachLocalPlayer(RallyPlayer player)
    {
        if (player == null || player.Runner != runner || !player.HasInputAuthority) return;
        localPlayer = player;
        if (menuCamera != null) menuCamera.enabled = false;
        if (menuListener != null) menuListener.enabled = false;
        player.SetLocalPresentation(true);
    }

    public void DetachLocalPlayer(RallyPlayer player)
    {
        if (localPlayer != player) return;
        ReleaseGameplayInput();
        localPlayer = null;
        if (menuCamera != null) menuCamera.enabled = menuCameraWasEnabled;
        if (menuListener != null) menuListener.enabled = menuListenerWasEnabled;
    }

    private void CleanupRallyPresentation()
    {
        rallyMicrophone?.StopCaptureAndDiscard();
        ReleaseGameplayInput();
        if (localPlayer != null)
        {
            localPlayer.SetLocalPresentation(false);
            DetachLocalPlayer(localPlayer);
        }
        if (Arena != null) Destroy(Arena.gameObject);
        Arena = null;
    }

    private void OnGUI()
    {
        if (match != null && match.IsUsable &&
            (match.Phase == MatchPhase.RallyComplete || match.Phase == MatchPhase.ElectionNightPending ||
             match.Phase == MatchPhase.WaitingForBothPlayersReady || match.Phase == MatchPhase.CityReadyCountdown))
        {
            float summaryWidth = Mathf.Min(660, Screen.width - 40);
            GUILayout.BeginArea(new Rect((Screen.width - summaryWidth) / 2, 20, summaryWidth, Screen.height - 40), GUI.skin.box);
            campaignScroll = GUILayout.BeginScrollView(campaignScroll);
            if (match.TestEvaluationEnabled) GUILayout.Label("TEST ONLY: manual progression; no evaluated city votes or donations.");
            if (match.Phase == MatchPhase.ElectionNightPending)
            {
                GUILayout.Label("CAMPAIGN COMPLETE - ALL FIVE CITIES COMPLETED");
                GUILayout.Label("Election night pending. Results remain private; no winner has been decided.");
            }
            else
            {
                GUILayout.Label("CITY COMPLETE: " + MatchCityGenerator.CityName(match.Cities[match.CurrentCityIndex].CityId));
                GUILayout.Label("Completed " + match.CompletedCities + "/5 cities.");
                if (match.Phase == MatchPhase.RallyComplete)
                    GUILayout.Label((match.CompletedCities < 5 ? "Ready screen" : "Election-night checkpoint") + " in " +
                        Mathf.CeilToInt(match.PhaseTimer.RemainingTime(runner) ?? 0) + "s");
                else
                {
                    GUILayout.Label(PlayerLabel(match.PlayerOne) + ": " + (match.CityPlayerOneReady ? "READY" : "Not ready"));
                    GUILayout.Label(PlayerLabel(match.PlayerTwo) + ": " + (match.CityPlayerTwoReady ? "READY" : "Not ready"));
                    if (match.Phase == MatchPhase.WaitingForBothPlayersReady)
                    {
                        GUILayout.Label("Waiting for both players to press Ready for the next city.");
                        bool enabled = GUI.enabled;
                        GUI.enabled = enabled && match.CanReadyForNextCity(runner.LocalPlayer);
                        if (GUILayout.Button(match.CityReadyFor(runner.LocalPlayer) ? "READY - waiting for other player" : "READY FOR NEXT CITY", GUILayout.Height(35)))
                            match.ReadyForNextCity();
                        GUI.enabled = enabled;
                    }
                    else GUILayout.Label("Next city preparation in " + Mathf.CeilToInt(match.PhaseTimer.RemainingTime(runner) ?? 0) + "s");
                }
            }
            match.DrawAudienceStatus();
            GUILayout.EndScrollView();
            if (GUILayout.Button("LEAVE SESSION")) LeaveSession();
            GUILayout.EndArea();
            return;
        }
        if (gameplayCaptured)
        {
            GUI.Label(new Rect(20, 20, 450, 25), "WASD: walk | Mouse: look | Esc: lobby / AI tools");
            GUILayout.BeginArea(new Rect(20, 50, 450, 180), GUI.skin.box);
            DrawRallyStatus(false);
            GUILayout.EndArea();
            GUILayout.BeginArea(new Rect(20, 240, 450, Mathf.Max(100, Screen.height - 260)), GUI.skin.box);
            rallyMicrophone?.DrawStatus(false);
            match?.DrawEvaluationStatus(false);
            GUILayout.EndArea();
            if (match != null && match.IsUsable)
            {
                GUILayout.BeginArea(new Rect(Mathf.Max(480, Screen.width - 390), 20, 370, Screen.height - 40), GUI.skin.box);
                audienceScroll = GUILayout.BeginScrollView(audienceScroll);
                match.DrawAudienceStatus();
                GUILayout.EndScrollView();
                GUILayout.EndArea();
            }
            GUI.Label(new Rect(Screen.width / 2f - 5, Screen.height / 2f - 10, 20, 20), "+");
            return;
        }
        bool previousEnabled = GUI.enabled;
        float width = Mathf.Max(240, Mathf.Min(450, Screen.width - 40));
        GUILayout.BeginArea(new Rect(20, 20, width, 240), GUI.skin.box);
        GUILayout.Label("POLITICIANS NEVER LIE");
        GUI.enabled = previousEnabled && !connecting && !stopping && runner == null;
        roomName = GUILayout.TextField(roomName, 64);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("CREATE ROOM (HOST)", GUILayout.Height(30))) StartConnection(GameMode.Host);
        if (GUILayout.Button("JOIN ROOM (CLIENT)", GUILayout.Height(30))) StartConnection(GameMode.Client);
        GUILayout.EndHorizontal();
        GUI.enabled = previousEnabled;
        GUILayout.Label("Status: " + status);
        int count = runner != null && runner.IsRunning ? runner.ActivePlayers.Count() : 0;
        GUILayout.Label("Connected players: " + count + "/2");
        GUILayout.Label("Match phase: " + (locallyCancelled ? "Cancelled" :
            match != null && match.IsUsable ? match.Phase.ToString() : "Lobby"));
        GUILayout.BeginHorizontal();
        // Commander cancels its request on disable. Keep its panel available until
        // that existing request finishes instead of interrupting it when switching tabs.
        GUI.enabled = previousEnabled && (commanderPanel == null || !commanderPanel.IsLoading);
        if (GUILayout.Button(showAITools ? "SHOW LOBBY" : "AI TOOLS")) SetAIToolsVisible(!showAITools);
        GUI.enabled = previousEnabled && runner != null && runner.IsRunning && !stopping;
        if (GUILayout.Button("LEAVE SESSION")) LeaveSession();
        GUI.enabled = previousEnabled;
        GUILayout.EndHorizontal();
        if (!string.IsNullOrEmpty(error)) DrawError(error);
        else if (match != null && match.IsUsable && match.Phase == MatchPhase.Cancelled)
            DrawError(match.CancellationReason.ToString());
        GUILayout.EndArea();

        if (!showAITools)
        {
            GUILayout.BeginArea(new Rect(20, 270, width, Mathf.Max(100, Screen.height - 290)), GUI.skin.box);
            lobbyScroll = GUILayout.BeginScrollView(lobbyScroll);
            DrawLobby();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
        GUI.enabled = previousEnabled;
    }

    private static void DrawError(string message)
    {
        Color oldColor = GUI.contentColor;
        GUI.contentColor = new Color(1f, 0.45f, 0.35f);
        GUILayout.Label("ERROR: " + message, new GUIStyle(GUI.skin.label) { wordWrap = true });
        GUI.contentColor = oldColor;
    }

    private void DrawLobby()
    {
        GUILayout.Label("LOBBY / MATCH INITIALIZATION");
        rallyMicrophone?.DrawStatus(true);
        if (locallyCancelled) { GUILayout.Label("Cancelled - no winner. Create or join a new session."); return; }
        if (match == null || !match.IsUsable)
        {
            GUILayout.Label(runner != null ? "Waiting for the host's match state..." : "Create or join a two-player room.");
            return;
        }
        match.DrawEvaluationStatus(true);
        match.DrawAudienceStatus();
        GUILayout.Label(PlayerLabel(match.PlayerOne) + ": " + (match.PlayerOneReady ? "READY" : "Not ready"));
        GUILayout.Label(PlayerLabel(match.PlayerTwo) + ": " + (match.PlayerTwoReady ? "READY" : "Not ready"));
        bool previousEnabled = GUI.enabled;
        GUI.enabled = previousEnabled && match.CanSetReady(runner.LocalPlayer);
        bool ready = match.ReadyFor(runner.LocalPlayer);
        if (GUILayout.Button(ready ? "NOT READY" : "READY", GUILayout.Height(35))) match.SetLocalReady(!ready);
        GUI.enabled = previousEnabled;
        if (match.Phase == MatchPhase.Lobby && match.HasStateAuthority)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            bool testEvaluation = GUILayout.Toggle(match.TestEvaluationEnabled, "TEST ONLY: enable manual evaluation acknowledgment");
            if (testEvaluation != match.TestEvaluationEnabled) match.SetTestEvaluationEnabled(testEvaluation);
#endif
        }
        DrawRallyStatus(true);
        if (match.Phase == MatchPhase.StartingCountdown || match.Phase == MatchPhase.CityPreparation)
        {
            int seconds = Mathf.CeilToInt(match.PhaseTimer.RemainingTime(runner) ?? 0);
            GUILayout.Label((match.Phase == MatchPhase.StartingCountdown ? "Match starts in: " : "Preparation: ") + seconds + "s");
            GUILayout.Label("Ready states are locked during the match.");
        }
        if (match.CitiesGenerated && match.CurrentCityIndex >= 0)
        {
            var city = match.Cities[match.CurrentCityIndex];
            GUILayout.Space(8);
            GUILayout.Label("Current city: " + MatchCityGenerator.CityName(city.CityId));
            GUILayout.Label("Voter population: " + city.Voters.ToString("N0"));
            GUILayout.Label("communism: " + city.Communism + "%");
            GUILayout.Label("capitalism: " + city.Capitalism + "%");
            GUILayout.Label("liberalism: " + city.Liberalism + "%");
            GUILayout.Label("socialism: " + city.Socialism + "%");
            GUILayout.Label("democrat: " + city.Democrat + "%");
            GUILayout.Label("fascist: " + city.Fascist + "%");
            GUILayout.Label("First speaker: " + PlayerLabel(match.FirstSpeaker));
            GUILayout.Label("City order: " + string.Join(" > ", Enumerable.Range(0, MatchCityGenerator.CityCount)
                .Select(i => MatchCityGenerator.CityName(match.Cities[i].CityId))));
        }
        if (match.Phase == MatchPhase.RallySpeech)
        {
            if (CanPlayFPS())
            {
                GUILayout.Label("Your position: " + (localPlayer.Role == RallyRole.Speaker ? "Stage" : "Audience"));
                if (GUILayout.Button("ENTER FPS (hide UI)", GUILayout.Height(35))) EnterGameplayInput();
                GUILayout.Label("WASD + mouse. Escape returns to these controls.");
            }
        }
        if (match.Phase == MatchPhase.Cancelled) DrawError(match.CancellationReason.ToString());
    }

    private string PlayerLabel(PlayerRef player)
    {
        if (player == PlayerRef.None) return "Waiting for player";
        return "Player " + player.PlayerId + (runner != null && player == runner.LocalPlayer ? " (you)" : "");
    }

    private void DrawRallyStatus(bool controls)
    {
        if (match == null || !match.IsUsable) return;
        if (match.TestEvaluationEnabled) GUILayout.Label("TEST ONLY: manual evaluation enabled. No AI results or scores.");
        if (match.CurrentSpeechIndex < 0 || match.Phase == MatchPhase.Cancelled) return;
        GUILayout.Label("Speech " + (match.CurrentSpeechIndex + 1) + "/" + MatchController.SpeechesPerCity +
            " | Speaker: " + PlayerLabel(match.CurrentSpeaker));
        GUILayout.Label("Your role: " + (runner.LocalPlayer == match.CurrentSpeaker ? "Speaker" : "Counterpropagandist"));
        switch (match.Phase)
        {
            case MatchPhase.RallySpeech:
                GUILayout.Label("Speech / counterpropaganda: " + Mathf.CeilToInt(match.SpeechDeadline.RemainingTime(runner) ?? 0) + "s");
                if (match.CanEndSpeech(runner.LocalPlayer))
                {
                    if (controls && GUILayout.Button("END SPEECH", GUILayout.Height(35))) match.EndLocalSpeech();
                    if (!controls) GUILayout.Label("Esc: open END SPEECH control");
                }
                break;
            case MatchPhase.AwaitingFinalEvaluation:
                GUILayout.Label("Speech and counterpropaganda closed. Awaiting final evaluation.");
                GUILayout.Label(match.SpeechEndedEarly ? "Speaker ended early." : "60-second limit reached.");
                if (!match.TestEvaluationEnabled) GUILayout.Label("Waiting for validated transcripts and real final AI evaluations.");
                if (controls && match.HasStateAuthority && match.TestEvaluationEnabled &&
                    GUILayout.Button("TEST ONLY: ACKNOWLEDGE FINAL EVALUATION")) match.TestOnlyCompleteFinalEvaluation();
                break;
            case MatchPhase.RoleTransition:
                GUILayout.Label("Moving to next roles. Speech starts in " + Mathf.CeilToInt(match.PhaseTimer.RemainingTime(runner) ?? 0) + "s");
                break;
            case MatchPhase.RallyComplete:
                GUILayout.Label("City summary - six speeches complete. Next phase in " + Mathf.CeilToInt(match.PhaseTimer.RemainingTime(runner) ?? 0) + "s");
                break;
            case MatchPhase.ElectionNightPending:
                GUILayout.Label("Campaign complete: all five cities. Election night pending; results private.");
                break;
        }
    }

    public void OnPlayerJoined(NetworkRunner source, PlayerRef player)
    {
        if (source != runner || !source.IsServer) return;
        if (match == null)
        {
            try { match = source.Spawn(matchPrefab).GetComponent<MatchController>(); }
            catch (Exception ex)
            {
                error = "Unable to spawn match state: " + ex.Message;
                Debug.LogException(ex);
                LeaveSession();
            }
        }
    }

    public void OnPlayerLeft(NetworkRunner source, PlayerRef player)
    {
        if (source != runner) return;
        if (source.IsServer && match != null && match.IsUsable)
            match.CancelMatch("Player " + player.PlayerId + " disconnected. Match cancelled; no winner.");
    }

    public void OnConnectRequest(NetworkRunner source, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
    {
        if (source == runner && source.IsServer && source.ActivePlayers.Count() < 2 &&
            !stopping && (match == null || (match.IsUsable && match.Phase == MatchPhase.Lobby))) request.Accept();
        else request.Refuse();
    }

    public void OnShutdown(NetworkRunner source, ShutdownReason reason)
    {
        if (source != runner) return;
        CleanupRallyPresentation();
        locallyCancelled |= sessionConnected;
        if (!stopping) error = (locallyCancelled ? "Match cancelled; no winner. " : "Connection ended. ") + reason;
        status = "Disconnected: " + reason;
        match = null;
        runner = null;
        Destroy(source.gameObject);
    }

    public void OnDisconnectedFromServer(NetworkRunner source, NetDisconnectReason reason)
    {
        if (source != runner) return;
        CleanupRallyPresentation();
        locallyCancelled = true;
        error = "Host disconnected: " + reason + ". Match cancelled; no winner.";
        status = "Disconnected";
    }

    public void OnConnectFailed(NetworkRunner source, NetAddress address, NetConnectFailedReason reason)
    {
        if (source == runner) error = "Connection failed: " + reason;
    }

    public void OnHostMigration(NetworkRunner source, HostMigrationToken token)
    {
        // Reconnection and host migration are intentionally not game rules.
        if (source == runner) LeaveSession();
    }

    private void OnDestroy()
    {
        CleanupRallyPresentation();
        if (runner != null) runner.RemoveCallbacks(this);
        if (speechPanel != null) speechPanel.enabled = speechWasEnabled;
        if (commanderPanel != null) commanderPanel.enabled = commanderWasEnabled;
    }

    public void OnConnectedToServer(NetworkRunner source) { }
    public void OnInput(NetworkRunner source, NetworkInput input)
    {
        if (source != runner) return;
        bool active = CanPlayFPS() && gameplayCaptured && !showAITools && Application.isFocused &&
            Cursor.lockState == CursorLockMode.Locked;
        input.Set(new RallyPlayerInput
        {
            GameplayActive = active,
            SpeechStartTick = match != null && match.IsUsable ? match.SpeechStartTick : 0,
            Move = active ? Vector2.ClampMagnitude(moveInput, 1f) : Vector2.zero,
            LookDelta = active ? pendingLook : Vector2.zero
        });
        // Mouse deltas accumulate between polls, and are consumed exactly once.
        pendingLook = Vector2.zero;
    }
    public void OnInputMissing(NetworkRunner source, PlayerRef player, NetworkInput input) { }
    public void OnObjectExitAOI(NetworkRunner source, NetworkObject obj, PlayerRef player) { }
    public void OnObjectEnterAOI(NetworkRunner source, NetworkObject obj, PlayerRef player) { }
    public void OnSessionListUpdated(NetworkRunner source, List<SessionInfo> sessions) { }
    public void OnCustomAuthenticationResponse(NetworkRunner source, Dictionary<string, object> data) { }
    public void OnReliableDataReceived(NetworkRunner source, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { }
    public void OnReliableDataProgress(NetworkRunner source, PlayerRef player, ReliableKey key, float progress) { }
    public void OnSceneLoadDone(NetworkRunner source) { }
    public void OnSceneLoadStart(NetworkRunner source) { }
}
