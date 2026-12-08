using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Fusion;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

// Host-only, read-only sidecar. No changes to authoritative gameplay or voice.
// Credentials come from the Host process environment, never from a client/RPC/model.
[DisallowMultipleComponent]
public sealed partial class LiveMcpBridge : MonoBehaviour
{
    const string Url = "http://127.0.0.1:5166/api/live/";
    static readonly string[] ToolNames = { "get_current_city_public", "get_public_overall_profiles", "get_match_phase", "get_public_recent_events", "search_game_knowledge", "get_tactical_operations_status" };
    MatchController match;
    string key, session;
    Credentials credentials;
    long revision;
    float next;
    bool busy, closed;
    MatchPhase? lastPhase;
    readonly List<PublicEvent> events = new List<PublicEvent>();
    readonly List<UnityWebRequest> requests = new List<UnityWebRequest>();
    [Serializable] sealed class Credentials { public string one, two; }
    [Serializable] sealed class PublicEvent { public long sequence; public string kind = "phase_changed", phase; public int cityIndex, speechIndex; }
    public bool Ready => credentials != null && revision > 0 && !closed;
    public long Revision => revision;
    public string Status { get; private set; } = "disabled";
    void Awake() { match = GetComponent<MatchController>(); key = Environment.GetEnvironmentVariable("PNL_MCP_HOST_KEY"); }
    bool Valid => match != null && match.IsUsable && match.HasStateAuthority && match.Phase != MatchPhase.Cancelled &&
        match.Runner.ActivePlayers.Contains(match.PlayerOne) && match.Runner.ActivePlayers.Contains(match.PlayerTwo);
    void Update()
    {
        match.ExpireLiveRequest();
        TickAssistant();
        if (key == null || key.Length < 64 || !match.IsUsable || !match.HasStateAuthority || busy || Time.unscaledTime < next) return;
        if (!Valid) { if (session != null && !closed) StartCoroutine(Close()); return; }
        if (!match.HasDisplayName(match.PlayerOne) || !match.HasDisplayName(match.PlayerTwo) || closed) return;
        StartCoroutine(Publish());
    }
    IEnumerator Post(string route, object body, string token, Action<bool, string> done)
    {
        using (var request = new UnityWebRequest(Url + route, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(body)));
            request.downloadHandler = new DownloadHandlerBuffer(); request.timeout = 4;
            request.SetRequestHeader("Content-Type", "application/json");
            if (token == null) request.SetRequestHeader("X-PNL-Host-Key", key);
            else request.SetRequestHeader("Authorization", "Bearer " + token);
            requests.Add(request); yield return request.SendWebRequest(); requests.Remove(request);
            done(request.result == UnityWebRequest.Result.Success, request.downloadHandler.text);
        }
    }
    IEnumerator Publish()
    {
        busy = true; next = Time.unscaledTime + 1; bool ok = false;
        if (credentials == null)
        {
            // Rotate on every open attempt; replayed/nonexistent sessions never regain access.
            session = Guid.NewGuid().ToString("N"); revision = 0; events.Clear(); lastPhase = null;
            yield return Post("open", new { sessionId = session, playerOne = match.PlayerOne.PlayerId, playerTwo = match.PlayerTwo.PlayerId }, null,
                (success, text) => { ok = success; if (success) credentials = JsonConvert.DeserializeObject<Credentials>(text); });
            if (!ok || !Valid) { Status = "bridge_unavailable"; busy = false; yield break; }
        }
        long candidate = revision + 1;
        if (lastPhase != match.Phase)
        {
            // Only structured public phase transitions. Never copy status/debug/log text.
            events.Add(new PublicEvent { sequence = candidate, phase = match.Phase.ToString(), cityIndex = match.CurrentCityIndex, speechIndex = match.CurrentSpeechIndex });
            if (events.Count > 16) events.RemoveAt(0); lastPhase = match.Phase;
        }
        yield return Post("publish", Projection(candidate), null, (success, _) => ok = success);
        if (ok) { revision = candidate; Status = "live"; }
        else { credentials = null; Status = "bridge_unavailable"; }
        busy = false;
    }
    object Scores(RallyPublicOverall p) => new { communist = (double)p.Communist, capitalist = (double)p.Capitalist, liberal = (double)p.Liberal, socialist = (double)p.Socialist, democrat = (double)p.Democrat, fascist = (double)p.Fascist };
    object Profile(PlayerRef p, RallyPublicOverall overall) => new { networkId = p.PlayerId, name = match.DisplayNameFor(p), established = (bool)overall.Established, overall = Scores(overall) };
    object Projection(long rev)
    {
        object city = null;
        int index = match.CurrentCityIndex;
        // Election current city is public; never read a locked snapshot or future result.
        if (match.Phase >= MatchPhase.ElectionCounting && match.ElectionCityIndex >= 0) index = match.ElectionCityIndex;
        if (match.CitiesGenerated && index >= 0 && index < MatchCityGenerator.CityCount)
        {
            var c = match.Cities[index];
            city = new { index, name = MatchCityGenerator.CityName(c.CityId), population = c.Voters,
                percentages = new { communist = c.Communism, capitalist = c.Capitalism, liberal = c.Liberalism, socialist = c.Socialism, democrat = c.Democrat, fascist = c.Fascist } };
        }
        var speaker = match.IsRunoff ? match.RunoffSpeaker : match.Phase == MatchPhase.BalconySpeech ? match.ElectionWinner :
            match.Phase == MatchPhase.SpeechPreparation || match.Phase == MatchPhase.RallySpeech || match.Phase == MatchPhase.AwaitingFinalEvaluation ? match.CurrentSpeaker : PlayerRef.None;
        var counter = match.Phase == MatchPhase.SpeechPreparation || match.Phase == MatchPhase.RallySpeech || match.Phase == MatchPhase.AwaitingFinalEvaluation ? match.Counterpropagandist : PlayerRef.None;
        var timer = match.Phase == MatchPhase.RallySpeech ? match.SpeechDeadline : match.PhaseTimer;
        return new { sessionId = session, revision = rev, city,
            players = new[] { Profile(match.PlayerOne, match.FirstOverall), Profile(match.PlayerTwo, match.SecondOverall) },
            phase = new { name = match.Phase.ToString(), speaker = speaker == PlayerRef.None ? 0 : speaker.PlayerId,
                counterpropagandist = counter == PlayerRef.None ? 0 : counter.PlayerId,
                remainingSeconds = Math.Max(0, timer.RemainingTime(match.Runner) ?? 0), speechIndex = match.CurrentSpeechIndex }, events = events.ToArray(), tactical = match.BuildPublicTacticalProjection() };
    }
    public void Query(PlayerRef caller, int request, LiveMatchTool tool, string query)
    {
        if (!Valid || !Ready || busy) { match.DeliverLiveTool(caller, request, "{\"error\":\"live_state_unavailable\"}"); return; }
        StartCoroutine(Call(caller, request, tool, query));
    }
    IEnumerator Call(PlayerRef caller, int request, LiveMatchTool tool, string query)
    {
        busy = true; string activeSession = session, answer = "{\"error\":\"tool_unavailable\"}";
        yield return Post("query", new { tool = ToolNames[(int)tool], query, revision }, caller == match.PlayerOne ? credentials.one : credentials.two,
            (ok, text) => { if (ok) answer = text; });
        if (Valid && activeSession == session) match.DeliverLiveTool(caller, request, answer);
        busy = false;
    }
    IEnumerator Close()
    {
        closed = true; busy = true; credentials = null;
        yield return Post("close", new { sessionId = session }, null, (_, __) => { });
        busy = false; Status = "closed";
    }
    void OnDestroy()
    {
        foreach (var request in requests.ToArray()) { request.Abort(); request.Dispose(); }
        requests.Clear(); credentials = null; key = null;
        // A destroyed runner cannot publish again. Backend TTL bounds abrupt shutdown to 5s.
    }
}
