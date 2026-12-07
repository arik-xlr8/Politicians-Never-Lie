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
        if(snapshot.IsAggregateOnly)
        {
            if(snapshot.FirstVotes<0||snapshot.SecondVotes<0||snapshot.FirstVotes+snapshot.SecondVotes!=population)
                throw new ArgumentException("Invalid aggregate totals.");
            // Counting batches, not fictitious NPC records. Every ballot is conserved.
            int remaining=snapshot.FirstVotes;
            for(int i=0;i<100;i++){firstInBlock[i]=Math.Min(blockSize,remaining);remaining-=firstInBlock[i];}
            var aggregateRandom=new Random(seed);
            for(int i=99;i>0;i--){int j=aggregateRandom.Next(i+1);int temp=firstInBlock[i];firstInBlock[i]=firstInBlock[j];firstInBlock[j]=temp;}
            for(int i=0;i<100;i++)firstPrefix[i+1]=firstPrefix[i]+firstInBlock[i];
            return;
        }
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
