using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RallyPhaseIChecks
{
    static void Require(bool ok, string reason) { if (!ok) throw new Exception(reason); }
    static string Hash(string path) { using (var hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant(); }
    static float Luminance(Color c) => .2126f * Mathf.GammaToLinearSpace(c.r) + .7152f * Mathf.GammaToLinearSpace(c.g) + .0722f * Mathf.GammaToLinearSpace(c.b);
    public static void RunChecks()
    {
        RallyPhaseHChecks.RunChecks();
        Require(FusionLauncher.PanelColor == Color.white && FusionLauncher.PanelRadius == 8 && FusionLauncher.ControlRadius == 6, "Modern surface/radii changed.");
        foreach (var background in new[] { FusionLauncher.PanelColor, FusionLauncher.MainBackground, FusionLauncher.SecondaryPanel })
        foreach (var ink in new[] { FusionLauncher.Ink, FusionLauncher.MutedInk, FusionLauncher.Accent })
        {
            float contrast = (Luminance(background) + .05f) / (Luminance(ink) + .05f);
            Require(contrast >= 4.5f, "Modern palette contrast below 4.5:1");
            Debug.Log("PHASE I CONTRAST " + contrast);
        }
        var args = Environment.GetCommandLineArgs(); int index = Array.IndexOf(args, "-phaseISourceImage");
        string source = index >= 0 ? args[index + 1] : "load_screen.jfif";
        string imported = "Assets/Game/Resources/load_screen.jpg";
        Require(File.Exists(source), "Approved root image missing: " + Path.GetFullPath(source));
        Require(Hash(source) == Hash(imported), "Replacement image differs from approved source.");
        Require(!File.Exists("Assets/Game/Resources/load_screen.png"), "Old PNG duplicate remains.");
        var matches = AssetDatabase.FindAssets("load_screen t:Texture2D", new[] { "Assets/Game/Resources" });
        Require(matches.Length == 1 && AssetDatabase.GetAssetPath(Resources.Load<Texture2D>("load_screen")) == imported, "Ambiguous/stale resource lookup.");
        var image = Resources.Load<Texture2D>("load_screen");
        Require(image.width == 2752 && image.height == 1536, "Replacement image downsampled/distorted.");
        var ui = File.ReadAllText("Assets/Game/Scripts/Networking/FusionLauncher.UI.cs");
        Require(!ui.Contains("parchment") && !ui.Contains("var paper") && !ui.Contains(".91f, .84f, .69f") &&
            ui.Contains("GUI.color = Color.white; GUI.DrawTexture(rect, loadingBackground"), "Old theme or image tint remains.");
        Debug.Log("PHASE I IMAGE PASS: " + Path.GetFullPath(source) + " -> " + imported + " SHA256=" + Hash(imported) + " dimensions=" + image.width + "x" + image.height);
        Debug.Log("PHASE I CHECKS PASSED: modern palette, contrast, subtle radii, unchanged layout/input/privacy/timing, exactly one replacement resource with matching bytes.");
    }
    public static void BuildVerification() => Build(BuildOptions.Development, "Task7_5PhaseIVerification", true);
    public static void BuildReleaseVerification() => Build(BuildOptions.None, "Task7_5PhaseIReleaseVerification", true);
    public static void BuildDeliverables() { Build(BuildOptions.Development, "Task7_5PhaseI", false); Build(BuildOptions.None, "Task7_5PhaseIRelease", false); }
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
            Debug.Log("PHASE I BUILD PASSED: " + folder + " seconds=" + report.summary.totalTime.TotalSeconds);
        }
        finally { PlayerSettings.enableFrameTimingStats = timing; PlayerSettings.bundleVersion = version; }
    }
}
