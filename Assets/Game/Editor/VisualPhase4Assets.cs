using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

public static class VisualPhase4Assets
{
    const string Folder="Assets/Game/Audio/Mixers/Resources/";
    static readonly BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
    public static void Prepare()
    {
        Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
        string path=Folder+"Phase4Mixer.mixer";
        if(AssetDatabase.LoadAssetAtPath<AudioMixer>(path)==null)
        {
            var t=typeof(Editor).Assembly.GetType("UnityEditor.Audio.AudioMixerController",true);
            var mixer=(AudioMixer)t.GetMethod("CreateMixerControllerAtPath",Flags).Invoke(null,new object[]{path});
            var master=t.GetProperty("masterGroup",Flags).GetValue(mixer);
            foreach(string name in new[]{"Voice","Crowd","SFX","UI","Music"})
            {
                var group=t.GetMethod("CreateNewGroup",Flags).Invoke(mixer,new object[]{name,true});
                t.GetMethod("AddChildToParent",Flags).Invoke(mixer,new[]{group,master});
            }
            EditorUtility.SetDirty(mixer);
        }
        foreach(string file in Directory.GetFiles("Assets/Game/Audio/Curated/Resources/Phase4Audio","*.wav"))
        {
            var importer=(AudioImporter)AssetImporter.GetAtPath(file.Replace('\\','/'));
            var settings=importer.defaultSampleSettings;settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=AudioCompressionFormat.PCM;
            settings.sampleRateSetting=AudioSampleRateSetting.OverrideSampleRate;settings.sampleRateOverride=24000;
            settings.preloadAudioData=true;importer.defaultSampleSettings=settings;importer.forceToMono=true;importer.SaveAndReimport();
        }
        BakeMotion();AssetDatabase.SaveAssets();AssetDatabase.Refresh();
        Debug.Log("PHASE4 ASSETS PASS: six mixer groups, curated mono PCM24k, imported animation transfer.");
    }
    static Vector3[] Pose(GameObject go,SkinnedMeshRenderer skin,AnimationClip clip,float time)
    {
        clip.SampleAnimation(go,time);var mesh=new Mesh();skin.BakeMesh(mesh);
        var vertices=mesh.vertices;for(int i=0;i<vertices.Length;i++)vertices[i]=go.transform.InverseTransformPoint(skin.transform.TransformPoint(vertices[i]));
        UnityEngine.Object.DestroyImmediate(mesh);return vertices;
    }
    static void BakeMotion()
    {
        string path="Assets/Game/Art/Prefabs/Characters/Resources/PoliticianMotion.asset";
        if(AssetDatabase.LoadAssetAtPath<PoliticianMotionData>(path)!=null)return;
        var go=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RallyVisualPhase1Build.People+"Prefabs/normal man c.prefab"));
        foreach(var animator in go.GetComponentsInChildren<Animator>())animator.enabled=false;
        var skin=go.GetComponentInChildren<SkinnedMeshRenderer>();
        var clips=new[]{"idle","walk","wave"}.Select(n=>AssetDatabase.LoadAssetAtPath<AnimationClip>(RallyVisualPhase1Build.People+"Prefabs/Animations/normal "+n+".anim")).ToArray();
        if(skin==null||clips.Any(c=>c==null))throw new Exception("Imported rig/clip missing");
        var neutral=Pose(go,skin,clips[0],0);var bounds=new Bounds(neutral[0],Vector3.zero);foreach(var v in neutral)bounds.Encapsulate(v);
        float scale=1.72f/bounds.size.y;Vector3 offset=Vector3.up*bounds.min.y;
        for(int i=0;i<neutral.Length;i++)neutral[i]=(neutral[i]-offset)*scale;
        var data=ScriptableObject.CreateInstance<PoliticianMotionData>();data.poses=new Mesh[96];data.durations=clips.Select(c=>c.length).ToArray();AssetDatabase.CreateAsset(data,path);
        for(int variant=0;variant<2;variant++)
        {
            var source=AssetDatabase.LoadAssetAtPath<Mesh>(PoliticianVisualChecks.Art+(variant==0?"PoliticianA":"PoliticianB")+".asset");var rest=source.vertices;
            var nearest=new int[rest.Length];float width=variant==0?1.13f:1.02f;
            for(int i=0;i<rest.Length;i++)
            {
                Vector3 point=rest[i];point.x/=width;float best=float.MaxValue;
                for(int j=0;j<neutral.Length;j++){float d=(point-neutral[j]).sqrMagnitude;if(d<best){best=d;nearest[i]=j;}}
            }
            for(int state=0;state<3;state++)for(int f=0;f<16;f++)
            {
                var sampled=Pose(go,skin,clips[state],clips[state].length*f/16);var result=new Vector3[rest.Length];
                for(int i=0;i<rest.Length;i++)
                {
                    int n=nearest[i];Vector3 delta=(sampled[n]-offset)*scale-neutral[n];delta.x*=width;
                    // Speaking uses a restrained portion of the imported wave, not a permanent raised arm.
                    result[i]=rest[i]+delta*(state==2?.24f:1);
                }
                var mesh=UnityEngine.Object.Instantiate(source);mesh.name="Politician "+variant+" "+state+" "+f;mesh.vertices=result;mesh.RecalculateNormals();mesh.RecalculateBounds();
                data.poses[(variant*3+state)*16+f]=mesh;AssetDatabase.AddObjectToAsset(mesh,data);
            }
        }
        EditorUtility.SetDirty(data);UnityEngine.Object.DestroyImmediate(go);
    }
}
