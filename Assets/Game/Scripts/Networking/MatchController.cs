using System;
using System.Linq;
using Fusion;
using UnityEngine;

public enum MatchPhase { Lobby, StartingCountdown, CityPreparation, RallySpeech, Cancelled, AwaitingFinalEvaluation, RoleTransition, RallyComplete }

// Correlates an asynchronous final result with one speech on one match object.
// A future evaluator must return this ticket on Unity's main thread; no scores are implemented here.
public readonly struct RallyEvaluationTicket
{
    public readonly NetworkId MatchId;
    public readonly int CityIndex, SpeechIndex, StartTick;
    public RallyEvaluationTicket(NetworkId matchId, int cityIndex, int speechIndex, int startTick)
    {
        MatchId = matchId; CityIndex = cityIndex; SpeechIndex = speechIndex; StartTick = startTick;
    }
}

[RequireComponent(typeof(NetworkObject))]
public sealed class MatchController : NetworkBehaviour
{
    public const float LobbyCountdownSeconds = 5;
    public const float PreparationSeconds = 15;
    public const float SpeechSeconds = 60;
    public const float RoleTransitionSeconds = 5;
    public const int SpeechesPerCity = 6;

    [Networked] public MatchPhase Phase { get; private set; }
    [Networked] public PlayerRef PlayerOne { get; private set; }
    [Networked] public PlayerRef PlayerTwo { get; private set; }
    [Networked] public NetworkBool PlayerOneReady { get; private set; }
    [Networked] public NetworkBool PlayerTwoReady { get; private set; }
    [Networked] public TickTimer PhaseTimer { get; private set; }
    [Networked] public NetworkBool CitiesGenerated { get; private set; }
    [Networked, Capacity(MatchCityGenerator.CityCount)]
    public NetworkArray<MatchCityData> Cities => default;
    [Networked] public int CurrentCityIndex { get; private set; }
    [Networked] public PlayerRef FirstSpeaker { get; private set; }
    [Networked] public int CurrentSpeechIndex { get; private set; }
    [Networked] public PlayerRef CurrentSpeaker { get; private set; }
    [Networked] public PlayerRef Counterpropagandist { get; private set; }
    [Networked] public int SpeechStartTick { get; private set; }
    [Networked] public TickTimer SpeechDeadline { get; private set; }
    [Networked] public NetworkBool SpeechEndedEarly { get; private set; }
    [Networked] public NetworkBool FinalEvaluationPending { get; private set; }
    [Networked] public NetworkBool TestEvaluationEnabled { get; private set; }
    [Networked] public NetworkString<_128> CancellationReason { get; private set; }

    // Presentation-only notification, once per observed phase, on each peer.
    public event Action<MatchPhase> PhaseObserved;
    // Host only, once per speech. Subscribe before speech end, or inspect the
    // pending ticket when attaching later. This event does not evaluate anything.
    public event Action<RallyEvaluationTicket> FinalEvaluationRequested;
    private MatchPhase? lastObservedPhase;
    private bool endRequested;
    private bool evaluationAcknowledged;

    public bool IsUsable => Object != null && Object.IsValid;
    public bool SpeechWindowOpen => IsUsable && Phase == MatchPhase.RallySpeech && !SpeechDeadline.Expired(Runner);
    public bool CounterpropagandaWindowOpen => SpeechWindowOpen;
    public RallyEvaluationTicket EvaluationTicket => new RallyEvaluationTicket(Object.Id, CurrentCityIndex, CurrentSpeechIndex, SpeechStartTick);

    public override void Spawned()
    {
        if (!HasStateAuthority) return;
        Phase = MatchPhase.Lobby;
        CurrentCityIndex = -1;
        CurrentSpeechIndex = -1;
        PhaseTimer = TickTimer.None;
        RefreshRoster();
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority || Phase == MatchPhase.Cancelled) return;
        RefreshRoster();
        if (Phase == MatchPhase.Cancelled) return;

        switch (Phase)
        {
            case MatchPhase.Lobby:
                if (PlayerOne != PlayerRef.None && PlayerTwo != PlayerRef.None &&
                    PlayerOneReady && PlayerTwoReady && Runner.ActivePlayers.Count() == 2)
                {
                    // Lock readiness and admission once the countdown starts.
                    Runner.SessionInfo.IsOpen = false;
                    PhaseTimer = TickTimer.CreateFromSeconds(Runner, LobbyCountdownSeconds);
                    Phase = MatchPhase.StartingCountdown;
                }
                break;
            case MatchPhase.StartingCountdown:
                if (PhaseTimer.Expired(Runner)) BeginFirstCity();
                break;
            case MatchPhase.CityPreparation:
                if (PhaseTimer.Expired(Runner))
                {
                    CurrentSpeechIndex = 0;
                    CurrentSpeaker = FirstSpeaker;
                    Counterpropagandist = OtherPlayer(CurrentSpeaker);
                    BeginSpeech();
                }
                break;
            case MatchPhase.RallySpeech:
                if (SpeechDeadline.Expired(Runner) || endRequested) FinishSpeech();
                break;
            case MatchPhase.AwaitingFinalEvaluation:
                if (evaluationAcknowledged) AdvanceAfterEvaluation();
                break;
            case MatchPhase.RoleTransition:
                if (PhaseTimer.Expired(Runner)) BeginSpeech();
                break;
        }
    }

    private void RefreshRoster()
    {
        var players = Runner.ActivePlayers.ToArray();
        if ((PlayerOne != PlayerRef.None && !players.Contains(PlayerOne)) ||
            (PlayerTwo != PlayerRef.None && !players.Contains(PlayerTwo)))
        {
            CancelMatch("A player disconnected. Match cancelled; no winner.");
            return;
        }
        if (players.Length > 2)
        {
            CancelMatch("Invalid player count. Match cancelled; no winner.");
            return;
        }
        if (Phase != MatchPhase.Lobby) return;
        foreach (var player in players)
        {
            if (player == PlayerOne || player == PlayerTwo) continue;
            if (PlayerOne == PlayerRef.None) PlayerOne = player;
            else if (PlayerTwo == PlayerRef.None) PlayerTwo = player;
        }
    }

    public bool ReadyFor(PlayerRef player) =>
        player != PlayerRef.None && ((player == PlayerOne && PlayerOneReady) ||
                                    (player == PlayerTwo && PlayerTwoReady));

    public bool CanSetReady(PlayerRef player) => IsUsable && Phase == MatchPhase.Lobby &&
        player != PlayerRef.None && (player == PlayerOne || player == PlayerTwo);

    public void SetLocalReady(bool ready)
    {
        if (CanSetReady(Runner.LocalPlayer)) RPC_SetReady(ready);
    }

    // The caller supplies no target PlayerRef. Fusion's authenticated source is
    // the only identity used, including the host's local player.
    [Rpc(RpcSources.All, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    private void RPC_SetReady(NetworkBool ready, RpcInfo info = default)
    {
        if (!HasStateAuthority || !CanSetReady(info.Source) ||
            !Runner.ActivePlayers.Contains(info.Source)) return;
        if (info.Source == PlayerOne) PlayerOneReady = ready;
        else if (info.Source == PlayerTwo) PlayerTwoReady = ready;
    }

    private void BeginFirstCity()
    {
        if (!HasStateAuthority || Phase != MatchPhase.StartingCountdown || CitiesGenerated) return;
        var random = new System.Random();
        var cities = MatchCityGenerator.Generate(random);
        for (int i = 0; i < cities.Length; i++) Cities.Set(i, cities[i]);
        CitiesGenerated = true;
        CurrentCityIndex = 0;
        FirstSpeaker = random.Next(2) == 0 ? PlayerOne : PlayerTwo;
        PhaseTimer = TickTimer.CreateFromSeconds(Runner, PreparationSeconds);
        Phase = MatchPhase.CityPreparation;
    }

    private PlayerRef OtherPlayer(PlayerRef player) => player == PlayerOne ? PlayerTwo : PlayerOne;

    private void BeginSpeech()
    {
        endRequested = evaluationAcknowledged = false;
        SpeechEndedEarly = FinalEvaluationPending = false;
        SpeechStartTick = Runner.Tick.Raw;
        SpeechDeadline = TickTimer.CreateFromSeconds(Runner, SpeechSeconds);
        PhaseTimer = SpeechDeadline;
        Phase = MatchPhase.RallySpeech;
    }

    public bool CanEndSpeech(PlayerRef player) => SpeechWindowOpen && player != PlayerRef.None && player == CurrentSpeaker;

    public void EndLocalSpeech()
    {
        if (CanEndSpeech(Runner.LocalPlayer)) RPC_EndSpeech(CurrentCityIndex, CurrentSpeechIndex, SpeechStartTick);
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    private void RPC_EndSpeech(int cityIndex, int speechIndex, int startTick, RpcInfo info = default)
    {
        if (!HasStateAuthority || endRequested || !CanEndSpeech(info.Source) ||
            !Runner.ActivePlayers.Contains(info.Source) || cityIndex != CurrentCityIndex ||
            speechIndex != CurrentSpeechIndex || startTick != SpeechStartTick) return;
        // Consume in simulation, so manual completion and deadline expiry share one path.
        endRequested = true;
    }

    private void FinishSpeech()
    {
        SpeechEndedEarly = !SpeechDeadline.Expired(Runner);
        endRequested = false;
        FinalEvaluationPending = true;
        PhaseTimer = TickTimer.None;
        Phase = MatchPhase.AwaitingFinalEvaluation;
        // Retain the original start/deadline as public history. Neither role has
        // an active window in this phase, regardless of how the speech ended.
        FinalEvaluationRequested?.Invoke(EvaluationTicket);
    }

    // Integration boundary for a trusted host-side evaluator, not a player RPC.
    // An acknowledgment contains no invented AI result and cannot target another turn.
    public bool TryCompleteFinalEvaluation(RallyEvaluationTicket ticket)
    {
        if (!IsUsable || !HasStateAuthority || Phase != MatchPhase.AwaitingFinalEvaluation ||
            !FinalEvaluationPending || evaluationAcknowledged || ticket.MatchId != Object.Id ||
            ticket.CityIndex != CurrentCityIndex || ticket.SpeechIndex != CurrentSpeechIndex ||
            ticket.StartTick != SpeechStartTick) return false;
        evaluationAcknowledged = true;
        return true;
    }

    public bool SetTestEvaluationEnabled(bool enabled)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (!IsUsable || !HasStateAuthority || Phase != MatchPhase.Lobby) return false;
        TestEvaluationEnabled = enabled;
        return true;
#else
        return false;
#endif
    }

    public bool TestOnlyCompleteFinalEvaluation()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        return IsUsable && HasStateAuthority && TestEvaluationEnabled && TryCompleteFinalEvaluation(EvaluationTicket);
#else
        return false;
#endif
    }

    private void AdvanceAfterEvaluation()
    {
        evaluationAcknowledged = false;
        FinalEvaluationPending = false;
        if (CurrentSpeechIndex == SpeechesPerCity - 1)
        {
            PhaseTimer = TickTimer.None;
            Phase = MatchPhase.RallyComplete;
            return;
        }
        CurrentSpeechIndex++;
        CurrentSpeaker = OtherPlayer(CurrentSpeaker);
        Counterpropagandist = OtherPlayer(CurrentSpeaker);
        Phase = MatchPhase.RoleTransition;
        PhaseTimer = TickTimer.CreateFromSeconds(Runner, RoleTransitionSeconds);
        var spawner = GetComponent<RallyPlayerSpawner>();
        if (spawner == null || !spawner.PositionPlayersForTurn())
            CancelMatch("Role positioning failed. Match cancelled; no winner.");
    }

    public void CancelMatch(string reason)
    {
        if (!IsUsable || !HasStateAuthority || Phase == MatchPhase.Cancelled) return;
        CancellationReason = reason;
        PhaseTimer = TickTimer.None;
        FinalEvaluationPending = false;
        endRequested = evaluationAcknowledged = false;
        PlayerOneReady = false;
        PlayerTwoReady = false;
        Phase = MatchPhase.Cancelled;
        Runner.SessionInfo.IsOpen = false;
    }

    public override void Render()
    {
        if (lastObservedPhase == Phase) return;
        lastObservedPhase = Phase;
        PhaseObserved?.Invoke(Phase);
    }
}
