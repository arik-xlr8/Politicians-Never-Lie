using System;
using System.Linq;
using Fusion;
using UnityEngine;

public enum MatchPhase { Lobby, StartingCountdown, CityPreparation, RallySpeech, Cancelled }

[RequireComponent(typeof(NetworkObject))]
public sealed class MatchController : NetworkBehaviour
{
    public const float LobbyCountdownSeconds = 5;
    public const float PreparationSeconds = 15;

    [Networked] public MatchPhase Phase { get; private set; }
    [Networked] public PlayerRef PlayerOne { get; private set; }
    [Networked] public PlayerRef PlayerTwo { get; private set; }
    [Networked] public NetworkBool PlayerOneReady { get; private set; }
    [Networked] public NetworkBool PlayerTwoReady { get; private set; }
    [Networked] public TickTimer PhaseTimer { get; private set; }
    [Networked] public NetworkBool CitiesGenerated { get; private set; }
    [Networked, Capacity(MatchCityGenerator.CityCount)]
    public NetworkArray<MatchCityData> Cities => default;
    [Networked] public int CurrentCityIndex { get; private set; }
    [Networked] public PlayerRef FirstSpeaker { get; private set; }
    [Networked] public NetworkString<_128> CancellationReason { get; private set; }

    // Presentation-only notification, once per observed phase, on each peer.
    // Future rally UI can observe RallySpeech here. Future authoritative speech
    // evaluation / speaker transitions / election / game-over belong in the
    // State Authority simulation switch below, with separately secured private data.
    public event Action<MatchPhase> PhaseObserved;
    private MatchPhase? lastObservedPhase;

    public bool IsUsable => Object != null && Object.IsValid;

    public override void Spawned()
    {
        if (!HasStateAuthority) return;
        Phase = MatchPhase.Lobby;
        CurrentCityIndex = -1;
        PhaseTimer = TickTimer.None;
        RefreshRoster();
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority || Phase == MatchPhase.Cancelled) return;
        RefreshRoster();
        if (Phase == MatchPhase.Cancelled) return;

        switch (Phase)
        {
            case MatchPhase.Lobby:
                if (PlayerOne != PlayerRef.None && PlayerTwo != PlayerRef.None &&
                    PlayerOneReady && PlayerTwoReady && Runner.ActivePlayers.Count() == 2)
                {
                    // Lock readiness and admission once the countdown starts.
                    Runner.SessionInfo.IsOpen = false;
                    PhaseTimer = TickTimer.CreateFromSeconds(Runner, LobbyCountdownSeconds);
                    Phase = MatchPhase.StartingCountdown;
                }
                break;
            case MatchPhase.StartingCountdown:
                if (PhaseTimer.Expired(Runner)) BeginFirstCity();
                break;
            case MatchPhase.CityPreparation:
                if (PhaseTimer.Expired(Runner))
                {
                    PhaseTimer = TickTimer.None;
                    Phase = MatchPhase.RallySpeech;
                }
                break;
            case MatchPhase.RallySpeech:
                // Task 3 integration checkpoint. No speech timer, scoring or AI calls yet.
                break;
        }
    }

    private void RefreshRoster()
    {
        var players = Runner.ActivePlayers.ToArray();
        if ((PlayerOne != PlayerRef.None && !players.Contains(PlayerOne)) ||
            (PlayerTwo != PlayerRef.None && !players.Contains(PlayerTwo)))
        {
            CancelMatch("A player disconnected. Match cancelled; no winner.");
            return;
        }
        if (players.Length > 2)
        {
            CancelMatch("Invalid player count. Match cancelled; no winner.");
            return;
        }
        if (Phase != MatchPhase.Lobby) return;
        foreach (var player in players)
        {
            if (player == PlayerOne || player == PlayerTwo) continue;
            if (PlayerOne == PlayerRef.None) PlayerOne = player;
            else if (PlayerTwo == PlayerRef.None) PlayerTwo = player;
        }
    }

    public bool ReadyFor(PlayerRef player) =>
        player != PlayerRef.None && ((player == PlayerOne && PlayerOneReady) ||
                                    (player == PlayerTwo && PlayerTwoReady));

    public bool CanSetReady(PlayerRef player) => IsUsable && Phase == MatchPhase.Lobby &&
        player != PlayerRef.None && (player == PlayerOne || player == PlayerTwo);

    public void SetLocalReady(bool ready)
    {
        if (CanSetReady(Runner.LocalPlayer)) RPC_SetReady(ready);
    }

    // The caller supplies no target PlayerRef. Fusion's authenticated source is
    // the only identity used, including the host's local player.
    [Rpc(RpcSources.All, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    private void RPC_SetReady(NetworkBool ready, RpcInfo info = default)
    {
        if (!HasStateAuthority || !CanSetReady(info.Source) ||
            !Runner.ActivePlayers.Contains(info.Source)) return;
        if (info.Source == PlayerOne) PlayerOneReady = ready;
        else if (info.Source == PlayerTwo) PlayerTwoReady = ready;
    }

    private void BeginFirstCity()
    {
        if (!HasStateAuthority || Phase != MatchPhase.StartingCountdown || CitiesGenerated) return;
        var random = new System.Random();
        var cities = MatchCityGenerator.Generate(random);
        for (int i = 0; i < cities.Length; i++) Cities.Set(i, cities[i]);
        CitiesGenerated = true;
        CurrentCityIndex = 0;
        FirstSpeaker = random.Next(2) == 0 ? PlayerOne : PlayerTwo;
        PhaseTimer = TickTimer.CreateFromSeconds(Runner, PreparationSeconds);
        Phase = MatchPhase.CityPreparation;
    }

    public void CancelMatch(string reason)
    {
        if (!IsUsable || !HasStateAuthority || Phase == MatchPhase.Cancelled) return;
        CancellationReason = reason;
        PhaseTimer = TickTimer.None;
        PlayerOneReady = false;
        PlayerTwoReady = false;
        Phase = MatchPhase.Cancelled;
        Runner.SessionInfo.IsOpen = false;
    }

    public override void Render()
    {
        if (lastObservedPhase == Phase) return;
        lastObservedPhase = Phase;
        PhaseObserved?.Invoke(Phase);
    }
}
