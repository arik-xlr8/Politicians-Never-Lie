using UnityEngine;

// Cosmetic single-shot sequence. Timing comes exclusively from the existing Host action epoch.
// No input, network RPC, damage, scoring or persistent decal system.
public sealed class FinaleShotPresentation : MonoBehaviour
{
    private Transform flash, impact, avatar;
    private WarehouseFallPresentation fall;
    private Material flashMaterial, impactMaterial;
    private int lastEpoch = -1;
    public bool Initialized => flash != null && impact != null;
    public int ShotCount { get; private set; }
    public static bool FlashVisible(float elapsed) => elapsed >= 1 && elapsed < 1.10f;
    public static bool ImpactVisible(float elapsed) => elapsed >= 1.06f && elapsed < 1.51f;
    private Transform Sphere(string name, Transform parent, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name = name; go.transform.SetParent(parent, false);
        Destroy(go.GetComponent<Collider>()); go.GetComponent<Renderer>().sharedMaterial = material;
        go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go.transform;
    }
    void Awake()
    {
        fall = gameObject.AddComponent<WarehouseFallPresentation>();
        flashMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")); flashMaterial.color = new Color(1,.75f,.22f);
        impactMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")); impactMaterial.color = new Color(.55f,.06f,.07f);
        flash = Sphere("Single muzzle flash", transform, flashMaterial); flash.localScale = new Vector3(.21f,.21f,.36f); flash.gameObject.SetActive(false);
        impact = new GameObject("Brief restrained impact").transform; impact.SetParent(transform,false);
        for (int i=0;i<7;i++)
        {
            var dot=Sphere("Impact fleck",impact,impactMaterial);
            dot.localPosition=new Vector3(Mathf.Sin(i*2.4f)*.10f,Mathf.Cos(i*2.4f)*.09f,0);
            dot.localScale=Vector3.one*(i==0?.065f:.025f);
        }
        impact.gameObject.SetActive(false);
        // Playback uses the bounded local SFX bus.

    }
    public void Present(bool active, int epoch, float elapsed, Transform muzzle, Transform losingAvatar)
    {
        if (avatar != losingAvatar)
        {
            avatar=losingAvatar;
        }
        if (active && elapsed>=1 && ShotCount==0 && epoch!=lastEpoch)
        {
            lastEpoch=epoch; ShotCount++;
            if(elapsed<2)PresentationAudio.Instance?.Effect(14,muzzle.position,.85f); // Late observers do not hear a replay.
        }
        flash.gameObject.SetActive(active && FlashVisible(elapsed));
        impact.gameObject.SetActive(active && ImpactVisible(elapsed));
        flash.position=muzzle.TransformPoint(Vector3.forward*.5f)+muzzle.forward*.06f; flash.rotation=muzzle.rotation;
        fall.Present(active,epoch,elapsed,avatar);
        impact.position=avatar!=null ? avatar.TransformPoint(new Vector3(0,1.25f,.38f)) : RallyWarehouse.Seat(false)+new Vector3(0,1.25f,-.38f);
        if(avatar!=null)impact.rotation=avatar.rotation;
        impact.localScale=Vector3.one*(1+Mathf.Clamp01((elapsed-1.06f)/.3f)*.6f);
    }
    private void RestoreAvatar(){if(fall!=null)fall.Restore();}
    void OnDestroy(){RestoreAvatar();Destroy(flashMaterial);Destroy(impactMaterial);}
}
