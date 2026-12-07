using System;

public readonly struct PhoneAction
{
    public readonly string Title;
    public readonly int Cost, MinBasisPoints, MaxBasisPoints;
    public PhoneAction(string title, int cost, int min, int max)
    { Title = title; Cost = cost; MinBasisPoints = min; MaxBasisPoints = max; }
}

public enum PhonePurchaseStatus { Ready, Purchased, AlreadyPurchased, InsufficientFunds, Unavailable, Locked }

// Plain Host memory only. No Networked fields, serialization or public exact effects.
public sealed class PhoneSpendingLedger
{
    public const int ActionCount = 5, AdvantageCapBasisPoints = 2000;
    private readonly int[] balances, masks = new int[2], effect = new int[2];
    private readonly int[,] samples = new int[2, ActionCount];
    private readonly RallyCityVoteSnapshot original;
    private readonly int startTick, durationTicks;
    private AdjustedCityResult adjusted;
    public bool IsLocked => adjusted != null;
    public int Mask(int player) => masks[player];
    public int Balance(int player) => balances[player];
    public static PhoneAction Action(int id)
    {
        switch (id)
        {
            case 0: return new PhoneAction("Herkese çiğ köfte ısmarla", 150, 100, 400);
            case 1: return new PhoneAction("Seçmenlere bedava çay dağıt", 250, 300, 700);
            case 2: return new PhoneAction("Halka 30 TL Akbil dağıt", 400, 500, 1000);
            case 3: return new PhoneAction("Ücretsiz otobüs seferi başlat", 600, 800, 1500);
            case 4: return new PhoneAction("Ülkede petrol bulduk de, medyaya yay", 1000, 1200, 2000);
            default: throw new ArgumentOutOfRangeException(nameof(id));
        }
    }
    public PhoneSpendingLedger(RallyCityVoteSnapshot original, int[] campaignBalances, int seed, int startTick, int durationTicks)
    {
        if (original == null || campaignBalances == null || campaignBalances.Length != 2 || durationTicks <= 0 ||
            Array.Exists(campaignBalances, b => b < 0 || b > 15000)) throw new ArgumentException("Invalid spending state.");
        _ = new ElectionCountPlan(original, 0); // Validate the immutable pre-spending source.
        this.original = original; balances = campaignBalances; this.startTick = startTick; this.durationTicks = durationTicks;
        var random = new Random(seed);
        // Pre-sampling makes each action independent of network arrival/purchase order.
        for (int p = 0; p < 2; p++) for (int a = 0; a < ActionCount; a++)
        { var action = Action(a); samples[p, a] = random.Next(action.MinBasisPoints, action.MaxBasisPoints + 1); }
    }
    public bool Accepting(int now) => !IsLocked && unchecked(now - startTick) >= 0 && unchecked(now - startTick) < durationTicks;
    public PhonePurchaseStatus TryBuy(int player, int actionId, int now)
    {
        if (player < 0 || player > 1 || actionId < 0 || actionId >= ActionCount || !Accepting(now)) return PhonePurchaseStatus.Unavailable;
        int bit = 1 << actionId;
        if ((masks[player] & bit) != 0) return PhonePurchaseStatus.AlreadyPurchased;
        var action = Action(actionId);
        if (balances[player] < action.Cost) return PhonePurchaseStatus.InsufficientFunds;
        balances[player] -= action.Cost; masks[player] |= bit;
        effect[player] = Math.Min(AdvantageCapBasisPoints, effect[player] + samples[player, actionId]);
        return PhonePurchaseStatus.Purchased;
    }
    public AdjustedCityResult Close(int now)
    {
        if (adjusted != null) return adjusted;
        if (unchecked(now - startTick) < durationTicks) throw new InvalidOperationException("Spending deadline has not elapsed.");
        adjusted = ApplyTogether(original, effect[0], effect[1]);
        return adjusted;
    }
    // Shared exact existing transfer arithmetic; also used for public opportunity bounds.
    internal static long RoundedTransfer(int population, int basisPoints)
    {
        long numerator = (long)population * basisPoints;
        return Math.Sign(numerator) * ((Math.Abs(numerator) + 5000) / 10000);
    }
    internal static AdjustedCityResult ApplyTogether(RallyCityVoteSnapshot source, int firstBasisPoints, int secondBasisPoints)
    {
        int a = Math.Max(0, Math.Min(AdvantageCapBasisPoints, firstBasisPoints));
        int b = Math.Max(0, Math.Min(AdvantageCapBasisPoints, secondBasisPoints));
        long transfer = RoundedTransfer(source.Population, a - b);
        int first = (int)Math.Max(0, Math.Min(source.Population, source.FirstVotes + transfer));
        return new AdjustedCityResult(source.CityId, source.Population, first);
    }
}

// Retained on Host for Task 8C. Not a public result or a winner declaration.
public sealed class AdjustedCityResult
{
    public readonly int CityId, Population, FirstVotes, SecondVotes;
    public AdjustedCityResult(int city, int population, int first)
    { CityId = city; Population = population; FirstVotes = first; SecondVotes = population - first; }
}
