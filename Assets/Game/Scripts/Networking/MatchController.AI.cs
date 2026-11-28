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
    private int viewSequence, receivingSequence = -1, receivingPart, receivingParts, receivingTick;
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
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (!HasStateAuthority || !IsUsable) return;
        var view = RallyEvaluationView.From(record);
        var player = PlayerOne.PlayerId == view.player ? PlayerOne : PlayerTwo;
        if (player == Runner.LocalPlayer) { LocalEvaluation = view; return; }
        string json = JsonConvert.SerializeObject(view);
        if (Encoding.UTF8.GetByteCount(json) > 16000) return;
        var parts = new List<string>(); var part = new StringBuilder(); int bytes = 0;
        foreach (char c in json)
        {
            int count = Encoding.UTF8.GetByteCount(new[] { c });
            if (bytes + count > 180) { parts.Add(part.ToString()); part.Clear(); bytes = 0; }
            part.Append(c); bytes += count;
        }
        if (part.Length > 0) parts.Add(part.ToString());
        int sequence = ++viewSequence;
        for (int i = 0; i < parts.Count; i++)
            RPC_PrivateEvaluationView(player, TranscriptSession.ToString(), CurrentCityIndex, CurrentSpeechIndex, SpeechStartTick,
                sequence, i, parts.Count, parts[i]);
#endif
    }

    // This is display-only and can ONLY originate at StateAuthority. It never applies a score.
    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_PrivateEvaluationView([RpcTarget] PlayerRef target, string session, int city, int speech, int tick,
        int sequence, int part, int parts, string text)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Final display RPCs may arrive with the snapshot that begins the five-second
        // transition. The gameplay result was already applied on the host; this only
        // displays the just-finished turn, whose start tick remains authoritative.
        bool displayTurn = speech == CurrentSpeechIndex ||
            (Phase == MatchPhase.RoleTransition && speech == CurrentSpeechIndex - 1);
        if (target != Runner.LocalPlayer || session != TranscriptSession.ToString() || city != CurrentCityIndex ||
            !displayTurn || tick != SpeechStartTick || parts < 1 || parts > 90 ||
            text == null || Encoding.UTF8.GetByteCount(text) > 180 || sequence < receivingSequence) return;
        if (sequence > receivingSequence)
        {
            if (part != 0) return;
            receivingSequence = sequence; receivingPart = 0; receivingParts = parts; receivingTick = tick; receivingView.Clear();
        }
        if (part != receivingPart || parts != receivingParts || tick != receivingTick || receivingView.Length + text.Length > 16000) return;
        receivingView.Append(text); receivingPart++;
        if (receivingPart == parts)
        {
            try
            {
                var view = JsonConvert.DeserializeObject<RallyEvaluationView>(receivingView.ToString());
                if (view != null && view.player == Runner.LocalPlayer.PlayerId && view.city == city && view.speech == speech) LocalEvaluation = view;
            }
            catch (JsonException) { /* Malformed display cannot mutate gameplay. */ }
            receivingView.Clear();
        }
#endif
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
        GUILayout.Label("Submitted: " + (string.IsNullOrEmpty(view.text) ? "(empty - no score)" : view.text), wrap);
        if (view.quality >= 0 && view.ideology != null && view.ideology.Length == 6)
        {
            GUILayout.Label("Speech quality: " + view.quality + "/100");
            GUILayout.Label("Communist " + view.ideology[0] + " | Capitalist " + view.ideology[1] + " | Liberal " + view.ideology[2]);
            GUILayout.Label("Socialist " + view.ideology[3] + " | Democrat " + view.ideology[4] + " | Fascist " + view.ideology[5]);
            if (view.criteria != null && view.criteria.Length == 5) GUILayout.Label("Political consistency: " + view.criteria[3]);
            GUILayout.Label(view.summary, wrap);
        }
        if (!string.IsNullOrEmpty(view.error)) GUILayout.Label("AI ERROR: " + view.error, wrap);
#endif
    }
}
