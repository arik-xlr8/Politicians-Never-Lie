using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RallyHudChecks
{
    [MenuItem("Tools/Political Mayhem/Task 7.5 Phase D/Run checks")]
    public static void RunChecks()
    {
        RallySttReliabilityChecks.RunChecks();
        foreach (var size in new[] { new Vector2Int(1366, 768), new Vector2Int(1920, 1080) })
        {
            float scale = FusionLauncher.HudScale(size.x, size.y);
            var rects = new[] { FusionLauncher.HudHeader, FusionLauncher.HudContent, FusionLauncher.HudFooter, FusionLauncher.HudCityProfile };
            if (14 * scale < 14 || rects.Any(r => r.xMin < 0 || r.yMin < 0 || r.xMax * scale > size.x || r.yMax * scale > size.y) ||
                rects.Where((r, i) => rects.Skip(i + 1).Any(r.Overlaps)).Any()) throw new Exception("HUD bounds/readability failure.");
            Debug.Log("PHASE D PASS: non-overlapping HUD regions at " + size + "; minimum font pixels=" + 14 * scale);
        }
        var go = new GameObject("HUD INPUT CHECK ONLY"); go.SetActive(false);
        var launcher = go.AddComponent<FusionLauncher>(); var hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        try
        {
            if ((RallyHudPanel)typeof(FusionLauncher).GetField("selectedPanel", hidden).GetValue(launcher) != RallyHudPanel.None ||
                (bool)typeof(FusionLauncher).GetField("showDebug", hidden).GetValue(launcher)) throw new Exception("Panels must start hidden.");
            foreach (RallyHudPanel panel in Enum.GetValues(typeof(RallyHudPanel)))
            {
                typeof(FusionLauncher).GetField("moveInput", hidden).SetValue(launcher, Vector2.one);
                typeof(FusionLauncher).GetField("pendingLook", hidden).SetValue(launcher, Vector2.one);
                typeof(FusionLauncher).GetMethod("SelectPanel", hidden).Invoke(launcher, new object[] { panel });
                if ((Vector2)typeof(FusionLauncher).GetField("moveInput", hidden).GetValue(launcher) != Vector2.zero ||
                    (Vector2)typeof(FusionLauncher).GetField("pendingLook", hidden).GetValue(launcher) != Vector2.zero ||
                    (bool)typeof(FusionLauncher).GetField("gameplayCaptured", hidden).GetValue(launcher)) throw new Exception("Panel retained movement/capture.");
            }
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
        Debug.Log("PHASE D PASS: default visibility; all panel open/close actions clear movement/look and do not capture.");
        if (FusionLauncher.IsOwnView(null, 1) || FusionLauncher.IsOwnView(new RallyEvaluationView { player = 2 }, 1) ||
            !FusionLauncher.IsOwnView(new RallyEvaluationView { player = 1 }, 1)) throw new Exception("Owner filter failed.");
        var rpc = typeof(MatchController).GetMethod("RPC_PrivateEvaluationView", hidden);
        if (rpc.GetCustomAttribute<Fusion.RpcAttribute>().Sources != Fusion.RpcSources.StateAuthority ||
            rpc.GetParameters()[0].GetCustomAttribute<Fusion.RpcTargetAttribute>() == null)
            throw new Exception("Results must remain Host-only and owner-targeted.");
        var empty = RallyEvaluationView.From(new RallyEvaluationRecord(new RallyAIIdentity { player = 1, role = "Speaker", final = true }, "", "", 0));
        if (empty.quality != -1 || empty.status != "Empty" || empty.criteria != null || empty.reasons != null) throw new Exception("Silence fabricated a result.");
        var phases = Enum.GetValues(typeof(MatchPhase)).Cast<MatchPhase>().Select(FusionLauncher.PhaseLabel).ToArray();
        if (phases.Distinct().Count() != phases.Length) throw new Exception("Ambiguous phase labels.");
        Debug.Log("PHASE D PASS: owner filtering and Host-only targeted RPC; unscored silence; distinct phase labels.");
        Debug.Log("PHASE D CHECKS PASSED");
    }
    public static void BuildWindows() => Build(BuildOptions.Development, "Builds/Task7_5PhaseD/PoliticiansNeverLie.exe");
    public static void BuildRelease() => Build(BuildOptions.None, "Builds/Task7_5PhaseDRelease/PoliticiansNeverLie.exe");
    public static void BuildVerification() => Build(BuildOptions.Development, "Builds/Task7_5PhaseDVerification/PoliticiansNeverLie.exe");
    public static void BuildReleaseVerification() => Build(BuildOptions.None, "Builds/Task7_5PhaseDReleaseVerification/PoliticiansNeverLie.exe");
    public static void BuildDeliverables() { BuildWindows(); BuildRelease(); }
    private static void Build(BuildOptions options, string path)
    {
        RallyAudienceChecks.PrepareRendering(); RunChecks();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { MatchInitializationChecks.ScenePath },
            target = BuildTarget.StandaloneWindows64, locationPathName = path, options = options });
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Phase D build failed.");
        Debug.Log("PHASE D BUILD PASSED: " + System.IO.Path.GetFullPath(path) + "; seconds=" + report.summary.totalTime.TotalSeconds);
    }
}
