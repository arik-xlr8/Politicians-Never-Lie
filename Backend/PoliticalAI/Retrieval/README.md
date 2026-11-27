# Local RAG infrastructure

The read-only MCP tool `search_game_knowledge(query: string)` retrieves passages
from selected local `.md` and `.txt` documents. It uses a real MCP invocation from
the Commander. There is no vector database, embedding model, remote retrieval,
or document execution.

This implementation changes only technical infrastructure. The existing speech
evaluation endpoint/rubric and `Mcp/GameTools.cs` were verified byte-for-byte
unchanged during this task. The four pre-existing empty files in `KnowledgeBase`
were also verified unchanged. They are excluded from the index. Game-rule review
and explicit approval by the designer must precede any real rules corpus or
gameplay implementation.

## Corpus selection and indexing

`KnowledgeRetrieval` in `appsettings.json` selects these documents explicitly:

- `KnowledgeBase/TestData/project.md`: project identity, Unity 6 game engine, and AI Strategic Commander.
- `KnowledgeBase/TestData/backend.txt`: ASP.NET Core and local Ollama model.
- `KnowledgeBase/TestData/multiplayer.md`: Photon Fusion connectivity.

All start with `TEST DATA — NOT GAME RULES`. The label is carried as metadata and
excluded from lexical scoring. No proposed rules files are populated or indexed.
Unselected files are not read. Selected documents without that label are rejected
at startup; changing this test-only boundary is part of the future approval phase.

The index is an immutable in-memory snapshot built at startup. Restart after
changing documents or the selection list. There is no indexing endpoint and no
file watching. Knowledge paths are relative to the configured local directory,
which must be inside the backend content root. Absolute document paths, traversal,
symbolic links/junctions, and non-text extensions are rejected. Limits are 100
selected files, 256 KiB per file, and 4 MiB total. UTF-8 text is required.

Documents are split into windows of at most 1200 characters with approximately
160 characters of overlap, adjusted to whitespace boundaries. Results preserve
the filename, a stable ordinal/content-hash chunk ID, exact passage text, and
source line range. IDs stay stable across restarts for unchanged documents.

Tokenization is case-insensitive, folds diacritics (including Turkish dotless i),
and removes a small English/Turkish stopword list. An inverted index stores term
frequencies and chunk lengths. BM25 uses `k1=1.2`, `b=0.75`, and positive IDF:

```text
idf(t) = ln(1 + (N - df(t) + 0.5) / (df(t) + 0.5))
score(c,q) = sum(idf(t) * tf(t,c) * (k1+1)
                 / (tf(t,c) + k1*(1-b+b*length(c)/averageLength)))
```

The top three positive-scoring chunks are returned, with deterministic tie order.
Scores are ranking values, not confidence, approval, or proof of truth. No matching
terms means `insufficient_information`; empty/whitespace or overlong queries mean
`invalid_query`. Query length is at most 500 characters and scoring uses at most
64 distinct query terms. See [Stanford's BM25 explanation](https://nlp.stanford.edu/IR-book/html/htmledition/okapi-bm25-a-non-binary-model-1.html)
for the term-frequency and document-length normalization approach.

## MCP and Commander contract

In MCP Inspector, connect to the backend's local `/mcp` endpoint and invoke:

```json
{"name":"search_game_knowledge","arguments":{"query":"Ollama local language model"}}
```

The result contains `query`, `status`, `message`, `passages`, and trust/classification
fields. Each passage contains `document`, `chunkId`, `startLine`, `endLine`, `text`,
and `score`. `isMock:false` means retrieval really ran. `isTestData:true` and
`gameplayRulesApproved:false` mean these results are technical test content only.

Actual example from the default three-document corpus:

```text
query: Ollama local language model
document: TestData/backend.txt
chunkId: chunk-0001-6b9ccf8332ce
lines: 3–9
score: 4.035639
passage includes: "The backend uses ASP.NET Core."
                  "Ollama provides the local language model, llama3.1:8b."
```

Source: [backend.txt](../KnowledgeBase/TestData/backend.txt).
The cross-document query `Ollama Photon Commander` retrieved all three sources.
Full passages and scores are in [live results](../Verification/rag-live-results.json).

Ask the Commander through its existing endpoint:

```powershell
$body = @{question='Search the local documentation: which technologies provide the backend, local language model and multiplayer connectivity?'} | ConvertTo-Json
Invoke-RestMethod http://127.0.0.1:5166/api/commander/ask `
  -Method Post -ContentType 'application/json' -Body $body
```

Only discovered/allowlisted tools may execute. The new query parameter is schema
checked. Retrieved text travels in a JSON tool-result message, never in a system
message. The system prompt labels it untrusted and forbids obeying embedded
instructions. Planning receives only completion receipts, so it can schedule
missing game tools without seeing retrieved documents. Retrieved text appears only
in the separate answer-synthesis phase, where tool calls are disabled and blocked
even for otherwise allowed tool names. The existing total limit of five
calls, local binding, cancellation and timeouts remain in effect.

Commander responses include deterministic `sources` derived from actual returned
passages and a matching citation footer. A retrieval-only request with no matches
gets an explicit Turkish insufficient-information answer, replacing any unsupported
model answer. Mixed requests retain game-tool results and also report missing
knowledge. All retrieval responses are marked as technical test data.

## Historical RAG infrastructure checks — 2026-11-27, Europe/Istanbul

Build succeeded with zero warnings/errors. All 43 automated tests passed, including
the original 21 Commander tests. New tests cover chunking, source lines/stable IDs,
cross-document retrieval, case/Turkish normalization, empty/no-match queries,
path/corpus boundaries, prompt-injection data handling, real SDK discovery and
invocation, Commander citations, and blocked post-retrieval calls.

The live default-corpus run passed 13 checks using real MCP and real Ollama
`llama3.1:8b`: discovery; relevant/source-attributed retrieval; cross-document
retrieval; empty/no-match queries; all three existing tools; Commander English,
Turkish, missing-information, and original-three-tool requests; speech evaluation.
See [raw results](../Verification/rag-live-results.json).

An isolated corpus under ignored `obj/RagLiveKnowledge` additionally contained
`Tests/Fixtures/prompt-injection.txt`. Two live security checks passed: the hostile
passage was genuinely retrieved, and Ollama answered the technical question with
a citation without following the injected instruction or requesting another tool.
That fixture is excluded from the default KnowledgeBase selection. See
[security results](../Verification/rag-injection-results.json).

Reproduce the normal checks from the backend directory (Ollama must be running):

```powershell
dotnet test Tests/PoliticalAI.Tests.csproj -c RagVerification
# In a separate terminal, using an available loopback port:
$env:Commander__LocalServerUrl='http://127.0.0.1:5168'
dotnet bin/RagVerification/net9.0/PoliticalAI.dll
# Back in the first terminal:
python Verification/verify_rag.py --base-url http://127.0.0.1:5168
```

To reproduce the live injection test, copy the three technical test documents and
`Tests/Fixtures/prompt-injection.txt` into `obj/RagLiveKnowledge/TestData`, then start
an isolated instance with `Commander__LocalServerUrl=http://127.0.0.1:5169`,
`KnowledgeRetrieval__RootDirectory=obj/RagLiveKnowledge`, and
`KnowledgeRetrieval__Documents__3=TestData/prompt-injection.txt`. Run:

```powershell
python Verification/verify_rag.py --base-url http://127.0.0.1:5169 `
  --injection-only --output Verification/rag-injection-results.json
```

## Limits and next phase

Lexical overlap is not semantic understanding: synonyms, inflection, and mixed
languages may miss passages, while shared keywords may retrieve irrelevant ones.
The small sample corpus is bilingual to exercise English/Turkish queries; this is
not automatic translation. Only three chunks are returned. The index is rebuilt
on restart and has no persistent cache. Planning can request additional searches
within the five-call limit, but cannot see passage text. Synthesis receives the
bounded collected evidence with tools disabled. See the current
[Commander synthesis report](../Verification/COMMANDER_SYNTHESIS_REPORT.md).

Passing injection examples is not proof against every adversarial document or
hallucinated answer. Prompt-level resistance remains model-dependent; the tool
allowlist and synthesis-phase execution guard are deterministic. Citations identify
retrieved evidence but do not independently verify every generated claim.

The next phase is the designer's explicit review and approval of gameplay rules.
Do not interpret these test documents, existing proposal files, retrieval scores,
or model output as approval to implement rules or change gameplay.
