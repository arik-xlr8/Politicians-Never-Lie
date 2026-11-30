using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

public struct RallyPublicOverall : INetworkStruct
{
    public NetworkBool Established;
    public float Communist, Capitalist, Liberal, Socialist, Democrat, Fascist;
    public int LastQuality, CompletedSpeeches;
}

public sealed partial class MatchController
{
    [Networked] public RallyPublicOverall FirstOverall { get; private set; }
    [Networked] public RallyPublicOverall SecondOverall { get; private set; }
    // Only animation codes: 0 neutral, 1 boo, 2 cheer, bit 2 look at counter.
    [Networked, Capacity(RallyAudienceState.Count)] public NetworkArray<byte> AudienceVisuals => default;
    private RallyAudienceState audienceState;
    private RallyAudienceState audienceTurn;
    private readonly Dictionary<int, RallyCityVoteSnapshot> cityVoteSnapshots = new Dictionary<int, RallyCityVoteSnapshot>();
    private readonly Vector3?[] counterEndpoints = new Vector3?[RallyTranscriptLedger.MaxSegments];
    private int endpointTurn = -1;
    private readonly List<RallyDonationReceipt> ownReceipts = new List<RallyDonationReceipt>();
    private int ownBalance;
    public int OwnPartyCredits => ownBalance;
    public IReadOnlyList<RallyDonationReceipt> OwnDonationReceipts => ownReceipts.AsReadOnly();
    public double LastAudienceCalculationMs { get; private set; }
    public int AudienceVisualChanges { get; private set; }

    private void AttachAudience()
    {
        gameObject.AddComponent<RallyCrowdRenderer>();
        if (!HasStateAuthority) return;
        Evaluator.SegmentEvaluated += OnAudienceSegment;
    }
    private void CreateAudience()
    {
        if (!HasStateAuthority) return;
        // Kept solely in host memory, not derived from the public city percentages.
        audienceState = new RallyAudienceState(Cities[CurrentCityIndex], Guid.NewGuid().GetHashCode(), politicalProgress, CurrentCityIndex);
        audienceTurn = null;
        Array.Clear(counterEndpoints, 0, counterEndpoints.Length); endpointTurn = -1;
        for (int i = 0; i < RallyAudienceState.Count; i++) AudienceVisuals.Set(i, 0);
    }
    private void CaptureCounterEndpoints(bool closing = false)
    {
        if (!HasStateAuthority || Phase != MatchPhase.RallySpeech) return;
        if (endpointTurn != SpeechStartTick)
        { Array.Clear(counterEndpoints, 0, counterEndpoints.Length); endpointTurn = SpeechStartTick; }
        if (!Runner.TryGetPlayerObject(Counterpropagandist, out var player) || player == null || !player.IsValid) return;
        int elapsed = (int)Math.Round((Runner.Tick.Raw - SpeechStartTick) * 1000.0 / Runner.TickRate);
        for (int i = 0; i < counterEndpoints.Length; i++)
            if (!counterEndpoints[i].HasValue && elapsed >= (i + 1) * 15000) counterEndpoints[i] = player.transform.position;
        if (closing && elapsed > 0)
        {
            int tail = Mathf.Clamp((Math.Min(elapsed, RallyTranscriptLedger.MaxDurationMs) - 1) / 15000, 0, counterEndpoints.Length - 1);
            if (!counterEndpoints[tail].HasValue) counterEndpoints[tail] = player.transform.position;
        }
    }
    private bool IsAudienceRecord(RallyEvaluationRecord record, bool final)
    {
        if (!IsUsable || !HasStateAuthority || audienceState == null || TestEvaluationEnabled || record == null ||
            (Phase != MatchPhase.RallySpeech && Phase != MatchPhase.AwaitingFinalEvaluation) || CurrentSlotOutcome != RallySlotOutcome.Pending ||
            record.Identity.final != final || record.Identity.match != TranscriptSession.ToString() ||
            record.Identity.city != CurrentCityIndex || record.Identity.speech != CurrentSpeechIndex ||
            record.Identity.startTick != SpeechStartTick || !record.Succeeded) return false;
        bool found = false; foreach (var accepted in Evaluator.Records) if (ReferenceEquals(record, accepted)) { found = true; break; }
        return found && (record.Identity.player == CurrentSpeaker.PlayerId ? record.Identity.role == "Speaker" :
            record.Identity.player == Counterpropagandist.PlayerId && record.Identity.role == "Counterpropagandist");
    }
    private void OnAudienceSegment(RallyEvaluationRecord record)
    {
        if (audienceTurn == null || !IsAudienceRecord(record, false) || record.Result == null || record.Status != RallyAIStatus.Complete ||
            record.Identity.segment < 0 || record.Identity.segment >= counterEndpoints.Length) return;
        long began = System.Diagnostics.Stopwatch.GetTimestamp();
        int player = record.Identity.player == PlayerOne.PlayerId ? 0 : 1;
        audienceTurn.ApplySegment(record.Identity.speech + "/" + player + "/" + record.Identity.segment, player,
            record.Identity.role == "Counterpropagandist", record.Result, counterEndpoints[record.Identity.segment]);
        for (int i = 0; i < RallyAudienceState.Count; i++)
        {
            byte state = audienceTurn.Visual(i);
            if (AudienceVisuals[i] == state) continue;
            AudienceVisuals.Set(i, state); AudienceVisualChanges++;
        }
        LastAudienceCalculationMs = (System.Diagnostics.Stopwatch.GetTimestamp() - began) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
    }
    private void OnAudienceFinal(RallyEvaluationRecord record)
    {
        if (audienceTurn == null || !IsAudienceRecord(record, true) || record.Identity.role != "Speaker" ||
            !Evaluator.FinalsSucceeded(EvaluationTicket)) return;
        int player = record.Identity.player == PlayerOne.PlayerId ? 0 : 1;
        var receipt = audienceTurn.CompleteStage(CurrentSpeechIndex, player, record.Result);
        if (receipt == null) return;
        audienceState = audienceTurn; audienceTurn = null;
        var previous = player == 0 ? FirstOverall : SecondOverall;
        var value = new RallyPublicOverall { Established = audienceState.HasOverall(player),
            Communist = (float)audienceState.Overall(player, 0), Capitalist = (float)audienceState.Overall(player, 1),
            Liberal = (float)audienceState.Overall(player, 2), Socialist = (float)audienceState.Overall(player, 3),
            Democrat = (float)audienceState.Overall(player, 4), Fascist = (float)audienceState.Overall(player, 5),
            LastQuality = receipt.Quality, CompletedSpeeches = previous.CompletedSpeeches + 1 };
        if (player == 0) FirstOverall = value; else SecondOverall = value;
        PlayerRef owner = player == 0 ? PlayerOne : PlayerTwo;
        if (owner == Runner.LocalPlayer) ReceiveDonation(receipt);
        else RPC_OwnDonation(owner, TranscriptSession.ToString(), CurrentCityIndex, receipt.Speech, receipt.Quality, receipt.Earned, receipt.Balance);
    }
    private bool CommitAudienceTurn()
    {
        if (audienceTurn == null) return false;
        foreach (var record in Evaluator.Records)
            if (record.Identity.final && record.Identity.role == "Speaker" && IsAudienceRecord(record, true))
            { OnAudienceFinal(record); return audienceTurn == null; }
        return false;
    }
    private void DiscardAudienceTurn()
    {
        audienceTurn = null;
        if (audienceState == null) return;
        for (int i = 0; i < RallyAudienceState.Count; i++) AudienceVisuals.Set(i, audienceState.Visual(i));
    }
    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_OwnDonation([RpcTarget] PlayerRef owner, string session, int city, int speech, int quality, int earned, int balance)
    {
        if (owner != Runner.LocalPlayer || session != TranscriptSession.ToString() || city < 0 || city > CurrentCityIndex ||
            speech < 0 || speech >= SpeechesPerCity || quality < -1 || quality > 100 || earned < 0 || earned > 1000 ||
            balance < 0 || balance > 15000) return;
        // Alternating speakers are authoritative public data; reject a receipt for
        // the wrong owner even if a malformed display message is ever delivered.
        PlayerRef first = CityFirstSpeakers[city];
        if (first != PlayerOne && first != PlayerTwo) return;
        PlayerRef speaker = speech % 2 == 0 ? first : OtherPlayer(first);
        if (speaker != owner) return;
        ReceiveDonation(new RallyDonationReceipt { City = city, Speech = speech, Quality = quality, Earned = earned, Balance = balance });
    }
    private void ReceiveDonation(RallyDonationReceipt receipt)
    {
        foreach (var existing in ownReceipts) if (existing.City == receipt.City && existing.Speech == receipt.Speech) return;
        if (receipt.Balance != ownBalance + receipt.Earned) return;
        ownReceipts.Add(receipt); ownBalance = receipt.Balance;
    }
    private void LockAudienceVotes()
    {
        if (HasStateAuthority && audienceState != null && !TestEvaluationEnabled && !cityVoteSnapshots.ContainsKey(CurrentCityIndex))
            cityVoteSnapshots.Add(CurrentCityIndex, audienceState.Lock());
    }
    public void DrawAudienceStatus()
    {
        if (!IsUsable || !CitiesGenerated) return;
        GUILayout.Label("POLITICAL OVERALL (public)");
        DrawOverall(PlayerOne, FirstOverall); DrawOverall(PlayerTwo, SecondOverall);
        GUILayout.Label("Your PartyCredits: " + ownBalance + " | Spending opens on election night");
        foreach (var receipt in ownReceipts)
        {
            if (Phase != MatchPhase.ElectionNightPending && receipt.City != CurrentCityIndex) continue;
            GUILayout.Label(MatchCityGenerator.CityName(Cities[receipt.City].CityId) + " / your speech " + (receipt.Speech + 1) + ": " + (receipt.Quality < 0 ? "Unscored silence" : "Quality " + receipt.Quality + "/100") +
                " | +" + receipt.Earned + " PC");
        }
        if (Phase == MatchPhase.RallyComplete) GUILayout.Label(TestEvaluationEnabled ?
            "TEST ONLY summary: no evaluated votes saved." : "City votes saved privately.");
    }
    private static void DrawOverall(PlayerRef player, RallyPublicOverall value)
    {
        if (!value.Established) { GUILayout.Label("Player " + player.PlayerId + ": awaiting first scored stage speech"); return; }
        GUILayout.Label("Player " + player.PlayerId + " | Last stage quality: " + (value.LastQuality < 0 ? "Unscored" : value.LastQuality + "/100"));
        GUILayout.Label("Communist " + value.Communist.ToString("F1") + " | Capitalist " + value.Capitalist.ToString("F1"));
        GUILayout.Label("Liberal " + value.Liberal.ToString("F1") + " | Socialist " + value.Socialist.ToString("F1"));
        GUILayout.Label("Democrat " + value.Democrat.ToString("F1") + " | Fascist " + value.Fascist.ToString("F1"));
    }
}
