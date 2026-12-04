using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Fusion;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

// Host-only bridge to the EXISTING speech endpoint. Scores never enter via player RPCs.
[DisallowMultipleComponent]
public sealed partial class AIManager : MonoBehaviour
{
    public const float CriticalTimeoutSeconds = 120;
    public const int MaxEvaluationRecords = 2 * (RallyTranscriptLedger.MaxSegments + 1);
    public const string TimeoutMessage = "AI değerlendirmesi zaman aşımına uğradı — bu tur etkisiz.";
    public const string FailureMessage = "AI değerlendirmesi başarısız — bu tur etkisiz.";
    private readonly Func<float> clock = () => Time.realtimeSinceStartup;
    private float Now => clock();
    private MatchController match;
    private string endpoint;
    private int turnTick = -1, active;
    private bool warming, warmAttempted, acknowledged, bypass;
    private float readyUntil;
    private readonly List<UnityWebRequest> requests = new List<UnityWebRequest>();
    private readonly List<RallyEvaluationRecord> records = new List<RallyEvaluationRecord>();
    private readonly Dictionary<int, string> priorSpeech = new Dictionary<int, string>();
    public IReadOnlyList<RallyEvaluationRecord> Records => records.AsReadOnly();
    // Task 6 observes contributions here. Final summaries are explicitly separate.
    public event Action<RallyEvaluationRecord> SegmentEvaluated;
    public event Action<RallyEvaluationRecord> FinalEvaluated;

    private void Awake()
    {
        match = GetComponent<MatchController>();
        endpoint = Environment.GetEnvironmentVariable("PNL_AI_URL") ?? "http://127.0.0.1:5166";
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) || !uri.IsLoopback || uri.Scheme != "http" ||
            uri.UserInfo.Length > 0 || uri.Query.Length > 0 || uri.Fragment.Length > 0)
            endpoint = null;
        else endpoint = endpoint.TrimEnd('/');
    }

    private void Update()
    {
        if (match == null || !match.IsUsable || !match.HasStateAuthority) return;
        if (UpdateRunoffEvaluation()) return;
        if (match.Phase == MatchPhase.Cancelled || match.Phase == MatchPhase.RallyComplete || match.Phase == MatchPhase.ElectionNightPending)
        { if (requests.Count > 0) StopRequests(); return; }
        if (match.TestEvaluationEnabled)
        {
            if (!bypass) { StopRequests(); bypass = true; match.ReportAIReadiness(false, "TEST ONLY: manual evaluation mode"); }
            return;
        }
        if (bypass) { bypass = false; warmAttempted = false; }
        if (match.Phase == MatchPhase.Lobby)
        {
            if (endpoint == null) { match.ReportAIReadiness(false, "AI URL must be Host loopback HTTP."); return; }
            if (match.AIReady && Now >= readyUntil) { warmAttempted = false; match.ReportAIReadiness(false, "Refreshing AI readiness"); }
            if (!warming && !warmAttempted) StartCoroutine(Warmup());
            return;
        }
        if (match.Phase != MatchPhase.RallySpeech && match.Phase != MatchPhase.AwaitingFinalEvaluation) return;
        if (turnTick != match.SpeechStartTick)
        {
            StopRequests(); records.Clear(); turnTick = match.SpeechStartTick; acknowledged = false;
        }
        var ledger = match.Transcripts;
        if (ledger == null || match.CurrentSlotOutcome != RallySlotOutcome.Pending) return;
        foreach (var record in records.Where(r => r.Status == RallyAIStatus.Queued || r.Status == RallyAIStatus.Running))
            if (Now - record.RequestedAt >= CriticalTimeoutSeconds)
            { Fail(record, TimeoutMessage); return; }
        foreach (var player in new[] { match.CurrentSpeaker, match.Counterpropagandist })
        {
            foreach (var segment in ledger.SegmentsFor(player.PlayerId))
            {
                if (records.Any(r => r.Identity.player == segment.Player && !r.Identity.final && r.Identity.segment == segment.Index)) continue;
                if (records.Count >= MaxEvaluationRecords) { Fail(null, FailureMessage); return; }
                string earlier = string.Join(" ", ledger.SegmentsFor(segment.Player).Where(s => s.Index < segment.Index).Select(s => s.Text));
                Enqueue(segment.Player, segment.Role, segment.Index, false, segment.Text,
                    Context(segment.Player, earlier));
            }
        }
        if (match.Phase == MatchPhase.AwaitingFinalEvaluation && ledger.Ready)
        {
            if (new[] { match.PlayerOne, match.PlayerTwo }.Any(p => ledger.StatusFor(p.PlayerId) != TranscriptStatus.Complete))
            { Fail(null, "Final transcript failed; no valid evaluation possible."); return; }
            if (records.Where(r => !r.Identity.final).All(r => r.Succeeded))
            {
                foreach (var player in new[] { match.CurrentSpeaker, match.Counterpropagandist })
                {
                    if (records.Any(r => r.Identity.player == player.PlayerId && r.Identity.final)) continue;
                    if (records.Count >= MaxEvaluationRecords) { Fail(null, FailureMessage); return; }
                    string full = ledger.TextFor(player.PlayerId);
                    var final = Enqueue(player.PlayerId, player == match.CurrentSpeaker ? TranscriptRole.Speaker : TranscriptRole.Counterpropagandist,
                        -1, true, full, Context(player.PlayerId, ""));
                    // A one-segment speech was already evaluated with this exact context.
                    // Reuse it as completion, never emit a second segment contribution.
                    var same = records.FirstOrDefault(r => !r.Identity.final && r.Identity.player == player.PlayerId &&
                        r.Text == final.Text && r.Context == final.Context && r.Status == RallyAIStatus.Complete);
                    if (same != null)
                    {
                        final.Result = same.Result; final.Latency = same.Latency; final.Status = RallyAIStatus.Complete;
                        final.ReusedSegment = true; Publish(final);
                    }
                }
            }
            if (!acknowledged && FinalsSucceeded(match.EvaluationTicket))
            {
                acknowledged = match.TryCompleteFinalEvaluation(match.EvaluationTicket);
                if (!acknowledged) { Fail(null, "Final evaluation identity rejected."); return; }
                foreach (var player in new[] { match.PlayerOne, match.PlayerTwo })
                    priorSpeech[player.PlayerId] = Tail(ledger.TextFor(player.PlayerId));
                foreach (var final in records.Where(r => r.Identity.final))
                { match.SendEvaluationView(final); FinalEvaluated?.Invoke(final); }
                match.ReportAIState("Final evaluations complete");
            }
        }
        foreach (var record in records.Where(r => r.Status == RallyAIStatus.Queued).ToArray())
        { if (active >= 2) break; StartCoroutine(Evaluate(record)); }
    }

    private static string Tail(string text) => text.Length <= 3000 ? text : text.Substring(text.Length - 3000);
    private string Context(int player, string earlier) => Tail((priorSpeech.TryGetValue(player, out var prior) ? prior : "") +
        (string.IsNullOrEmpty(earlier) ? "" : "\nEarlier in this speech: " + earlier));

    private RallyEvaluationRecord Enqueue(int player, TranscriptRole role, int segment, bool final, string text, string context)
    {
        if (records.Count >= MaxEvaluationRecords) throw new InvalidOperationException("Evaluation queue exceeded turn bounds.");
        var identity = new RallyAIIdentity { requestId = Guid.NewGuid().ToString("N"), match = match.TranscriptSession.ToString(),
            city = match.CurrentCityIndex, speech = match.CurrentSpeechIndex, startTick = match.SpeechStartTick,
            player = player, role = role.ToString(), segment = segment, final = final };
        var record = new RallyEvaluationRecord(identity, text, context, Now);
        records.Add(record); match.SendEvaluationView(record);
        if (record.Status == RallyAIStatus.Empty) Publish(record);
        return record;
    }

    private bool IsCurrent(RallyEvaluationRecord record) => match != null && match.IsUsable && match.HasStateAuthority &&
        !match.TestEvaluationEnabled && match.CurrentSlotOutcome == RallySlotOutcome.Pending && (match.Phase == MatchPhase.RallySpeech || match.Phase == MatchPhase.AwaitingFinalEvaluation) &&
        record.Identity.match == match.TranscriptSession.ToString() && record.Identity.city == match.CurrentCityIndex &&
        record.Identity.speech == match.CurrentSpeechIndex && record.Identity.startTick == match.SpeechStartTick &&
        (record.Identity.player == match.CurrentSpeaker.PlayerId ? record.Identity.role == "Speaker" :
            record.Identity.player == match.Counterpropagandist.PlayerId && record.Identity.role == "Counterpropagandist") && records.Contains(record);

    public bool FinalsSucceeded(RallyEvaluationTicket ticket) => match != null && match.IsUsable && ticket.MatchId == match.Object.Id &&
        ticket.CityIndex == match.CurrentCityIndex && ticket.SpeechIndex == match.CurrentSpeechIndex && ticket.StartTick == turnTick &&
        records.Count(r => r.Identity.final && IsCurrent(r) && r.Succeeded) == 2;

    private UnityWebRequest Post(string path, object body, int timeout)
    {
        var request = new UnityWebRequest(endpoint + path, "POST") {
            uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(body))),
            downloadHandler = new DownloadHandlerBuffer(), timeout = timeout };
        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("X-PNL-Host-Key", Environment.GetEnvironmentVariable("PNL_MCP_HOST_KEY") ?? "");
        requests.Add(request); return request;
    }

    private IEnumerator Evaluate(RallyEvaluationRecord record)
    {
        active++; record.Status = RallyAIStatus.Running;
        match.ReportAIState("Evaluating speech; 120-second deadline (queue included)"); match.SendEvaluationView(record);
        using (var request = Post("/api/speech/evaluate", new { text = record.Text, previousContext = record.Context,
            gameplay = true, identity = record.Identity }, Mathf.Max(1, Mathf.CeilToInt(CriticalTimeoutSeconds - (Now - record.RequestedAt)))))
        {
            yield return request.SendWebRequest();
            requests.Remove(request); active--;
            if (!IsCurrent(record)) yield break;
            string error = null;
            try
            {
                if (request.result != UnityWebRequest.Result.Success) throw new InvalidOperationException("AI HTTP " + request.responseCode + ": " + request.error);
                if (request.downloadHandler.data.Length > 65536) throw new FormatException("AI response too large.");
                var result = RallyAIResult.Parse(request.downloadHandler.text, record.Identity);
                if (!record.TryApply(record.Identity, result, Now)) throw new InvalidOperationException("Late/duplicate AI result rejected.");
            }
            catch (Exception exception) { error = exception.Message; }
            if (error != null) { Fail(record, Now - record.RequestedAt >= CriticalTimeoutSeconds || request.responseCode == 504 ? TimeoutMessage : error); yield break; }
            Publish(record);
        }
    }

    private void Publish(RallyEvaluationRecord record)
    {
        // A final is published only when BOTH finals commit the atomic slot.
        if (record.Identity.final) return;
        match.SendEvaluationView(record); SegmentEvaluated?.Invoke(record);
    }

    private IEnumerator Warmup()
    {
        warming = warmAttempted = true; match.ReportAIReadiness(false, "Checking OpenAI access...");
        using (var request = Post("/api/speech/warmup", new { }, 210))
        {
            yield return request.SendWebRequest(); requests.Remove(request); warming = false;
            if (match == null || !match.IsUsable || match.Phase != MatchPhase.Lobby || match.TestEvaluationEnabled) yield break;
            try
            {
                if (request.result != UnityWebRequest.Result.Success) throw new Exception("AI erişimi doğrulanamadı. Host API anahtarını, kotasını ve internetini kontrol edip tekrar deneyin.");
                float seconds = RallyAIResult.ReadyLatency(request.downloadHandler.text);
                readyUntil = Now + 50;
                match.ReportAIReadiness(true, "AI ready; paired check " + seconds.ToString("F2") + "s / 120s");
            }
            catch (Exception error) { match.ReportAIReadiness(false, error.Message); }
        }
    }

    public void RetryReadiness()
    { if (match != null && match.IsUsable && match.HasStateAuthority && match.Phase == MatchPhase.Lobby && !warming) warmAttempted = false; }

    // Retire request identities at a city boundary, retaining political speech
    // context for subsequent rallies. Only the host campaign controller calls this.
    internal void RetireCity()
    {
        StopRequests(); records.Clear(); turnTick = -1; acknowledged = false;
    }

    private void Fail(RallyEvaluationRecord record, string error)
    {
        string message = error == TimeoutMessage ? TimeoutMessage : FailureMessage;
        if (!match.TryInvalidateTurn(match.EvaluationTicket, message)) return;
        StopRequests();
        foreach (var entry in records)
        { entry.Status = RallyAIStatus.Invalid; entry.Result = null; entry.Error = message; }
        // Explicit invalid finals replace either player's provisional display; no scores.
        foreach (var player in new[] { match.CurrentSpeaker, match.Counterpropagandist })
        {
            var final = records.FirstOrDefault(r => r.Identity.final && r.Identity.player == player.PlayerId);
            if (final == null)
            {
                final = new RallyEvaluationRecord(new RallyAIIdentity { requestId = Guid.NewGuid().ToString("N"),
                    match = match.TranscriptSession.ToString(), city = match.CurrentCityIndex, speech = match.CurrentSpeechIndex,
                    startTick = match.SpeechStartTick, player = player.PlayerId, segment = -1, final = true,
                    role = player == match.CurrentSpeaker ? "Speaker" : "Counterpropagandist" },
                    match.Transcripts?.TextFor(player.PlayerId) ?? "", "", Now) { AvailableTranscriptOnly = true };
                records.Add(final);
            }
            final.Status = RallyAIStatus.Invalid; final.Result = null; final.Error = message;
            final.Latency = record == null ? 0 : Math.Max(0, Now - record.RequestedAt);
            match.SendEvaluationView(final);
        }
    }

    private void StopRequests()
    {
        foreach (var request in requests) { request.Abort(); request.Dispose(); }
        requests.Clear(); StopAllCoroutines(); active = 0; warming = false;
        foreach (var record in records.Where(r => r.Status == RallyAIStatus.Queued || r.Status == RallyAIStatus.Running)) record.Status = RallyAIStatus.Cancelled;
    }
    private void OnDisable() => StopRequests();
    private void OnDestroy() => StopRequests();
}
