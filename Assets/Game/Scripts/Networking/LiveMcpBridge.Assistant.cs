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
    void TickAssistant()
    {
        match.TickAssistant();
        if (assistantHttp != null && (!Valid || match.Phase != assistantPhase || match.CurrentCityIndex != assistantCity || match.CurrentSpeechIndex != assistantSpeech)) assistantHttp.Abort();
    }
    public void AskAssistant(PlayerRef caller, int request, string question)
    {
        if (!Valid || !Ready || !MatchController.AssistantAllowed(match.Phase) || assistantHttp != null)
        { match.DeliverAssistant(caller, request, "{\"error\":\"assistant_unavailable\"}"); return; }
        StartCoroutine(AssistantCall(caller, request, question));
    }
    public void CancelAssistant(PlayerRef caller, int request)
    {
        if (assistantHttp != null && caller == assistantCaller && request == assistantRequest) assistantHttp.Abort();
    }
    IEnumerator AssistantCall(PlayerRef caller, int id, string question)
    {
        string active = session;
        assistantCaller = caller; assistantRequest = id; assistantPhase = match.Phase; assistantCity = match.CurrentCityIndex; assistantSpeech = match.CurrentSpeechIndex;
        // Independent coroutine: mandatory public-state heartbeat continues while LLM runs.
        using (var request = new UnityWebRequest("http://127.0.0.1:5166/api/commander/ask", "POST"))
        {
            assistantHttp = request; requests.Add(request);
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(new { question })));
            request.downloadHandler = new DownloadHandlerBuffer(); request.timeout = 92;
            request.SetRequestHeader("Content-Type", "application/json");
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
            if (Valid && active == session && match.Phase == assistantPhase && match.CurrentCityIndex == assistantCity && match.CurrentSpeechIndex == assistantSpeech)
                match.DeliverAssistant(caller, id, result);
        }
    }
    internal static string PresentAssistant(string raw)
    {
        if (raw.Length > 64000) throw new FormatException();
        var data = JObject.Parse(raw);
        string answer = (string)data["answer"];
        if (string.IsNullOrWhiteSpace(answer) || answer.Length > 7000) throw new FormatException();
        if ((bool?)data["isPartial"] == true) answer = "Kamusal kaynaklar alındı ancak güvenilir bir öneri tamamlanamadı. Daha kısa bir soru ile yeniden deneyin. Kaynakları kanıt bölümünde inceleyebilirsiniz.";
        // No tool arguments, headers, session credentials or backend error text reach UI.
        return JsonConvert.SerializeObject(new { answer, revision = (long?)data["evidenceRevision"] ?? 0,
            partial = (bool?)data["isPartial"] ?? true,
            sources = (data["sources"] as JArray ?? new JArray()).Take(15).Select(s => (string)s["document"] + "#" + (string)s["chunkId"]).ToArray(),
            tools = (data["toolsUsed"] as JArray ?? new JArray()).Values<string>().Where(t => ToolNames.Contains(t)).Take(5).ToArray() });
    }
}
