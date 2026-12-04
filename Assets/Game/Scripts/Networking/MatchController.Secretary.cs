using System;
using System.Linq;
using Fusion;

public enum SecretaryCallStatus { None, Offered, Purchased, Rejected, Expired, Unavailable, InsufficientFunds, AlreadyPurchased }
public sealed class SecretaryCallView
{
    public string Id;
    public int City, StartTick, ExpiresTick, Action, MinBasisPoints, MaxBasisPoints, RequiredVotes, VisibleGap;
    public bool DefendingLead;
}

public sealed partial class MatchController
{
    // Host-only offers and once-per-player/city history. Never Networked or passed to MCP/LLM.
    readonly SecretaryCallView[] secretaryOffers=new SecretaryCallView[2];
    readonly int[] secretaryCalledCities=new int[2];
    public SecretaryCallView OwnSecretaryCall { get; private set; }
    public SecretaryCallStatus OwnSecretaryStatus { get; private set; }
    public bool SecretaryDecisionPending { get; private set; }
    string secretaryTerminalId;
    public bool OwnSecretaryCallOpen => IsUsable && PhoneWindowOpen && OwnSecretaryCall!=null &&
        OwnSecretaryStatus==SecretaryCallStatus.Offered && OwnSecretaryCall.City==ElectionCityIndex &&
        OwnSecretaryCall.StartTick==PhoneStartTick && unchecked(Runner.Tick.Raw-OwnSecretaryCall.ExpiresTick)<0;

    private void OfferSecretaryCalls()
    {
        if(!HasStateAuthority||!PhoneWindowOpen||phoneLedger==null||!CitiesGenerated)return;
        for(int seat=0;seat<2;seat++)
        {
            if((secretaryCalledCities[seat]&(1<<ElectionCityIndex))!=0)continue;
            var owner=seat==0?PlayerOne:PlayerTwo;
            if(!Runner.ActivePlayers.Contains(owner)||!SecretaryOpportunity.TryChoose(Cities[ElectionCityIndex].Voters,ReportedVotes,
                seat,phoneLedger.Balance(seat),phoneLedger.Mask(seat),out var choice))continue;
            secretaryCalledCities[seat]|=1<<ElectionCityIndex;
            var offer=new SecretaryCallView{Id=Guid.NewGuid().ToString("N"),City=ElectionCityIndex,StartTick=PhoneStartTick,
                ExpiresTick=PhaseTimer.TargetTick.Value,Action=choice.Action,MinBasisPoints=choice.MinBasisPoints,
                MaxBasisPoints=choice.MaxBasisPoints,RequiredVotes=choice.RequiredVotes,VisibleGap=choice.VisibleGap,DefendingLead=choice.DefendingLead};
            secretaryOffers[seat]=offer;
            if(owner==Runner.LocalPlayer)ReceiveSecretaryOffer(TranscriptSession.ToString(),offer);
            else RPC_SecretaryOffer(owner,TranscriptSession.ToString(),offer.Id,offer.City,offer.StartTick,offer.ExpiresTick,
                offer.Action,offer.MinBasisPoints,offer.MaxBasisPoints,offer.RequiredVotes,offer.VisibleGap,offer.DefendingLead);
        }
    }
    [Rpc(RpcSources.StateAuthority,RpcTargets.All)]
    private void RPC_SecretaryOffer([RpcTarget]PlayerRef target,string session,string id,int city,int start,int expires,
        int action,int min,int max,int required,int gap,NetworkBool leading)
    {
        if(target!=Runner.LocalPlayer)return;
        ReceiveSecretaryOffer(session,new SecretaryCallView{Id=id,City=city,StartTick=start,ExpiresTick=expires,Action=action,
            MinBasisPoints=min,MaxBasisPoints=max,RequiredVotes=required,VisibleGap=gap,DefendingLead=leading});
    }
    private void ReceiveSecretaryOffer(string session,SecretaryCallView offer)
    {
        if(!IsUsable||session!=TranscriptSession.ToString()||!PhoneWindowOpen||offer.City!=ElectionCityIndex||offer.StartTick!=PhoneStartTick||
            offer.Id==secretaryTerminalId||OwnSecretaryCall?.Id==offer.Id||offer.Id==null||offer.Id.Length!=32||offer.Action<0||offer.Action>=5||
            offer.MinBasisPoints<0||offer.MaxBasisPoints>500||offer.MinBasisPoints>offer.MaxBasisPoints||offer.RequiredVotes<1||offer.VisibleGap<0||
            unchecked(Runner.Tick.Raw-offer.ExpiresTick)>=0)return;
        OwnSecretaryCall=offer;OwnSecretaryStatus=SecretaryCallStatus.Offered;SecretaryDecisionPending=false;
    }
    public void DecideSecretaryCall(bool approve)
    {
        if(!OwnSecretaryCallOpen||SecretaryDecisionPending)return;
        SecretaryDecisionPending=true;
        var o=OwnSecretaryCall;
        RPC_DecideSecretaryCall(TranscriptSession.ToString(),o.City,o.StartTick,o.Id,approve);
    }
    [Rpc(RpcSources.All,RpcTargets.StateAuthority,HostMode=RpcHostMode.SourceIsHostPlayer)]
    private void RPC_DecideSecretaryCall(string session,int city,int start,string id,NetworkBool approve,RpcInfo info=default)
    { DecideSecretaryOnHost(info.Source,session,city,start,id,approve); }
    private void DecideSecretaryOnHost(PlayerRef owner,string session,int city,int start,string id,bool approve)
    {
        if(!IsUsable||!HasStateAuthority||session!=TranscriptSession.ToString()||
            (owner!=PlayerOne&&owner!=PlayerTwo)||!Runner.ActivePlayers.Contains(owner))return;
        int seat=owner==PlayerOne?0:1;var o=secretaryOffers[seat];
        if(o==null||o.Id!=id||o.City!=city||o.StartTick!=start)return;
        // Consume before validation/commit. No UI/model-provided option is ever trusted.
        secretaryOffers[seat]=null;
        var status=SecretaryCallStatus.Expired;
        if(ValidPhoneRequest(owner,session,city,start)&&unchecked(Runner.Tick.Raw-o.ExpiresTick)<0)
        {
            if(!approve)status=SecretaryCallStatus.Rejected;
            else
            {
                // Recheck own eligibility after any racing manual purchase. No sampled effect or opponent state.
                bool stillUseful=SecretaryOpportunity.TryChoose(Cities[city].Voters,ReportedVotes,seat,
                    phoneLedger.Balance(seat),phoneLedger.Mask(seat),out var current)&&current.Action==o.Action;
                var result=(phoneLedger.Mask(seat)&(1<<o.Action))!=0?PhonePurchaseStatus.AlreadyPurchased:
                    phoneLedger.Balance(seat)<PhoneSpendingLedger.Action(o.Action).Cost?PhonePurchaseStatus.InsufficientFunds:
                    !stillUseful?PhonePurchaseStatus.Unavailable:CommitPhonePurchase(owner,o.Action);
                status=result==PhonePurchaseStatus.Purchased?SecretaryCallStatus.Purchased:
                    result==PhonePurchaseStatus.InsufficientFunds?SecretaryCallStatus.InsufficientFunds:
                    result==PhonePurchaseStatus.AlreadyPurchased?SecretaryCallStatus.AlreadyPurchased:SecretaryCallStatus.Unavailable;
            }
        }
        if(owner==Runner.LocalPlayer)ReceiveSecretaryDecision(session,id,(int)status);
        else RPC_SecretaryDecision(owner,session,id,(int)status);
    }
    [Rpc(RpcSources.StateAuthority,RpcTargets.All)]
    private void RPC_SecretaryDecision([RpcTarget]PlayerRef target,string session,string id,int status)
    { if(target==Runner.LocalPlayer)ReceiveSecretaryDecision(session,id,status); }
    private void ReceiveSecretaryDecision(string session,string id,int status)
    {
        if(!IsUsable||session!=TranscriptSession.ToString()||OwnSecretaryCall?.Id!=id||
            status<(int)SecretaryCallStatus.Purchased||status>(int)SecretaryCallStatus.AlreadyPurchased)return;
        secretaryTerminalId=id;OwnSecretaryStatus=(SecretaryCallStatus)status;SecretaryDecisionPending=false;
    }
    private void TickSecretaryCalls()
    {
        if(!IsUsable)return;
        if(OwnSecretaryCall!=null&&!OwnSecretaryCallOpen&&OwnSecretaryStatus==SecretaryCallStatus.Offered)
        { secretaryTerminalId=OwnSecretaryCall.Id;OwnSecretaryStatus=SecretaryCallStatus.Expired;SecretaryDecisionPending=false; }
        if(HasStateAuthority)for(int i=0;i<2;i++)
        {
            var o=secretaryOffers[i];
            if(o!=null&&(!PhoneWindowOpen||o.City!=ElectionCityIndex||o.StartTick!=PhoneStartTick||
                unchecked(Runner.Tick.Raw-o.ExpiresTick)>=0||!Runner.ActivePlayers.Contains(i==0?PlayerOne:PlayerTwo)))secretaryOffers[i]=null;
        }
    }
}
