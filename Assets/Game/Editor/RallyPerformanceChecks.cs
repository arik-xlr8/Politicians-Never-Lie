using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RallyPerformanceChecks
{
    public static void RunChecks()
    {
        RallyHudChecks.RunChecks();
        var sample = new RallyFrameDiagnostics();
        for (int i = 0; i < 60; i++) sample.Sample(1.0 / 60);
        if (sample.Frames != 60 || Math.Abs(sample.FPS - 60) > .0001 || sample.Spikes != 0 ||
            Math.Abs(sample.MeanMs - 1000.0 / 60) > .0001) throw new Exception("Frame averages incorrect.");
        sample.Sample(.05); sample.Sample(0); sample.Sample(-1); sample.Sample(double.NaN); sample.Sample(double.PositiveInfinity);
        if (sample.Frames != 61 || sample.Spikes != 1 || sample.PeakMs != 50) throw new Exception("Spike/invalid sample handling incorrect.");
        sample.Reset();
        if (sample.Frames != 0 || sample.Seconds != 0 || sample.Spikes != 0 || sample.PeakMs != 0) throw new Exception("Frame reset failed.");
        Debug.Log("PHASE E PASS: average FPS/ms, spike threshold, invalid samples, reset; development-only diagnostics.");
        Debug.Log("PHASE E REGRESSION CHECKS PASSED");
    }
    public static void BuildBaseline() => Build(BuildOptions.Development,"Task7_5PhaseEBaseline",true);
    public static void BuildVerification() => Build(BuildOptions.Development,"Task7_5PhaseEVerification",true);
    public static void BuildReleaseVerification() => Build(BuildOptions.None,"Task7_5PhaseEReleaseVerification",true);
    public static void BuildLifecycleVerification() => Build(BuildOptions.None,"Task7_5PhaseELifecycleVerification",true);
    public static void BuildDeliverables() { Build(BuildOptions.Development,"Task7_5PhaseE",false); Build(BuildOptions.None,"Task7_5PhaseERelease",false); }
    static void Build(BuildOptions options,string folder,bool timing)
    {
        if (!timing)
            foreach (string file in System.IO.Directory.GetFiles("Assets/Game", "*.cs", System.IO.SearchOption.AllDirectories))
                if (!file.Replace('\\', '/').Contains("/Editor/") &&
                    (file.Contains("SmokeProbe") || System.IO.File.ReadAllText(file).Contains("RallyPerformanceSmokeProbe")))
                    throw new Exception("Temporary driver/instrumentation in clean build: " + file);
        RallyAudienceChecks.PrepareRendering(); RunChecks(); bool old=PlayerSettings.enableFrameTimingStats;
        string oldVersion = PlayerSettings.bundleVersion;
        try
        {
            PlayerSettings.enableFrameTimingStats=timing;
            PlayerSettings.bundleVersion = "0.7.5";
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {scenes=new[]{MatchInitializationChecks.ScenePath},target=BuildTarget.StandaloneWindows64,
                locationPathName="Builds/"+folder+"/PoliticiansNeverLie.exe", options=options});
            if(report.summary.result!=BuildResult.Succeeded) throw new Exception("Phase E build failed.");
            System.IO.File.WriteAllText("Builds/" + folder + "/BUILD_INFO.txt", "Politicians Never Lie\nVersion: " + RallyBuildInfo.Version +
                "\nConfiguration: " + ((options & BuildOptions.Development) != 0 ? "Development" : "Release") +
                "\nUnity: " + Application.unityVersion + "\nBuilt UTC: " + DateTime.UtcNow.ToString("O") +
                "\nTemporary verification drivers: " + (timing ? "YES - TEST BUILD ONLY" : "none") + "\n");
            Debug.Log("PHASE E BUILD PASSED: "+folder+" seconds="+report.summary.totalTime.TotalSeconds);
        }
        finally { PlayerSettings.enableFrameTimingStats=old; PlayerSettings.bundleVersion=oldVersion; }
    }
}
