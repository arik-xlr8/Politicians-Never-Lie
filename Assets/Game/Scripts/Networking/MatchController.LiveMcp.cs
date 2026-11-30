using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Fusion;

public enum LiveMatchTool : byte { CurrentCity, OverallProfiles, MatchPhase, RecentEvents, Knowledge }

public sealed partial class MatchController
{
    public event Action<int, string> LiveToolCompleted;
    int liveRequest, livePending, livePart, liveParts;
    float liveRequestedAt;
    readonly Dictionary<PlayerRef, int> liveSeen = new Dictionary<PlayerRef, int>();
    readonly Dictionary<PlayerRef, float> liveRate = new Dictionary<PlayerRef, float>();

    // No UI/LLM invocation is added in M1. This read-only API is identical on both peers.
    public int RequestLiveTool(LiveMatchTool tool, string query = "")
    {
        if (!IsUsable || Phase == MatchPhase.Cancelled || livePending != 0 || (byte)tool > 4 ||
            query == null || Encoding.UTF8.GetByteCount(query) > 300 || (tool != LiveMatchTool.Knowledge && query.Length != 0)) return 0;
        livePending = ++liveRequest; livePart = liveParts = 0; liveRequestedAt = UnityEngine.Time.unscaledTime;
        RPC_RequestLiveTool(TranscriptSession.ToString(), livePending, (byte)tool, Encoding.UTF8.GetBytes(query));
        return livePending;
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    private void RPC_RequestLiveTool(string session, int request, byte tool, byte[] queryBytes, RpcInfo info = default)
    {
        if (!IsUsable || !HasStateAuthority || session != TranscriptSession.ToString() || Phase == MatchPhase.Cancelled ||
            (info.Source != PlayerOne && info.Source != PlayerTwo) || !Runner.ActivePlayers.Contains(info.Source) ||
            request <= 0 || (liveSeen.TryGetValue(info.Source, out int last) && request <= last)) return;
        liveSeen[info.Source] = request;
        if (tool > 4 || queryBytes == null || queryBytes.Length > 300 || (tool != 4 && queryBytes.Length != 0) ||
            (liveRate.TryGetValue(info.Source, out float at) && UnityEngine.Time.unscaledTime < at))
        { DeliverLiveTool(info.Source, request, "{\"error\":\"invalid_or_rate_limited\"}"); return; }
        liveRate[info.Source] = UnityEngine.Time.unscaledTime + 1;
        string query;
        try { query = new UTF8Encoding(false, true).GetString(queryBytes); }
        catch (DecoderFallbackException) { DeliverLiveTool(info.Source, request, "{\"error\":\"invalid_encoding\"}"); return; }
        GetComponent<LiveMcpBridge>().Query(info.Source, request, (LiveMatchTool)tool, query);
    }

    internal void DeliverLiveTool(PlayerRef target, int request, string json)
    {
        if (!IsUsable || !HasStateAuthority || Phase == MatchPhase.Cancelled || !Runner.ActivePlayers.Contains(target)) return;
        byte[] data = Encoding.UTF8.GetBytes(json);
        if (data.Length > 12000) data = Encoding.UTF8.GetBytes("{\"error\":\"result_limit\"}");
        int count = (data.Length + 299) / 300;
        for (int i = 0; i < count; i++) RPC_LiveToolResult(target, TranscriptSession.ToString(), request, i, count, data.Skip(i * 300).Take(300).ToArray());
    }

    readonly List<byte> liveBytes = new List<byte>();
    internal void ExpireLiveRequest()
    {
        if (livePending == 0 || UnityEngine.Time.unscaledTime - liveRequestedAt < 10) return;
        int expired = livePending; livePending = 0; liveBytes.Clear();
        LiveToolCompleted?.Invoke(expired, "{\"error\":\"gateway_deadline\"}");
    }
    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_LiveToolResult([RpcTarget] PlayerRef target, string session, int request, int part, int parts, byte[] data)
    {
        if (target != Runner.LocalPlayer || session != TranscriptSession.ToString() || request != livePending ||
            part != livePart || parts < 1 || parts > 40 || data == null || data.Length > 300 ||
            (part != 0 && (parts != liveParts || liveBytes.Count + data.Length > 12000))) return;
        if (part == 0) { liveBytes.Clear(); liveParts = parts; }
        liveBytes.AddRange(data); livePart++;
        if (livePart != parts) return;
        string json = Encoding.UTF8.GetString(liveBytes.ToArray());
        livePending = 0; liveBytes.Clear(); LiveToolCompleted?.Invoke(request, json);
    }
}
