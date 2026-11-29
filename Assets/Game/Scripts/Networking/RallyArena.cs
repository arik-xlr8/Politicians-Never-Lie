using UnityEngine;

public enum RallyRole { Audience, Speaker, ElectionGuest, BalconyWinner, BalconyObserver, WarehouseWinner, WarehouseObserver }

// Static, identical geometry on both peers. The prefab is instantiated at the
// origin before StartGame; it contains no network objects or local random data.
public sealed class RallyArena : MonoBehaviour
{
    [SerializeField] private Transform stageSpawn;
    [SerializeField] private Transform audienceSpawn;
    public Transform StageSpawn => stageSpawn;
    public Transform AudienceSpawn => audienceSpawn;

    // Safety limits sit just beyond the physical rails' capsule contact points.
    // Applied in the host simulation, and mirrored by the owner's prediction.
    public static Vector3 ConstrainPosition(RallyRole role, Vector3 position)
    {
        if (role == RallyRole.BalconyWinner || role == RallyRole.BalconyObserver) return RallyBalcony.Constrain(position);
        if (role == RallyRole.WarehouseWinner || role == RallyRole.WarehouseObserver) return RallyWarehouse.Constrain(position, role == RallyRole.WarehouseWinner);
        if (role == RallyRole.ElectionGuest) return RallyElectionRoom.Constrain(position);
        bool speaker = role == RallyRole.Speaker;
        position.x = Mathf.Clamp(position.x, speaker ? -5.7f : -11.6f, speaker ? 5.7f : 11.6f);
        position.z = Mathf.Clamp(position.z, speaker ? 5.3f : -11.6f, speaker ? 10.7f : 4.1f);
        float floor = speaker ? 1f : 0f;
        // No jumping or vertical input in Task 2. Recover if geometry/physics
        // ever lets a capsule fall out of its assigned area.
        if (position.y < floor - 0.25f || position.y > floor + 0.5f) position.y = floor + 0.05f;
        return position;
    }
}
