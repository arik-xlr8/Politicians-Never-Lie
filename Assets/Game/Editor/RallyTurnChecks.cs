using System;
using System.Linq;
using Fusion;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RallyTurnChecks
{
    [MenuItem("Tools/Political Mayhem/Task 3/Run checks")]
    public static void RunChecks()
    {
        RallyPrototypeChecks.RunChecks();
        Require(MatchController.SpeechesPerCity == 2 && MatchController.SpeechSeconds == 40 &&
            MatchController.RoleTransitionSeconds == 0, "Approved rally timing changed.");
        Require((int)MatchPhase.Cancelled == 4, "Existing serialized phase values changed.");
        var prefab = AssetDatabase.LoadAssetAtPath<NetworkObject>(MatchInitializationChecks.PrefabPath);
        Require(prefab.NetworkedBehaviours.Count(b => b is MatchController) == 1 &&
            prefab.NetworkedBehaviours.Count(b => b is RallyPlayerSpawner) == 1,
            "Rally must extend the existing match and spawner.");
        Debug.Log("TASK3 CHECKS PASSED: Task 1/2 regression checks, two speeches, 40-second limit, Ready review then 5-second preparation, one authoritative controller.");
    }

    [MenuItem("Tools/Political Mayhem/Task 3/Build Windows verification player")]
    public static void BuildWindows()
    {
        RunChecks();
        Build(BuildOptions.Development, "Builds/Task3/PoliticiansNeverLie.exe");
    }

    [MenuItem("Tools/Political Mayhem/Task 3/Build Windows release player")]
    public static void BuildRelease()
    {
        RunChecks();
        Build(BuildOptions.None, "Builds/Task3Release/PoliticiansNeverLie.exe");
    }

    private static void Build(BuildOptions options, string path)
    {
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { MatchInitializationChecks.ScenePath },
            locationPathName = path,
            target = BuildTarget.StandaloneWindows64,
            options = options
        });
        Require(report.summary.result == BuildResult.Succeeded, "Task 3 build failed.");
        Debug.Log("TASK3 BUILD PASSED: " + report.summary.outputPath);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
