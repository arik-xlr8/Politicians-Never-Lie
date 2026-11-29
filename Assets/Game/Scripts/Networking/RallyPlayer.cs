using System.Linq;
using Fusion;
using UnityEngine;

[RequireComponent(typeof(NetworkCharacterController))]
public sealed class RallyPlayer : NetworkBehaviour
{
    public const float WalkSpeed = 4f;
    [SerializeField] private Camera viewCamera;
    [SerializeField] private AudioListener viewListener;
    [SerializeField] private Renderer[] avatarRenderers;

    [Networked] public RallyRole Role { get; private set; }
    [Networked] public float Yaw { get; private set; }
    [Networked] public float Pitch { get; private set; }

    public Camera ViewCamera => viewCamera;
    public bool IsUsable => Object != null && Object.IsValid;
    private NetworkCharacterController movement;
    private MatchController match;
    private FusionLauncher launcher;
    private float renderedPitch;

    private void Awake()
    {
        movement = GetComponent<NetworkCharacterController>();
        // This controller already applies Runner.DeltaTime and clamps its speed.
        movement.maxSpeed = WalkSpeed;
        movement.acceleration = 25f;
        movement.braking = 25f;
        movement.rotationSpeed = 0f; // FPS facing comes from look, not strafe direction.
        movement.jumpImpulse = 0f;
        SetLocalPresentation(false);
    }

    public override void Spawned()
    {
        match = Runner.GetAllBehaviours<MatchController>().FirstOrDefault();
        launcher = Runner.GetComponent<RallySessionLink>()?.Launcher;
        renderedPitch = Pitch;
        if (HasInputAuthority && launcher != null) launcher.AttachLocalPlayer(this);
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority && !HasInputAuthority) return;
        bool active = match != null && match.CanLookPlayer(Object.InputAuthority);
        Vector3 direction = Vector3.zero;
        if (active && GetInput(out RallyPlayerInput input) && input.GameplayActive &&
            input.SpeechStartTick == match.MovementInputTick)
        {
            // Clients submit intent only, never position, speed, role or teleport commands.
            Vector2 move = Finite(input.Move) ? Vector2.ClampMagnitude(input.Move, 1f) : Vector2.zero;
            Vector2 look = Finite(input.LookDelta) ? input.LookDelta : Vector2.zero;
            Yaw = Mathf.Repeat(Yaw + Mathf.Clamp(look.x, -180f, 180f), 360f);
            Pitch = Mathf.Clamp(Pitch + Mathf.Clamp(look.y, -180f, 180f), -85f, 85f);
            if (match.CanMovePlayer(Object.InputAuthority)) direction = Quaternion.Euler(0, Yaw, 0) * new Vector3(move.x, 0, move.y);
            else movement.Velocity = Vector3.zero;
        }
        else
        {
            // Menus, focus loss and missing input must not leave a player walking.
            var velocity = movement.Velocity;
            movement.Velocity = new Vector3(0, velocity.y, 0);
        }

        movement.Move(direction);
        transform.rotation = Quaternion.Euler(0, Yaw, 0);
        Vector3 bounded = RallyArena.ConstrainPosition(Role, transform.position);
        if ((bounded - transform.position).sqrMagnitude > 0.000001f)
        {
            // Use Fusion's movement teleport API so correction updates its state,
            // CharacterController and interpolation history together.
            movement.Teleport(bounded, transform.rotation);
            movement.Velocity = Vector3.zero;
        }
    }

    private static bool Finite(Vector2 value) =>
        !float.IsNaN(value.x) && !float.IsInfinity(value.x) &&
        !float.IsNaN(value.y) && !float.IsInfinity(value.y);

    public bool PositionPlayerOnStage() => PositionForRole(RallyRole.Speaker);
    public bool PositionPlayerInAudience() => PositionForRole(RallyRole.Audience);

    public bool PositionForElection(int seat)
    {
        if (!IsUsable || !HasStateAuthority || match == null || (match.Phase != MatchPhase.ElectionNightPending && match.Phase != MatchPhase.ElectionCounting) ||
            (seat != 0 && seat != 1) || Object.InputAuthority != (seat == 0 ? match.PlayerOne : match.PlayerTwo)) return false;
        Role = RallyRole.ElectionGuest; Yaw = 0; Pitch = 0;
        movement.Teleport(RallyElectionRoom.Seat(seat), Quaternion.identity);
        movement.Velocity = Vector3.zero;
        return true;
    }

    public bool PositionForBalcony()
    {
        if (!IsUsable || !HasStateAuthority || match == null || match.Phase != MatchPhase.VictoryAnnouncement ||
            (Object.InputAuthority != match.PlayerOne && Object.InputAuthority != match.PlayerTwo)) return false;
        bool winner = Object.InputAuthority == match.ElectionWinner;
        Role = winner ? RallyRole.BalconyWinner : RallyRole.BalconyObserver;
        Yaw = 0; Pitch = 20;
        movement.Teleport(RallyBalcony.Seat(winner), Quaternion.identity); movement.Velocity = Vector3.zero;
        return true;
    }

    public bool PositionForWarehouse()
    {
        if (!IsUsable || !HasStateAuthority || match == null || match.Phase != MatchPhase.WarehouseFinalPending ||
            (Object.InputAuthority != match.PlayerOne && Object.InputAuthority != match.PlayerTwo)) return false;
        bool winner = Object.InputAuthority == match.ElectionWinner;
        Role = winner ? RallyRole.WarehouseWinner : RallyRole.WarehouseObserver;
        Yaw = winner ? 0 : 180; Pitch = 0;
        movement.Teleport(RallyWarehouse.Seat(winner), Quaternion.Euler(0,Yaw,0)); movement.Velocity = Vector3.zero;
        return true;
    }

    private bool PositionForRole(RallyRole role)
    {
        if (!IsUsable || !HasStateAuthority || launcher == null || launcher.Arena == null) return false;
        Transform spawn = role == RallyRole.Speaker ? launcher.Arena.StageSpawn : launcher.Arena.AudienceSpawn;
        Role = role;
        Yaw = spawn.eulerAngles.y;
        Pitch = 0;
        movement.Teleport(spawn.position, spawn.rotation);
        movement.Velocity = Vector3.zero;
        return true;
    }

    public void SetLocalPresentation(bool enabled)
    {
        if (viewCamera != null) viewCamera.enabled = enabled;
        if (viewListener != null) viewListener.enabled = enabled;
        if (avatarRenderers != null)
            foreach (var avatar in avatarRenderers)
                if (avatar != null) avatar.enabled = !enabled;
    }

    private void LateUpdate()
    {
        if (!IsUsable || !HasInputAuthority || viewCamera == null) return;
        // Pitch is presentation only here. Root position/yaw are rendered by Fusion's
        // NetworkCharacterController, never overwritten in Update or LateUpdate.
        renderedPitch = Mathf.Lerp(renderedPitch, Pitch, 1f - Mathf.Exp(-40f * Time.deltaTime));
        viewCamera.transform.localRotation = Quaternion.Euler(renderedPitch, 0, 0);
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        SetLocalPresentation(false);
        if (launcher != null) launcher.DetachLocalPlayer(this);
    }

    private void OnDestroy()
    {
        if (launcher != null) launcher.DetachLocalPlayer(this);
    }
}
