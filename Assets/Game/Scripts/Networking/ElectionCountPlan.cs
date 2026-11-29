using System;

// Host memory only. Never replicate the order, seed, snapshot or final totals.
// Each locked NPC represents exactly population / 100 real ballots.
public sealed class ElectionCountPlan
{
    private readonly int[] order = new int[100], firstPrefix = new int[101];
    private readonly int population, blockSize;
    public ElectionCountPlan(RallyCityVoteSnapshot snapshot, int seed)
    {
        if (snapshot == null || snapshot.Population <= 0 || snapshot.Population % 100 != 0)
            throw new ArgumentException("Invalid locked population.");
        population = snapshot.Population; blockSize = population / 100;
        int first = 0;
        for (int i = 0; i < 100; i++)
        {
            int choice = snapshot.Allegiance(i);
            if (choice != 0 && choice != 1) throw new ArgumentException("Invalid locked ballot.");
            order[i] = choice; if (choice == 0) first++;
        }
        if (first != snapshot.FirstNPCs || snapshot.FirstVotes != first * blockSize ||
            snapshot.SecondVotes != population - snapshot.FirstVotes || snapshot.SecondNPCs != 100 - first)
            throw new ArgumentException("Inconsistent locked totals.");
        var random = new Random(seed);
        for (int i = 99; i > 0; i--)
        { int j = random.Next(i + 1); int value = order[i]; order[i] = order[j]; order[j] = value; }
        for (int i = 0; i < 100; i++) firstPrefix[i + 1] = firstPrefix[i] + (order[i] == 0 ? blockSize : 0);
    }
    public ElectionReportedVotes AtTick(int now, int start, int duration)
    {
        if (duration <= 0) throw new ArgumentOutOfRangeException(nameof(duration));
        // Tick differences support the runner's signed tick wrap as well.
        int elapsed = Math.Max(0, Math.Min(duration, unchecked(now - start)));
        int counted = (int)((long)population * elapsed / duration);
        int blocks = counted / blockSize, remainder = counted % blockSize;
        int first = firstPrefix[blocks] + (blocks < 100 && order[blocks] == 0 ? remainder : 0);
        return new ElectionReportedVotes { Counted = counted, First = first, Second = counted - first };
    }
}

// ONLY already reported ballots. No total for an uncounted candidate or future city.
public struct ElectionReportedVotes : Fusion.INetworkStruct
{
    public int Counted, First, Second;
}
