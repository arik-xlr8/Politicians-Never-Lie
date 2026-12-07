using System;
using System.Linq;
using System.Reflection;
using Fusion;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RallyPhoneChecks
{
    static void Require(bool ok,string reason) { if(!ok) throw new Exception(reason); }
    static RallyCityVoteSnapshot Snapshot(int city,int first) => new RallyCityVoteSnapshot(city,MatchCityGenerator.Population(city),first,Enumerable.Range(0,100).Select(i=>i<first?0:1).ToArray());
    static AdjustedCityResult ApplyTogether(RallyCityVoteSnapshot s,int a,int b) => (AdjustedCityResult)typeof(PhoneSpendingLedger).GetMethod("ApplyTogether",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{s,a,b});
    public static void RunChecks()
    {
        RallyElectionChecks.RunChecks();
        Require(MatchController.PhoneSpendingSeconds==15 && MatchController.ElectionCountingSeconds==30 && AIManager.CriticalTimeoutSeconds==120,"Timing regression");
        Require(Enumerable.Range(0,5).Sum(i=>PhoneSpendingLedger.Action(i).Cost)==2400,"Costs");
        int[] costs={150,250,400,600,1000}, min={100,300,500,800,1200}, max={400,700,1000,1500,2000};
        for(int a=0;a<5;a++) { var item=PhoneSpendingLedger.Action(a); Require(item.Cost==costs[a] && item.MinBasisPoints==min[a] && item.MaxBasisPoints==max[a],"Catalog changed"); }
        int cases=0; bool capExercised=false;
        foreach(int city in Enumerable.Range(0,MatchCityGenerator.CityCount).Select(MatchCityGenerator.ActiveCityId)) foreach(int first in new[]{0,50,100})
        for(int maskA=0;maskA<32;maskA++) for(int maskB=0;maskB<32;maskB++)
        {
            var saved=Snapshot(city,first); var money=new[]{15000,15000}; var otherMoney=new[]{15000,15000};
            var state=new PhoneSpendingLedger(saved,money,12345,100,960); var reorder=new PhoneSpendingLedger(saved,otherMoney,12345,100,960);
            int[] masks={maskA,maskB};
            for(int p=0;p<2;p++) for(int a=0;a<5;a++) if((masks[p]&(1<<a))!=0)
            {
                Require(state.TryBuy(p,a,101)==PhonePurchaseStatus.Purchased,"Valid buy");
                int balance=money[p]; Require(state.TryBuy(p,a,102)==PhonePurchaseStatus.AlreadyPurchased && money[p]==balance,"Duplicate charged");
            }
            for(int a=4;a>=0;a--) for(int p=1;p>=0;p--) if((masks[p]&(1<<a))!=0) reorder.TryBuy(p,a,1059);
            Require(!state.Accepting(99) && state.Accepting(1059) && !state.Accepting(1060),"Exact 15-second boundary");
            Require(state.TryBuy(0,0,1060)==PhonePurchaseStatus.Unavailable,"Deadline purchase");
            var result=state.Close(1060); var same=reorder.Close(1060);
            Require(result.FirstVotes==same.FirstVotes && result.SecondVotes==same.SecondVotes && money.SequenceEqual(otherMoney),"Arrival-order changed sampling/payment");
            Require(result.FirstVotes+result.SecondVotes==saved.Population && result.FirstVotes>=0 && result.SecondVotes>=0,"Population/clamping");
            Require(Math.Abs(result.FirstVotes-saved.FirstVotes)<=saved.Population/5,"20pp advantage cap");
            if(Math.Abs(result.FirstVotes-saved.FirstVotes)==saved.Population/5 && first==50) capExercised=true;
            Require(ReferenceEquals(result,state.Close(2000)) && state.TryBuy(1,0,2000)==PhonePurchaseStatus.Unavailable,"Close idempotence/late purchase");
            Require(saved.FirstVotes==(long)saved.Population*first/100 && Enumerable.Range(0,100).All(i=>saved.Allegiance(i)==(i<first?0:1)),"Original snapshot changed");
            for(int p=0;p<2;p++) Require(money[p]==15000-Enumerable.Range(0,5).Where(a=>(masks[p]&(1<<a))!=0).Sum(a=>costs[a]),"Exact costs/persistent budget");
            cases++;
        }
        Require(capExercised,"Cap not exercised");
        for(int seed=0;seed<500;seed++) for(int a=0;a<5;a++)
        {
            var src=Snapshot(0,50); var ledger=new PhoneSpendingLedger(src,new[]{2400,2400},seed,0,960);
            ledger.TryBuy(0,a,959); var r=ledger.Close(960); int delta=r.FirstVotes-src.FirstVotes;
            Require(delta>=src.Population*min[a]/10000 && delta<=src.Population*max[a]/10000,"Sample outside published range");
        }
        var fractional=ApplyTogether(Snapshot(3,50),55,0);
        Require(fractional.FirstVotes==37913 && fractional.SecondVotes==37087,"Fractional pp rounded to NPCs");
        Require(ApplyTogether(Snapshot(3,50),0,55).FirstVotes==37087,"Asymmetric ballot rounding");
        Require(ApplyTogether(Snapshot(3,50),1000,1000).FirstVotes==37500,"Equal spending did not cancel");
        var cash=new[]{149,2400}; var low=new PhoneSpendingLedger(Snapshot(0,50),cash,42,0,960);
        Require(low.TryBuy(0,0,1)==PhonePurchaseStatus.InsufficientFunds && cash[0]==149 && low.Mask(0)==0,"Insufficient funds changed state");
        foreach(int p in new[]{-1,2}) Require(low.TryBuy(p,0,1)==PhonePurchaseStatus.Unavailable,"Invalid player");
        foreach(int a in new[]{-1,5,int.MaxValue}) Require(low.TryBuy(1,a,1)==PhonePurchaseStatus.Unavailable,"Invalid action");
        bool early=false; try{low.Close(959);}catch(InvalidOperationException){early=true;} Require(early,"Early close");
        for(int a=0;a<5;a++) Require(low.TryBuy(1,a,2)==PhonePurchaseStatus.Purchased,"All five affordable");
        low.Close(960); Require(cash[1]==0,"2400 total deduction");
        var next=new PhoneSpendingLedger(Snapshot(1,50),cash,43,1000,960);
        Require(next.Mask(1)==0 && next.TryBuy(1,0,1001)==PhonePurchaseStatus.InsufficientFunds,"New-city masks/balance");
        var bluff=new PhoneSpendingLedger(Snapshot(3,50),new[]{1000,2000},0,0,960);
        var untouched=bluff.Close(960); Require(untouched.FirstVotes==37500 && bluff.Balance(0)==1000 && bluff.Balance(1)==2000,"Bluff/no purchase changed votes");
        int wrapStart=int.MaxValue-100; var wrap=new PhoneSpendingLedger(Snapshot(0,50),new[]{500,0},1,wrapStart,960);
        Require(wrap.TryBuy(0,0,unchecked(wrapStart+959))==PhonePurchaseStatus.Purchased && wrap.Close(unchecked(wrapStart+960))!=null,"Tick wrap");
        foreach(string rpcName in new[]{"RPC_UsePhone","RPC_BuyPhoneAction"})
        {
            var method=typeof(MatchController).GetMethod(rpcName,BindingFlags.Instance|BindingFlags.NonPublic);
            var attr=method.GetCustomAttribute<RpcAttribute>();
            Require(attr.Targets==RpcTargets.StateAuthority && attr.HostMode==RpcHostMode.SourceIsHostPlayer && !method.GetParameters().Any(p=>p.ParameterType==typeof(PlayerRef)),"Client chooses target player");
        }
        var receipt=typeof(MatchController).GetMethod("RPC_OwnPhoneState",BindingFlags.Instance|BindingFlags.NonPublic);
        Require(receipt.GetCustomAttribute<RpcAttribute>().Sources==RpcSources.StateAuthority && receipt.GetParameters()[0].GetCustomAttribute<RpcTargetAttribute>()!=null,"Private receipt broadcast");
        foreach(string field in new[]{"phoneLedger","adjustedCityResults","ownPhoneMask"}) Require(typeof(MatchController).GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).IsPrivate,"Secret field public");
        Require(typeof(AdjustedCityResult).GetFields().All(f=>f.IsInitOnly) && !typeof(INetworkStruct).IsAssignableFrom(typeof(AdjustedCityResult)),"Adjusted result replicated/mutable");
        foreach(int seat in new[]{0,1}) Require(RallyElectionRoom.WithinPhoneReach(seat,RallyElectionRoom.Seat(seat)) && !RallyElectionRoom.WithinPhoneReach(1-seat,RallyElectionRoom.Seat(seat)),"Phone not promptly reachable / wrong phone range");
        for(int a=0;a<5;a++) Require(FusionLauncher.PhoneActionRect(a).yMax<358,"Phone row overlaps footer");
        Require(FusionLauncher.PhoneCloseRect.yMax<466 && FusionLauncher.PhoneCloseRect.xMax<946,"Phone close control clipped");
        Debug.Log("TASK8B MODEL CHECKS PASSED: "+cases+" simultaneous mask/population/extreme cases; 2500 range samples; 15s exact/late/wrap; duplicate/invalid/affordability; order-independent effects; cap/clamp/fractional ballots; snapshots; private RPC schema; phones reachable; prior regressions.");
    }
    public static void BuildVerification() => Build(BuildOptions.Development, "Task8BVerification", true);
    public static void BuildReleaseVerification() => Build(BuildOptions.None, "Task8BReleaseVerification", true);
    public static void BuildDeliverables() { Build(BuildOptions.Development, "Task8B", false); Build(BuildOptions.None, "Task8BRelease", false); }
    static void Build(BuildOptions options, string folder, bool probes)
    {
        if (!probes && System.IO.Directory.GetFiles("Assets/Game", "*SmokeProbe*.cs", System.IO.SearchOption.AllDirectories).Length != 0)
            throw new Exception("Temporary probe in deliverable.");
        RallyAudienceChecks.PrepareRendering();
        AssetDatabase.ImportAsset("Assets/Game/Resources/load_screen.jpg", ImportAssetOptions.ForceUpdate);
        RunChecks();
        bool timing = PlayerSettings.enableFrameTimingStats; string version = PlayerSettings.bundleVersion;
        try
        {
            PlayerSettings.enableFrameTimingStats = false; PlayerSettings.bundleVersion = "0.8.0";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { MatchInitializationChecks.ScenePath },
                target = BuildTarget.StandaloneWindows64, locationPathName = "Builds/" + folder + "/PoliticiansNeverLie.exe", options = options });
            Require(report.summary.result == BuildResult.Succeeded, "Task 8B build failed.");
            System.IO.File.WriteAllText("Builds/" + folder + "/BUILD_INFO.txt", "Politicians Never Lie\nVersion: " + RallyBuildInfo.Version +
                "\nConfiguration: " + ((options & BuildOptions.Development) != 0 ? "Development" : "Release") +
                "\nUnity: " + Application.unityVersion + "\nBuilt UTC: " + DateTime.UtcNow.ToString("O") +
                "\nInter-speech review: 30 seconds; final slot goes directly to city summary.\nCritical AI: 120 seconds including queue; atomic invalidation.\nTemporary drivers: " + (probes ? "YES - TEST ONLY" : "none") + "\n");
            Debug.Log("TASK8B BUILD PASSED: " + folder + " seconds=" + report.summary.totalTime.TotalSeconds);
        }
        finally { PlayerSettings.enableFrameTimingStats = timing; PlayerSettings.bundleVersion = version; }
    }
}
