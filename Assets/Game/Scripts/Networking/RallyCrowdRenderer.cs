using UnityEngine;
using UnityEngine.Rendering;

// One presenter with shared instanced imported meshes (four-draw primitive fallback). No per-NPC GameObjects, Update callbacks,
// network objects, colliders or language-model calls. No secret data is available here.
public sealed class RallyCrowdRenderer : MonoBehaviour
{
    private MatchController match;
    private RallyImportedCrowd imported;
    public bool UsesImportedModels => imported != null;
    public int ImportedDrawCalls => imported?.DrawCalls ?? 0;
    private Mesh cube;
    private Material clothes, skin, dark;
    private readonly Matrix4x4[] bodies = new Matrix4x4[100], heads = new Matrix4x4[100], arms = new Matrix4x4[200], feetEyes = new Matrix4x4[400];
    private readonly float[] facing = new float[100];
    private int displayedCity = -1;
    public int VisibleSpectators { get; private set; }
    public double LastRenderCpuMs { get; private set; }
    private void Awake()
    {
        match = GetComponent<MatchController>();
        var models=Resources.Load<RallyCrowdModels>("RallyCrowdModels");
        if(models!=null && models.Valid)imported=new RallyImportedCrowd(models);
        // Unity's shared built-in cube is read once, and the temporary source is removed.
        var source = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube = source.GetComponent<MeshFilter>().sharedMesh;
        source.SetActive(false); Destroy(source);
        var template = Resources.Load<Material>("RallyCrowd");
        clothes = Make(template, new Color(.24f, .42f, .49f));
        skin = Make(template, new Color(.72f, .49f, .33f));
        dark = Make(template, new Color(.07f, .10f, .15f));
    }
    private static Material Make(Material template, Color color)
    { var material = new Material(template) { enableInstancing = true }; material.SetColor("_BaseColor", color); return material; }
    private void LateUpdate()
    {
        VisibleSpectators = match != null && match.IsUsable && match.CitiesGenerated &&
            match.Phase != MatchPhase.Cancelled && match.Phase != MatchPhase.ElectionNightPending && !match.InElectionRoom && !match.InBalcony && !match.InWarehouse && match.Phase != MatchPhase.MatchComplete ? 100 : 0;
        if (VisibleSpectators > 0 && displayedCity != match.CurrentCityIndex)
        { System.Array.Clear(facing, 0, facing.Length); displayedCity = match.CurrentCityIndex; }
        if (VisibleSpectators == 0 || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
        long began = System.Diagnostics.Stopwatch.GetTimestamp();
        Vector3 target = new Vector3(0, 0, 8); bool counterActive = match.CounterpropagandaWindowOpen;
        Vector3 counterPosition = target;
        if (counterActive && match.Runner.TryGetPlayerObject(match.Counterpropagandist, out var avatar) && avatar != null)
            counterPosition = avatar.transform.position;
        else counterActive = false;
        float time = Time.time;
        imported?.Begin();
        for (int i = 0; i < 100; i++)
        {
            Vector3 at = RallyAudienceState.Position(i);
            int visual = match.AudienceVisuals[i], reaction = visual & 3;
            // The first speaker's intermission has neutral body language as approved.
            // This is a phase presentation rule, not a fabricated assessment.
            if (match.Phase == MatchPhase.RoleTransition && match.CurrentSpeechIndex == 0) reaction = 0;
            bool looking = counterActive && (visual & 4) != 0 && (counterPosition - at).sqrMagnitude <= 36;
            Vector3 direction = (looking ? counterPosition : target) - at;
            float desired = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            facing[i] = Mathf.MoveTowardsAngle(facing[i], desired, Time.deltaTime * 150);
            float wave = Mathf.Sin(time * (reaction == 2 ? 10 : 5) + i * .73f);
            Quaternion turn = Quaternion.Euler(0, facing[i], 0);
            if(imported!=null){imported.Add(i,at,turn,reaction,time);continue;}
            bodies[i] = Pose(at, turn, new Vector3(0, 1.04f, 0), Quaternion.Euler(reaction == 1 ? 5 * wave : 0, 0, reaction == 2 ? 2 * wave : 0), new Vector3(.46f, .65f, .28f));
            Quaternion headTurn = Quaternion.Euler(reaction == 2 ? 4 * wave : 0, reaction == 1 ? 12 * wave : 0, 0);
            heads[i] = Pose(at, turn, new Vector3(0, 1.57f, 0), headTurn, new Vector3(.33f, .35f, .32f));
            for (int side = 0; side < 2; side++)
            {
                float sign = side == 0 ? -1 : 1;
                Vector3 arm = reaction == 2 ? new Vector3(sign * (.13f + .07f * wave), 1.17f, .32f) :
                    reaction == 1 ? new Vector3(sign * .30f, 1.50f + .08f * wave, .03f) : new Vector3(sign * .32f, .98f, 0);
                arms[i * 2 + side] = Pose(at, turn, arm, Quaternion.Euler(reaction == 2 ? 70 : 0, 0, reaction == 1 ? sign * 25 : 0), new Vector3(.13f, .52f, .14f));
                feetEyes[i * 4 + side] = Pose(at, turn, new Vector3(sign * .13f, .37f, 0), Quaternion.identity, new Vector3(.16f, .7f, .20f));
                feetEyes[i * 4 + 2 + side] = Pose(at, turn, new Vector3(0, 1.57f, 0) + headTurn * new Vector3(sign * .08f, .04f, .166f), headTurn, new Vector3(.045f, .055f, .025f));
            }
        }
        if(imported!=null)imported.Draw(time);
        else { Draw(clothes, bodies); Draw(skin, heads); Draw(clothes, arms); Draw(dark, feetEyes); }
        LastRenderCpuMs = (System.Diagnostics.Stopwatch.GetTimestamp() - began) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
    }
    private static Matrix4x4 Pose(Vector3 root, Quaternion turn, Vector3 offset, Quaternion rotation, Vector3 scale) => Matrix4x4.TRS(root + turn * offset, turn * rotation, scale);
    private void Draw(Material material, Matrix4x4[] matrices)
    {
        var parameters = new RenderParams(material) { worldBounds = new Bounds(new Vector3(0, 1, -4), new Vector3(24, 5, 18)),
            shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
        Graphics.RenderMeshInstanced(parameters, cube, 0, matrices);
    }
    private void OnDestroy() { Destroy(clothes); Destroy(skin); Destroy(dark); }
}
