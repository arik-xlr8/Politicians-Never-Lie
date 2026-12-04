
using System.Net.Http.Json;
using System.Text.Json;
using ModelContextProtocol.Server;
using PoliticalAI.Mcp;
using PoliticalAI.Commander;
using PoliticalAI.Retrieval;
using PoliticalAI.Speech;
using PoliticalAI.Live;

var builder = WebApplication.CreateBuilder(args);
PoliticalAI.OpenAI.OpenAiResponses.Register(builder);
builder.AddLocalCommander();
builder.AddLocalKnowledge();
builder.Services.AddSingleton<SpeechEvaluator>();

builder.AddLiveMcp();

builder.Services.AddHostedService<ServiceLifetime>();
var app = builder.Build();
app.MapLiveMcp();
app.MapLocalCommander();

app.MapGet("/", () => new
{
    game = "Politicians Never Lie",
    service = "PoliticalAI",
    status = "online",
    version = "0.4.0",
    provider = "openai"
});

app.MapSpeechEvaluation();


app.Run();
