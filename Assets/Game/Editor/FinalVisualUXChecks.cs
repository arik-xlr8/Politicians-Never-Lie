using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class FinalVisualUXChecks
{
    static void Require(bool value, string message) { if (!value) throw new Exception(message); }
    public static void PackageA()
    {
        RallyVisualPhase2Build.RunChecks();
        foreach (int city in Enumerable.Range(0, MatchCityGenerator.CityCount)) foreach (int slot in Enumerable.Range(0, MatchController.SpeechesPerCity))
        foreach (bool partial in new[] { false, true })
        {
            var view = new RallyEvaluationView { city = city, speech = slot, text = "Çığ İpek / " + city + "/" + slot + "\n" + new string('ş', 20000), partialTranscript = partial };
            string value = FusionLauncher.SpeechDetailText(view, true);
            Require(value.EndsWith(view.text) && value.Contains(partial ? "KISMİ" : "ONAYLANMIŞ"), "Transcript truncated or mislabelled");
        }
        Require(FusionLauncher.SpeechDetailText(new RallyEvaluationView(), true).Contains("Algılanmış bir konuşma"), "Missing transcript fabricated");
        foreach (var size in new[] { new Vector2Int(1366, 768), new Vector2Int(1920,1080) })
        {
            float scale = FusionLauncher.HudScale(size.x,size.y);
            Require(FusionLauncher.HudTimerCard.width <= 150 && FusionLauncher.HudTimerCard.yMax < FusionLauncher.HudCityProfile.yMin, "Timer not compact or overlaps");
            Require(FusionLauncher.DetailRect.xMax * scale < size.x && FusionLauncher.DetailRect.yMax * scale < size.y, "Modal out of bounds");
        }
        string controls = File.ReadAllText("Assets/Game/Scripts/Networking/FusionLauncher.cs");
        Require(controls.IndexOf("if (DetailOpen)") < controls.IndexOf("Keyboard.current.eKey.wasPressedThisFrame"), "Modal does not gate E/input");
        string ui = File.ReadAllText("Assets/Game/Scripts/Networking/FusionLauncher.UI.cs");
        Require(ui.Contains("GUI.enabled = oldEnabled && !DetailOpen") && ui.Contains("DrawNotebook();") && ui.Contains("OpenSpeechDetail(true)"), "Notebook/modal integration absent");
        Debug.Log("FINAL UX PACKAGE A PASS: 60 full/partial long Turkish transcripts, null fallback, compact timer/modal geometry at both resolutions, modal input gates, prior gameplay regressions.");
    }
    public static void PreparePackageB()
    {
        RallyVisualPhase1Build.PrepareAssets();
        AssetDatabase.ImportAsset("Assets/Game/Resources/load_screen.png", ImportAssetOptions.ForceUpdate);
        PackageA(); PackageB();
    }
    public static void PackageB()
    {
        RallyVisualPhase1Build.CheckVisualAssets();
        string source = File.ReadAllText("Assets/Game/Editor/RallyVisualPhase1Assets.cs");
        Require(!source.Contains("Square fence") && !source.Contains("Crowd barrier"), "Visible enclosure remains");
        var art=AssetDatabase.LoadAssetAtPath<GameObject>(RallyVisualPhase1Build.DressingPath);
        Require(art.GetComponentsInChildren<Renderer>().Length < 16, "Decor not batched");
        Require(File.ReadAllBytes("Assets/Game/Resources/load_screen.png").SequenceEqual(File.ReadAllBytes(Environment.GetCommandLineArgs()[Array.IndexOf(Environment.GetCommandLineArgs(),"-phaseISourceImage")+1])), "Stale background");
        Debug.Log("FINAL UX PACKAGE B PASS: current PNG, safe loading gates, no decorative fences/colliders, combined varied city geometry.");
    }
    public static void PackageC()
    {
        PackageA(); PackageB(); RallyVisualPhase3Build.RunVisualChecks();
        Require(!FinaleShotPresentation.FlashVisible(.99f) && FinaleShotPresentation.FlashVisible(1) && !FinaleShotPresentation.FlashVisible(1.10f), "Muzzle interval");
        Require(!FinaleShotPresentation.ImpactVisible(1) && FinaleShotPresentation.ImpactVisible(1.10f) && !FinaleShotPresentation.ImpactVisible(1.51f), "Impact persists");
        Require(WarehouseFallPresentation.BackAngle(1)==0 && WarehouseFallPresentation.BackAngle(1.8f)>30 && WarehouseFallPresentation.BackAngle(3)==90, "Fall remains down");
        string source=File.ReadAllText("Assets/Game/Scripts/Presentation/FinaleShotPresentation.cs");
        foreach(string forbidden in new[]{"RPC_","PartyCredits","Overall","ElectionResults","Microphone","Damage"})Require(!source.Contains(forbidden),"Shot changes gameplay");
        Require(source.Contains("epoch!=lastEpoch") && source.Contains("RestoreAvatar()"), "Repeat/lifecycle guard absent");
        Debug.Log("FINAL UX PACKAGE C PASS: bounded shot/impact/reaction, single epoch, no scoring/voice/authority changes; prior Task1-9B regressions.");
    }
    public static void BuildVerification() => Build("FinalVisualUXVerification", BuildOptions.Development, true);
    public static void BuildDeliverables() { Build("FinalVisualUX", BuildOptions.Development, false); Build("FinalVisualUXRelease", BuildOptions.None, false); }
    static void Build(string folder, BuildOptions options, bool probes)
    {
        if (!probes && Directory.GetFiles("Assets/Game", "*SmokeProbe*.cs", SearchOption.AllDirectories).Length != 0) throw new Exception("Temporary driver in deliverable");
        RallyAudienceChecks.PrepareRendering(); PackageC();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { MatchInitializationChecks.ScenePath }, target = BuildTarget.StandaloneWindows64, locationPathName = "Builds/" + folder + "/PoliticiansNeverLie.exe", options = options });
        Require(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded, "Build failed");
        File.WriteAllText("Builds/" + folder + "/BUILD_INFO.txt", RallyBuildInfo.Version + " / " + ((options & BuildOptions.Development) != 0 ? "Development" : "Release") + "\nTemporary drivers: " + probes + "\nUTC " + DateTime.UtcNow.ToString("O"));
        Debug.Log("FINAL UX BUILD PASS " + folder + " seconds=" + report.summary.totalTime.TotalSeconds);
    }
}
