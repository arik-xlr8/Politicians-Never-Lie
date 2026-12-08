using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Fusion;
using UnityEngine;

// Read-only advice transport. PlayerRef comes exclusively from authenticated Fusion RPC context.
public sealed partial class MatchController
{
    public static bool AssistantAllowed(MatchPhase phase) => phase == MatchPhase.Lobby || phase == MatchPhase.CityPreparation || phase == MatchPhase.SpeechPreparation || phase == MatchPhase.RallySpeech || phase == MatchPhase.RoleTransition || phase == MatchPhase.RallyComplete || phase == MatchPhase.WaitingForBothPlayersReady || phase == MatchPhase.ElectionCounting;
    public bool AssistantPending => assistantPending != 0;
    public string AssistantReply { get; private set; }
    int assistantSequence, assistantPending, assistantPart, assistantParts;
    float assistantBegan;
    MatchPhase advicePhase;
    int adviceCity, adviceSpeech;
    RallyPublicOverall adviceOne, adviceTwo;
    bool AdviceChanged => Phase != advicePhase || CurrentCityIndex != adviceCity || CurrentSpeechIndex != adviceSpeech ||
        !FirstOverall.Equals(adviceOne) || !SecondOverall.Equals(adviceTwo);
    readonly Dictionary<PlayerRef, int> assistantSeen = new Dictionary<PlayerRef, int>();
    readonly Dictionary<PlayerRef, float> assistantRate = new Dictionary<PlayerRef, float>();
    readonly List<byte> assistantBytes = new List<byte>();
    public bool AskAssistant(string question)
    {
        if (!IsUsable || !AssistantAllowed(Phase) || AssistantPending || string.IsNullOrWhiteSpace(question) || Encoding.UTF8.GetByteCount(question) > 300) return false;
        advicePhase = Phase; adviceCity = CurrentCityIndex; adviceSpeech = CurrentSpeechIndex;
        adviceOne = FirstOverall; adviceTwo = SecondOverall;
        assistantIsPlan = false; assistantIsTacticalPlan = false; assistantPending = ++assistantSequence; assistantBegan = Time.unscaledTime;
        assistantPart = assistantParts = 0; assistantBytes.Clear(); AssistantReply = null;
        RPC_AskAssistant(TranscriptSession.ToString(), assistantPending, Encoding.UTF8.GetBytes(question.Trim()));
        return true;
    }
    public void CancelAssistant()
    {
        if (assistantPending == 0) return;
        if (IsUsable) RPC_CancelAssistant(TranscriptSession.ToString(), assistantPending);
        assistantPending = 0; assistantBytes.Clear(); AssistantReply = "{\"error\":\"assistant_interrupted\"}";
    }
    internal void TickAssistant()
    {
        TickActionPlans();
        TickTacticalPlans();
        if (!assistantIsPlan && !assistantIsTacticalPlan && !AssistantPending && AssistantReply != null && AdviceChanged)
            AssistantReply = null;
        if (AssistantPending && (!IsUsable || (assistantIsPlan ? Phase != MatchPhase.ElectionCounting : assistantIsTacticalPlan ? !TacticalPlanAllowed(Phase) : (!AssistantAllowed(Phase) || AdviceChanged)) || Time.unscaledTime - assistantBegan > 95)) CancelAssistant();
    }
    [Rpc(RpcSources.All, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    private void RPC_AskAssistant(string session, int request, byte[] questionBytes, RpcInfo info = default)
    {
        if (!IsUsable || !HasStateAuthority || session != TranscriptSession.ToString() ||
            (info.Source != PlayerOne && info.Source != PlayerTwo) || !Runner.ActivePlayers.Contains(info.Source) ||
            request <= 0 || (assistantSeen.TryGetValue(info.Source, out int previous) && request <= previous)) return;
        assistantSeen[info.Source] = request;
        if (!AssistantAllowed(Phase) || questionBytes == null || questionBytes.Length == 0 || questionBytes.Length > 300 ||
            (assistantRate.TryGetValue(info.Source, out float at) && Time.unscaledTime < at))
        { DeliverAssistant(info.Source, request, "{\"error\":\"assistant_busy\"}"); return; }
        assistantRate[info.Source] = Time.unscaledTime + 2;
        string question;
        try { question = new UTF8Encoding(false, true).GetString(questionBytes); }
        catch (DecoderFallbackException) { DeliverAssistant(info.Source, request, "{\"error\":\"invalid_question\"}"); return; }
        if (string.IsNullOrWhiteSpace(question)) { DeliverAssistant(info.Source, request, "{\"error\":\"invalid_question\"}"); return; }
        GetComponent<LiveMcpBridge>().AskAssistant(info.Source, request, question);
    }
    [Rpc(RpcSources.All, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    private void RPC_CancelAssistant(string session, int request, RpcInfo info = default)
    {
        if (!IsUsable || !HasStateAuthority || session != TranscriptSession.ToString() ||
            (info.Source != PlayerOne && info.Source != PlayerTwo)) return;
        GetComponent<LiveMcpBridge>().CancelAssistant(info.Source, request);
        CancelPhonePlanRequest(info.Source, request);
        CancelTacticalPlanRequest(info.Source, request);
    }
    internal void DeliverAssistant(PlayerRef target, int request, string json)
    {
        if (!IsUsable || !HasStateAuthority || Phase == MatchPhase.Cancelled || !Runner.ActivePlayers.Contains(target)) return;
        byte[] bytes = Encoding.UTF8.GetBytes(json);
        if (bytes.Length > 18000) bytes = Encoding.UTF8.GetBytes("{\"error\":\"result_limit\"}");
        int count = (bytes.Length + 299) / 300;
        for (int i = 0; i < count; i++) RPC_AssistantReply(target, TranscriptSession.ToString(), request, i, count, bytes.Skip(i * 300).Take(300).ToArray());
    }
    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_AssistantReply([RpcTarget] PlayerRef target, string session, int request, int part, int parts, byte[] bytes)
    {
        if (!assistantIsPlan && !assistantIsTacticalPlan && AdviceChanged) return;
        if (target != Runner.LocalPlayer || session != TranscriptSession.ToString() || request == 0 || request != assistantPending ||
            part != assistantPart || parts < 1 || parts > 60 || bytes == null || bytes.Length > 300 ||
            (part != 0 && parts != assistantParts) || assistantBytes.Count + bytes.Length > 18000) return;
        if (part == 0) assistantParts = parts;
        assistantBytes.AddRange(bytes); assistantPart++;
        if (assistantPart != parts) return;
        AssistantReply = Encoding.UTF8.GetString(assistantBytes.ToArray()); assistantBytes.Clear(); assistantPending = 0;
        ReceivePhonePlan(AssistantReply);
        ReceiveTacticalPlan(AssistantReply);
    }
}
