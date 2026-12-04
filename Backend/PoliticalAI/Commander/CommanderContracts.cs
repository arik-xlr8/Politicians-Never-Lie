using System.Text.Json;
using System.Text.Json.Serialization;

namespace PoliticalAI.Commander;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CommanderRequest(string? Question, long? ExpectedRevision = null, AdvisorFeedback? Feedback = null);

public sealed record CommanderResponse(
    string Answer, IReadOnlyList<string> ToolsUsed, bool IsMock,
    IReadOnlyList<CommanderToolResult> ToolResults)
{
    public long EvidenceRevision { get; init; }
    public string? EvidencePhase { get; init; }
    public bool IsTestData { get; init; }
    public IReadOnlyList<KnowledgeCitation> Sources { get; init; } = [];
    public string SynthesisStatus { get; init; } = "generated";
    public bool IsPartial { get; init; }
    public IReadOnlyList<string> Warnings { get; init; } = [];
}

public sealed record KnowledgeCitation(string Document, string ChunkId, int StartLine, int EndLine, double Score);

public sealed record CommanderToolResult(string Name, JsonElement Arguments, JsonElement Result)
{
    public DateTimeOffset StartedAt { get; init; }
    public double DurationMilliseconds { get; init; }
    public string Status { get; init; } = "validated";
}

public sealed class CommanderException(string code, string message, int statusCode = 502)
    : Exception(message)
{
    public string Code { get; } = code;
    public int StatusCode { get; } = statusCode;
}
