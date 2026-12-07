using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Fusion;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

public sealed partial class MatchController
{
    sealed class PendingPhonePlan
    {
        public PhoneActionPlan Plan; public string Json, Digest, Session;
        public int Request, ElectionTick, ExpiresTick, Balance;
    }
    readonly Dictionary<PlayerRef,PendingPhonePlan> phonePlans=new Dictionary<PlayerRef,PendingPhonePlan>();
    bool assistantIsPlan;
    public PhoneActionPlan OwnActionPlan { get; private set; }
    public string OwnActionPlanDigest { get; private set; }
    public string ActionPlanStatus { get; private set; }
    public bool ActionPlanDecisionPending { get; private set; }
    public static bool PhonePlanPhase(MatchPhase p)=>p==MatchPhase.ElectionCounting||p==MatchPhase.PhoneSpendingPending||p==MatchPhase.PhoneSpending;
    public bool RequestPhonePlan(string question)
    {
        if(!IsUsable||Phase!=MatchPhase.ElectionCounting||(PhaseTimer.RemainingTime(Runner)??0)<5||AssistantPending||string.IsNullOrWhiteSpace(question)||Encoding.UTF8.GetByteCount(question)>300)return false;
        assistantIsPlan=true;assistantPending=++assistantSequence;assistantBegan=Time.unscaledTime;
        assistantPart=assistantParts=0;assistantBytes.Clear();AssistantReply=null;OwnActionPlan=null;OwnActionPlanDigest=null;ActionPlanStatus=null;ActionPlanDecisionPending=false;
        RPC_RequestPhonePlan(TranscriptSession.ToString(),assistantPending,Encoding.UTF8.GetBytes(question.Trim()));return true;
    }
    [Rpc(RpcSources.All,RpcTargets.StateAuthority,HostMode=RpcHostMode.SourceIsHostPlayer)]
    private void RPC_RequestPhonePlan(string session,int request,byte[] question,RpcInfo info=default)
    {
        if(!IsUsable||!HasStateAuthority||session!=TranscriptSession.ToString()||(info.Source!=PlayerOne&&info.Source!=PlayerTwo)||!Runner.ActivePlayers.Contains(info.Source)||
            request<=0||(assistantSeen.TryGetValue(info.Source,out int old)&&request<=old))return;
        assistantSeen[info.Source]=request;
        if(Phase!=MatchPhase.ElectionCounting||(PhaseTimer.RemainingTime(Runner)??0)<5||question==null||question.Length<1||question.Length>300||
            (assistantRate.TryGetValue(info.Source,out float at)&&Time.unscaledTime<at)) {DeliverAssistant(info.Source,request,"{\"error\":\"assistant_busy\"}");return;}
        assistantRate[info.Source]=Time.unscaledTime+2;phonePlans.Remove(info.Source);
        string text;try{text=new UTF8Encoding(false,true).GetString(question);}catch(DecoderFallbackException){return;}
        if(string.IsNullOrWhiteSpace(text))return;
        GetComponent<LiveMcpBridge>().AskPhonePlan(info.Source,request,text);
    }
    internal string RegisterPhonePlan(PlayerRef caller,int request,string raw,string backendSession,long currentRevision)
    {
        if(raw==null||raw.Length>64000)throw new FormatException("response limit");
        var plan=PhoneActionPlan.Parse(JObject.Parse(raw)["plan"].ToString(Formatting.None));
        if(!HasStateAuthority||Phase!=MatchPhase.ElectionCounting||PhaseTimer.Expired(Runner)||plan.actor!=caller.PlayerId||plan.sessionId!=backendSession||
            plan.revision>currentRevision||plan.city!=ElectionCityIndex||plan.expiresAt<=DateTimeOffset.UtcNow||plan.expiresAt>DateTimeOffset.UtcNow.AddSeconds(56))throw new FormatException("stale binding");
        string json=JsonConvert.SerializeObject(plan);
        var pending=new PendingPhonePlan{Plan=plan,Json=json,Digest=PhoneActionPlan.Digest(json),Session=TranscriptSession.ToString(),Request=request,
            ElectionTick=ElectionStartTick,ExpiresTick=PhaseTimer.TargetTick.Value+(int)Math.Floor(PhoneSpendingSeconds/Runner.DeltaTime),
            Balance=politicalProgress.Balances[caller==PlayerOne?0:1]};
        phonePlans[caller]=pending;
        return JsonConvert.SerializeObject(new {plan,digest=pending.Digest});
    }
    internal void ReceivePhonePlan(string raw)
    {
        if(!assistantIsPlan)return;
        try
        {
            var body=JObject.Parse(raw);if(body["plan"]==null)return;
            string json=body["plan"].ToString(Formatting.None);var plan=PhoneActionPlan.Parse(json);
            if(plan.actor!=Runner.LocalPlayer.PlayerId||plan.city!=ElectionCityIndex||!PhonePlanPhase(Phase))return;
            OwnActionPlan=plan;OwnActionPlanDigest=(string)body["digest"];ActionPlanStatus="Öneri hazır. Harcama süresinde kendi telefonunuzu E ile açın.";
        }catch(Exception){OwnActionPlan=null;ActionPlanStatus="Öneri doğrulanamadı; hiçbir işlem yapılmadı.";}
    }
    public void DecideActionPlan(bool approve)
    {
        if(!IsUsable||OwnActionPlan==null||ActionPlanDecisionPending)return;
        ActionPlanDecisionPending=true;
        RPC_DecideActionPlan(TranscriptSession.ToString(),OwnActionPlan.proposalId,OwnActionPlanDigest,OwnActionPlan.revision,approve);
    }
    [Rpc(RpcSources.All,RpcTargets.StateAuthority,HostMode=RpcHostMode.SourceIsHostPlayer)]
    private void RPC_DecideActionPlan(string session,string id,string digest,long revision,NetworkBool approve,RpcInfo info=default)
    {
        if(!IsUsable||!HasStateAuthority||session!=TranscriptSession.ToString()||(info.Source!=PlayerOne&&info.Source!=PlayerTwo)||!Runner.ActivePlayers.Contains(info.Source))return;
        string status="proposal_missing";
        if(phonePlans.TryGetValue(info.Source,out var p)&&p.Plan.proposalId==id&&p.Digest==digest&&p.Plan.revision==revision)
        {
            // Consume before all validation/execution: a rejected/failed decision cannot be replayed.
            phonePlans.Remove(info.Source);
            if(!approve)status="rejected";
            else if(p.Session!=session||p.Plan.actor!=info.Source.PlayerId||p.Plan.city!=ElectionCityIndex||p.ElectionTick!=ElectionStartTick||
                unchecked(Runner.Tick.Raw-p.ExpiresTick)>=0||DateTimeOffset.UtcNow>=p.Plan.expiresAt||!GetComponent<LiveMcpBridge>().PlanBindingValid(p.Plan.sessionId,p.Plan.revision))status="stale";
            else if(!PhoneWindowOpen)status="wrong_phase";
            else if(!PhoneInUseFor(info.Source)||!NearOwnPhone(info.Source))status="phone_required";
            else if(phoneLedger==null||phoneLedger.Balance(info.Source==PlayerOne?0:1)!=p.Balance||phoneLedger.Mask(info.Source==PlayerOne?0:1)!=0)status="state_changed";
            else
            {
                var result=TryAuthorizedPhonePurchase(info.Source,session,ElectionCityIndex,PhoneStartTick,p.Plan.draft.actions[0].parameters.option);
                status=result==PhonePurchaseStatus.Purchased?"executed":result==PhonePurchaseStatus.InsufficientFunds?"insufficient_funds":"unavailable";
            }
        }
        RPC_ActionPlanDecision(info.Source,session,id,status);
    }
    [Rpc(RpcSources.StateAuthority,RpcTargets.All)]
    private void RPC_ActionPlanDecision([RpcTarget]PlayerRef target,string session,string id,string status)
    {
        if(!IsUsable||target!=Runner.LocalPlayer||session!=TranscriptSession.ToString()||OwnActionPlan?.proposalId!=id)return;
        OwnActionPlan=null;OwnActionPlanDigest=null;ActionPlanDecisionPending=false;ActionPlanStatus=status;
    }
    internal void TickActionPlans()
    {
        if(!IsUsable||!PhonePlanPhase(Phase))
        {phonePlans.Clear();OwnActionPlan=null;OwnActionPlanDigest=null;ActionPlanDecisionPending=false;return;}
        if(HasStateAuthority&&Phase!=MatchPhase.PhoneSpendingPending)foreach(var entry in phonePlans.ToArray())
            if(entry.Value.Plan.city!=ElectionCityIndex||entry.Value.ElectionTick!=ElectionStartTick||unchecked(Runner.Tick.Raw-entry.Value.ExpiresTick)>=0||!Runner.ActivePlayers.Contains(entry.Key))phonePlans.Remove(entry.Key);
        if(OwnActionPlan!=null&&OwnActionPlan.city!=ElectionCityIndex){OwnActionPlan=null;OwnActionPlanDigest=null;ActionPlanDecisionPending=false;}
    }
    internal void CancelPhonePlanRequest(PlayerRef caller,int request)
    {if(phonePlans.TryGetValue(caller,out var p)&&p.Request==request)phonePlans.Remove(caller);}
}
