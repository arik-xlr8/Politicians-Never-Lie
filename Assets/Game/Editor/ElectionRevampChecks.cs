using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
public static class ElectionRevampChecks
{
    static void Need(bool ok,string why){if(!ok)throw new Exception("ElectionRevamp: "+why);}
    public static void Verify()
    {
        Phase5CChecks.Verify();
        long sum=0;int cases=0;var hashes=new System.Collections.Generic.HashSet<int>();
        for(int seed=0;seed<512;seed++)
        {
            string session=seed.ToString("x32");var city=MatchCityGenerator.Generate(new System.Random(seed))[0];
            var zero=EarlyElectionVotes.Generate(city,default,default,session);sum+=zero.FirstVotes*100L/city.Voters;hashes.Add(zero.FirstVotes);
            Need(zero.IsAggregateOnly&&zero.FirstNPCs==-1,"fabricated NPC history");
            Need(zero.FirstVotes==EarlyElectionVotes.Generate(city,default,default,session).FirstVotes,"seed determinism");
            foreach(var pair in new[]{new[]{default(RallyPublicOverall),new RallyPublicOverall{Established=true,Communist=80,Liberal=30}},new[]{new RallyPublicOverall{Established=true,Communist=90},new RallyPublicOverall{Established=true,Democrat=80}}})
            {
                var a=EarlyElectionVotes.Generate(city,pair[0],pair[1],session);var b=EarlyElectionVotes.Generate(city,pair[1],pair[0],session);
                Need(Math.Abs(a.FirstVotes-b.SecondVotes)<=1,"seat-asymmetric compatibility");
                Need(a.FirstVotes>=0&&a.SecondVotes>=0&&a.FirstVotes+a.SecondVotes==city.Voters,"conservation");
                var plan=new ElectionCountPlan(a,seed);
                for(int t=0;t<=1800;t+=17){var v=plan.AtTick(t,0,1800);Need(v.First>=0&&v.Second>=0&&v.First+v.Second==v.Counted&&v.Counted<=city.Voters,"progressive count");}
                var end=plan.AtTick(1800,0,1800);Need(end.Counted==city.Voters&&end.First==a.FirstVotes,"final count");cases++;
            }
        }
        Need(sum/512.0>48&&sum/512.0<52&&hashes.Count>10,"unbiased seeded distribution");
        var rpc=typeof(MatchController).GetMethod("RPC_SkipElection",BindingFlags.Instance|BindingFlags.NonPublic);
        Need(rpc.GetCustomAttribute<Fusion.RpcAttribute>().Targets==Fusion.RpcTargets.StateAuthority&&!rpc.GetParameters().Any(p=>p.ParameterType==typeof(Fusion.PlayerRef)),"skip identity authority");
        Need(!FusionLauncher.HudSkipElectionButton.Overlaps(FusionLauncher.HudCreditsCard)&&!FusionLauncher.HudSkipElectionButton.Overlaps(FusionLauncher.HudAssistantButton),"skip layout");
        Debug.Log("ELECTION REVAMP CHECK PASS: "+cases+" profile/swap/count cases; 512 zero-profile seeds; phone prices/ranges/cap; private Secretary; inherited full regressions.");
    }
    public static void VerifySinglePurchaseMaximum()
    {
        var saved=new RallyCityVoteSnapshot(0,150000,50,Enumerable.Range(0,100).Select(i=>i<50?0:1).ToArray());
        for(int seed=0;seed<100000;seed++) {
            var ledger=new PhoneSpendingLedger(saved,new[]{1000,0},seed,0,960);
            Need(ledger.TryBuy(0,4,0)==PhonePurchaseStatus.Purchased,"tier5 purchase");var result=ledger.Close(960);
            if(result.FirstVotes==105000){Need(result.SecondVotes==45000&&ledger.Balance(0)==0&&saved.FirstVotes==75000,"exact max/conservation/debit");Debug.Log("PHONE TIER5 EXACT MAX PASS: seed="+seed+"; 75000/75000 -> 105000/45000, one $1000 purchase, +20pp; original unchanged.");return;}
        }
        throw new Exception("Tier5 never reaches approved inclusive maximum");
    }
    static string Output(){var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-revampOutput");if(i<0)throw new Exception("Output required");return args[i+1];}
    public static void Windows()=>Build(false,false);
    public static void Mac()=>Build(true,false);
    public static void Probe()=>Build(false,true);
    static void Build(bool mac,bool probe)
    {
        Verify();if(!probe&&System.IO.Directory.GetFiles("Assets/Game","*SmokeProbe*.cs",System.IO.SearchOption.AllDirectories).Any())throw new Exception("Temporary driver present");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
        PlayerSettings.bundleVersion="5.1.0";PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone,"com.politiciansneverlie.game");
        if(mac)PlayerSettings.SetArchitecture(NamedBuildTarget.Standalone,1);
        string path=Output()+(mac?"/PoliticiansNeverLie.app":"/PoliticiansNeverLie.exe");if(System.IO.File.Exists(path)||System.IO.Directory.Exists(path))throw new Exception("Previous build protected");
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{MatchInitializationChecks.ScenePath},target=mac?BuildTarget.StandaloneOSX:BuildTarget.StandaloneWindows64,locationPathName=path,options=probe?BuildOptions.Development:BuildOptions.None});
        if(result.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Build failed");
        Debug.Log("ELECTION REVAMP BUILD PASS "+path);
    }
}
