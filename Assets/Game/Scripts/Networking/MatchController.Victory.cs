using System;
using System.Linq;
using Fusion;

public sealed partial class MatchController
{
    public const int VictoryAnnouncementSeconds = 8;
    public const int BalconySpeechSeconds = 60;
    [Networked] public int BalconyStartTick { get; private set; }
    [Networked] public int BalconyEndTick { get; private set; }
    [Networked] public NetworkBool BalconyEndedEarly { get; private set; }
    private bool balconyEndRequested;
    public bool InVictory => IsUsable && (Phase == MatchPhase.VictoryAnnouncement || InBalcony || InWarehouse || Phase == MatchPhase.MatchComplete);
    public bool InBalcony => IsUsable && (Phase == MatchPhase.BalconySpeech || Phase == MatchPhase.WarehouseFinalPending);
    public bool BalconyWindowOpen => IsUsable && Phase == MatchPhase.BalconySpeech && !PhaseTimer.Expired(Runner);
    public bool CanEndBalcony(PlayerRef player) => BalconyWindowOpen && player != PlayerRef.None && player == ElectionWinner;

    private void AnnounceVictory()
    {
        if (!HasStateAuthority || Phase != MatchPhase.ElectionNightComplete) return;
        var results = Enumerable.Range(0,MatchCityGenerator.CityCount).Select(i => ElectionResults[i]).ToArray();
        if (FinalizedElectionCities != MatchCityGenerator.CityCount || !MatchVictoryRules.TryWinner(results, PlayerOne, PlayerTwo, out var winner, out int first, out int second) ||
            first != FirstCitiesWon || second != SecondCitiesWon || winner != ElectionWinner || cityVoteSnapshots.Count != MatchCityGenerator.CityCount)
        { CancelMatch("Final election records invalid. Match cancelled; no winner."); return; }
        for (int i=0;i<MatchCityGenerator.CityCount;i++)
            if (!cityVoteSnapshots.TryGetValue(i,out var saved) || saved.CityId != results[i].CityId || saved.Population != results[i].Population ||
                Cities[i].CityId != results[i].CityId || Cities[i].Voters != results[i].Population)
            { CancelMatch("Final city identity mismatch. Match cancelled; no winner."); return; }
        Phase = MatchPhase.VictoryAnnouncement;
        PhaseTimer = TickTimer.CreateFromSeconds(Runner, VictoryAnnouncementSeconds);
    }

    private void BeginBalcony()
    {
        if (!HasStateAuthority || Phase != MatchPhase.VictoryAnnouncement || !PhaseTimer.Expired(Runner)) return;
        var launcher = Runner.GetComponent<RallySessionLink>()?.Launcher;
        if (launcher == null) { CancelMatch("Balcony presentation missing. No winner."); return; }
        launcher.EnsureBalcony();
        foreach (var player in new[] { PlayerOne, PlayerTwo })
            if (!Runner.TryGetPlayerObject(player, out var avatar) || avatar == null || !avatar.IsValid || !avatar.GetComponent<RallyPlayer>().PositionForBalcony())
            { CancelMatch("Balcony player positioning failed. No winner."); return; }
        BalconyStartTick = Runner.Tick.Raw;
        BalconyEndTick = 0; BalconyEndedEarly = false; balconyEndRequested = false;
        PhaseTimer = TickTimer.CreateFromSeconds(Runner, BalconySpeechSeconds);
        Phase = MatchPhase.BalconySpeech;
    }

    private void UpdateBalcony()
    {
        if (!HasStateAuthority || Phase != MatchPhase.BalconySpeech || (!balconyEndRequested && !PhaseTimer.Expired(Runner))) return;
        BalconyEndedEarly = !PhaseTimer.Expired(Runner);
        BalconyEndTick = Math.Min(Runner.Tick.Raw, PhaseTimer.TargetTick ?? Runner.Tick.Raw);
        balconyEndRequested = false; PhaseTimer = TickTimer.None;
        Phase = MatchPhase.WarehouseFinalPending;
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    private void RPC_EndBalcony(int startTick, RpcInfo info = default)
    {
        if (!HasStateAuthority || !CanEndBalcony(info.Source) || !Runner.ActivePlayers.Contains(info.Source) || startTick != BalconyStartTick) return;
        balconyEndRequested = true;
    }
}

// Pure validation of already-finalized public results. Never derives votes or writes results.
public static class MatchVictoryRules
{
    public static bool TryWinner(ElectionFinalResult[] results, PlayerRef first, PlayerRef second, out PlayerRef winner, out int firstWins, out int secondWins)
    {
        winner = PlayerRef.None; firstWins = secondWins = 0;
        if (first == PlayerRef.None || second == PlayerRef.None || first == second || results == null || results.Length != MatchCityGenerator.CityCount) return false;
        var ids = new System.Collections.Generic.HashSet<int>();
        foreach (var r in results)
        {
            if (!r.Revealed || !ids.Add(r.CityId) || r.Population <= 0 || r.FinalFirst < 0 || r.FinalSecond < 0 ||
                (long)r.FinalFirst + r.FinalSecond != r.Population || (r.Winner != first && r.Winner != second)) return false;
            if (r.Winner == first) firstWins++; else secondWins++;
        }
        winner = firstWins > MatchCityGenerator.CityCount / 2 ? first : second;
        return true;
    }
}
