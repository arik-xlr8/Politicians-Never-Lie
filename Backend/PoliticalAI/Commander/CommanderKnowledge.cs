using System.Text.Json;
using PoliticalAI.Retrieval;

namespace PoliticalAI.Commander;

internal static class CommanderKnowledge
{
    public const string ToolName = "search_game_knowledge";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static KnowledgeSearchResult ValidateResult(JsonElement data)
    {
        if (data.ValueKind != JsonValueKind.Object ||
            !Flag(data, "untrustedData", JsonValueKind.True) ||
            !(Flag(data, "isTestData", JsonValueKind.True) && Flag(data, "gameplayRulesApproved", JsonValueKind.False) ||
              Flag(data, "isTestData", JsonValueKind.False) && Flag(data, "gameplayRulesApproved", JsonValueKind.True) && data.GetProperty("contentLabel").GetString() == KnowledgeIndex.ApprovedLabel) ||
            !Flag(data, "isMock", JsonValueKind.False))
            throw new CommanderException("knowledge_boundary", "Knowledge retrieval requires explicit untrusted evidence and consistent approval metadata.");
        var result = data.Deserialize<KnowledgeSearchResult>(JsonOptions);
        if (result is null || result.Passages is null || result.Passages.Count > KnowledgeIndex.MaxPassages ||
            result.Status is not ("ok" or "insufficient_information" or "invalid_query") ||
            (result.Status == "ok") != (result.Passages.Count > 0) ||
            result.Passages.Any(p => string.IsNullOrWhiteSpace(p.Document) || Path.IsPathRooted(p.Document) ||
                p.Document.Split('/', '\\').Contains("..") || string.IsNullOrWhiteSpace(p.ChunkId) ||
                string.IsNullOrWhiteSpace(p.Text) || p.Text.Length > 1200 || p.StartLine < 1 || p.EndLine < p.StartLine ||
                !double.IsFinite(p.Score) || p.Score <= 0))
            throw new CommanderException("invalid_knowledge_result", "Knowledge retrieval returned invalid passages or source attribution.");
        return result;
    }

    public static CommanderResponse CreateResponse(IReadOnlyList<CommanderToolResult> trace, string answer)
    {
        var searches = trace.Where(t => t.Name == ToolName).Select(t => ValidateResult(t.Result)).ToArray();
        // Some local chat templates emit a literal role header after tool results.
        if (searches.Length > 0 && answer.StartsWith("assistant\n", StringComparison.Ordinal))
            answer = answer["assistant\n".Length..].TrimStart();
        var sources = searches.SelectMany(r => r.Passages).DistinctBy(p => (p.Document, p.ChunkId))
            .Select(p => new KnowledgeCitation(p.Document, p.ChunkId, p.StartLine, p.EndLine, p.Score)).ToArray();
        bool isMock = trace.Any(t => t.Result.TryGetProperty("isMock", out var mock) && mock.ValueKind == JsonValueKind.True);
        const string missing = "Yerel bilgi tabanında bu soruyu yanıtlamak için yeterli bilgi bulunamadı. Eksik bilgi için değer veya kural üretilmedi.";
        if (searches.Length > 0 && sources.Length == 0)
            answer = trace.All(t => t.Name == ToolName) ? missing : answer + "\n\n" + missing;
        if (sources.Length > 0)
            answer += "\n\nKaynaklar: " + string.Join(", ", sources.Select(s => $"[{s.Document}#{s.ChunkId}]"));
        if (searches.Any(s => s.IsTestData)) answer = KnowledgeIndex.TestLabel + "\n" + answer;
        if (isMock) answer = "Örnek (mock) oyun verileri: " + answer;
        return new(answer, trace.Select(t => t.Name).Distinct().ToArray(), isMock, trace)
        {
            IsTestData = searches.Any(s => s.IsTestData),
            Sources = sources
        };
    }

    private static bool Flag(JsonElement data, string name, JsonValueKind kind) =>
        data.TryGetProperty(name, out var flag) && flag.ValueKind == kind;
}
