using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RallyPlayerNamesChecks
{
    static void Require(bool ok, string reason) { if (!ok) throw new Exception(reason); }
    static string Hash(string path) { using (var hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant(); }
    static float Luminance(Color c) => .2126f * Mathf.GammaToLinearSpace(c.r) + .7152f * Mathf.GammaToLinearSpace(c.g) + .0722f * Mathf.GammaToLinearSpace(c.b);
    public static void RunChecks()
    {
        RallyHeaderButtonPolishChecks.RunChecks();
        foreach (var input in new[] { "  Ali  ", "\u00e7\u011f\u0131\u0130\u00f6\u015f\u00fc", "I\u0307pek", new string('W', 20), "Anne-Marie", "O'Neil" })
            Require(RallyDisplayName.TryNormalize(input, out var name, out _) && name.Length >= 2 && name.Length <= 20, "Valid name rejected");
        Require(RallyDisplayName.TryNormalize("  I\u0307pek  ", out var normalized, out _) && normalized == "\u0130pek", "NFC/trim");
        foreach (var input in new[] { "", " ", "A", new string('W', 21), "<b>Ali</b>", "Ada[2]", "a\nb", "a\u202eb", "a\u200bb", "a\ud800b", "--", "\ud83d\ude00" })
            Require(!RallyDisplayName.TryNormalize(input, out _, out _), "Malformed/spoofable name accepted");
        Require(RallyDisplayName.Label("Ada", 1) == "Ada" && RallyDisplayName.Label("Ada", 2) == "Ada", "Cosmetic numeric suffix remains");
        var rpc = typeof(MatchController).GetMethod("RPC_SubmitDisplayName", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        Require(rpc.GetParameters().Length == 2 && rpc.GetParameters()[1].ParameterType == typeof(Fusion.RpcInfo) &&
            !rpc.GetParameters().Any(p => p.ParameterType == typeof(Fusion.PlayerRef)), "Client-selected name identity");
        var attr = (Fusion.RpcAttribute)Attribute.GetCustomAttribute(rpc, typeof(Fusion.RpcAttribute));
        Require(attr != null && attr.Targets == Fusion.RpcTargets.StateAuthority && attr.HostMode == Fusion.RpcHostMode.SourceIsHostPlayer, "Name RPC authority");
        string source = File.ReadAllText("Assets/Game/Scripts/Networking/MatchController.Names.cs");
        Require(source.Contains("HasDisplayName(info.Source)") && source.Contains("Runner.ActivePlayers.Contains(info.Source)") &&
            source.Contains("Phase != MatchPhase.Lobby"), "Name immutability/membership/phase guard");
        var ui = File.ReadAllText("Assets/Game/Scripts/Networking/FusionLauncher.UI.cs");
        Require(ui.Contains("\"Oyuncu Adı\"") && ui.Contains("hudSkin.textField.richText = false") && ui.Contains("GUILayout.Width(size.x)"), "Name input or compact sizing absent");
        Debug.Log("PLAYER NAMES CHECKS PASSED: Unicode/NFC/trim, 2-20 limit, markup/control rejection, duplicate badges, authenticated-source-only RPC, immutable roster guards, compact button sizing; existing gameplay checks.");
    }
    public static void BuildVerification() => Build(BuildOptions.Development, "PlayerNamesCompactVerification", true);
    public static void BuildReleaseVerification() => Build(BuildOptions.None, "PlayerNamesCompactReleaseVerification", true);
    public static void BuildDeliverables() { Build(BuildOptions.Development, "PlayerNamesCompact", false); Build(BuildOptions.None, "PlayerNamesCompactRelease", false); }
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
            Debug.Log("PLAYER NAMES BUILD PASSED: " + folder + " seconds=" + report.summary.totalTime.TotalSeconds);
        }
        finally { PlayerSettings.enableFrameTimingStats = timing; PlayerSettings.bundleVersion = version; }
    }
}
