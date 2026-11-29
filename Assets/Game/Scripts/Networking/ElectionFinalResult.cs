using System;
using System.Linq;
using Fusion;

// Only an explicitly revealed city is copied into this public record. No spending details.
public struct ElectionFinalResult : INetworkStruct
{
    public NetworkBool Revealed;
    public int CityId, Population, BeforeFirst, FinalFirst, FinalSecond;
    public PlayerRef Winner;
    public int Method; // 1 votes, 2 runoff, 3 campaign average, 4 seeded draw
    public int FirstRunoffStatus, SecondRunoffStatus; // 0 pending, 1 valid, 2 failed, 3 timeout, 4 no transcript
    public int FirstRunoff, SecondRunoff; // score * 200; -1 means unavailable
}

public static class ElectionRunoffRules
{
    // Exact integer numerator avoids false ties from premature score rounding.
    public static int Score(RallyAIResult result, MatchCityData city)
    {
        int[] weights = { city.Communism, city.Capitalism, city.Liberalism, city.Socialism, city.Democrat, city.Fascist };
        if (result == null || result.Quality < 0 || result.Quality > 100 || result.Ideologies == null ||
            result.Ideologies.Length != 6 || result.Ideologies.Any(x => x < 0 || x > 100) || weights.Any(x => x < 0) || weights.Sum() != 100)
            throw new ArgumentException("Invalid runoff assessment.");
        return result.Quality * 100 + weights.Select((w, i) => w * result.Ideologies[i]).Sum();
    }
    public static int Choose(int? first, int? second, int[] firstHistory, int[] secondHistory, int seed, out int method)
    {
        if ((first.HasValue && (first < 0 || first > 20000)) || (second.HasValue && (second < 0 || second > 20000)))
            throw new ArgumentException("Invalid runoff score.");
        if (first.HasValue && second.HasValue && first.Value != second.Value)
        { method = 2; return first.Value > second.Value ? 0 : 1; }
        // Missing evaluation is not zero and not an automatic win. Skip an incomparable
        // pair, then follow the approved campaign-average / seeded-draw tie ladder.
        var a = (firstHistory ?? Array.Empty<int>()).Where(q => q >= 0 && q <= 100).ToArray();
        var b = (secondHistory ?? Array.Empty<int>()).Where(q => q >= 0 && q <= 100).ToArray();
        if (a.Length > 0 && b.Length > 0)
        {
            long difference = (long)a.Sum() * b.Length - (long)b.Sum() * a.Length;
            if (difference != 0) { method = 3; return difference > 0 ? 0 : 1; }
        }
        method = 4; return new Random(seed).Next(2);
    }
}
