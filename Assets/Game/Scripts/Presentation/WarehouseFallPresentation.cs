using UnityEngine;

// One local, deterministic presentation driven by the existing authoritative action tick.
// Never moves the Fusion root/collider, changes identity, or creates a physics/combat system.
[DefaultExecutionOrder(10000)]
public sealed class WarehouseFallPresentation : MonoBehaviour
{
    public const float StartTime = 1.06f, SettledTime = 2.45f, FloorHeight = .035f;
    public bool Started { get; private set; }
    public bool Settled => Started && elapsed >= SettledTime;
    public int Epoch { get; private set; }
    public int Starts { get; private set; }
    public Transform Body => body;
    public float Elapsed => elapsed;
    public Bounds BodyBounds => bodyRenderer != null ? bodyRenderer.bounds : default;
    Transform body; MeshFilter filter; Mesh savedMesh, fallMesh;
    Renderer bodyRenderer; bool savedVisible, motionEnabled;
    PoliticianMotion motion;
    Vector3 localPosition, anchor, savedCameraPosition; Quaternion localRotation, facing, savedCameraRotation;
    Camera observerCamera; Vector3[] rest, posed;
    float elapsed = StartTime, appliedTime = -1;
    Vector3 heldPosition; Quaternion heldRotation;

    public void Present(bool active, int epoch, float time, Transform losingAvatar)
    {
        if (!active || float.IsNaN(time) || float.IsInfinity(time) || time < StartTime) return;
        if (!Started)
        {
            if (losingAvatar == null) return;
            var identity = losingAvatar.GetComponent<PoliticianAvatarPresentation>();
            var data = Resources.Load<PoliticianMotionData>("PoliticianMotion");
            if (identity == null || identity.AppearanceIndex < 0 || data == null || !data.Valid) return;
            body = losingAvatar; filter = body.GetComponent<MeshFilter>(); bodyRenderer = body.GetComponent<Renderer>();
            if (filter == null || bodyRenderer == null) return;
            localPosition = body.localPosition; localRotation = body.localRotation;
            savedMesh = filter.sharedMesh; savedVisible = bodyRenderer.enabled;
            motion = body.GetComponent<PoliticianMotion>(); motionEnabled = motion != null && motion.enabled;
            if (motion != null) motion.enabled = false;
            // Identical starting pose on both peers, independent of idle phase or hidden own mesh.
            fallMesh = Instantiate(data.poses[identity.AppearanceIndex * 48]); fallMesh.name = "Local finale fall pose";
            fallMesh.MarkDynamic(); rest = fallMesh.vertices; posed = new Vector3[rest.Length]; filter.sharedMesh = fallMesh;
            bodyRenderer.enabled = true;
            anchor = RallyWarehouse.Seat(false); facing = Quaternion.Euler(0,180,0);
            var player = body.GetComponentInParent<RallyPlayer>();
            if (player != null && player.HasInputAuthority && player.ViewCamera != null)
            {
                observerCamera = player.ViewCamera;
                savedCameraPosition = observerCamera.transform.localPosition; savedCameraRotation = observerCamera.transform.localRotation;
            }
            Epoch = epoch; Started = true; Starts++;
        }
        // A stale sample/new epoch cannot rewind or restart this one-shot scene.
        if (epoch == Epoch) elapsed = Mathf.Max(elapsed, Mathf.Min(time, SettledTime));
        ApplyPose();
    }
    static float Ease(float a, float b, float t) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    public static float BackAngle(float t)
    {
        if (t < StartTime) return 0;
        if (t < 1.30f) return 12 * Ease(StartTime,1.30f,t);
        if (t < 2.12f) return Mathf.Lerp(12,92,Ease(1.30f,2.12f,t));
        return Mathf.Lerp(92,90,Ease(2.12f,SettledTime,t));
    }
    public static Vector3 PoseVertex(Vector3 v, float t)
    {
        float buckle = Ease(StartTime,1.55f,t) * (1 - .7f * Ease(1.8f,SettledTime,t));
        float weight = Ease(.48f,.95f,v.y);
        var hip = new Vector3(0,.82f,0);
        var bent = hip + Quaternion.Euler(18*buckle,0,0)*(v-hip);
        v = Vector3.Lerp(v,bent,weight);
        v.y -= .09f*buckle*weight;
        return v;
    }
    void ApplyPose()
    {
        if (body == null) return;
        if (appliedTime != elapsed)
        {
            appliedTime = elapsed;
            float roll = 5 * Ease(1.35f,2.12f,elapsed) * (1 - .6f*Ease(2.12f,SettledTime,elapsed));
            heldRotation = facing * Quaternion.Euler(-BackAngle(elapsed),0,roll);
            heldPosition = anchor + facing * new Vector3(.10f*Ease(1.3f,2.12f,elapsed),0,-.16f*Ease(1.3f,2.12f,elapsed));
            float lowest = float.PositiveInfinity;
            for (int i=0;i<rest.Length;i++)
            {
                posed[i] = PoseVertex(rest[i],elapsed);
                lowest = Mathf.Min(lowest,(heldRotation * Vector3.Scale(posed[i],body.lossyScale)).y);
            }
            // Actual mesh support, not a guessed capsule radius. Small damped landing, then exact rest.
            float bounce = elapsed > 2.12f && elapsed < SettledTime ? .035f*Mathf.Sin(Mathf.PI*Mathf.InverseLerp(2.12f,SettledTime,elapsed)) : 0;
            float ground = Mathf.Max(0,FloorHeight-(heldPosition.y+lowest));
            heldPosition.y += ground + bounce;
            // Remove the original foot clearance smoothly as the body reaches the floor.
            float clearance = heldPosition.y+lowest-FloorHeight;
            heldPosition.y -= Mathf.Max(0,clearance-bounce)*Ease(1.3f,2.12f,elapsed);
            fallMesh.vertices = posed; fallMesh.RecalculateNormals(); fallMesh.RecalculateBounds();
        }
        body.SetPositionAndRotation(heldPosition,heldRotation);
    }
    void LateUpdate()
    {
        if (!Started || body == null) return;
        ApplyPose(); // Keep the final pose through the existing fade and MatchComplete boundary.
        if (observerCamera != null && observerCamera.enabled)
        {
            observerCamera.transform.SetPositionAndRotation(new Vector3(-1.5f,2.6f,207),
                Quaternion.LookRotation(new Vector3(1.5f,.65f,209.7f)-new Vector3(-1.5f,2.6f,207)));
        }
    }
    public void Restore()
    {
        if (body != null)
        {
            body.localPosition = localPosition; body.localRotation = localRotation;
            if (filter != null) filter.sharedMesh = savedMesh;
            if (bodyRenderer != null) bodyRenderer.enabled = savedVisible;
            if (motion != null) motion.enabled = motionEnabled;
        }
        if (observerCamera != null)
        { observerCamera.transform.localPosition = savedCameraPosition; observerCamera.transform.localRotation = savedCameraRotation; }
        if (fallMesh != null) { if (Application.isPlaying) Destroy(fallMesh); else DestroyImmediate(fallMesh); }
        body = null; observerCamera = null; fallMesh = null;
    }
    void OnDestroy() => Restore();
}
