using System;
using System.IO;
using System.Linq;
using Fusion;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static partial class RallyVisualPhase2Build
{
    private static void Require(bool ok, string reason) { if (!ok) throw new Exception(reason); }
    public static void RunChecks()
    {
        RallyWarehouseChecks.RunChecks(); RallyVisualPhase1Build.CheckVisualAssets();
        int samples = 0;
        foreach (int population in new[] { 10000, 50000, 100000 })
        for (int percent = 0; percent <= 100; percent++)
        {
            int counted = population * percent / 100;
            var votes = new ElectionReportedVotes { First = counted / 3, Second = counted - counted / 3, Counted = counted };
            // Unrevealed records intentionally contain tempting values: they must never be shown.
            var hidden = new ElectionFinalResult { Population = population, FinalFirst = 987654321, FinalSecond = 123456789 };
            var view = ElectionTelevisionState.Format("\u0130zmir", population, "\u00c7a\u011fr\u0131", "\u0130pek", votes, hidden, "COUNT", 0, 0);
            Require(view.FirstVotes == votes.First && view.SecondVotes == votes.Second && view.Counted == counted && Mathf.Abs(view.Fraction - percent / 100f) < .0001f, "TV changed reported ballots");
            Require(!view.First.Contains("987") && !view.Second.Contains("123,456"), "TV leaked unrevealed record"); samples++;
        }
        var final = new ElectionFinalResult { Revealed = true, Population = 10000, FinalFirst = 6000, FinalSecond = 4000, Winner = PlayerRef.FromIndex(0) };
        var revealed = ElectionTelevisionState.Format("Konya", 10000, "A", "B", default, final, "FINAL", 1, 0);
        Require(revealed.FirstVotes == 6000 && revealed.SecondVotes == 4000 && revealed.Counted == 10000 && revealed.Fraction == 1, "TV failed authorized final switch");
        for (int current = 0; current < MatchCityGenerator.CityCount; current++) for (int index = current + 1; index < MatchCityGenerator.CityCount; index++)
            Require(ElectionTelevisionState.CityStatus(index, current, final, "SECRET WINNER") == "AÇIKLANMADI", "TV exposed future city");
        final.Winner = PlayerRef.None;
        Require(ElectionTelevisionState.CityStatus(0, 0, final, "") == "EŞİTLİK KONUŞMASI", "TV declared winner before runoff");
        var room = AssetDatabase.LoadAssetAtPath<GameObject>(RoomPath); Require(room != null, "Room missing");
        Require(room.GetComponentsInChildren<NetworkBehaviour>(true).Length == 0 && room.GetComponentsInChildren<NetworkObject>(true).Length == 0, "Networked decoration");
        Require(room.GetComponentsInChildren<Collider>(true).Length == 0 && room.GetComponentsInChildren<Camera>(true).Length == 0 && room.GetComponentsInChildren<Animator>(true).Length == 0, "Visual room introduced collision/camera/animation system");
        Require(room.GetComponentsInChildren<Light>().Length == 1 && room.GetComponentInChildren<Light>().shadows == LightShadows.None, "Unexpected lighting cost");
        Require(room.GetComponentInChildren<Canvas>().renderMode == RenderMode.WorldSpace && room.GetComponentsInChildren<GraphicRaycaster>().Length == 0, "TV consumes FPS/UI input");
        foreach (var text in room.GetComponentsInChildren<Text>()) Require(!text.supportRichText && !text.raycastTarget && text.font != null, "Unsafe or missing TV text");
        var presenter = room.GetComponent<ElectionRoomPresentation>(); Require(presenter.Handsets.Length == 2 && presenter.Handsets.All(t => t != null && t.name == "Phone Handset"), "Imported separate receivers missing");
        foreach (var renderer in room.GetComponentsInChildren<Renderer>()) foreach (var mat in renderer.sharedMaterials) Require(mat != null && mat.shader != null && mat.shader.isSupported, "Missing material");
        Require(File.ReadAllText("Assets/Game/Scripts/Networking/FusionLauncher.UI.cs").Contains("match.InElectionRoom && !electionUiHidden && !gameplayCaptured) DrawElectionCard()"), "Approved FPS TV visibility gate missing");
        string source = File.ReadAllText("Assets/Game/Scripts/Presentation/ElectionTelevisionState.cs");
        foreach (string forbidden in new[] { "cityVoteSnapshots", "phoneLedger", "OwnPartyCredits", "OwnPhonePurchased", "adjustedCityResults", "politicalProgress" }) Require(!source.Contains(forbidden), "TV reads private data");
        Debug.Log("VISUAL2 CHECKS PASS: " + samples + " partial-count cases; zero-count, revealed final, future poisoned records, unresolved tie; noninteractive camera-free TV; two real handset meshes; no new colliders/network objects; one shadowless light.");
    }
    public static void BuildVerification() => Build("VisualPhase2Verification", BuildOptions.Development, true);
    public static void BuildDeliverables() { Build("VisualPhase2", BuildOptions.Development, false); Build("VisualPhase2Release", BuildOptions.None, false); }
    private static void Build(string folder, BuildOptions options, bool probes)
    {
        if (!probes) Require(Directory.GetFiles("Assets/Game", "*SmokeProbe*.cs", SearchOption.AllDirectories).Length == 0, "Temporary driver in deliverable");
        RallyAudienceChecks.PrepareRendering(); RunChecks();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { MatchInitializationChecks.ScenePath }, target = BuildTarget.StandaloneWindows64, locationPathName = "Builds/" + folder + "/PoliticiansNeverLie.exe", options = options });
        Require(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded, "Build failed");
        File.WriteAllText("Builds/" + folder + "/BUILD_INFO.txt", "Politicians Never Lie / " + RallyBuildInfo.Version + " / " + options + "\nTemporary drivers: " + probes + "\nUnity " + Application.unityVersion + "\nBuilt UTC " + DateTime.UtcNow.ToString("O"));
        Debug.Log("VISUAL2 BUILD PASS " + folder + " seconds=" + report.summary.totalTime.TotalSeconds);
    }
}
