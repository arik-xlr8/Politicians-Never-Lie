using UnityEngine;

// Identical local geometry, no votes, finances or network objects in this room.
public sealed class RallyElectionRoom : MonoBehaviour
{
    private Material paper, blue, wood;
    private readonly Transform[] receivers = new Transform[2];
    private readonly TextMesh[] phoneLabels = new TextMesh[2];
    private ElectionRoomPresentation presentation;
    public const float PhoneReach = 1.8f;
    public static Vector3 PhonePosition(int seat) => new Vector3(seat == 0 ? -2 : 2, 1.1f, 77.5f);
    public static bool WithinPhoneReach(int seat, Vector3 position)
    {
        if (seat < 0 || seat > 1 || float.IsNaN(position.x) || float.IsNaN(position.y) || float.IsNaN(position.z)) return false;
        return Vector3.Distance(PhonePosition(seat), position + Vector3.up) <= PhoneReach;
    }
    public void ShowPhoneUse(MatchController match)
    {
        for (int seat = 0; seat < 2; seat++)
        {
            var player = seat == 0 ? match.PlayerOne : match.PlayerTwo;
            bool usingPhone = match.PhoneInUseFor(player);
            receivers[seat].position = PhonePosition(seat) + (usingPhone ? new Vector3(0,.55f,-.25f) : new Vector3(0,.2f,0));
            receivers[seat].rotation = Quaternion.Euler(usingPhone ? -35 : 0,0,0);
            string label = match.DisplayLabelFor(player) + (usingPhone ? " · KULLANILIYOR" : " · TELEFON");
            if (phoneLabels[seat].text != label) phoneLabels[seat].text = label;
        }
        if (presentation != null) presentation.Present(match);
    }
    public static Vector3 Seat(int seat) => new Vector3(seat == 0 ? -2 : 2, .05f, 76);
    public static Vector3 Constrain(Vector3 p)
    {
        p.x = Mathf.Clamp(p.x, -8.5f, 8.5f); p.z = Mathf.Clamp(p.z, 72, 87);
        if (p.y < -.25f || p.y > .5f) p.y = .05f;
        return p;
    }
    private Material Make(Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var material = new Material(shader); material.color = color; return material;
    }
    private GameObject Box(string name, Vector3 position, Vector3 size, Material material)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube); obj.name = name;
        obj.transform.SetParent(transform, false); obj.transform.position = position; obj.transform.localScale = size;
        obj.GetComponent<Renderer>().sharedMaterial = material; return obj;
    }
    private void Awake()
    {
        paper = Make(new Color(.85f,.88f,.87f)); blue = Make(new Color(.18f,.34f,.45f)); wood = Make(new Color(.46f,.38f,.28f));
        Box("Election floor", new Vector3(0,-.25f,80), new Vector3(19,.5f,19), paper);
        Box("Count board", new Vector3(0,3,88), new Vector3(17,6,.5f), blue);
        Box("Left wall", new Vector3(-9.5f,2,80), new Vector3(.5f,4,19), paper);
        Box("Right wall", new Vector3(9.5f,2,80), new Vector3(.5f,4,19), paper);
        Box("Back wall", new Vector3(0,2,70.5f), new Vector3(19,4,.5f), paper);
        Box("Election desk", new Vector3(0,.65f,85), new Vector3(10,1.3f,1.4f), wood);
        for (int seat = 0; seat < 2; seat++)
        {
            Vector3 phone = PhonePosition(seat);
            Box("Phone desk " + seat, new Vector3(phone.x,.45f,phone.z), new Vector3(1.5f,.9f,.7f), wood);
            Box("Phone base " + seat, phone, new Vector3(.65f,.18f,.4f), blue);
            Box("Phone keypad " + seat, phone + new Vector3(0,.1f,-.1f), new Vector3(.22f,.03f,.15f), paper);
            receivers[seat] = Box("Phone receiver " + seat, phone + Vector3.up*.2f, new Vector3(.75f,.13f,.16f), blue).transform;
            var label = new GameObject("Phone identity " + seat); label.transform.SetParent(transform,false);
            label.transform.position = phone + new Vector3(0,.8f,0);
            phoneLabels[seat] = label.AddComponent<TextMesh>(); phoneLabels[seat].anchor = TextAnchor.MiddleCenter;
            phoneLabels[seat].characterSize = .023f; phoneLabels[seat].fontSize = 64; phoneLabels[seat].color = Color.white;
        }
        var sign = new GameObject("Election room title"); sign.transform.SetParent(transform, false);
        sign.transform.position = new Vector3(0,4.7f,87.7f);
        var text = sign.AddComponent<TextMesh>(); text.text = "SEÇİM GECESİ"; text.fontSize = 72; text.characterSize = .075f;
        text.anchor = TextAnchor.MiddleCenter; text.color = Color.white;
        var headquarters = Resources.Load<GameObject>("ElectionHeadquarters");
        if (headquarters != null)
        {
            // Keep every existing collider, interaction point and movement boundary.
            foreach (var renderer in GetComponentsInChildren<Renderer>()) renderer.enabled = false;
            presentation = Instantiate(headquarters, transform, false).GetComponent<ElectionRoomPresentation>();
        }
    }
    private void OnDestroy() { Destroy(paper); Destroy(blue); Destroy(wood); }
}
