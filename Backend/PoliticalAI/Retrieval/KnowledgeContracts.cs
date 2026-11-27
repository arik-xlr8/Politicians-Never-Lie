namespace PoliticalAI.Retrieval;

public sealed record KnowledgePassage(
    string Document, string ChunkId, int StartLine, int EndLine, string Text, double Score);

public sealed record KnowledgeSearchResult(string Query, string Status, string Message, IReadOnlyList<KnowledgePassage> Passages)
{
    public string Method => "BM25";
    public bool UntrustedData => true;
    public bool IsTestData => true;
    public bool IsMock => false; // Real retrieval over technical test documents, not simulated retrieval.
    public bool GameplayRulesApproved => false;
    public string ContentLabel => KnowledgeIndex.TestLabel;
}
