using System.Linq;
using Fusion;
using UnityEngine;

public sealed partial class MatchController
{
    public const int WarehouseInteractionSeconds = 30, WarehouseActionSeconds = 6;
    public const float WarehouseReach = 2.2f;
    [Networked] public int WarehouseStartTick { get; private set; }
    [Networked] public int WarehouseActionTick { get; private set; }
    [Networked] public int MatchCompleteTick { get; private set; }
    [Networked] public NetworkBool WarehouseAutomatic { get; private set; }
    [Networked] public NetworkBool FirstCompletionReceived { get; private set; }
    [Networked] public NetworkBool SecondCompletionReceived { get; private set; }
    public bool InWarehouse => IsUsable && (Phase == MatchPhase.WarehouseInteraction || Phase == MatchPhase.WarehouseAction);
    public bool FinaleVoiceOpen => BalconyWindowOpen || (InWarehouse && !PhaseTimer.Expired(Runner));
    public int FinaleVoiceEpoch => InWarehouse ? WarehouseStartTick : BalconyStartTick;
    public bool CanSendFinaleVoice(PlayerRef player) => FinaleVoiceOpen && (player == PlayerOne || player == PlayerTwo) && (InWarehouse || player == ElectionWinner);
    public bool CanReturnFromComplete => IsUsable && Phase == MatchPhase.MatchComplete &&
        (!Runner.IsServer || (FirstCompletionReceived && SecondCompletionReceived) || Runner.ActivePlayers.Count() < 2 || Runner.Tick.Raw - MatchCompleteTick >= 5 * Runner.TickRate);

    private void BeginWarehouse()
    {
        if (!HasStateAuthority || Phase != MatchPhase.WarehouseFinalPending) return;
        var launcher = Runner.GetComponent<RallySessionLink>()?.Launcher;
        if (launcher == null) { CancelMatch("Warehouse presentation unavailable. No winner."); return; }
        launcher.EnsureWarehouse();
        foreach (var player in new[] { PlayerOne, PlayerTwo })
            if (!Runner.TryGetPlayerObject(player, out var avatar) || avatar == null || !avatar.IsValid || !avatar.GetComponent<RallyPlayer>().PositionForWarehouse())
            { CancelMatch("Warehouse positioning failed. No winner."); return; }
        WarehouseStartTick = Runner.Tick.Raw; WarehouseActionTick = MatchCompleteTick = 0;
        WarehouseAutomatic = FirstCompletionReceived = SecondCompletionReceived = false;
        PhaseTimer = TickTimer.CreateFromSeconds(Runner, WarehouseInteractionSeconds);
        Phase = MatchPhase.WarehouseInteraction;
    }
    public bool CanActivateWarehouse(PlayerRef player)
    {
        if (!IsUsable || Phase != MatchPhase.WarehouseInteraction || PhaseTimer.Expired(Runner) || player != ElectionWinner ||
            !Runner.TryGetPlayerObject(player, out var avatar) || avatar == null || !avatar.IsValid) return false;
        return WarehouseRules.InReach(avatar.transform.position, RallyWarehouse.InteractionPoint, WarehouseReach);
    }
    public void ActivateLocalWarehouse() { if (IsUsable) RPC_ActivateWarehouse(WarehouseStartTick); }
    [Rpc(RpcSources.All, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    private void RPC_ActivateWarehouse(int epoch, RpcInfo info = default)
    {
        if (!HasStateAuthority || epoch != WarehouseStartTick || !Runner.ActivePlayers.Contains(info.Source) || !CanActivateWarehouse(info.Source)) return;
        StartWarehouseAction(false);
    }
    private void StartWarehouseAction(bool automatic)
    {
        if (!HasStateAuthority || Phase != MatchPhase.WarehouseInteraction) return;
        WarehouseAutomatic = automatic; WarehouseActionTick = Runner.Tick.Raw;
        PhaseTimer = TickTimer.CreateFromSeconds(Runner, WarehouseActionSeconds);
        Phase = MatchPhase.WarehouseAction;
    }
    private void UpdateWarehouse()
    {
        if (!HasStateAuthority || !PhaseTimer.Expired(Runner)) return;
        if (Phase == MatchPhase.WarehouseInteraction) StartWarehouseAction(true);
        else if (Phase == MatchPhase.WarehouseAction)
        {
            MatchCompleteTick = Runner.Tick.Raw; PhaseTimer = TickTimer.None;
            Phase = MatchPhase.MatchComplete;
        }
    }
    public void AcknowledgeMatchComplete() { if (IsUsable && Phase == MatchPhase.MatchComplete) RPC_Completed(MatchCompleteTick); }
    [Rpc(RpcSources.All, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    private void RPC_Completed(int epoch, RpcInfo info = default)
    {
        if (!HasStateAuthority || Phase != MatchPhase.MatchComplete || epoch != MatchCompleteTick || !Runner.ActivePlayers.Contains(info.Source)) return;
        if (info.Source == PlayerOne) FirstCompletionReceived = true;
        else if (info.Source == PlayerTwo) SecondCompletionReceived = true;
    }
}
public static class WarehouseRules
{
    public static bool InReach(Vector3 player, Vector3 prop, float reach)
    {
        var delta = player - prop;
        return !float.IsNaN(delta.sqrMagnitude) && !float.IsInfinity(delta.sqrMagnitude) && delta.sqrMagnitude <= reach * reach;
    }
}
