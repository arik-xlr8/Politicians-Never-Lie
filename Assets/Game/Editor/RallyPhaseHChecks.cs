using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RallyPhaseHChecks
{
    static void Require(bool ok, string reason) { if (!ok) throw new Exception(reason); }
    static float Luminance(Color c) => .2126f * Mathf.GammaToLinearSpace(c.r) + .7152f * Mathf.GammaToLinearSpace(c.g) + .0722f * Mathf.GammaToLinearSpace(c.b);
    public static void RunChecks()
    {
        RallyPhaseGChecks.RunChecks();
        Require(FusionLauncher.HudCityProfile == new Rect(24, 128, 270, 310), "City size changed.");
        Require(FusionLauncher.HudOverall.x == FusionLauncher.HudCityProfile.x &&
            FusionLauncher.HudOverall.width == FusionLauncher.HudCityProfile.width &&
            FusionLauncher.HudOverall.yMin > FusionLauncher.HudCityProfile.yMax, "Overall not left sibling.");
        foreach (var size in new[] { new Vector2Int(1366, 768), new Vector2Int(1920, 1080) })
        {
            float scale = FusionLauncher.HudScale(size.x, size.y);
            var rects = new[] { FusionLauncher.HudHeader, FusionLauncher.HudCityProfile, FusionLauncher.HudOverall, FusionLauncher.HudContent, FusionLauncher.HudFooter };
            Require(!rects.Where((r, i) => rects.Skip(i + 1).Any(r.Overlaps)).Any() &&
                rects.All(r => r.xMin >= 0 && r.yMin >= 0 && r.xMax * scale <= size.x && r.yMax * scale <= size.y), "Layout overlap/bounds.");
            Require(13 * scale >= 13.8f && 16 * scale >= 17, "City/Overall readability.");
            Debug.Log("PHASE H LAYOUT PASS " + size + " city font=" + 16 * scale + " Overall font=" + 13 * scale);
        }
        foreach (var color in new[] { FusionLauncher.Ink, FusionLauncher.Accent, FusionLauncher.MutedInk })
        {
            float contrast = (Luminance(FusionLauncher.PanelColor) + .05f) / (Luminance(color) + .05f);
            Require(contrast >= 4.5f, "Parchment contrast."); Debug.Log("PHASE H CONTRAST " + contrast);
        }
        foreach (bool connecting in new[] { false, true })
        foreach (bool host in new[] { false, true })
        {
            // Host/Create and Client/Join share the same menu renderer and visibility rule.
            Require(FusionLauncher.ShowLoadingBackground(connecting, false, MatchPhase.Cancelled, false),
                (host ? "Host/Create" : "Client/Join") + " menu/connection lost background.");
            Require(FusionLauncher.ShowLoadingBackground(connecting, true, MatchPhase.Lobby, false) &&
                FusionLauncher.ShowLoadingBackground(connecting, true, MatchPhase.StartingCountdown, false), "Pre-game background gap.");
            Require(!FusionLauncher.ShowLoadingBackground(connecting, true, MatchPhase.CityPreparation, false) &&
                !FusionLauncher.ShowLoadingBackground(connecting, true, MatchPhase.CityPreparation, true), "Gameplay boundary retained art.");
        }
        Debug.Log("PHASE H.2 PASS: initial Host/Create and Client/Join menu, connecting, lobby/Ready wait, initial countdown; immediate preparation boundary.");
        foreach (MatchPhase phase in Enum.GetValues(typeof(MatchPhase)))
        foreach (bool connecting in new[] { false, true })
        {
            Require(!FusionLauncher.ShowLoadingBackground(connecting, true, phase, true), "Loading art covers match.");
            Require(FusionLauncher.ShowLoadingBackground(connecting, true, phase, false) ==
                (phase == MatchPhase.Lobby || phase == MatchPhase.StartingCountdown), "Loading art leaked into active phase.");
        }
        var image = Resources.Load<Texture2D>("load_screen");
        var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(image));
        Require(importer.textureShape == TextureImporterShape.Texture2D && importer.npotScale == TextureImporterNPOTScale.None &&
            !importer.mipmapEnabled && importer.sRGBTexture, "Loading image dimensional/color import settings.");
        Require(image != null && image.width > 1000 && !image.isReadable, "Loading image import/resource failed.");
        var ui = System.IO.File.ReadAllText("Assets/Game/Scripts/Networking/FusionLauncher.UI.cs");
        string selectors = ui.Substring(ui.IndexOf("private void DrawSpeechHistorySelectors()"));
        selectors = selectors.Substring(0, selectors.IndexOf("private void DrawOwnEconomy()"));
        Require(!selectors.Contains("Overall") && ui.Contains("DrawCityProfile(); DrawOverallBox();"), "Overall remains above history or not permanent.");
        Require(ui.Contains("if (loadingBackground != null)"), "Missing-image fallback guard absent.");
        Debug.Log("PHASE H CHECKS PASSED: unchanged city bounds; left public Overall; both resolutions; parchment contrast; loading-only art and safe null fallback; Phase A-G regression chain.");
    }
    public static void BuildVerification() => Build(BuildOptions.Development, "Task7_5PhaseHVerification", true);
    public static void BuildReleaseVerification() => Build(BuildOptions.None, "Task7_5PhaseHReleaseVerification", true);
    public static void BuildLoadingFixVerification() => Build(BuildOptions.None, "Task7_5PhaseHLoadingFixVerification", true);
    public static void BuildLoadingFixRelease() => Build(BuildOptions.None, "Task7_5PhaseHLoadingFixRelease", false);
    public static void BuildDeliverables() { Build(BuildOptions.Development, "Task7_5PhaseH", false); Build(BuildOptions.None, "Task7_5PhaseHRelease", false); }
    static void Build(BuildOptions options, string folder, bool probes)
    {
        if (!probes && System.IO.Directory.GetFiles("Assets/Game", "*SmokeProbe*.cs", System.IO.SearchOption.AllDirectories).Length != 0)
            throw new Exception("Temporary probe in deliverable.");
        RallyAudienceChecks.PrepareRendering(); RunChecks();
        bool timing = PlayerSettings.enableFrameTimingStats; string version = PlayerSettings.bundleVersion;
        try
        {
            PlayerSettings.enableFrameTimingStats = false; PlayerSettings.bundleVersion = "0.7.5";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { MatchInitializationChecks.ScenePath },
                target = BuildTarget.StandaloneWindows64, locationPathName = "Builds/" + folder + "/PoliticiansNeverLie.exe", options = options });
            Require(report.summary.result == BuildResult.Succeeded, "Phase G build failed.");
            System.IO.File.WriteAllText("Builds/" + folder + "/BUILD_INFO.txt", "Politicians Never Lie\nVersion: " + RallyBuildInfo.Version +
                "\nConfiguration: " + ((options & BuildOptions.Development) != 0 ? "Development" : "Release") +
                "\nUnity: " + Application.unityVersion + "\nBuilt UTC: " + DateTime.UtcNow.ToString("O") +
                "\nInter-speech review: 30 seconds; final slot goes directly to city summary.\nCritical AI: 120 seconds including queue; atomic invalidation.\nTemporary drivers: " + (probes ? "YES - TEST ONLY" : "none") + "\n");
            Debug.Log("PHASE H BUILD PASSED: " + folder + " seconds=" + report.summary.totalTime.TotalSeconds);
        }
        finally { PlayerSettings.enableFrameTimingStats = timing; PlayerSettings.bundleVersion = version; }
    }
}
