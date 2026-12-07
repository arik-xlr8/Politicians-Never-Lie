using System;
using System.Linq;
using Fusion;
using UnityEngine;

// Lives alongside MatchController. Observes its state without replacing any
// Task 1 phase, timer, roster, city generation or cancellation logic.
public sealed class RallyPlayerSpawner : NetworkBehaviour
{
    [SerializeField] private NetworkObject playerPrefab;
    private MatchController match;
    private NetworkObject firstAvatar;
    private NetworkObject secondAvatar;
    private bool spawnedPlayers;

    public override void Spawned() => match = GetComponent<MatchController>();

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority || match == null || !match.IsUsable) return;
        if (match.Phase == MatchPhase.Cancelled)
        {
            CleanupPlayers();
            return;
        }
        if (match.Phase != MatchPhase.RallySpeech || spawnedPlayers) return;
        if (!Runner.ActivePlayers.Contains(match.PlayerOne) || !Runner.ActivePlayers.Contains(match.PlayerTwo)) return;
        try
        {
            firstAvatar = SpawnPlayer(match.PlayerOne);
            secondAvatar = SpawnPlayer(match.PlayerTwo);
            spawnedPlayers = true;
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            match.CancelMatch("Player spawn failed. Match cancelled; no winner.");
            CleanupPlayers();
        }
    }

    private NetworkObject SpawnPlayer(PlayerRef player)
    {
        if (Runner.TryGetPlayerObject(player, out var existing) && existing != null && existing.IsValid)
            throw new InvalidOperationException("Player already has an avatar.");
        var launcher = Runner.GetComponent<RallySessionLink>()?.Launcher;
        if (launcher == null || launcher.Arena == null || playerPrefab == null)
            throw new InvalidOperationException("Rally arena or player prefab is missing.");
        bool speaker = player == match.CurrentSpeaker;
        Transform spawn = speaker ? launcher.Arena.StageSpawn : launcher.Arena.AudienceSpawn;
        var avatar = Runner.Spawn(playerPrefab, spawn.position, spawn.rotation, player);
        try
        {
            var controller = avatar.GetComponent<RallyPlayer>();
            if (controller == null || !(speaker ? controller.PositionPlayerOnStage() : controller.PositionPlayerInAudience()))
                throw new InvalidOperationException("Could not assign authoritative rally role.");
            Runner.SetPlayerObject(player, avatar);
            return avatar;
        }
        catch
        {
            Runner.Despawn(avatar);
            throw;
        }
    }

    public bool PositionPlayersForTurn()
    {
        if (!IsValidTurnPositioning()) return false;
        if (!Runner.TryGetPlayerObject(match.Counterpropagandist, out var audience) ||
            !Runner.TryGetPlayerObject(match.CurrentSpeaker, out var speaker) ||
            audience == null || speaker == null || !audience.IsValid || !speaker.IsValid) return false;
        var audiencePlayer = audience.GetComponent<RallyPlayer>();
        var speakerPlayer = speaker.GetComponent<RallyPlayer>();
        return audiencePlayer != null && speakerPlayer != null &&
            audiencePlayer.PositionPlayerInAudience() && speakerPlayer.PositionPlayerOnStage();
    }

    public bool PositionPlayersForElection()
    {
        if (!HasStateAuthority || match == null || (match.Phase != MatchPhase.ElectionNightPending && match.Phase != MatchPhase.ElectionCounting)) return false;
        // An approved early skip can precede the first rally avatar spawn.
        if (!spawnedPlayers && match.CampaignSkipped)
        { firstAvatar=SpawnPlayer(match.PlayerOne); secondAvatar=SpawnPlayer(match.PlayerTwo); spawnedPlayers=true; }
        if (!spawnedPlayers ||
            !Runner.TryGetPlayerObject(match.PlayerOne, out var first) || !Runner.TryGetPlayerObject(match.PlayerTwo, out var second) ||
            first == null || second == null || !first.IsValid || !second.IsValid) return false;
        return first.GetComponent<RallyPlayer>().PositionForElection(0) && second.GetComponent<RallyPlayer>().PositionForElection(1);
    }

    private bool IsValidTurnPositioning() => Object != null && Object.IsValid && HasStateAuthority &&
        spawnedPlayers && match != null && match.IsUsable &&
        (match.Phase == MatchPhase.RoleTransition || match.Phase == MatchPhase.CityPreparation);

    private void CleanupPlayers()
    {
        Despawn(ref firstAvatar);
        Despawn(ref secondAvatar);
        spawnedPlayers = false;
    }

    private void Despawn(ref NetworkObject avatar)
    {
        if (avatar != null && avatar.IsValid)
        {
            // Fusion clears player-object associations when their object is despawned.
            Runner.Despawn(avatar);
        }
        avatar = null;
    }
}
