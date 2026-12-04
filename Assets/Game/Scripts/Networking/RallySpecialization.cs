using System;

// Pure deterministic arithmetic. Called only by the Host when locking a city.
// No NPC mutation, networking, inference, finance or phone-spending calculation.
public static class RallySpecialization
{
    public const double MaximumPercentagePoints = 3;

    public static double BonusPercentagePoints(double[] scores, int[] cityPercent)
    {
        if (scores == null || cityPercent == null || scores.Length != 6 || cityPercent.Length != 6)
            throw new ArgumentException("Six axes required.");
        double sum = 0, squares = 0, peak = 0; int cityTotal = 0;
        for (int i = 0; i < 6; i++)
        {
            double x = scores[i];
            if (double.IsNaN(x) || double.IsInfinity(x) || x < 0 || x > 100 || cityPercent[i] < 0 || cityPercent[i] > 100)
                throw new ArgumentException("Invalid public profile.");
            sum += x; squares += x * x; peak = Math.Max(peak, x); cityTotal += cityPercent[i];
        }
        if (cityTotal != 100) throw new ArgumentException("City distribution must sum to 100.");
        if (sum == 0) return 0;
        // N_eff = 1 / sum((x_i/sum(x))^2); smooth concentration in [0,1].
        double effectiveCount = sum * sum / squares;
        double concentration = Math.Max(0, Math.Min(1, (6 - effectiveCount) / 5));
        double strength = peak / 100, alignment = 0;
        for (int i = 0; i < 6; i++) alignment += cityPercent[i] / 100.0 * (scores[i] / peak);
        // Squared absolute strength defeats tiny-score concentration; squared
        // city overlap suppresses poorly matched specialists. Broad stays viable.
        return Math.Min(MaximumPercentagePoints,
            MaximumPercentagePoints * concentration * strength * strength * alignment * alignment);
    }

    public static int TransferVotes(int population, int originalFirstVotes, double firstBonus, double secondBonus)
    {
        if (population <= 0 || originalFirstVotes < 0 || originalFirstVotes > population ||
            double.IsNaN(firstBonus) || double.IsNaN(secondBonus) || firstBonus < 0 || secondBonus < 0 ||
            firstBonus > MaximumPercentagePoints || secondBonus > MaximumPercentagePoints)
            throw new ArgumentException("Invalid vote transfer.");
        int cap = (int)Math.Floor(population * MaximumPercentagePoints / 100);
        int requested = (int)Math.Round(population * (firstBonus - secondBonus) / 100, MidpointRounding.AwayFromZero);
        return Math.Max(-Math.Min(cap, originalFirstVotes), Math.Min(Math.Min(cap, population - originalFirstVotes), requested));
    }
}
