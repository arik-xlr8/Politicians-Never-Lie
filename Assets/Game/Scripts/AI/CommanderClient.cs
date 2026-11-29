using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// Local, read-only test client. No Fusion synchronization or game-state changes.
[DisallowMultipleComponent]
public class CommanderClient : MonoBehaviour
{
    [SerializeField] private string backendUrl = "http://127.0.0.1:5167";
    [SerializeField, Range(1, 600)] private int timeoutSeconds = 210;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private string questionText = "Oyunumuzun adı nedir ve parti bütçem ne kadar?";
#endif
    private string errorText = "";
    private Vector2 responseScroll;
    private UnityWebRequest activeRequest;
    private GUIStyle wrappedText;

    public bool IsLoading { get; private set; }
    public CommanderResponse LastResponse { get; private set; }
    // Retain heterogeneous MCP arguments/results without interpreting game state.
    public string RawResponseJson { get; private set; } = "";

    [Serializable]
    private class CommanderRequest { public string question; }

    [Serializable]
    public class CommanderResponse
    {
        public string answer;
        public string[] toolsUsed;
        public bool isMock;
        public bool isTestData;
        public Source[] sources;
        public ToolResult[] toolResults;
        public bool isPartial;
        public string synthesisStatus;
        public string[] warnings;
    }

    [Serializable]
    public class Source
    {
        public string document;
        public string chunkId;
        public int startLine;
        public int endLine;
        public double score;
    }

    [Serializable]
    public class ToolResult
    {
        public string name;
        // JsonUtility ignores the varying arguments/result objects. The complete
        // payload stays in RawResponseJson; this UI only needs invocation names.
    }

    [Serializable]
    private class ApiError { public string error; public string message; }

    public void AskQuestion(string question)
    {
        if (IsLoading || !isActiveAndEnabled) return;
        errorText = "";
        LastResponse = null;
        RawResponseJson = "";
        responseScroll = Vector2.zero;

        if (string.IsNullOrWhiteSpace(question) || question.Trim().Length > 2000)
        {
            errorText = "Enter a question containing 1–2000 characters.";
            return;
        }

        if (!Uri.TryCreate(backendUrl, UriKind.Absolute, out var baseUri) ||
            (baseUri.Scheme != "http" && baseUri.Scheme != "https") ||
            baseUri.AbsolutePath != "/" || !string.IsNullOrEmpty(baseUri.Query) ||
            !string.IsNullOrEmpty(baseUri.Fragment) || !string.IsNullOrEmpty(baseUri.UserInfo))
        {
            errorText = "Set Backend URL to a server address such as http://127.0.0.1:5167 (no API path).";
            return;
        }

        IsLoading = true; // Guard before starting the coroutine, including same-frame clicks.
        try
        {
            string json = JsonUtility.ToJson(new CommanderRequest { question = question.Trim() });
            activeRequest = new UnityWebRequest(new Uri(baseUri, "/api/commander/ask"), UnityWebRequest.kHttpVerbPOST);
            activeRequest.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            activeRequest.downloadHandler = new DownloadHandlerBuffer();
            activeRequest.SetRequestHeader("Content-Type", "application/json; charset=utf-8");
            activeRequest.SetRequestHeader("Accept", "application/json");
            activeRequest.timeout = Mathf.Clamp(timeoutSeconds, 1, 600);
            activeRequest.redirectLimit = 0;
            StartCoroutine(ReceiveResponse(activeRequest.SendWebRequest()));
        }
        catch (Exception ex)
        {
            errorText = "Could not start Commander request: " + ex.Message;
            ReleaseRequest();
        }
    }

    private IEnumerator ReceiveResponse(UnityWebRequestAsyncOperation operation)
    {
        try
        {
            yield return operation;
            if (activeRequest == null) yield break;
            if (activeRequest.result != UnityWebRequest.Result.Success)
            {
                errorText = DescribeError(activeRequest);
                yield break;
            }

            try
            {
                string json = activeRequest.downloadHandler.text;
                var response = JsonUtility.FromJson<CommanderResponse>(json);
                if (response == null || string.IsNullOrWhiteSpace(response.answer))
                    throw new FormatException("The response has no answer.");
                response.toolsUsed = response.toolsUsed ?? Array.Empty<string>();
                response.sources = response.sources ?? Array.Empty<Source>();
                response.toolResults = response.toolResults ?? Array.Empty<ToolResult>();
                response.warnings = response.warnings ?? Array.Empty<string>();
                LastResponse = response;
                RawResponseJson = json;
            }
            catch (Exception ex)
            {
                errorText = "Invalid Commander response: " + ex.Message;
            }
        }
        finally { ReleaseRequest(); }
    }

    private static string DescribeError(UnityWebRequest request)
    {
        string detail = request.error ?? "Unknown request error";
        if (request.responseCode == 504 || detail.IndexOf("timeout", StringComparison.OrdinalIgnoreCase) >= 0 ||
            detail.IndexOf("timed out", StringComparison.OrdinalIgnoreCase) >= 0)
            return "Commander request timed out. Check the backend/Ollama and try again.";
        if (request.responseCode == 0)
            return "Cannot reach Commander. Check Backend URL and that the local backend is running. " + detail;
        try
        {
            var error = JsonUtility.FromJson<ApiError>(request.downloadHandler.text);
            if (!string.IsNullOrWhiteSpace(error?.message)) detail = error.message;
            else if (!string.IsNullOrWhiteSpace(error?.error)) detail = error.error;
        }
        catch (Exception) { /* A proxy/HTTP error may return HTML instead of JSON. */ }
        if (detail.Length > 600) detail = detail.Substring(0, 600) + "…";
        return "Commander HTTP " + request.responseCode + ": " + detail;
    }

    private void ReleaseRequest()
    {
        var request = activeRequest;
        activeRequest = null;
        IsLoading = false;
        if (request == null) return;
        if (!request.isDone) request.Abort();
        request.Dispose();
    }

    private void OnDisable()
    {
        if (IsLoading) errorText = "Commander request cancelled because the client was disabled.";
        StopAllCoroutines();
        ReleaseRequest();
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private void OnGUI()
    {
        if (wrappedText == null)
            wrappedText = new GUIStyle(GUI.skin.label) { wordWrap = true, richText = false };

        // Existing Fusion occupies x=20..370; Speech occupies x=20..470.
        // Use a >=1000px-wide Game view to keep all three test panels visible.
        float width = Mathf.Clamp(Screen.width - 510, 280, 520);
        GUILayout.BeginArea(new Rect(490, 20, width, Mathf.Max(350, Screen.height - 40)), GUI.skin.box);
        GUILayout.Label("AI STRATEGIC COMMANDER");
        GUILayout.Label("Backend: " + backendUrl, wrappedText);
        GUILayout.Label("Your question:");
        bool previousEnabled = GUI.enabled;
        GUI.enabled = previousEnabled && !IsLoading;
        questionText = GUILayout.TextArea(questionText, 2000, GUILayout.Height(85));
        if (GUILayout.Button("Ask Commander", GUILayout.Height(35))) AskQuestion(questionText);
        GUI.enabled = previousEnabled;
        GUILayout.Label(IsLoading ? "Asking Commander… Please wait." : " ");

        responseScroll = GUILayout.BeginScrollView(responseScroll);
        if (!string.IsNullOrEmpty(errorText)) GUILayout.Label("ERROR: " + errorText, wrappedText);
        if (LastResponse != null)
        {
            GUILayout.Label("Mock game data: " + (LastResponse.isMock ? "YES" : "NO") +
                " | Technical test data: " + (LastResponse.isTestData ? "YES — NOT GAME RULES" : "NO"), wrappedText);
            GUILayout.Label("Tools used: " + (LastResponse.toolsUsed.Length == 0 ? "None" :
                string.Join(", ", LastResponse.toolsUsed)), wrappedText);
            if (LastResponse.isPartial) GUILayout.Label("PARTIAL RESULT — some information could not be provided.", wrappedText);
            if (LastResponse.warnings.Length > 0)
                GUILayout.Label("Warnings: " + string.Join(", ", LastResponse.warnings), wrappedText);
            GUILayout.Space(8);
            GUILayout.Label(LastResponse.answer, wrappedText);
            foreach (var source in LastResponse.sources)
                if (source != null)
                    GUILayout.Label("Source: " + source.document + "#" + source.chunkId +
                        " (lines " + source.startLine + "–" + source.endLine + ")", wrappedText);
        }
        else if (!IsLoading && string.IsNullOrEmpty(errorText)) GUILayout.Label("No Commander response yet.");
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }
#endif
}
