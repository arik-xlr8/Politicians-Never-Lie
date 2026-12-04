using System;
using System.Linq;
using Fusion;

public sealed partial class MatchController
{
    public const int RunoffSpeechSeconds = 30, ElectionResultDisplaySeconds = 8;
    [Networked, Capacity(MatchCityGenerator.CityCount)] public NetworkArray<ElectionFinalResult> ElectionResults => default;
    [Networked] public int FinalizedElectionCities { get; private set; }
    [Networked] public int FirstCitiesWon { get; private set; }
    [Networked] public int SecondCitiesWon { get; private set; }
    [Networked] public PlayerRef ElectionWinner { get; private set; }
    [Networked] public PlayerRef RunoffSpeaker { get; private set; }
    [Networked] public int RunoffOrdinal { get; private set; }
    [Networked] public int RunoffStartTick { get; private set; }
    [Networked] public int RunoffEndTick { get; private set; }
    private int runoffDrawSeed;
    private readonly int?[] runoffScores = new int?[2];
    private TickTimer runoffDeliveryDeadline;
    internal RallyTranscriptLedger RunoffTranscripts { get; private set; }
    public bool IsRunoff => IsUsable && (Phase == MatchPhase.RunoffSpeech || Phase == MatchPhase.RunoffEvaluation);
    public bool CaptureAwaitingEvaluation => Phase == MatchPhase.AwaitingFinalEvaluation || Phase == MatchPhase.RunoffEvaluation;
    public bool CapturePhaseActive => Phase == MatchPhase.RallySpeech || Phase == MatchPhase.AwaitingFinalEvaluation || IsRunoff;
    public RallyEvaluationTicket CaptureTicket => IsRunoff ? new RallyEvaluationTicket(Object.Id, ElectionCityIndex, RunoffOrdinal, RunoffStartTick) : EvaluationTicket;
    public int CaptureDurationMs => IsRunoff ? (int)Math.Round((RunoffEndTick - RunoffStartTick) * 1000.0 / Runner.TickRate) : SpeechDurationMs;
    public bool LocalCaptureWindowOpen => IsRunoff ? Phase == MatchPhase.RunoffSpeech && Runner.LocalPlayer == RunoffSpeaker && !PhaseTimer.Expired(Runner) : SpeechWindowOpen;
    internal bool RunoffDeliveryExpired => runoffDeliveryDeadline.Expired(Runner);

    private void RevealCityResult()
    {
        if (!HasStateAuthority || Phase != MatchPhase.CityResultPending) return;
        if (FinalizedElectionCities != ElectionCityIndex || ElectionResults[ElectionCityIndex].Revealed ||
            !adjustedCityResults.TryGetValue(ElectionCityIndex, out var adjusted) || !cityVoteSnapshots.TryGetValue(ElectionCityIndex, out var before) ||
            adjusted.CityId != before.CityId || adjusted.Population != before.Population || adjusted.FirstVotes < 0 || adjusted.SecondVotes < 0 ||
            (long)adjusted.FirstVotes + adjusted.SecondVotes != before.Population)
        { CancelMatch("Election result invalid. Match cancelled; no winner."); return; }
        ElectionResults.Set(ElectionCityIndex, new ElectionFinalResult { Revealed = true, CityId = before.CityId, Population = before.Population,
            BeforeFirst = before.FirstVotes, FinalFirst = adjusted.FirstVotes, FinalSecond = adjusted.SecondVotes,
            FirstRunoff = -1, SecondRunoff = -1 });
        if (adjusted.FirstVotes != adjusted.SecondVotes)
        { FinalizeElectionCity(adjusted.FirstVotes > adjusted.SecondVotes ? PlayerOne : PlayerTwo, 1); return; }
        runoffScores[0] = runoffScores[1] = null;
        runoffDrawSeed = Guid.NewGuid().GetHashCode(); // Fixed before either speech; never published.
        RunoffOrdinal = 0;
        BeginRunoffSpeech();
    }
    private void BeginRunoffSpeech()
    {
        RunoffSpeaker = RunoffOrdinal == 0 ? CityFirstSpeakers[ElectionCityIndex] : OtherPlayer(CityFirstSpeakers[ElectionCityIndex]);
        RunoffStartTick = Runner.Tick.Raw; RunoffEndTick = 0;
        RunoffTranscripts = new RallyTranscriptLedger(TranscriptSession.ToString(), ElectionCityIndex, RunoffOrdinal,
            RunoffStartTick, RunoffSpeaker.PlayerId, OtherPlayer(RunoffSpeaker).PlayerId);
        runoffDeliveryDeadline = TickTimer.None;
        PhaseTimer = TickTimer.CreateFromSeconds(Runner, RunoffSpeechSeconds);
        Phase = MatchPhase.RunoffSpeech;
        ReportAIState("Runoff: one speaker, 30 seconds; no campaign effects.");
    }
    private void UpdateRunoff()
    {
        if (!HasStateAuthority) return;
        if (Phase == MatchPhase.RunoffSpeech && PhaseTimer.Expired(Runner))
        {
            RunoffEndTick = PhaseTimer.TargetTick.Value;
            RunoffTranscripts.Close(30000);
            // Listener has no microphone window and no evaluation. This stream is not scored.
            RunoffTranscripts.Seal(OtherPlayer(RunoffSpeaker).PlayerId, 0, TranscriptStatus.MicrophoneFailed);
            runoffDeliveryDeadline = TickTimer.CreateFromSeconds(Runner, 30);
            PhaseTimer = TickTimer.None; Phase = MatchPhase.RunoffEvaluation;
        }
        if (Phase == MatchPhase.RunoffEvaluation && RunoffDeliveryExpired)
            RunoffTranscripts?.Expire(TranscriptStatus.DeliveryTimedOut);
    }
    internal bool MatchesRunoff(RallyEvaluationTicket ticket) => IsRunoff && ticket.MatchId == Object.Id &&
        ticket.CityIndex == ElectionCityIndex && ticket.SpeechIndex == RunoffOrdinal && ticket.StartTick == RunoffStartTick;
    internal bool CompleteRunoff(RallyEvaluationTicket ticket, RallyAIResult result, int status)
    {
        if (!HasStateAuthority || Phase != MatchPhase.RunoffEvaluation || !MatchesRunoff(ticket)) return false;
        int seat = RunoffSpeaker == PlayerOne ? 0 : 1;
        runoffScores[seat] = result == null ? (int?)null : ElectionRunoffRules.Score(result, Cities[ElectionCityIndex]);
        var revealed = ElectionResults[ElectionCityIndex];
        if (seat == 0) { revealed.FirstRunoff = runoffScores[seat] ?? -1; revealed.FirstRunoffStatus = result != null ? 1 : status; }
        else { revealed.SecondRunoff = runoffScores[seat] ?? -1; revealed.SecondRunoffStatus = result != null ? 1 : status; }
        ElectionResults.Set(ElectionCityIndex, revealed);
        RunoffTranscripts.Expire(TranscriptStatus.Cancelled);
        if (RunoffOrdinal == 0) { RunoffOrdinal = 1; BeginRunoffSpeech(); return true; }
        int[] History(int p) => politicalProgress.History[p].Where(h => h.City == ElectionCityIndex && h.Quality >= 0).Select(h => h.Quality).ToArray();
        int winner = ElectionRunoffRules.Choose(runoffScores[0], runoffScores[1], History(0), History(1), runoffDrawSeed, out int method);
        FinalizeElectionCity(winner == 0 ? PlayerOne : PlayerTwo, method);
        return true;
    }
    private void FinalizeElectionCity(PlayerRef winner, int method)
    {
        if (!HasStateAuthority || FinalizedElectionCities != ElectionCityIndex || (winner != PlayerOne && winner != PlayerTwo)) return;
        var result = ElectionResults[ElectionCityIndex];
        if (!result.Revealed || result.Winner != PlayerRef.None) return;
        result.Winner = winner; result.Method = method; ElectionResults.Set(ElectionCityIndex, result);
        if (winner == PlayerOne) FirstCitiesWon++; else SecondCitiesWon++;
        FinalizedElectionCities++;
        Phase = MatchPhase.CityResultDisplay;
        PhaseTimer = TickTimer.CreateFromSeconds(Runner, ElectionResultDisplaySeconds);
    }
    private void AdvanceElectionCity()
    {
        if (!HasStateAuthority || Phase != MatchPhase.CityResultDisplay || !PhaseTimer.Expired(Runner) || FinalizedElectionCities != ElectionCityIndex + 1) return;
        if (FinalizedElectionCities == MatchCityGenerator.CityCount)
        {
            ElectionWinner = FirstCitiesWon > SecondCitiesWon ? PlayerOne : PlayerTwo;
            PhaseTimer = TickTimer.None; Phase = MatchPhase.ElectionNightComplete; return;
        }
        ElectionCityIndex++;
        electionPlan = new ElectionCountPlan(cityVoteSnapshots[ElectionCityIndex], Guid.NewGuid().GetHashCode());
        ElectionStartTick = Runner.Tick.Raw;
        PhaseTimer = TickTimer.CreateFromSeconds(Runner, ElectionCountingSeconds);
        ElectionDurationTicks = PhaseTimer.TargetTick.Value - ElectionStartTick;
        ReportedVotes = default; Phase = MatchPhase.ElectionCounting;
        // Each new phone phase remains promptly reachable even after players wandered.
        if (!GetComponent<RallyPlayerSpawner>().PositionPlayersForElection())
            CancelMatch("Election player positioning failed. Match cancelled; no winner.");
    }
    private bool AcceptsRunoffTranscript(string session, int city, int speech, int tick, PlayerRef source) =>
        HasStateAuthority && IsRunoff && source == RunoffSpeaker && Runner.ActivePlayers.Contains(source) &&
        RunoffTranscripts != null && RunoffTranscripts.Matches(session, city, speech, tick) &&
        (Phase == MatchPhase.RunoffSpeech || !RunoffDeliveryExpired);
    [Rpc(RpcSources.All, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    private void RPC_RunoffPart(string session, int city, int speech, int tick, int index, int endMs, int captureStartMs, int part, int parts, string text, RpcInfo info = default)
    {
        if (!AcceptsRunoffTranscript(session, city, speech, tick, info.Source)) return;
        int elapsed = RunoffTranscripts.Closed ? RunoffTranscripts.EndMs : (int)Math.Floor((Runner.Tick.Raw - RunoffStartTick) * 1000.0 / Runner.TickRate);
        RunoffTranscripts.AcceptPart(info.Source.PlayerId, TranscriptRole.Speaker, index, endMs, captureStartMs, part, parts, text, Math.Min(30000, elapsed));
    }
    [Rpc(RpcSources.All, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    private void RPC_RunoffSeal(string session, int city, int speech, int tick, int count, int status, RpcInfo info = default)
    {
        if (AcceptsRunoffTranscript(session, city, speech, tick, info.Source)) RunoffTranscripts.Seal(info.Source.PlayerId, count, (TranscriptStatus)status);
    }
}
