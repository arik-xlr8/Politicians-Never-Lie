using System;
using System.Collections;
using System.Linq;
using System.Text;
using Fusion;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

public sealed partial class LiveMcpBridge
{
    UnityWebRequest assistantHttp;
    PlayerRef assistantCaller;
    int assistantRequest;
    MatchPhase assistantPhase;
    int assistantCity, assistantSpeech;
    bool advicePreparing, adviceCancelled;
    RallyPublicOverall assistantOne, assistantTwo;
    bool AdviceStillCurrent => Valid && match.Phase == assistantPhase && match.CurrentCityIndex == assistantCity &&
        match.CurrentSpeechIndex == assistantSpeech && match.FirstOverall.Equals(assistantOne) && match.SecondOverall.Equals(assistantTwo);
    void TickAssistant()
    {
        match.TickAssistant();
        if (assistantHttp != null && (!Valid || match.Phase != assistantPhase || (!match.IsTacticalRequestActive && (match.CurrentCityIndex != assistantCity || match.CurrentSpeechIndex != assistantSpeech)))) assistantHttp.Abort();
    }
    public void AskAssistant(PlayerRef caller, int request, string question)
    {
        if (!Valid || !Ready || !MatchController.AssistantAllowed(match.Phase) || assistantHttp != null || advicePreparing)
        { match.DeliverAssistant(caller, request, "{\"error\":\"assistant_unavailable\"}"); return; }
        advicePreparing = true; adviceCancelled = false; StartCoroutine(AssistantCall(caller, request, question));
    }
    public void CancelAssistant(PlayerRef caller, int request)
    {
        if (caller == assistantCaller && request == assistantRequest)
        { adviceCancelled = true; if (assistantHttp != null) assistantHttp.Abort(); }
    }
    IEnumerator AssistantCall(PlayerRef caller, int id, string question)
    {
        string active = session;
        assistantCaller = caller; assistantRequest = id; assistantPhase = match.Phase; assistantCity = match.CurrentCityIndex; assistantSpeech = match.CurrentSpeechIndex;
        assistantOne = match.FirstOverall; assistantTwo = match.SecondOverall;
        float until = Time.unscaledTime + 6;
        while (busy && !adviceCancelled && AdviceStillCurrent && Time.unscaledTime < until) yield return null;
        if (!busy && !adviceCancelled && AdviceStillCurrent) yield return Publish();
        if (busy || !Ready || adviceCancelled || !AdviceStillCurrent || active != session)
        { advicePreparing = false; match.DeliverAssistant(caller, id, "{\"error\":\"assistant_interrupted\"}"); yield break; }
        // Fresh public projection acknowledged before inference; heartbeat continues independently.
        using (var request = new UnityWebRequest("http://127.0.0.1:5166/api/commander/ask", "POST"))
        {
            assistantHttp = request; advicePreparing = false; requests.Add(request);
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(new { question, expectedRevision = revision, feedback = OwnFinalFeedback(caller) })));
            request.downloadHandler = new DownloadHandlerBuffer(); request.timeout = 92;
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("X-PNL-Host-Key", key);
            request.SetRequestHeader("Authorization", "Bearer " + (caller == match.PlayerOne ? credentials.one : credentials.two));
            yield return request.SendWebRequest();
            string result = "{\"error\":\"assistant_interrupted\"}";
            if (request.result == UnityWebRequest.Result.Success)
            {
                try { result = PresentAssistant(request.downloadHandler.text); }
                catch (Exception) { result = "{\"error\":\"invalid_answer\"}"; }
            }
            else if (request.responseCode == 429) result = "{\"error\":\"assistant_busy\"}";
            else if (request.responseCode == 0 || request.responseCode == 401) result = "{\"error\":\"assistant_unavailable\"}";
            requests.Remove(request); assistantHttp = null;
            if (!adviceCancelled && AdviceStillCurrent && active == session)
                match.DeliverAssistant(caller, id, result);
        }
    }
    object OwnFinalFeedback(PlayerRef caller)
    {
        if (match.CurrentSlotOutcome != RallySlotOutcome.Valid ||
            (match.Phase != MatchPhase.RoleTransition && match.Phase != MatchPhase.RallyComplete)) return null;
        var ai = match.GetComponent<AIManager>();
        var record = ai == null ? null : ai.Records.LastOrDefault(r => r.Identity.final && r.Identity.player == caller.PlayerId &&
            r.Identity.match == match.TranscriptSession.ToString() && r.Identity.city == match.CurrentCityIndex &&
            r.Identity.speech == match.CurrentSpeechIndex && r.Identity.startTick == match.SpeechStartTick &&
            r.Status == RallyAIStatus.Complete && r.Result != null);
        if (record == null) return null;
        var f = record.Result;
        return new { cityIndex = record.Identity.city, speechIndex = record.Identity.speech, role = record.Identity.role,
            quality = f.Quality, argumentQuality = f.Criteria[0], persuasiveness = f.Criteria[1], concretePromises = f.Criteria[2],
            politicalConsistency = f.Criteria[3], clarity = f.Criteria[4], summary = f.Summary };
    }
    internal static string PresentAssistant(string raw)
    {
        if (raw.Length > 64000) throw new FormatException();
        var data = JObject.Parse(raw);
        string answer = (string)data["answer"];
        if (string.IsNullOrWhiteSpace(answer) || answer.Length > 7000) throw new FormatException();
        if ((bool?)data["isPartial"] == true) answer = "Kamusal kaynaklar alındı ancak güvenilir bir öneri tamamlanamadı. Daha kısa bir soru ile yeniden deneyin. Kaynakları kanıt bölümünde inceleyebilirsiniz.";
        // Citations remain in the optional evidence panel, not the compact advice paragraph.
        int sourcesAt = answer.IndexOf("\n\nKaynaklar:", StringComparison.Ordinal);
        if (sourcesAt >= 0) answer = answer.Substring(0, sourcesAt);
        answer = System.Text.RegularExpressions.Regex.Replace(answer, @"\s*\[[^\]\r\n]+#[^\]\r\n]+\]", "").Trim();
        // No tool arguments, headers, session credentials or backend error text reach UI.
        return JsonConvert.SerializeObject(new { answer, revision = (long?)data["evidenceRevision"] ?? 0,
            partial = (bool?)data["isPartial"] ?? true,
            sources = (data["sources"] as JArray ?? new JArray()).Take(15).Select(s => (string)s["document"] + "#" + (string)s["chunkId"]).ToArray(),
            tools = (data["toolsUsed"] as JArray ?? new JArray()).Values<string>().Where(t => ToolNames.Contains(t)).Take(5).ToArray() });
    }
}
