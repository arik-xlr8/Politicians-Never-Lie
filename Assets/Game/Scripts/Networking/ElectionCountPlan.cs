using System;

// Host memory only. Never replicate the order, seed, snapshot or final totals.
// NPC blocks retain their original ballots; the one locked specialization
// transfer is distributed deterministically across donor blocks, exactly once.
public sealed class ElectionCountPlan
{
    private readonly int[] firstInBlock = new int[100], firstPrefix = new int[101];
    private readonly int population, blockSize;
    public ElectionCountPlan(RallyCityVoteSnapshot snapshot, int seed)
    {
        if (snapshot == null || snapshot.Population <= 0 || snapshot.Population % 100 != 0)
            throw new ArgumentException("Invalid locked population.");
        population = snapshot.Population; blockSize = population / 100;
        var order = new int[100]; int first = 0;
        for (int i = 0; i < 100; i++)
        {
            int choice = snapshot.Allegiance(i);
            if (choice != 0 && choice != 1) throw new ArgumentException("Invalid locked ballot.");
            order[i] = choice; if (choice == 0) first++;
        }
        if (first != snapshot.FirstNPCs || snapshot.FirstVotes != first * blockSize + snapshot.SpecializationTransfer ||
            snapshot.SecondVotes != population - snapshot.FirstVotes || snapshot.SecondNPCs != 100 - first)
            throw new ArgumentException("Inconsistent locked totals.");
        var random = new Random(seed);
        for (int i = 99; i > 0; i--)
        { int j = random.Next(i + 1); int value = order[i]; order[i] = order[j]; order[j] = value; }
        int adjustment = snapshot.SpecializationTransfer, donors = adjustment > 0 ? 100 - first : first, seen = 0;
        for (int i = 0; i < 100; i++)
        {
            int votes = order[i] == 0 ? blockSize : 0;
            if (adjustment != 0 && order[i] == (adjustment > 0 ? 1 : 0))
            {
                int moved = (int)((long)Math.Abs(adjustment) * (seen + 1) / donors - (long)Math.Abs(adjustment) * seen / donors);
                votes += Math.Sign(adjustment) * moved; seen++;
            }
            firstInBlock[i] = votes; firstPrefix[i + 1] = firstPrefix[i] + votes;
        }
        if (firstPrefix[100] != snapshot.FirstVotes) throw new ArgumentException("Locked transfer mismatch.");
    }
    public int FinalFirstVotes => firstPrefix[100];
    public int ApplyMidCountShift(int now, int start, int duration, int beneficiarySeat, int targetSharePercent, out int newFinalFirstVotes)
    {
        if (beneficiarySeat != 0 && beneficiarySeat != 1) throw new ArgumentOutOfRangeException(nameof(beneficiarySeat));
        int safeDuration = Math.Max(1, duration);
        int elapsed = Math.Max(0, Math.Min(safeDuration, unchecked(now - start)));
        int counted = (int)((long)population * elapsed / safeDuration);
        int lockedBlocks = Math.Clamp((counted + blockSize - 1) / blockSize, 0, 100);
        int targetVotes = Math.Max(0, (int)Math.Round(population * (targetSharePercent / 100.0)));
        int availableRemainingOpponentVotes = 0;
        for (int i = lockedBlocks; i < 100; i++)
            availableRemainingOpponentVotes += beneficiarySeat == 0 ? (blockSize - firstInBlock[i]) : firstInBlock[i];
        int actualShift = Math.Min(targetVotes, availableRemainingOpponentVotes);
        if (actualShift > 0 && availableRemainingOpponentVotes > 0)
        {
            int seenOpponent = 0;
            long prevCum = 0;
            for (int i = lockedBlocks; i < 100; i++)
            {
                int oppInBlock = beneficiarySeat == 0 ? (blockSize - firstInBlock[i]) : firstInBlock[i];
                if (oppInBlock <= 0) continue;
                seenOpponent += oppInBlock;
                long nextCum = (long)actualShift * seenOpponent / availableRemainingOpponentVotes;
                int delta = Math.Clamp((int)(nextCum - prevCum), 0, oppInBlock);
                prevCum = nextCum;
                firstInBlock[i] += beneficiarySeat == 0 ? delta : -delta;
            }
            for (int k = 0; k < 100; k++)
                firstPrefix[k + 1] = firstPrefix[k] + firstInBlock[k];
        }
        newFinalFirstVotes = firstPrefix[100];
        return actualShift;
    }
    public ElectionReportedVotes AtTick(int now, int start, int duration)
    {
        if (duration <= 0) throw new ArgumentOutOfRangeException(nameof(duration));
        int elapsed = Math.Max(0, Math.Min(duration, unchecked(now - start)));
        int counted = (int)((long)population * elapsed / duration);
        int blocks = counted / blockSize, remainder = counted % blockSize;
        int first = firstPrefix[blocks] + (blocks < 100 ? (int)((long)remainder * firstInBlock[blocks] / blockSize) : 0);
        return new ElectionReportedVotes { Counted = counted, First = first, Second = counted - first };
    }
}

// ONLY already reported ballots. No total for an uncounted candidate or future city.
public struct ElectionReportedVotes : Fusion.INetworkStruct
{
    public int Counted, First, Second;
}
