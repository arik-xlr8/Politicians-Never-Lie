using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RallyCityReadyChecks
{
    [MenuItem("Tools/Political Mayhem/Task 7.5 Phase A/Run checks")]
    public static void RunChecks()
    {
        RallyCampaignChecks.RunChecks();
        if (MatchController.CityReadyCountdownSeconds != 0 || MatchController.CitySummarySeconds != 0 ||
            MatchController.PreparationSeconds != 5 || AIManager.CriticalTimeoutSeconds != 120 ||
            (int)MatchPhase.ElectionNightPending != 8 || (int)MatchPhase.WaitingForBothPlayersReady != 9 ||
            (int)MatchPhase.CityReadyCountdown != 10)
            throw new InvalidOperationException("Ready gate changed approved timings or existing phase values.");
        Debug.Log("TASK7.5 PHASE A CHECKS PASSED: Task 1-7 model checks; appended phases; Ready-only passive transitions and 120-second AI deadline.");
    }
    [MenuItem("Tools/Political Mayhem/Task 7.5 Phase A/Build Windows development")]
    public static void BuildWindows() => Build(BuildOptions.Development, "Builds/Task7_5PhaseA/PoliticiansNeverLie.exe");
    [MenuItem("Tools/Political Mayhem/Task 7.5 Phase A/Build Windows release")]
    public static void BuildRelease() => Build(BuildOptions.None, "Builds/Task7_5PhaseARelease/PoliticiansNeverLie.exe");
    public static void BuildVerification() => Build(BuildOptions.Development, "Builds/Task7_5PhaseAVerification/PoliticiansNeverLie.exe");
    private static void Build(BuildOptions options, string path)
    {
        RallyAudienceChecks.PrepareRendering(); RunChecks();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { MatchInitializationChecks.ScenePath },
            target = BuildTarget.StandaloneWindows64, locationPathName = path, options = options });
        if (report.summary.result != BuildResult.Succeeded) throw new InvalidOperationException("Phase A build failed.");
        Debug.Log("TASK7.5 PHASE A BUILD PASSED: " + System.IO.Path.GetFullPath(path));
    }
}
