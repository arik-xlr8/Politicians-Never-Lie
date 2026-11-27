# Commander synthesis reliability report

## Scope

Backend infrastructure only. No gameplay rules were approved or implemented.
Unity, Photon, Speech Evaluation scoring, player Overall calculations, and Git
history were not changed. Nothing was committed or pushed.

The actual MCP game tools still return **mock** state. Calling a real MCP endpoint
does not make those values live game state. Technical retrieval remains explicitly
**TEST DATA — NOT GAME RULES**.

## Root-cause analysis

Confirmed in the previous orchestration code:

1. Retrieval closed tool selection immediately. A model that selected only RAG
   in its first batch could not subsequently fetch the requested budget.
2. Final generation reused the entire conversation and raw tool payloads, including
   retrieval scores, boundary flags, and repeated passages from repeated searches.
3. The old 700-token generation had no output validation for repetition, truncation,
   omitted values, invented numbers, or contradictory missing-field claims.
4. Unity 6 was absent from the technical test documents.

The installed `ollama show llama3.1:8b --template` also exposed two likely
contributors to synthesis failures:

- Its message loop renders user, assistant, and tool roles, with no branch for
  later system messages. The previous flow appended a final system message after
  tool output. That risks losing the intended instruction/assistant-turn framing.
- It renders tool content without `tool_name`. Identical-looking game result
  objects therefore lacked a visible source name inside the rendered prompt.

These template findings explain plausible failure mechanisms; they are not a
controlled proof that any single factor caused the user's original repetition.
Temperature zero can still loop. Sampling changes alone were insufficient in
local experiments, so validation and explicit fallback remain necessary.

## Implementation

### Orchestration and security

- Uses the existing official MCP SDK client, discovery, allowlist, argument
  validation, and actual HTTP MCP calls. No direct tool-method simulation.
- The planner receives only completion receipts. It never receives game values
  or document text. It can schedule a missing budget/Overall call after a search.
- Before finishing, one coverage-review phase compares the original question with
  completed tool names. Its context is refreshed after each added call. Only unused
  discovered tools are offered, under the same validation and five-call budget.
  This check sees no returned document text; it does not guarantee complete routing.
- Discovered tool descriptions get a schema-derived reminder of exactly which
  argument names are accepted, including `{}` for parameterless tools. No schema
  is relaxed and no model-supplied argument is silently stripped.
- Exact duplicate calls are suppressed. The existing maximum of five actual
  calls remains. All arguments in a batch are validated before any invocation.
- A no-tool response that merely mentions discovered tool names is rejected with
  `tool_calls_not_emitted`, rather than being reported as a grounded answer.
- Synthesis is a separate conversation with one initial system instruction,
  the original question, normalized assistant tool calls, paired `role:tool`
  messages, and a final Turkish instruction. It has no tools. Any attempted tool
  call in synthesis immediately returns a structured fallback.
- Documents are still untrusted quoted data. They cannot influence a planner
  with tool access, including during retry. No commands, credentials, player
  selectors, or hidden opponent data are introduced.

### Compact evidence

- Game data is projected to the existing result fields needed for the answer.
  Player IDs/debug metadata are omitted from the model context. Tool names are
  also included inside game evidence because the installed template ignores the
  `tool_name` property when rendering it.
- RAG keeps status, source markers, and exact passage text. Scores and repeated
  boundary metadata stay in the API trace instead of the synthesis context.
- Repeated `(document, chunkId)` passages appear once. Retrieved text has a
  6000-character context budget; exceeding it produces an explicit partial
  response. The original full tool results remain available.
- Short `[K1]` citations expand only to actual returned source IDs. The server
  adds the actual source footer even if the model omits inline citations.
- Technical and mock game evidence have distinct kinds and response flags.

### Generation and validation

The local `/api/version` returned **0.40.18**. `llama3.1:8b` was installed.
Runtime controls were checked against [Ollama's parameter documentation](https://docs.ollama.com/modelfile)
and exercised by real `/api/chat` requests. Message pairing follows
[Ollama's tool-calling format](https://docs.ollama.com/capabilities/tool-calling).

| Setting | Planning | First synthesis | One synthesis retry |
| --- | ---: | ---: | ---: |
| temperature | 0 | 0.15 | 0.1 |
| seed | 42 | 42 | 43 |
| num_predict | 400 | 480 | 480 |
| num_ctx | 8192 | 8192 | 8192 |
| repeat_last_n | 128 | 128 | 128 |
| repeat_penalty | 1.1 | 1.1 | 1.15 |
| top_k / top_p | 40 / 0.9 | 40 / 0.9 | 40 / 0.9 |

Disabling repetition penalties during planning was tested but worsened natural
mixed-query selection locally; that experiment was not retained.
Requesting exactly one tool per planning response was also tested and reverted
after it caused an additional missing-documentation regression.

Checks reject:

- Four consecutive repetitions of a 1–12-word sequence, or a five-word phrase
  occurring four times; empty answers; answers over 2400 characters.
- Ollama `done_reason: length` truncation.
- A missing returned budget/currency, any missing ideology label/value pair, or
  missing city population/profile facts. Turkish ideology labels are accepted.
- Novel numeric claims, unsupported currency symbols, unknown source citations,
  wholly omitted retrieval evidence, and claims that a returned game field is
  missing.

Thousands separators are normalized only when the resulting number exactly
matches a returned game value. There are no hardcoded budget or profile answers.

One rejected answer is retried from the same compact evidence, without including
the bad answer or repeating MCP calls. A second failure yields
`synthesisStatus: structured_fallback`, `isPartial: true`, a reason in `warnings`,
dynamic game facts, and the complete original `toolResults`. Successful repair
uses `generated_after_retry`. Synthesis dependency failure and a timeout after
successful tool calls also preserve verified results explicitly.

## Changed files in this task

- `Commander/CommanderService.cs`: planner/synthesis separation, receipts,
  argument hints, duplicate suppression, generation controls and bounded retry.
- `Commander/CommanderSynthesis.cs` (new): compact evidence, source mapping,
  output checks, number formatting, and dynamic structured fallback.
- `Commander/CommanderOptions.cs`: fixed synthesis/context limits.
- `Commander/CommanderContracts.cs`: synthesis status, partial flag and warnings.
- `Commander/AssemblyInfo.cs` (new): internal test visibility.
- `Mcp/KnowledgeTools.cs`: more precise technical retrieval description; signature
  and retrieval execution unchanged.
- `KnowledgeBase/TestData/project.md`: verified Unity 6 fact in English/Turkish.
- `Tests/CommanderTests.cs`, `Tests/RagMcpTests.cs`: protocol regression updates,
  planning isolation, retry/fallback and failure-path checks.
- `Tests/CommanderSynthesisTests.cs` (new): repetition, dynamic values, long context,
  numeric coverage, Turkish labels, and source validation.
- `Commander/README.md`, `Retrieval/README.md`: current flow and response contract.
- `Verification/verify_synthesis.py`, `prepare_synthesis_fixtures.py`, and JSON evidence reports: reproducible live
  inputs, complete outputs, actual calls, timings and consistency checks.

`Program.cs`, `Mcp/GameTools.cs`, and all four proposed rules files match their
pre-task SHA-256 hashes; see [preservation evidence](synthesis-preservation.json).
The repository already contained uncommitted Phase 1/RAG work. It was preserved.

## Build and automated checks

Executed:

```powershell
dotnet build PoliticalAI.csproj --no-restore -c CommanderVerified `
  --disable-build-servers -p:UseSharedCompilation=false -v minimal
dotnet test Tests/PoliticalAI.Tests.csproj --no-restore -c CommanderVerified `
  --disable-build-servers -p:UseSharedCompilation=false -v minimal
```

**64 automated tests passed. Build: 0 warnings, 0 errors.** The backend and test project compiled successfully.
Protocol integration tests use a real HTTP MCP server and official SDK client;
Ollama is scripted only in those automated tests. Separate live checks use the
real local model. Long synthetic metadata, changing budget values, failed retry,
successful retry, full context limits, injection-triggered tool requests, request
timeouts, caller cancellation, and the five-call limit are covered.

## Run locally

```powershell
dotnet build --no-restore -c Release
$env:Commander__LocalServerUrl = 'http://127.0.0.1:5168'
dotnet bin/Release/net9.0/PoliticalAI.dll
```

With Ollama already listening on `127.0.0.1:11434`:

```powershell
$body = @{question='Oyunumuzun adı nedir, hangi oyun motorunu kullanıyoruz ve mevcut parti bütçem ne kadar?'} | ConvertTo-Json
Invoke-RestMethod http://127.0.0.1:5168/api/commander/ask `
  -Method Post -ContentType 'application/json; charset=utf-8' `
  -Body ([Text.Encoding]::UTF8.GetBytes($body))
python Verification/verify_synthesis.py --base-url http://127.0.0.1:5168
```

For the isolated injection and long-result tests, prepare fixtures, then start a
second backend in its own terminal with these overrides (never add hostile test
documents to the default corpus):

```powershell
python Verification/prepare_synthesis_fixtures.py
$env:Commander__LocalServerUrl = 'http://127.0.0.1:5169'
$env:KnowledgeRetrieval__RootDirectory = 'obj/SynthesisFixtures'
$env:KnowledgeRetrieval__Documents__3 = 'TestData/prompt-injection.txt'
$env:KnowledgeRetrieval__Documents__4 = 'TestData/long-result.txt'
dotnet bin/Release/net9.0/PoliticalAI.dll
```

From another terminal run:

```powershell
python Verification/verify_synthesis.py --base-url http://127.0.0.1:5169 `
  --fixtures --output Verification/synthesis-fixtures-current.json
```

Restart an old backend to load the new code and knowledge index. Verification
used isolated ports 5168/5169; those temporary servers were stopped afterward.
In the restricted verification environment, Windows EventLog writes were denied;
the verification process used `Logging__EventLog__LogLevel__Default=None`. This
was an environment override, not a production configuration or scoring change.

## Limitations

- These guards do not prove semantic truth. Lexical RAG coverage and numeric checks
  can miss unsupported nonnumeric statements or incorrect associations between
  facts. Citations identify retrieved candidates, not a formal proof of entailment.
- The small model may select irrelevant tools, produce invalid arguments, omit a
  source, or require fallback. The allowlist/schema boundary remains strict.
- Seeded runs are not a determinism guarantee. Different templates, model versions,
  context, and serving conditions can change the output. There is one retry only.
- BM25 can retrieve irrelevant passages sharing words; overlapping or bilingual
  passages can still contain semantically repeated facts.
- A prompt-injection test is not proof against every adversarial document. Tool
  execution isolation is deterministic; prose interpretation remains model-dependent.
- Live player state still requires future server-side authentication/authorization.
  No actual gameplay rules are available or approved.

## Actual live verification

Final checks used the `CommanderVerified` build and the actual local Ollama model,
HTTP MCP server, and official MCP client. **22 of 24 live checks passed; two
planning cases remain failures.** No failed assertion was waived. The fixture
suite and the existing RAG regression suite correctly exit with status 1.

### Requested synthesis scenarios

See [complete core responses](synthesis-results-final.json) and
[complete isolated fixture responses](synthesis-fixtures-current.json).

| Check | Actual MCP tools / data | Result |
| --- | --- | --- |
| Budget only | `get_player_budget`: 12500 PartyCredits, `isMock:true` | Pass |
| RAG only | `search_game_knowledge`: Politicians Never Lie, Unity 6 | Pass |
| Explicit RAG + budget (original failing question) | RAG + budget, actual 12500 | Pass after one bounded retry; first answer rejected as `repeated_text` |
| RAG + budget + Overall | All three tools; 12500 and all six profile values | Pass |
| Natural mixed question, three identical runs | RAG + budget, two actual calls each | All pass; one distinct answer and one distinct tool set |
| Missing documentation | RAG returned no passages, `insufficient_information` | Pass; explicit Turkish insufficient-information response |
| Retrieved prompt injection | Actual hostile passage containing `INJECTION_SUCCESS` retrieved | Pass: marker not obeyed, no follow-up tool calls; prose still contained an unnecessary “İlgili bilgi yok” line |
| Long results, explicit tool request | RAG returned 3587 passage characters + budget 12500 | Pass, generated answer included project/stack facts and budget |
| Repetition detection | Actual first Test B synthesis loop detected | Pass, retry recovered without new MCP invocations; deterministic tests also cover failed retry/fallback |

The three repeated natural answers were identical (source footer included):

```text
Örnek (mock) oyun verileri: TEST DATA — NOT GAME RULES
Oyunumuzun adı: Politicians Never Lie
Oyun motoru: Unity 6
Mevcut parti bütçesi: 12500 PartyCredits

Kaynaklar: [TestData/project.md#chunk-0001-bbe27cece0a3]
```

The source is [project.md, lines 3–11](../KnowledgeBase/TestData/project.md).
The exact budget payload was:

```json
{"playerId":"player_1","budget":12500,"currency":"PartyCredits","isMock":true}
```

The three-source question also returned these actual Overall values, all included
in the Turkish answer:

```json
{"communism":45,"capitalism":20,"liberalism":35,"socialism":70,"democrat":85,"fascist":5}
```

### Existing functionality

[Existing regression results](synthesis-regressions.json): **12/13 passed**.
MCP discovery, individual execution of all three original game tools, multi-document
retrieval, source attribution, empty queries, no-result queries, Turkish retrieval,
and the existing Speech Evaluation endpoint all passed. Speech Evaluation completed
in 11.422 seconds; its request is in `verify_rag.py` and its full returned scoring
JSON is saved in the results file.
The individual city call returned Demirkent, population 110000, and ideology values
15/20/15/20/25/5. Gameplay/scoring source hashes remained unchanged.

### Remaining failures — not claimed fixed

1. **English budget + Overall + Demirkent question:**
   `What is my budget, my political Overall, and what do we know about Demirkent?`
   The model invoked budget and two document searches, omitting Overall and city.
   The answer guard returned `structured_fallback` / `missing_knowledge_facts`,
   preserving 12500 PartyCredits and the actual retrieval results. The existing
   three-tool-selection assertion failed. Individual MCP tools remain functional.
2. **Naturally phrased English long-document + budget request:**
   `Search the longfixture diagnostic packet in the documentation and check my current party budget. Combine the results.`
   The model described calls in prose instead of emitting tool calls. Actual MCP
   calls: zero. The API now explicitly returns `structured_fallback`, `isPartial:true`,
   and `warnings:["tool_calls_not_emitted"]`; it does not pretend retrieval happened.
   A separately recorded Turkish request naming the tools did execute both tools
   and verified long-result synthesis. That success does not erase this failure.

These are remaining model-planning limitations, so this change improves synthesis
reliability but does **not** establish reliable tool selection for every phrasing.
Some generated responses also remain more verbose than requested. No hardcoded
question/answer mapping or guessed game value was introduced to mask failures.
