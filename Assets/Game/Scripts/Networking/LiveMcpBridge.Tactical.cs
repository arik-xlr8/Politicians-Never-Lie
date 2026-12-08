using System;
using System.Collections;
using System.Text;
using Fusion;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

public sealed partial class LiveMcpBridge
{
    public void AskTacticalPlan(PlayerRef caller, int request, string question)
    {
        if (!Valid || !Ready || !MatchController.TacticalPlanAllowed(match.Phase) || assistantHttp != null)
        {
            match.DeliverAssistant(caller, request, "{\"error\":\"assistant_unavailable\"}");
            return;
        }
        StartCoroutine(TacticalPlanCall(caller, request, question));
    }

    IEnumerator TacticalPlanCall(PlayerRef caller, int id, string question)
    {
        string active = session;
        assistantCaller = caller; assistantRequest = id; assistantPhase = match.Phase;
        assistantCity = match.CurrentCityIndex; assistantSpeech = match.CurrentSpeechIndex;
        float until = Time.unscaledTime + 4f;
        while (busy && Time.unscaledTime < until) yield return null;
        if (!busy && Valid && active == session) yield return Publish();
        if (!Valid || !Ready || active != session || !MatchController.TacticalPlanAllowed(match.Phase))
        {
            match.DeliverAssistant(caller, id, "{\"error\":\"assistant_interrupted\"}");
            yield break;
        }
        using (var request = new UnityWebRequest("http://127.0.0.1:5166/api/commander/propose-tactical", "POST"))
        {
            assistantHttp = request; requests.Add(request);
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(new { question })));
            request.downloadHandler = new DownloadHandlerBuffer(); request.timeout = 28;
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + (caller == match.PlayerOne ? credentials.one : credentials.two));
            yield return request.SendWebRequest();
            string result = "{\"error\":\"assistant_interrupted\"}";
            if (Valid && active == session && MatchController.TacticalPlanAllowed(match.Phase))
            {
                if (request.result == UnityWebRequest.Result.Success)
                    try { result = match.RegisterTacticalPlan(caller, id, request.downloadHandler.text, session, revision); }
                    catch (Exception) { result = "{\"error\":\"invalid_plan\"}"; }
                else if (request.responseCode == 429) result = "{\"error\":\"assistant_busy\"}";
                else if (request.responseCode == 422) result = "{\"error\":\"invalid_plan\"}";
                else if (request.responseCode == 0 || request.responseCode == 401) result = "{\"error\":\"assistant_unavailable\"}";
                match.DeliverAssistant(caller, id, result);
            }
            requests.Remove(request); assistantHttp = null;
        }
    }
}
