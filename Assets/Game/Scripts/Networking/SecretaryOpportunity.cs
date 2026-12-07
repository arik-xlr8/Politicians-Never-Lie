using System;
public enum SecretaryAdviceKind { Purchase, NoFunds, Exhausted, CapReached }
// Only completed PUBLIC counts, own balance/mask and published rules. Never sampled effects or opponent finance.
public readonly struct SecretaryOpportunity
{
    public readonly int Action,MinBasisPoints,MaxBasisPoints,RequiredVotes,VisibleGap;
    public readonly bool DefendingLead;
    public readonly SecretaryAdviceKind Kind;
    public SecretaryOpportunity(int action,int min,int max,int required,int gap,SecretaryAdviceKind kind=SecretaryAdviceKind.Purchase)
    {Action=action;MinBasisPoints=min;MaxBasisPoints=max;RequiredVotes=required;VisibleGap=gap;Kind=kind;DefendingLead=false;}
    public static bool TryChoose(int population,ElectionReportedVotes reported,int seat,int balance,int usedMask,out SecretaryOpportunity offer)
    {
        offer=default;
        if(population<=0||population>1000000||reported.Counted!=population||reported.First<0||reported.Second<0||
            (long)reported.First+reported.Second!=population||seat<0||seat>1||balance<0||balance>15000||usedMask<0||usedMask>31)return false;
        int own=seat==0?reported.First:reported.Second,other=population-own;
        if(own>=other)return false; // Exact tie: no invented trailing seat; manual spending stays available.
        int gap=other-own,required=gap/2+1,usedMin=0,usedMax=0;
        for(int i=0;i<5;i++)if((usedMask&(1<<i))!=0){var a=PhoneSpendingLedger.Action(i);usedMin+=a.MinBasisPoints;usedMax+=a.MaxBasisPoints;}
        int selected=-1,bestCost=int.MaxValue,bestMax=-1;bool closing=false,affordable=false;
        for(int i=0;i<5;i++)
        {
            var a=PhoneSpendingLedger.Action(i);if((usedMask&(1<<i))!=0||a.Cost>balance)continue;affordable=true;
            int max=Math.Min(a.MaxBasisPoints,Math.Max(0,PhoneSpendingLedger.AdvantageCapBasisPoints-usedMin));if(max<=0)continue;
            bool canClose=Math.Min(other,PhoneSpendingLedger.RoundedTransfer(population,max))>=required;
            if(selected<0||(canClose&&!closing)||(canClose==closing&&(canClose?a.Cost<bestCost:max>bestMax||max==bestMax&&a.Cost<bestCost)))
            {selected=i;bestCost=a.Cost;bestMax=max;closing=canClose;}
        }
        if(selected<0){offer=new SecretaryOpportunity(-1,0,0,required,gap,usedMask==31?SecretaryAdviceKind.Exhausted:affordable?SecretaryAdviceKind.CapReached:SecretaryAdviceKind.NoFunds);return true;}
        var picked=PhoneSpendingLedger.Action(selected);
        offer=new SecretaryOpportunity(selected,Math.Min(picked.MinBasisPoints,Math.Max(0,PhoneSpendingLedger.AdvantageCapBasisPoints-usedMax)),bestMax,required,gap);return true;
    }
    public string RuleText=>Kind==SecretaryAdviceKind.NoFunds?"Başkanım, gerideyiz. Bakiyemize uygun yasal bir seçenek yok; harcama yapmadan devam edebiliriz.":
        Kind==SecretaryAdviceKind.Exhausted?"Başkanım, gerideyiz. Bu şehirdeki tüm seçenekler kullanıldı; yeni satın alma yapılamaz.":
        Kind==SecretaryAdviceKind.CapReached?"Başkanım, gerideyiz. Şehir için etki sınırına ulaşıldı; ek etki vaat edemeyiz.":
        "Başkanım, gerideyiz. Bu yasal seçenek desteğimizi artırabilir. Fark büyükse kapatmaya yetmeyebilir; zafer garanti değildir.";
}
