using System.Linq;
using UnityEngine;

// Cosmetic selection only. The existing Renderer visibility, root, collider and
// Fusion input identity stay owned by RallyPlayer. No Animator/root motion.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class PoliticianAvatarPresentation : MonoBehaviour
{
    [SerializeField] private Mesh[] appearances;
    [SerializeField] private Material[] materials;
    public int AppearanceIndex { get; private set; } = -1;
    private RallyPlayer player;
    private MatchController match;
    private void Awake() { player = GetComponentInParent<RallyPlayer>(); }
    private void LateUpdate()
    {
        if (AppearanceIndex >= 0 || player == null || !player.IsUsable) return;
        if (match == null) match = player.Runner.GetAllBehaviours<MatchController>().FirstOrDefault();
        if (match == null || !match.IsUsable) return;
        var identity = player.Object.InputAuthority;
        int index = identity == match.PlayerOne ? 0 : identity == match.PlayerTwo ? 1 : -1;
        if (index < 0 || appearances == null || materials == null || appearances.Length != 2 || materials.Length != 2) return;
        GetComponent<MeshFilter>().sharedMesh = appearances[index];
        GetComponent<MeshRenderer>().sharedMaterial = materials[index];
        AppearanceIndex = index;
        if(GetComponent<PoliticianMotion>()==null)gameObject.AddComponent<PoliticianMotion>();
        // Selection is immutable for this spawned avatar; no per-frame work afterwards.
        enabled = false;
    }
}
