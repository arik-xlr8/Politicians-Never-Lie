using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public sealed partial class AIManager
{
    private RallyEvaluationRecord runoffRecord;
    private RallyEvaluationTicket runoffTicket;
    private bool UpdateRunoffEvaluation()
    {
        if (!match.IsRunoff)
        {
            if (runoffRecord != null) { StopRequests(); runoffRecord = null; }
            return false;
        }
        if (runoffRecord != null && !match.MatchesRunoff(runoffTicket)) { StopRequests(); runoffRecord = null; }
        if (match.Phase != MatchPhase.RunoffEvaluation) return true;
        if (runoffRecord == null)
        {
            var ledger = match.RunoffTranscripts;
            if (ledger == null || !ledger.Ready) return true;
            runoffTicket = match.CaptureTicket;
            int player = match.RunoffSpeaker.PlayerId;
            string text = ledger.TextFor(player);
            if (ledger.StatusFor(player) != TranscriptStatus.Complete || string.IsNullOrWhiteSpace(text))
            { EndRunoff(null, "Runoff transcript unavailable; no score. Tie fallback remains available."); return true; }
            runoffRecord = new RallyEvaluationRecord(new RallyAIIdentity { requestId = Guid.NewGuid().ToString("N"),
                match = match.TranscriptSession.ToString(), city = match.ElectionCityIndex, speech = match.RunoffOrdinal,
                startTick = match.RunoffStartTick, player = player, role = "Speaker", segment = -1, final = true },
                text, Context(player, ""), Now);
            // Same local endpoint, strict parser, model and rubric. No campaign event,
            // history append, donation, Overall update or NPC contribution is emitted.
        }
        if (Now - runoffRecord.RequestedAt >= CriticalTimeoutSeconds)
        { EndRunoff(null, TimeoutMessage); return true; }
        if (runoffRecord.Status == RallyAIStatus.Queued) StartCoroutine(EvaluateRunoff(runoffRecord, runoffTicket));
        return true;
    }
    private void EndRunoff(RallyAIResult result, string message)
    {
        var ticket = runoffTicket;
        StopRequests(); runoffRecord = null;
        match.ReportAIState(message);
        match.CompleteRunoff(ticket, result, result != null ? 1 : message == TimeoutMessage ? 3 : message == FailureMessage ? 2 : 4);
    }
    private IEnumerator EvaluateRunoff(RallyEvaluationRecord record, RallyEvaluationTicket ticket)
    {
        if (endpoint == null) { EndRunoff(null, FailureMessage); yield break; }
        record.Status = RallyAIStatus.Running;
        match.ReportAIState("Runoff evaluation; 120-second deadline including queue.");
        using (var request = Post("/api/speech/evaluate", new { text = record.Text, previousContext = record.Context,
            gameplay = true, identity = record.Identity }, Mathf.Max(1, Mathf.CeilToInt(CriticalTimeoutSeconds - (Now - record.RequestedAt)))))
        {
            yield return request.SendWebRequest(); requests.Remove(request);
            if (!match.MatchesRunoff(ticket) || !ReferenceEquals(record, runoffRecord)) yield break;
            RallyAIResult result = null; string message = "Runoff assessment complete.";
            try
            {
                if (request.result != UnityWebRequest.Result.Success || request.downloadHandler.data.Length > 65536) throw new InvalidOperationException();
                result = RallyAIResult.Parse(request.downloadHandler.text, record.Identity);
                if (!record.TryApply(record.Identity, result, Now)) throw new InvalidOperationException();
            }
            catch (Exception)
            { result = null; message = Now - record.RequestedAt >= CriticalTimeoutSeconds || request.responseCode == 504 ? TimeoutMessage : FailureMessage; }
            EndRunoff(result, message);
        }
    }
}
