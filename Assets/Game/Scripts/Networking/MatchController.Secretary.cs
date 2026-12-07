using System;
using System.Linq;
using Fusion;

public enum SecretaryCallStatus { None, Offered, Purchased, Rejected, Expired, Unavailable, InsufficientFunds, AlreadyPurchased }
public sealed class SecretaryCallView
{
    public string Id;
    public int City, StartTick, ExpiresTick, Action, MinBasisPoints, MaxBasisPoints, RequiredVotes, VisibleGap, PreparationTick;
    public string Text; public bool AiWording; public SecretaryAdviceKind Kind;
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
    public const float SecretaryPreparationSeconds=6;
    [Networked] public int SecretaryPreparationTick {get;private set;}
    private int secretaryPreparedCity=-1;
    private readonly bool[] secretaryReceiptReady=new bool[2];
    private float secretaryPrepareDeadline,secretaryNextDelivery;
    private bool secretaryWordingDone;
    private string secretaryPreparationId;
    public bool OwnSecretaryCallOpen => IsUsable && (Phase==MatchPhase.PhoneSpendingPending||PhoneWindowOpen) && OwnSecretaryCall!=null &&
        OwnSecretaryStatus==SecretaryCallStatus.Offered && OwnSecretaryCall.City==ElectionCityIndex &&
        OwnSecretaryCall.PreparationTick==SecretaryPreparationTick;
    private bool SecretaryBarrierReady=>secretaryPreparedCity==ElectionCityIndex&&secretaryWordingDone&&secretaryReceiptReady[0]&&secretaryReceiptReady[1];
    private void PrepareSecretarySpending()
    {
        if(!HasStateAuthority||Phase!=MatchPhase.PhoneSpendingPending||!CitiesGenerated)return;
        if(secretaryPreparedCity!=ElectionCityIndex)
        {
            secretaryPreparedCity=ElectionCityIndex;SecretaryPreparationTick=Runner.Tick.Raw;
            secretaryPreparationId=Guid.NewGuid().ToString("N");secretaryWordingDone=false;
            secretaryPrepareDeadline=UnityEngine.Time.realtimeSinceStartup+SecretaryPreparationSeconds;
            secretaryNextDelivery=0;
            for(int seat=0;seat<2;seat++)
            {
                secretaryOffers[seat]=null;secretaryReceiptReady[seat]=true;
                if(!SecretaryOpportunity.TryChoose(Cities[ElectionCityIndex].Voters,ReportedVotes,seat,politicalProgress.Balances[seat],0,out var choice))continue;
                secretaryReceiptReady[seat]=false;secretaryCalledCities[seat]|=1<<ElectionCityIndex;
                secretaryOffers[seat]=new SecretaryCallView{Id=secretaryPreparationId,City=ElectionCityIndex,PreparationTick=SecretaryPreparationTick,
                    Action=choice.Action,MinBasisPoints=choice.MinBasisPoints,MaxBasisPoints=choice.MaxBasisPoints,RequiredVotes=choice.RequiredVotes,
                    VisibleGap=choice.VisibleGap,Kind=choice.Kind,Text=choice.RuleText};
                var bridge=GetComponent<LiveMcpBridge>();
                if(bridge!=null)bridge.PrepareSecretary(seat==0?PlayerOne:PlayerTwo,secretaryPreparationId,ElectionCityIndex,
                    ReportedVotes,politicalProgress.Balances[seat],choice,FinishSecretaryWording);
                else secretaryWordingDone=true;
            }
            if(secretaryOffers[0]==null&&secretaryOffers[1]==null)secretaryWordingDone=true;
        }
        if(!secretaryWordingDone&&UnityEngine.Time.realtimeSinceStartup>=secretaryPrepareDeadline)
        {secretaryWordingDone=true;GetComponent<LiveMcpBridge>()?.CancelSecretary();}
        if(!secretaryWordingDone)return;
        if(UnityEngine.Time.realtimeSinceStartup>=secretaryNextDelivery)
        {secretaryNextDelivery=UnityEngine.Time.realtimeSinceStartup+.35f;for(int seat=0;seat<2;seat++)if(!secretaryReceiptReady[seat])DeliverSecretaryOffer(seat);}
        if(SecretaryBarrierReady)BeginPhoneSpending();
    }
    private void FinishSecretaryWording(string id,string text)
    {
        if(!IsUsable||!HasStateAuthority||Phase!=MatchPhase.PhoneSpendingPending||id!=secretaryPreparationId||secretaryWordingDone||
            UnityEngine.Time.realtimeSinceStartup>=secretaryPrepareDeadline)return;
        if(!string.IsNullOrWhiteSpace(text)&&text.Length<=260&&!text.Any(char.IsControl))
            foreach(var o in secretaryOffers)if(o!=null){o.Text=text;o.AiWording=true;}
        secretaryWordingDone=true;
    }
    private void DeliverSecretaryOffer(int seat)
    {
        var offer=secretaryOffers[seat];if(offer==null)return;
        var owner=seat==0?PlayerOne:PlayerTwo;
        if(owner==Runner.LocalPlayer){ReceiveSecretaryOffer(TranscriptSession.ToString(),offer);if(OwnSecretaryCall?.Id==offer.Id)secretaryReceiptReady[seat]=true;}
        else RPC_SecretaryOffer(owner,TranscriptSession.ToString(),offer.Id,offer.City,offer.PreparationTick,offer.Action,
            offer.MinBasisPoints,offer.MaxBasisPoints,offer.RequiredVotes,offer.VisibleGap,(int)offer.Kind,offer.Text,offer.AiWording);
    }
    [Rpc(RpcSources.StateAuthority,RpcTargets.All)]
    private void RPC_SecretaryOffer([RpcTarget]PlayerRef target,string session,string id,int city,int preparation,
        int action,int min,int max,int required,int gap,int kind,string text,NetworkBool ai)
    {
        if(target!=Runner.LocalPlayer)return;
        ReceiveSecretaryOffer(session,new SecretaryCallView{Id=id,City=city,PreparationTick=preparation,Action=action,
            MinBasisPoints=min,MaxBasisPoints=max,RequiredVotes=required,VisibleGap=gap,Kind=(SecretaryAdviceKind)kind,Text=text,AiWording=ai});
    }
    private void ReceiveSecretaryOffer(string session,SecretaryCallView offer)
    {
        if(!IsUsable||session!=TranscriptSession.ToString()||Phase!=MatchPhase.PhoneSpendingPending||offer.City!=ElectionCityIndex||
            offer.PreparationTick!=SecretaryPreparationTick||offer.Id==secretaryTerminalId||offer.Id==null||offer.Id.Length!=32||offer.Action< -1||offer.Action>=5||
            offer.MinBasisPoints<0||offer.MaxBasisPoints>2000||offer.MinBasisPoints>offer.MaxBasisPoints||offer.RequiredVotes<1||offer.VisibleGap<0||
            (int)offer.Kind<0||(int)offer.Kind>3||(offer.Action<0)!=(offer.Kind!=SecretaryAdviceKind.Purchase)||
            string.IsNullOrWhiteSpace(offer.Text)||offer.Text.Length>260||offer.Text.Any(char.IsControl))return;
        OwnSecretaryCall=offer;OwnSecretaryStatus=SecretaryCallStatus.Offered;SecretaryDecisionPending=false;
        if(!HasStateAuthority)RPC_SecretaryReady(session,offer.City,offer.PreparationTick,offer.Id);
    }
    [Rpc(RpcSources.All,RpcTargets.StateAuthority,HostMode=RpcHostMode.SourceIsHostPlayer)]
    private void RPC_SecretaryReady(string session,int city,int preparation,string id,RpcInfo info=default)
    {
        if(!IsUsable||!HasStateAuthority||Phase!=MatchPhase.PhoneSpendingPending||session!=TranscriptSession.ToString()||
            city!=ElectionCityIndex||preparation!=SecretaryPreparationTick||!Runner.ActivePlayers.Contains(info.Source))return;
        int seat=info.Source==PlayerOne?0:info.Source==PlayerTwo?1:-1;
        if(seat>=0&&secretaryOffers[seat]?.Id==id)secretaryReceiptReady[seat]=true;
    }
    private void ActivateSecretaryCalls()
    {
        foreach(var o in secretaryOffers)if(o!=null){o.StartTick=PhoneStartTick;o.ExpiresTick=PhaseTimer.TargetTick.Value;}
    }
    public void DecideSecretaryCall(bool approve)
    {
        if(!OwnSecretaryCallOpen||!PhoneWindowOpen||SecretaryDecisionPending||(approve&&OwnSecretaryCall.Action<0))return;
        SecretaryDecisionPending=true;
        var o=OwnSecretaryCall;
        RPC_DecideSecretaryCall(TranscriptSession.ToString(),o.City,PhoneStartTick,o.Id,approve);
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
            else if(o.Action>=0)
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
            if(o!=null&&Phase!=MatchPhase.PhoneSpendingPending&&(!PhoneWindowOpen||o.City!=ElectionCityIndex||o.StartTick!=PhoneStartTick||
                unchecked(Runner.Tick.Raw-o.ExpiresTick)>=0||!Runner.ActivePlayers.Contains(i==0?PlayerOne:PlayerTwo)))secretaryOffers[i]=null;
        }
    }
}
