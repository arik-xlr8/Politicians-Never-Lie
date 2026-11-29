using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class PoliticianVisualChecks
{
    public const string Art = "Assets/Game/Art/Prefabs/Characters/Politicians/";
    static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#"+hex,out var c);return c; }
    public static void Prepare()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        Directory.CreateDirectory(Art);AssetDatabase.Refresh();
        var meshes=new Mesh[2];var mats=new Material[2];
        for(int variant=0;variant<2;variant++)
        {
            bool a=variant==0;string label=a?"PoliticianA":"PoliticianB";
            var source=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RallyVisualPhase1Build.People+"Prefabs/normal man c.prefab"));
            foreach(var animator in source.GetComponentsInChildren<Animator>())animator.enabled=false;
            AssetDatabase.LoadAssetAtPath<AnimationClip>(RallyVisualPhase1Build.People+"Prefabs/Animations/normal idle.anim").SampleAnimation(source,0);
            var skin=source.GetComponentInChildren<SkinnedMeshRenderer>();var baked=new Mesh();skin.BakeMesh(baked);
            var texture=Readable(skin.sharedMaterial.mainTexture);
            var vertices=baked.vertices.Select(p=>source.transform.InverseTransformPoint(skin.transform.TransformPoint(p))).ToArray();
            var bounds=new Bounds(vertices[0],Vector3.zero);foreach(var p in vertices)bounds.Encapsulate(p);
            for(int i=0;i<vertices.Length;i++) vertices[i]=(vertices[i]-new Vector3(0,bounds.min.y,0))*(1.72f/bounds.size.y);
            var colors=new[]{Hex(a?"293D60":"303A42"),Hex(a?"20304C":"252E36"),Hex("17212B"),Hex(a?"EDBA96":"DDB593"),Hex(a?"D9B354":"20272C"),Hex("F7F5EE"),Hex(a?"BD3D43":"7F3049"),Hex(a?"B89553":"26282A"),Hex("B8796B"),Hex(a?"52627A":"53616B")};
            var palette=new Texture2D(16,1,TextureFormat.RGBA32,false){name=label+" palette",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            for(int i=0;i<16;i++)palette.SetPixel(i,0,colors[Mathf.Min(i,colors.Length-1)]);palette.Apply();
            string palettePath=Art+label+"-palette.asset"; Save(palette,palettePath);palette=AssetDatabase.LoadAssetAtPath<Texture2D>(palettePath);
            var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=label,mainTexture=palette};mat.SetFloat("_Smoothness",.15f);mat.enableInstancing=true;Save(mat,Art+label+".mat");mats[variant]=AssetDatabase.LoadAssetAtPath<Material>(Art+label+".mat");
            var v=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();
            Action<Vector3,Vector3,Vector3,int> tri=(p,q,r,color)=>{int start=v.Count;v.Add(p);v.Add(q);v.Add(r);for(int k=0;k<3;k++){uv.Add(new Vector2((color+.5f)/16,.5f));indices.Add(start+k);}};
            int[] t=baked.triangles;
            for(int j=0;j<t.Length;j+=3)
            {
                string old=ColorUtility.ToHtmlStringRGB(texture.GetPixelBilinear(baked.uv[t[j]].x,baked.uv[t[j]].y));
                int color=old=="B2B9D1"?0:old=="8C93B0"?1:old=="B52029"?1:old=="423934"?3:old=="141014"?4:old=="312A29"?7:old=="FFFFFF"?5:old=="8F5252"?8:2;
                var center=(vertices[t[j]]+vertices[t[j+1]]+vertices[t[j+2]])/3f;
                if(color==3 && center.y<1.25f && center.y>.60f && Mathf.Abs(center.x)>.23f)color=0;
                var p=new Vector3[3];for(int k=0;k<3;k++)
                {
                    p[k]=vertices[t[j+k]];p[k].x*=a?1.13f:1.02f;
                    if(a && color==4 && p[k].y>1.59f){float lift=Mathf.InverseLerp(1.59f,1.72f,p[k].y);p[k].x-=.065f*lift;p[k].y+=.06f*lift;p[k].z+=.025f*lift;}
                    if(!a && color==4 && p[k].y>1.60f)p[k].y=1.60f+(p[k].y-1.60f)*.8f;
                }
                tri(p[0],p[1],p[2],color);
            }
            // Tailoring layered over the imported jacket: shirt, lapels, collar and tie.
            // +Z is the model's forward direction. Backfaces are duplicated for robust viewing.
            Action<Vector3,Vector3,Vector3,int> face=(p,q,r,c)=>{tri(p,q,r,c);tri(r,q,p,c);};
            face(new Vector3(-.11f,1.245f,.172f),new Vector3(.11f,1.245f,.172f),new Vector3(0,.91f,.202f),5);
            for(int side=-1;side<=1;side+=2)
            {
                face(new Vector3(side*.11f,1.255f,.18f),new Vector3(side*.205f,1.19f,.17f),new Vector3(side*.035f,.965f,.209f),9);
                face(new Vector3(side*.03f,1.245f,.19f),new Vector3(side*.112f,1.245f,.181f),new Vector3(side*.075f,1.175f,.20f),5);
            }
            face(new Vector3(-.028f,1.224f,.212f),new Vector3(.028f,1.224f,.212f),new Vector3(0,1.177f,.22f),6);
            face(new Vector3(0,1.188f,.221f),new Vector3(-.031f,1.025f,.224f),new Vector3(.031f,1.025f,.224f),6);
            face(new Vector3(-.031f,1.025f,.224f),new Vector3(0,.985f,.224f),new Vector3(.031f,1.025f,.224f),6);
            face(new Vector3(-.05f,1.435f,.249f),new Vector3(.05f,1.435f,.249f),new Vector3(0,1.425f,.251f),8);
            if(a) // Subtle silver temple streaks distinguish the older fictional candidate.
                for(int side=-1;side<=1;side+=2)face(new Vector3(side*.205f,1.62f,.08f),new Vector3(side*.21f,1.56f,.09f),new Vector3(side*.215f,1.59f,-.02f),5);
            var mesh=new Mesh{name=label+" suited idle"};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();Save(mesh,Art+label+".asset");meshes[variant]=AssetDatabase.LoadAssetAtPath<Mesh>(Art+label+".asset");
            var preview=new GameObject(label);preview.AddComponent<MeshFilter>().sharedMesh=meshes[variant];preview.AddComponent<MeshRenderer>().sharedMaterial=mats[variant];
            PrefabUtility.SaveAsPrefabAsset(preview,Art+label+".prefab");preview.transform.position=new Vector3(a?-.55f:.55f,0,0);
            UnityEngine.Object.DestroyImmediate(source);UnityEngine.Object.DestroyImmediate(baked);UnityEngine.Object.DestroyImmediate(texture);
            Debug.Log("POLITICIAN BUILD "+label+" triangles="+indices.Count/3+" bounds="+meshes[variant].bounds+" source=normal man c / idle 0; one static renderer, no rig/root motion");
        }
        var player=PrefabUtility.LoadPrefabContents(RallyPrototypeChecks.PlayerPath);var body=player.transform.Find("Visible Avatar");
        body.GetComponent<MeshFilter>().sharedMesh=meshes[0];body.GetComponent<MeshRenderer>().sharedMaterial=mats[0];
        var presentation=body.GetComponent<PoliticianAvatarPresentation>()??body.gameObject.AddComponent<PoliticianAvatarPresentation>();
        var serialized=new SerializedObject(presentation);var ms=serialized.FindProperty("appearances");var mt=serialized.FindProperty("materials");ms.arraySize=mt.arraySize=2;
        for(int i=0;i<2;i++){ms.GetArrayElementAtIndex(i).objectReferenceValue=meshes[i];mt.GetArrayElementAtIndex(i).objectReferenceValue=mats[i];}serialized.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(player,RallyPrototypeChecks.PlayerPath);PrefabUtility.UnloadPrefabContents(player);AssetDatabase.SaveAssets();
        Render("Logs/FinalUXAddendum/politicians-front.png",new Vector3(0,1.1f,5),new Vector3(0,.92f,0),1280,900,1.02f);
        Render("Logs/FinalUXAddendum/politicians-three-quarter.png",new Vector3(3,1.35f,5),new Vector3(0,.92f,0),1280,900,1.05f);
    }
    static void Save(UnityEngine.Object value,string path)
    {
        var old=AssetDatabase.LoadMainAssetAtPath(path);if(old==null)AssetDatabase.CreateAsset(value,path);else{EditorUtility.CopySerialized(value,old);EditorUtility.SetDirty(old);UnityEngine.Object.DestroyImmediate(value);}
    }
    public static void RenderCurrent()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        for(int i=0;i<2;i++)
        {
            var go=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Art+(i==0?"PoliticianA":"PoliticianB")+".prefab"));go.transform.position=new Vector3(i==0?-.55f:.55f,0,0);
        }
        Render("Logs/FinalUXAddendum/final-politicians-front.png",new Vector3(0,1.1f,5),new Vector3(0,.92f,0),1280,900,1.02f);
        Render("Logs/FinalUXAddendum/final-politicians-three-quarter.png",new Vector3(3,1.35f,5),new Vector3(0,.92f,0),1280,900,1.05f);
    }
}
