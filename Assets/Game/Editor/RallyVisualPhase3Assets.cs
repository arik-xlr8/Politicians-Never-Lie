using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class RallyVisualPhase3Build
{
    static Material Matte(string name, Color color, Texture texture = null, bool emission = false)
    {
        string path = Materials + name + ".mat";
        var value = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (value == null) { value = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(value, path); }
        value.SetColor("_BaseColor", color); value.SetFloat("_Smoothness", .16f); value.enableInstancing = true;
        if (texture != null) value.SetTexture("_BaseMap", texture);
        if (emission) { value.EnableKeyword("_EMISSION"); value.SetColor("_EmissionColor", color * 1.5f); }
        EditorUtility.SetDirty(value); return value;
    }
    static Material Atlas(string folder, string example, string name)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(folder + example + ".fbx").GetComponentInChildren<Renderer>().sharedMaterial;
        return Matte(name, Color.white, source.mainTexture);
    }
    static Bounds BoundsOf(GameObject go)
    {
        var all = go.GetComponentsInChildren<Renderer>(); var bounds = all[0].bounds;
        foreach (var renderer in all) bounds.Encapsulate(renderer.bounds); return bounds;
    }
    static void Model(Transform parent, string folder, string file, Vector3 floor, float width, float yaw, Material material)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(folder + file + ".fbx");
        if (source == null) throw new Exception("Missing imported model " + file);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(source);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.transform.SetParent(parent, false); var bounds = BoundsOf(go);
        go.transform.localScale = Vector3.one * (width / Mathf.Max(bounds.size.x, .001f));
        go.transform.localRotation = Quaternion.Euler(0, yaw, 0); bounds = BoundsOf(go);
        go.transform.position += floor - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        foreach (var collider in go.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(collider);
        foreach (var renderer in go.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = material;
    }
    static void Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name; go.transform.SetParent(parent, false);
        go.transform.localPosition = position; go.transform.localScale = size;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>()); go.GetComponent<Renderer>().sharedMaterial = material;
    }
    static void Sign(Transform parent, string text, Vector3 position, float size, float yaw = 0)
    {
        var go = new GameObject(text); go.transform.SetParent(parent, false); go.transform.localPosition = position; go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        var label = go.AddComponent<TextMesh>(); label.text = text; label.fontSize = 64; label.characterSize = size; label.anchor = TextAnchor.MiddleCenter; label.color = Color.white; label.richText = false;
    }
    static void Save(GameObject root, string name)
    {
        // Static decoration shares a small set of material batches. Source assets remain untouched.
        var meshes = root.GetComponentsInChildren<MeshRenderer>().Where(r => r.GetComponent<MeshFilter>() != null).ToArray();
        foreach (var group in meshes.GroupBy(r => r.sharedMaterial))
        {
            var mesh = new Mesh { name = name + "-" + group.Key.name, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(group.Select(r => new CombineInstance { mesh = r.GetComponent<MeshFilter>().sharedMesh, transform = root.transform.worldToLocalMatrix * r.transform.localToWorldMatrix }).ToArray(), true, true);
            string path = Art + mesh.name + ".asset";
            var previous = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (previous != null) { EditorUtility.CopySerialized(mesh, previous); UnityEngine.Object.DestroyImmediate(mesh); mesh = previous; }
            else AssetDatabase.CreateAsset(mesh, path);
            foreach (var renderer in group) { UnityEngine.Object.DestroyImmediate(renderer.GetComponent<MeshFilter>()); UnityEngine.Object.DestroyImmediate(renderer); }
            var batch = new GameObject(mesh.name); batch.transform.SetParent(root.transform, false);
            batch.AddComponent<MeshFilter>().sharedMesh = mesh; batch.AddComponent<MeshRenderer>().sharedMaterial = group.Key;
        }
        PrefabUtility.SaveAsPrefabAsset(root, Art + "Resources/" + name + ".prefab"); UnityEngine.Object.DestroyImmediate(root);
    }
    public static void PrepareAssets()
    {
        Directory.CreateDirectory(Art + "Resources"); Directory.CreateDirectory(Materials); AssetDatabase.Refresh();
        var stone = Matte("Civic-stone", new Color(.69f,.72f,.69f)); var trim = Matte("Ivory", new Color(.90f,.86f,.73f));
        var blue = Matte("Campaign-blue", new Color(.10f,.29f,.41f)); var gold = Matte("Warm-brass", new Color(.83f,.57f,.23f));
        var steel = Matte("Industrial-steel", new Color(.13f,.19f,.23f)); var floor = Matte("Slate-floor", new Color(.30f,.35f,.38f));
        var light = Matte("Warm-lamp", new Color(1,.82f,.52f), null, true);
        var city = Atlas(City,"building-a","City-atlas"); var factory = Atlas(Factory,"machine-fortified","Factory-atlas");
        BuildBalcony(stone,trim,blue,gold,steel,light,city);
        BuildWarehouse(stone,trim,gold,steel,floor,light,factory);
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh(); Debug.Log("VISUAL3 ART READY: two local wrappers, shared static batches, reused 100-person wave crowd; no source edits or new collision.");
    }
    static void BuildBalcony(Material stone, Material trim, Material blue, Material gold, Material steel, Material light, Material city)
    {
        var go = new GameObject("VictoryBalconyArt"); var root = go.transform;
        go.AddComponent<FinaleBalconyPresentation>().Models = AssetDatabase.LoadAssetAtPath<RallyCrowdModels>(RallyVisualPhase1Build.DataPath);
        Box(root,"Plaza",new Vector3(0,-.30f,157),new Vector3(45,.5f,44),stone);
        Box(root,"Raised civic balcony",new Vector3(0,1.9f,141),new Vector3(14,3.8f,8),blue);
        Box(root,"Balcony deck",new Vector3(0,3.9f,141),new Vector3(14,.2f,8),trim);
        Box(root,"Front stone cornice",new Vector3(0,3.55f,145),new Vector3(14.3f,.25f,.25f),trim);
        Box(root,"Front railing",new Vector3(0,4.65f,144.5f),new Vector3(14,.12f,.16f),gold);
        for(int i=-7;i<=7;i+=2)Box(root,"Slender rail post",new Vector3(i,4.3f,144.5f),new Vector3(.08f,.6f,.08f),steel);
        foreach(int side in new[]{-1,1}) {
            Box(root,"Side rail",new Vector3(side*6.9f,4.65f,141),new Vector3(.12f,.12f,7),gold);
            Box(root,"Blue civic banner",new Vector3(side*4.5f,2.2f,145.03f),new Vector3(1.2f,2.4f,.05f),gold);
            Box(root,"Raised lamp",new Vector3(side*6.5f,5.5f,138),new Vector3(.13f,3,.13f),steel);
            Box(root,"Stage lamp head",new Vector3(side*6.5f,6.9f,138),new Vector3(.6f,.2f,.5f),light);
            for(int row=0;row<2;row++)Model(root,City,row==0?"building-c":"building-g",new Vector3(side*22,0,151+row*16),11,side<0?90:-90,city);
        }
        for(int i=-1;i<=1;i++)Model(root,City,i==0?"building-k":"building-a",new Vector3(i*13,0,180),11,180,city);
        Model(root,City,"building-k",new Vector3(0,0,131),16,0,city);
        Box(root,"Lectern",new Vector3(-1,4.45f,144),new Vector3(1.2f,.9f,.6f),blue);
        Box(root,"Lectern cap",new Vector3(-1,4.93f,144),new Vector3(1.3f,.07f,.7f),trim);
        Box(root,"Lectern badge",new Vector3(-1,4.48f,144.31f),new Vector3(.45f,.4f,.025f),gold);
        Box(root,"Backdrop title plate",new Vector3(0,6.8f,136.8f),new Vector3(10,1.1f,.1f),blue);
        Sign(root,"THE PEOPLE HAVE SPOKEN",new Vector3(0,6.8f,136.88f),.055f,180);
        for(int x=-12;x<=12;x+=4)Box(root,"Plaza joint",new Vector3(x,-.045f,157),new Vector3(.025f,.01f,28),trim);
        for(int z=145;z<=169;z+=4)Box(root,"Plaza joint",new Vector3(0,-.045f,z),new Vector3(28,.01f,.025f),trim);
        var lamp = new GameObject("Balcony fill light"); lamp.transform.SetParent(root,false); lamp.transform.position=new Vector3(0,7,141);
        var point=lamp.AddComponent<Light>(); point.type=LightType.Point; point.range=12; point.intensity=1.2f; point.shadows=LightShadows.None; point.color=new Color(1,.91f,.78f);
        Save(go,"VictoryBalconyArt");
    }
    static void BuildWarehouse(Material stone, Material trim, Material gold, Material steel, Material floor, Material light, Material factory)
    {
        var go = new GameObject("WarehouseArt"); var root = go.transform;
        Box(root,"Industrial floor",new Vector3(0,-.25f,205),new Vector3(14,.5f,14),floor);
        Box(root,"Ceiling",new Vector3(0,6,205),new Vector3(14,.3f,14),steel);
        foreach(int side in new[]{-1,1}) {
            Box(root,"Side shell",new Vector3(side*7,3,205),new Vector3(.4f,6,14),stone);
            Box(root,"End shell",new Vector3(0,3,205+side*7),new Vector3(14,6,.4f),stone);
            for(int z=200;z<=210;z+=5) {
                Model(root,Factory,"structure-yellow-tall",new Vector3(side*6.65f,0,z),.45f,0,factory);
                Model(root,Factory,"pipe-large-long",new Vector3(side*6.3f,4.6f,z),2.4f,90,factory);
            }
            Model(root,Factory,"structure-window",new Vector3(side*6.7f,1.8f,204),.6f,side<0?180:0,factory);
        }
        for(int z=200;z<=210;z+=5) {
            Box(root,"Overhead girder",new Vector3(0,5.65f,z),new Vector3(13.5f,.3f,.25f),steel);
            Box(root,"Light housing",new Vector3(0,5.45f,z),new Vector3(5,.16f,.5f),steel);
            Box(root,"Warm strip light",new Vector3(0,5.35f,z),new Vector3(4.6f,.04f,.34f),light);
        }
        for(int i=0;i<4;i++) {
            Vector3 p=new Vector3(-5+i%2*1.3f,0,207+i/2*1.4f);
            Model(root,Factory,"box-large",p,1.2f,0,factory);
            Model(root,Factory,"box-large",p+Vector3.up*.65f,1.2f,0,factory);
        }
        Model(root,Factory,"machine-fortified",new Vector3(5,0,208),2.5f,0,factory);
        Model(root,Factory,"machine-connection-pipe",new Vector3(5,0,202),2.3f,180,factory);
        Model(root,Factory,"conveyor",new Vector3(-5,0,202),2.3f,90,factory);
        Model(root,Factory,"robot-arm-a",new Vector3(-5.5f,0,200),1.1f,0,factory);
        Model(root,Factory,"door-wide-closed",new Vector3(0,0,211.7f),3.4f,0,factory);
        Box(root,"Interaction pedestal",new Vector3(0,.55f,205),new Vector3(1.3f,1.1f,.7f),steel);
        Box(root,"Pedestal edge",new Vector3(0,1.08f,205),new Vector3(1.3f,.04f,.7f),gold);
        for(int i=0;i<5;i++)Box(root,"Pedestal hazard stripe",new Vector3(-.5f+i*.25f,.6f,204.64f),new Vector3(.1f,.8f,.015f),gold);
        // Flat paint marks never change reach or collision.
        for(int z=201;z<=204;z++)Box(root,"Approach guide",new Vector3(0,.006f,z),new Vector3(.08f,.008f,.45f),gold);
        Box(root,"Observer mark",new Vector3(1.5f,.02f,209),new Vector3(1.5f,.02f,1.5f),gold);
        foreach(int side in new[]{-1,1})Box(root,"Safety aisle edge",new Vector3(side*2.7f,.006f,205),new Vector3(.04f,.008f,12),gold);
        Box(root,"Finale sign backing",new Vector3(0,3.6f,211.8f),new Vector3(12,.8f,.06f),steel);
        Box(root,"Observer sign backing",new Vector3(0,3,198.2f),new Vector3(12,1.1f,.06f),steel);
        Save(go,"WarehouseArt");
    }
}
