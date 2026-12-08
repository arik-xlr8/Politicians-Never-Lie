using System;
using System.Collections.Generic;
using System.Linq;
using Fusion;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public partial class FusionLauncher : MonoBehaviour, INetworkRunnerCallbacks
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
    private bool tabWasDown;
    private int uiToggleFrame = -1;
    private Vector2 moveInput;
    private Vector2 pendingLook;
    private NetworkRunner runner;
    private MatchController match;
    private string roomName = "PoliticalRoom01";
    private string playerName = "";
    private bool hostProviderSetup;
    private string selectedAiProvider = "gemini";
    private string hostApiKey = "";
    private bool showHostApiKey;
    private string sessionDisplayName;
    private float nextNameSubmitAt;
    private string status = "Not connected";
    private string error;
    private bool connecting;
    private bool stopping;
    private bool sessionConnected;
    private bool locallyCancelled;
    private bool showAITools;
    private SpeechEvaluationClient speechPanel;
    private CommanderClient commanderPanel;
    private bool speechWasEnabled;
    private bool commanderWasEnabled;
    private RallyMicrophone rallyMicrophone;
    private BalconyVoice balconyVoice;
    private RallyVoice rallyVoice;
    private LocalDeployment deployment;
    private RallyBalcony balcony;
    public void EnsureBalcony() { if (balcony == null) balcony = new GameObject("Victory balcony").AddComponent<RallyBalcony>(); }
    public MatchController ActiveMatch => !locallyCancelled && runner != null && runner.IsRunning ? match : null;

    private void Start()
    {
        Application.runInBackground = true;
        // Rendering and local Ollama share the GPU. Bound production render load.
        Application.targetFrameRate = 60;
        deployment = gameObject.AddComponent<LocalDeployment>();
        rallyMicrophone = GetComponent<RallyMicrophone>();
        if (rallyMicrophone == null) rallyMicrophone = gameObject.AddComponent<RallyMicrophone>();
        gameObject.AddComponent<PresentationAudio>();
        balconyVoice = gameObject.AddComponent<BalconyVoice>();
        rallyVoice = gameObject.AddComponent<RallyVoice>();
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
        if (connecting || stopping || runner != null || completedMatch != null) return;
        if (!RallyDisplayName.TryNormalize(playerName, out var normalizedName, out var nameError))
        { error = "Player Name: " + nameError; return; }
        playerName = normalizedName;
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

        // Local package services prepare before creating a Fusion session; existing lobby gates remain unchanged.
        if (deployment != null)
        {
            if (mode == GameMode.Host)
            {
                if (string.IsNullOrWhiteSpace(hostApiKey) || hostApiKey.Trim().Length < 10)
                {
                    error = "Lütfen geçerli bir API anahtarı girin.";
                    return;
                }
                connecting = true;
                bool prepared = await deployment.EnsureHost(selectedAiProvider, hostApiKey.Trim());
                connecting = false;
                if (this == null || !prepared) return;
                hostProviderSetup = false;
            }
            else if (deployment.Packaged)
            {
                connecting = true;
                bool prepared = await deployment.Ensure(false);
                connecting = false;
                if (this == null || !prepared) return;
            }
        }

        int sceneIndex = SceneManager.GetActiveScene().buildIndex;
        if (sceneIndex < 0) { error = "The active scene must be included in the build."; return; }
        var sceneInfo = new NetworkSceneInfo();
        sceneInfo.AddSceneRef(SceneRef.FromIndex(sceneIndex), LoadSceneMode.Additive);
        connecting = true;
        sessionDisplayName = normalizedName;
        nextNameSubmitAt = 0;
        sessionConnected = false;
        locallyCancelled = false;
        error = null;
        SelectPanel(RallyHudPanel.None); historyCity = -1; historyOrdinal = 0; historyCounter = false; uiPhase = null;
        match = null;
        status = "Connecting...";
        Arena = Instantiate(arenaPrefab, Vector3.zero, Quaternion.identity);
        Arena.name = "Prototype Rally Arena";
        Physics.SyncTransforms();
        // Exactly one disposable root runner per session; Fusion owns its lifetime.
        var sessionObject = new GameObject("Fusion Session");
        sessionObject.AddComponent<RallySessionLink>().Launcher = this;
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
                Scene = sceneInfo,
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
                deployment?.ReturnToMenu();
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
                deployment?.ReturnToMenu();
        }
        finally { connecting = false; }
    }

    private async void LeaveSession()
    {
        if (completedMatch != null || (match != null && match.IsUsable && match.Phase == MatchPhase.MatchComplete)) { ReturnToMainMenu(); return; }
        if (runner == null || stopping) return;
        stopping = true;
        rallyMicrophone?.StopCaptureAndDiscard();
        rallyMicrophone?.ResetMuteForSession();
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
            deployment?.ReturnToMenu();
        }
    }

    private void Update()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (showDebug)
        {
            if (!diagnosticsVisibleLastFrame) frameDiagnostics.Reset();
            frameDiagnostics.Sample(Time.unscaledDeltaTime);
        }
        diagnosticsVisibleLastFrame = showDebug;
#endif
        if (runner != null && runner.IsRunning && (match == null || !match.IsUsable))
            match = runner.GetAllBehaviours<MatchController>().FirstOrDefault();

        if (match != null && match.InElectionRoom) { EnsureElectionRoom(); electionRoom.ShowPhoneUse(match); }
        if (match != null && match.InBalcony) { EnsureBalcony(); balcony.SetCelebrating(match.BalconyWindowOpen, match.BalconyStartTick, match.Runner.Tick.Raw, match.Runner.TickRate); }
        else if (balcony != null) balcony.SetCelebrating(false, 0, 0, 1);
        UpdateWarehousePresentation();
        RefreshPhoneUI();
        RefreshSecretaryCall();
        if(secretaryCallVisible)
        {
            bool tab=ConsumeTabPress(Keyboard.current!=null&&Keyboard.current.tabKey.isPressed);
            if(Application.isFocused&&(tab||(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)))RespondSecretaryCall(false);
            if(secretaryCallVisible)ReleaseGameplayInput();return;
        }

        if (!locallyCancelled && runner != null && runner.IsRunning && match != null && match.IsUsable && match.Phase == MatchPhase.Lobby &&
            !string.IsNullOrEmpty(sessionDisplayName) && !match.HasDisplayName(runner.LocalPlayer) && Time.unscaledTime >= nextNameSubmitAt)
        {
            nextNameSubmitAt = Time.unscaledTime + .5f;
            match.SubmitLocalDisplayName(sessionDisplayName);
        }

        if (DetailOpen)
        {
            bool tab = ConsumeTabPress(Keyboard.current != null && Keyboard.current.tabKey.isPressed);
            if (tab || (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)) CloseDetail();
            ReleaseGameplayInput(); return;
        }

        if (Application.isFocused && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && HandleWarehouseClick()) return;
        if (Application.isFocused && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame && HandlePhoneKey()) return;

        if (ConsumeTabPress(Keyboard.current != null && Keyboard.current.tabKey.isPressed) && Application.isFocused)
        {
            ToggleInteractiveUI(); return;
        }
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            SelectPanel(RallyHudPanel.None); ReleaseGameplayInput(); return;
        }
        if (phoneMenuOpen || !CanPlayFPS() || selectedPanel != RallyHudPanel.None || showDebug || !Application.isFocused || Cursor.lockState != CursorLockMode.Locked ||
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
        match != null && match.MovementWindowOpen &&
        localPlayer != null && localPlayer.IsUsable;

    private bool ConsumeTabPress(bool down)
    {
        bool edge = down && !tabWasDown; tabWasDown = down; return edge;
    }
    private void ToggleInteractiveUI()
    {
        if(secretaryCallVisible){RespondSecretaryCall(false);return;}
        if (DetailOpen) { CloseDetail(); return; }
        if (phoneMenuOpen || phoneOpenRequested) { ClosePhoneMenu(true); PresentationAudio.Instance?.UI(3); return; }
        if(match!=null && match.InElectionRoom)
        {
            bool hide=!electionUiHidden;SelectPanel(RallyHudPanel.None);
            electionUiHidden=hide;uiToggleFrame=Time.frameCount;
            PresentationAudio.Instance?.UI(hide?3:2);
            if(hide)EnterGameplayInput();return;
        }
        PresentationAudio.Instance?.UI(gameplayCaptured ? 2 : 3);
        uiToggleFrame = Time.frameCount;
        bool wasCaptured = gameplayCaptured;
        SelectPanel(RallyHudPanel.None);
        if (Event.current != null) GUI.FocusControl(null); GUIUtility.keyboardControl = 0;
        if (!wasCaptured && CanPlayFPS()) EnterGameplayInput();
        // Lobby/preparation/summary/Ready have no authorized FPS movement.
        // Keep their mandatory actions accessible with a free cursor.
    }

    private void EnterGameplayInput()
    {
        if (!CanPlayFPS() || showAITools || DetailOpen || secretaryCallVisible) return;
        selectedPanel = RallyHudPanel.None; showDebug = false;
        // Only an explicit Tab edge captures; never a click through a panel.
        if (Event.current != null) GUI.FocusControl(null);
        GUIUtility.keyboardControl = 0;
        moveInput = pendingLook = Vector2.zero;
        gameplayCaptured = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void ReleaseGameplayInput()
    {
        moveInput = pendingLook = Vector2.zero;
        gameplayCaptured = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) { ClosePhoneMenu(false); ReleaseGameplayInput(); }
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
        ResetSecretaryUI();
        electionViewInitialized=electionUiHidden=false;
        phoneMenuOpen = phoneOpenRequested = false;
        sessionDisplayName = null; nextNameSubmitAt = 0;
        rallyMicrophone?.StopCaptureAndDiscard();
        rallyMicrophone?.ResetMuteForSession();
        ReleaseGameplayInput();
        if (localPlayer != null)
        {
            localPlayer.SetLocalPresentation(false);
            DetachLocalPlayer(localPlayer);
        }
        if (Arena != null) Destroy(Arena.gameObject);
        Arena = null;
        if (electionRoom != null) Destroy(electionRoom.gameObject);
        electionRoom = null;
        balconyVoice?.StopVoice();
        rallyVoice?.StopVoice();
        if (balcony != null) Destroy(balcony.gameObject);
        balcony = null;
        if (warehouse != null) Destroy(warehouse.gameObject);
        warehouse = null;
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
            match.CancelMatch(match.DisplayLabelFor(player) + " disconnected. Match cancelled; no winner.");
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
        CaptureCompletedMatch();
        CleanupRallyPresentation();
        deployment?.ReturnToMenu();
        locallyCancelled |= sessionConnected && completedMatch == null;
        if (!stopping && completedMatch == null) error = (locallyCancelled ? "Match cancelled; no winner. " : "Connection ended. ") + reason;
        status = "Disconnected: " + reason;
        match = null;
        runner = null;
        Destroy(source.gameObject);
    }

    public void OnDisconnectedFromServer(NetworkRunner source, NetDisconnectReason reason)
    {
        if (source != runner) return;
        CaptureCompletedMatch();
        CleanupRallyPresentation();
        deployment?.ReturnToMenu();
        if (completedMatch != null) { error=null; status="Match complete"; return; }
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
        ResetSecretaryUI();
        if (hudSkin != null) Destroy(hudSkin);
        foreach (var texture in themeTextures) if (texture != null) Destroy(texture);
        themeTextures.Clear();
        CleanupRallyPresentation();
        deployment?.ReturnToMenu();
        if (runner != null)
        {
            var owned = runner; runner = null;
            owned.RemoveCallbacks(this);
            _ = owned.Shutdown(destroyGameObject: true);
        }
        if (speechPanel != null) speechPanel.enabled = speechWasEnabled;
        if (commanderPanel != null) commanderPanel.enabled = commanderWasEnabled;
    }

    public void OnConnectedToServer(NetworkRunner source) { }
    public void OnInput(NetworkRunner source, NetworkInput input)
    {
        if (source != runner) return;
        bool active = !secretaryCallVisible && Time.frameCount > uiToggleFrame && CanPlayFPS() && gameplayCaptured && selectedPanel == RallyHudPanel.None && !showDebug && !showAITools && Application.isFocused &&
            Cursor.lockState == CursorLockMode.Locked;
        input.Set(new RallyPlayerInput
        {
            GameplayActive = active,
            SpeechStartTick = match != null && match.IsUsable ? match.MovementInputTick : 0,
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
    public void OnReliableDataReceived(NetworkRunner source, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { if (source == runner) { balconyVoice?.Receive(source, player, key, data); rallyVoice?.Receive(source, player, key, data); } }
    public void OnReliableDataProgress(NetworkRunner source, PlayerRef player, ReliableKey key, float progress) { }
    public void OnSceneLoadDone(NetworkRunner source) { }
    public void OnSceneLoadStart(NetworkRunner source) { }
}
