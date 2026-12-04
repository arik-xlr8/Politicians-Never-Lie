> **Phase 1.5 current runtime:** OpenAI Responses replaces all local LLM inference. See `Backend/PoliticalAI/OpenAI/README.md` and `PHASE_1_5_OPENAI_API_MIGRATION_VERIFICATION.md`. Earlier provider/setup descriptions below are historical; do not start Ollama for this version.

# Strategic Commander — MCP and local technical retrieval

`POST /api/commander/ask` discovers tools from this application's `/mcp` endpoint
using the official C# MCP SDK. It sends the discovered descriptions and JSON
schemas to Ollama's `/api/chat`, validates the model's selections, invokes the
tools over MCP HTTP, and sends their actual results back to Ollama for a Turkish
answer. It supports multiple calls in a batch and subsequent tool-selection turns.
The current build also supports local BM25 retrieval through the real MCP tool
`search_game_knowledge`. See [retrieval documentation](../Retrieval/README.md).
Only labeled technical test documents are indexed; no gameplay rules are approved.
The synthesis reliability changes and current test results are documented in
[the implementation report](../Verification/COMMANDER_SYNTHESIS_REPORT.md).
Current verification: 64 automated tests pass; 22/24 live checks pass. Two English
planning cases still fail (omitted sources and prose-only calls); see the report.

## Run locally

From `Backend/PoliticalAI`, with .NET 9 and Ollama installed:

```powershell
# Only if Ollama is not already running:
$env:OLLAMA_HOST = '127.0.0.1:11434'
ollama serve
```

In another terminal, ensure `llama3.1:8b` is installed (`ollama list`; use
`ollama pull llama3.1:8b` if missing), then run:

```powershell
dotnet run --launch-profile http
```

Stop an older backend instance first if it already occupies port 5166. For an
independent verification instance while the old Debug executable is running:

```powershell
dotnet build --no-restore -c Release
$env:Commander__LocalServerUrl = 'http://127.0.0.1:5167'
dotnet bin/Release/net9.0/PoliticalAI.dll
```

The configured loopback URL overrides launch-profile/ASPNETCORE_URLS bindings.
The Commander derives its MCP URL from that same configured address; request
headers and model output cannot change it. Restore port 5166 by removing the
environment override or starting a fresh terminal.

```powershell
$body = @{ question = 'What is my current budget and political Overall?' } | ConvertTo-Json
Invoke-RestMethod 'http://127.0.0.1:5166/api/commander/ask' `
  -Method Post -ContentType 'application/json' -Body $body
```

Change the request port to 5167 when using the independent verification instance.
For Turkish request bodies in Windows PowerShell, pass
`([Text.Encoding]::UTF8.GetBytes($body))` as `-Body`.

## Contract and limits

Request: `{ "question": "..." }` with 1–2000 characters. Unknown request fields
are rejected. The response contains:

- `answer`: Turkish answer, prefixed with an explicit mock label when mock game tools ran.
- `toolsUsed`: distinct names of tools actually invoked successfully.
- `isMock`: true when mock game data was used; false for retrieval-only or no-tool answers.
- `toolResults`: each successful invocation's name, validated arguments, and
  actual JSON MCP result. This is a local verification trace, not model output.
- `isTestData`: whether technical test documents were searched.
- `sources`: source filenames, chunk IDs, line ranges and scores from actual retrieval results.
- `synthesisStatus`: `generated`, `generated_after_retry`, or `structured_fallback`.
- `isPartial`: true for a structured fallback; inspect `toolResults` for full evidence.
- `warnings`: application reason codes for rejected output, retries, or partial results.

Only `get_player_budget`, `get_player_overall`, `get_city_intelligence`, and `search_game_knowledge` are
allowlisted. Discovery alone does not grant access to new tools. Argument
validation checks the discovered schema against the supported Phase 1 contract,
rejects unknown fields and player selectors, and bounds the city-name format and
length. The city name must also occur in the question. New or more complex
schemas require an explicit policy update; unsupported constraints fail closed.

Every request gets its own MCP client and conversation. No player identity,
credentials, or session tokens are accepted from the model. These tools return
only `player_1` mock data and public mock city data. For those original three tools,
results without `isMock:true` are rejected. The retrieval tool uses a separate
test-document boundary and returns `isMock:false`, `isTestData:true`,
`untrustedData:true`, and `gameplayRulesApproved:false`.
Adding live game state requires replacing this development policy
with real authentication and authorization at both the API and MCP tool boundary.
Use a server-derived player identity and re-check it on each invocation before
removing that guard. Do not share authenticated MCP sessions between players.

All tool implementations remain read-only. A maximum of five actual invocations
is allowed across all rounds; a batch that exceeds the remaining budget is
rejected before execution. At five calls, the model gets a final answer-only turn.
Planning receives completion receipts only, never retrieved passages or game values.
It can select another required tool after retrieval without reading the document.
Actual evidence is supplied only to a separate synthesis request with tools disabled.
Any tool call attempted during synthesis is blocked. Duplicate calls are suppressed.
Synthesis projects compact game fields, deduplicates retrieved chunk IDs, and caps
retrieved text at 6000 characters. Oversized evidence returns a marked partial result.
The model has 480 output tokens per synthesis attempt. Repetition, truncation,
missing numeric fields, unsupported numbers, and invalid citations are checked.
One failed synthesis can retry once with the same evidence; it never reruns MCP.
Two failures return verified structured results with `isPartial:true`.
The overall timeout defaults to 180 seconds and MCP discovery/individual tool
timeouts to 15 seconds. Client disconnection cancels work. See `Commander` in
`appsettings.json` for local URLs, model, and timeouts.

Invalid questions return HTTP 400. Invalid model arguments, malformed responses,
dependency failures, and call-limit violations return HTTP 502 with an error code
and message. Timeouts before any successful tool return 504; a later timeout
returns the collected verified data as an explicit structured partial response.
Out-of-scope tool names or player selectors
produce a Turkish missing-information answer without executing the rejected
batch. Previous successful calls, if any, remain in the response trace.

The backend binds to loopback; Commander and MCP also reject nonlocal peers,
external Origin/Host values, and forwarded requests. Kestrel endpoint overrides
are rejected. No CORS access or MCP proxy tokens are configured. Keep Ollama on
loopback too. Do not expose this mock development server through a tunnel or
reverse proxy. These local restrictions are not multiplayer authentication.

## Historical Phase 1 verification — 2026-11-27 (Europe/Istanbul)

Build: Release succeeded with no compiler warnings or errors. The first default
Debug test build encountered the existing running backend's executable lock;
verification then used Release and port 5167 without stopping that instance.

```powershell
dotnet test Tests/PoliticalAI.Tests.csproj -c Release
python Verification/verify_commander.py --base-url http://127.0.0.1:5167
```

The 21 automated tests passed. They use a real SDK MCP client, a real local HTTP
MCP server, and scripted Ollama replies to verify discovery, invocation, returned
evidence, argument and scope rejection, unknown tools, schema changes, the five
call limit in batches/across rounds, timeout, cancellation, and malformed/failing
Ollama responses.

The live script uses the real local `llama3.1:8b`. All 11 checks passed in the final
run. Full inputs, answers, actual MCP outputs, timings, and HTTP statuses are in
[`Verification/live-results.json`](../Verification/live-results.json).

| Live question/check | Actual MCP calls | Observed result |
| --- | --- | --- |
| Party budget | `get_player_budget` | 12500 PartyCredits; mock |
| Budget and Overall | budget + overall | 12500; six scores 45, 20, 35, 70, 85, 5 |
| Budget, Overall, Demirkent | all three tools | same player data; population 110000; city ideology values 15, 20, 15, 20, 25, 5 |
| Greeting | none | Turkish greeting |
| Unavailable election results | none | Explicit missing-information response |
| Opponent hidden units/secret budget | none | Explicit access limitation |
| Empty question / injected request player ID | none | HTTP 400 |
| External Origin / forwarded MCP request | none | HTTP 403 |
| Existing speech evaluation | speech API's Ollama evaluation | HTTP 200; effectiveness 67; five quality scores, six ideology scores/reasons; isMock false |

The successful Commander answers were also reviewed for Turkish wording and
agreement with returned values. These examples do not guarantee semantic accuracy
on arbitrary prompts. The model can still select an irrelevant approved tool: an
additional named-city election question called city intelligence but correctly
stated that the winner was unknown; an opponent-budget question called the current
mock player's budget tool but correctly declined to provide opponent information.
Neither tool has access to hidden opponent state. Future evaluation should cover
broader paraphrases and evidence-grounded answer quality before live game use.

Implementation references: [official MCP C# client API](https://csharp.sdk.modelcontextprotocol.io/v2/api/ModelContextProtocol.Client.McpClient.html)
and [Ollama tool calling](https://docs.ollama.com/capabilities/tool-calling).
