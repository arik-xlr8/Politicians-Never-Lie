using System.Text.Json;
using PoliticalAI.Commander;
using PoliticalAI.Retrieval;
using Xunit;

namespace PoliticalAI.Tests;

public sealed class CommanderSynthesisTests
{
    private static CommanderToolResult Budget(int amount = 17342) => new("get_player_budget",
        JsonSerializer.SerializeToElement(new { }), JsonSerializer.SerializeToElement(new { budget = amount, currency = "PartyCredits", isMock = true }));

    [Theory]
    [InlineData("Politicians Never Lie oyunu ", 30)]
    [InlineData("oyun ", 50)]
    [InlineData("Projemiz için tüm bilgileri veriyorum. ", 5)]
    public void DetectsLoops(string phrase, int count) => Assert.True(CommanderSynthesis.HasRepetition(string.Concat(Enumerable.Repeat(phrase, count))));

    [Fact]
    public void OrdinaryProfileIsNotRepetition() => Assert.False(CommanderSynthesis.HasRepetition("communism: 45; capitalism: 20; liberalism: 35; socialism: 70; democrat: 85; fascist: 5"));

    [Fact]
    public void ValuesAreVerifiedDynamicallyRatherThanFixedAnswers()
    {
        var trace = new[] { Budget() };
        Assert.Null(CommanderSynthesis.Check("17342 PartyCredits.", "stop", trace));
        Assert.Equal("missing_budget_fact", CommanderSynthesis.Check("12500 PartyCredits.", "stop", trace));
        Assert.Contains("17342 PartyCredits", CommanderSynthesis.Fallback(trace, "test").Answer);
        Assert.DoesNotContain("12500", CommanderSynthesis.Fallback(trace, "test").Answer);
    }

    [Fact]
    public void MissingBudgetAndInventedNumericClaimsAreRejected()
    {
        Assert.Equal("missing_budget_fact", CommanderSynthesis.Check("Proje adı Politicians Never Lie.", "stop", [Budget()]));
        Assert.Equal("unsupported_number", CommanderSynthesis.Check("17342 PartyCredits; yarın 20000 olacak.", "stop", [Budget()]));
        Assert.Equal("unsupported_budget", CommanderSynthesis.Check("100 PartyCredits.", "stop", []));
    }

    [Fact]
    public void TruncationEmptyAndLongAnswersAreRejected()
    {
        Assert.Equal("generation_truncated", CommanderSynthesis.Check("17342 PartyCredits.", "length", [Budget()]));
        Assert.Equal("empty_answer", CommanderSynthesis.Check("", "stop", [Budget()]));
        Assert.Equal("answer_too_long", CommanderSynthesis.Check(new string('a', 2401), "stop", []));
    }

    [Fact]
    public void ThousandsFormattingOnlyNormalizesReturnedValues()
    {
        Assert.Equal("17342 PartyCredits", CommanderSynthesis.NormalizeVerifiedNumbers("17.342 PartyCredits", [Budget()]));
        Assert.Equal("17342 PartyCredits", CommanderSynthesis.NormalizeVerifiedNumbers("17,342 PartyCredits", [Budget()]));
        Assert.Equal("12.500 PartyCredits", CommanderSynthesis.NormalizeVerifiedNumbers("12.500 PartyCredits", [Budget()]));
    }

    [Fact]
    public void TurkishProfileLabelsKeepTheirReturnedValues()
    {
        var profile = new CommanderToolResult("get_player_overall", Budget().Arguments, JsonSerializer.SerializeToElement(new
            { communism = 43, capitalism = 21, liberalism = 37, socialism = 72, democrat = 86, fascist = 6, isMock = true }));
        const string answer = "Komünizm: 43; Kapitalizm: 21; Liberalizm: 37; Sosyalizm: 72; Demokrat: 86; Faşist: 6";
        Assert.Null(CommanderSynthesis.Check(answer, "stop", [profile]));
        Assert.Equal("missing_overall_facts", CommanderSynthesis.Check(answer.Replace("Demokrat: 86", "Demokrat: 85"), "stop", [profile]));
        Assert.Equal("contradictory_missing_fact", CommanderSynthesis.Check(answer + ". Eksik bilgi: liberalism alanı eksik.", "stop", [profile]));
    }

    [Fact]
    public void LongMetadataIsRemovedAndRepeatedPassagesAppearOnlyOnce()
    {
        var knowledge = Knowledge(new string('a', 1100), "1");
        var budget = new CommanderToolResult("get_player_budget", Budget().Arguments,
            JsonSerializer.SerializeToElement(new { budget = 17342, currency = "PartyCredits", isMock = true, debug = new string('z', 50000) }));
        var messages = CommanderSynthesis.Messages("Question", [knowledge, knowledge, budget], out bool truncated);
        Assert.False(truncated);
        string joined = string.Join("\n", messages.Select(m => m.ToJsonString()));
        Assert.True(joined.Length < 6000);
        Assert.DoesNotContain("zzzzz", joined);
        Assert.Equal(1, joined.Split(new string('a', 1100)).Length - 1);
        Assert.Contains("17342", joined);
        Assert.Contains("get_player_budget", messages.Single(m => m["role"]!.GetValue<string>() == "tool" && m["tool_name"]!.GetValue<string>() == "get_player_budget")["content"]!.GetValue<string>());
        Assert.DoesNotContain("retrievalScore", joined);
        Assert.Equal(1, messages.Count(m => m["role"]!.GetValue<string>() == "system"));
    }

    [Fact]
    public void OversizedEvidenceIsExplicitlyPartialRatherThanSilentlyLost()
    {
        var traces = Enumerable.Range(0, 5).Select(i => Knowledge(new string('a', 1100), i.ToString(), 3)).ToArray();
        CommanderSynthesis.Messages("Question", traces, out bool truncated);
        Assert.True(truncated);
        var response = CommanderSynthesis.Fallback(traces, "evidence_context_limit");
        Assert.True(response.IsPartial);
        Assert.Equal(5, response.ToolResults.Count);
        Assert.Equal(15, response.Sources.Count);
    }

    [Fact]
    public void UnknownSourcesAreRejectedAndMissingKnowledgeIsDetected()
    {
        var trace = new[] { Knowledge("The project name is Politicians Never Lie.", "1") };
        Assert.Equal("unknown_citation", CommanderSynthesis.Check("Politicians Never Lie. [K999]", "stop", trace));
        Assert.Equal("missing_knowledge_facts", CommanderSynthesis.Check("Bilgi mevcut.", "stop", trace));
        Assert.Contains("[TestData/test.txt#1-0]", CommanderSynthesis.ExpandCitations("Politicians Never Lie [K1]", trace));
    }

    private static CommanderToolResult Knowledge(string text, string id, int count = 1) => new("search_game_knowledge",
        JsonSerializer.SerializeToElement(new { query = "test" }), JsonSerializer.SerializeToElement(
            new KnowledgeSearchResult("test", "ok", "Found", Enumerable.Range(0, count)
                .Select(i => new KnowledgePassage("TestData/test.txt", id + "-" + i, 1, 10, text, 1)).ToArray()), new JsonSerializerOptions(JsonSerializerDefaults.Web)));
}
