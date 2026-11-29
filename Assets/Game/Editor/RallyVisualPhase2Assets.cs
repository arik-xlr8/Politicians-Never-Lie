using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public static partial class RallyVisualPhase2Build
{
    public const string Art = "Assets/Game/Art/Prefabs/ElectionRoom/";
    public const string RoomPath = Art + "Resources/ElectionHeadquarters.prefab";
    public const string Materials = "Assets/Game/Art/Materials/ElectionRoom/";
    private static readonly Dictionary<Material, Material> Converted = new Dictionary<Material, Material>();
    private static Material Material(string name, Color color, Texture texture = null)
    {
        string path = Materials + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, path); }
        material.SetColor("_BaseColor", color); material.SetFloat("_Smoothness", .2f);
        if (texture != null) material.SetTexture("_BaseMap", texture);
        material.enableInstancing = true; EditorUtility.SetDirty(material); return material;
    }
    private static Material Convert(Material source)
    {
        if (Converted.TryGetValue(source, out var found)) return found;
        string name = source.name.Replace("(Mat)", "").Replace(" ", "-");
        Color color = source.color;
        if (name.Contains("Glass")) color = new Color(.12f, .24f, .33f);
        var value = Material("Imported-" + name, color, source.mainTexture); Converted.Add(source, value); return value;
    }
    private static Bounds BoundsOf(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>(); var bounds = renderers[0].bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds); return bounds;
    }
    private static GameObject Imported(Transform parent, string path, Vector3 floor, Vector3 size, float yaw = 0)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        go.transform.SetParent(parent, false); go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var bounds = BoundsOf(go);
        // Scale in world axes by fitting before yaw, then rotate: use a parent wrapper for the fit.
        var wrapper = new GameObject(go.name + " / local wrapper"); wrapper.transform.SetParent(parent, false);
        go.transform.SetParent(wrapper.transform, true);
        wrapper.transform.localScale = new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
        bounds = BoundsOf(go); wrapper.transform.position += floor - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        foreach (var collider in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(collider);
        foreach (var light in go.GetComponentsInChildren<Light>(true)) UnityEngine.Object.DestroyImmediate(light);
        foreach (var renderer in go.GetComponentsInChildren<Renderer>()) renderer.sharedMaterials = renderer.sharedMaterials.Select(Convert).ToArray();
        return go;
    }
    private static GameObject OfficeModel(Transform parent, string name, Vector3 floor, Vector3 size, float yaw = 0) => Imported(parent, Office + "(Prb)" + name + ".prefab", floor, size, yaw);
    private static void Box(Transform parent, string name, Vector3 center, Vector3 size, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name; go.transform.SetParent(parent, false); go.transform.localPosition = center; go.transform.localScale = size;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>()); go.GetComponent<Renderer>().sharedMaterial = material;
        go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
    }
    private static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1); rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height); return rect;
    }
    private static Text Label(Transform parent, string name, float x, float y, float width, float height, int size, Color color)
    {
        var text = Rect(parent, name, x, y, width, height).gameObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize = size; text.color = color;
        text.supportRichText = false; text.raycastTarget = false; text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
        return text;
    }
    public static void PrepareAssets()
    {
        Directory.CreateDirectory(Art + "Resources"); Directory.CreateDirectory(Materials); AssetDatabase.Refresh(); Converted.Clear();
        var room = new GameObject("Election Headquarters / Visual Phase 2"); var root = room.transform;
        var display = room.AddComponent<ElectionRoomPresentation>();
        var wall = Material("Warm-plaster", new Color(.78f, .79f, .75f)); var navy = Material("Navy", new Color(.08f, .17f, .23f));
        var floor = Material("Stone", new Color(.39f, .43f, .44f)); var trim = Material("Oak", new Color(.48f, .30f, .18f));
        var ceiling = Material("Ceiling", new Color(.87f, .88f, .84f)); var frame = Material("TV-frame", new Color(.025f, .035f, .045f));
        Box(root, "Floor", new Vector3(0, -.25f, 80), new Vector3(19, .51f, 19), floor);
        Box(root, "Ceiling", new Vector3(0, 6.1f, 80), new Vector3(19, .2f, 19), ceiling);
        foreach (int side in new[] { -1, 1 }) {
            Box(root, "Side wall", new Vector3(side * 9.5f, 3, 80), new Vector3(.5f, 6, 19), wall);
            Box(root, "Side wainscot", new Vector3(side * 9.22f, .6f, 80), new Vector3(.08f, 1.2f, 19), navy);
            OfficeModel(root, "Window", new Vector3(side * 9.16f, 2, 79), new Vector3(.1f, 2.7f, 3.3f), side == -1 ? 180 : 0);
            OfficeModel(root, "Shelves1", new Vector3(side * 8.95f, 0, 84), new Vector3(.5f, 2.3f, 2.2f));
            OfficeModel(root, "Plant1", new Vector3(side * 8.8f, 0, 72), new Vector3(.65f, 1.2f, .65f));
        }
        Box(root, "Back wall", new Vector3(0, 3, 70.5f), new Vector3(19, 6, .5f), wall);
        Box(root, "Results wall", new Vector3(0, 3, 88), new Vector3(19, 6, .5f), navy);
        for (int x = -9; x <= 9; x += 3) Box(root, "Floor joint", new Vector3(x, .008f, 80), new Vector3(.018f, .008f, 18.5f), ceiling);
        for (int z = 72; z <= 87; z += 3) Box(root, "Floor joint", new Vector3(0, .008f, z), new Vector3(18.5f, .008f, .018f), ceiling);
        for (int seat = 0; seat < 2; seat++) {
            int side = seat == 0 ? -1 : 1;
            OfficeModel(root, "ConferenceTable", new Vector3(side * 2.5f, 0, 85), new Vector3(4.95f, 1.3f, 1.4f), 90);
            OfficeModel(root, "OfficeChair", new Vector3(side * 2, 0, 74.6f), new Vector3(.75f, 1.2f, .8f));
            OfficeModel(root, "Desk1", new Vector3(side * 2, 0, 77.5f), new Vector3(1.5f, .9f, .7f), 90);
            OfficeModel(root, "DocumentHolder", new Vector3(side * 3, 1.3f, 85), new Vector3(.4f, .1f, .3f));
            OfficeModel(root, "CeilingLight1", new Vector3(side * 3.5f, 4.8f, 79), new Vector3(.3f, 1.2f, 3.7f));
        }
        foreach (float x in new[] { -3.7f, -1.2f, 1.2f, 3.7f }) OfficeModel(root, "OfficeChair", new Vector3(x, 0, 83.8f), new Vector3(.75f, 1.2f, .8f));
        Box(root, "TV frame", new Vector3(0, 3.6f, 87.55f), new Vector3(12f, 4.75f, .2f), frame);
        Box(root, "Campaign stripe", new Vector3(0, .9f, 87.7f), new Vector3(17, .06f, .06f), trim);
        var lightObject = new GameObject("Single soft room light"); lightObject.transform.SetParent(root, false); lightObject.transform.position = new Vector3(0, 4.7f, 80);
        var light = lightObject.AddComponent<Light>(); light.type = LightType.Point; light.range = 18; light.intensity = 1.8f; light.color = new Color(1, .91f, .8f); light.shadows = LightShadows.None;
        display.Handsets = new Transform[2]; display.PhoneLabels = new TextMesh[2];
        for (int i = 0; i < 2; i++) {
            Vector3 point = RallyElectionRoom.PhonePosition(i);
            var phone = Imported(root, Phone, new Vector3(point.x, .93f, point.z), new Vector3(.72f, .31f, .42f), 180);
            display.Handsets[i] = phone.GetComponentsInChildren<Transform>().Single(t => t.name == "Phone Handset");
            var sign = new GameObject("Public phone label " + i); sign.transform.SetParent(root, false); sign.transform.position = point + new Vector3(i == 0 ? -.95f : .95f, .05f, -.05f);
            var text = sign.AddComponent<TextMesh>(); text.fontSize = 64; text.characterSize = .008f; text.anchor = TextAnchor.MiddleCenter; text.color = new Color(.11f, .21f, .28f); text.richText = false;
            display.PhoneLabels[i] = text;
            Box(root, "Phone label backing", sign.transform.position + new Vector3(0, 0, .02f), new Vector3(1.2f, .22f, .02f), ceiling);
        }
        var canvasObject = new GameObject("Public election television", typeof(RectTransform), typeof(Canvas));
        canvasObject.transform.SetParent(root, false); canvasObject.transform.localPosition = new Vector3(0, 3.6f, 87.43f); canvasObject.transform.localScale = Vector3.one * .009f;
        var canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.GetComponent<RectTransform>().sizeDelta = new Vector2(1300, 500);
        var background = canvasObject.AddComponent<Image>(); background.color = new Color(.95f, .97f, .98f); background.raycastTarget = false;
        Color ink = new Color(.07f, .14f, .20f), blue = new Color(.12f, .35f, .62f), green = new Color(.08f, .40f, .32f);
        display.Title = Label(canvas.transform, "Current public city", 30, 18, 1240, 60, 46, blue);
        display.Status = Label(canvas.transform, "Public phase", 30, 77, 1240, 40, 28, ink);
        display.First = Label(canvas.transform, "First reported candidate", 30, 125, 610, 90, 34, blue);
        display.Second = Label(canvas.transform, "Second reported candidate", 670, 125, 600, 90, 34, green);
        display.Progress = Label(canvas.transform, "Counted progress", 30, 216, 1240, 36, 26, ink);
        var bar = Rect(canvas.transform, "Progress track", 30, 256, 1240, 10).gameObject.AddComponent<Image>(); bar.color = new Color(.8f, .85f, .88f); bar.raycastTarget = false;
        var fill = new GameObject("Authorized counted fraction", typeof(RectTransform), typeof(Image)).GetComponent<Image>(); fill.transform.SetParent(bar.transform, false); fill.color = blue; fill.raycastTarget = false;
        fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = Vector2.one; fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero; display.ProgressFill = fill;
        display.Scoreboard = Label(canvas.transform, "City win tally", 30, 282, 1240, 38, 26, ink);
        display.Cities = Label(canvas.transform, "Revealed city progress", 30, 326, 1240, 164, 25, ink);
        PrefabUtility.SaveAsPrefabAsset(room, RoomPath); UnityEngine.Object.DestroyImmediate(room); AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        Debug.Log("VISUAL2 ASSETS READY: imported office, two separated handsets, one non-shadow light, camera-free public TV. Original gameplay colliders retained.");
    }
}
