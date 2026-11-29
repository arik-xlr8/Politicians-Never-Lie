using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static partial class PoliticianVisualChecks
{
    static void Require(bool value,string message){if(!value)throw new Exception(message);}
    public static void Verify()
    {
        FinalVisualUXChecks.PackageC();
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(RallyPrototypeChecks.PlayerPath);
        var body=prefab.transform.Find("Visible Avatar");
        Require(body.GetComponent<PoliticianAvatarPresentation>()!=null,"Missing cosmetic selection");
        Require(prefab.GetComponentsInChildren<Animator>(true).Length==0,"Unexpected runtime rig/root motion");
        var serialized=new SerializedObject(prefab.GetComponent<RallyPlayer>());
        Require(serialized.FindProperty("avatarRenderers").GetArrayElementAtIndex(0).objectReferenceValue==body.GetComponent<Renderer>(),"FPS visibility disconnected");
        foreach(string name in new[]{"PoliticianA","PoliticianB"})
        {
            var visual=AssetDatabase.LoadAssetAtPath<GameObject>(Art+name+".prefab");
            Require(visual.GetComponentsInChildren<Renderer>().Length==1 && visual.GetComponentsInChildren<Collider>().Length==0 && visual.GetComponentsInChildren<Fusion.NetworkBehaviour>().Length==0,"Visual altered simulation");
            var mesh=visual.GetComponent<MeshFilter>().sharedMesh;var mat=visual.GetComponent<MeshRenderer>().sharedMaterial;
            Require(mesh.vertexCount<10000 && mesh.bounds.size.y>1.6f && mesh.bounds.size.y<1.85f && mat.shader.isSupported && mat.mainTexture!=null,"Invalid model or URP material");
        }
        foreach(string id in new[]{"lobby-ready","city-ready","phone-buy-0","test-ack"})Require(FusionLauncher.ButtonTone(id)==2,"Confirmation tone: "+id);
        foreach(string id in new[]{"create-room","join-room","panel-results","panel-economy"})Require(FusionLauncher.ButtonTone(id)==1,"Navigation tone: "+id);
        foreach(string id in new[]{"history-detail","history-transcript","history-city-0","end-speech","microphone-select"})Require(FusionLauncher.ButtonTone(id)==3,"Secondary tone: "+id);
        foreach(string id in new[]{"lobby-cancel-ready","close-panel","close-detail","phone-close","return-menu"})Require(FusionLauncher.ButtonTone(id)==4,"Close tone: "+id);
        Require(FusionLauncher.ButtonTone("leave-session")==5 && FusionLauncher.ButtonTone(null)==0,"Destructive/fallback tone");
        string input=File.ReadAllText("Assets/Game/Scripts/Networking/FusionLauncher.UI.cs");
        Require(input.Contains("uiToggleFrame") && input.Contains("CompactButtonSize") && input.Contains("lobby-cancel-ready"),"Input/compact/cancel mapping lost");
        Debug.Log("POLITICIAN ADDENDUM CHECKS PASS: two distinct local meshes, existing visibility renderer, no Animator/collider/network additions, semantic control mappings, contrast and prior Task1-9B regressions.");
    }
    public static void BuildVerification()=>BuildAddendum("FinalUXAddendumVerification",BuildOptions.Development,true);
    public static void BuildDeliverables(){RenderCurrent();BuildAddendum("FinalUXAddendum",BuildOptions.Development,false);BuildAddendum("FinalUXAddendumRelease",BuildOptions.None,false);}
    static void BuildAddendum(string folder,BuildOptions options,bool probes)
    {
        if(!probes && Directory.GetFiles("Assets/Game","*SmokeProbe*.cs",SearchOption.AllDirectories).Any())throw new Exception("Temporary driver in deliverable");
        RallyAudienceChecks.PrepareRendering();Verify();
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{MatchInitializationChecks.ScenePath},target=BuildTarget.StandaloneWindows64,locationPathName="Builds/"+folder+"/PoliticiansNeverLie.exe",options=options});
        Require(report.summary.result==UnityEditor.Build.Reporting.BuildResult.Succeeded,"Build failed");
        File.WriteAllText("Builds/"+folder+"/BUILD_INFO.txt",RallyBuildInfo.Version+" / "+((options&BuildOptions.Development)!=0?"Development":"Release")+"\nTemporary drivers: "+probes+"\nUTC "+DateTime.UtcNow.ToString("O"));
        Debug.Log("POLITICIAN ADDENDUM BUILD PASS "+folder+" seconds="+report.summary.totalTime.TotalSeconds);
    }
}
