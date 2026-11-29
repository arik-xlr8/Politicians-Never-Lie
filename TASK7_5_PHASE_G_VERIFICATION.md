# Task 7.5 Phase G — Speech History & Turn Review UX

**Completed 2026-11-29. Build 7.5G.1. Unity 6000.3.9f1 / Windows x64.**

Phase G only: 30-second inter-speech review, private speech history, exact STT input display and the approved specification update. No Task 8, new dependencies, model/rubric changes, commits or pushes.

## Result

- The five speaker changes within each city now have a **Host-synchronized 30-second review period**, starting after both required finals succeed or the atomic slot is invalidated. Roles and authoritative positions change at the countdown's end. The sixth slot goes directly to the existing ten-second summary; four Ready gates and final ElectionNightPending remain unchanged.
- “Latest Update / Previous Final / Next Final” are replaced with city selection, **My stage speeches / My counterpropaganda**, and three clearly labelled records for each role per city.
- A pinned six-axis **current Overall** remains independent of the selected historical speech. The separate public Overall panel still shows both players' permitted public profiles.
- Each completed stage record shows its exact final assembled STT input, effectiveness, five criteria, six speech-specific ideology scores/reasons and its own donation receipt. Earlier cities remain accessible. The fixed left city-demographics card continues to show the **current** city, not the historical selection.
- Skipped turns retain the accepted STT available before invalidation, show an explicit skipped/error status and have no invented score or donation. Text available before a final input existed is labelled separately from finalized input.
- Clean Development and Release builds are ready. Automated checks and a corrected real-Fusion, two-process Release fixture passed. Physical microphone, OS keyboard/mouse and separate-PC acceptance remain manual; no new real Ollama campaign was run.

## Implementation details and privacy

### Review timing

[MatchController.cs](Assets/Game/Scripts/Networking/MatchController.cs) sets `RoleTransitionSeconds = 30`. `AdvanceAfterEvaluation` starts the shared timer while retaining the just-finished slot and roles. New `CompleteRoleTransition` checks Host authority, phase and expiry before incrementing the slot, swapping roles, positioning players and opening the next speech window. Calling it before expiry has no effect. Final slot completion still calls the existing campaign boundary directly.

The review automatically opens the player's relevant history record and releases FPS capture. Panels remain interactive; Tab can close them, but cannot enable unauthorized movement outside a live speech. At the next speech, the player can use Tab to return to FPS. The review does not add a second Ready gate or an extra FPS-entry button.

The crowd renderer's first-intermission neutral-pose condition now uses finished slot index 0 rather than next slot index 1, because the slot increment is deferred. This preserves that existing presentation rule; it does not change influence, voting or reaction formulas.

### Bounded owner history and exact text

[RallySpeechHistory.cs](Assets/Game/Scripts/AI/RallySpeechHistory.cs) provides bounded terminal storage: **30 records per player per match**, comprising 15 stage and 15 counterpropaganda slots over five cities. History keys are city/slot within the local match object. Incoming records are detached copies; duplicate finals, later segments and late success after a stored Invalid cannot replace terminal history. A new match owns a new collection.

[MatchController.AI.cs](Assets/Game/Scripts/Networking/MatchController.AI.cs) validates recipient, session, city/slot bounds and role against authoritative `CityFirstSpeakers`. Owner-targeted Host RPCs may deliver historical terminal views after a city boundary; they cannot apply scores or change gameplay. Current segment updates remain outside terminal history.

[RallyEvaluationData.cs](Assets/Game/Scripts/AI/RallyEvaluationData.cs) includes `record.Text` in the owner display payload in **both Development and Release**. It is the same current-speech string used by the existing evaluation request, not `record.Context`, an LLM rewrite or a reconstruction from scores. Single-segment final reuse keeps the identical input. Normal HUD and public state still contain no transcript.

The old 16 KB path could omit text to make room for explanations. History now uses bounded **65,536-byte owner payloads**, UTF-8 chunks of at most 180 bytes and at most 512 parts; surrogate pairs are kept together. The receiver checks sequence, part order, envelope identity and total bytes. Tests cover long legal transcript/reason data beyond the previous 90-part limit. This is text-only private display traffic, not raw audio transmission.

[AIManager.Fail](Assets/Game/Scripts/AI/AIManager.cs) preserves `Transcripts.TextFor(player)` if failure occurs before a final record exists, and marks it available-only. If a final input already exists, its original text is retained. Only confirmed segments already accepted by the Host can be preserved; missing audio, unreceived fragments or unrecognized words are not fabricated. Invalid results have absent scores and no stage donation. No additional inference request is made for history.

Donation display joins the existing owner-only receipt by **city and global speech slot**. It shows “receipt pending” until authoritative delivery instead of inventing a balance or award. Counterpropaganda explicitly explains that it does not award stage donations or update Overall.

### UI

[FusionLauncher.UI.cs](Assets/Game/Scripts/Networking/FusionLauncher.UI.cs) separates fixed current Overall/city/role/three-slot selectors from scrollable details. States distinguish Not started, In progress, Evaluation pending, Result pending, Completed, silence, Skipped and Failed. Future-city buttons remain disabled; completed earlier cities can be reviewed throughout the match. Scores within the detail area are explicitly labelled as **that speech's ideology**, separate from current Overall.

Existing Tab edge detection, cursor release, toggle-frame input suppression, authorized End Speech and Ready RPCs are preserved. Selecting/closing panels clears movement/look. Debug remains Development-only and hidden by default. The left public demographics panel is outside the secondary panel and remains visible.

The authoritative root specification was updated at [Politicians_Never_Lie_Guncel_Gameplay_Spec_2026-11-29.md](Politicians_Never_Lie_Guncel_Gameplay_Spec_2026-11-29.md), sections 2, 3, 5 and new section 10. Only the approved Phase G transition/history changes were added; the original November 27 file and historical verification reports remain untouched.

## Actual verification evidence

All paths are relative to the repository. Test-generated political text/scores are labelled fixtures and are **not** real STT or Ollama accuracy evidence.

| Check | Actual result | Evidence |
|---|---|---|
| Current Unity regression chain | Task 1–7, A/C/D/E/F and new G checks passed during verification and both clean builds. Existing city generation, 100-NPC population, radius/cap/decay, Overall/donations, immutable votes, transcript identity, privacy, Ready and 120-second checks remain active. | [build-clean.log](Logs/Task7_5PhaseG/build-clean.log), `RallyPhaseGChecks.RunChecks` |
| History model | Two owners × five cities × six records; exactly three stage and three counter records per city, bounded 30 per owner. Detached copies survive mutation of incoming objects. Segments, duplicates, foreign owner and late success do not overwrite history. | [RallyPhaseGChecks.cs](Assets/Game/Editor/RallyPhaseGChecks.cs), same log |
| Long Unicode display payload | Round-trip exact long Turkish text, surrogate-pair text, maximum-length quoted reasons, all five criteria and six ideology values; more than 90 chunks, each ≤180 bytes and within total bound. | Same checks/log |
| Invalid history | Available transcript preserved; numeric score/criteria/ideologies/reasons absent; late success cannot replace Invalid. Pending/incomplete/completed/skipped labels checked. | Same checks/log |
| 120-second atomic policy | Existing 119/119.99 success versus 120/120+ expiry checks pass; five-city model has 20 valid + 10 invalid slots with support/exposure/budget/Overall/finances unchanged on discard and five immutable locks. | Phase F checks invoked in clean-build chain |
| Controlled HTTP end-to-end | First turn uses production Unity transcript assembly → evaluation queue → HTTP → strict response parser → atomic commit → private owner history. **Six requests total:** two segments and one full final per player. Both recorded final request `text` strings exactly equal their owner history text; previous context is separate and empty for this first turn. | [Release http-requests.jsonl](Logs/Task7_5PhaseG/release-network/f6844fae1fa7416bb2c310ceb3b8b61a/http-requests.jsonl), adjacent `host-http-final.json`, `client-http-final.json`, [measured checks](Logs/Task7_5PhaseG/release-network/f6844fae1fa7416bb2c310ceb3b8b61a/measured-checks.json) |
| Real 30-second first review | Release Host enters review at tick **2975**, next speech starts at **4895**: **1,920 ticks / 64 Hz = 30.000 seconds**. Client receives the identical deadline. Early `CompleteRoleTransition` call is rejected. Development also measured 3041→4961 = 30 s. | [Release Host results](Logs/Task7_5PhaseG/release-network/f6844fae1fa7416bb2c310ceb3b8b61a/host-results.txt), [Client results](Logs/Task7_5PhaseG/release-network/f6844fae1fa7416bb2c310ceb3b8b61a/client-results.txt) |
| Remaining five-slot review behavior | Every inter-speech review initially receives a 30 s authoritative timer. After both peers confirm matching targets and inspect results, the fixture advances remaining review time for slots 2–5 rather than repeatedly waiting 30 s. Successful, timed-out and service-failed turns all enter review. | Same logs; explicitly marked `SIMULATED remaining review clock` |
| No extra delay after sixth slot | Final invalid slot enters summary at tick **6590**, Ready wait at **7230**: **640 ticks = 10.000 seconds**. No RoleTransition for slot 6. Existing three-second Ready countdown and fifteen-second City 2 preparation follow. | Same logs / measured checks |
| Atomic invalidation in multiplayer | City 1 outcomes: **Valid, Invalid, Invalid, Valid, Valid, Invalid**. Slots 2/6 simulate 119.99→120 timeout; slot 3 simulates service failure after a stage final exists. Permanent state unchanged on invalidation, late/duplicate effects rejected, own final status/text delivered to both peers. | Same logs, existing state fingerprint assertions in removable G probe |
| Correct available-only label | Slot 2 invalidates before final records exist; each player's accepted STT is retained and flagged available-only. Other final records retain exact finalized input. No invalid/counter donation receipt appears. | Same logs and Release skipped-turn captures |
| City history persistence and associations | Both peers retain six owner records at City 2 preparation (three stage + three counter). After one additional turn, seven records exist and the previous city's records are unchanged. Correct owner/role, quality, criteria/reasons and donation association checked; duplicate/segment/foreign-owner updates rejected. | Same logs |
| Current Overall versus old speech | City 2 fixture stage score 90 updates previous Overall 75 to **78** under unchanged 80/20. Selecting the earlier city's completed speech still shows that speech's 75 while the fixed current Overall remains 78. | [Client old-city/current-Overall capture](Logs/Task7_5PhaseG/release-network/f6844fae1fa7416bb2c310ceb3b8b61a/client-older-city-current-overall.png), corresponding assertions in both logs |
| Host/Client privacy and disconnect | Client has no Host audience state or vote snapshots. Histories contain only local player IDs; money remains owner-targeted. Client shutdown cancels Host match, retains the earlier lock and declares no winner. Corrected Release fixture exits successfully on both peers. | Same logs and [release-network-run.txt](Logs/Task7_5PhaseG/release-network-run.txt) |
| UI at both target resolutions | Host 1920×1080, Client 1366×768; stage/counter selection, three labelled slots, current Overall, scrollable exact text, skipped errors and permanent city list rendered/readable. Release has no Debug button. | PNGs in the Release evidence directory; examples below |
| Clean deliverables | Both builds succeeded, no temporary probe/Editor checker types, 30 s and 120 s constants verified in assemblies; final text included in both; Release excludes Development frame diagnostics. Both stayed running for eight-second headless startup checks without exceptions. | [clean-binary-checks.txt](Logs/Task7_5PhaseG/clean-binary-checks.txt), [clean-start-result.txt](Logs/Task7_5PhaseG/clean-start-result.txt), adjacent startup logs |

Additional inspected captures:

- [Development Client stage history, 1366×768](Logs/Task7_5PhaseG/network/239436a7ac1449c3aa8376b89a8e9e99/client-city0-slot0-history.png).
- [Development Host exact transcript, 1920×1080](Logs/Task7_5PhaseG/network/239436a7ac1449c3aa8376b89a8e9e99/host-city0-slot0-transcript.png).
- [Release Host skipped counter / available STT](Logs/Task7_5PhaseG/release-network/f6844fae1fa7416bb2c310ceb3b8b61a/host-city0-slot1-transcript.png).

The HTTP server is [PhaseGEvaluationFixture.py](Tools/Verification/PhaseGEvaluationFixture.py), **test-only**, on loopback 5173. It deliberately emulates the existing response contract and logs synthetic requests; it does not contact Ollama. Subsequent turns use controlled evaluator records and injected clock values. Microphone capture is disabled in the removable fixture. No claim of fresh real-model speech evaluation is made.

### Failed attempts and resolution

- Initial Editor check compilation attempted to set internal runtime properties from the Editor assembly. The fixture was corrected to use the same reflection approach as existing checks. Production property access was not widened. Corrected compilation/checks passed.
- The first Development two-peer run completed its timing/history/HTTP/invalidity checks, but its **test driver** accessed `MatchController.Phase` after `LeaveSession` had despawned the object. That run is retained under `network/239436a7...` and is **not counted as an overall pass**. An immediate return after leaving fixes the removable driver; the corrected Release two-peer run passed through clean Client shutdown and Host cancellation. No production workaround was introduced.
- The Release verification build was rebuilt after that driver correction and after adding the 75-versus-78 historical/current Overall assertion. These are isolated instrumented builds, not deliverables.

No unresolved automated production/build failure remains.

## Builds and preservation

| Configuration | Complete deliverable folder | Build time | Files |
|---|---|---:|---:|
| Development | [Builds/Task7_5PhaseG](Builds/Task7_5PhaseG) | 38.101 s | 309 |
| Release | [Builds/Task7_5PhaseGRelease](Builds/Task7_5PhaseGRelease) | 30.135 s | 189 |

Run `PoliticiansNeverLie.exe` within the complete folder. Both identify **7.5G.1** in the connection screen and `BUILD_INFO.txt`. Build timings were recorded while the controlled player verification was also running; they are not performance benchmarks.

Gameplay assembly SHA-256:

- Development: `2911dc85d99f63ec2baf33caba1da16f4dad84e271077c1041762aef6cc7189e`
- Release: `4329fbe436e8628b8d0628f0a040fb63af11216f93c192ea685eca07b22c69f0`

[build-artifacts.json](Logs/Task7_5PhaseG/build-artifacts.json) records all delivered file hashes. Temporary drivers were removed from the isolated source before both clean builds; DoNotShip artifacts were excluded during delivery. Verification executables under `Logs/Task6/CleanProject/Builds/*Verification` must not be distributed.

[preservation.json](Logs/Task7_5PhaseG/preservation.json) confirms:

- Current game C# matches the clean-build source; no temporary probe in production `Assets/Game`.
- All **498 Phase F delivered files** and **21 previously recorded build assemblies** retain their hashes.
- Backend/model/rubric, STT/microphone, political influence/donations and city/Ready controller files match the Phase G starting snapshot. The 120-second critical rule remains unchanged.
- Existing uncommitted work was preserved. No previous build directory was overwritten.

Existing files changed for G: `RallyTurnChecks`, `AIManager` failure display text, `RallyEvaluationData`, `FusionLauncher`/UI, `MatchController`/AI presentation, `RallyBuildInfo`, the crowd's first-intermission index condition and the authoritative specification. New production helper: `RallySpeechHistory`. New Editor checks: `RallyPhaseGChecks`. New test-only files live under `Tools/Verification`: G probe, loopback fixture and runner. No extra networked secret fields or evaluation API/model migration.

## Remaining limitations

- **No physical two-PC, microphone, manual OS keyboard/mouse or fresh real Ollama test was performed.** Two processes ran on one PC with controlled speech data. Earlier hardware successes remain historical evidence only.
- Tab edge/input-state checks invoke production methods and examine cursor/movement state. Selectors and scrolling were controlled by the fixture; physical clicking, keyboard activation and focus handling still need the manual checklist.
- Long Unicode/reason transport was tested by exact chunk serialization/reassembly in focused checks; the two-peer HTTP fixture uses shorter realistic text. High packet loss, unusually slow reliable delivery and maximum-length history on two separate networks are not certified by this run.
- Detailed results intentionally scroll below fixed selectors. All five criteria, all six ideology reasons, donation and transcript may not fit simultaneously at 1366×768; scrolling is required. Target-resolution captures were readable. Unusual DPI/aspect ratios remain manual checks.
- An invalid slot can preserve only text already accepted before failure. Text not captured/recognized/delivered is unavailable, not reconstructed. Empty recognized speech remains unscored silence.
- Five-city/30-record capacity and unchanged four-gate rules are covered by focused model/regression checks; the new two-peer fixture covers one full six-slot city and the first turn of the next. No expensive 30-speech Ollama campaign was repeated.
- Deferred Phase B political semantic accuracy and unfinished live voice transport are unchanged. History displays the actual recognized/evaluated content; it does not correct those limitations.

## Manual two-PC UI verification

1. Transfer the **entire Phase G Release folder** through LocalSend and extract it on the second PC. Verify both show **7.5G.1**. Do not mix Phase F and G players: timing and private display contracts changed. Do not send the instrumented verification player or private `Logs`.
2. Run independent local STT at `127.0.0.1:8765` on both computers using [SECOND_PC_SETUP.md](Tools/SpeechToText/SECOND_PC_SETUP.md): Python 3.12, Small/CPU INT8, initial model download then offline cached startup. Client needs no Unity Hub, Ollama or PoliticalAI server.
3. Run the current Phase F-or-later 120-second PoliticalAI backend and `llama3.1:8b` only on Host loopback. No backend/model upgrade is required for G beyond the already approved Phase F version. A stale 20-second backend must be restarted from current source. Do not expose localhost services publicly.
4. Create/join the same room and complete initial Ready. Check 15-second preparation, the left current-city percentages, current Overall and both authorized roles. Wait for MIC LIVE and speak different Turkish text simultaneously; include a phrase across a 15-second boundary and an early-ended speech.
5. Once both final evaluations finish, verify the **30-second** review and automatically opened relevant record. Both players must remain in their existing roles/positions until it ends. Browse freely; the next speech and repositioning begin automatically afterward. Repeat after an invalid slot if using a controlled fault session.
6. In **My stage speeches**, select each of the three records. Check exact recognized input, five quality criteria, speech-specific six axes/reasons and the matching donation. Switch to **My counterpropaganda** and verify separate records with no stage donation/Overall claim. Pending/not-started/skipped states must be obvious and must not show invented scores.
7. At the sixth slot, verify immediate ten-second city summary rather than another 30-second review. Confirm both-player Ready → three-second countdown → fifteen-second next preparation. Inspect earlier city histories after a new valid stage; current Overall must remain latest while the old speech's scores/text remain unchanged.
8. Test physical Tab press/hold/release and repeat, Escape, window focus loss/return, mouse buttons and keyboard activation. No accidental movement, Ready or End Speech may occur during history navigation. Outside live speech, Tab must not grant FPS movement. Check both 1920×1080 and 1366×768 and scroll through a long transcript/reason list.
9. Only your own transcript, speech details, donations and money should appear. Public opponent Overall is permitted; opponent-private transcript/finances, hidden NPC profiles and city vote shares are not. Development debug must remain separate/hidden by default.
10. If continuing a full manual campaign, inspect all three stage records for each prior city through ElectionNightPending, confirm all four Ready gates and no fifth gate. Disconnect during review or Ready must still cancel without a winner. Record hardware, build IDs, real text/errors and observed timing; do not infer those results from synthetic fixtures.

**Stop point: Phase G implemented and automatically verified, with the manual hardware/UI limitations above. No Task 8, commit or push.**
