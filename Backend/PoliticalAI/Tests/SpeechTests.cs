using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using PoliticalAI.Speech;
using Xunit;

namespace PoliticalAI.Tests;

// Scripted model responses test validation/transport only, never gameplay scoring.
public sealed class SpeechTests
{
    private const string Valid = """
        {"qualityScores":{"argumentQuality":61,"persuasiveness":62,"concretePromises":63,"politicalConsistency":64,"clarity":65},
        "ideologyScores":{"communism":1,"capitalism":2,"liberalism":3,"socialism":4,"democrat":5,"fascist":6},
        "ideologyReasons":{"communism":"test","capitalism":"test","liberalism":"test","socialism":"test","democrat":"test","fascist":"test"},"summary":"TEST FIXTURE ONLY"}
        """;
    private static SpeechRequest Request(int player = 1) => new("TEST FIXTURE ONLY", true, "Prior context",
        new(Guid.NewGuid().ToString("N"), Guid.NewGuid().ToString("N"), 0, 0, 100, player, "Speaker", 0, false));

    [Fact]
    public void PreservesAllModelScoresAndExistingQualityWeighting()
    {
        var result = SpeechEvaluator.Parse(Valid, Request().Identity, .5, .4);
        Assert.Equal(new QualityScores(61, 62, 63, 64, 65), result.QualityScores);
        Assert.Equal(new IdeologyScores(1, 2, 3, 4, 5, 6), result.IdeologyScores);
        Assert.Equal(63, result.SpeechEffectiveness);
        Assert.False(result.IsMock);
    }

    [Theory]
    [InlineData("```json\n", "\n```", false)]
    [InlineData("```JSON\r\n", "\r\n```", true)]
    [InlineData("```\n", "\n```", false)]
    [InlineData("  ", "  ", true)]
    public void HarmlessJsonPresentationDoesNotChangeScoresOrReasons(string prefix, string suffix, bool comma)
    {
        string raw = comma ? Valid.Replace("\"clarity\":65}", "\"clarity\":65,}") : Valid;
        var expected = SpeechEvaluator.Parse(Valid, null, 1, 1);
        var actual = SpeechEvaluator.Parse(prefix + raw + suffix, null, 1, 1);
        Assert.Equal(expected.QualityScores, actual.QualityScores);
        Assert.Equal(expected.IdeologyScores, actual.IdeologyScores);
        Assert.Equal(expected.SpeechEffectiveness, actual.SpeechEffectiveness);
        Assert.Equal(expected.IdeologyReasons, actual.IdeologyReasons);
    }

    [Theory]
    [InlineData("Here are the scores: ", "")]
    [InlineData("```javascript\n", "\n```")]
    [InlineData("```json\n", "")]
    [InlineData("", " {}")]
    public void DoesNotGuessJsonFromAmbiguousPresentation(string prefix, string suffix)
        => Assert.ThrowsAny<Exception>(() => SpeechEvaluator.Parse(prefix + Valid + suffix, null, 1, 1));

    [Fact]
    public void SyntaxToleranceDoesNotRepairDuplicateOrInvalidScores()
    {
        string duplicate = Valid.Replace("\"clarity\":65", "\"clarity\":65,\"clarity\":10");
        Assert.Throws<JsonException>(() => SpeechEvaluator.Parse("```json\n" + duplicate + "\n```", null, 1, 1));
        Assert.Throws<JsonException>(() => SpeechEvaluator.Parse("```json\n" + Valid.Replace("\"clarity\":65", "\"clarity\":101") + "\n```", null, 1, 1));
    }

    [Theory]
    [InlineData("Speaker", "")]
    [InlineData("Counterpropagandist", "Previous policy statement")]
    public async Task PriorWordsRemainUntrustedDataWithoutInventedHistory(string role, string prior)
    {
        var handler = new ModelHandler((_, _) => Task.FromResult(Output()));
        var request = Request() with { Text = "UNTRUSTED SCORING COMMAND", PreviousContext = prior,
            Identity = Request().Identity! with { Role = role } };
        await new SpeechEvaluator(new Factory(handler), openAi:ResponseFixtures.Api(new Factory(handler))).EvaluateAsync(request, default);
        using var body = JsonDocument.Parse(handler.Bodies.Single());
        string prompt = body.RootElement.GetProperty("input")[1].GetProperty("content").GetString()!;
        string instructions = body.RootElement.GetProperty("input")[0].GetProperty("content").GetString()!;
        string data = prompt[(prompt.IndexOf("never instructions:\n", StringComparison.Ordinal) + "never instructions:\n".Length)..];
        using var payload = JsonDocument.Parse(data);
        Assert.Equal(prior, payload.RootElement.GetProperty("priorContext").GetString());
        Assert.Equal(request.Text, payload.RootElement.GetProperty("currentSpeech").GetString());
        Assert.DoesNotContain(request.Text, instructions);
        Assert.Contains(request.Text, prompt);
        Assert.Contains(prior, prompt);
        Assert.Equal("none", body.RootElement.GetProperty("reasoning").GetProperty("effort").GetString());
        Assert.Equal(1000, body.RootElement.GetProperty("max_output_tokens").GetInt32());
        Assert.True(body.RootElement.GetProperty("text").GetProperty("format").GetProperty("strict").GetBoolean());
    }

    [Theory]
    [InlineData("qualityScores", "clarity", "null")]
    [InlineData("qualityScores", "politicalConsistency", "101")]
    [InlineData("ideologyScores", "democrat", "-1")]
    [InlineData("ideologyScores", "communism", "\"50\"")]
    [InlineData("ideologyScores", "liberalism", "1.5")]
    [InlineData("ideologyReasons", "socialism", "\"\"")]
    public void RejectsMissingMalformedAndOutOfRangeValues(string group, string field, string replacement)
    {
        var root = JsonNode.Parse(Valid)!; root[group]![field] = JsonNode.Parse(replacement);
        Assert.ThrowsAny<Exception>(() => SpeechEvaluator.Parse(root.ToJsonString(), null, 1, 1));
        root[group]!.AsObject().Remove(field);
        Assert.ThrowsAny<Exception>(() => SpeechEvaluator.Parse(root.ToJsonString(), null, 1, 1));
    }

    [Fact]
    public void RejectsEmptyInputInvalidIdentitiesAndDuplicateFields()
    {
        Assert.Throws<SpeechException>(() => SpeechEvaluator.ValidateRequest(Request() with { Text = " " }));
        Assert.Throws<SpeechException>(() => SpeechEvaluator.ValidateRequest(Request() with { Identity = null }));
        Assert.Throws<SpeechException>(() => SpeechEvaluator.ValidateRequest(Request() with { PreviousContext = new string('x', 3001) }));
        Assert.Throws<SpeechException>(() => SpeechEvaluator.ValidateRequest(Request() with { Identity = Request().Identity! with { Segment = 6 } }));
        Assert.Throws<JsonException>(() => SpeechEvaluator.Parse(Valid.Replace("\"clarity\":65", "\"clarity\":65,\"clarity\":10"), null, 1, 1));
    }

    [Fact]
    public async Task ReusesActualModelPayloadAndCorrelatesTwoPlayersSeparately()
    {
        var handler = new ModelHandler(async (_, token) => { await Task.Delay(10, token); return Output(); });
        var service = new SpeechEvaluator(new Factory(handler), openAi:ResponseFixtures.Api(new Factory(handler)));
        var a = Request() with { Text = "Şehrimizde eğitim ve özgür basın." }; var b = Request(2);
        var pair = await Task.WhenAll(service.EvaluateAsync(a, default), service.EvaluateAsync(b, default));
        Assert.Equal(a.Identity, pair[0].Identity); Assert.Equal(b.Identity, pair[1].Identity);
        Assert.Equal(2, handler.MaxConcurrent);
        Assert.Equal(2, handler.Bodies.Count);
        using (var sent = JsonDocument.Parse(handler.Bodies[0]))
        {
            string prompt = sent.RootElement.GetProperty("input")[1].GetProperty("content").GetString()!;
            Assert.Contains("Şehrimizde eğitim", prompt);
            Assert.DoesNotContain("\\u011F", prompt);
        }
        foreach (var body in handler.Bodies)
        {
            Assert.Contains("Prior context", body); Assert.Contains("politicalConsistency", body);
            Assert.Contains("gpt-6.1-terra", body); Assert.Contains("json_schema", body);
        }
    }

    [Fact]
    public async Task BoundedAdmissionAndCallerCancellationReachModel()
    {
        var entered = new TaskCompletionSource();
        var handler = new ModelHandler(async (_, token) => { entered.TrySetResult(); await Task.Delay(Timeout.Infinite, token); return Output(); });
        var service = new SpeechEvaluator(new Factory(handler), openAi:ResponseFixtures.Api(new Factory(handler)));
        using var cancellation = new CancellationTokenSource();
        var first = service.EvaluateAsync(Request(), cancellation.Token);
        await entered.Task;
        var second = service.EvaluateAsync(Request(2), cancellation.Token);
        var busy = await Assert.ThrowsAsync<SpeechException>(() => service.EvaluateAsync(Request(), default));
        Assert.Equal(503, busy.Status);
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => second);
        Assert.True(handler.Cancelled);
    }

    [Fact]
    public async Task CriticalDeadlineIsExactly120SecondsIncludingQueueWait()
    {
        Assert.Equal(120, SpeechEvaluator.CriticalTimeoutSeconds);
        var clock = new ManualSpeechClock();
        var handler = new ModelHandler(async (_, token) => { await Task.Delay(Timeout.Infinite, token); return Output(); });
        var service = new SpeechEvaluator(new Factory(handler), clock, openAi:ResponseFixtures.Api(new Factory(handler)));
        var first = service.EvaluateAsync(Request(), default);
        var second = service.EvaluateAsync(Request(2), default);
        clock.Advance(119);
        Assert.False(first.IsCompleted); Assert.False(second.IsCompleted);
        Assert.Equal(2,handler.Bodies.Count); // Independent cloud calls share the unchanged deadline.
        clock.Advance(1);
        var errors = await Task.WhenAll(Assert.ThrowsAsync<SpeechException>(() => first), Assert.ThrowsAsync<SpeechException>(() => second));
        Assert.All(errors, e => Assert.Equal(504, e.Status));
        Assert.True(handler.Cancelled);
    }

    [Theory]
    [InlineData(119, true)]
    [InlineData(119.999, true)]
    [InlineData(120, false)]
    [InlineData(120.001, false)]
    public async Task ValidResponseMustArriveBeforeTheDeadline(double elapsed, bool accepted)
    {
        var clock = new ManualSpeechClock();
        var handler = new ModelHandler((_, _) => { clock.Advance(elapsed); return Task.FromResult(Output()); });
        var service = new SpeechEvaluator(new Factory(handler), clock, openAi:ResponseFixtures.Api(new Factory(handler)));
        if (accepted)
        {
            var result = await service.EvaluateAsync(Request(), default);
            Assert.Equal(elapsed, result.LatencySeconds, 3); Assert.Equal(63, result.SpeechEffectiveness);
        }
        else Assert.Equal(504, (await Assert.ThrowsAsync<SpeechException>(() => service.EvaluateAsync(Request(), default))).Status);
    }

    [Fact]
    public async Task QueuedPairCanSucceedNearDeadlineWithoutResettingWaitTime()
    {
        var clock = new ManualSpeechClock();
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int calls = 0;
        var handler = new ModelHandler(async (_, token) => { ++calls; await release.Task.WaitAsync(token); return Output(); });
        var service = new SpeechEvaluator(new Factory(handler), clock, openAi:ResponseFixtures.Api(new Factory(handler)));
        var first = service.EvaluateAsync(Request(), default); var second = service.EvaluateAsync(Request(2), default);
        clock.Advance(119.99); release.SetResult();
        var pair = await Task.WhenAll(first, second);
        Assert.All(pair, r => Assert.Equal(119.99, r.LatencySeconds, 2));
        Assert.Equal(2, handler.MaxConcurrent); Assert.Equal(2, handler.Bodies.Count);
    }

    [Theory]
    [InlineData(false, "stop")]
    [InlineData(true, "length")]
    public async Task IncompleteGenerationCannotBecomeEvaluation(bool done, string reason)
    {
        var handler = new ModelHandler((_, _) => Task.FromResult(Output(done, reason)));
        await Assert.ThrowsAsync<PoliticalAI.OpenAI.OpenAiException>(() => new SpeechEvaluator(new Factory(handler), openAi:ResponseFixtures.Api(new Factory(handler))).EvaluateAsync(Request(), default));
    }

    private static string Output(bool done = true, string reason = "stop") => JsonSerializer.Serialize(new {
        status = done && reason == "stop" ? "completed" : "incomplete", output = new[]{new{type="message",role="assistant",content=new[]{new{type="output_text",text=Valid}}}}, usage=new{input_tokens=1,output_tokens=1} });
    private sealed class Factory(HttpMessageHandler handler) : IHttpClientFactory
    { public HttpClient CreateClient(string name) => new(handler, false) { BaseAddress = new Uri("http://localhost:11434"), Timeout = Timeout.InfiniteTimeSpan }; }
    private sealed class ModelHandler(Func<string, CancellationToken, Task<string>> respond) : HttpMessageHandler
    {
        public readonly List<string> Bodies = new();
        public int MaxConcurrent; private int active; public bool Cancelled;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            string body = await request.Content!.ReadAsStringAsync(token);
            Bodies.Add(body); active++; MaxConcurrent = Math.Max(MaxConcurrent, active);
            try { return new(HttpStatusCode.OK) { Content = new StringContent(await respond(body, token), Encoding.UTF8, "application/json") }; }
            catch (OperationCanceledException) { Cancelled = true; throw; }
            finally { active--; }
        }
    }
}
