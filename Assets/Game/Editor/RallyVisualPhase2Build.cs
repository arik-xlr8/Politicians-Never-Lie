using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static partial class RallyVisualPhase2Build
{
    public const string Office = "Assets/nappin/OfficeEssentialsPack/Prefabs/";
    public const string Phone = "Assets/Game/Art/ThirdParty/Sketchfab/corded-phone-with-buttons/source/Phone Buttons Seperated.fbx";
    public static void PrepareAndBuildVerification() { PrepareAssets(); BuildVerification(); }
    public static void Inspect()
    {
        foreach (string path in new[] { "ConferenceTable", "OfficeChair", "Desk1", "Desk2", "Plant1", "Shelves1", "CeilingLight1", "Window", "Clock", "DocumentHolder" }.Select(n => Office + "(Prb)" + n + ".prefab").Concat(new[] { Phone }))
        {
            var go = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var renderers = go.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds; foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            Debug.Log("V2 ASSET " + path + " bounds=" + bounds + " colliders=" + go.GetComponentsInChildren<Collider>().Length);
            foreach (var r in renderers)
            {
                var mesh = r.GetComponent<MeshFilter>()?.sharedMesh;
                Debug.Log("V2 MESH " + AnimationUtility.CalculateTransformPath(r.transform, go.transform) + " bounds=" + r.bounds + " vertices=" + mesh?.vertexCount + " mats=" + string.Join(";", r.sharedMaterials.Select(m => m == null ? "NULL" : m.name + ":" + m.shader.name + ":" + m.color + ":" + m.mainTexture?.name)));
            }
            UnityEngine.Object.DestroyImmediate(go);
        }
    }
}
