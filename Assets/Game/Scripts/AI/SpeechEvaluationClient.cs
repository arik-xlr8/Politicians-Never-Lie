
using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class SpeechEvaluationClient : MonoBehaviour
{
    private const string ApiUrl =
        "http://localhost:5166/api/speech/evaluate";

    private string speechText =
        "Demirkent halkı! Sizlere daha iyi bir gelecek vadediyorum.";

    private string resultText = "No evaluation yet.";
    // Read by the development-only standalone test GUI.
#pragma warning disable CS0414
    private bool isLoading;
#pragma warning restore CS0414

    [Serializable]
    private class SpeechRequest
    {
        public string text;
    }
    
    [Serializable]
    private class IdeologyScores
    {
        public int communism;
        public int capitalism;
        public int liberalism;
        public int socialism;
        public int democrat;
        public int fascist;
    }


    [Serializable]
    private class SpeechResult
    {
        public int speechEffectiveness;
        public IdeologyScores ideologyScores;
        public string summary;
        public bool isMock;
        public string model;
    }

    private IEnumerator EvaluateSpeech()
    {
        isLoading = true;
        resultText = "AI is evaluating your speech...";

        var request = new SpeechRequest { text = speechText };
        string json = JsonUtility.ToJson(request);

        using (var webRequest = new UnityWebRequest(
            ApiUrl, UnityWebRequest.kHttpVerbPOST))
        {
            byte[] body = Encoding.UTF8.GetBytes(json);

            webRequest.uploadHandler =
                new UploadHandlerRaw(body);

            webRequest.downloadHandler =
                new DownloadHandlerBuffer();

            webRequest.SetRequestHeader(
                "Content-Type", "application/json");

            webRequest.SetRequestHeader("X-PNL-Host-Key", Environment.GetEnvironmentVariable("PNL_MCP_HOST_KEY") ?? "");
            webRequest.timeout = 120;

            yield return webRequest.SendWebRequest();

            if (webRequest.result != UnityWebRequest.Result.Success)
            {
                resultText = "ERROR: " + webRequest.error;
                Debug.LogError(webRequest.downloadHandler.text);
            }
            else
            {
                try
                {
                    var result = JsonUtility.FromJson<SpeechResult>(
                        webRequest.downloadHandler.text);

                    if (result == null || result.ideologyScores == null)
                        throw new Exception("Invalid AI response.");

                    
                    resultText =
                        $"Speech Effectiveness: {result.speechEffectiveness}/100\n\n" +
                        $"Communism: {result.ideologyScores.communism}\n" +
                        $"Capitalism: {result.ideologyScores.capitalism}\n" +
                        $"Liberalism: {result.ideologyScores.liberalism}\n" +
                        $"Socialism: {result.ideologyScores.socialism}\n" +
                        $"Democrat: {result.ideologyScores.democrat}\n" +
                        $"Fascist: {result.ideologyScores.fascist}\n\n" +
                        $"AI: {result.summary}\n" +
                        $"Model: {result.model}";


                    Debug.Log("AI Evaluation:\n" + resultText);
                }
                catch (Exception ex)
                {
                    resultText = "Invalid AI response: " + ex.Message;
                    Debug.LogError(ex);
                }
            }
        }

        isLoading = false;
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private void OnGUI()
    {
        GUILayout.BeginArea(
            new Rect(20, 270, 450, 470),
            GUI.skin.box);

        GUILayout.Label("POLITICAL SPEECH AI");

        GUILayout.Space(10);

        GUILayout.Label("Your speech:");

        speechText = GUILayout.TextArea(
            speechText,
            GUILayout.Height(100));

        GUI.enabled = !isLoading;

        if (GUILayout.Button(
            "DELIVER SPEECH",
            GUILayout.Height(40)))
        {
            StartCoroutine(EvaluateSpeech());
        }

        GUI.enabled = true;

        GUILayout.Space(15);

        GUILayout.Label(resultText);

        GUILayout.EndArea();
    }
#endif
}
