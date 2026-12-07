using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using Fusion;

public static class Phase5CChecks
{
    static void Need(bool ok,string text){if(!ok)throw new Exception("Phase5C: "+text);}
    static bool Choose(int n,int first,int seat,int cash,int mask,out SecretaryOpportunity o)=>SecretaryOpportunity.TryChoose(n,
        new ElectionReportedVotes{Counted=n,First=first,Second=n-first},seat,cash,mask,out o);
    static long Transfer(int n,int bp)=>(long)typeof(PhoneSpendingLedger).GetMethod("RoundedTransfer",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{n,bp});
    public static void Verify()
    {
        Phase5BChecks.Verify();
        Need(Choose(150000,73500,0,1000,0,out var close)&&close.Action==0&&close.RequiredVotes==1501,"close cheapest");
        Need(!Choose(150000,73500,1,1000,0,out _),"leader must not get proactive call");
        Need(Choose(150000,10000,0,1000,0,out var far)&&far.Action==4,"large gap still advised");
        Need(Choose(150000,60000,0,0,0,out var funds)&&funds.Kind==SecretaryAdviceKind.NoFunds&&funds.Action==-1,"no-funds explanation");
        Need(Choose(150000,60000,0,15000,31,out var exhausted)&&exhausted.Kind==SecretaryAdviceKind.Exhausted,"all-used explanation");
        Need(!Choose(150000,75000,0,15000,0,out _),"ties remain manual");
        Need(!SecretaryOpportunity.TryChoose(150000,new ElectionReportedVotes{Counted=1,First=1},0,15000,0,out _),"partial count rejected");
        int cases=0;
        foreach(int n in new[]{75000,120000,150000})foreach(int first in new[]{0,n/2-3001,n/2-1,n/2,n/2+1,n/2+3001,n})
        foreach(int seat in new[]{0,1})foreach(int cash in new[]{0,149,150,250,400,600,1000,2400,15000})for(int mask=0;mask<32;mask++)
        {
            bool trailing=(seat==0?first:n-first)<n/2;
            Need(Choose(n,first,seat,cash,mask,out var o)==trailing,"every trailing player, only trailing player");
            if(trailing&&o.Action>=0){var a=PhoneSpendingLedger.Action(o.Action);
                Need(a.Cost<=cash&&(mask&(1<<o.Action))==0,"unaffordable/used");
                Need(o.MinBasisPoints>=0&&o.MaxBasisPoints<=a.MaxBasisPoints&&o.MinBasisPoints<=o.MaxBasisPoints,"bounds");
                Need(o.RequiredVotes==Math.Abs(2*first-n)/2+1,"transfer gap");}
            cases++;
        }
        foreach(int n in new[]{75000,120000,150000})for(int bp=-2000;bp<=2000;bp++)
        {long x=(long)n*bp;Need(Transfer(n,bp)==Math.Sign(x)*((Math.Abs(x)+5000)/10000),"changed existing transfer");}
        var t=typeof(MatchController);var hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        var decision=t.GetMethod("RPC_DecideSecretaryCall",hidden);var attr=decision.GetCustomAttribute<RpcAttribute>();
        Need(attr.Targets==RpcTargets.StateAuthority&&attr.HostMode==RpcHostMode.SourceIsHostPlayer,"decision authority");
        Need(!decision.GetParameters().Any(p=>p.ParameterType==typeof(PlayerRef)||p.Name=="action"),"UI chooses identity/option");
        foreach(var name in new[]{"RPC_SecretaryOffer","RPC_SecretaryDecision"})
        {var m=t.GetMethod(name,hidden);Need(m.GetCustomAttribute<RpcAttribute>().Sources==RpcSources.StateAuthority&&m.GetParameters()[0].GetCustomAttribute<RpcTargetAttribute>()!=null,"private payload broadcast");}
        foreach(var name in new[]{"secretaryOffers","secretaryCalledCities"})Need(t.GetField(name,hidden).IsPrivate,"public host secret");
        Need(typeof(SecretaryOpportunity).GetMethod("TryChoose").GetParameters().All(p=>p.ParameterType!=typeof(RallyCityVoteSnapshot)&&p.ParameterType!=typeof(PhoneSpendingLedger)),"hidden input dependency");
        Need(Resources.Load<Texture2D>("Secretary/portrait")!=null&&Resources.Load<AudioClip>("Secretary/ringtone")!=null,"asset missing");
        foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1366,768)})
        {
            var r=FusionLauncher.SecretaryCallRect;float scale=FusionLauncher.HudScale(size.x,size.y);
            Need(r.xMin>=900&&r.yMin>=110&&r.xMax<=1280&&r.yMax<670&&r.width*scale>=350,"compact overlay bounds");
        }
        Need(FusionLauncher.ButtonTone("secretary-approve")==2&&FusionLauncher.ButtonTone("secretary-reject")==4,"semantic colors");
        Debug.Log("PHASE5C PASS: "+cases+" public opportunity cases; 12003 exact rounding cases; private targeted RPC/auth; 40/5/120/30/15 unchanged; assets/layout; inherited campaign/economy/voice/UI regressions.");
    }
    public static void Probe(){Verify();RevisionPhase1Checks.Probe();}
    public static void Deliverables(){Verify();RevisionPhase1Checks.Deliverables();}
}
