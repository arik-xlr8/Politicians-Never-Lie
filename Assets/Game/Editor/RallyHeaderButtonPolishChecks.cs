using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RallyHeaderButtonPolishChecks
{
    static void Require(bool ok, string reason) { if (!ok) throw new Exception(reason); }
    static string Hash(string path) { using (var hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant(); }
    static float Luminance(Color c) => .2126f * Mathf.GammaToLinearSpace(c.r) + .7152f * Mathf.GammaToLinearSpace(c.g) + .0722f * Mathf.GammaToLinearSpace(c.b);
    public static void RunChecks()
    {
        RallyPhaseIChecks.RunChecks();
        var cards = new[] { FusionLauncher.HudCityCard, FusionLauncher.HudRoleCard, FusionLauncher.HudTimerCard };
        foreach (var size in new[] { new Vector2Int(1366, 768), new Vector2Int(1920, 1080) })
        {
            float scale = FusionLauncher.HudScale(size.x, size.y);
            Require(cards.All(r => r.yMax < FusionLauncher.HudCityProfile.yMin && r.xMax * scale <= size.x), "Header bounds");
            Require(!cards.Where((r, i) => cards.Skip(i + 1).Any(r.Overlaps)).Any(), "Header overlap");
            Require(cards[1].xMin - cards[0].xMax == 16 && cards[2].xMin - cards[1].xMax >= 300, "Independent left group/right timer gap");
            Debug.Log("HEADER POLISH LAYOUT PASS " + size + " left gap=" + 16 * scale + " group gap=" + 346 * scale);
        }
        foreach (var pair in new[] { (FusionLauncher.BlueButtonColors, Color.white), (FusionLauncher.TealButtonColors, Color.white), (FusionLauncher.CloseButtonColors, Color.white), (FusionLauncher.CoralButtonColors, FusionLauncher.Ink) })
        foreach (var background in pair.Item1)
        {
            float a = Luminance(background), b = Luminance(pair.Item2);
            float contrast = (Mathf.Max(a, b) + .05f) / (Mathf.Min(a, b) + .05f);
            Require(contrast >= 4.5f, "Button state contrast");
            Debug.Log("HEADER POLISH BUTTON CONTRAST " + contrast);
        }
        Require(1.05f / (Luminance(FusionLauncher.CityBlue) + .05f) >= 4.5f, "City name contrast");
        Require(FusionLauncher.ButtonTone("create-room") == 1 && FusionLauncher.ButtonTone("join-room") == 1 &&
            FusionLauncher.ButtonTone("lobby-ready") == 2 && FusionLauncher.ButtonTone("city-ready") == 2 &&
            FusionLauncher.ButtonTone("end-speech") == 3 && FusionLauncher.ButtonTone("retry-ai") == 3 &&
            FusionLauncher.ButtonTone("leave-session") == 5 && FusionLauncher.ButtonTone("history-city-0") == 3, "Purpose palette mapping");
        string ui = File.ReadAllText("Assets/Game/Scripts/Networking/FusionLauncher.UI.cs");
        Require(!ui.Contains("Card(HudHeader)") && !ui.Contains("Surface(HudHeader)"), "Continuous header still drawn");
        Require(ui.Contains("match.SpeechDeadline : match.PhaseTimer") && ui.Contains("clock.RemainingTime(runner)"), "Synchronized clock source changed");
        Debug.Log("HEADER POLISH CHECKS PASSED: three independent cards, responsive bounds, semantic action colors, enabled-state contrast, original synchronized timer.");
    }
    public static void BuildVerification() => Build(BuildOptions.Development, "UIHeaderButtonPolishVerification", true);
    public static void BuildReleaseVerification() => Build(BuildOptions.None, "UIHeaderButtonPolishReleaseVerification", true);
    public static void BuildDeliverables() { Build(BuildOptions.Development, "UIHeaderButtonPolish", false); Build(BuildOptions.None, "UIHeaderButtonPolishRelease", false); }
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
            Debug.Log("HEADER POLISH BUILD PASSED: " + folder + " seconds=" + report.summary.totalTime.TotalSeconds);
        }
        finally { PlayerSettings.enableFrameTimingStats = timing; PlayerSettings.bundleVersion = version; }
    }
}
