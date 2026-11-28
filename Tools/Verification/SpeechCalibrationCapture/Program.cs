using System.Text.Json;
using PoliticalAI.Speech;

// Explicit diagnostic tool, never loaded by the game. Uses the actual evaluator
// and saves raw model envelopes to explain a rejected synthetic-corpus response.
if (args.Length != 3) throw new ArgumentException("corpus.json fixture-id output-directory");
Directory.CreateDirectory(args[2]);
using var corpus = JsonDocument.Parse(File.ReadAllText(args[0]));
var fixture = corpus.RootElement.GetProperty("fixtures").EnumerateArray().Single(f => f.GetProperty("id").GetString() == args[1]);
string prior = fixture.TryGetProperty("previousContext", out var p) ? p.GetString()! : "";
string role = fixture.TryGetProperty("role", out var r) ? r.GetString()! : "Speaker";
var request = new SpeechRequest(fixture.GetProperty("text").GetString()!, true, prior,
    new(Guid.NewGuid().ToString("N"), Guid.NewGuid().ToString("N"), 0, prior.Length > 0 ? 2 : 0, 100, 1, role, -1, true));
try
{
    var result = await new SpeechEvaluator(new CaptureFactory(args[2])).EvaluateAsync(request, default);
    File.WriteAllText(Path.Combine(args[2], "result.json"), JsonSerializer.Serialize(result));
    Console.WriteLine("PASS actual evaluator accepted output.");
}
catch (Exception error)
{
    File.WriteAllText(Path.Combine(args[2], "error.txt"), error.ToString());
    Console.WriteLine(error.GetType().Name + ": " + error.Message);
    Environment.ExitCode = 1;
}

sealed class CaptureFactory(string directory) : IHttpClientFactory
{
    public HttpClient CreateClient(string name) => new(new CaptureHandler(directory))
        { BaseAddress = new Uri("http://127.0.0.1:11434"), Timeout = Timeout.InfiniteTimeSpan };
}
sealed class CaptureHandler(string directory) : DelegatingHandler(new HttpClientHandler())
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        File.WriteAllText(Path.Combine(directory, "request.json"), await request.Content!.ReadAsStringAsync(token));
        var response = await base.SendAsync(request, token);
        File.WriteAllText(Path.Combine(directory, "model-envelope.json"), await response.Content.ReadAsStringAsync(token));
        return response;
    }
}
