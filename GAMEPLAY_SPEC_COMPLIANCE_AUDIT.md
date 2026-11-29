# Gameplay specification compliance audit

**Politicians Never Lie — 2026-11-29 — current uncommitted source / build 7.5F.1**

## Executive assessment

**No demonstrated gameplay regression was found in the completed Tasks 1–7 / Task 7.5 A–F scope.** Current source and focused tests support the five-city electorate, Host authority, speech rotation, counterpropaganda limit, Overall and donation formulas, private immutable votes, four Ready gates, and November 29 atomic invalidation rule. Phase D's missing city demographics and the former 20-second cancellation behavior are corrected in Phase F.

This is **not** a claim that the complete game specification is implemented or that final physical two-PC acceptance has passed. Live voice transport is unfinished; scoring semantics remain intentionally deferred; actual two-PC microphone/input/performance acceptance remains outstanding. Election night, purchases, runoff, victory and ending scenes are **PLANNED**, not regressions.

The 100-row matrix classifies **77 PASS, 0 REGRESSION, 2 PARTIAL, 2 UNVERIFIED and 19 PLANNED** requirements. Related limitations and acceptance boundaries are explained separately below.

Fresh audit checks passed: the Unity Task 1–7 / A/C/D/E/F chain, **29 focused backend cases**, and **11 STT tests**. No full Ollama campaign, Unity player build, physical microphone session or visible multiplayer session was repeated. Existing raw two-peer evidence and rendered captures were inspected rather than assumed from earlier reports.

No production gameplay, model, prompt, configuration or test source was changed. Existing uncommitted work was preserved. The 200 files in the audit's source/settings/tools snapshot are unchanged. All **309 Development + 189 Release** Phase F artifact hashes still match the recorded manifest. No commit or push was made.

## Authority, scope and classifications

Both complete specifications were read:

- [November 27 original](Political_Mayhem_Final_Gameplay_Spec.md).
- [November 29 authoritative revision](Politicians_Never_Lie_Guncel_Gameplay_Spec_2026-11-29.md). This exists at the repository root; the requested `docs/` copy is absent. November 29 overrides conflicting historical timeout/UI expectations.

Task-specific instructions were used to distinguish implementation scope from eventual game design. In particular, the original Task 6 request explicitly permits simple, bounded, deterministic, documented arithmetic where the specification supplies no exact formula, and explicitly excludes voice chat. Thus the support-strength calculation below is a documented implementation detail, not an invented newly approved formula or an unsupported regression finding.

**PASS** means inspected current source plus relevant evidence supports the stated rule; it does not imply every hardware/network condition was exercised. **REGRESSION** means a demonstrated loss/contradiction of a previously implemented rule. **PARTIAL** identifies incomplete fulfillment of the full design. **UNVERIFIED** identifies missing acceptance evidence. **PLANNED** identifies intentionally deferred functionality. Separate rows distinguish implemented behavior from physical acceptance.

## Evidence register

All paths are repository-relative. Historical evidence is explicitly identified; synthetic scores are not real-model semantic evidence.

| ID | Evidence inspected / run | Result and limits |
|---|---|---|
| E1 | **Fresh:** [Unity audit log](Logs/GameplayAudit/editor-checks.log), `RallyPhaseFChecks.RunChecks` | Source-identical isolated project `Logs/Task6/CleanProject`; no temporary probe source. Task 1–7 and A/C/D/E/F chain passed; Unity exited 0. Includes 256 city permutations / 1,280 distributions, 256 audience populations, cap edge cases, 64 five-city model simulations, eight Phase C cases, HUD/input checks, and Phase F 30-slot atomic simulation. Not a new multiplayer campaign. |
| E2 | **Fresh:** [current-source backend TRX](Logs/GameplayAudit/backend/audit-speech-current.trx), `SpeechTests` | 29 passed, zero failed/skipped; 143 ms reported test duration. Incremental compilation in isolated artifacts confirmed current source. Controlled HTTP/model responses and simulated clock; no Ollama inference. An initial no-build run also passed 29 cases. |
| E3 | **Fresh:** [STT log](Logs/GameplayAudit/stt-confirmed.txt) | 11 passed in 2.336 s; process exit 0. Existing Python 3.12 environment, actual cached Whisper Small CPU INT8 for generated silence, fake failure recognizer for recovery cases. Paired silence inference reported 0.003 / 0.006 s. This is not speech accuracy or microphone evidence. |
| E4 | **Historical Phase F:** [atomic Host log](Logs/Task7_5PhaseF/atomic-network/3e11bd2993564f30842d57c14a34154b/host-results.txt), [Client log](Logs/Task7_5PhaseF/atomic-network/3e11bd2993564f30842d57c14a34154b/client-results.txt) | Real Fusion two-process delivery, controlled evaluator records/clock: Valid, Invalid, Invalid, Valid, Valid, Invalid. Timeout and service failure discard partially completed stage results; owner-only final statuses; late/duplicate effects rejected. Continue to City 2, then actual disconnect cancels. Not an HTTP-to-Ollama campaign. |
| E5 | **Historical Phase F:** [Ready Host log](Logs/Task7_5PhaseF/ui-network/5aca37a375df4d1dab3d80de5e4a2536/host-results.txt), [Client log](Logs/Task7_5PhaseF/ui-network/5aca37a375df4d1dab3d80de5e4a2536/client-results.txt), adjacent `host-hud.txt` / `client-hud.txt` | Four Ready gates, single/duplicate/stale/foreign Ready checks, matching countdown targets, resets, five private immutable snapshots and no fifth gate. Speech boundaries are seeded by removable fixtures; not 30 real evaluations. HUD driver invokes production methods and inspects cursor/input state, not physical OS keypresses. |
| E6 | **Historical Phase F, captures re-inspected in audit:** [1366×768 Client HUD](Logs/Task7_5PhaseF/release-ui/8ebcccd2bd5b4b4fb196175586706668/client-hud.png), [1920×1080 Host Overall](Logs/Task7_5PhaseF/release-ui/8ebcccd2bd5b4b4fb196175586706668/host-overall.png), adjacent HUD logs | Readable permanent left list: 44/4/12/24/10/6 = 100%; same public city data with panel closed/open and different roles. Crowd visible; no vote shares/finances exposed. Captures are instrumented Release verification players, visibly labelled with fixture data; they are not evidence of real speech or shipped fixture content. |
| E7 | **Fresh preservation check:** [preservation.json](Logs/GameplayAudit/preservation.json), [source-before.json](Logs/GameplayAudit/source-before.json); historical [build manifest](Logs/Task7_5PhaseF/build-artifacts.json), [clean binary checks](Logs/Task7_5PhaseF/clean-build-checks.txt) | Zero source snapshot changes, zero mismatches across all 498 delivered files. Current `Assets/Game` C# matched the clean clone before checks. Historical binary inspection excludes temporary drivers/Editor checkers from both deliverables; Development diagnostics are absent from Release. No new player build. |
| E8 | **Historical Task 7:** [corrected movement/transcript Host log](Logs/Task7/legacy-focused/73742d7e197849ce8ce06198f82c0d44/host-results.txt), [Client log](Logs/Task7/legacy-focused/73742d7e197849ce8ce06198f82c0d44/client-results.txt) | Six-slot movement/role freeze, transcript attribution/validation, three speeches each and cleanup passed. The earlier `legacy-regression/6bb1...` run failed an obsolete final-checkpoint assertion; it is not counted as a pass. Corrected `legacy-focused` evidence supersedes that fixture assertion, not a production rule. Current movement/transcript source was separately inspected. |
| E9 | **Historical:** [Phase B report](TASK7_5_PHASE_B_VERIFICATION.md), [Qwen acceptance](QWEN3_MINIMAL_ACCEPTANCE.md); current `SpeechRubric`, `SpeechEvaluator`, `AIManager` | Semantic accuracy remains unresolved/deferred. `llama3.1:8b` is still required by backend, Unity readiness and result parsing. No model comparison or rubric change in this audit. |

The initial STT PowerShell pipeline represented unittest's normal stderr as a `NativeCommandError` despite all tests reporting OK. A subprocess-captured confirmation recorded the actual exit code 0 (E3). The deliberately injected `STT failed: RuntimeError` is the recovery test, not an unexplained runtime failure. Unity emitted a Fusion Editor custom-dependency scheduling warning during import, then completed successfully; no gameplay failure was inferred from it.

## Current source map

The matrix uses these short references; each resolves to a current source file and the relevant mechanisms, not just comments.

| Ref | Source and critical functions |
|---|---|
| CITY | [MatchCityData.cs](Assets/Game/Scripts/Networking/MatchCityData.cs): `Population`, `Generate`, `TotalPercent`. |
| MATCH | [MatchController.cs](Assets/Game/Scripts/Networking/MatchController.cs): `FixedUpdateNetwork`, `RefreshRoster`, `RPC_SetReady`, `BeginSpeech`, `RPC_EndSpeech`, `FinishSpeech`, `AcknowledgeEvaluation`, `TryInvalidateTurn`, `AdvanceAfterEvaluation`, `CancelMatch`, transcript RPCs. |
| CAMP | [MatchController.Campaign.cs](Assets/Game/Scripts/Networking/MatchController.Campaign.cs): `BeginCity`, `CompleteCampaignCity`, `AdvanceCampaign`, `RPC_CityReady`, `StartCityReadyCountdown`, readiness reset. |
| POP | [RallyAudienceState.cs](Assets/Game/Scripts/Networking/RallyAudienceState.cs): constructor, `PreviewTurn`, `ApplySegment`, `CompleteStage`, `Support`, `Choice`, `Lock`; `RallyPoliticalProgress`, `RallyCityVoteSnapshot`. |
| HOST | [MatchController.Audience.cs](Assets/Game/Scripts/Networking/MatchController.Audience.cs): `CreateAudience`, `CaptureCounterEndpoints`, `IsAudienceRecord`, `OnAudienceSegment`, `CommitAudienceTurn`, `DiscardAudienceTurn`, `RPC_OwnDonation`, `LockAudienceVotes`. |
| DRAW | [RallyCrowdRenderer.cs](Assets/Game/Scripts/Networking/RallyCrowdRenderer.cs): `LateUpdate`, procedural poses, four instanced draws. |
| MOVE | [RallyPlayer.cs](Assets/Game/Scripts/Networking/RallyPlayer.cs): `FixedUpdateNetwork`, `PositionForRole`; [RallyArena.cs](Assets/Game/Scripts/Networking/RallyArena.cs): `ConstrainPosition`; [RallyPlayerSpawner.cs](Assets/Game/Scripts/Networking/RallyPlayerSpawner.cs): Host-only spawn/role positioning. |
| INPUT | [FusionLauncher.cs](Assets/Game/Scripts/Networking/FusionLauncher.cs): `StartConnection`, `ConsumeTabPress`, `ToggleInteractiveUI`, `EnterGameplayInput`, `ReleaseGameplayInput`, `OnInput`, shutdown/disconnect callbacks. |
| HUD | [FusionLauncher.UI.cs](Assets/Game/Scripts/Networking/FusionLauncher.UI.cs): `DrawCityProfile`, `CityPercentage`, `ActionButton`, `DrawCityGate`, `DrawPublicOverall`, owner results/economy/summary, `DrawDebugPanel`. |
| VIEW | [MatchController.AI.cs](Assets/Game/Scripts/Networking/MatchController.AI.cs): `SendEvaluationView`, `RPC_PrivateEvaluationView`, `RememberOwnEvaluation`. |
| AI | [AIManager.cs](Assets/Game/Scripts/AI/AIManager.cs): `Update`, `Enqueue`, `IsCurrent`, `FinalsSucceeded`, `Evaluate`, `Fail`, `Warmup`, `RetireCity`; [RallyEvaluationData.cs](Assets/Game/Scripts/AI/RallyEvaluationData.cs): strict `Parse`, `ReadyLatency`, `TryApply`, absent-score display. |
| API | [SpeechEvaluator.cs](Backend/PoliticalAI/Speech/SpeechEvaluator.cs): `EvaluateAsync`, result parsing, `WarmupAsync`; [SpeechEndpoints.cs](Backend/PoliticalAI/Speech/SpeechEndpoints.cs); [SpeechRubric.cs](Backend/PoliticalAI/Speech/SpeechRubric.cs). |
| MIC | [RallyMicrophone.cs](Assets/Game/Scripts/Speech/RallyMicrophone.cs): local `Begin`, segment queue, transcription coroutine, hardware stop/discard; [TranscriptAudio.cs](Assets/Game/Scripts/Speech/TranscriptAudio.cs): `SelectWords`, in-memory WAV. |
| TEXT | [RallyTranscriptLedger.cs](Assets/Game/Scripts/Speech/RallyTranscriptLedger.cs): identity/role/order/part validation, `Close`, `Seal`, `Expire`, ordered transcript assembly. |
| STT | [server.py](Tools/SpeechToText/server.py): `decode_wav`, `Recognizer`, bounded handler; [Start-Stt.ps1](Tools/SpeechToText/Start-Stt.ps1), [second-PC setup](Tools/SpeechToText/SECOND_PC_SETUP.md). |

## Requirement-by-requirement matrix

### Cities and electorate

| ID | Requirement | Status | Current implementation and evidence |
|---|---|---|---|
| C01 | Exactly five randomly ordered, nonrepeating cities | PASS | CITY `Generate`: Fisher–Yates permutation; MATCH generates once on Host. E1 city tests and E5 five distinct boundaries. |
| C02 | İzmir 150,000 | PASS | CITY `Population` fixed mapping; E1 plus direct mapping inspection. |
| C03 | Konya 120,000 | PASS | Same mapping/test. |
| C04 | Silivri 90,000 | PASS | Same mapping/test. |
| C05 | Erzincan 75,000 | PASS | Same mapping/test. |
| C06 | Merkür 60,000; campaign total 495,000 | PASS | Same mapping; E1 campaign population conservation. |
| C07 | Six percentages generated separately for each city/match | PASS | CITY randomized integer partition; fresh Host generation for each match. E1 1,280 distributions; no static city ideology preset. |
| C08 | Percentages exactly total 100; no forced dominant axis | PASS | CITY five distinct partition separators; nonnegative six-way total. No dominant-axis balancing step. E1. Zero percentages and ties are allowed. |
| C09 | 100 visible NPCs in every rally | PASS | POP count 100; DRAW renders 100 entries when city active. E1 population/renderer checks, E6 visible crowd. This means 100 rendered audience members, not that all are simultaneously inside an FPS camera's field of view. |
| C10 | Hidden individual six-axis profiles represent city distribution | PASS | POP seed-shuffled profiles, bounded paired transfers preserve exact column totals and row totals. E1 deterministic population tests. Private state only; HOST publishes animation codes. |
| C11 | Left public distribution during preparation/rally, independent of panels | PASS | HUD `DrawCityProfile` reads `Cities[CurrentCityIndex]` before secondary-panel selection; E1 maps all six fields directly, E5/E6 captures. No new demographic values. |
| C12 | Demographics do not disclose candidate support | PASS | CITY/HUD use public demographics only; POP support/choices and HOST snapshots are not consulted. E1 network-field checks and E5/E6 private-display evidence. |

### Speech, movement, multiplayer and STT

| ID | Requirement | Status | Current implementation and evidence |
|---|---|---|---|
| M01 | Two players, Fusion Host Mode | PASS | INPUT Create/Join selects Host/Client, capacity 2; MATCH roster guards; Host-only spawn/state changes. E1/E4/E5. |
| M02 | Both initially Ready, then synchronized five seconds | PASS | MATCH lobby gate requires both flags, two active peers and AI ready; shared TickTimer. E4 blocked lobby; E5 Host ticks 498→818 at 64 Hz. |
| M03 | Fifteen-second preparation for each city | PASS | CAMP `BeginCity` sets shared 15 s timer. E1/E5; e.g. ticks 4218→5178. |
| M04 | Random first speaker independently per city | PASS | CAMP uses Host campaign RNG `Next(2)` per city, retains public `CityFirstSpeakers`. E1 plus source inspection. Random outcomes may repeat; no forced alternation across cities. |
| M05 | Six alternating slots, three stage speeches each | PASS | MATCH `SpeechesPerCity=6`, `OtherPlayer` on transition; E1 64 campaigns, E4 six outcomes, E8 six-slot multiplayer. Invalid slots still count. |
| M06 | Maximum 60 seconds, authorized early end | PASS | MATCH authoritative speech deadline; authenticated speaker-only `RPC_EndSpeech` with current city/index/tick. E1/E8. |
| M07 | End Speech ends both simultaneous activities | PASS | Both roles share `SpeechWindowOpen`; `FinishSpeech` closes the common ledger/window. MIC stops hardware and flushes tail; E1 transcript close/early-flush tests, E8. |
| M08 | Five-second switch and automatic role placement | PASS | MATCH transition timer; MOVE Host positioning for both players. E4 320 ticks between transition and next speech; E8 swaps/freeze. Final city slot instead enters the existing ten-second summary. |
| M09 | Speaker confined to stage | PASS | MOVE authoritative bounds: x ±5.7, z 5.3–10.7, stage floor recovery; E1 extreme-position tests/E8 movement. |
| M10 | Counter confined to audience; no stage access | PASS | MOVE audience bounds x ±11.6, z −11.6–4.1 and floor recovery; E1/E8. No sabotage/combat gameplay added. |
| M11 | Counter activity up to shared 60 s; no individual NPC dialogue | PASS | MATCH common window; MIC records continuously within it; POP per-segment radius calculation. E1/source. No dialogue interaction mechanic. |
| M12 | Independent local capture/STT architecture on each PC | PASS | Each launcher owns its recorder; MIC calls loopback STT; STT default port 8765, Small/CPU INT8/Python 3.12. No shared microphone stream or audio RPC. E1/E3. |
| M13 | Real simultaneous speech on two physical PCs | UNVERIFIED | Architecture supports it; E3 uses generated silence and E4/E5 synthetic speech data. Historical user microphone success is not current two-PC acceptance. Checklist below required. |
| M14 | Microphone-only speech; no typed gameplay mechanic | PASS | Default/Release HUD contains no speech text entry. TEXT accepts local STT text under authenticated identity. Legacy diagnostic panels/test fixtures are not wired as gameplay speech entry. E1/E7. A modified client can still forge its own transcript; see security limits. |
| M15 | Approximately 15-second segments, correct identity/order, no raw audio over Fusion | PASS | MIC 15 s windows with overlap; TEXT bounds/sequence/role checks; AI deduplicates per player/segment. E1 includes malformed/duplicate/stale submissions and short final intervals. WAV stays local HTTP/in-memory. |
| M16 | Mic errors do not stop speech timer; early end/role change/disconnect cleanup | PASS | MATCH timer independent of MIC; errors seal explicit failed stream; MIC abort/discard clears queued/in-flight data. E1 eight Phase C checks/E3 failure recovery. Final transcript failure can invalidate the atomic slot, not cancel the match. |
| M17 | Four between-city Ready gates; both explicit; statuses shown | PASS | CAMP validates sender/session/completed city/phase, sets only caller's flag; HUD renders both. E5 all four gates and single-player waiting. |
| M18 | Host progression; duplicate/stale/foreign Ready rejected; 3 s countdown/reset | PASS | CAMP Host-only countdown, `CanReadyForNextCity`, `ResetCityReady`; E1/E5. Both peers share deadlines 4218, 6229, 8243, 10254 in E5. |
| M19 | City 5 ends at ElectionNightPending; no fifth Ready gate | PASS | CAMP boundary requires five locks and retires evaluator; E1/E5. No winner/election fabricated. |
| M20 | Full specified speech audibility (stage loudspeaker / 6 m voice) | PARTIAL | Influence routing is implemented (N04), but MIC/STT is not voice transport. No gameplay voice playback/routing is present in INPUT/MIC/DRAW or package wiring. Task 6 explicitly deferred voice chat; this is unfinished full-design coverage, not a regression introduced by Phase D/F. |

### NPC reactions and actual political influence

| ID | Requirement | Status | Current implementation and evidence |
|---|---|---|---|
| N01 | Reaction = 50% current ideological affinity + 50% quality | PASS | POP `ApplySegment` applies exact blend separately per NPC for stage and counter. Overall is not substituted into the reaction formula. E1 threshold/response tests. |
| N02 | Boo below 40; neutral 40–below 60; cheer 60–100 | PASS | POP `Reaction`; E1 39.999 / 40 / 59.999 / 60 boundary cases. Continuous affinity is not prematurely rounded. |
| N03 | Approximately 15 s assessment; at most one contribution per segment; retain previous response while waiting | PASS | AI dedup + POP `applied` keys; HOST only changes visuals on accepted segment or explicit invalidation/city reset. DRAW animates continuously. E1 duplicates; current source inspected. First-speaker intermission neutral presentation remains as specified. Inference completion is not guaranteed every 15 s. |
| N04 | Counter influence only within 6 m at segment end | PASS | HOST captures authoritative endpoint at 15/30/45/60 s or early tail; POP compares squared distance ≤36. E1 6.000 accepted / 6.001 excluded / absent position no influence. |
| N05 | Both stage and counter change actual allegiance | PASS | POP stage/counter arrays feed `Support` and `Choice`, not just DRAW. E1 vote/counter/locked-state tests; exact formulas below. |
| N06 | Repeated valid counter decay 1, .5, .25, .125… per player/NPC/city | PASS | POP increments exposure for each accepted in-radius segment and uses `.5^exposure`. E1 first through fourth, neutral/boo, duplicate and outside-radius cases. Reset on new city only. |
| N07 | +10pp maximum per player across all three counter turns | PASS | POP limits positive contribution to ten distinct NPC recipients across city lifetime; 100 equal-weight voters means ≤10pp possible change. E1 compares actual choices with that player's counter omitted, including near ties/saturation. Not a visual-only or summed-strength approximation. |
| N08 | Both players may affect same NPCs | PASS | Separate `[player,npc]` arrays and recipient sets; E1 overlapping persuasion. |
| N09 | Invalid slot consumes no lasting counter budget or exposure | PASS | POP deep preview copies; HOST discard, commit only after both finals. E1 state fingerprints/E4 partial-stage failure. |
| N10 | Stationary NPCs with rotation/cheer/boo/neutral animations | PASS | DRAW fixed POP positions, procedural head/body/arm movement; radius-limited turn toward counter then stage. E1/source/E6 rendered presence. Audio cheering/voice is not established by these visual checks. |
| N11 | Host authority over profiles, influence, allegiance, votes | PASS | HOST state-authority gates, validated evaluator-record membership/identity, private POP state; clients receive visual bytes/public Overall only. E1/E4/E5. |
| N12 | No second counter/Overall/speech bonus during election count | PLANNED | Current `Lock` snapshots already include all rally effects once; no election-count implementation exists yet. Rally-side dedup passes, but future absence of a second bonus cannot be verified before Task 8 is written. Must consume locked bases, not replay rally effects. |

### Evaluation, Overall and economy

| ID | Requirement | Status | Current implementation and evidence |
|---|---|---|---|
| O01 | Six independent 0–100 ideology axes | PASS | API and AI strict integer bounds for six existing fields; POP uses each independently, no sum-to-100 normalization of player scores. E1/E2. |
| O02 | No default six Overall values of 50 | PASS | POP progress starts unestablished/zero; HUD says Not established. Neutral **NPC support strength** 50 is separate, not an Overall initialization. E1. |
| O03 | First valid stage directly initializes Overall | PASS | POP `CompleteStage`, established flag false branch; HOST commits only accepted complete atomic turn. E1. |
| O04 | Later valid stages update .8 previous + .2 new per axis | PASS | POP exact formula; campaign-shared progress. E1 64 multi-city simulations and direct examples. |
| O05 | Counter finals cannot update Overall or pay stage donations | PASS | HOST commit selects Speaker final; counter only contributes segment support. E1/E4. |
| O06 | Consistency included once; no separate hidden contradiction multiplier | PASS | API effectiveness weights quality criteria 25/25/20/20/10; POP uses quality, not a second consistency factor. E1 quality-80/affinity-100 case yields support 90 and donation 850; E2 aggregate validation. |
| O07 | Reliable political interpretation / fair consistency reasoning | PARTIAL | Phase B semantic failures remain deferred (E9); strict JSON does not establish meaningful ideology/reasons. Current no-history instructions do not invent prior speech, but Llama's compliance remains imperfect. Not a newly discovered gameplay-formula regression. |
| O08 | Stage donation 0–1000, 50% quality / 50% audience support | PASS | POP `round(5*(quality + meanSupport))`, clamped 0–1000; mean personal strength, not binary votes. This documented unspecified arithmetic is discussed below. E1. |
| O09 | Award once per valid stage; no fabricated/silence score | PASS | POP city/speech paid set + local dedup; empty final has no numeric score/zero earned and does not establish Overall; invalid slot never calls commit. E1/E4. |
| O10 | Credits persist across cities; ≤15,000 theoretical per player | PASS | CAMP shared progress; POP balances/paid history; E1 30 stages/15 each and bound checks. |
| O11 | No spending during rallies | PASS | HUD read-only economy; no purchase endpoint/RPC/gameplay mutation exists. Source inspection and E1 balance paths. Purchases are planned. |
| O12 | Opponent money private | PASS | HOST balances private; `[RpcTarget]` donation owner, validated identity/speaker and receipt chain. HUD only own receipts/balance. E1 reflection/E5 private display. |
| O13 | Both PUBLIC Overall profiles visible | PASS | HOST two public structs; HUD `DrawPublicOverall`, six axes each. E1/E6. Reasons shown are own latest stage explanations, labelled as such, not fabricated explanations of accumulated Overall. |
| O14 | Existing model, schema and scoring contracts preserved | PASS | API model `llama3.1:8b`; AI readiness/parser require it; strict matching identity/finality, reasons and weighted score. E1/E2. No model/rubric edits during audit. |

### November 29 UI and failure rules

| ID | Requirement | Status | Current implementation and evidence |
|---|---|---|---|
| F01 | Permanent left public list; no FPS-entry button | PASS | HUD direct city card; INPUT explicit Tab capture; default HUD removes mandatory Enter FPS Mode. E1/E6. |
| F02 | Tab opens interaction/unlocks/shows cursor, second press closes/captures FPS | PASS | INPUT toggle clears panels/debug and movement/look; capture only during authorized rally. E1 edge detector, E5 method/cursor checks both peers. In lobby/prep/summary/Ready, cursor stays free because FPS control is unauthorized. |
| F03 | Held/repeated Tab does not toggle repeatedly | PASS | INPUT rising-edge detector plus IMGUI Tab-event consumption; E1 press/hold/release/press assertions. |
| F04 | No accidental movement/actions when interacting; Ready/End still authorized | PASS | INPUT `OnInput` requires capture, focus, current phase/tick and frame after toggle; HUD buttons disabled while captured/on toggle frame; MATCH/CAMP still validate RPC source. E1/E5/E8. |
| F05 | Physical keyboard/mouse behavior at all phases and both resolutions | UNVERIFIED | E5 invokes methods, E6 renders static frames. Focus loss, keyboard activation, physical held keys and actual feel on two PCs still require checklist acceptance. |
| F06 | Critical deadline 120 s INCLUDING queued wait | PASS | AI RequestedAt set at enqueue; queued/running watchdog and response guard; API TimeProvider/CTS starts before inference semaphore. E1/E2. Per critical request, not a 120-second total campaign/whole-turn budget. |
| F07 | Valid near-deadline response succeeds; exact deadline expires | PASS | E1 119/119.99 accepted, 120/120.01 rejected; E2 119/119.999 accepted, 120/120.001 rejected; queued pair can complete at 119.99 without resetting wait. Strictly **before** deadline is success. |
| F08 | AI timeout/failure does not cancel match; invalidates one slot | PASS | AI `Fail` → MATCH `TryInvalidateTurn` with exact ticket; public SlotOutcome Invalid. E4 timeouts on slots 2/6, service failure on 3; no CancelMatch path for these failures. |
| F09 | Stage/counter slot atomic: no lasting Overall/donation/influence/budget | PASS | POP preview; HOST commits only after both finals; discard restores permanent visuals/state. E1 20 valid + 10 invalid across 5 cities, complete state fingerprints; E4 stage final already complete before counter failure. |
| F10 | No fabricated/substitute score; clear timeout message | PASS | Invalid record clears Result; view absent-score sentinel −1 is not numeric score zero; HUD labels SKIPPED / INVALID. AI exact message: “AI değerlendirmesi zaman aşımına uğradı — bu tur etkisiz.” E1/E4. |
| F11 | Late/stale/duplicate result cannot change later turn/city | PASS | AI record reference + full identity/current Pending checks, `TryApply` running/deadline guard; MATCH ticket/phase/outcome checks; POP dedup/locked guards. E1/E2/E4. |
| F12 | Consume failed slot, five-second transition, eventual full campaign | PASS | MATCH invalid path advances same index sequence; last slot uses normal summary. E4 six-slot real Fusion continuation; E1 five-city 30-slot model and E5 four gates. No claim of a new full 30-slot network failure campaign. |
| F13 | Player disconnect still cancels with no winner | PASS | MATCH roster + INPUT callbacks, no migration/reconnection win. E4/E5 actual disconnect; E8 cleanup. |
| F14 | Lobby warmup/service failure blocks start with retry | PASS | AI readiness validates model/deadline/latency; MATCH both Ready alone insufficient; HUD retry feedback. E4 blocked lobby; E2 validation/cancellation. Old 20 s backend readiness is rejected, not silently accepted. |
| F15 | Failures bounded; no indefinite evaluation wait | PASS | AI local watchdog, API timeout including queue, STT HTTP/delivery expiry; failed final transcript invalidates slot. E1/E2/E3/E4. Process suspension/OS freeze cannot be eliminated by application timers; no physical stress certification claimed. |

### Votes, persistence and privacy

| ID | Requirement | Status | Current implementation and evidence |
|---|---|---|---|
| V01 | Each NPC votes A or B, no abstention | PASS | POP `Choice` compares support; seeded per-NPC tie choice. E1 all 100 choices valid. |
| V02 | 100 choices represent full population; correct scaling | PASS | POP snapshot uses `population * firstNPCs / 100`, remainder to other player. All approved populations divisible by 100; no rounding drift. E1 495,000 conservation. |
| V03 | Votes based on actual support, not rendered reaction counts | PASS | POP `Choice`/`Lock` reads support strength; DRAW cannot create vote state. E1 cap/choice tests and direct source tracing. See exact support arithmetic below. |
| V04 | Lock after all six slots/final outcomes | PASS | CAMP final boundary calls HOST lock; critical failure counts as resolved Invalid. E1/E4 final invalid slot still locks previous successful state. |
| V05 | Locked results immutable across later cities | PASS | POP lock idempotent, private cloned allegiance array/readonly totals; CAMP creates new audience but retains dictionary. E1 old locks unchanged; E5 five snapshots. |
| V06 | Five independent private city snapshots | PASS | HOST dictionary keyed by city index; CAMP requires five at final boundary. E1/E5. No Networked snapshot field. |
| V07 | No secret vote shares, individual profile/allegiance or opponent balance sent to clients | PASS | HOST private fields; replicated city demographics, animation bytes, public Overall, timing/roles/readiness/slot validity only; VIEW/receipt RPC owner targeting. E1/E5. Trusted Host exception explained below. |
| V08 | Summary only own stage scores/donations and permitted public information | PASS | HUD `DrawOwnCitySummary` reads own receipts and public outcomes, displays three owned slots, distinguishes invalid/silence. E1/E5. |
| V09 | No duplicate rally bonuses | PASS | POP segment dedup, stage replacement rather than additive replay, one final donation/Overall, one snapshot. E1/E4. Future election count must retain this property (N12). |

### Approved election-night / final requirements, intentionally unfinished

For these rows, **source boundary** is CAMP `AdvanceCampaign` → `ElectionNightPending`, HUD's boundary message, and POP's private locked snapshots. There is no corresponding gameplay implementation/test yet; the existing generic Commander tools are not evidence of election integration. These are **not Task 7.5 regressions**.

| ID | Approved requirement | Status | Required future implementation / evidence |
|---|---|---|---|
| P01 | Count five cities sequentially | PLANNED | Host election state machine consuming retained snapshots. |
| P02 | 30 s progressive count per city; true pre-spending ratio at end | PLANNED | Authoritative count/reveal timing, plausible interim presentation. |
| P03 | 15 s confidential phone phase; lock then apply simultaneous effects | PLANNED | Host deadline and confidential submissions; reveal final city winner afterward. |
| P04 | Çiğ köfte: 300 PC, +0.5–1.5pp | PLANNED | One purchase per player/city, Host validated. |
| P05 | Tea: 500 PC, +1–2pp | PLANNED | Same. |
| P06 | Akbil: 800 PC, +1.5–3pp | PLANNED | Same. |
| P07 | Bus: 1,200 PC, +2–3.5pp | PLANNED | Same. |
| P08 | Oil: 2,000 PC, +3–5pp | PLANNED | Same. |
| P09 | Exactly five options; each once; all cost 4,800 PC | PLANNED | Purchase deduplication and balance/price tests. |
| P10 | Net spending advantage ≤10pp/player/city | PLANNED | Distinct from rally counter cap; seeded Host effects, combined transfer, bounded shares and integer population conservation. |
| P11 | Secret balances/selections; legitimate Host-authorized spending | PLANNED | Current balances remain private; no spending protocol exists. Must not globally serialize purchases or money. |
| P12 | Exact tied city → two separate 30 s runoff speeches | PLANNED | Separate tied-city phase, no endless repetition. |
| P13 | Runoff 50% quality + 50% city ideological fit; deterministic final tie | PLANNED | Then city-rally average quality, then Host-seeded draw if still equal. |
| P14 | At least three of five cities wins; not total population | PLANNED | No winner currently declared; retain city-majority rule. |
| P15 | 60 s winner balcony speech, universal cheers, no AI/vote effect | PLANNED | Separate unscored finale phase. |
| P16 | Interactive comedic warehouse finale, non-graphic | PLANNED | FPS theatrical action/ending; no extra competitive advantage. |
| P17 | Normal election-room voice chat, no Overall/vote influence | PLANNED | Actual voice transport and phase routing, distinct from local STT. |
| P18 | Disconnect cancels during future election/final scenes | PLANNED | Existing campaign disconnect cancellation passes (F13); must be tested again once future states/scenes exist. |

## Exact influence, donation and vote calculations

This distinction matters: **reaction**, **personal support strength** and **binary vote share** are different values.

1. **Profiles:** 100 hidden six-component integer vectors, each summing to 100. Their column totals equal `100 × city percentage`; dominant counts also reflect the distribution. Seeded paired exchanges introduce minority opinions without changing totals. A private seed controls individual arrangement/ties; city demographics remain public.
2. **Affinity:** for NPC `n`, `A = Σ(profile[n,axis] × currentSpeech[axis]) / 100`. Player ideology axes are independent, so they need not sum to 100. With profiles summing to 100 and each score bounded, affinity stays in 0–100.
3. **Reaction:** `R = .5*A + .5*quality`; `<40` boo, `<60` neutral, otherwise cheer. This is the specified exact 50/50 reaction calculation. Stage segments reach every NPC. Counter segments only reach the captured six-meter set. Pending inference does not invent a new reaction.
4. **Stage strength:** `.5*quality + .25*A + .25*OverallAffinity`. Before Overall exists, the current affinity is used as its fallback. At successful final commit the current speech updates Overall first, then stage strength is recalculated with that updated Overall. This **replaces** that player's prior stage strength; earlier speeches persist through Overall, accumulated donations and counter history, not additive stage bonuses. This arithmetic was documented in Task 6 under its authorization for unspecified deterministic details. It is **not** the NPC reaction formula.
5. **Counter strength:** for each valid in-radius evaluation with reaction `R>50`, add `(R−50)/5 × .5^k`, where `k` is the number of that player's earlier accepted exposures to that NPC in this city. Neutral/boo accepted exposures also advance `k`, even when adding zero. Duplicate, outside-radius and missing-position submissions do not increment that NPC's exposure. A skipped turn's preview exposures are discarded. Neither weak speeches nor criticism automatically produce a numeric negative influence multiplier here; scoring quality/affinity and the opponent's strength determine the result.
6. **Hard cap:** only the first ten distinct eligible NPCs may ever receive one player's positive counter strength in that city. The recipient set survives all three counter turns. All other NPCs' choices are independent of that player's counter term. Removing that term can therefore change at most ten of the 100 choices: **at most +10 percentage points of candidate vote share**. It is not a ten-point bound on the two-candidate margin (which changes twice as fast). The maximum strength geometric sum is bounded by 20 per recipient; saturation is independently clamped by `Support`.
7. **Conservatism:** the cap can underuse the permitted advantage: ten recipients can be reserved even if few actually flip, and ascending NPC iteration selects recipients when a segment covers more than ten. This satisfies the approved maximum but does not promise optimal target selection or guaranteed +10pp. Both players have independent sets and may overlap. New cities reset counter/exposure state; old snapshots never change.
8. **Support / donations:** `S = min(100, stageStrength + counterStrength)`. Donation is `clamp(roundAwayFromZero(5*(quality + mean(S))), 0, 1000)`. This is 50% quality / 50% personal audience strength scaled to 1,000. It is not 50% **binary city vote share**. The latter would leak exact private votes from the known donation and quality. The choice of mean strength was explicitly documented previously; no exact support-to-strength conversion was specified in the authoritative documents.
9. **Overall and consistency:** first valid stage assigns its six axes directly; later ones use 80/20. Political consistency is 20% of the existing quality aggregate. There is no additional hidden consistency multiplier, artificial opposing-axis subtraction or election bonus. Counter finals never call the stage update/payment path.
10. **Votes:** compare the two support strengths; a difference below `0.000001` uses a stable seeded tie choice. One NPC contributes 1% of its city. Snapshot copies its 100 choices and stores scaled integer totals. Neither public reaction codes nor later city calculations are inputs to an already locked snapshot.

Fresh E1 checks exercise radius boundaries, positive and zero-benefit exposures, duplicate rejection, both players, whole-crowd movement, saturated and near-tied support, omission of one player's counter term, locks and duplicate awards. They demonstrate the cap in **actual choices**, not merely in a displayed meter. They do not certify that the political content assigned by Llama is semantically correct.

## Atomic invalidation and race analysis

- `BeginSpeech` makes a private audience preview. Segment evaluations can change preview support/reactions, but not campaign Overall, balances or locked votes. Public animations may temporarily reflect a preview.
- The Host only commits when the ledger is ready, both role finals succeeded and the current evaluation ticket still matches. Only the stage final initializes/updates Overall and pays its receipt; preview counter changes become permanent in the same commit.
- On critical timeout or malformed/unavailable evaluation, the Host sets that one slot Invalid, drops the preview, restores permanent visuals, aborts outstanding requests and publishes owner-specific Invalid results without scores. It does not update prior-speech context with the failed turn.
- Queue time is included independently at the Host and backend. At exactly 120 seconds, expiry wins. Both stale success application and repeated acknowledgement/invalidation are guarded by status, phase, identity and record membership.
- In E4, timeout/service failure **after a stage final was already available** still left permanent effects unchanged. Host ticks 1849→2169 establish the ordinary five-second switch; final-invalid summary ticks 4115→4755 establish ten seconds. E1 covers five-city model accounting with 10 invalid slots, and E5 separately covers network Ready/snapshot persistence.
- Whole-slot wait can exceed 120 seconds when successive valid segment/final requests each complete inside their own deadline; November 29 specifies a **critical request** deadline. STT acquisition/HTTP and final transcript delivery have separate bounds. This must not be misreported as a two-minute maximum wall-clock speech-to-transition duration.
- An old diagnostic `Tools/Verification/ProbeSpeechReview.py` still uses a 20-second exploratory HTTP timeout. It is not loaded by gameplay or the current timeout regression path. Historical reports/builds retain their historical 20-second rule. Current critical Unity/backend paths and focused assertions use 120; legacy timeout smoke mode directs users to the Phase F simulated test.

## Regressions, partial coverage and unresolved verification

**Demonstrated current regressions: none found.** No production fix was applied. This conclusion is limited to inspected source and listed evidence, not a proof against all possible network/hardware races.

| Finding | Classification / impact | Required next action |
|---|---|---|
| Full voice audibility absent | PARTIAL full-design coverage, explicitly outside earlier implementation scope. Correct proximity influence/STT must not be advertised as implemented voice chat. | Keep tracked for an explicitly scoped voice integration task. Preserve stage-wide versus six-meter routing and separate election-room unscored chat. No implementation in this audit. |
| Political meaning/reasons remain inconsistent on known fixtures | PARTIAL, intentionally deferred Phase B; potential fairness limitation, not a broken 80/20/donation formula. | Retain model/rubric as instructed. Do not call semantic calibration complete or treat structurally valid JSON as proof of political accuracy. |
| Actual two-PC microphone, latency, input feel and service contention | UNVERIFIED on current Phase F release | Run checklist below; record real text, timings, hardware, network and failures. Previous user mic success does not cover the current full two-PC configuration. |
| Unusual DPI/aspect ratios and transient phase-change layout | UNVERIFIED beyond inspected 1080p/768p evidence | Check physical transitions and scrolling. Existing Phase F report notes transient first-frame IMGUI label clipping; settled inspected captures are readable. |
| Future no-double-bonus / purchase privacy / disconnect behavior | PLANNED | Carry the locked snapshot boundary into Task 8; add focused tests when those states exist. No preemptive implementation. |

## Privacy and security findings

The current privacy boundary is coherent for **trusted Host Mode**:

- Public: city demographics, player roles/timers/readiness, public Overall (including its existing stage-quality/completion metadata), slot outcomes and visual reaction codes. None is a candidate vote-share field.
- Host-private: profile vectors, seed, support/exposure/recipient arrays, both balances and five locked vote snapshots. These are ordinary private data, not globally replicated Fusion properties.
- Owner-targeted: donation receipts and evaluation views. RPCs originate at StateAuthority and validate local recipient/session/current display identity. The UI reads only own history/balance; even the Host-facing debug panel uses local-owner data rather than dumping evaluator records/private vote state.
- Speaker transcript submissions are authenticated to the sending player and validated for match/city/turn/role/interval/order/size. Invalid or duplicate content cannot score twice or impersonate the other player. This is **not microphone attestation**: a modified client can fabricate its own speech text, and a malicious Host can inspect/change its own authoritative memory. Strong anti-cheat/host secrecy from the Host operator is not claimed or supplied by this architecture.
- Reactions and earned donations naturally disclose some permitted indirect information. Donations approximately reveal mean personal strength, not exact binary allegiance totals; visual reactions can suggest affinity. This is distinct from serializing hidden profiles/votes.
- Local STT audio stays in memory and loopback HTTP; gameplay RPCs carry text/status only. Backend/STT production logs do not persist speech bodies/audio. The backend defaults to Host loopback; clients need neither Ollama nor a publicly accessible backend. Do not expose these local services to the internet.
- Verification-only logs/probes may contain private Host measurements. Transfer only clean build folders and the necessary STT setup, not the repository's `Logs` or instrumented verification players.
- Release excludes development debug controls and temporary probes. Development intentionally contains an explicit TEST ONLY manual-evaluation bypass. Leave it disabled for acceptance; do not treat a bypassed session as real gameplay evidence. E7 confirms no temporary drivers ship in the clean Phase F artifacts.

No demonstrated client-facing leak of opponent money, individual hidden allegiance/profile or locked city vote shares was found. This is source/RPC/schema/UI evidence, not a packet-level penetration test.

## Prioritized recommendations

1. **Before Task 8 acceptance:** run one physical two-PC Phase F Release acceptance session below. Fix any newly demonstrated gameplay failure before continuing; do not rerun costly model campaigns merely to replace already adequate synthetic formula tests.
2. **Deployment correctness:** use build **7.5F.1** on both PCs and restart the Host backend from current source. A previously running backend may still implement/advertise 20 seconds; Unity readiness correctly blocks that mismatch. Keep all STT services independent on localhost:8765 and AI/backend only on Host loopback.
3. **Task 8 design guardrail:** use the five locked city snapshots as immutable base votes. Phone effects must be a separate capped transfer layer; never replay stage, Overall or counter bonuses. Preserve owner-only balances/selections and inherited disconnect cancellation.
4. **Track known unfinished scope:** retain separate issues for voice transport and semantic calibration. Do not redesign support math or change the cap/model during unrelated work. Record the conservative ten-recipient behavior so future work does not replace it with an invalid aggregate-strength cap.
5. **Documentation hygiene when next authorized:** align the spec's advertised `docs/` path with its actual root location and label old 20-second setup/diagnostic material historical. No file move or historical rewrite was performed here.

## Manual two-PC acceptance checklist

Use the complete existing folders [Development](Builds/Task7_5PhaseF) or preferably [Release](Builds/Task7_5PhaseFRelease); executable `PoliticiansNeverLie.exe`, build identifier **7.5F.1**. Their files remain unchanged (E7). Send the whole extracted folder via LocalSend, not just the EXE. Do not send verification builds under the isolated clone.

1. On **each PC**, install/run the independent STT setup in [SECOND_PC_SETUP.md](Tools/SpeechToText/SECOND_PC_SETUP.md): Python 3.12, dependencies, first Small model download then offline cached startup, CPU INT8, `127.0.0.1:8765`. Select the real input device and wait for MIC LIVE. Client requires no Unity Hub or Ollama.
2. On **Host only**, keep Ollama `llama3.1:8b`; stop any old backend in its own console and start current source with `dotnet run --project .\Backend\PoliticalAI\PoliticalAI.csproj --no-launch-profile`. Default loopback backend port is 5166. Do not expose it or Ollama publicly.
3. Create/join the same Photon room. With backend unavailable, both Ready must remain in lobby with retry/error feedback. Restore service/retry; verify five-second initial countdown and fifteen-second preparation. Do not enable TEST ONLY bypass.
4. Read all six left-side percentages on both PCs in preparation/rally, panel closed/open; totals and fields must match. Test 1920×1080 and 1366×768. Verify crowd presence on both peers, role labels and authorized End Speech access.
5. Physically press/hold/release Tab, then press again. In rally, verify visible unlocked UI cursor versus hidden locked FPS cursor, no residual movement/look, no accidental Ready/End action. Try Escape and focus loss/return. Repeat in lobby/preparation/summary/Ready/countdown: unauthorized FPS control must remain disabled. Exercise both Host/Client roles.
6. Speak different Turkish phrases simultaneously, including words crossing a 15-second boundary. Compare each player's own confirmed text/results, short speech, silence and normal 60-second completion. Record actual recognition errors and inference/wait latency; no raw audio persistence is expected. Do not equate lack of voice playback with broken STT—the voice feature is unfinished.
7. Walk against both role boundaries; early End Speech must stop both activities and later swap roles after evaluation plus five seconds. Observe cheers/boos/neutral response and local counter orientation. Do not attempt to infer exact hidden votes from animations.
8. After a valid stage, check first Overall directly, later 80/20, own donation/balance and private result history. Counter activity must not separately award donations/Overall. Opponent finances, NPC profiles/allegiances and city vote shares must remain absent in HUD and development overlay.
9. Complete six slots per city. Confirm ten-second summary, single Ready waiting, both Ready, synchronized three-second countdown, fifteen-second next preparation and reset at **all four** gates. Final city must stop at ElectionNightPending with no fifth gate, spending or winner. This is the remaining manual campaign acceptance, not a request to repeat automated expensive Ollama campaigns now.
10. In a separate controlled fault session if needed, interrupt a critical backend evaluation or use the existing verification harness. A timeout shows the Turkish message and marks both role results Invalid for one slot, retains prior Overall/balance/support, then continues. Use simulated clocks for repeated 119/120 boundaries; avoid repeatedly waiting two minutes. Hidden rollback/vote checks rely on E1/E4, not a production UI disclosure.
11. Disconnect during speech, evaluation wait, summary or Ready countdown. Verify cancellation/no winner and released input/microphone cleanup. A fresh session must work. Do not conflate this with AI failure, which skips a turn.
12. Record two-PC hardware/resolution, build IDs, STT/backend startup, real transcript/latencies, failures and screenshots. Use Development's hidden diagnostics only if needed for FPS/frame-time comparison; do not infer temperature/power from FPS.

## Conclusion

**Can we safely proceed to Task 8 after the remaining manual gameplay test, or are there gameplay regressions that must be fixed first?**

**Yes, conditionally after the manual two-PC acceptance passes. No demonstrated regression in completed gameplay currently requires a code fix first.** Voice transport and Phase B semantic reliability remain explicit unfinished limitations; they are not certified by this audit or silently added to Task 8 scope. Task 8 must preserve private immutable rally snapshots, avoid replaying rally bonuses, and test its new states before they can be called complete.

Audit stop point: report and focused evidence only. No production changes, new player builds, Task 8 implementation, commits or pushes.
