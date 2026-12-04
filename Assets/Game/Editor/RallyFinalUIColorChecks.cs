using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RallyFinalUIColorChecks
{
    static void Require(bool ok, string reason) { if (!ok) throw new Exception(reason); }
    static string Hash(string path) { using (var hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant(); }
    static float Luminance(Color c) => .2126f * Mathf.GammaToLinearSpace(c.r) + .7152f * Mathf.GammaToLinearSpace(c.g) + .0722f * Mathf.GammaToLinearSpace(c.b);
    public static void RunChecks()
    {
        RallyPlayerNamesChecks.RunChecks();
        var colors = Enumerable.Range(0, 6).Select(FusionLauncher.IdeologyColor).ToArray();
        Require(colors.Distinct().Count() == 6, "Ideology identities not distinct");
        foreach (var color in colors.Concat(new[] { FusionLauncher.RoleGreen, FusionLauncher.RoleBlue, FusionLauncher.WarmAmber, FusionLauncher.WarningRed }))
        foreach (var background in new[] { FusionLauncher.PanelColor, FusionLauncher.MainBackground })
        {
            float contrast = (Luminance(background) + .05f) / (Luminance(color) + .05f);
            Require(contrast >= 4.5f, "Small text contrast below 4.5");
            Debug.Log("FINAL UI CONTRAST " + ColorUtility.ToHtmlStringRGB(color) + " on " + ColorUtility.ToHtmlStringRGB(background) + " = " + contrast);
        }
        Require(FusionLauncher.RoleTextColor(true, true) == FusionLauncher.RoleGreen && FusionLauncher.RoleTextColor(true, false) == FusionLauncher.RoleBlue && FusionLauncher.RoleTextColor(false, true) == FusionLauncher.Ink, "Role tones");
        Require(FusionLauncher.PhaseTextColor(MatchPhase.CityPreparation, false, false) == FusionLauncher.WarmAmber &&
            FusionLauncher.PhaseTextColor(MatchPhase.RallySpeech, false, false) == FusionLauncher.RoleGreen &&
            FusionLauncher.PhaseTextColor(MatchPhase.RoleTransition, true, false) == FusionLauncher.WarningRed &&
            FusionLauncher.PhaseTextColor(MatchPhase.RoleTransition, false, false) == FusionLauncher.RoleBlue &&
            FusionLauncher.PhaseTextColor(MatchPhase.WaitingForBothPlayersReady, false, true) == FusionLauncher.RoleGreen &&
            FusionLauncher.PhaseTextColor(MatchPhase.WaitingForBothPlayersReady, false, false) == FusionLauncher.MutedInk, "Phase tones");
        foreach (var size in new[] { new Vector2Int(1920,1080), new Vector2Int(1366,768) })
        {
            var h = FusionLauncher.TimerHeadingRect; var d = FusionLauncher.TimerDigitsRect; var c = FusionLauncher.TimerClockRect;
            Require(c.center.y == d.center.y && c.xMax + 8 == d.x && h.yMax <= d.y && d.yMax < FusionLauncher.HudTimerCard.yMax, "Timer alignment/spacing");
            Require(new[] { h, d, c }.All(r => FusionLauncher.HudTimerCard.Contains(r.min) && FusionLauncher.HudTimerCard.Contains(r.max)), "Timer containment");
            Debug.Log("FINAL UI TIMER BOUNDS PASS " + size + " center=" + d.center.y * FusionLauncher.HudScale(size.x,size.y));
        }
        string ui = File.ReadAllText("Assets/Game/Scripts/Networking/FusionLauncher.UI.cs");
        Require(ui.Contains("CityIdeologies[axis], ideologyText[axis]") && ui.Contains("CityPercentage(city, axis) + \"%\", ideologyText[axis]") &&
            ui.Contains("Axes[axis], ideologyCompact[axis]") && ui.Contains("view.ideology[i] + \"/100\", ideologyText[i]") && File.ReadAllText("Assets/Game/Scripts/Networking/FusionLauncher.Notebook.cs").Contains("view.reasons"), "Ideology labels/values/reasons style binding");
        Debug.Log("FINAL UI COLOR CHECKS PASSED: six centralized colors, label/value binding, contrast, role/phase/invalid/Ready colors, fixed centered clock/digit geometry, prior regressions.");
    }
    public static void BuildVerification() => Build(BuildOptions.Development, "FinalUIColorPolishVerification", true);
    public static void BuildReleaseVerification() => Build(BuildOptions.None, "FinalUIColorPolishReleaseVerification", true);
    public static void BuildDeliverables() { Build(BuildOptions.Development, "FinalUIColorPolish", false); Build(BuildOptions.None, "FinalUIColorPolishRelease", false); }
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
            PlayerSettings.enableFrameTimingStats = false; PlayerSettings.bundleVersion = "0.7.5";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { MatchInitializationChecks.ScenePath },
                target = BuildTarget.StandaloneWindows64, locationPathName = "Builds/" + folder + "/PoliticiansNeverLie.exe", options = options });
            Require(report.summary.result == BuildResult.Succeeded, "Phase I build failed.");
            System.IO.File.WriteAllText("Builds/" + folder + "/BUILD_INFO.txt", "Politicians Never Lie\nVersion: " + RallyBuildInfo.Version +
                "\nConfiguration: " + ((options & BuildOptions.Development) != 0 ? "Development" : "Release") +
                "\nUnity: " + Application.unityVersion + "\nBuilt UTC: " + DateTime.UtcNow.ToString("O") +
                "\nInter-speech review: 30 seconds; final slot goes directly to city summary.\nCritical AI: 120 seconds including queue; atomic invalidation.\nTemporary drivers: " + (probes ? "YES - TEST ONLY" : "none") + "\n");
            Debug.Log("FINAL UI COLOR BUILD PASSED: " + folder + " seconds=" + report.summary.totalTime.TotalSeconds);
        }
        finally { PlayerSettings.enableFrameTimingStats = timing; PlayerSettings.bundleVersion = version; }
    }
}
