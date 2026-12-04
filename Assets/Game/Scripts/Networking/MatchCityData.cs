using System;
using Fusion;

// Public match information only. Never add budgets, purchases or unrevealed votes here.
public struct MatchCityData : INetworkStruct
{
    public int CityId;
    public int Voters;
    public int Communism;
    public int Capitalism;
    public int Liberalism;
    public int Socialism;
    public int Democrat;
    public int Fascist;

    public int TotalPercent => Communism + Capitalism + Liberalism + Socialism + Democrat + Fascist;
}

public static class MatchCityGenerator
{
    public const int CityCount = 3;

    // Stable city IDs: retain Erzincan=3; removed IDs are not generated.
    public static int ActiveCityId(int index) => index == 0 ? 0 : index == 1 ? 1 : index == 2 ? 3 : throw new ArgumentOutOfRangeException(nameof(index));

    public static string CityName(int id)
    {
        switch (id)
        {
            case 0: return "İzmir";
            case 1: return "Konya";
            case 3: return "Erzincan";
            default: return "No city selected";
        }
    }

    public static int Population(int id)
    {
        switch (id)
        {
            case 0: return 150000;
            case 1: return 120000;
            case 3: return 75000;
            default: throw new ArgumentOutOfRangeException(nameof(id));
        }
    }

    // Called once by State Authority. All weak compositions of 100 into six
    // integer percentages are equally likely (uniform stars and bars).
    // Zeroes and extreme distributions are allowed; there is no balancing pass.
    public static MatchCityData[] Generate(Random random)
    {
        if (random == null) throw new ArgumentNullException(nameof(random));
        var cities = new MatchCityData[CityCount];
        for (int index = 0; index < CityCount; index++)
        {
            int id = ActiveCityId(index);
            var positions = new int[105];
            for (int p = 0; p < positions.Length; p++) positions[p] = p;
            for (int p = 0; p < 5; p++)
            {
                int pick = random.Next(p, positions.Length);
                int swap = positions[p];
                positions[p] = positions[pick];
                positions[pick] = swap;
            }
            Array.Sort(positions, 0, 5);
            cities[index] = new MatchCityData
            {
                CityId = id,
                Voters = Population(id),
                Communism = positions[0],
                Capitalism = positions[1] - positions[0] - 1,
                Liberalism = positions[2] - positions[1] - 1,
                Socialism = positions[3] - positions[2] - 1,
                Democrat = positions[4] - positions[3] - 1,
                Fascist = 104 - positions[4]
            };
        }
        for (int i = cities.Length - 1; i > 0; i--)
        {
            int pick = random.Next(i + 1);
            var swap = cities[i];
            cities[i] = cities[pick];
            cities[pick] = swap;
        }
        return cities;
    }
}
