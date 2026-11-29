using System;
using System.Linq;
using System.Reflection;
using Fusion;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RallyVictoryChecks
{
    static void Require(bool ok, string reason) { if (!ok) throw new Exception(reason); }
    static RallyAIResult Assessment(int quality, params int[] axes) => new RallyAIResult(quality, axes, Enumerable.Repeat(quality,5).ToArray(), "fixture", Enumerable.Repeat("fixture",6).ToArray(), "llama3.1:8b",0,0);
    public static void RunChecks()
    {
        RallyRunoffChecks.RunChecks();
        var first=PlayerRef.FromIndex(0);var second=PlayerRef.FromIndex(1);
        for(int mask=0;mask<32;mask++)
        {
            var rows=Enumerable.Range(0,5).Select(i=>new ElectionFinalResult { Revealed=true,CityId=i,Population=1000,FinalFirst=1,FinalSecond=999,Winner=(mask&(1<<i))!=0?first:second }).ToArray();
            int expected=Enumerable.Range(0,5).Count(i=>(mask&(1<<i))!=0);
            Require(MatchVictoryRules.TryWinner(rows,first,second,out var winner,out int a,out int b)&&a==expected&&b==5-expected&&winner==(expected>=3?first:second),"City majority, never popular votes");
            rows[0].Winner=PlayerRef.None;Require(!MatchVictoryRules.TryWinner(rows,first,second,out winner,out a,out b),"Missing city winner");
        }
        Require(!MatchVictoryRules.TryWinner(null,first,second,out _,out _,out _),"Missing records");
        var invalid=Enumerable.Range(0,5).Select(i=>new ElectionFinalResult { Revealed=true,CityId=i,Population=100,FinalFirst=50,FinalSecond=50,Winner=first }).ToArray();
        Require(!MatchVictoryRules.TryWinner(invalid,first,first,out _,out _,out _),"Duplicate network identity");
        invalid[1].CityId=0;Require(!MatchVictoryRules.TryWinner(invalid,first,second,out _,out _,out _),"Duplicate city");
        invalid[1].CityId=1;invalid[1].FinalFirst=51;Require(!MatchVictoryRules.TryWinner(invalid,first,second,out _,out _,out _),"Nonconserving result");
        invalid[1].FinalFirst=50;invalid[1].Revealed=false;Require(!MatchVictoryRules.TryWinner(invalid,first,second,out _,out _,out _),"Unfinalized record");
        Require(MatchController.BalconySpeechSeconds==60 && MatchController.VictoryAnnouncementSeconds==8,"Victory timing");
        var rpc=typeof(MatchController).GetMethod("RPC_EndBalcony",BindingFlags.Instance|BindingFlags.NonPublic);
        Require(rpc.GetCustomAttribute<RpcAttribute>().Targets==RpcTargets.StateAuthority&&!rpc.GetParameters().Any(p=>p.ParameterType==typeof(PlayerRef)),"End uses authenticated RPC source");
        Require(BalconyVoice.ValidPacket(100,100,1,0,2,64,3200),"Audio packet");
        Require(!BalconyVoice.ValidPacket(100,99,1,0,2,64,3200)&&!BalconyVoice.ValidPacket(100,100,0,0,2,64,3200)&&!BalconyVoice.ValidPacket(100,100,1,0,129,64,3200)&&!BalconyVoice.ValidPacket(100,100,1,0,2,64,3199),"Stale duplicate late malformed audio");
        Debug.Log("TASK9A CHECKS PASSED: all 32 city winner permutations; missing winners rejected; majority independent of popular votes; 60s timer; authenticated End RPC; bounded audio validation; all Task1-8C regressions.");
    }
    public static void BuildVerification() => Build(BuildOptions.Development, "Task9AVerification", true);
    public static void BuildReleaseVerification() => Build(BuildOptions.None, "Task9AReleaseVerification", true);
    public static void BuildDeliverables() { Build(BuildOptions.Development, "Task9A", false); Build(BuildOptions.None, "Task9ARelease", false); }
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
            PlayerSettings.enableFrameTimingStats = false; PlayerSettings.bundleVersion = "0.9.0";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { MatchInitializationChecks.ScenePath },
                target = BuildTarget.StandaloneWindows64, locationPathName = "Builds/" + folder + "/PoliticiansNeverLie.exe", options = options });
            Require(report.summary.result == BuildResult.Succeeded, "Task 9A build failed.");
            System.IO.File.WriteAllText("Builds/" + folder + "/BUILD_INFO.txt", "Politicians Never Lie\nVersion: " + RallyBuildInfo.Version +
                "\nConfiguration: " + ((options & BuildOptions.Development) != 0 ? "Development" : "Release") +
                "\nUnity: " + Application.unityVersion + "\nBuilt UTC: " + DateTime.UtcNow.ToString("O") +
                "\nInter-speech review: 30 seconds; final slot goes directly to city summary.\nCritical AI: 120 seconds including queue; atomic invalidation.\nTemporary drivers: " + (probes ? "YES - TEST ONLY" : "none") + "\n");
            Debug.Log("TASK9A BUILD PASSED: " + folder + " seconds=" + report.summary.totalTime.TotalSeconds);
        }
        finally { PlayerSettings.enableFrameTimingStats = timing; PlayerSettings.bundleVersion = version; }
    }
}
