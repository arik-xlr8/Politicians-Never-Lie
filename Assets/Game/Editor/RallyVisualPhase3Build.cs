using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static partial class RallyVisualPhase3Build
{
    public const string Factory = "Assets/Game/Art/ThirdParty/Kenney/kenney_factory-kit_3.0/Models/FBX format/";
    public const string City = RallyVisualPhase1Build.City;
    public const string Art = "Assets/Game/Art/Prefabs/Finale/";
    public const string Materials = "Assets/Game/Art/Materials/Finale/";
    public static void Inspect()
    {
        var paths = new[] { "floor-large", "structure-wall", "structure-window", "structure-yellow-tall", "box-large", "machine-fortified", "machine-connection-pipe", "pipe-large-long", "conveyor", "robot-arm-a", "door-wide-closed" }.Select(n => Factory + n + ".fbx")
            .Concat(new[] { "building-a", "building-c", "building-g", "building-k" }.Select(n => City + n + ".fbx"));
        foreach (var path in paths)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (source == null) throw new Exception("Missing " + path);
            var go = UnityEngine.Object.Instantiate(source); var renderers = go.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds; foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            Debug.Log("VISUAL3 ASSET " + path + " bounds=" + bounds + " colliders=" + go.GetComponentsInChildren<Collider>().Length);
            foreach (var r in renderers) Debug.Log("VISUAL3 MESH " + r.name + " vertices=" + r.GetComponent<MeshFilter>()?.sharedMesh.vertexCount + " materials=" + string.Join(";", r.sharedMaterials.Select(m => m.name + ":" + m.shader.name + ":" + m.mainTexture?.name)));
            UnityEngine.Object.DestroyImmediate(go);
        }
        var data = AssetDatabase.LoadAssetAtPath<RallyCrowdModels>(RallyVisualPhase1Build.DataPath);
        if (data == null || !data.Valid) throw new Exception("Existing baked people unavailable");
        Debug.Log("VISUAL3 PEOPLE: " + string.Join(", ", data.sources) + "; existing idle/wave baked assets valid; no rebake required.");
    }
    public static void BuildBaseline() => Build("VisualPhase3Baseline", BuildOptions.Development, true);
    public static void PrepareAndBuildVerification() { PrepareAssets(); BuildVerification(); }
    public static void BuildVerification() => Build("VisualPhase3Verification", BuildOptions.Development, true);
    public static void BuildDeliverables() { Build("VisualPhase3", BuildOptions.Development, false); Build("VisualPhase3Release", BuildOptions.None, false); }
    private static void Build(string folder, BuildOptions options, bool probes)
    {
        if (!probes && Directory.GetFiles("Assets/Game", "*SmokeProbe*.cs", SearchOption.AllDirectories).Length != 0) throw new Exception("Temporary driver in deliverable");
        RallyAudienceChecks.PrepareRendering(); RallyVisualPhase2Build.RunChecks();
        if (folder != "VisualPhase3Baseline") RunVisualChecks();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { MatchInitializationChecks.ScenePath }, target = BuildTarget.StandaloneWindows64, locationPathName = "Builds/" + folder + "/PoliticiansNeverLie.exe", options = options });
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new Exception("Build failed");
        File.WriteAllText("Builds/" + folder + "/BUILD_INFO.txt", "Politicians Never Lie / " + RallyBuildInfo.Version + " / " + options + "\nTemporary drivers: " + probes + "\nUnity " + Application.unityVersion + "\nBuilt UTC " + DateTime.UtcNow.ToString("O"));
        Debug.Log("VISUAL3 BUILD PASS " + folder + " seconds=" + report.summary.totalTime.TotalSeconds);
    }
}
