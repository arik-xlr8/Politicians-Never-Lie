using System;
using Fusion;

public sealed partial class MatchController
{
    public const int ElectionCountingSeconds = 30;
    [Networked] public int ElectionCityIndex { get; private set; }
    [Networked] public int ElectionStartTick { get; private set; }
    [Networked] public int ElectionDurationTicks { get; private set; }
    [Networked] public ElectionReportedVotes ReportedVotes { get; private set; }
    private ElectionCountPlan electionPlan;
    public bool InElectionRoom => IsUsable && (Phase == MatchPhase.ElectionCounting || Phase == MatchPhase.PhoneSpendingPending || Phase == MatchPhase.PhoneSpending || Phase == MatchPhase.CityResultPending || IsRunoff || Phase == MatchPhase.CityResultDisplay || Phase == MatchPhase.ElectionNightComplete || Phase == MatchPhase.VictoryAnnouncement);
    public bool MovementWindowOpen => SpeechWindowOpen || InElectionRoom || InBalcony || (InWarehouse && Phase == MatchPhase.WarehouseInteraction);
    // Reuse the input packet's epoch field; campaign input cannot move election avatars.
    public int MovementInputTick => InWarehouse ? WarehouseStartTick : InBalcony ? BalconyStartTick : InElectionRoom ? ElectionStartTick : SpeechStartTick;

    private void BeginElectionNight()
    {
        if (!HasStateAuthority || Phase != MatchPhase.ElectionNightPending || ElectionCityIndex != -1) return;
        // The pre-existing development acknowledgement mode intentionally has no votes.
        // It cannot fabricate an election; its checkpoint remains pending.
        if (TestEvaluationEnabled) return;
        if (CompletedCities != MatchCityGenerator.CityCount || CurrentCityIndex != MatchCityGenerator.CityCount - 1 || cityVoteSnapshots.Count != MatchCityGenerator.CityCount)
        { CancelMatch("Election records incomplete. Match cancelled; no winner."); return; }
        try
        {
            for (int i = 0; i < MatchCityGenerator.CityCount; i++)
            {
                if (!cityVoteSnapshots.TryGetValue(i, out var saved) || saved.CityId != Cities[i].CityId || saved.Population != Cities[i].Voters)
                    throw new InvalidOperationException("Election city identity mismatch.");
                // Validate all retained records locally, without revealing future totals.
                _ = new ElectionCountPlan(saved, 0);
            }
            var launcher = Runner.GetComponent<RallySessionLink>()?.Launcher;
            if (launcher == null) throw new InvalidOperationException("Election presentation missing.");
            launcher.EnsureElectionRoom();
            if (!GetComponent<RallyPlayerSpawner>().PositionPlayersForElection())
                throw new InvalidOperationException("Election player positioning failed.");
            electionPlan = new ElectionCountPlan(cityVoteSnapshots[0], Guid.NewGuid().GetHashCode());
            ElectionCityIndex = 0;
            ElectionStartTick = Runner.Tick.Raw;
            PhaseTimer = TickTimer.CreateFromSeconds(Runner, ElectionCountingSeconds);
            ElectionDurationTicks = PhaseTimer.TargetTick.Value - ElectionStartTick;
            ReportedVotes = default;
            Phase = MatchPhase.ElectionCounting;
        }
        catch (Exception)
        { CancelMatch("Election initialization failed. Match cancelled; no winner."); }
    }

    private void UpdateElectionCount()
    {
        if (!HasStateAuthority || Phase != MatchPhase.ElectionCounting || electionPlan == null) return;
        ReportedVotes = electionPlan.AtTick(Runner.Tick.Raw, ElectionStartTick, ElectionDurationTicks);
        if (!PhaseTimer.Expired(Runner)) return;
        // This is the TRUE pre-spending result, not a winner. Spending and finalization follow.
        Phase = MatchPhase.PhoneSpendingPending;
        PhaseTimer = TickTimer.None;
        electionPlan = null;
    }
}
