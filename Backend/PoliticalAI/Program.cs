
using System.Net.Http.Json;
using System.Text.Json;
using ModelContextProtocol.Server;
using PoliticalAI.Mcp;
using PoliticalAI.Commander;
using PoliticalAI.Retrieval;
using PoliticalAI.Speech;
using PoliticalAI.Live;

var builder = WebApplication.CreateBuilder(args);
builder.AddLocalCommander();
builder.AddLocalKnowledge();
builder.Services.AddSingleton<SpeechEvaluator>();

builder.Services.AddHttpClient("Ollama", client =>
{
    client.BaseAddress = new Uri("http://localhost:11434");
    client.Timeout = TimeSpan.FromSeconds(120);
});

builder.AddLiveMcp();

var app = builder.Build();
app.MapLiveMcp();
app.MapLocalCommander();

app.MapGet("/", () => new
{
    game = "Politicians Never Lie",
    service = "PoliticalAI",
    status = "online",
    version = "0.4.0",
    model = "llama3.1:8b"
});

app.MapSpeechEvaluation();


app.Run();
