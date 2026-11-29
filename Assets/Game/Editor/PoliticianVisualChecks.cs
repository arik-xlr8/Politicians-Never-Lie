using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class PoliticianVisualChecks
{
    public static void Inspect()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        string[] names = { "normal man a", "normal man b", "normal man c", "stout man a", "stout man b", "stout man c" };
        for (int i=0;i<names.Length;i++)
        {
            var go=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RallyVisualPhase1Build.People+"Prefabs/"+names[i]+".prefab"));
            foreach(var a in go.GetComponentsInChildren<Animator>()) a.enabled=false;
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(RallyVisualPhase1Build.People+"Prefabs/Animations/"+names[i].Split(' ')[0]+" idle.anim"); clip.SampleAnimation(go,0);
            var skin=go.GetComponentInChildren<SkinnedMeshRenderer>(); var mesh=new Mesh(); skin.BakeMesh(mesh);
            float scale=1.72f/skin.bounds.size.y; go.transform.localScale=Vector3.one*scale;go.transform.position=new Vector3((i-2.5f)*1.1f,-skin.bounds.min.y*scale,0);
            var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.mainTexture=skin.sharedMaterial.mainTexture;skin.sharedMaterial=mat;
            Debug.Log("POLITICIAN INSPECT "+names[i]+" vertices="+mesh.vertexCount+" bones="+skin.bones.Length+" root="+skin.rootBone.name+" genericRig="+(go.GetComponent<Animator>().avatar==null));
        }
        Render("Logs/FinalUXAddendum/imported-people.png",new Vector3(0,1.4f,7),new Vector3(0,.9f,0),1536,650,3.6f);
    }
    public static void InspectPalette()
    {
        foreach (string name in new[] { "stout man c", "normal man c" })
        {
            var go=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RallyVisualPhase1Build.People+"Prefabs/"+name+".prefab"));
            var skin=go.GetComponentInChildren<SkinnedMeshRenderer>();
            AssetDatabase.LoadAssetAtPath<AnimationClip>(RallyVisualPhase1Build.People+"Prefabs/Animations/"+name.Split(' ')[0]+" idle.anim").SampleAnimation(go,0);
            var mesh=new Mesh();skin.BakeMesh(mesh);var tex=Readable(skin.sharedMaterial.mainTexture);
            var points=mesh.vertices.Select(p=>go.transform.InverseTransformPoint(skin.transform.TransformPoint(p))).ToArray();
            var bounds=new Bounds(points[0],Vector3.zero);foreach(var p in points)bounds.Encapsulate(p);
            points=points.Select(p=>(p-new Vector3(0,bounds.min.y,0))* (1.72f/bounds.size.y)).ToArray();
            foreach(var group in Enumerable.Range(0,mesh.vertexCount).GroupBy(i=>ColorUtility.ToHtmlStringRGB(tex.GetPixelBilinear(mesh.uv[i].x,mesh.uv[i].y))))
            {
                var b=new Bounds(points[group.First()],Vector3.zero);foreach(int i in group)b.Encapsulate(points[i]);
                Debug.Log("PALETTE "+name+" #"+group.Key+" count="+group.Count()+" min="+b.min.ToString("F3")+" max="+b.max.ToString("F3"));
            }
            UnityEngine.Object.DestroyImmediate(go);UnityEngine.Object.DestroyImmediate(mesh);UnityEngine.Object.DestroyImmediate(tex);
        }
    }
    static Texture2D Readable(Texture source)
    {
        var rt=RenderTexture.GetTemporary(source.width,source.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);Graphics.Blit(source,rt);RenderTexture.active=rt;
        var tex=new Texture2D(source.width,source.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,source.width,source.height),0,0);tex.Apply();RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);return tex;
    }
    public static void Render(string path,Vector3 position,Vector3 target,int width,int height,float size)
    {
        var light=new GameObject("Preview light").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.4f;light.transform.rotation=Quaternion.Euler(40,140,0);
        RenderSettings.ambientLight=new Color(.6f,.6f,.6f);
        var cam=new GameObject("Preview camera").AddComponent<Camera>();cam.transform.position=position;cam.transform.LookAt(target);cam.orthographic=true;cam.orthographicSize=size;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.65f,.71f,.73f);
        var rt=new RenderTexture(width,height,24);cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
        var tex=new Texture2D(width,height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllBytes(path,tex.EncodeToPNG());RenderTexture.active=null;cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(cam.gameObject);UnityEngine.Object.DestroyImmediate(light.gameObject);
    }
}
