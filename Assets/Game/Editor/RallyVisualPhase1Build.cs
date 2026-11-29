using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static partial class RallyVisualPhase1Build
{
    public const string People="Assets/DavidJalbert/LowPolyPeople/";
    public const string City="Assets/Game/Art/ThirdParty/Kenney/kenney_city-kit-commercial_2.1/Models/FBX format/";
    public static void Inspect()
    {
        foreach(var path in new[]{People+"Prefabs/normal man a.prefab",People+"Prefabs/stout woman b.prefab",City+"building-a.fbx",City+"building-c.fbx",City+"building-g.fbx",City+"building-k.fbx",City+"detail-parasol-a.fbx"})
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(prefab==null)throw new Exception("Missing "+path);
            var go=UnityEngine.Object.Instantiate(prefab);
            var renderers=go.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var v in renderers)bounds.Encapsulate(v.bounds);
            Debug.Log("VISUAL ASSET "+path+" bounds="+bounds+" renderers="+renderers.Length+" animators="+go.GetComponentsInChildren<Animator>().Length);
            foreach(var renderer in renderers)
            {
                var mesh=renderer is SkinnedMeshRenderer sk?sk.sharedMesh:renderer.GetComponent<MeshFilter>()?.sharedMesh;
                Debug.Log("MESH "+renderer.name+" verts="+mesh?.vertexCount+" submeshes="+mesh?.subMeshCount+" mats="+string.Join(",",renderer.sharedMaterials.Select(m=>m==null?"NULL":m.name+" tex="+m.mainTexture?.name)));
            }
            UnityEngine.Object.DestroyImmediate(go);
        }
        foreach(var kind in new[]{"normal","stout","strong"})foreach(var state in new[]{"idle","wave"})
        {
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(People+"Prefabs/Animations/"+kind+" "+state+".anim");
            Debug.Log("CLIP "+clip.name+" length="+clip.length+" curves="+AnimationUtility.GetCurveBindings(clip).Length+" events="+clip.events.Length);
        }
    }
    public static void BuildBaseline() => Build("VisualPhase1BaselineVerification",UnityEditor.BuildOptions.Development,true);
    public static void BuildVerification() => Build("VisualPhase1Verification",UnityEditor.BuildOptions.Development,true);
    public static void BuildDeliverables() { Build("VisualPhase1",UnityEditor.BuildOptions.Development,false);Build("VisualPhase1Release",UnityEditor.BuildOptions.None,false); }
    static void Build(string folder,UnityEditor.BuildOptions options,bool probes)
    {
        if(!probes && Directory.GetFiles("Assets/Game","*SmokeProbe*.cs",SearchOption.AllDirectories).Length!=0)throw new Exception("Temporary driver in deliverable");
        RallyAudienceChecks.PrepareRendering();RallyWarehouseChecks.RunChecks();
        if(folder!="VisualPhase1BaselineVerification")CheckVisualAssets();
        var report=UnityEditor.BuildPipeline.BuildPlayer(new UnityEditor.BuildPlayerOptions {scenes=new[]{MatchInitializationChecks.ScenePath},target=UnityEditor.BuildTarget.StandaloneWindows64,locationPathName="Builds/"+folder+"/PoliticiansNeverLie.exe",options=options});
        if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Visual build failed");
        File.WriteAllText("Builds/"+folder+"/BUILD_INFO.txt","Politicians Never Lie / "+RallyBuildInfo.Version+" / "+options+"\nTemporary drivers: "+probes+"\nUnity "+Application.unityVersion+"\nBuilt UTC "+DateTime.UtcNow.ToString("O"));
        Debug.Log("VISUAL BUILD PASS "+folder+" seconds="+report.summary.totalTime.TotalSeconds);
    }
}
