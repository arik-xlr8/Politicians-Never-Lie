using System;
using System.Collections.Generic;
using System.Text;
using Fusion;
using Newtonsoft.Json;
using UnityEngine;

public sealed partial class MatchController
{
    [Networked] public NetworkBool AIReady { get; private set; }
    [Networked] public NetworkString<_128> AIState { get; private set; }
    public AIManager Evaluator { get; private set; }
    public RallyEvaluationView LocalEvaluation { get; private set; }
    private readonly List<RallyEvaluationView> ownEvaluationHistory = new List<RallyEvaluationView>();
    public IReadOnlyList<RallyEvaluationView> OwnEvaluationHistory => ownEvaluationHistory.AsReadOnly();

    private void RememberOwnEvaluation(RallyEvaluationView view)
    {
        if (view == null || view.player != Runner.LocalPlayer.PlayerId || view.city < 0 || view.city > CurrentCityIndex ||
            view.city >= MatchCityGenerator.CityCount || view.speech < 0 || view.speech >= SpeechesPerCity ||
            (view.city == CurrentCityIndex && view.speech > CurrentSpeechIndex)) return;
        PlayerRef first = CityFirstSpeakers[view.city];
        if (first != PlayerOne && first != PlayerTwo) return;
        var speaker = view.speech % 2 == 0 ? first : OtherPlayer(first);
        if (view.role != (speaker == Runner.LocalPlayer ? "Speaker" : "Counterpropagandist")) return;
        // A late segment/duplicate cannot replace a terminal result or the selected history.
        if (ownEvaluationHistory.Exists(v => v.city == view.city && v.speech == view.speech)) return;
        if (view.final && !RallySpeechHistory.Store(ownEvaluationHistory, view, Runner.LocalPlayer.PlayerId)) return;
        if (view.city == CurrentCityIndex && view.speech == CurrentSpeechIndex)
            LocalEvaluation = view.final ? ownEvaluationHistory[ownEvaluationHistory.Count - 1] : view;
    }
    private int viewSequence, receivingSequence = -1, receivingPart, receivingParts, receivingTick, receivingCity, receivingSpeech, receivingBytes;
    private readonly StringBuilder receivingView = new StringBuilder();

    internal void ReportAIReadiness(bool ready, string state)
    {
        if (!IsUsable || !HasStateAuthority || Phase != MatchPhase.Lobby) return;
        AIReady = ready; ReportAIState(state);
    }
    internal void ReportAIState(string state)
    {
        if (IsUsable && HasStateAuthority) AIState = state.Length <= 128 ? state : state.Substring(0, 128);
    }

    internal void SendEvaluationView(RallyEvaluationRecord record)
    {
        if (!HasStateAuthority || !IsUsable) return;
        var view = RallyEvaluationView.From(record);
        if (view.player != PlayerOne.PlayerId && view.player != PlayerTwo.PlayerId) return;
        var player = PlayerOne.PlayerId == view.player ? PlayerOne : PlayerTwo;
        if (player == Runner.LocalPlayer) { RememberOwnEvaluation(view); return; }
        // Full owner transcript in Development AND Release. Never trim it to fit reasons.
        var parts = RallySpeechHistory.Parts(view);
        int sequence = ++viewSequence;
        for (int i = 0; i < parts.Count; i++)
            RPC_PrivateEvaluationView(player, TranscriptSession.ToString(), view.city, view.speech, view.startTick,
                sequence, i, parts.Count, parts[i]);
    }

    // This is display-only and can ONLY originate at StateAuthority. It never applies a score.
    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_PrivateEvaluationView([RpcTarget] PlayerRef target, string session, int city, int speech, int tick,
        int sequence, int part, int parts, string text)
    {
        // Reliable owner-only history may finish arriving after a turn/city boundary.
        // Accept past display records, never future ones; this RPC cannot mutate gameplay.
        if (target != Runner.LocalPlayer || session != TranscriptSession.ToString() || city < 0 || city > CurrentCityIndex || city >= MatchCityGenerator.CityCount ||
            speech < 0 || speech >= SpeechesPerCity || (city == CurrentCityIndex && speech > CurrentSpeechIndex) || tick <= 0 ||
            parts < 1 || parts > RallySpeechHistory.MaxParts || text == null ||
            Encoding.UTF8.GetByteCount(text) > RallySpeechHistory.PartBytes || sequence < receivingSequence) return;
        if (sequence > receivingSequence)
        {
            if (part != 0) return;
            receivingSequence = sequence; receivingPart = 0; receivingParts = parts; receivingTick = tick;
            receivingCity = city; receivingSpeech = speech; receivingBytes = 0; receivingView.Clear();
        }
        int bytes = Encoding.UTF8.GetByteCount(text);
        if (part != receivingPart || parts != receivingParts || tick != receivingTick || city != receivingCity || speech != receivingSpeech ||
            receivingBytes + bytes > RallySpeechHistory.MaxPayloadBytes) return;
        receivingView.Append(text); receivingPart++; receivingBytes += bytes;
        if (receivingPart == parts)
        {
            try
            {
                var view = JsonConvert.DeserializeObject<RallyEvaluationView>(receivingView.ToString());
                if (view != null && view.player == Runner.LocalPlayer.PlayerId && view.city == city && view.speech == speech && view.startTick == tick &&
                    (view.final || (city == CurrentCityIndex && speech == CurrentSpeechIndex && tick == SpeechStartTick))) RememberOwnEvaluation(view);
            }
            catch (JsonException) { /* Malformed display cannot mutate gameplay. */ }
            receivingView.Clear();
        }
    }

    public void DrawEvaluationStatus(bool controls)
    {
        GUILayout.Label("AI: " + AIState.ToString());
        if (controls && Phase == MatchPhase.Lobby && HasStateAuthority && !TestEvaluationEnabled && !AIReady &&
            GUILayout.Button("Retry AI readiness")) Evaluator?.RetryReadiness();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        var view = LocalEvaluation;
        if (view == null) return;
        GUILayout.Label("DEVELOPMENT DEBUG - your gameplay evaluation");
        GUILayout.Label("Player " + view.player + " / " + view.role + " / Speech " + (view.speech + 1) +
            (view.final ? " / FINAL" : " / Segment " + (view.segment + 1)));
        GUILayout.Label(view.status + " | " + view.latency.ToString("F2") + "s | Final complete: " +
            (view.final && (view.status == "Complete" || view.status == "Empty")));
        var wrap = new GUIStyle(GUI.skin.label) { wordWrap = true };
        GUILayout.Label("Submitted: " + (view.text == null ? "(not included in display payload; see local STT)" : view.text.Length == 0 ? "(empty - no score)" : view.text), wrap);
        if (view.quality >= 0 && view.ideology != null && view.ideology.Length == 6)
        {
            GUILayout.Label("Speech quality: " + view.quality + "/100");
            var names = new[] { "Communist", "Capitalist", "Liberal", "Socialist", "Democrat", "Fascist" };
            Color previous = wrap.normal.textColor;
            for (int axis = 0; axis < 6; axis++)
            {
                wrap.normal.textColor = FusionLauncher.IdeologyColor(axis);
                GUILayout.Label(names[axis] + " " + view.ideology[axis], wrap);
            }
            wrap.normal.textColor = previous;
            if (view.criteria != null && view.criteria.Length == 5) GUILayout.Label("Political consistency: " + view.criteria[3]);
            GUILayout.Label(view.summary, wrap);
        }
        if (!string.IsNullOrEmpty(view.error)) GUILayout.Label("AI ERROR: " + view.error, wrap);
#endif
    }
}
