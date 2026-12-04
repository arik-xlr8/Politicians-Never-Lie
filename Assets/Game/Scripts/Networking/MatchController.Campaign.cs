using System;
using System.Linq;
using Fusion;
using UnityEngine;

public sealed partial class MatchController
{
    public const float CitySummarySeconds = 0;
    public const float CityReadyCountdownSeconds = 0;
    [Networked] public int CompletedCities { get; private set; }
    [Networked] public NetworkBool CityPlayerOneReady { get; private set; }
    [Networked] public NetworkBool CityPlayerTwoReady { get; private set; }
    [Networked, Capacity(MatchCityGenerator.CityCount)] public NetworkArray<PlayerRef> CityFirstSpeakers => default;
    private readonly System.Random campaignRandom = new System.Random(Guid.NewGuid().GetHashCode());
    private readonly RallyPoliticalProgress politicalProgress = new RallyPoliticalProgress();

    private void BeginCity(int index)
    {
        if (!HasStateAuthority || !CitiesGenerated || index < 0 || index >= MatchCityGenerator.CityCount ||
            CompletedCities != index || CurrentCityIndex != index - 1 ||
            (index == 0 ? Phase != MatchPhase.StartingCountdown :
                Phase != MatchPhase.RallyComplete || !BothTransitionPlayersReady)) return;
        ResetCityReady();
        Evaluator.RetireCity();
        Transcripts?.Expire(TranscriptStatus.Cancelled);
        Transcripts = null;
        CurrentCityIndex = index;
        CurrentSpeechIndex = -1;
        SpeechStartTick = SpeechEndTick = 0;
        SpeechDeadline = TickTimer.None;
        transcriptDeliveryTimer = TickTimer.None;
        transcriptsPublished = endRequested = evaluationAcknowledged = false;
        FinalEvaluationPending = SpeechEndedEarly = false;
        FirstSpeaker = campaignRandom.Next(2) == 0 ? PlayerOne : PlayerTwo;
        CityFirstSpeakers.Set(index, FirstSpeaker);
        CurrentSpeaker = FirstSpeaker;
        Counterpropagandist = OtherPlayer(FirstSpeaker);
        CreateAudience();
        Phase = MatchPhase.CityPreparation;
        PhaseTimer = TickTimer.None;
        if (index > 0 && !(GetComponent<RallyPlayerSpawner>()?.PositionPlayersForTurn() ?? false))
            CancelMatch("City positioning failed. Match cancelled; no winner.");
    }

    private void CompleteCampaignCity()
    {
        if (!HasStateAuthority || Phase != MatchPhase.AwaitingFinalEvaluation ||
            CurrentSpeechIndex != SpeechesPerCity - 1 || CompletedCities != CurrentCityIndex) return;
        LockAudienceVotes();
        if (!TestEvaluationEnabled && !cityVoteSnapshots.ContainsKey(CurrentCityIndex))
        { CancelMatch("City result could not be saved. Match cancelled; no winner."); return; }
        CompletedCities++;
        ResetCityReady();
        Phase = MatchPhase.RallyComplete;
        PhaseTimer = TickTimer.None;
    }

    private void AdvanceCampaign()
    {
        if (!HasStateAuthority || Phase != MatchPhase.RallyComplete || !BothTransitionPlayersReady ||
            CompletedCities != CurrentCityIndex + 1) return;
        if (CompletedCities < MatchCityGenerator.CityCount)
        {
            BeginCity(CurrentCityIndex + 1);
            return;
        }
        if (!TestEvaluationEnabled && cityVoteSnapshots.Count != MatchCityGenerator.CityCount)
        { CancelMatch("Campaign results incomplete. Match cancelled; no winner."); return; }
        ResetCityReady();
        Evaluator.RetireCity();
        PhaseTimer = TickTimer.None;
        Phase = MatchPhase.ElectionNightPending;
    }

    // Every gate has a distinct revision, including separate gates within one city.
    // Older enum values/Ready fields retain their serialized identities; no obsolete inter-city countdown gate is entered. Speech preparation follows its own Ready authorization.
    [Networked] public int ReadyRevision { get; private set; }
    private void ResetCityReady()
    {
        CityPlayerOneReady = CityPlayerTwoReady = false;
        ReadyRevision++;
    }

    public static bool IsTransitionReadyPhase(MatchPhase phase) =>
        phase == MatchPhase.CityPreparation || phase == MatchPhase.RoleTransition || phase == MatchPhase.RallyComplete;
    public bool TransitionReadyOpen => IsUsable && IsTransitionReadyPhase(Phase) && !FinalEvaluationPending &&
        (Phase == MatchPhase.CityPreparation || CurrentSlotOutcome == RallySlotOutcome.Valid || CurrentSlotOutcome == RallySlotOutcome.Invalid);
    private bool BothTransitionPlayersReady => TransitionReadyOpen && CityPlayerOneReady && CityPlayerTwoReady &&
        PlayerOne != PlayerRef.None && PlayerTwo != PlayerRef.None && Runner.ActivePlayers.Count() == 2 &&
        Runner.ActivePlayers.Contains(PlayerOne) && Runner.ActivePlayers.Contains(PlayerTwo);
    public bool CityReadyFor(PlayerRef player) => player != PlayerRef.None &&
        ((player == PlayerOne && CityPlayerOneReady) || (player == PlayerTwo && CityPlayerTwoReady));
    public bool CanReadyForTransition(PlayerRef player) => TransitionReadyOpen &&
        player != PlayerRef.None && (player == PlayerOne || player == PlayerTwo) && !CityReadyFor(player);
    public void ReadyForTransition()
    {
        if (CanReadyForTransition(Runner.LocalPlayer))
            RPC_TransitionReady(TranscriptSession.ToString(), CurrentCityIndex, CurrentSpeechIndex, Phase, ReadyRevision);
    }
    // Authenticated source only: a caller cannot ready another identity. Requests while AI is
    // pending are rejected, not remembered. Duplicate/late packets cannot ready a later gate.
    [Rpc(RpcSources.All, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    private void RPC_TransitionReady(string session, int city, int speech, MatchPhase phase, int revision, RpcInfo info = default)
    {
        if (!HasStateAuthority || session != TranscriptSession.ToString() || city != CurrentCityIndex ||
            speech != CurrentSpeechIndex || phase != Phase || revision != ReadyRevision ||
            !CanReadyForTransition(info.Source) || !Runner.ActivePlayers.Contains(info.Source)) return;
        if (info.Source == PlayerOne) CityPlayerOneReady = true;
        else if (info.Source == PlayerTwo) CityPlayerTwoReady = true;
    }
}
