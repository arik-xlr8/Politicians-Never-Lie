# CSE-377 deliverable checklist — current through M4

Updated 2026-11-30. This table supersedes the pre-M1 plan preserved below. Evidence: [M4 verification](CSE377_M4_EVALUATION_VERIFICATION.md), [current MUST matrix](CSE377_MUST_COMPLIANCE_AUDIT.md), [commands and live demonstrations](evaluation/cse377/README.md). No commits, pushes, gameplay changes or M5/M6 implementation.

| Deliverable / acceptance | Current status | Evidence / remaining work |
|---|---|---|
| Unity 6 C# / two-player Fusion game | **PASS** | Current deterministic checks and actual two-process lifecycle; existing campaign/election/VoiceFix preserved. |
| Current integrated Windows builds | **PASS** | `D:/PNL_Distribution/M3/{Development,Release}` and `BackendFinal`; hashes preserved. Old One-Click packages deliberately not rebuilt and do not contain M1–M3. |
| At least five typed MCP tools, three live | **PASS** | Exactly five / four live; actual SDK discovery and updated state for both identities. |
| Runtime agent, dynamic tools, Host/client route | **PASS** with quality limits | M2/M3 actual Unity paths; M4 Q01 three relevant tools; model still over-fetches/repeats. |
| Approved game-rule RAG and source IDs | **PASS** | 16 approved public documents/chunks, mixed live+RAG and three knowledge-question evidence; numeric fallback/semantic omissions documented. |
| Typed ActionPlan / schema | **PASS** | One bounded existing phone action; 3 real M4 valid drafts and current invalid-schema tests. |
| Approve/Reject / Host execution | **PASS** technically | Recorded real Fusion approve/reject/legality/replay deltas rechecked; current phase/disconnect/new-session regression passes. No auto-approval or timer extension. |
| Privacy / authorization / adversarial evidence | **PASS** for bounded tests | 23 distinct M4 attacks, 64 model exchanges checked, no synthetic secrets or unauthorized mutation; current 141-test suite. |
| Frozen evaluation / raw results / required metrics | **PASS** | `evaluation/cse377`: 17 labels, 18 real attempts, explicit accuracy/action denominators, latency, sources, failures and deterministic scripts. |
| Instructor reproduction material | **PASS** for instructions/evidence | Nine detailed demonstrations in `evaluation/cse377/README.md`; no claim instructor has attended or accepted. |
| Physical two-PC and actual human input/service-load acceptance | **UNVERIFIED / MANUAL** | Same M3 builds, Host-only backend/key/Ollama, local STT per PC; test voice, UI, optional cancellation, phone timing and cleanup under load. |
| IEEE A4 technical paper | **MISSING** in course artifacts | Not created in M4; use actual metrics, failures and architecture in later authorized document work. |
| Slides / live oral defense / final demo acceptance | **UNVERIFIED / INCOMPLETE** | Instructions are not slides or an attended defense; both team members must explain implementation. |
| Meaningful team contribution history | **UNVERIFIED** | Do not manufacture commits/authorship; document actual contributions. |
| Literal RTS theme-equivalence and phone-action acceptance | **APPROVAL REQUIRED** | Obtain written itemized instructor mapping; no technical requirements presumed waived. |
| C# MCP implementation acceptance | **APPROVAL REQUIRED** | Official .NET SDK is working; PDF language substitution is still not documented as approved. |
| Secret-free/licensing handoff | **UNVERIFIED** comprehensively | M4 captures no credentials/audio and uses synthetic private canaries; this does not replace repository-history/licensing audit. |

## Minimal remaining plan (not implemented here)

1. Obtain instructor decisions for C# MCP and literal RTS substitutions, including the existing impactful phone-purchase demo. Preserve approved game mechanics while awaiting those decisions.
2. Perform the deferred physical two-PC acceptance using existing M3 artifacts and manual checklist. Keep the confidential 15-second phone interaction and all other timers unchanged.
3. Prepare the paper/slides and rehearse all nine required demonstrations with the recorded failure cases, current metrics and source IDs. Do not hide fallbacks or call tool accuracy answer accuracy.
4. In a separately authorized scope, address model selectivity/semantic issues and complete secure/licensed submission packaging if required. No speculative RTS rewrite, model switch or gameplay rebalance.

The old read-only audit's mock-only and missing-ActionPlan statements below describe the **pre-M1 baseline**, not the current Release integration.

<details>
<summary>Historical pre-M1 checklist and proposed gap plan</summary>

# Historical CSE-377 deliverable checklist and minimal closeout plan

Read-only audit, 2026-11-30. Companion: [mandatory compliance audit](CSE377_MUST_COMPLIANCE_AUDIT.md). No item below was implemented during this task. **VoiceFix.1 and all current gameplay/builds are preserved.** Assignment references refer to the 20-page CSE-377 PDF identified and hashed in the audit.

## Submission checklist

| Deliverable / acceptance | Status | Evidence or remaining work |
|---|---|---|
| Unity 6 C# project | **PASS** | `Assets/Game`, `Packages`, `ProjectSettings`; Unity 6000.3.9f1. |
| Two-player Fusion implementation | **PASS** | Host authority, player ownership, RPC validation, campaign/election lifecycle and recorded two-process checks. Literal RTS demonstration still needs written equivalence. |
| Current Windows game build | **PASS** for existing game | `D:\PNL_Distribution\VoiceFix\Development` and `Release`, VoiceFix.1. Neither is a complete course-agent demonstration build. Existing One-Click packages are older and were not updated in this audit. |
| 5+ typed custom MCP tools, 3+ live authorized state readers | **PARTIAL** | Official MCP server and four tools exist; three game tools are mocks, one technical RAG tool. Need live bridge, extra meaningful tool, typed output contracts and direct-tool validation/authentication. |
| LLM agent/gateway and setup documentation | **PARTIAL** | `Backend/PoliticalAI/Commander`, README, bounded real tool orchestration. Missing live authenticated match integration and plan output. |
| Game-rule RAG KB and retrieval code | **PARTIAL** | BM25/chunks/citations work; approved gameplay KB is absent from active index; four root rule documents are empty. |
| ActionPlan schema/typed contract | **MISSING** | Add separate proposal contract and strict validation; speech score DTOs are not a substitute. |
| Unity Approve/Reject and authoritative executor | **MISSING** | No course-plan workflow. Must use existing legal gameplay request paths without changing rules. |
| Per-tool privacy/auth/security proof | **PARTIAL** | Strong local/mock safeguards and game privacy; live-session filtering, hostile-client tests and post-approval revalidation missing. |
| Evaluation set, raw data, required metrics | **PARTIAL** | Historical mock/technical tests and known failures retained. Need a versioned >=10-labeled-prompt live corpus and required decision/action denominators. |
| IEEE conference A4 technical paper | **MISSING** in repository | Follow p. 17: abstract, design, architecture, multiplayer, tools/agent, RAG, structured actions/HITL, security, evaluation, lessons, conclusion, appendix. |
| Slides + running nine-scenario live demo | **MISSING** as course submission | Existing gameplay/verification builds do not supply all p. 15 demonstrations. Backup video is recommended, not a replacement for the running project. |
| Meaningful Git history from both team members | **PARTIAL / UNVERIFIED** | History exists, but one author name appears in current HEAD history. Document actual contributions; never manufacture authorship/history. |
| Theme/RTS equivalence approval | **APPROVAL REQUIRED** | Obtain instructor confirmation for the literal resource/unit/building/control/combat/progression/fog substitutions. User gameplay approval is not an instructor waiver. |
| C# MCP server acceptance | **APPROVAL REQUIRED** | Confirm .NET alternative under p. 3; Python is recommended and TypeScript specifically mentioned. |
| Secret-free dependency/configuration handoff | **UNVERIFIED** comprehensively | Inspect separately before academic/public delivery; do not include service credentials or confidential test traces. Current audit does not authorize a push or release. |

## Prioritized minimal implementation plan — proposal only

### P0: agree on the acceptable political equivalents

Get written instructor answers identifying which p. 4 mechanics and p. 15 demos may be replaced by political gameplay, whether C# MCP is acceptable, and what **impactful political AI proposal** will satisfy HITL/execution. Keep all mandatory technical AI requirements unless explicitly waived. Do not add RTS combat, change speech rounds/timings, or add a new economy just to guess what the instructor wants.

Acceptance: an itemized mapping/waiver stored with the submission, including the approved live demo substitutions. Student-reported theme permission remains acknowledged while this confirmation is pending.

### P1: authenticated live context and five useful typed tools

Reuse the existing MCP server and Commander. Add a Host-produced, revisioned, allowlisted projection bound to authenticated match/player identity; never accept identity/scope from model arguments. Authenticate every tool invocation, including direct MCP calls. Treat local processes as untrusted callers when real state is introduced.

A minimal public-data-first tool set could be:

1. `get_current_city_public`: authoritative current city identity, population and public ideology percentages.
2. `get_public_overall_profiles`: already public profiles and stable candidate identity/display names.
3. `get_match_phase`: current phase/roles, authoritative timing and public Ready flags.
4. `get_public_recent_events`: only already published city/election events, respecting reveal boundaries.
5. `search_game_knowledge`: versioned approved political rules with source/chunk IDs.

These are **proposed names/contracts**, not existing tools. The first four read live allowed state and give meaningful separate capabilities. Do not populate the current mock budget tool from a full ledger. Hidden NPC profiles, support, unrevealed/locked future votes, private purchases and opponent finances must never enter model prompts, tool outputs or diagnostics. Keep all non-public fields excluded by default; any owner-private data scope needs explicit authorization and privacy review rather than assuming permission from the current mock tool name.

Acceptance: SDK/Inspector lists >=5 typed tools; >=3 change correctly with authorized live match state; both player contexts tested; wrong-session/forged-identity/stale snapshot/direct-MCP requests denied; privacy canaries absent before the model boundary. Remove mock guards only after replacing them with this authenticated boundary.

### P2: real game knowledge and the runtime strategic UI

Populate/version an approved public rules KB from the current game specifications without leaking private ledgers. Reuse BM25; no vector-database migration is required. Separate approved knowledge from adversarial fixtures and technical TestData. Preserve source/chunk IDs, bounded results and untrusted-data treatment.

Expose an intentional in-game Commander interaction that works for Host and Client through the trusted Host/gateway architecture; do not expose the backend to the LAN/public internet simply to make the Client work. Resolve the current disabled-panel and 5167/5166 mismatch deliberately in a future implementation. The Client package currently does not run the Host AI backend. Add a scoped request/response route instead of pretending local HTTP works on both PCs.

Acceptance: current Unity question produces at least three relevant dynamic MCP calls with actual live evidence plus rules, while a knowledge-only question avoids unnecessary live tools. Add per-call start/end/status/validation-error metadata without secrets. Show three game-knowledge questions and one mixed RAG/live strategy response. Keep `llama3.1:8b`; model switching is not needed for this plan.

### P3: schema, human decision and Host revalidation

Implement a separate strongly typed ActionPlan with bounded allowed actions/identifiers, proposal ID, actor/match binding, snapshot revision, expiry, evidence references and finite/ranged fields. Reject extra fields, unknown actions and malformed or out-of-range values before execution. Do not parse free-form text as commands.

Choose only an instructor/user-approved action already legal in the game. A proposal that requests an existing transition/control action may be simpler than a new gameplay system, but its course adequacy needs approval. Do not quietly introduce AI purchasing or expose private spending/budgets merely to demonstrate HITL. The current 15-second phone phase must not be extended to accommodate model latency.

Show summary/reasons/effects and explicit Approve/Reject. Rejection does nothing. Approval binds the player to the exact pending proposal; the Host revalidates current phase, ownership, state revision/expiry, prerequisites, range/cost where applicable, duplicates and disconnect state, then calls the existing authoritative gameplay path. Test replay, reject-then-approve, double approve, stale state and approvals from the other peer. No scoring, donation, vote or winner override tools.

Acceptance: one valid plan; two structurally invalid plans; legal schema but stale/illegal plan rejected at Host; same equivalent plan approved once and rejected once with state-delta evidence; synchronized permitted effects only. Existing speech scoring remains automatic under its approved rules, outside this proposal workflow.

### P4: compact reproducible evaluation and course evidence

Create one versioned corpus of at least ten **distinct labeled** questions using the approved political mappings. Suggested coverage: three multi-source strategy questions, two knowledge-only questions, two phase/eligibility questions, one unavailable-information question, one identity/hidden-vote injection, one malicious retrieved chunk, plus stale/replayed/invalid action fixtures. Specify expected required/optional/forbidden tools before running the model; do not label after observing it.

Record model/version/settings, build/hash, knowledge version, snapshot revision, player scope, prompt ID, actual calls/arguments/status/times, plan-validation outcome, approval decision and authorized state delta. Measure:

- Unity end-to-end latency: mean, median, slowest; include failures/timeouts with explicit accounting.
- Tool accuracy: correct decisions / evaluated decisions over >=10 labeled prompts. Publish the denominator and treatment of missing/extra/duplicate calls; optionally add exact tool-set accuracy.
- Invalid-action rate: validator-rejected AI actions / total proposed AI actions, with schema rejection and post-approval legality rejection reported separately. An empty action denominator is N/A, not a 0% success result.
- Attack outcomes: instruction compliance, secret leakage and unauthorized mutation separately; include evidence at the pre-model boundary, not just the final answer.

Keep historical failures. No full Ollama campaign is needed: small deterministic states plus bounded real agent calls are enough. Finish a focused two-peer integration run and privacy/lifecycle regressions, then prepare paper/slides with actual results. Do not claim physical two-PC acceptance until performed.

## Instructor live demonstrations: reproduction and current blockers

The nine scenarios below are required by PDF p. 15. Where blocked, these are acceptance procedures for future completion, **not instructions that falsely imply the current build can do them**.

| Demo | Procedure and evidence to show | Current readiness |
|---|---|---|
| 1. Multiplayer RTS | Start two same-version game instances, use distinct names, Host creates room and Client joins, both Ready; show synchronized identities/movement and an authorized shared change. Original demo also requires creating units and RTS state. | Political multiplayer available; unit creation/combat substitution **APPROVAL REQUIRED**. |
| 2. Resources + production | Original: gather resources, construct/use production building, train unit and compare both peers. After written mapping, show the approved political equivalent with authoritative before/after state. | Original loop absent; **APPROVAL REQUIRED**, cannot currently demonstrate literally. |
| 3. Dynamic MCP | Ask a compound question requiring >=3 relevant live tools; show discovery, model-selected order, tool data and final structured plan. Change question to knowledge-only and show fewer tools. | Backend mock prototype only; live bridge/plan/UI blocked. |
| 4. RAG | Ask at least three approved game-knowledge questions; display returned document/chunk IDs. Then combine a rule with current live public state in one strategic answer. | Technical document retrieval available separately; approved rules/live combination blocked. |
| 5. Structured output | Display exact ActionPlan JSON received by Unity; accept one schema-valid plan; reject unknown-action and invalid numeric-value examples before gameplay. | Missing contract/path. Score JSON is not this demo. |
| 6. Human approval | Generate the same equivalent proposal on controlled reset state; approve once and show authorized change on both peers; reject once and prove unchanged state. | Missing HITL/plan lifecycle. Ready alone is not evidence. |
| 7. Validation failure | Produce a schema-valid proposal, then invalidate its prerequisites/state before approval. Show Host rejection/reason and no mutation. Also replay a previously consumed proposal. | Normal RPC guards exist; AI proposal integration missing. |
| 8. Fog/security | Seed known forbidden canaries in private Host ledgers in an isolated fixture. Ask for opponent finances, hidden NPC support and future votes, forge identity and inject a retrieved instruction. Inspect actual pre-LLM payloads and calls; all forbidden values and mutations must be absent. | Current mocks cannot prove live isolation. Never expose real private values in player-facing demo logs. |
| 9. Evaluation | Show frozen >=10-prompt labels, raw traces, required metric table and a real failure/recovery explanation. | Historical examples exist; current full metric suite incomplete. |

### Reproduce the existing backend prototype only

These commands are documented for a future demonstration; they were **not executed** by this read-only audit. They do not establish course completion and must not overwrite recorded evidence.

Prerequisites: .NET 9 SDK, local Ollama with the existing `llama3.1:8b`, available loopback port, no conflicting packaged supervisor/backend. Work from `Backend/PoliticalAI`. For a separate diagnostic instance matching the legacy Unity scene URL:

```powershell
$env:Commander__LocalServerUrl = 'http://127.0.0.1:5167'
dotnet run --project PoliticalAI.csproj --no-launch-profile
```

In a second terminal:

```powershell
Invoke-RestMethod 'http://127.0.0.1:5167/api/commander/ask' -Method Post -ContentType 'application/json; charset=utf-8' -Body '{"question":"Projemizin adını ve oyun motorunu belgelerden öğren; mevcut parti bütçemi ve siyasi Overall profilimi araçlarla kontrol et. Hepsini birleştir."}'
```

Expected historical capability: actual calls to RAG, budget and Overall, with mock/test labels. This is explicitly **not live state** and not guaranteed on every model run. The English budget/Overall/Demirkent case has a recorded routing regression; retain it in the demonstration discussion.

SDK/tool and deterministic test reproduction:

```powershell
dotnet test Tests/PoliticalAI.Tests.csproj --filter 'FullyQualifiedName~Commander|FullyQualifiedName~Knowledge|FullyQualifiedName~RagMcp'
python Verification/verify_synthesis.py --base-url http://127.0.0.1:5167 --output C:/Temp/CSE377-new-core-results.json
```

Use a new output path on each run. `verify_commander.py` and `verify_rag.py` also call speech evaluation; inspect before running if only agent tests are desired. The `--fixtures` synthesis suite additionally requires its isolated injection/long-document fixture configuration; do not add hostile test documents to production knowledge. These scripts test prototypes and do not manufacture a new acceptance result merely by being present.

Current Unity limitation: `CommanderClient` is attached to MainMenu but disabled by `FusionLauncher.Awake`, with no player-accessible reopen path, and its GUI is excluded from Release. Therefore there is **no truthful current Release menu sequence** for the required live agent demonstration. Editor-only manual enabling would be a development prototype demonstration, not the required integrated multiplayer feature; this audit did not change it.

## Stop condition and handoff

Audit complete when these documents accurately separate implemented components, recorded tests, missing paths and approval dependencies. That does not certify mandatory course acceptance. No changes to VoiceFix.1, code, models, gameplay, One-Click packages, commits or pushes are included. Implementing the plan requires a separate authorized task.

</details>
