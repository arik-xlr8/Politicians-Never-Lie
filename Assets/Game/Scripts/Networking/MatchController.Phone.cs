using System;
using System.Collections.Generic;
using System.Linq;
using Fusion;
using UnityEngine;

public sealed partial class MatchController
{
    public const int PhoneSpendingSeconds = 15;
    [Networked] public int PhoneStartTick { get; private set; }
    [Networked] public NetworkBool FirstPhoneInUse { get; private set; }
    [Networked] public NetworkBool SecondPhoneInUse { get; private set; }
    private PhoneSpendingLedger phoneLedger;
    private int phoneLedgerCity = -1;
    private readonly Dictionary<int, AdjustedCityResult> adjustedCityResults = new Dictionary<int, AdjustedCityResult>();
    private readonly int[] phoneReceiptSequence = new int[2];
    private int ownPhoneCity = -1, ownPhoneSequence = -1, ownPhoneMask;
    // Local receipt sequence only; no additional serialization or network state.
    public int OwnPhoneReceiptSequence => ownPhoneSequence;
    public bool OwnPhoneStateAvailable => IsUsable && ownPhoneCity == ElectionCityIndex && ownPhoneSequence >= 0;
    public bool OwnPhonePurchased(int action) => action >= 0 && action < 5 && OwnPhoneStateAvailable && (ownPhoneMask & (1 << action)) != 0;
    public PhonePurchaseStatus OwnPhoneStatus { get; private set; }
    public bool PhoneWindowOpen => IsUsable && Phase == MatchPhase.PhoneSpending && !PhaseTimer.Expired(Runner);
    public bool PhoneInUseFor(PlayerRef player) => IsUsable && player != PlayerRef.None &&
        ((player == PlayerOne && FirstPhoneInUse) || (player == PlayerTwo && SecondPhoneInUse));
    public bool CanMovePlayer(PlayerRef player) => MovementWindowOpen && !PhoneInUseFor(player) && (!InWarehouse || player == ElectionWinner);
    public bool CanLookPlayer(PlayerRef player) => CanMovePlayer(player) || (IsUsable && Phase == MatchPhase.WarehouseInteraction && (player == PlayerOne || player == PlayerTwo));
    public bool NearOwnPhone(PlayerRef player)
    {
        if (!IsUsable) return false;
        int seat = player == PlayerOne ? 0 : player == PlayerTwo ? 1 : -1;
        if (!IsUsable || seat < 0 || !Runner.TryGetPlayerObject(player, out var avatar) || avatar == null || !avatar.IsValid) return false;
        return RallyElectionRoom.WithinPhoneReach(seat, avatar.transform.position);
    }
    private void BeginPhoneSpending()
    {
        if (!HasStateAuthority || Phase != MatchPhase.PhoneSpendingPending || !SecretaryBarrierReady) return;
        if (!cityVoteSnapshots.TryGetValue(ElectionCityIndex, out var original) || adjustedCityResults.ContainsKey(ElectionCityIndex))
        { CancelMatch("Phone phase records unavailable. Match cancelled; no winner."); return; }
        if (phoneLedger != null && (!phoneLedger.IsLocked || ElectionCityIndex != phoneLedgerCity + 1))
        { CancelMatch("Phone phase sequence invalid. Match cancelled; no winner."); return; }
        phoneLedgerCity = ElectionCityIndex;
        PhoneStartTick = Runner.Tick.Raw;
        PhaseTimer = TickTimer.CreateFromSeconds(Runner, PhoneSpendingSeconds);
        try { phoneLedger = new PhoneSpendingLedger(original, politicalProgress.Balances, Guid.NewGuid().GetHashCode(), PhoneStartTick, PhaseTimer.TargetTick.Value - PhoneStartTick); }
        catch (ArgumentException) { CancelMatch("Phone phase state invalid. Match cancelled; no winner."); return; }
        FirstPhoneInUse = SecondPhoneInUse = false;
        Phase = MatchPhase.PhoneSpending;
        SendOwnPhoneState(PlayerOne, PhonePurchaseStatus.Ready); SendOwnPhoneState(PlayerTwo, PhonePurchaseStatus.Ready);
        ActivateSecretaryCalls();
        foreach(var plan in phonePlans.Values)plan.ExpiresTick=PhaseTimer.TargetTick.Value;
    }
    private void UpdatePhoneSpending()
    {
        if (!HasStateAuthority || Phase != MatchPhase.PhoneSpending || phoneLedger == null) return;
        if (FirstPhoneInUse && !NearOwnPhone(PlayerOne)) FirstPhoneInUse = false;
        if (SecondPhoneInUse && !NearOwnPhone(PlayerTwo)) SecondPhoneInUse = false;
        if (!PhaseTimer.Expired(Runner)) return;
        adjustedCityResults.Add(ElectionCityIndex, phoneLedger.Close(Runner.Tick.Raw));
        FirstPhoneInUse = SecondPhoneInUse = false;
        PhaseTimer = TickTimer.None;
        Phase = MatchPhase.CityResultPending;
        SendOwnPhoneState(PlayerOne, PhonePurchaseStatus.Locked); SendOwnPhoneState(PlayerTwo, PhonePurchaseStatus.Locked);
    }
    private bool ValidPhoneRequest(PlayerRef player, string session, int city, int start) =>
        HasStateAuthority && PhoneWindowOpen && phoneLedger != null && phoneLedger.Accepting(Runner.Tick.Raw) &&
        session == TranscriptSession.ToString() && city == ElectionCityIndex && start == PhoneStartTick &&
        (player == PlayerOne || player == PlayerTwo) && Runner.ActivePlayers.Contains(player);
    public void UseLocalPhone(bool usingPhone)
    { if (IsUsable) RPC_UsePhone(TranscriptSession.ToString(), ElectionCityIndex, PhoneStartTick, usingPhone); }
    public void BuyLocalPhoneAction(int action)
    { if (IsUsable) RPC_BuyPhoneAction(TranscriptSession.ToString(), ElectionCityIndex, PhoneStartTick, action); }
    [Rpc(RpcSources.All, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    private void RPC_UsePhone(string session, int city, int start, NetworkBool use, RpcInfo info = default)
    {
        if (!ValidPhoneRequest(info.Source, session, city, start) || (use && !NearOwnPhone(info.Source))) return;
        if (PhoneInUseFor(info.Source) == use) return;
        if (info.Source == PlayerOne) FirstPhoneInUse = use; else SecondPhoneInUse = use;
        if (use) SendOwnPhoneState(info.Source, PhonePurchaseStatus.Ready);
    }
    [Rpc(RpcSources.All, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    private void RPC_BuyPhoneAction(string session, int city, int start, int action, RpcInfo info = default)
    {
        TryAuthorizedPhonePurchase(info.Source, session, city, start, action);
    }
    private PhonePurchaseStatus TryAuthorizedPhonePurchase(PlayerRef owner, string session, int city, int start, int action)
    {
        if (!ValidPhoneRequest(owner, session, city, start) || !PhoneInUseFor(owner) || !NearOwnPhone(owner)) return PhonePurchaseStatus.Unavailable;
        return CommitPhonePurchase(owner, action);
    }
    // Sole transaction shared by proximity-validated desk, approved ActionPlan and
    // authenticated Secretary offer. Callers must validate their interaction path first.
    private PhonePurchaseStatus CommitPhonePurchase(PlayerRef owner, int action)
    {
        int player = owner == PlayerOne ? 0 : 1;
        var status = phoneLedger.TryBuy(player, action, Runner.Tick.Raw);
        SendOwnPhoneState(owner, status);
        return status;
    }
    private void SendOwnPhoneState(PlayerRef owner, PhonePurchaseStatus status)
    {
        int player = owner == PlayerOne ? 0 : 1;
        int sequence = ++phoneReceiptSequence[player];
        if (owner == Runner.LocalPlayer) ReceiveOwnPhoneState(TranscriptSession.ToString(), ElectionCityIndex, sequence,
            phoneLedger.Balance(player), phoneLedger.Mask(player), (int)status);
        else RPC_OwnPhoneState(owner, TranscriptSession.ToString(), ElectionCityIndex, sequence,
            phoneLedger.Balance(player), phoneLedger.Mask(player), (int)status);
    }
    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_OwnPhoneState([RpcTarget] PlayerRef owner, string session, int city, int sequence, int balance, int mask, int status)
    {
        if (owner == Runner.LocalPlayer) ReceiveOwnPhoneState(session, city, sequence, balance, mask, status);
    }
    private void ReceiveOwnPhoneState(string session, int city, int sequence, int balance, int mask, int status)
    {
        if (!IsUsable || session != TranscriptSession.ToString() || city != ElectionCityIndex || city < 0 || city >= MatchCityGenerator.CityCount ||
            sequence <= ownPhoneSequence || balance < 0 || balance > 15000 || mask < 0 || mask > 31 || status < 0 || status > (int)PhonePurchaseStatus.Locked) return;
        ownPhoneCity = city; ownPhoneSequence = sequence; ownPhoneMask = mask;
        ownBalance = balance; OwnPhoneStatus = (PhonePurchaseStatus)status;
    }
}
