using System;

// Deliberately accepts only completed PUBLIC counts, own balance and own used-action mask.
// No snapshot, NPC, opponent ledger, actual sampled effect or model dependencies.
public readonly struct SecretaryOpportunity
{
    public readonly int Action, MinBasisPoints, MaxBasisPoints, RequiredVotes, VisibleGap;
    public readonly bool DefendingLead;
    public SecretaryOpportunity(int action, int min, int max, int required, int gap, bool leading)
    { Action=action;MinBasisPoints=min;MaxBasisPoints=max;RequiredVotes=required;VisibleGap=gap;DefendingLead=leading; }
    public static bool TryChoose(int population, ElectionReportedVotes reported, int seat, int balance, int usedMask, out SecretaryOpportunity offer)
    {
        offer=default;
        if(population<=0||population>1000000||reported.Counted!=population||reported.First<0||reported.Second<0||
            (long)reported.First+reported.Second!=population||seat<0||seat>1||balance<0||balance>15000||usedMask<0||usedMask>31)return false;
        int own=seat==0?reported.First:reported.Second, other=population-own;
        int gap=Math.Abs(other-own), required=gap/2+1;
        int usedMin=0,usedMax=0;
        for(int i=0;i<PhoneSpendingLedger.ActionCount;i++)if((usedMask&(1<<i))!=0)
        { var used=PhoneSpendingLedger.Action(i);usedMin+=used.MinBasisPoints;usedMax+=used.MaxBasisPoints; }
        int bestCost=int.MaxValue;
        for(int i=0;i<PhoneSpendingLedger.ActionCount;i++)
        {
            var a=PhoneSpendingLedger.Action(i);
            if((usedMask&(1<<i))!=0||a.Cost>balance||a.Cost>=bestCost)continue;
            int min=Math.Min(a.MinBasisPoints,Math.Max(0,PhoneSpendingLedger.AdvantageCapBasisPoints-usedMax));
            int max=Math.Min(a.MaxBasisPoints,Math.Max(0,PhoneSpendingLedger.AdvantageCapBasisPoints-usedMin));
            int possible=(int)Math.Min(other,PhoneSpendingLedger.RoundedTransfer(population,max));
            // For a narrow lead, offer the same conservative gap-sized reinforcement;
            // never infer an opponent purchase, winning probability or certain outcome.
            if(max<=0||possible<required)continue;
            offer=new SecretaryOpportunity(i,min,max,required,gap,own>other);bestCost=a.Cost;
        }
        return bestCost!=int.MaxValue;
    }
}
