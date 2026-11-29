using System.Linq;
using Fusion;

public sealed partial class MatchController
{
    [Networked] public NetworkString<_32> PlayerOneName { get; private set; }
    [Networked] public NetworkString<_32> PlayerTwoName { get; private set; }

    public string DisplayNameFor(PlayerRef player) => !IsUsable || player == PlayerRef.None ? "" :
        player == PlayerOne ? PlayerOneName.ToString() : player == PlayerTwo ? PlayerTwoName.ToString() : "";
    public bool HasDisplayName(PlayerRef player) => DisplayNameFor(player).Length != 0;
    public string DisplayLabelFor(PlayerRef player) => player == PlayerRef.None ? "Waiting for player" :
        player == PlayerOne ? RallyDisplayName.Label(DisplayNameFor(player), 1) :
        player == PlayerTwo ? RallyDisplayName.Label(DisplayNameFor(player), 2) : "Unknown participant";

    public void SubmitLocalDisplayName(string name)
    {
        if (IsUsable && Phase == MatchPhase.Lobby && !HasDisplayName(Runner.LocalPlayer) &&
            RallyDisplayName.TryNormalize(name, out var normalized, out _)) RPC_SubmitDisplayName(normalized);
    }

    // No client-supplied target PlayerRef. First accepted name is immutable for this match.
    [Rpc(RpcSources.All, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    private void RPC_SubmitDisplayName(NetworkString<_32> name, RpcInfo info = default)
    {
        if (!HasStateAuthority || Phase != MatchPhase.Lobby || info.Source == PlayerRef.None ||
            (info.Source != PlayerOne && info.Source != PlayerTwo) || !Runner.ActivePlayers.Contains(info.Source) ||
            HasDisplayName(info.Source) || !RallyDisplayName.TryNormalize(name.ToString(), out var normalized, out _)) return;
        if (info.Source == PlayerOne) PlayerOneName = normalized;
        else PlayerTwoName = normalized;
    }
}
