using System;
using System.Linq;
using System.Reflection;
using Fusion;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RallyWarehouseChecks
{
    static void Require(bool ok, string reason) { if (!ok) throw new Exception(reason); }
    static RallyAIResult Assessment(int quality, params int[] axes) => new RallyAIResult(quality, axes, Enumerable.Repeat(quality,5).ToArray(), "fixture", Enumerable.Repeat("fixture",6).ToArray(), "llama3.1:8b",0,0);
    public static void RunChecks()
    {
        RallyVictoryChecks.RunChecks();
        Require(MatchController.WarehouseInteractionSeconds == 30 && MatchController.WarehouseActionSeconds == 6,"Finite warehouse windows");
        var point=RallyWarehouse.InteractionPoint;
        Require(WarehouseRules.InReach(point,point,2.2f),"Prop reachable");
        Require(WarehouseRules.InReach(point+Vector3.right*2.2f,point,2.2f),"Inclusive reach boundary");
        Require(!WarehouseRules.InReach(point+Vector3.right*2.21f,point,2.2f),"Outside reach");
        Require(!WarehouseRules.InReach(new Vector3(float.NaN,0,0),point,2.2f)&&!WarehouseRules.InReach(new Vector3(float.PositiveInfinity,0,0),point,2.2f),"Nonfinite positions rejected");
        Require(RallyWarehouse.Constrain(new Vector3(999,999,999),false)==RallyWarehouse.Seat(false),"Observer anchored");
        Require(!WarehouseRules.InReach(RallyWarehouse.Seat(true),point,2.2f),"Winner must approach");
        foreach(var name in new[]{"RPC_ActivateWarehouse","RPC_Completed"})
        {
            var rpc=typeof(MatchController).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic);
            Require(rpc.GetCustomAttribute<RpcAttribute>().Targets==RpcTargets.StateAuthority&&!rpc.GetParameters().Any(p=>p.ParameterType==typeof(PlayerRef)),"Authenticated host finale RPC");
        }
        Debug.Log("TASK9B CHECKS PASSED: finite warehouse/script timers; near/far/nonfinite reach; fixed observer; authenticated host activation/ack; all Task1-9A checks.");
    }

    public static void BuildVerification() => Build(BuildOptions.Development, "Task9BVerification", true);
    public static void BuildReleaseVerification() => Build(BuildOptions.None, "Task9BReleaseVerification", true);
    public static void BuildDeliverables() { Build(BuildOptions.Development, "Task9B", false); Build(BuildOptions.None, "Task9BRelease", false); }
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
            PlayerSettings.enableFrameTimingStats = false; PlayerSettings.bundleVersion = "0.9.1";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { MatchInitializationChecks.ScenePath },
                target = BuildTarget.StandaloneWindows64, locationPathName = "Builds/" + folder + "/PoliticiansNeverLie.exe", options = options });
            Require(report.summary.result == BuildResult.Succeeded, "Task 9B build failed.");
            System.IO.File.WriteAllText("Builds/" + folder + "/BUILD_INFO.txt", "Politicians Never Lie\nVersion: " + RallyBuildInfo.Version +
                "\nConfiguration: " + ((options & BuildOptions.Development) != 0 ? "Development" : "Release") +
                "\nUnity: " + Application.unityVersion + "\nBuilt UTC: " + DateTime.UtcNow.ToString("O") +
                "\nInter-speech review: 30 seconds; final slot goes directly to city summary.\nCritical AI: 120 seconds including queue; atomic invalidation.\nBalcony: 60 seconds. Warehouse interaction: 30 seconds maximum; theatre: 6 seconds.\nTerminal result: MatchComplete; safe main-menu return.\nTemporary drivers: " + (probes ? "YES - TEST ONLY" : "none") + "\n");
            Debug.Log("TASK9B BUILD PASSED: " + folder + " seconds=" + report.summary.totalTime.TotalSeconds);
        }
        finally { PlayerSettings.enableFrameTimingStats = timing; PlayerSettings.bundleVersion = version; }
    }
}
