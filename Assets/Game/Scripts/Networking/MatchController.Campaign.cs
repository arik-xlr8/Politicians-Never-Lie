using System;
using System.Linq;
using Fusion;
using UnityEngine;

public sealed partial class MatchController
{
    public const float CitySummarySeconds = 10;
    public const float CityReadyCountdownSeconds = 3;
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
                Phase != MatchPhase.CityReadyCountdown || !PhaseTimer.Expired(Runner) ||
                !CityPlayerOneReady || !CityPlayerTwoReady)) return;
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
        PhaseTimer = TickTimer.CreateFromSeconds(Runner, PreparationSeconds);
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
        PhaseTimer = TickTimer.CreateFromSeconds(Runner, CitySummarySeconds);
    }

    private void AdvanceCampaign()
    {
        if (!HasStateAuthority || Phase != MatchPhase.RallyComplete || !PhaseTimer.Expired(Runner) ||
            CompletedCities != CurrentCityIndex + 1) return;
        if (CompletedCities < MatchCityGenerator.CityCount)
        {
            ResetCityReady();
            PhaseTimer = TickTimer.None;
            Phase = MatchPhase.WaitingForBothPlayersReady;
            return;
        }
        if (!TestEvaluationEnabled && cityVoteSnapshots.Count != MatchCityGenerator.CityCount)
        { CancelMatch("Campaign results incomplete. Match cancelled; no winner."); return; }
        Evaluator.RetireCity();
        PhaseTimer = TickTimer.None;
        Phase = MatchPhase.ElectionNightPending;
    }

    private void ResetCityReady() { CityPlayerOneReady = false; CityPlayerTwoReady = false; }

    public bool CityReadyFor(PlayerRef player) => player != PlayerRef.None &&
        ((player == PlayerOne && CityPlayerOneReady) || (player == PlayerTwo && CityPlayerTwoReady));

    public bool CanReadyForNextCity(PlayerRef player) => IsUsable &&
        Phase == MatchPhase.WaitingForBothPlayersReady && CompletedCities == CurrentCityIndex + 1 &&
        CompletedCities > 0 && CompletedCities < MatchCityGenerator.CityCount &&
        player != PlayerRef.None && (player == PlayerOne || player == PlayerTwo) && !CityReadyFor(player);

    public void ReadyForNextCity()
    {
        if (CanReadyForNextCity(Runner.LocalPlayer))
            RPC_CityReady(TranscriptSession.ToString(), CurrentCityIndex);
    }

    // One-way acknowledgment of this completed city. Session/city identity makes
    // delayed requests harmless; authenticated RPC source cannot ready an opponent.
    [Rpc(RpcSources.All, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    private void RPC_CityReady(string session, int completedCityIndex, RpcInfo info = default)
    {
        if (!HasStateAuthority || session != TranscriptSession.ToString() ||
            completedCityIndex != CurrentCityIndex || !CanReadyForNextCity(info.Source) ||
            !Runner.ActivePlayers.Contains(info.Source)) return;
        if (info.Source == PlayerOne) CityPlayerOneReady = true;
        else if (info.Source == PlayerTwo) CityPlayerTwoReady = true;
    }

    private void StartCityReadyCountdown()
    {
        if (!HasStateAuthority || Phase != MatchPhase.WaitingForBothPlayersReady ||
            !CityPlayerOneReady || !CityPlayerTwoReady || CompletedCities != CurrentCityIndex + 1 ||
            CompletedCities >= MatchCityGenerator.CityCount || PlayerOne == PlayerRef.None ||
            PlayerTwo == PlayerRef.None || Runner.ActivePlayers.Count() != 2 ||
            !Runner.ActivePlayers.Contains(PlayerOne) || !Runner.ActivePlayers.Contains(PlayerTwo)) return;
        PhaseTimer = TickTimer.CreateFromSeconds(Runner, CityReadyCountdownSeconds);
        Phase = MatchPhase.CityReadyCountdown;
    }
}
