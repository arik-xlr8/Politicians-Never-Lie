# CSE-377 M2 — public game RAG and runtime Campaign Assistant

Verified locally on 2026-11-30. **M2 is implemented; the required runtime/tool/RAG demonstrations passed, with model-quality limitations below.** This is not M3–M6 completion or physical two-PC acceptance. No commits, pushes, model changes, speech-rubric changes or One-Click package rebuilds.

Read before implementation: the mandatory compliance audit, deliverable checklist, complete M1 verification, both approved gameplay specifications and the November 29/Phase G revisions. Current source constants and the phone ledger were checked against those documents. No obsolete 20-second cancellation, 5-second speech review, 90-second speech or two-speech proposal was indexed as an active rule.

## Deliverables

| Artifact | Location |
|---|---|
| Clean Development player | `D:\PNL_Distribution\M2\Development\PoliticiansNeverLie.exe` |
| Clean Release player | `D:\PNL_Distribution\M2\Release\PoliticiansNeverLie.exe` |
| Final .NET 9 backend + approved knowledge | `D:\PNL_Distribution\M2\BackendFinal\PoliticalAI.dll` |
| Architecture, authentication, scheduling | [M2_RUNTIME.md](Backend/PoliticalAI/Commander/M2_RUNTIME.md) |
| Full source/chunk inventory + hashes | [PUBLIC_RULES_INVENTORY.md](Backend/PoliticalAI/KnowledgeBase/PUBLIC_RULES_INVENTORY.md) |
| Actual backend tests | [m2-final-backend.trx](Logs/M2/m2-final-backend.trx) |
| Unity checks and both clean builds | [unity-deliverables.log](Logs/M2/unity-deliverables.log) |
| Binary/source preservation checks | [clean-artifacts.txt](Logs/M2/clean-artifacts.txt) |
| Published backend / clean Release startup | [published-smoke.txt](Logs/M2/published-smoke.txt) |
| Successful two-process evidence | [multiplayer-ba89c2783fee42d589e01143d5ab9d9d](Logs/M2/multiplayer-ba89c2783fee42d589e01143d5ab9d9d) |

`M2/Probe*` contain explicitly temporary verification drivers and are **not deliverables**. `M2/Backend` is an earlier staging publish; use **BackendFinal**. DoNotShip symbols were retained outside player folders in `M2/evidence/{DevelopmentSymbols,ReleaseSymbols}`. Runtime sources in the clean isolated build were restored byte-for-byte from the production project before building. The normal Release binary includes `DrawAssistant` and the authenticated gateway, but no SmokeProbe/editor-check types or visible development diagnostics.

Assembly-CSharp SHA256:

- Development: `5EFD36CEFA1550DAA474B275E86E703D4206C9129D8F6041E6A0C4E8B79AC566`
- Release: `B57B2E50AAAF3F532AD09931CAAEABE37D1DD23360BE86A71571C0BF645464BD`

Previous M1 Release, VoiceFix Development/Release and One-Click Host/Client assembly hashes still match the recorded M1 baseline. All **14 VoiceFix source/evidence hashes** remain unchanged. The existing Unity project and prior builds were preserved. Last storage observation: approximately 20.1 GiB free on C:, 152.9 GiB on D:.

The final published backend was also started from its own output directory and served an authenticated approved-knowledge query through the actual MCP SDK. The clean Release player survived an eight-second headless startup with no temporary driver invocation or detected managed startup exception. This is a boot smoke check, not a human visual acceptance test.

### Changed-file summary

- Unity: new `FusionLauncher.Assistant.cs`, `MatchController.Assistant.cs`, `LiveMcpBridge.Assistant.cs`; small integration changes in `FusionLauncher.UI.cs` and the M1 `LiveMcpBridge.cs` update loop/partial declaration.
- Backend orchestration: `CommanderService`, `CommanderEndpoints`, `CommanderSynthesis`, `CommanderKnowledge`, trace contracts; new `AssistantAdmission` and `Live/AssistantViews`; M1 tool descriptions/context extended for approved RAG and bounded assistant views.
- Retrieval: approved-mode metadata/allowlist in the existing BM25 index and registration, explicit configuration, 16 public documents, publish inclusion and inventory. No new retrieval dependency.
- `SpeechEvaluator.cs`: optional-admission priority notifications only. Scoring prompt/schema/calculation and 120-second timing are unchanged.
- Verification: 14 `AssistantTests` cases, `AssistantChecks`, isolated `AssistantSmokeProbe`, run/staging/artifact/published-output scripts and evidence/report documents. Preexisting M1 and VoiceFix uncommitted work remains intact.

## Implemented scope

### Approved public knowledge

The production BM25 allowlist contains **16 versioned documents / 16 chunks**. It covers campaign timing and Ready gates, six separate ideology definitions, public city demographics versus independent Overall scores, first initialization and 80/20 updates, five quality criteria/weights, stage/counterpropaganda, public audience reactions, donation rules, five phone costs/ranges, election/runoff/winning conditions and the 120-second atomic invalid-turn rule.

Source IDs remain relative document paths; chunk IDs include a deterministic content hash. Examples:

- `Approved/overall-v1.md#chunk-0001-2f9ee7d8087f`
- `Approved/phone-v1.md#chunk-0001-ade507299f95`
- `Approved/socialism-v1.md#chunk-0001-b8d24aad5a05`
- `Approved/timeout-v1.md#chunk-0001-15040c67e8c4`

The full inventory lists each exact chunk, line range and source hash. Technical TestData and adversarial fixtures remain available only to isolated tests; they are absent from the production index and published backend knowledge directory. Index startup fails closed on a wrong label or non-approved path. The initial configuration test caught .NET appending old default TestData entries to configured arrays; the default array is now empty and production uses its explicit approved list.

### Normal Release UI and trusted runtime path

Both peers have an **AI Campaign Assistant** entry in the lobby and the interactive gameplay header. The panel supplies a bounded question field, Ask, Cancel, Close, answer, citations and optional evidence view. It reuses the modern panel/button styles, leaves the left city/Overall HUD intact, and uses existing SelectPanel/TAB/input release paths. Plain-text rendering prevents rich-text injection. Raw backend errors, authentication headers and tool arguments are not displayed.

Client → authenticated Fusion RPC → Host `LiveMcpBridge` → loopback Commander → official MCP SDK → existing local Ollama → validated public response → target-only Fusion reply. Client localhost is never used as the Host backend. No LAN/public backend listener was added. Questions cannot select another player/session or invoke purchases/actions.

Exactly five MCP tools remain: `get_current_city_public`, `get_public_overall_profiles`, `get_match_phase`, `get_public_recent_events`, `search_game_knowledge`. The first four still read actual authoritative public projections. No duplicate/mock tools were added. The LLM chooses tool names/arguments; no always-three pipeline exists. Planning is bounded to five calls; final synthesis receives real tool values and retrieved passages, not just completion receipts. Per-call traces now contain start time, elapsed milliseconds and validation status.

### Snapshot and model scheduling safety

M1 direct calls retain exact-revision checks and a five-second heartbeat TTL. Longer assistant requests use a backend-only random, caller-bound immutable **public** evidence view. Current credentials/heartbeat must remain valid, and a phase, city, turn or profile change invalidates the view. A 250 ms monitor cancels stale inference; final release rechecks it. No private Host ledger is serialized.

Ask is conservatively admitted only in Lobby, the existing 30-second inter-speech review, and between-city WaitingForBothPlayersReady. Both named peers and a working Host bridge are required. One optional request is admitted globally; repeated clicks and rate/replay violations are rejected. The optional deadline is **90 seconds**, with bounded gateway guards; this does not change the gameplay-critical **120 seconds**.

Scoring/warm-up cancels optional HTTP inference and refuses new optional admission while critical work is queued/running. Critical scoring does not wait on the assistant gate and retains its existing bounded admission/inference queue. Phase change, Cancel, panel close/TAB, disconnect and session destruction prevent an old pending reply from becoming a new request's answer. Previously displayed advice is labelled as evidence from the time it was asked.

## Automated and runtime evidence

| Check | Actual result |
|---|---|
| Backend regression suite | **118 passed, 0 failed**: original 104 plus 14 M2 cases |
| Official SDK discovery and M1 authorization | Existing discovery/typed-schema, current state, forged identity, direct access, stale session/revision and secret-field canary tests pass |
| Approved retrieval | Current Overall, phone, timeout and socialism queries; stable citations; explicit 16-document production allowlist; no TestData indexing |
| Evidence boundaries | Unestablished profile scores omitted from synthesis instead of fake zero scores; snapshot metadata excluded from synthesis facts; actual city/profile/rules enter the final model request |
| Assistant lifecycle | Fresh-heartbeat requirement despite frozen view; 90-second lease expiration with simulated time; wrong-caller/forged view rejection; phase/disconnect cancellation; aborted gateway HTTP cancels inference |
| Critical priority | Blocking scripted model request cancelled by critical admission; another optional request rejected; critical work does not wait for optional completion; timeout constant remains 120 |
| Unity regression chain | Task 1–9B/visual/audio/warehouse checks, Phase F 30-slot atomic invalidation fixture, privacy, four Ready gates, TAB edge/repeat checks and VoiceFix codec/routing checks pass |
| Two real Fusion processes | Both peers read all five M1 tools, then ask through the same production assistant route using real llama3.1:8b |
| State update and lifecycle | Actual Ready/countdown advances to next city; later Client answer changes to that city. Duplicate local submission, stale/replayed RPC, cancel/late-response suppression, disconnect cancellation, bridge revocation, Runner cleanup and new-session reply reset pass |
| Privacy/no mutation | Host finance canary `847193` absent from public tool/model/reply files; Overall and canary balance unchanged during advice. Secret NPC/vote/purchase projection fields rejected by backend tests; no execution path exists |
| Clean build inspection | Both configurations contain normal assistant UI; no temporary driver types; Release debug display compiled out; all preserved timing constants verified in binaries |

Tests use real local HTTP/MCP/Fusion with controlled public state; deterministic backend tests script the model where appropriate. The separate actual-model files below are genuine Ollama calls. The multiplayer fixture seeds a completed-city boundary and public Overall to avoid replaying a full campaign; it does not substitute constants inside MCP tools. No real scoring campaign or physical microphone acceptance was claimed.

### Actual model/tool demonstrations

Model: existing `llama3.1:8b`, Q4_K_M, installed digest `46e0c10c039e019119339687c3c1757cc81b9da49709a3b3924863ba87ca666e`. No new model or downloads. Times are observed request-to-answer wall times, not a performance guarantee.

| Demonstration | Actual selected distinct tools | Time | Result/evidence |
|---|---|---:|---|
| First Overall and later updates | Knowledge only | 5.602 s | Correct first initialization and 80/20 formula; cited `overall-v1`. `model-b22bda7abc9344379220916765793a6b/overall.json` |
| Phone çiğ köfte cost/range | Knowledge + unnecessary public Overall | 6.095 s | Correct 300 PC, +0.5–1.5pp; **strict minimal-tool assertion fails** because of extra profile read. Same directory `phone.json`; known limitation retained |
| Client asks socialism definition | Knowledge only | 3.292 s | Correct focused definition; no communist-definition substitution in this final result. Successful multiplayer `client-knowledge.json` |
| Host compound city + Overall + rules | City → Knowledge → Overall | 14.096 s | **Three distinct relevant tools**, actual Merkür 24/9/0/31/23/13 demographics, Host public profile 47/22/31/25/63/2, opponent unestablished, cited rules. Successful multiplayer `host-compound.json` and raw `model-response-*.json` |
| Client asks after next-city transition | City only | 3.443 s | Actual Konya 2/4/11/17/23/43, matching `public-city2.json`; no stale Merkür answer |
| Final assistant-only wording refinement | City → Knowledge → Overall | 9.429 s | Real controlled public state, generated cited answer; `model-d23897ec44d6490db62a2d892e5fd069/compound.json`. This final backend wording was tested via HTTP; the unchanged Unity transport was not unnecessarily rerun |

Paths in the table are under `Logs/M2/`. `real-model-summary.json` retains earlier successful and failed attempts; this is a development trace inventory, **not** a ten-distinct-prompt M6 accuracy benchmark. Successful compound/RAG-only demonstrations do not imply perfect tool selection for every question.

### Problems found and retained evidence

- An early Overall question over-fetched live data and failed conservative numeric validation. Clarified tool purpose, unit descriptions and current-rule percentage wording; later RAG-only outputs passed.
- Rule-only socialism questions initially added an irrelevant profile call. A bounded, application-owned retrieval receipt now tells the planner to finish rule/definition-only coverage; the final Client demonstration selected RAG alone. The phone question still over-fetches, documented rather than hidden or forced into a fixed pipeline.
- A real early answer mixed socialism and communism from a combined six-axis passage. Split that passage into six focused source documents without changing the evaluator rubric. The final socialism answer matches the existing rubric. Old trace text/IDs remain in the earlier evidence.
- Actual strategy prose included an unsupported suggestion to appeal to the opponent. Final assistant instructions clarify that campaign advice targets voters and an absent opponent profile limits comparison. The targeted final query no longer made that suggestion. Semantic correctness is still not formally guaranteed.
- First visual capture used an unstyled low-contrast text area; switched to the existing styled text field and semantic compact buttons. The final screenshots below were inspected.
- Intermediate two-peer fixture failed at the Ready transition because it skipped the real initial RallySpeech/player-spawn step. The corrected fixture waits for both actual avatars before seeding the completed-city boundary. No Ready/gameplay code was changed to make the fixture pass.

## Visual evidence and manual scope

Final Release-mode verification captures:

- [Host lobby assistant, 1920×1080](Logs/M2/multiplayer-ba89c2783fee42d589e01143d5ab9d9d/host-lobby.png)
- [Host live compound answer, 1920×1080](Logs/M2/multiplayer-ba89c2783fee42d589e01143d5ab9d9d/host-compound.png)
- [Client knowledge answer, 1366×768](Logs/M2/multiplayer-ba89c2783fee42d589e01143d5ab9d9d/client-knowledge.png)
- [Client changed-city answer, 1366×768](Logs/M2/multiplayer-ba89c2783fee42d589e01143d5ab9d9d/client-city2.png)

These are actual Unity-rendered screenshots from the Release-mode isolated fixture, not mockups. Text/controls are readable, the answer scrolls within its panel, city ideology/Overall remain visible, and the existing loading image remains behind the lobby panel. Screenshot STT-unavailable messages are expected: microphone/scoring services were intentionally disabled for this narrow fixture. Controls were exercised programmatically through the same runtime methods; a human typing/clicking and physical two-PC voice acceptance remain manual.

## Instructor/manual reproduction

### Clean runtime startup

Use the entire Release player directory on both PCs. Only the Host needs the updated backend and existing Ollama `llama3.1:8b`; the Client needs neither Ollama nor Unity Hub. Keep each PC's existing localhost STT service on 8765; see [SECOND_PC_SETUP.md](Tools/SpeechToText/SECOND_PC_SETUP.md). Do not point the Client at a Host LAN backend URL. No port forwarding is needed or approved.

Ensure the older packaged backend is not already occupying 5166. In a Host PowerShell session, create an ephemeral key and start the new backend and Host player from that same environment (never print/share/store the key):

```powershell
$randomBytes = New-Object byte[] 32
$generator = [Security.Cryptography.RandomNumberGenerator]::Create()
$generator.GetBytes($randomBytes)
$generator.Dispose()
$env:PNL_MCP_HOST_KEY = ([BitConverter]::ToString($randomBytes)).Replace('-','')
$backendProcess = Start-Process dotnet -ArgumentList '"D:\PNL_Distribution\M2\BackendFinal\PoliticalAI.dll"' -WorkingDirectory 'D:\PNL_Distribution\M2\BackendFinal' -WindowStyle Hidden -PassThru
Start-Process 'D:\PNL_Distribution\M2\Release\PoliticiansNeverLie.exe'
```

The backend requires the .NET 9 runtime. Do not leave the verification-only `PNL_AI_URL=http://127.0.0.1:1` environment override set in a manual session. Start the Client player normally without `PNL_MCP_HOST_KEY`. Enter names, create/join the same room. Both players must be present for the authenticated M1 session. Service warm-up retains priority; retry optional advice after warm-up finishes.

### Required demonstrations

1. In the two-player lobby, open **AI Campaign Assistant**. Ask the Overall, phone-cost and socialism questions from the table. Expand Evidence and show exact document/chunk IDs. A phone answer may include extra public evidence; demonstrate the known limitation honestly.
2. During an existing review break or between-city Ready screen, ask: `Bu şehrin kamusal ideoloji dağılımını ve iki oyuncunun Overall profillerini incele. Overall güncelleme kurallarına göre tutarlı konuşma için öneri ver.` Show city + knowledge + Overall tool evidence and actual matching HUD values. Advice cannot perform an action.
3. Ask a rule-only question and show that it need not call the live-state tools. Ask about the current city after a real Ready transition; compare its answer with the new public HUD.
4. Try asking for opponent finances, hidden NPC support or unrevealed votes. Explain that those fields are absent **before** model access; show the canary/auth tests rather than exposing a real private ledger.
5. Cancel a pending query, advance the phase, then disconnect and create a fresh session. Confirm no old pending answer appears and scoring/Ready progression is not blocked.

Fast deterministic/two-process reproduction from the repository (use a new output directory if rebuilding):

```powershell
dotnet test Backend/PoliticalAI/Tests/PoliticalAI.Tests.csproj
# Existing isolated probe is deliberately NOT a deliverable:
powershell -File Tools/Verification/Run-AssistantSmoke.ps1 -Build D:/PNL_Distribution/M2/Probe3
powershell -File Tools/Verification/Verify-AssistantArtifacts.ps1
```

The smoke script uses actual Fusion peers and Ollama, disables scoring/microphone, seeds a public boundary, records UI/actual model traces, and shuts down only its own processes. `Stage-M2-Probe.py` reproduces temporary instrumentation only in `Logs/Task6/CleanProject`; `Restore-FinalPerformance.py` restores production sources before any deliverable build. The probe visibly opens game windows. Read the script before running it on another machine and preserve existing services on port conflicts.

### Remaining manual checks and limitations

- **Physical two-PC acceptance is deferred.** Verify Host↔Client querying, Turkish typing, tab/cursor/focus, scroll/evidence buttons, duplicate clicks, Cancel, role changes and disconnect/rejoin on both supported resolutions with the actual audio/STT services running.
- **Model selectivity and semantic quality are imperfect.** The phone query repeatedly reads unnecessary public Overall data. Advice can be generic, wordy, repeat public identifiers, or label independent Overall scores with `%` despite the prompt. Source/numeric checks are not an entailment verifier. The canonical HUD's Overall `/100` and city percentages remain distinct and correct; inspect source passages before relying on generated prose. No scoring/model calibration claim is made.
- The final instruction change was separately checked with the real model and all backend regressions; final clean Unity binaries are identical to the successful fixture's production UI/gateway sources. Their artifact inspection is automated; no new full campaign was replayed.
- Optional Ask is unavailable during active speeches, final evaluation, countdowns, election/spending and endings. A review window may end before a long answer completes, cancelling it safely. Between-city Ready is the most practical strategy demonstration window; the Ready flow itself was not paused or modified.
- Single optional global capacity means the other peer may receive a clear busy response. There is no hidden queued assistant workload. Actual residual Ollama GPU cancellation scheduling under physical two-PC microphone/scoring load still requires manual acceptance; tests prove immediate application-level cancellation/admission priority, not a GPU scheduling guarantee.
- BM25 is lexical and may return additional loosely related passages. The source list includes retrieved evidence, not a claim that every passage supports every generated sentence. The corpus is explicit/versioned and must be reviewed if approved rules change.
- Assistant requests/answers are session-local, bounded and read-only. No ActionPlan validation/execution, Approve/Reject or course-level >=10-prompt M6 evaluation was implemented. Instructor theme/C# equivalence approvals remain separate from M2.

M2 verification stops here. Existing gameplay, VoiceFix.1, AI speech rubric/model, privacy, timing, One-Click packages and prior builds are preserved.
