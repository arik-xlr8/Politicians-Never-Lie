using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Fusion;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

public sealed partial class MatchController
{
    sealed class PendingTacticalPlan
    {
        public TacticalActionPlan Plan;
        public string Json, Digest, Session;
        public int Request;
    }

    private readonly Dictionary<PlayerRef, PendingTacticalPlan> tacticalPlans = new Dictionary<PlayerRef, PendingTacticalPlan>();
    private readonly int[] tacticalUsedMask = new int[2];
    private bool assistantIsTacticalPlan;

    [Networked] public int FirstTacticalMask { get; private set; }
    [Networked] public int SecondTacticalMask { get; private set; }

    public TacticalActionPlan OwnTacticalPlan { get; private set; }
    public string OwnTacticalPlanDigest { get; private set; }
    public string TacticalPlanStatus { get; private set; }
    public string[] TacticalToolsUsed { get; private set; }
    public bool TacticalDecisionPending { get; private set; }
    internal bool IsTacticalRequestActive => assistantIsTacticalPlan;

    public static bool TacticalPlanAllowed(MatchPhase p) =>
        p == MatchPhase.CityPreparation || p == MatchPhase.SpeechPreparation || p == MatchPhase.RallySpeech ||
        p == MatchPhase.RoleTransition || p == MatchPhase.RallyComplete || p == MatchPhase.WaitingForBothPlayersReady ||
        p == MatchPhase.ElectionCounting;

    public bool IsTacticalOpUsed(PlayerRef player, string op)
    {
        int bit = TacticalActionPlan.OperationBit(op);
        if (bit == 0) return true;
        int mask = player == PlayerOne ? FirstTacticalMask : player == PlayerTwo ? SecondTacticalMask : 0;
        return (mask & bit) != 0;
    }

    public object BuildPublicTacticalProjection()
    {
        var lockedNames = new List<string>();
        int lockedCount = CitiesGenerated ? Math.Clamp(CompletedCities, 0, MatchCityGenerator.CityCount) : 0;
        for (int i = 0; i < lockedCount; i++) lockedNames.Add(MatchCityGenerator.CityName(Cities[i].CityId));

        int eCity = Phase >= MatchPhase.ElectionCounting ? ElectionCityIndex : -1;
        int totalVotes = CitiesGenerated && eCity >= 0 && eCity < MatchCityGenerator.CityCount ? Cities[eCity].Voters : 0;
        var ops = new List<string>();
        int combinedUnused = (~FirstTacticalMask | ~SecondTacticalMask) & 7;
        if (Phase == MatchPhase.ElectionCounting)
        {
            if ((combinedUnused & 4) != 0) ops.Add("false_flag_crisis");
            if ((combinedUnused & 1) != 0) ops.Add("propaganda_convoy");
            if ((combinedUnused & 2) != 0) ops.Add("smear_campaign");
        }
        else
        {
            if ((combinedUnused & 1) != 0) ops.Add("propaganda_convoy");
            if ((combinedUnused & 2) != 0) ops.Add("smear_campaign");
            if ((combinedUnused & 4) != 0) ops.Add("false_flag_crisis");
        }

        return new
        {
            completedCities = lockedCount,
            lockedCityNames = lockedNames.ToArray(),
            electionCityIndex = eCity,
            countedVotes = Phase == MatchPhase.ElectionCounting ? ReportedVotes.Counted : 0,
            totalCityVotes = totalVotes,
            firstReportedVotes = Phase == MatchPhase.ElectionCounting ? ReportedVotes.First : 0,
            secondReportedVotes = Phase == MatchPhase.ElectionCounting ? ReportedVotes.Second : 0,
            availableOperations = ops.ToArray()
        };
    }

    public bool RequestTacticalPlan(string question)
    {
        if (!IsUsable || !TacticalPlanAllowed(Phase) || AssistantPending || string.IsNullOrWhiteSpace(question) || Encoding.UTF8.GetByteCount(question) > 300)
            return false;
        assistantIsPlan = false;
        assistantIsTacticalPlan = true;
        assistantPending = ++assistantSequence;
        assistantBegan = Time.unscaledTime;
        assistantPart = assistantParts = 0;
        assistantBytes.Clear();
        AssistantReply = null;
        OwnTacticalPlan = null;
        OwnTacticalPlanDigest = null;
        TacticalToolsUsed = null;
        TacticalPlanStatus = null;
        TacticalDecisionPending = false;
        RPC_RequestTacticalPlan(TranscriptSession.ToString(), assistantPending, Encoding.UTF8.GetBytes(question.Trim()));
        return true;
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    private void RPC_RequestTacticalPlan(string session, int request, byte[] question, RpcInfo info = default)
    {
        if (!IsUsable || !HasStateAuthority || session != TranscriptSession.ToString() ||
            (info.Source != PlayerOne && info.Source != PlayerTwo) || !Runner.ActivePlayers.Contains(info.Source) ||
            request <= 0 || (assistantSeen.TryGetValue(info.Source, out int old) && request <= old)) return;
        assistantSeen[info.Source] = request;
        if (!TacticalPlanAllowed(Phase) || question == null || question.Length < 1 || question.Length > 300 ||
            (assistantRate.TryGetValue(info.Source, out float at) && Time.unscaledTime < at))
        {
            DeliverAssistant(info.Source, request, "{\"error\":\"assistant_busy\"}");
            return;
        }
        assistantRate[info.Source] = Time.unscaledTime + 2;
        tacticalPlans.Remove(info.Source);
        string text;
        try { text = new UTF8Encoding(false, true).GetString(question); }
        catch (DecoderFallbackException) { return; }
        if (string.IsNullOrWhiteSpace(text)) return;
        GetComponent<LiveMcpBridge>().AskTacticalPlan(info.Source, request, text);
    }

    internal string RegisterTacticalPlan(PlayerRef caller, int request, string raw, string backendSession, long currentRevision)
    {
        if (raw == null || raw.Length > 64000) throw new FormatException("response limit");
        var root = JObject.Parse(raw);
        var plan = TacticalActionPlan.Parse(root["plan"].ToString(Formatting.None));
        if (!HasStateAuthority || !TacticalPlanAllowed(Phase) || plan.actor != caller.PlayerId ||
            plan.sessionId != backendSession || plan.revision > currentRevision ||
            plan.expiresAt <= DateTimeOffset.UtcNow)
            throw new FormatException("stale binding");

        string json = JsonConvert.SerializeObject(plan);
        tacticalPlans[caller] = new PendingTacticalPlan
        {
            Plan = plan,
            Json = json,
            Digest = TacticalActionPlan.Digest(json),
            Session = TranscriptSession.ToString(),
            Request = request
        };
        var tools = (root["toolsUsed"] as JArray ?? new JArray()).Values<string>().ToArray();
        return JsonConvert.SerializeObject(new { tacticalPlan = plan, digest = tacticalPlans[caller].Digest, toolsUsed = tools });
    }

    internal void ReceiveTacticalPlan(string raw)
    {
        if (!assistantIsTacticalPlan) return;
        try
        {
            var body = JObject.Parse(raw);
            if (body["tacticalPlan"] == null) return;
            string json = body["tacticalPlan"].ToString(Formatting.None);
            var plan = TacticalActionPlan.Parse(json);
            if (plan.actor != Runner.LocalPlayer.PlayerId || !TacticalPlanAllowed(Phase)) return;
            OwnTacticalPlan = plan;
            OwnTacticalPlanDigest = (string)body["digest"];
            TacticalToolsUsed = (body["toolsUsed"] as JArray ?? new JArray()).Values<string>().ToArray();
            TacticalPlanStatus = "Taktik operasyon hazır. Onaylarsanız hemen uygulanır.";
        }
        catch (Exception)
        {
            OwnTacticalPlan = null;
            TacticalPlanStatus = "Taktik operasyon doğrulanamadı.";
        }
    }

    public void DecideTacticalPlan(bool approve)
    {
        if (!IsUsable || OwnTacticalPlan == null || TacticalDecisionPending) return;
        TacticalDecisionPending = true;
        RPC_DecideTacticalPlan(TranscriptSession.ToString(), OwnTacticalPlan.proposalId, OwnTacticalPlanDigest, OwnTacticalPlan.revision, approve);
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    private void RPC_DecideTacticalPlan(string session, string id, string digest, long revision, NetworkBool approve, RpcInfo info = default)
    {
        if (!IsUsable || !HasStateAuthority || session != TranscriptSession.ToString() ||
            (info.Source != PlayerOne && info.Source != PlayerTwo) || !Runner.ActivePlayers.Contains(info.Source)) return;

        string status = "Operasyon süresi doldu veya bulunamadı.";
        if (tacticalPlans.TryGetValue(info.Source, out var p) && p.Plan.proposalId == id && p.Digest == digest && p.Plan.revision == revision)
        {
            tacticalPlans.Remove(info.Source);
            if (!approve)
            {
                status = "Operasyon iptal edildi; hiçbir müdahale yapılmadı.";
            }
            else if (!TacticalPlanAllowed(Phase) || DateTimeOffset.UtcNow >= p.Plan.expiresAt)
            {
                status = "Operasyon aşaması değişti veya süresi doldu.";
            }
            else
            {
                int seat = info.Source == PlayerOne ? 0 : 1;
                int bit = TacticalActionPlan.OperationBit(p.Plan.draft.operation);
                if ((tacticalUsedMask[seat] & bit) != 0)
                {
                    status = "Bu operasyon türünü bu maçta zaten kullandınız.";
                }
                else
                {
                    tacticalUsedMask[seat] |= bit;
                    if (seat == 0) FirstTacticalMask = tacticalUsedMask[0];
                    else SecondTacticalMask = tacticalUsedMask[1];
                    ApplyAuthoritativeTacticalEffect(info.Source, seat, p.Plan.draft);
                    status = "Operasyon başarıyla uygulandı!";
                }
            }
        }
        RPC_TacticalPlanDecision(info.Source, session, id, status);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_TacticalPlanDecision([RpcTarget] PlayerRef target, string session, string id, string status)
    {
        if (!IsUsable || target != Runner.LocalPlayer || session != TranscriptSession.ToString() || OwnTacticalPlan?.proposalId != id) return;
        OwnTacticalPlan = null;
        OwnTacticalPlanDigest = null;
        TacticalDecisionPending = false;
        TacticalPlanStatus = status;
    }

    private void ApplyAuthoritativeTacticalEffect(PlayerRef caller, int seat, TacticalPlanDraft draft)
    {
        PlayerRef opponent = seat == 0 ? PlayerTwo : PlayerOne;
        string callerName = DisplayNameFor(caller);
        string opponentName = DisplayNameFor(opponent);
        string op = draft.operation;
        string cityName = "Kampanya Meydanı";
        string tag = "SON DAKİKA · TAKTİK OPERASYON";
        string detail;
        int styleKind = 0;

        if (op == "propaganda_convoy")
        {
            tag = "FLAŞ · PROPAGANDA KONVOYU";
            styleKind = 1;
            if (Phase == MatchPhase.ElectionCounting && electionPlan != null && cityVoteSnapshots.ContainsKey(ElectionCityIndex))
            {
                cityName = MatchCityGenerator.CityName(Cities[ElectionCityIndex].CityId);
                electionPlan.ApplyMidCountShift(Runner.Tick.Raw, ElectionStartTick, ElectionDurationTicks, seat, 20, out int newFirst);
                cityVoteSnapshots[ElectionCityIndex] = RallyCityVoteSnapshot.FromExactFirstVotes(cityVoteSnapshots[ElectionCityIndex], newFirst);
                detail = $"{cityName}: Propaganda konvoyu sahaya indi! Kalan oylar {callerName} lehine kayıyor.";
            }
            else if (CompletedCities > 0)
            {
                int target = (draft.targetCityIndex >= 0 && draft.targetCityIndex < CompletedCities) ? draft.targetCityIndex : (CompletedCities - 1);
                cityName = MatchCityGenerator.CityName(Cities[target].CityId);
                cityVoteSnapshots[target] = cityVoteSnapshots[target].WithFlippedBlocks(seat, 16);
                AdjustOpponentOverall(1 - seat, -6f, 0);
                detail = $"{cityName}: Rakip şehirde propaganda aracı dolaştı — {opponentName} %16 oy ve 6 Genel Profil puanı kaybetti!";
            }
            else
            {
                cityName = CitiesGenerated && CurrentCityIndex >= 0 ? MatchCityGenerator.CityName(Cities[CurrentCityIndex].CityId) : "Şehir";
                ShiftCurrentAudience(seat, 18, 18);
                AdjustOpponentOverall(1 - seat, -6f, 0);
                detail = $"{cityName}: Propaganda konvoyu kalabalığı sardı — seyirci desteği {callerName} lehine döndü!";
            }
        }
        else if (op == "smear_campaign")
        {
            tag = "SON DAKİKA · MEDYA SKANDALI";
            styleKind = 2;
            AdjustOpponentOverall(1 - seat, -12f, -15);
            ShiftCurrentAudience(seat, 12, 16);
            if (Phase == MatchPhase.ElectionCounting && electionPlan != null && cityVoteSnapshots.ContainsKey(ElectionCityIndex))
            {
                cityName = MatchCityGenerator.CityName(Cities[ElectionCityIndex].CityId);
                electionPlan.ApplyMidCountShift(Runner.Tick.Raw, ElectionStartTick, ElectionDurationTicks, seat, 18, out int newFirst);
                cityVoteSnapshots[ElectionCityIndex] = RallyCityVoteSnapshot.FromExactFirstVotes(cityVoteSnapshots[ElectionCityIndex], newFirst);
                detail = $"{cityName}: {opponentName} hakkındaki medya skandalı patladı! Oylar ve Genel Profil puanları düşüyor.";
            }
            else
            {
                cityName = CitiesGenerated && CurrentCityIndex >= 0 ? MatchCityGenerator.CityName(Cities[CurrentCityIndex].CityId) : "Genel Merkez";
                detail = $"{cityName}: Karalama kampanyası tuttu — {opponentName} Genel Profili (-12) ve konuşma puanı düştü!";
            }
        }
        else // false_flag_crisis
        {
            tag = "SON DAKİKA · KRİZ & PATLAMA!";
            styleKind = 0;
            if (Phase == MatchPhase.ElectionCounting && electionPlan != null && cityVoteSnapshots.ContainsKey(ElectionCityIndex))
            {
                cityName = MatchCityGenerator.CityName(Cities[ElectionCityIndex].CityId);
                electionPlan.ApplyMidCountShift(Runner.Tick.Raw, ElectionStartTick, ElectionDurationTicks, seat, 42, out int newFirst);
                cityVoteSnapshots[ElectionCityIndex] = RallyCityVoteSnapshot.FromExactFirstVotes(cityVoteSnapshots[ElectionCityIndex], newFirst);

                int now = Runner.Tick.Raw;
                int safeDur = Math.Max(1, ElectionDurationTicks);
                int oldElapsed = Math.Clamp(unchecked(now - ElectionStartTick), 1, safeDur);
                double progress = (double)oldElapsed / safeDur;
                if (progress < 0.96 && (PhaseTimer.RemainingTime(Runner) ?? 0) < 12f)
                {
                    PhaseTimer = TickTimer.CreateFromSeconds(Runner, 13f);
                    int desiredRemainingTicks = Math.Max(10, unchecked(PhaseTimer.TargetTick.Value - now));
                    int newDuration = Math.Max(desiredRemainingTicks + 1, (int)Math.Round(desiredRemainingTicks / (1.0 - progress)));
                    int newStart = unchecked(now - (newDuration - desiredRemainingTicks));
                    ElectionStartTick = newStart;
                    ElectionDurationTicks = newDuration;
                }
                detail = $"{cityName}: {opponentName} adına kriz patladı! Halk güvenini kaybetti — oylar canlı sayımda {callerName} lehine kayıyor!";
            }
            else if (CompletedCities > 0)
            {
                int target = (draft.targetCityIndex >= 0 && draft.targetCityIndex < CompletedCities) ? draft.targetCityIndex : (CompletedCities - 1);
                cityName = MatchCityGenerator.CityName(Cities[target].CityId);
                cityVoteSnapshots[target] = cityVoteSnapshots[target].WithFlippedBlocks(seat, 26);
                detail = $"{cityName}: {opponentName} cephesinde büyük kriz! Seçmen bloklarının %26'sı {callerName} tarafına geçti!";
            }
            else
            {
                cityName = CitiesGenerated && CurrentCityIndex >= 0 ? MatchCityGenerator.CityName(Cities[CurrentCityIndex].CityId) : "Meydan";
                ShiftCurrentAudience(seat, 24, 24);
                detail = $"{cityName}: Meydanda büyük kriz skandalı — {opponentName} kalabalığın desteğini kaybetti!";
            }
        }

        RPC_BroadcastTacticalBanner(tag, draft.headline, detail, styleKind);
    }

    private void ShiftCurrentAudience(int beneficiarySeat, double boost, double drop)
    {
        audienceState?.ApplyTacticalSupportShift(beneficiarySeat, boost, drop);
        audienceTurn?.ApplyTacticalSupportShift(beneficiarySeat, boost, drop);
        var source = audienceTurn ?? audienceState;
        if (source == null) return;
        for (int i = 0; i < RallyAudienceState.Count; i++)
            AudienceVisuals.Set(i, source.Visual(i));
    }

    private void AdjustOpponentOverall(int opponentSeat, float delta, int qualityDelta)
    {
        if (politicalProgress.Established[opponentSeat])
        {
            for (int axis = 0; axis < 6; axis++)
                politicalProgress.Overall[opponentSeat, axis] = Math.Clamp(politicalProgress.Overall[opponentSeat, axis] + delta, 0, 100);
        }
        var current = opponentSeat == 0 ? FirstOverall : SecondOverall;
        if (!current.Established) return;
        current.Communist = Mathf.Clamp(current.Communist + delta, 0f, 100f);
        current.Capitalist = Mathf.Clamp(current.Capitalist + delta, 0f, 100f);
        current.Liberal = Mathf.Clamp(current.Liberal + delta, 0f, 100f);
        current.Socialist = Mathf.Clamp(current.Socialist + delta, 0f, 100f);
        current.Democrat = Mathf.Clamp(current.Democrat + delta, 0f, 100f);
        current.Fascist = Mathf.Clamp(current.Fascist + delta, 0f, 100f);
        if (qualityDelta != 0) current.LastQuality = Math.Max(0, current.LastQuality + qualityDelta);
        if (opponentSeat == 0) FirstOverall = current; else SecondOverall = current;
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_BroadcastTacticalBanner(string tag, string headline, string detail, int styleKind)
    {
        Runner.GetComponent<RallySessionLink>()?.Launcher?.ShowTacticalBanner(tag, headline, detail, styleKind);
    }

    internal void TickTacticalPlans()
    {
        if (!IsUsable || !TacticalPlanAllowed(Phase))
        {
            tacticalPlans.Clear();
            OwnTacticalPlan = null;
            OwnTacticalPlanDigest = null;
            TacticalDecisionPending = false;
            return;
        }
    }

    internal void CancelTacticalPlanRequest(PlayerRef caller, int request)
    {
        if (tacticalPlans.TryGetValue(caller, out var p) && p.Request == request) tacticalPlans.Remove(caller);
    }
}
