using System;
using System.IO;
using Fusion;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class RallyVisualPhase3Build
{
    static void Require(bool condition, string reason) { if (!condition) throw new Exception(reason); }
    public static void RunVisualChecks()
    {
        foreach (string name in new[] { "VictoryBalconyArt", "WarehouseArt" })
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Resources/" + name + ".prefab");
            Require(root != null, "Missing finale art " + name);
            Require(root.GetComponentsInChildren<Collider>(true).Length == 0 && root.GetComponentsInChildren<Camera>(true).Length == 0 && root.GetComponentsInChildren<Animator>(true).Length == 0, "Art changes control/collision or creates runtime skeletons");
            Require(root.GetComponentsInChildren<NetworkObject>(true).Length == 0 && root.GetComponentsInChildren<NetworkBehaviour>(true).Length == 0, "Networked decoration");
            Require(root.GetComponentsInChildren<MeshRenderer>(true).Length <= 14, "Unbatched static decoration");
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true)) foreach (var material in renderer.sharedMaterials)
                Require(material != null && material.shader != null && material.shader.isSupported, "Missing/unsupported material");
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true)) Require(filter.sharedMesh != null && filter.sharedMesh.vertexCount > 0, "Missing baked static mesh");
            foreach (var lamp in root.GetComponentsInChildren<Light>()) Require(lamp.shadows == LightShadows.None, "Extra realtime shadow light");
            Require(root.GetComponentsInChildren<Light>().Length == (name == "VictoryBalconyArt" ? 1 : 0), "Unexpected lighting cost");
        }
        var balcony = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Resources/VictoryBalconyArt.prefab").GetComponent<FinaleBalconyPresentation>();
        Require(balcony != null && balcony.Models != null && balcony.Models.Valid && balcony.Spectators == 100, "Baked Low Poly People reference lost");
        for (int i = 0; i < 100; i++)
        {
            var at = new Vector3((i % 10 - 4.5f) * 1.8f, 0, 149 + i / 10 * 1.7f);
            Require(FinaleBalconyPresentation.CrowdBounds.Contains(at) && FinaleBalconyPresentation.CrowdBounds.Contains(at + Vector3.up * 2.2f), "Balcony instance culling bounds exclude audience");
        }
        string source = File.ReadAllText("Assets/Game/Scripts/Presentation/FinaleBalconyPresentation.cs");
        foreach (string forbidden in new[] { "MatchController", "Transcript", "PartyCredits", "Overall", "ElectionResults", "RallyAudienceState", "Rpc", "Microphone" })
            Require(!source.Contains(forbidden), "Cheer presentation depends on gameplay/content");
        Require(source.Contains("Quaternion.Euler(0, 180, 0), 2, celebrationTime"), "Cheering must always use imported wave state");
        Require(File.ReadAllText("Assets/Game/Scripts/Presentation/RallyImportedCrowd.cs").Contains("bounds ?? new Bounds(new Vector3(0,1,-4),new Vector3(24,5,18))"), "Original rally culling defaults changed");
        Debug.Log("VISUAL3 CHECKS PASS: valid local wrappers/materials/meshes; static batches <=14 per scene; no colliders/cameras/Animators/network objects; reused 100-person wave crowd inside correct culling bounds; cheer independent of speech; original rally defaults preserved.");
    }
}
