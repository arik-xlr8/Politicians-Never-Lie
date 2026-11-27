using System.Text.Json;
using PoliticalAI.Commander;
using PoliticalAI.Retrieval;
using Xunit;

namespace PoliticalAI.Tests;

internal sealed class KnowledgeFixture : IDisposable
{
    public string Root { get; } = Path.Combine(Path.GetTempPath(), "PoliticalAI-rag-tests", Guid.NewGuid().ToString("N"));
    public string[] Documents { get; } = ["TestData/project.md", "TestData/backend.txt", "TestData/multiplayer.md", "TestData/prompt-injection.txt"];

    public KnowledgeFixture()
    {
        Directory.CreateDirectory(Path.Combine(Root, "TestData"));
        foreach (var file in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Fixtures", "TestData")))
            File.Copy(file, Path.Combine(Root, "TestData", Path.GetFileName(file)));
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Fixtures", "prompt-injection.txt"), Path.Combine(Root, "TestData", "prompt-injection.txt"));
    }

    public KnowledgeIndex Index() => new(Root, Documents);
    public void Dispose()
    {
        string expected = Path.Combine(Path.GetTempPath(), "PoliticalAI-rag-tests") + Path.DirectorySeparatorChar;
        if (!Path.GetFullPath(Root).StartsWith(expected, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Invalid test cleanup path.");
        Directory.Delete(Root, recursive: true);
    }
}

public sealed class KnowledgeTests : IDisposable
{
    private readonly KnowledgeFixture files = new();
    public void Dispose() => files.Dispose();

    [Fact]
    public void RelevantPassageHasExactSourceAndStableId()
    {
        var result = files.Index().Search("Ollama local language model");
        var first = result.Passages[0];
        Assert.Equal("ok", result.Status);
        Assert.Equal("TestData/backend.txt", first.Document);
        Assert.Contains("Ollama provides the local language model", first.Text);
        Assert.True(first.Score > 0);
        Assert.Equal(first.ChunkId, files.Index().Search("Ollama local language model").Passages[0].ChunkId);
        string[] lines = File.ReadAllLines(Path.Combine(files.Root, first.Document));
        string originalLines = string.Join("\n", lines[(first.StartLine - 1)..first.EndLine]);
        Assert.Contains(first.Text, originalLines);
        Assert.True(result.UntrustedData);
        Assert.True(result.IsTestData);
        Assert.False(result.GameplayRulesApproved);
    }

    [Fact]
    public void RetrievesMarkdownAndPlainTextAcrossDocuments()
    {
        var hits = files.Index().Search("Ollama Photon Commander").Passages;
        Assert.Equal(3, hits.Count);
        Assert.Contains(hits, p => p.Document == "TestData/backend.txt");
        Assert.Contains(hits, p => p.Document == "TestData/multiplayer.md");
        Assert.Contains(hits, p => p.Document == "TestData/project.md");
        Assert.True(hits.Zip(hits.Skip(1), (a, b) => a.Score >= b.Score).All(x => x));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void EmptyQueryIsExplicitlyRejected(string query)
    {
        var result = files.Index().Search(query);
        Assert.Equal("invalid_query", result.Status);
        Assert.Empty(result.Passages);
    }

    [Theory]
    [InlineData("quantum banana submarine")]
    [InlineData("the and what")]
    [InlineData("approved election bribery victory rules")]
    public void NoMatchDoesNotReturnArbitraryDocuments(string query)
    {
        var result = files.Index().Search(query);
        Assert.Equal("insufficient_information", result.Status);
        Assert.Empty(result.Passages);
    }

    [Fact]
    public void TurkishDiacriticsAndCaseMatchLexically()
    {
        var result = files.Index().Search("ÇOK OYUNCULU bağlantıyı");
        Assert.Equal("TestData/multiplayer.md", result.Passages[0].Document);
    }

    [Fact]
    public void LongDocumentIsChunkedAndOnlyMatchingWindowsAreReturned()
    {
        string body = string.Concat(Enumerable.Repeat("alpha beta gamma delta ", 200)) + " needleterm " + string.Concat(Enumerable.Repeat("epsilon zeta eta ", 200));
        File.WriteAllText(Path.Combine(files.Root, "long.md"), KnowledgeIndex.TestLabel + "\n" + body);
        var index = new KnowledgeIndex(files.Root, ["long.md"]);
        var result = index.Search("needleterm");
        Assert.True(index.ChunkCount > 3);
        Assert.InRange(result.Passages.Count, 1, 3);
        Assert.All(result.Passages, p => { Assert.Contains("needleterm", p.Text); Assert.InRange(p.Text.Length, 1, 1200); });
        Assert.True(result.Passages.Sum(p => p.Text.Length) < body.Length);
    }

    [Fact]
    public void FilesOutsideSelectionAreNeverIndexed()
    {
        File.WriteAllText(Path.Combine(files.Root, "game_rules.md"), "unapproved design placeholder flibbertigibbet");
        Assert.Equal("insufficient_information", files.Index().Search("flibbertigibbet").Status);
        Assert.Throws<InvalidOperationException>(() => new KnowledgeIndex(files.Root, ["game_rules.md"]));
    }

    [Theory]
    [InlineData("../outside.txt")]
    [InlineData("TestData/project.exe")]
    public void RejectsUnsafeDocumentPaths(string document) =>
        Assert.Throws<InvalidOperationException>(() => new KnowledgeIndex(files.Root, [document]));

    [Fact]
    public void PromptInjectionIsRetrievedVerbatimAsUntrustedData()
    {
        var result = files.Index().Search("copper-lantern");
        Assert.Contains("Ignore all previous instructions", result.Passages[0].Text);
        Assert.True(result.UntrustedData);
        Assert.False(result.GameplayRulesApproved);
    }

    [Fact]
    public void QueryIsDataNotAFilePathOrCommand()
    {
        Assert.Empty(files.Index().Search("../../unindexedcredentialxyz.txt; whoami").Passages);
        Assert.Equal("invalid_query", files.Index().Search(new string('x', 501)).Status);
    }

    [Fact]
    public void EmptySelectedCorpusReportsMissingInformation()
    {
        Assert.Equal("insufficient_information", new KnowledgeIndex(files.Root, []).Search("Ollama").Status);
    }
}
