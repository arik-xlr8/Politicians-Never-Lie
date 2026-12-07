using System;
using System.Collections.Generic;
using UnityEngine;

// Plain HOST-ONLY data. Never attach/serialize this class to a network object.
public sealed class RallyAudienceState
{
    public const int Count = 100, CounterRecipientLimit = 10;
    public const float CounterRadius = 6f;
    private readonly int[,] profiles = new int[Count, 6];
    private readonly double[,] stage = new double[2, Count], counter = new double[2, Count];
    private readonly int[,] exposures = new int[2, Count];
    private readonly bool[,] counterRecipients = new bool[2, Count];
    private readonly int[] recipients = new int[2], ties = new int[Count];
    private readonly RallyPoliticalProgress progress;
    private double[,] overall => progress.Overall;
    private bool[] established => progress.Established;
    private int[] balances => progress.Balances;
    private readonly int cityIndex;
    private readonly HashSet<string> applied = new HashSet<string>();
    private readonly HashSet<int> paidSpeeches = new HashSet<int>();
    private readonly byte[] visuals = new byte[Count];
    public readonly MatchCityData City;
    public RallyCityVoteSnapshot LockedVotes { get; private set; }

    // A turn's segments may drive public reactions, but cannot spend permanent
    // counter budget or change support until both players' finals are accepted.
    public RallyAudienceState PreviewTurn()
    {
        if (LockedVotes != null) throw new InvalidOperationException("A locked city cannot begin a turn.");
        return new RallyAudienceState(this);
    }
    private RallyAudienceState(RallyAudienceState source)
    {
        City = source.City; cityIndex = source.cityIndex; progress = source.progress;
        Array.Copy(source.profiles, profiles, profiles.Length);
        Array.Copy(source.stage, stage, stage.Length); Array.Copy(source.counter, counter, counter.Length);
        Array.Copy(source.exposures, exposures, exposures.Length);
        Array.Copy(source.counterRecipients, counterRecipients, counterRecipients.Length);
        Array.Copy(source.recipients, recipients, recipients.Length); Array.Copy(source.ties, ties, ties.Length);
        Array.Copy(source.visuals, visuals, visuals.Length);
        applied.UnionWith(source.applied); paidSpeeches.UnionWith(source.paidSpeeches);
        // Shared campaign progress is touched only by CompleteStage at commit.
    }

    public RallyAudienceState(MatchCityData city, int seed, RallyPoliticalProgress progress = null, int cityIndex = 0)
    {
        if (city.TotalPercent != 100 || city.Voters != MatchCityGenerator.Population(city.CityId)) throw new ArgumentException("Invalid city.");
        if (cityIndex < 0 || cityIndex >= MatchCityGenerator.CityCount) throw new ArgumentOutOfRangeException(nameof(cityIndex));
        this.progress = progress ?? new RallyPoliticalProgress();
        this.cityIndex = cityIndex;
        City = city;
        int[] distribution = { city.Communism, city.Capitalism, city.Liberalism, city.Socialism, city.Democrat, city.Fascist };
        var random = new System.Random(seed);
        var order = new int[Count]; for (int i = 0; i < Count; i++) order[i] = i;
        for (int i = Count - 1; i > 0; i--) { int j = random.Next(i + 1); int swap = order[i]; order[i] = order[j]; order[j] = swap; }
        int slot = 0;
        for (int axis = 0; axis < 6; axis++)
        {
            if (distribution[axis] < 0) throw new ArgumentException("Negative city distribution.");
            for (int n = 0; n < distribution[axis]; n++) profiles[order[slot++], axis] = 100;
        }
        // Pairwise equal transfers preserve every column sum exactly. Primary
        // ideology remains >=75; minority opinions vary without leaking the seed.
        for (int n = 0; n < 500; n++)
        {
            int a = random.Next(Count), b = random.Next(Count), x = Dominant(a), y = Dominant(b);
            if (a == b || x == y) continue;
            int amount = Math.Min(random.Next(1, 9), Math.Min(profiles[a, x] - 75, profiles[b, y] - 75));
            if (amount <= 0) continue;
            profiles[a, x] -= amount; profiles[a, y] += amount;
            profiles[b, y] -= amount; profiles[b, x] += amount;
        }
        for (int i = 0; i < Count; i++) { ties[i] = random.Next(2); stage[0, i] = stage[1, i] = 50; }
    }

    public static Vector3 Position(int npc) => new Vector3(-9.9f + npc % 10 * 2.2f, 0, -10.5f + npc / 10 * 1.4f);
    public int Profile(int npc, int axis) => profiles[npc, axis];
    public int Dominant(int npc) { int axis = 0; for (int i = 1; i < 6; i++) if (profiles[npc, i] > profiles[npc, axis]) axis = i; return axis; }
    public byte Visual(int npc) => visuals[npc];
    public bool HasOverall(int player) => established[player];
    public double Overall(int player, int axis) => overall[player, axis];
    public int Balance(int player) => balances[player];
    public int ValidSpeechCount(int player) => progress.ValidSpeechCounts[player];
    public int Recipients(int player) => recipients[player];
    public double CounterStrength(int player, int npc) => counter[player, npc];
    public double Support(int player, int npc) => Math.Min(100, stage[player, npc] + counter[player, npc]);
    public static byte Reaction(double score) => score < 40 ? (byte)1 : score < 60 ? (byte)0 : (byte)2;
    private double Affinity(int npc, int[] scores) { double total = 0; for (int a = 0; a < 6; a++) total += profiles[npc, a] * scores[a]; return total / 100; }
    private double OverallAffinity(int npc, int player, double fallback)
    { if (!established[player]) return fallback; double total = 0; for (int a = 0; a < 6; a++) total += profiles[npc, a] * overall[player, a]; return total / 100; }
    private static void Validate(int player, RallyAIResult result)
    {
        if (player < 0 || player > 1 || result == null || result.Quality < 0 || result.Quality > 100 || result.Ideologies.Length != 6) throw new ArgumentException("Invalid assessment.");
        foreach (int score in result.Ideologies) if (score < 0 || score > 100) throw new ArgumentException("Invalid ideology.");
    }

    public bool ApplySegment(string key, int player, bool isCounter, RallyAIResult result, Vector3? endpoint)
    {
        Validate(player, result);
        if (LockedVotes != null || !applied.Add(key)) return false;
        if (!isCounter)
        {
            for (int i = 0; i < Count; i++)
            {
                double affinity = Affinity(i, result.Ideologies);
                visuals[i] = Reaction(.5 * affinity + .5 * result.Quality);
                stage[player, i] = .5 * result.Quality + .25 * affinity + .25 * OverallAffinity(i, player, affinity);
            }
            return true;
        }
        if (!endpoint.HasValue) return true; // Missing authoritative position grants no influence.
        for (int i = 0; i < Count; i++)
        {
            if ((Position(i) - endpoint.Value).sqrMagnitude > CounterRadius * CounterRadius) continue;
            double response = .5 * Affinity(i, result.Ideologies) + .5 * result.Quality;
            visuals[i] = (byte)(Reaction(response) | 4); // Public animation only, never allegiance.
            int exposure = exposures[player, i]++;
            if (response <= 50) continue;
            // At most ten distinct voters can EVER receive a player's positive
            // counter effect in this city. Thus removing that player's entire
            // effect can change at most ten binary votes, even at threshold ties.
            // Capping an aggregate numeric bonus alone cannot guarantee that.
            if (!counterRecipients[player, i])
            {
                if (recipients[player] >= CounterRecipientLimit) continue;
                recipients[player]++;
                counterRecipients[player, i] = true;
            }
            counter[player, i] += (response - 50) / 5 * Math.Pow(.5, exposure);
        }
        return true;
    }

    // Only the completed real STAGE final calls this; segments and counter finals
    // cannot initialize Overall or pay money. Empty finalized speeches earn zero.
    public RallyDonationReceipt CompleteStage(int speech, int player, RallyAIResult result)
    {
        if (LockedVotes != null || paidSpeeches.Contains(speech) || progress.Paid.Contains(City.CityId + "/" + speech)) return null;
        if (player < 0 || player > 1 || speech < 0 || speech >= MatchController.SpeechesPerCity) throw new ArgumentException("Invalid speech.");
        if (result != null) Validate(player, result);
        paidSpeeches.Add(speech);
        progress.Paid.Add(City.CityId + "/" + speech);
        int award = 0;
        if (result != null)
        {
            int validCount = ++progress.ValidSpeechCounts[player];
            for (int axis = 0; axis < 6; axis++)
            {
                progress.ScoreTotals[player, axis] += result.Ideologies[axis];
                overall[player, axis] = progress.ScoreTotals[player, axis] / (double)validCount;
            }
            established[player] = true;
            double approval = 0;
            for (int i = 0; i < Count; i++)
            {
                double affinity = Affinity(i, result.Ideologies);
                stage[player, i] = .5 * result.Quality + .25 * affinity + .25 * OverallAffinity(i, player, affinity);
                approval += Support(player, i);
            }
            // Approval is mean personal support strength, NOT the secret binary
            // vote share. Donation + known quality must not reveal a vote count.
            award = Math.Max(0, Math.Min(1000, (int)Math.Round(5 * (result.Quality + approval / Count), MidpointRounding.AwayFromZero)));
            balances[player] += award;
        }
        var receipt = new RallyDonationReceipt { City = cityIndex, Speech = speech, Quality = result?.Quality ?? -1, Earned = award, Balance = balances[player] };
        progress.History[player].Add(receipt);
        return receipt;
    }

    public int Choice(int npc, int omitCounterPlayer = -1)
    {
        double a = Math.Min(100, stage[0, npc] + (omitCounterPlayer == 0 ? 0 : counter[0, npc]));
        double b = Math.Min(100, stage[1, npc] + (omitCounterPlayer == 1 ? 0 : counter[1, npc]));
        return Math.Abs(a - b) < 0.000001 ? ties[npc] : a > b ? 0 : 1;
    }
    public RallyCityVoteSnapshot Lock()
    {
        if (LockedVotes != null) return LockedVotes;
        var choices = new int[Count]; int first = 0;
        for (int i = 0; i < Count; i++) { choices[i] = Choice(i); if (choices[i] == 0) first++; }
        int[] distribution = { City.Communism, City.Capitalism, City.Liberalism, City.Socialism, City.Democrat, City.Fascist };
        var bonuses = new double[2];
        for (int player = 0; player < 2; player++)
        {
            if (!established[player]) continue;
            var scores = new double[6];
            for (int axis = 0; axis < 6; axis++) scores[axis] = overall[player, axis];
            bonuses[player] = RallySpecialization.BonusPercentagePoints(scores, distribution);
        }
        int transfer = RallySpecialization.TransferVotes(City.Voters, (int)((long)City.Voters * first / 100), bonuses[0], bonuses[1]);
        LockedVotes = new RallyCityVoteSnapshot(City.CityId, City.Voters, first, choices, transfer);
        return LockedVotes;
    }
}

public sealed class RallyCityVoteSnapshot
{
    public readonly int CityId, Population, FirstNPCs, SecondNPCs, FirstVotes, SecondVotes, SpecializationTransfer;
    private readonly int[] allegiance;
    public bool IsAggregateOnly => allegiance == null;
    public int Allegiance(int npc) => allegiance != null ? allegiance[npc] : throw new InvalidOperationException("Skipped city has no NPC ballot history.");
    private RallyCityVoteSnapshot(int city, int population, int firstVotes, int specializationTransfer)
    {
        if(population<=0||firstVotes<0||firstVotes>population||Math.Abs((long)specializationTransfer)>population*RallySpecialization.MaximumPercentagePoints/100)
            throw new ArgumentException("Invalid aggregate ballots.");
        CityId=city;Population=population;FirstVotes=firstVotes;SecondVotes=population-firstVotes;
        FirstNPCs=SecondNPCs=-1;SpecializationTransfer=specializationTransfer;allegiance=null;
    }
    public static RallyCityVoteSnapshot FromSkippedCity(int city,int population,int firstVotes,int specializationTransfer) =>
        new RallyCityVoteSnapshot(city,population,firstVotes,specializationTransfer);
    public RallyCityVoteSnapshot(int city, int population, int first, int[] choices, int specializationTransfer = 0)
    {
        int original = (int)((long)population * first / 100);
        int cap = (int)Math.Floor(population * RallySpecialization.MaximumPercentagePoints / 100);
        if (population <= 0 || first < 0 || first > 100 || choices == null || choices.Length != 100 ||
            Math.Abs((long)specializationTransfer) > cap || original + specializationTransfer < 0 || original + specializationTransfer > population)
            throw new ArgumentException("Invalid locked vote transfer.");
        CityId = city; Population = population; FirstNPCs = first; SecondNPCs = 100 - first;
        SpecializationTransfer = specializationTransfer;
        FirstVotes = original + specializationTransfer; SecondVotes = population - FirstVotes; allegiance = (int[])choices.Clone();
    }
}

[Serializable]
public sealed class RallyDonationReceipt
{
    public int City, Speech, Quality, Earned, Balance;
}

// Ordinary host memory, shared by successive city audiences. Never replicated.
// Political arithmetic remains in RallyAudienceState; only its lifetime changes.
public sealed class RallyPoliticalProgress
{
    internal readonly double[,] Overall = new double[2, 6];
    internal readonly bool[] Established = new bool[2];
    internal readonly int[,] ScoreTotals = new int[2, 6];
    internal readonly int[] ValidSpeechCounts = new int[2];
    internal readonly int[] Balances = new int[2];
    internal readonly HashSet<string> Paid = new HashSet<string>();
    internal readonly List<RallyDonationReceipt>[] History = { new List<RallyDonationReceipt>(), new List<RallyDonationReceipt>() };
}
