using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class RallyVisualPhase1Build
{
    public const string Art="Assets/Game/Art/";
    public const string DataPath=Art+"Prefabs/Characters/Resources/RallyCrowdModels.asset";
    public const string DressingPath=Art+"Prefabs/Rally/RallySquare.prefab";
    static readonly string[] Characters={"normal man a","normal woman b","stout man c","stout woman a","strong man b","strong woman c"};
    static Material Matte(string name,Color color,Texture texture=null,bool crowd=false)
    {
        string path=Art+"Materials/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m==null){m=new Material(Shader.Find(crowd?"PoliticiansNeverLie/ImportedInstancedCrowd":"Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        m.SetColor("_BaseColor",color);if(texture!=null)m.SetTexture("_BaseMap",texture);
        if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.18f);
        m.enableInstancing=true;EditorUtility.SetDirty(m);return m;
    }
    public static void PrepareAssets()
    {
        Directory.CreateDirectory(Art+"Prefabs/Characters/Resources");Directory.CreateDirectory(Art+"Prefabs/Rally");AssetDatabase.Refresh();
        BakeCrowd();BuildSquare();AttachVisuals();AssetDatabase.SaveAssets();AssetDatabase.Refresh();CheckVisualAssets();
        Debug.Log("VISUAL ASSETS READY: six imported people, idle/wave baked poses, City Kit square; original sources and colliders retained.");
    }
    static void BakeCrowd()
    {
        var previous=AssetDatabase.LoadAssetAtPath<RallyCrowdModels>(DataPath);
        if(previous!=null)return; // Generated output is stable; intentionally delete only this owned asset to rebake.
        var data=ScriptableObject.CreateInstance<RallyCrowdModels>();data.poses=new Mesh[6*2*RallyCrowdModels.Frames];data.materials=new Material[6];data.durations=new float[12];data.sources=Characters;
        AssetDatabase.CreateAsset(data,DataPath);
        for(int v=0;v<6;v++)
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(People+"Prefabs/"+Characters[v]+".prefab");var go=UnityEngine.Object.Instantiate(source);
            foreach(var animator in go.GetComponentsInChildren<Animator>())animator.enabled=false;
            var skin=go.GetComponentInChildren<SkinnedMeshRenderer>();
            if(skin==null||skin.sharedMesh.subMeshCount!=1)throw new Exception("Unexpected imported character structure");
            data.materials[v]=Matte("Crowd-"+Characters[v].Replace(' ','-'),Color.white,skin.sharedMaterial.mainTexture,true);
            string body=Characters[v].Split(' ')[0];float scale=1;Vector3 offset=Vector3.zero;
            for(int state=0;state<2;state++)
            {
                var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(People+"Prefabs/Animations/"+body+(state==0?" idle.anim":" wave.anim"));data.durations[v*2+state]=clip.length;
                for(int f=0;f<RallyCrowdModels.Frames;f++)
                {
                    clip.SampleAnimation(go,clip.length*f/RallyCrowdModels.Frames);
                    var mesh=new Mesh {name=Characters[v]+"-"+state+"-"+f};skin.BakeMesh(mesh);
                    var matrix=go.transform.worldToLocalMatrix*skin.transform.localToWorldMatrix;
                    var vertices=mesh.vertices;var normals=mesh.normals;
                    for(int n=0;n<vertices.Length;n++){vertices[n]=matrix.MultiplyPoint3x4(vertices[n]);normals[n]=matrix.MultiplyVector(normals[n]).normalized;}
                    if(state==0&&f==0)
                    {
                        var bounds=new Bounds(vertices[0],Vector3.zero);foreach(var vertex in vertices)bounds.Encapsulate(vertex);
                        scale=1.72f/bounds.size.y;offset=new Vector3(0,-bounds.min.y,0);
                        Debug.Log("VISUAL BAKE "+Characters[v]+" raw="+bounds+" scale="+scale+" triangles="+mesh.triangles.Length/3);
                    }
                    for(int n=0;n<vertices.Length;n++)vertices[n]=(vertices[n]+offset)*scale;
                    mesh.vertices=vertices;mesh.normals=normals;mesh.RecalculateBounds();
                    data.poses[(v*2+state)*RallyCrowdModels.Frames+f]=mesh;AssetDatabase.AddObjectToAsset(mesh,data);
                }
                // GPU interpolation between samples preserves smooth imported animation without 100 Animators.
                for(int f=0;f<RallyCrowdModels.Frames;f++)
                {
                    var mesh=data.Pose(v,state,f);var next=data.Pose(v,state,(f+1)%RallyCrowdModels.Frames);
                    mesh.SetUVs(1,new List<Vector3>(next.vertices));mesh.SetUVs(2,new List<Vector3>(next.normals));
                }
            }
            UnityEngine.Object.DestroyImmediate(go);
        }
        EditorUtility.SetDirty(data);AssetDatabase.SaveAssets();
    }
    static Transform Box(Transform parent,string name,Vector3 position,Vector3 scale,Material material)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=scale;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());go.GetComponent<Renderer>().sharedMaterial=material;return go.transform;
    }
    static void Sign(Transform parent,string text,Vector3 position,float size)
    {
        var go=new GameObject("Rally sign");go.transform.SetParent(parent,false);go.transform.localPosition=position;
        var label=go.AddComponent<TextMesh>();label.text=text;label.fontSize=64;label.characterSize=size;label.anchor=TextAnchor.MiddleCenter;label.color=Color.white;
    }
    static void CombineDecor(Transform parent)
    {
        var renderers=parent.GetComponentsInChildren<MeshRenderer>();
        foreach(var group in renderers.GroupBy(r=>r.sharedMaterial).ToArray())
        {
            var combine=group.Select(r=>new CombineInstance{mesh=r.GetComponent<MeshFilter>().sharedMesh,transform=parent.worldToLocalMatrix*r.transform.localToWorldMatrix}).ToArray();
            var mesh=new Mesh{name="Rally decor "+group.Key.name};mesh.CombineMeshes(combine,true,true);
            string path=Art+"Prefabs/Rally/"+group.Key.name+"-geometry.asset";
            var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old!=null){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);mesh=old;}else AssetDatabase.CreateAsset(mesh,path);
            foreach(var oldRenderer in group)UnityEngine.Object.DestroyImmediate(oldRenderer.gameObject);
            var go=new GameObject(group.Key.name);go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=group.Key;
        }
    }
    static void CityModel(Transform parent,string file,Vector3 position,float width,float yaw,Material material)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(City+file+".fbx");var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab);go.transform.SetParent(parent,false);
        var renderers=go.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
        float scale=width/bounds.size.x;go.transform.localScale=Vector3.one*scale;go.transform.localRotation=Quaternion.Euler(0,yaw,0);
        go.transform.localPosition=position+Vector3.up*(-bounds.min.y*scale);
        foreach(var r in renderers){r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.On;}
        foreach(var c in go.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);
    }
    static void BuildSquare()
    {
        var root=new GameObject("Rally Square / Visual Phase 1");var decor=new GameObject("Combined local staging").transform;decor.SetParent(root.transform,false);
        var stone=Matte("Rally-Paving",new Color(.64f,.68f,.65f));var road=Matte("Rally-Street",new Color(.22f,.27f,.29f));
        var edge=Matte("Rally-Trim",new Color(.84f,.83f,.74f));var steel=Matte("Rally-Metal",new Color(.15f,.23f,.28f));
        var blue=Matte("Rally-Blue",new Color(.13f,.34f,.46f));var warm=Matte("Rally-Warm",new Color(.75f,.40f,.27f));
        Box(decor,"Surrounding streets",new Vector3(0,-.26f,0),new Vector3(70,.1f,70),road);
        Box(decor,"Public square",new Vector3(0,-.195f,0),new Vector3(24,.4f,24),stone);
        for(int i=-12;i<=12;i+=3){Box(decor,"Paver joint",new Vector3(i,.012f,0),new Vector3(.035f,.012f,24),edge);Box(decor,"Paver joint",new Vector3(0,.012f,i),new Vector3(24,.012f,.035f),edge);}
        Box(decor,"Stage deck",new Vector3(0,.5f,8),new Vector3(12,1,6),blue);
        Box(decor,"Stage top",new Vector3(0,1.006f,8),new Vector3(12,.01f,6),steel);
        Box(decor,"Stage front accent",new Vector3(0,.55f,4.98f),new Vector3(12,.24f,.04f),warm);
        Box(decor,"Podium",new Vector3(0,1.5f,9.7f),new Vector3(1.3f,1,.7f),blue);
        Box(decor,"Podium top",new Vector3(0,2.01f,9.7f),new Vector3(1.45f,.08f,.85f),edge);
        Box(decor,"Podium badge",new Vector3(0,1.6f,9.34f),new Vector3(.45f,.5f,.02f),warm);
        Box(decor,"Backdrop",new Vector3(0,3,11.5f),new Vector3(11,4,.2f),blue);
        Box(decor,"Backdrop border",new Vector3(0,5,11.48f),new Vector3(11.3f,.14f,.26f),warm);
        for(int side=-1;side<=1;side+=2)
        {
            Box(decor,"PA tower",new Vector3(side*6.8f,2.1f,7.5f),new Vector3(.85f,2.6f,.85f),steel);
            for(int n=0;n<4;n++)Box(decor,"PA grille",new Vector3(side*6.8f,1.25f+n*.5f,7.06f),new Vector3(.7f,.26f,.02f),road);
            Box(decor,"Side banner",new Vector3(side*5.3f,3.6f,11.35f),new Vector3(.5f,2.4f,.05f),warm);
        }
        // Visible fences follow the unchanged full collision planes, not a new walkable boundary.
        for(int i=-12;i<=12;i++)for(int side=-1;side<=1;side+=2)
        {
            Box(decor,"Square fence",new Vector3(i,1.4f,side*12),new Vector3(.07f,2.8f,.09f),steel);
            Box(decor,"Square fence",new Vector3(side*12,1.4f,i),new Vector3(.09f,2.8f,.07f),steel);
        }
        foreach(float y in new[]{.25f,1.4f,2.75f})for(int side=-1;side<=1;side+=2)
        {
            Box(decor,"Fence rail",new Vector3(0,y,side*12),new Vector3(24,.08f,.09f),steel);
            Box(decor,"Fence rail",new Vector3(side*12,y,0),new Vector3(.09f,.08f,24),steel);
        }
        foreach(float z in new[]{5f,11f})
        {
            Box(decor,"Stage rail",new Vector3(0,1.8f,z),new Vector3(12,.08f,.16f),edge);
            for(int x=-6;x<=6;x++)Box(decor,"Stage rail upright",new Vector3(x,1.4f,z),new Vector3(.08f,.8f,.12f),steel);
        }
        for(int side=-1;side<=1;side+=2)Box(decor,"Stage side rail",new Vector3(side*6,1.8f,8),new Vector3(.16f,.08f,6),edge);
        Box(decor,"Crowd barrier",new Vector3(0,.9f,4.5f),new Vector3(24,.12f,.25f),steel);
        for(int x=-12;x<=12;x+=2)Box(decor,"Crowd barrier upright",new Vector3(x,.45f,4.5f),new Vector3(.08f,.9f,.2f),steel);
        for(int side=-1;side<=1;side+=2)foreach(float z in new[]{-9f,1f,10f})
        {
            Box(decor,"Streetlamp",new Vector3(side*14.5f,2.8f,z),new Vector3(.12f,5.6f,.12f),steel);
            Box(decor,"Lamp head",new Vector3(side*14.5f,5.6f,z),new Vector3(.8f,.15f,.5f),edge);
        }
        CombineDecor(decor);
        Sign(root.transform,"POLITICIANS NEVER LIE",new Vector3(0,3.9f,11.36f),.075f);
        Sign(root.transform,"SPEAK. LISTEN. DECIDE.",new Vector3(0,2.9f,11.36f),.045f);
        var citySource=AssetDatabase.LoadAssetAtPath<GameObject>(City+"building-a.fbx").GetComponentInChildren<Renderer>().sharedMaterial;
        var cityMaterial=Matte("CityKit-URP",Color.white,citySource.mainTexture);
        string[] buildings={"building-a","building-c","building-g","building-e","building-f","building-k"};
        for(int i=0;i<3;i++)for(int side=-1;side<=1;side+=2)CityModel(root.transform,buildings[i+(side==1?3:0)],new Vector3(side*23,0,-12+i*13),9,side==1?-90:90,cityMaterial);
        for(int i=-1;i<=1;i++)foreach(int side in new[]{-1,1})CityModel(root.transform,buildings[i+1+(side==1?3:0)],new Vector3(i*13,0,side*24),9,side==1?180:0,cityMaterial);
        for(int side=-1;side<=1;side+=2)CityModel(root.transform,"detail-parasol-a",new Vector3(side*16,0,-4),2.8f,0,cityMaterial);
        PrefabUtility.SaveAsPrefabAsset(root,DressingPath);UnityEngine.Object.DestroyImmediate(root);
    }
    static void AttachVisuals()
    {
        var arena=PrefabUtility.LoadPrefabContents(RallyPrototypeChecks.ArenaPath);
        var wrapper=arena.GetComponent<RallyVisualDressing>()??arena.AddComponent<RallyVisualDressing>();
        var serialized=new SerializedObject(wrapper);serialized.FindProperty("dressing").objectReferenceValue=AssetDatabase.LoadAssetAtPath<GameObject>(DressingPath);serialized.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(arena,RallyPrototypeChecks.ArenaPath);PrefabUtility.UnloadPrefabContents(arena);
        var player=PrefabUtility.LoadPrefabContents(RallyPrototypeChecks.PlayerPath);var body=player.transform.Find("Visible Avatar");var data=AssetDatabase.LoadAssetAtPath<RallyCrowdModels>(DataPath);
        body.localPosition=Vector3.zero;body.localScale=Vector3.one;body.GetComponent<MeshFilter>().sharedMesh=data.Pose(0,0,0);body.GetComponent<Renderer>().sharedMaterial=data.materials[0];
        var marker=player.transform.Find("Facing Marker");if(marker!=null)marker.gameObject.SetActive(false);
        PrefabUtility.SaveAsPrefabAsset(player,RallyPrototypeChecks.PlayerPath);PrefabUtility.UnloadPrefabContents(player);
    }
    public static void CheckVisualAssets()
    {
        var data=AssetDatabase.LoadAssetAtPath<RallyCrowdModels>(DataPath);if(data==null||!data.Valid)throw new Exception("Baked model data missing");
        foreach(var mesh in data.poses)if(mesh==null||mesh.vertexCount==0||mesh.bounds.size.y<1.5f||mesh.bounds.size.y>2.7f)throw new Exception("Invalid pose geometry");
        var dressing=AssetDatabase.LoadAssetAtPath<GameObject>(DressingPath);
        if(dressing.GetComponentsInChildren<Collider>(true).Length!=0 || dressing.GetComponentsInChildren<Fusion.NetworkBehaviour>(true).Length!=0 || dressing.GetComponentsInChildren<Animator>(true).Length!=0)throw new Exception("Dressing changed simulation architecture");
        foreach(var renderer in dressing.GetComponentsInChildren<Renderer>())foreach(var material in renderer.sharedMaterials)if(material==null||material.shader==null||!material.shader.isSupported)throw new Exception("Missing visual material/shader");
        if(AssetDatabase.LoadAssetAtPath<GameObject>(RallyPrototypeChecks.PlayerPath).GetComponentsInChildren<Animator>(true).Length!=0)throw new Exception("Avatar introduced animator");
        Debug.Log("VISUAL CHECKS PASS: six people / 192 baked frames with interpolation; no crowd Animators, new colliders or networking; project-local materials and wrappers.");
    }
}
