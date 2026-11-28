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
public sealed class AIManager : MonoBehaviour
{
    public const float CriticalTimeoutSeconds = 20;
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
            if (match.AIReady && Time.realtimeSinceStartup >= readyUntil) { warmAttempted = false; match.ReportAIReadiness(false, "Refreshing AI readiness"); }
            if (!warming && !warmAttempted) StartCoroutine(Warmup());
            return;
        }
        if (match.Phase != MatchPhase.RallySpeech && match.Phase != MatchPhase.AwaitingFinalEvaluation) return;
        if (turnTick != match.SpeechStartTick)
        {
            StopRequests(); records.Clear(); turnTick = match.SpeechStartTick; acknowledged = false;
        }
        var ledger = match.Transcripts;
        if (ledger == null) return;
        foreach (var player in new[] { match.CurrentSpeaker, match.Counterpropagandist })
        {
            foreach (var segment in ledger.SegmentsFor(player.PlayerId))
            {
                if (records.Any(r => r.Identity.player == segment.Player && !r.Identity.final && r.Identity.segment == segment.Index)) continue;
                string earlier = string.Join(" ", ledger.SegmentsFor(segment.Player).Where(s => s.Index < segment.Index).Select(s => s.Text));
                Enqueue(segment.Player, segment.Role, segment.Index, false, segment.Text,
                    Context(segment.Player, earlier));
            }
        }
        foreach (var record in records.Where(r => r.Status == RallyAIStatus.Queued || r.Status == RallyAIStatus.Running))
            if (Time.realtimeSinceStartup - record.RequestedAt >= CriticalTimeoutSeconds)
            { Fail(record, "AI exceeded 20 seconds. Match cancelled; no winner."); return; }
        if (match.Phase == MatchPhase.AwaitingFinalEvaluation && ledger.Ready)
        {
            if (new[] { match.PlayerOne, match.PlayerTwo }.Any(p => ledger.StatusFor(p.PlayerId) != TranscriptStatus.Complete))
            { Fail(null, "Final transcript failed. Match cancelled; no winner."); return; }
            if (records.Where(r => !r.Identity.final).All(r => r.Succeeded))
            {
                foreach (var player in new[] { match.CurrentSpeaker, match.Counterpropagandist })
                {
                    if (records.Any(r => r.Identity.player == player.PlayerId && r.Identity.final)) continue;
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
                foreach (var player in new[] { match.PlayerOne, match.PlayerTwo })
                    priorSpeech[player.PlayerId] = Tail(ledger.TextFor(player.PlayerId));
                acknowledged = match.TryCompleteFinalEvaluation(match.EvaluationTicket);
                if (!acknowledged) { Fail(null, "Final evaluation identity rejected. No winner."); return; }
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
        if (records.Count >= 10) throw new InvalidOperationException("Evaluation queue exceeded turn bounds.");
        var identity = new RallyAIIdentity { requestId = Guid.NewGuid().ToString("N"), match = match.TranscriptSession.ToString(),
            city = match.CurrentCityIndex, speech = match.CurrentSpeechIndex, startTick = match.SpeechStartTick,
            player = player, role = role.ToString(), segment = segment, final = final };
        var record = new RallyEvaluationRecord(identity, text, context, Time.realtimeSinceStartup);
        records.Add(record); match.SendEvaluationView(record);
        if (record.Status == RallyAIStatus.Empty) Publish(record);
        return record;
    }

    private bool IsCurrent(RallyEvaluationRecord record) => match != null && match.IsUsable && match.HasStateAuthority &&
        !match.TestEvaluationEnabled && (match.Phase == MatchPhase.RallySpeech || match.Phase == MatchPhase.AwaitingFinalEvaluation) &&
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
        requests.Add(request); return request;
    }

    private IEnumerator Evaluate(RallyEvaluationRecord record)
    {
        active++; record.Status = RallyAIStatus.Running;
        match.ReportAIState("Evaluating speech; 20-second deadline"); match.SendEvaluationView(record);
        using (var request = Post("/api/speech/evaluate", new { text = record.Text, previousContext = record.Context,
            gameplay = true, identity = record.Identity }, 20))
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
                if (!record.TryApply(record.Identity, result, Time.realtimeSinceStartup)) throw new InvalidOperationException("Late/duplicate AI result rejected.");
            }
            catch (Exception exception) { error = exception.Message; }
            if (error != null) { Fail(record, error); yield break; }
            Publish(record);
        }
    }

    private void Publish(RallyEvaluationRecord record)
    {
        match.SendEvaluationView(record);
        if (record.Identity.final) FinalEvaluated?.Invoke(record); else SegmentEvaluated?.Invoke(record);
    }

    private IEnumerator Warmup()
    {
        warming = warmAttempted = true; match.ReportAIReadiness(false, "Warming Ollama and checking two-player latency...");
        using (var request = Post("/api/speech/warmup", new { }, 120))
        {
            yield return request.SendWebRequest(); requests.Remove(request); warming = false;
            if (match == null || !match.IsUsable || match.Phase != MatchPhase.Lobby || match.TestEvaluationEnabled) yield break;
            try
            {
                if (request.result != UnityWebRequest.Result.Success) throw new Exception("AI readiness failed. Start backend/Ollama, then retry.");
                float seconds = RallyAIResult.ReadyLatency(request.downloadHandler.text);
                readyUntil = Time.realtimeSinceStartup + 50;
                match.ReportAIReadiness(true, "AI ready; paired check " + seconds.ToString("F2") + "s / 20s");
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
        if (record != null)
        { record.Status = RallyAIStatus.Failed; record.Error = error; record.Latency = Time.realtimeSinceStartup - record.RequestedAt; match.SendEvaluationView(record); }
        match.ReportAIState("AI error: match cancelled; no winner");
        match.CancelMatch(error.Length > 100 ? error.Substring(0, 100) + "; no winner." : error + " No winner.");
        StopRequests();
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
