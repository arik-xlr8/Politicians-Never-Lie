using System;
using System.Linq;
using Fusion;
using UnityEngine;

public enum MatchPhase { Lobby, StartingCountdown, CityPreparation, RallySpeech, Cancelled, AwaitingFinalEvaluation, RoleTransition, RallyComplete, ElectionNightPending, WaitingForBothPlayersReady, CityReadyCountdown, ElectionCounting, PhoneSpendingPending, PhoneSpending, CityResultPending, RunoffSpeech, RunoffEvaluation, CityResultDisplay, ElectionNightComplete, VictoryAnnouncement, BalconySpeech, WarehouseFinalPending, WarehouseInteraction, WarehouseAction, MatchComplete, SpeechPreparation }
public enum RallySlotOutcome : byte { Pending, Valid, Invalid }

// Correlates an asynchronous final result with one speech on one match object.
// The host evaluator returns this ticket on Unity's main thread.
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
public sealed partial class MatchController : NetworkBehaviour
{
    public const float LobbyCountdownSeconds = 0;
    public const float PreparationSeconds = 5;
    public const float SpeechSeconds = 40;
    public const float RoleTransitionSeconds = 0;
    public const int SpeechesPerCity = 2;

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
    [Networked] public int SpeechEndTick { get; private set; }
    [Networked] public NetworkString<_32> TranscriptSession { get; private set; }
    [Networked] public TickTimer SpeechDeadline { get; private set; }
    [Networked] public NetworkBool SpeechEndedEarly { get; private set; }
    [Networked] public NetworkBool FinalEvaluationPending { get; private set; }
    [Networked] public NetworkBool TestEvaluationEnabled { get; private set; }
    [Networked] public NetworkString<_128> CancellationReason { get; private set; }
    // Public slot validity only. No score, finances, NPC allegiance or vote data.
    [Networked, Capacity(MatchCityGenerator.CityCount * SpeechesPerCity)] public NetworkArray<byte> SlotOutcomes => default;
    public RallySlotOutcome SlotOutcome(int city, int speech) => city < 0 || city >= MatchCityGenerator.CityCount || speech < 0 || speech >= SpeechesPerCity ?
        RallySlotOutcome.Pending : (RallySlotOutcome)SlotOutcomes[city * SpeechesPerCity + speech];
    public RallySlotOutcome CurrentSlotOutcome => SlotOutcome(CurrentCityIndex, CurrentSpeechIndex);
    private bool invalidTurnRequested;

    // Presentation-only notification, once per observed phase, on each peer.
    public event Action<MatchPhase> PhaseObserved;
    // Host only, once per speech. Subscribe before speech end, or inspect the
    // pending ticket when attaching later. This event does not evaluate anything.
    public event Action<RallyEvaluationTicket> FinalEvaluationRequested;
    // Task 5 consumes this host-only snapshot after both streams complete or fail.
    // Failure is explicit and is never converted into fabricated recognized words.
    public event Action<RallyEvaluationTicket, RallyTranscriptLedger> FinalTranscriptsReady;
    public RallyTranscriptLedger Transcripts { get; private set; }
    private bool transcriptsPublished;
    private TickTimer transcriptDeliveryTimer;
    private MatchPhase? lastObservedPhase;
    private bool endRequested;
    private bool evaluationAcknowledged;

    public bool IsUsable => Object != null && Object.IsValid;
    public bool SpeechWindowOpen => IsUsable && Phase == MatchPhase.RallySpeech && !SpeechDeadline.Expired(Runner);
    public bool CounterpropagandaWindowOpen => SpeechWindowOpen;
    public RallyEvaluationTicket EvaluationTicket => new RallyEvaluationTicket(Object.Id, CurrentCityIndex, CurrentSpeechIndex, SpeechStartTick);

    public override void Spawned()
    {
        gameObject.AddComponent<LiveMcpBridge>();
        if (!HasStateAuthority) { AttachAudience(); return; }
        Phase = MatchPhase.Lobby;
        PlayerOneName = PlayerTwoName = default;
        CurrentCityIndex = -1;
        ElectionCityIndex = -1;
        CurrentSpeechIndex = -1;
        TranscriptSession = Guid.NewGuid().ToString("N");
        PhaseTimer = TickTimer.None;
        RefreshRoster();
        Evaluator = gameObject.AddComponent<AIManager>();
        AttachAudience();
    }

    public override void FixedUpdateNetwork()
    {
        TickSecretaryCalls();
        if (!HasStateAuthority || Phase == MatchPhase.Cancelled || Phase == MatchPhase.MatchComplete) return;
        RefreshRoster();
        if (Phase == MatchPhase.Cancelled) return;

        CaptureCounterEndpoints();

        switch (Phase)
        {
            case MatchPhase.Lobby:
                if (PlayerOne != PlayerRef.None && PlayerTwo != PlayerRef.None &&
                    PlayerOneReady && PlayerTwoReady && Runner.ActivePlayers.Count() == 2 &&
                    (TestEvaluationEnabled || AIReady))
                {
                    // Both lobby acknowledgments and AI readiness authorize preparation immediately.
                    Runner.SessionInfo.IsOpen = false;
                    PhaseTimer = TickTimer.None;
                    Phase = MatchPhase.StartingCountdown;
                    BeginFirstCity();
                }
                break;
            case MatchPhase.StartingCountdown:
                BeginFirstCity();
                break;
            case MatchPhase.CityPreparation:
                if (BothTransitionPlayersReady)
                {
                    CurrentSpeechIndex = 0;
                    CurrentSpeaker = FirstSpeaker;
                    Counterpropagandist = OtherPlayer(CurrentSpeaker);
                    BeginSpeechPreparation();
                }
                break;
            case MatchPhase.SpeechPreparation:
                if (PhaseTimer.Expired(Runner)) BeginSpeech();
                break;
            case MatchPhase.RallySpeech:
                if (SpeechDeadline.Expired(Runner) || endRequested || invalidTurnRequested) FinishSpeech();
                break;
            case MatchPhase.AwaitingFinalEvaluation:
                if (invalidTurnRequested) { invalidTurnRequested = false; AdvanceAfterEvaluation(); break; }
                if (transcriptDeliveryTimer.Expired(Runner)) Transcripts?.Expire(TranscriptStatus.DeliveryTimedOut);
                PublishTranscripts();
                if (evaluationAcknowledged) AdvanceAfterEvaluation();
                break;
            case MatchPhase.RoleTransition:
                if (BothTransitionPlayersReady) CompleteRoleTransition();
                break;
            case MatchPhase.RallyComplete:
                if (BothTransitionPlayersReady) AdvanceCampaign();
                break;
            case MatchPhase.ElectionNightPending:
                BeginElectionNight();
                break;
            case MatchPhase.PhoneSpendingPending:
                PrepareSecretarySpending();
                break;
            case MatchPhase.PhoneSpending:
                UpdatePhoneSpending();
                break;
            case MatchPhase.ElectionCounting:
                UpdateElectionCount();
                break;
            case MatchPhase.CityResultPending:
                RevealCityResult(); break;
            case MatchPhase.RunoffSpeech:
            case MatchPhase.RunoffEvaluation:
                UpdateRunoff(); break;
            case MatchPhase.CityResultDisplay:
                AdvanceElectionCity(); break;
            case MatchPhase.ElectionNightComplete: AnnounceVictory(); break;
            case MatchPhase.VictoryAnnouncement: BeginBalcony(); break;
            case MatchPhase.BalconySpeech: UpdateBalcony(); break;
            case MatchPhase.WarehouseFinalPending: BeginWarehouse(); break;
            case MatchPhase.WarehouseInteraction:
            case MatchPhase.WarehouseAction: UpdateWarehouse(); break;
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
        player != PlayerRef.None && (player == PlayerOne || player == PlayerTwo) && HasDisplayName(player);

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
        BeginCity(0);
    }

    private PlayerRef OtherPlayer(PlayerRef player) => player == PlayerOne ? PlayerTwo : PlayerOne;

    private void BeginSpeechPreparation()
    {
        if (!HasStateAuthority || !BothTransitionPlayersReady ||
            (Phase != MatchPhase.CityPreparation && Phase != MatchPhase.RoleTransition)) return;
        ResetCityReady(); // Invalidates duplicate/late Ready packets before the countdown starts.
        Transcripts?.Expire(TranscriptStatus.Cancelled);
        Transcripts = null;
        SpeechStartTick = SpeechEndTick = 0;
        SpeechDeadline = TickTimer.None;
        PhaseTimer = TickTimer.CreateFromSeconds(Runner, PreparationSeconds);
        Phase = MatchPhase.SpeechPreparation;
    }

    private void BeginSpeech()
    {
        if (!HasStateAuthority || Phase != MatchPhase.SpeechPreparation || !PhaseTimer.Expired(Runner)) return;
        invalidTurnRequested = false;
        audienceTurn = audienceState?.PreviewTurn();
        endRequested = evaluationAcknowledged = false;
        SpeechEndedEarly = FinalEvaluationPending = false;
        SpeechStartTick = Runner.Tick.Raw;
        SpeechEndTick = 0;
        transcriptsPublished = false;
        transcriptDeliveryTimer = TickTimer.None;
        Transcripts = new RallyTranscriptLedger(TranscriptSession.ToString(), CurrentCityIndex, CurrentSpeechIndex,
            SpeechStartTick, CurrentSpeaker.PlayerId, Counterpropagandist.PlayerId);
        SpeechDeadline = TickTimer.CreateFromSeconds(Runner, SpeechSeconds);
        PhaseTimer = SpeechDeadline;
        Phase = MatchPhase.RallySpeech;
    }

    public bool CanEndSpeech(PlayerRef player) => (SpeechWindowOpen && player != PlayerRef.None && player == CurrentSpeaker) || CanEndBalcony(player);

    public void EndLocalSpeech()
    {
        if (CanEndBalcony(Runner.LocalPlayer)) { RPC_EndBalcony(BalconyStartTick); return; }
        if (CanEndSpeech(Runner.LocalPlayer)) RPC_EndSpeech(CurrentCityIndex, CurrentSpeechIndex, SpeechStartTick);
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    private void RPC_EndSpeech(int cityIndex, int speechIndex, int startTick, RpcInfo info = default)
    {
        if (!HasStateAuthority || !SpeechWindowOpen || endRequested || !CanEndSpeech(info.Source) ||
            !Runner.ActivePlayers.Contains(info.Source) || cityIndex != CurrentCityIndex ||
            speechIndex != CurrentSpeechIndex || startTick != SpeechStartTick) return;
        // Consume in simulation, so manual completion and deadline expiry share one path.
        endRequested = true;
    }

    private void FinishSpeech()
    {
        CaptureCounterEndpoints(true);
        SpeechEndedEarly = !SpeechDeadline.Expired(Runner);
        endRequested = false;
        FinalEvaluationPending = true;
        PhaseTimer = TickTimer.None;
        Phase = MatchPhase.AwaitingFinalEvaluation;
        SpeechEndTick = Math.Min(Runner.Tick.Raw, SpeechDeadline.TargetTick ?? Runner.Tick.Raw);
        Transcripts?.Close(SpeechDurationMs);
        transcriptDeliveryTimer = TickTimer.CreateFromSeconds(Runner, 30);
        // Retain the original start/deadline as public history. Neither role has
        // an active window in this phase, regardless of how the speech ended.
        FinalEvaluationRequested?.Invoke(EvaluationTicket);
    }

    // Integration boundary for a trusted host-side evaluator, not a player RPC.
    // An acknowledgment contains no invented AI result and cannot target another turn.
    public bool TryCompleteFinalEvaluation(RallyEvaluationTicket ticket)
        => AcknowledgeEvaluation(ticket, false);

    private bool AcknowledgeEvaluation(RallyEvaluationTicket ticket, bool testOnly)
    {
        if (!IsUsable || !HasStateAuthority || Phase != MatchPhase.AwaitingFinalEvaluation ||
            !FinalEvaluationPending || evaluationAcknowledged || ticket.MatchId != Object.Id ||
            ticket.CityIndex != CurrentCityIndex || ticket.SpeechIndex != CurrentSpeechIndex ||
            ticket.StartTick != SpeechStartTick) return false;
        if (!testOnly && (Transcripts == null || !Transcripts.Ready || Evaluator == null ||
            !Evaluator.FinalsSucceeded(ticket))) return false;
        if (CurrentSlotOutcome != RallySlotOutcome.Pending) return false;
        if (!testOnly && !CommitAudienceTurn()) return false;
        SlotOutcomes.Set(CurrentCityIndex * SpeechesPerCity + CurrentSpeechIndex, (byte)RallySlotOutcome.Valid);
        evaluationAcknowledged = true;
        return true;
    }

    // Host-only terminal decision for this exact atomic stage/counter slot.
    internal bool TryInvalidateTurn(RallyEvaluationTicket ticket, string message)
    {
        if (!IsUsable || !HasStateAuthority || evaluationAcknowledged || CurrentSlotOutcome != RallySlotOutcome.Pending ||
            (Phase != MatchPhase.RallySpeech && Phase != MatchPhase.AwaitingFinalEvaluation) ||
            ticket.MatchId != Object.Id || ticket.CityIndex != CurrentCityIndex || ticket.SpeechIndex != CurrentSpeechIndex ||
            ticket.StartTick != SpeechStartTick) return false;
        SlotOutcomes.Set(CurrentCityIndex * SpeechesPerCity + CurrentSpeechIndex, (byte)RallySlotOutcome.Invalid);
        invalidTurnRequested = true;
        Transcripts?.Expire(TranscriptStatus.Cancelled);
        DiscardAudienceTurn();
        ReportAIState(message);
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
        return IsUsable && HasStateAuthority && TestEvaluationEnabled && AcknowledgeEvaluation(EvaluationTicket, true);
#else
        return false;
#endif
    }

    private void AdvanceAfterEvaluation()
    {
        evaluationAcknowledged = false;
        FinalEvaluationPending = false;
        Transcripts?.Expire(TranscriptStatus.Cancelled);
        if (CurrentSpeechIndex == SpeechesPerCity - 1)
        {
            CompleteCampaignCity();
            return;
        }
        ResetCityReady();
        Phase = MatchPhase.RoleTransition;
        PhaseTimer = TickTimer.None;
    }

    private void CompleteRoleTransition()
    {
        if (!HasStateAuthority || Phase != MatchPhase.RoleTransition || !BothTransitionPlayersReady) return;
        CurrentSpeaker = OtherPlayer(CurrentSpeaker);
        Counterpropagandist = OtherPlayer(CurrentSpeaker);
        var spawner = GetComponent<RallyPlayerSpawner>();
        if (spawner == null || !spawner.PositionPlayersForTurn())
        { CancelMatch("Role positioning failed. Match cancelled; no winner."); return; }
        BeginSpeechPreparation();
        CurrentSpeechIndex++; // Advance only after the previous valid/invalid slot authorized its Ready gate.
    }

    public void CancelMatch(string reason)
    {
        if (!IsUsable || !HasStateAuthority || Phase == MatchPhase.Cancelled || Phase == MatchPhase.MatchComplete) return;
        ResetSkipApproval();
        CancellationReason = reason;
        electionPlan = null;
        ElectionWinner = PlayerRef.None;
        RunoffTranscripts?.Expire(TranscriptStatus.Cancelled);
        FirstPhoneInUse = SecondPhoneInUse = false;
        invalidTurnRequested = false;
        DiscardAudienceTurn();
        Transcripts?.Expire(TranscriptStatus.Cancelled);
        PhaseTimer = TickTimer.None;
        FinalEvaluationPending = false;
        endRequested = evaluationAcknowledged = false;
        PlayerOneReady = false;
        PlayerTwoReady = false;
        ResetCityReady();
        Phase = MatchPhase.Cancelled;
        Runner.SessionInfo.IsOpen = false;
    }

    public override void Render()
    {
        TickSecretaryCalls();
        if (LocalEvaluation != null && LocalEvaluation.city != CurrentCityIndex) LocalEvaluation = null;
        if (lastObservedPhase == Phase) return;
        lastObservedPhase = Phase;
        PhaseObserved?.Invoke(Phase);
    }

    public int SpeechDurationMs => SpeechEndTick == 0 ? 0 :
        (int)Math.Round((SpeechEndTick - SpeechStartTick) * 1000.0 / Runner.TickRate);

    private void PublishTranscripts()
    {
        if (transcriptsPublished || Transcripts == null || !Transcripts.Ready) return;
        transcriptsPublished = true;
        FinalTranscriptsReady?.Invoke(EvaluationTicket, Transcripts);
    }

    public void SubmitLocalTranscript(RallyEvaluationTicket ticket, string session, TranscriptRole role,
        int index, int endMs, int captureStartMs, string text)
    {
        var parts = RallyTranscriptLedger.Split(text).ToArray();
        if (MatchesRunoff(ticket))
        {
            for (int i = 0; i < parts.Length; i++) RPC_RunoffPart(session, ticket.CityIndex, ticket.SpeechIndex, ticket.StartTick, index, endMs, captureStartMs, i, parts.Length, parts[i]);
            return;
        }
        for (int i = 0; i < parts.Length; i++)
            RPC_TranscriptPart(session, ticket.CityIndex, ticket.SpeechIndex, ticket.StartTick,
                (int)role, index, endMs, captureStartMs, i, parts.Length, parts[i]);
    }

    public void SealLocalTranscript(RallyEvaluationTicket ticket, string session, int count, TranscriptStatus status)
    {
        if (MatchesRunoff(ticket)) RPC_RunoffSeal(session, ticket.CityIndex, ticket.SpeechIndex, ticket.StartTick, count, (int)status);
        else RPC_TranscriptSeal(session, ticket.CityIndex, ticket.SpeechIndex, ticket.StartTick, count, (int)status);
    }

    private bool AcceptsTranscript(string session, int city, int speech, int tick, PlayerRef source) =>
        HasStateAuthority && Transcripts != null && Transcripts.Matches(session, city, speech, tick) &&
        Runner.ActivePlayers.Contains(source) && (source == PlayerOne || source == PlayerTwo) &&
        (Phase == MatchPhase.RallySpeech || (Phase == MatchPhase.AwaitingFinalEvaluation && !transcriptDeliveryTimer.Expired(Runner)));

    [Rpc(RpcSources.All, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    private void RPC_TranscriptPart(string session, int city, int speech, int tick, int role,
        int index, int endMs, int captureStartMs, int part, int parts, string text, RpcInfo info = default)
    {
        if (!AcceptsTranscript(session, city, speech, tick, info.Source)) return;
        int elapsed = Transcripts.Closed ? Transcripts.EndMs :
            (int)Math.Floor((Runner.Tick.Raw - SpeechStartTick) * 1000.0 / Runner.TickRate);
        Transcripts.AcceptPart(info.Source.PlayerId, (TranscriptRole)role, index, endMs, captureStartMs, part, parts, text, elapsed);
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    private void RPC_TranscriptSeal(string session, int city, int speech, int tick, int count, int status, RpcInfo info = default)
    {
        if (!AcceptsTranscript(session, city, speech, tick, info.Source)) return;
        Transcripts.Seal(info.Source.PlayerId, count, (TranscriptStatus)status);
    }
}
