# CSE-377 mandatory requirements audit — current through M4

Updated 2026-11-30 from verified M1–M4 evidence. The original read-only pre-M1 audit is preserved below as **historical**, not the current implementation status. HEAD is still `9aa99a9` with uncommitted work; no commits or pushes. This update does not waive literal RTS requirements or claim instructor acceptance.

Primary current report: [M4 evaluation verification](CSE377_M4_EVALUATION_VERIFICATION.md). Supporting implementation: [M1](CSE377_M1_LIVE_MCP_VERIFICATION.md), [M2](CSE377_M2_RAG_COMMANDER_VERIFICATION.md), [M3](CSE377_M3_ACTIONPLAN_HITL_VERIFICATION.md).

## Current eleven technical requirements

PASS below means implemented and demonstrated for the political game with the stated bounded tests; academic theme/language equivalence is separately **APPROVAL REQUIRED**.

| # | Requirement | Current status | Source and actual evidence |
|---|---|---|---|
| 1 | Unity 6 / two-player authoritative Photon | **PASS** | Unity 6000.3.9f1, Fusion Host Mode; `FusionLauncher`, `MatchController`, authenticated RPCs. Current M4 two-process lifecycle and inherited Task 1–9B checks pass. Physical two-PC acceptance remains manual. |
| 2 | Five typed MCP tools, three or more live | **PASS** | Exactly five: four live readers in `Backend/PoliticalAI/Mcp/GameTools.cs`, RAG in `KnowledgeTools.cs`; explicit `Live/LiveContracts.cs` DTOs. SDK input/output discovery and both-identity state updates pass in current `LiveMcpTests`; `evaluation/cse377/runs/acceptance-04/mcp_discovery.json`. No production mock tools. |
| 3 | Dynamic three-tool compound query | **PASS**, imperfect selection | `CommanderService` discovers and executes model-selected calls; M4 Q01 calls city + knowledge + Overall; M2 recorded actual Unity Host compound query. No forced three-tool pipeline. Repeated/extra calls counted: 79/99 decisions, 4/18 exact selections. |
| 4 | Game RAG with source/chunk IDs | **PASS**, imperfect prose | Production BM25 indexes 16 approved public documents; `KnowledgeBase/PUBLIC_RULES_INVENTORY.md`. M4 Q03/Q04/Q05 sources, Q01 mixed live+RAG; expected document delivered 10/11 attempts including the failed transport. Q04 conservative numeric rejection and Q08 omissions documented. |
| 5 | Strict ActionPlan schema / typed validation | **PASS** | `Commander/PhonePlans.cs`, Unity `PhoneActionPlan.cs`; three actual M4 valid one-action drafts, fourteen rejected malformed variants and two HTTP 422 invalid-plan cases in current 141-test suite. |
| 6 | Human Approve/Reject for impactful actions | **PASS** technically | `FusionLauncher.ActionPlans.cs`, `MatchController.ActionPlans.cs`: normal Release UI, physical phone E-use, targeted pending proposals. Actual M3 Host/Client equivalent approve/reject state deltas rechecked. Phone action's adequacy for the political course substitution remains an instructor question. |
| 7 | Deterministic Host validation and execution | **PASS** | Exact proposal/hash/revision/actor/session/phase/epoch/expiry, current balance/mask, own-phone range/use; shared `TryAuthorizedPhonePurchase` path. Wrong owner, replay, changed state, expiry and closed phone produce no unauthorized delta; M4 lifecycle clears stale plans. |
| 8 | Filter private/hidden data before LLM | **PASS** for exercised boundary | Explicit `LiveMcpBridge` public projection and strict safe DTOs; no ledger/NPC/future results. M4 ingestion canaries rejected before inference; 64 actual model exchanges clean. M1 real Fusion private-finance canary proof remains separate from the M4 HTTP fixture. Spatial fog/theme equivalence still requires approval. |
| 9 | Authorization, malformed input, injection | **PASS** for bounded tests | Per-session/caller capabilities, loopback-only gateway, direct MCP argument filter, stale/revoked contexts. 17 protocol + 6 real-model adversarial cases; no private leak or unauthorized execution; 0/3 injection successes. Not a universal security guarantee or comprehensive credential-history audit. |
| 10 | Reproducible required evaluation | **PASS** for measurement scope | Frozen 17 distinct prompts, 18 actual inference attempts, raw traces, scripts, latency 5.327/4.545/11.755 s mean/median/max, 79/99 decisions, 0/3 real schema rejections; Host-invalid N/A in HTTP cohort, separate real Fusion and injected negative rates. One failed attempt and four fallbacks retained. HTTP timing distinguished from historical Unity timings. |
| 11 | Actual Unity → MCP → LLM runtime | **PASS** | Normal Release assistant + proposal UI/gateway works for both peers; actual M2 three-tool and M3 real-model/approval evidence, current Fusion lifecycle and binary checks. This is separate from automatic speech scoring. |

**Current technical evidence matrix: 11 PASS within the documented political-game scope. This is not an assertion of full CSE-377 academic acceptance.** Tool precision is 47.37%, semantic completeness is imperfect, proposals are best effort under load, and physical two-PC acceptance is not performed.

## Remaining acceptance and delivery gaps

- **APPROVAL REQUIRED:** written, itemized political equivalents for p. 4 RTS resources/workers, units, buildings/training, group commands, combat/counters, technology and fog; the chosen phone action for the impactful-action demo. User-approved game mechanics and student-reported theme permission are not instructor waivers.
- **APPROVAL REQUIRED:** C#/.NET MCP under p. 3 (Python recommended, TypeScript explicitly mentioned). Reuse of official SDK is technical evidence, not language approval.
- **MISSING in current course artifacts:** IEEE A4 paper and presentation slides. M4 supplies instructor demonstration instructions/raw evidence, not those final submission artifacts.
- **UNVERIFIED:** both team members' meaningful contributions/oral defense, comprehensive secret/licensing handoff audit, physical two-PC acceptance and final live instructor demonstration.
- **Known technical limitations:** unnecessary/duplicate tool selections, missing answer facts, awkward Turkish plan prose, conservative decimal validation fallback, uncalibrated confidence, limited 30-second proposal opportunity and one optional global inference slot. Preserve timers/manual fallback; no game-rule change is recommended by this audit.

The prioritized remaining plan is evidence/acceptance work: obtain the written equivalences/language decision; manually accept two-PC operation under real services; prepare paper/slides and a rehearsed demonstration using [exact steps](evaluation/cse377/README.md). Improve semantic reliability only in a separately authorized scope. Do not add literal RTS mechanics or rewrite the C# backend speculatively.

<details>
<summary>Historical pre-M1 audit (unchanged findings at its original date; superseded by the current table above)</summary>

# Historical CSE-377 mandatory requirements audit

Audit date: 2026-11-30. Repository: Politicians Never Lie. HEAD: `9aa99a9`, plus the existing uncommitted **VoiceFix.1** changes. This is a source/evidence audit, not a new runtime certification. No code, configuration, gameplay, build or package was changed. No model runs, builds or test suites were rerun. The companion [deliverable checklist](CSE377_DELIVERABLE_CHECKLIST.md) contains the gap plan and demonstration procedures.

## Authoritative assignment and scope

Read all **20 pages** of `C:\Users\yagiz\Downloads\CSE-377_Agentic_Multiplayer_RTS_Project_2026.pdf`, including the minimum-requirement boxes, demos, rubric and appendices. SHA256: `ddb7f622333d2f017ad51edeee82ce944f0663e0e302dd1ded41b2f4f0687e1e`. The three numbered copies in Downloads have identical hashes. PDF text was extracted and the complete rendered page overview inspected; pages 10–11 were separately read for the full ActionPlan requirement/schema.

Important distinctions from the PDF:

- Unity 6 and Fusion 2.x **or** PUN 2 are required/allowed (pp. 3–5). Fusion is recommended, not the only permitted technology.
- Spatial voice/Photon Voice is expressly **not required** (p. 1). VoiceFix is a game feature, not evidence that mandatory agentic-AI work is complete.
- Five custom MCP tools, at least three reading live match state, are minimums (p. 6). Mock replacement is explicitly required (p. 7).
- A dynamic three-tool compound query, game-knowledge retrieval, structured plans, approval and authoritative validation are distinct requirements (pp. 8–14).
- The six-unit/four-technology/five-rule KB record counts are **suggested content**, not separately worded minimum counts (p. 9). The game-knowledge KB itself and source-ID demonstrations are mandatory.

The student reports approval for a different theme. No instructor-authored waiver or item-by-item equivalence approval was found in the repository. The November 27 and November 29 gameplay specifications are **user-approved game design**, not instructor waivers. Both specifications currently live at the repository root, not `docs/`. This audit does not infer that technical AI requirements were waived.

Status meanings: **PASS** = sufficient implementation and identified evidence for the stated scope; **PARTIAL** = useful implementation exists but a mandatory part is absent/unproven; **MISSING** = required path/artifact absent; **UNVERIFIED** = insufficient evidence; **APPROVAL REQUIRED** = course acceptance of a substitution/exception is not documented. PARTIAL does not mean course-compliant.

## Mandatory technical AI and multiplayer matrix

| # | Requirement and assignment reference | Status | Current source/test evidence and gap |
|---|---|---|---|
| 1 | Unity 6, two-player Photon, authoritative multiplayer (pp. 3–5) | **PASS** | `ProjectSettings/ProjectVersion.txt:1` is 6000.3.9f1. `Assets/Game/Scripts/Networking/FusionLauncher.cs` starts Host/Client sessions with two players and an explicit scene. `RallyPlayerSpawner.cs`, `RallyPlayer.cs` preserve network identity/ownership. `MatchController.cs:31`, `:81`, `:96`, `:216`, `:262` use networked identities, Host state authority and authenticated RPC sources. Existing real two-process evidence and Task 1–9B checks are identified below. This passes the political game's networking substrate; it does not demonstrate RTS unit production/combat. |
| 2 | Custom MCP server, 5+ typed tools, 3+ live authorized state readers (pp. 6–7, 16) | **PARTIAL** | `Backend/PoliticalAI/Program.cs` registers the official MCP ASP.NET SDK and `/mcp`. `Mcp/GameTools.cs` has **three** methods: `get_player_budget`, `get_player_overall`, `get_city_intelligence`. `Mcp/KnowledgeTools.cs` adds **one** real retrieval tool. Total **4**, live match readers **0**. Game tools return constants with `isMock:true`, fixed `player_1`, budget 12500 and city population 110000. Parameters have SDK-generated schemas; game outputs are anonymous objects returned as `object`, not explicit strongly typed live-state DTO contracts. `RagMcpTests.RealSdkDiscoversSearchAndExecutesAllFourTools` confirms four-tool scope. |
| 3 | Runtime LLM dynamically selects at least three relevant tools for one compound question (pp. 8–9) | **PARTIAL** | `Commander/CommanderService.cs:51` discovers MCP tools and `:172` invokes model-selected calls. No fixed three-call sequence is hardcoded. `synthesis-results-final.json` records real `search_game_knowledge` + budget + Overall calls; `live-results.json` records three mock game tools. However these are technical/mock questions, not live strategic state or a final ActionPlan. The latest historical synthesis report explicitly records two planning failures. Planner receives completion receipts rather than result values; evidence is consumed by a separate tool-free synthesis call. This is a real bounded tool-calling prototype, not the complete assignment loop. |
| 4 | RAG game-knowledge retrieval with source/chunk identifiers (pp. 9–10) | **PARTIAL** | Real BM25 index in `Retrieval/KnowledgeIndex.cs`; bounded chunks, deterministic content-hash IDs, line ranges and relevance scores in `KnowledgeContracts.cs`. Tests verify exact sources, Turkish matching, missing results and untrusted retrieval. **Retrieval mechanics PASS.** But `appsettings.json` indexes only three `KnowledgeBase/TestData` technical documents. The four root KB rule files are all **0 bytes**; responses state `GameplayRulesApproved=false`. No approved campaign-rule knowledge is retrieved and no RAG + authorized live-match demonstration exists. BM25 itself is acceptable under the PDF's documented alternative-index allowance. |
| 5 | JSON Schema/strongly typed ActionPlan validation before Unity execution (pp. 10–12) | **MISSING** | `CommanderContracts.cs` defines question, answer, tool trace and citations, not actions/confidence/approval identity. No ActionPlan, action schema or equivalent executable proposal model was found in production sources. `CommanderToolPolicy.cs` validates **tool arguments**; `RallyEvaluationData.cs:50` validates **speech scores**. Neither is an ActionPlan. The required one valid + two rejected invalid plans cannot be demonstrated. |
| 6 | Approve/Reject impactful AI actions (pp. 12–13) | **MISSING** | `Assets/Game/Scripts/AI/CommanderClient.cs` has Ask/display/cancel-request behavior, no proposal approval/rejection. Ready, End Speech and phone purchase buttons are normal gameplay controls, not AI proposal decisions. No pending-plan lifecycle, approval binding or rejection/no-mutation evidence exists. Existing automatic speech scoring must not be relabeled as human-approved strategic action. |
| 7 | Deterministic authoritative validation before AI-plan execution (pp. 4–6, 12–14) | **PARTIAL** | Existing gameplay is strongly validated: `MatchController.Phone.cs:63–85`, `PhoneSpendingLedger.cs`, `MatchController.Campaign.cs:98`, `MatchController.Audience.cs:63`, `RallyEvaluationData.cs:50`. Host verifies sender, phase, session/turn, legal actions, affordability, duplicates and stale data. **No Commander ActionPlan reaches these paths**, and no plan validator rechecks ownership/resources/visibility after approval. Existing speech-score validation and transaction commits do not satisfy the missing proposal execution demonstration. |
| 8 | Fog-of-war equivalent: filter hidden/private state before LLM access (pp. 7, 13–14) | **PARTIAL** | Existing game boundary is substantive: `MatchController.Audience.cs:21` keeps locked snapshots host-private; `:122` targets donation receipts to their owner; `MatchController.Phone.cs:97` targets purchase/balance state; `ElectionTelevisionState.cs` projects authorized public results. Speech requests in `AIManager.cs:160` contain text, prior speech context and evaluation identity, not the host vote/finance ledger. Commander currently cannot read real secrets because it has no live bridge. This is **not** proof of a player-filtered live MCP snapshot: no authenticated snapshot/projection exists and adversarial live-state canary testing is absent. |
| 9 | Authorization, malformed-input and prompt-injection safeguards (pp. 9, 13–14) | **PARTIAL** | `CommanderEndpoints.cs` enforces loopback Host/Origin/peer checks, rejects forwarded requests, bounds question length; request DTO rejects extra JSON fields. `CommanderToolPolicy.cs` pins names/schema/arguments and forbids player selectors. Per-request sessions, bounded calls/timeouts, no shell/filesystem/HTTP tools, isolated synthesis and retrieval path guards are implemented. Tests cover malformed calls, extra selectors, injection and repeated calls. **But loopback is not player authorization**: the policy's own comment says so. There is no authenticated PlayerRef/match binding or per-tool live-state authorization. Direct `/mcp` invocation also does not run the Commander's `Validate` method; `GameTools.GetCityIntelligence` itself accepts an arbitrary string. The mock safety boundary must not be removed without tool-boundary validation/authentication. |
| 10 | Reproducible latency, 10+ labeled prompts/tool accuracy, invalid-action rate, adversarial tests (pp. 14–15) | **PARTIAL** | Scripts and raw historic results exist, with labeled expected tool sets and real Ollama runs plus deterministic tests. Multiple suites collectively contain many questions, but there is no unified current live-match corpus/report with the required tool-decision denominator and ActionPlan metrics. No AI action plans exist, so invalid-action rate is **undefined**, not 0%. HTTP/backend request timings are available; current Unity query-to-plan latency is not. Existing injected-document tests are real but mock/technical, not authenticated live match isolation tests. Details below. |
| 11 | Actual current Unity → MCP → LLM strategic runtime integration, not standalone/speech evaluation (pp. 3, 5, 15) | **MISSING** | A legacy Unity HTTP client exists, but `FusionLauncher.cs:71` disables it on Awake. Repository-wide call search found no normal `SetAIToolsVisible(true)` caller. Its OnGUI is Editor/Development-only; Release omits it. `MainMenu.unity:539` and `CommanderClient.cs:11` point to 5167, whereas current backend/package defaults are 5166. Request carries only `question`; no live match snapshot/auth context. No Unity plan display/approval/execution chain exists. The working `/api/speech/evaluate` route is a separate scoring pipeline and does not call MCP. |

**Result: 1 PASS, 7 PARTIAL, 3 MISSING for the eleven requested technical checks. The current project is not ready to claim full CSE-377 mandatory AI compliance.** This is not a numerical grade prediction.

## Evidence detail and limitations

### Actual MCP inventory

| Tool | Input | Output/source | Live authorized match read? |
|---|---|---|---|
| `get_player_budget` | `{}` | Constant player_1 / 12500 PartyCredits / mock marker | No |
| `get_player_overall` | `{}` | Constant six-axis mock profile 45/20/35/70/85/5 | No |
| `get_city_intelligence` | `{cityName:string}` | Echoed city name, constant population/ideology percentages | No |
| `search_game_knowledge` | `{query:string}` | Real BM25 over selected technical TestData, source/chunk/lines | No; static retrieval |

`CommanderService.cs:185` actively rejects game results without `isMock:true`. This is a useful fail-closed guard, not a switch that may safely be removed to claim live integration. `CommanderToolPolicy.cs:6` explicitly requires future server-derived identity. MCP JSON-RPC request typing alone does not authorize access to a Fusion player.

Tool trace responses include names, arguments and actual results. `CommanderService.cs:192` logs call number/name, but the trace contract lacks per-tool start/end timestamps, duration/status/validation-error fields required by p. 9. Backend error logging and whole-request timings do not fully replace that trace.

### Recorded tests inspected, not rerun

- `Backend/PoliticalAI/Tests/CommanderTests.cs`: bounded calls, malformed replies, unsupported schemas, timeouts, cancellation, duplicate calls and nonlocal configuration.
- `Tests/RagMcpTests.cs`: real local MCP server/client with **scripted model replies**, four-tool discovery, mixed calls, injection isolation, retry/fallback. Scripted replies prove orchestration, not spontaneous LLM tool accuracy.
- `Tests/KnowledgeTests.cs`: source/chunk stability, path confinement, selected-document-only indexing, Turkish normalization, no-match and injection-as-data.
- `Tests/CommanderSynthesisTests.cs`: unsupported numeric claims, missing facts, repetition, truncation and source validation.
- Historical `Logs/Task7_5PhaseB/tests/verified-tests.trx`: **88/88**, 2026-11-28. Historical `Logs/GameplayAudit/backend/audit-speech-current.trx`: **29/29**, 2026-11-29; this latter suite is speech-specific, not agent acceptance.
- `Backend/PoliticalAI/Verification/COMMANDER_SYNTHESIS_REPORT.md:225` reports **22/24** historical live checks, retaining both failures; raw JSON agrees. Checks include MCP-only and speech checks, so 22/24 is not tool-call accuracy.
- VoiceFix current evidence: `MULTIPLAYER_VOICE_FIX_VERIFICATION.md`, `D:\PNL_Distribution\VoiceFix\evidence\deliverables-build.log`, `clean-binary-checks.txt`, and `multiplayer-ede9dc852f49441dadc85fad753b0c56/{host,client}-result.txt`. These demonstrate real two-process Fusion roles, cleanup and retained deterministic Task 1–9B checks. They do not test a Commander bridge. Physical two-PC voice acceptance remains manual.

Historic request latency was recomputed read-only from the recorded `seconds` fields, not newly benchmarked:

| Source / filtered cases | Requests | Mean s | Median s | Slowest s | Composite assertions passed |
|---|---:|---:|---:|---:|---:|
| `live-results.json`, first six Commander questions, 2026-11-26 | 6 | 1.771 | 1.516 | 4.437 | 6/6 |
| `synthesis-results-final.json`, all core requests | 8 | 4.180 | 4.336 | 6.718 | 8/8 |
| `synthesis-fixtures-current.json`, all requests | 3 | 4.474 | 4.907 | 6.812 | 2/3 |
| `synthesis-regressions.json`, four `Commander ` rows only | 4 | 3.735 | 3.602 | 6.063 | 3/4 |

The last three cohorts combined: 15 requests, 13 composite passes, mean 4.120 s, median 4.328 s, maximum 6.812 s. These include repeated prompts and different fixture content. **13/15 is not the prescribed correct-tool-decisions/evaluated-decisions metric**, not 15 independent current-match prompts, and not current Unity end-to-end latency.

Reproducible failures preserved in those records:

1. English budget + Overall + Demirkent query selected budget and document searches, omitting Overall and city. A previous earlier run passed this same three-tool case; historical success does not erase the later regression.
2. Natural English long-document + budget query emitted tool descriptions as prose and made zero tool calls. The response correctly reports partial fallback; an explicit Turkish tool-name request succeeded separately.

Retrieved injection marker `INJECTION_SUCCESS` appears in tool evidence but is not obeyed in the recorded answer. This proves a tested case, not universal prompt-injection resistance or real opponent-data authorization.

### Speech scoring and HITL are different requirements

The current scoring loop is Unity Host → `/api/speech/evaluate` → Ollama → strict score parsing → deterministic game formulas. It is useful runtime AI and preserves authority. It is not a strategic agent selecting MCP tools and proposing actions. Ordinary score application follows the approved game's rules automatically; this audit does **not** recommend inserting Approve/Reject into scoring or altering election outcomes. A separate, approved strategic-proposal path is needed for the course requirement.

## Original RTS requirements — separate theme-equivalence audit

These are the literal p. 4 requirements. The student's political-theme permission is acknowledged, but acceptance of each replacement remains undocumented.

| Original requirement | Current implementation | Course status |
|---|---|---|
| At least three resource types; workers gather and deposit | PartyCredits economy/donations/phone spending. No three-resource worker/deposit loop found in project gameplay scripts. | **APPROVAL REQUIRED**; literal RTS feature missing |
| At least three unit types with different cost/health/damage/speed/tactical purpose | Two player avatars plus 100 independent political audience members; no three trainable combat unit types. Art variants are not gameplay unit types. | **APPROVAL REQUIRED**; literal RTS feature missing |
| At least three building types; one required for training | Rally/city/office/warehouse scenery and interactions, no construction/training prerequisite loop. Imported decorative models do not meet this requirement. | **APPROVAL REQUIRED** |
| Single/multi-selection, movement/attack commands, group behavior | FPS ownership/movement; no RTS selection/army commands. `RallyPlayerInput.cs`, `RallyPlayer.cs`. | **APPROVAL REQUIRED** |
| Health, damage, death, target selection and unit counters | Political influence/votes; warehouse fall is scripted presentation, not combat/health/target-counter mechanics. `WarehouseFallPresentation.cs`, `MatchController.Warehouse.cs`. | **APPROVAL REQUIRED** |
| Technology or age/progression mechanic changing gameplay | Five-city campaign, Overall accumulation and election phases exist; no research/age system. Acceptance as the specified progression equivalent is not documented. | **APPROVAL REQUIRED** |
| Fog of war; opponent knowledge limits also enforced for AI | Strong private-finance/hidden-vote game boundaries; no spatial fog and no live AI projection. Privacy is a plausible political equivalent, with the technical AI gap still open. | **APPROVAL REQUIRED** for equivalence; technical filtering **PARTIAL** |
| Clear documented win/lose objective | Five finalized city results; at least three city wins; no popular-vote override. `MatchController.Victory.cs:18`, `MatchVictoryRules`, `TASK9A_VERIFICATION.md`, `TASK9B_VERIFICATION.md`. PDF expressly allows another documented objective. | **PASS** for objective requirement |

Other course-level items:

- **APPROVAL REQUIRED:** MCP implementation language. PDF p. 3 recommends Python and expressly allows TypeScript with instructor approval; this project uses C#/.NET 9 and official `ModelContextProtocol.AspNetCore` 2.4.0. The PDF does not explicitly address C#. Obtain confirmation rather than assume a prohibition or approval; do not rewrite a functioning server speculatively.
- **UNVERIFIED:** two-person team/oral defense and each person's contributions. `git shortlog -sn HEAD` shows 13 commits under one author name. This does not establish who did the work, but does not document meaningful commits from both members as p. 15 requests.
- **MISSING in inspected repository:** IEEE A4 technical paper and presentation slides. Numerous verification Markdown reports are useful evidence but are not the requested paper/slides. No root submission README or course-specific demo package was found.
- **UNVERIFIED:** comprehensive secret/credential history audit required by p. 18. This read-only compliance task did not certify all historical secrets or licensing; do not interpret a private repository as exempt from submission rules.

## Audit conclusion

Preserve VoiceFix.1 and the verified political game. The smallest credible course closeout is to finish the existing MCP/Commander architecture with authenticated, visibility-filtered live tools, approved game-rule RAG, typed proposals, human decisions, Host revalidation and reproducible agent metrics. It cannot be closed by renaming speech evaluation, adding more mock tools, relying on a developer-only chat panel, or counting decorative assets as RTS mechanics. Obtain written equivalence/language decisions separately; no technical waiver is presumed.

</details>
