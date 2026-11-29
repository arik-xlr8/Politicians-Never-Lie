# Task 9B - Warehouse finale and match completion

Verified 2026-11-29 with Unity 6000.3.9f1, Windows x64, version **9B.1**. Task 9B automated verification is complete. Physical two-PC audio and manual keyboard/mouse acceptance remain required; they were not performed by these fixtures.

## Scope and approved rules

Read the complete root-level `Political_Mayhem_Final_Gameplay_Spec.md`, updated `Politicians_Never_Lie_Guncel_Gameplay_Spec_2026-11-29.md`, the compliance audit and `TASK9A_VERIFICATION.md`. The November 29 and later approved revisions take precedence. The Task 9A report remains historical evidence: its deliberate `WarehouseFinalPending` endpoint is now continued by Task 9B.

The existing five-city results, winner PlayerRef, city-majority rule, 30-second speech review, 120-second atomic AI invalidation, Ready gates, scoring, donations, STT service, llama3.1:8b, and privacy rules remain unchanged. No combat, damage, aiming, new winner, service packaging or final artwork was added. No commit or push was performed. Existing uncommitted Task 9A work was preserved and extended.

## Implemented behavior

1. The Host consumes `WarehouseFinalPending` after either early or timed balcony completion. Both existing network avatars enter the same local warehouse geometry while retaining their Fusion object IDs and input authority. Winner/loser identities come from the established election winner, never display names.
2. `WarehouseInteraction` allows **30 seconds** to approach the marked prop pistol. The winner retains WASD/mouse control. The observer remains on a fixed mark, can look around, and cannot obstruct the winner or activate the finale. Tab retains the existing UI/FPS behavior. E is ignored while interactive panels own input.
3. The Host checks the authenticated RPC sender, active roster, warehouse epoch, phase/deadline and **2.2 metre** proximity to the prop. Wrong-owner, distant, stale and repeated requests cannot activate another event. No submitted name or target PlayerRef is trusted.
4. Valid interaction starts `WarehouseAction`. If no valid interaction arrives, the 30-second deadline starts the same action automatically, with a public automatic-fallback flag. This does not change the winner or require further performance.
5. A **6-second**, Host-timed theatrical action animates the prop, shows a BANG flag, plays a quiet synthesized toy-pop placeholder and fades to black. Both peers derive presentation from the same replicated action tick. There is no blood, injury, damage system, shot accuracy or PvP combat. Repeated requests cannot restart the action or its timer.
6. At the action deadline, the Host enters terminal `MatchComplete`, clears the timer and preserves all election results. Both players see names, all five city winners and final vote totals, and the city-win tally. Only already-public results are cached locally in memory so the completed screen survives the other player's departure.
7. Return to main menu shuts down and disposes the current Runner, recording/playback resources, avatars and temporary arena/election/balcony/warehouse presentation; it releases the cursor and clears session/UI state while retaining the entered player name. Creating/joining another room uses the existing lobby lifecycle. The Host's return waits for both completion acknowledgements, peer departure, or a bounded five-second receipt grace period. This only protects delivery of the terminal screen; it is not another gameplay gate.

Disconnect/Leave **before** MatchComplete still cancels the match and clears the match winner. At MatchComplete, roster refresh and cancellation no longer invalidate the finished result. No automatic new match is started.

## Audio and service independence

The existing bounded balcony PCM transport remains winner-only on the balcony and supports **both directions in the warehouse**. It reuses the selected/default microphone, dedicated Fusion reliable-data transport, 100 ms mono PCM frames, bounded acknowledgement/playback buffers and epoch checks. No raw audio is sent through gameplay RPCs or saved to files. There is no local sidetone, AI request or STT transcription of the finale.

Warehouse voice shares its warehouse epoch across interaction/action and stops at completion, cancellation or shutdown. Microphone/device errors remain visible and never block progression. The existing `InVictory` capture exclusion now includes warehouse/terminal phases, so campaign/runoff STT capture remains inactive. General campaign/election-room voice chat remains the previously deferred feature; this is not a general voice-system rewrite.

## Automated checks

`Assets/Game/Editor/RallyWarehouseChecks.cs` runs the existing Task 1-9A chain and new finite-timer, inclusive/exclusive reach, nonfinite-position rejection, observer-position and authenticated RPC checks. Final clean Development and Release builds both passed the chain in `Logs/Task9B/clean-builds.log`.

Relevant preserved regressions include:

- Task 1-7: city populations/distributions, movement ownership, six speeches, transcript ordering/deduplication, 120-second AI boundary, 100 NPCs, counterpropaganda cap/diminishing returns, Overall 80/20, private balances and five immutable snapshots.
- Phase A and later UI checks: four Ready gates, 10/3/15 transition timing, 30-second review, names/markup validation, Tab controls, history ownership, loading art and both target resolutions.
- Task 8A: **1,383,120** counting samples, vote conservation, deterministic ordering, exact 30-second completion and public-only schema.
- Task 8B: **15,360** purchase-mask/population/extreme cases, 2,500 range samples, private RPCs, affordability, duplicates and 15-second boundary.
- Task 8C: **51,005** weighted-score cases, 1,000 seeded tie fallbacks, runoff ownership and 119.99/120/120.01-second deadline cases.
- Task 9A: all **32** five-city winner permutations, city majority independent of popular votes, invalid finalized-record rejection, 60-second balcony timer and bounded audio packet validation.

These are model/editor regressions, not a newly replayed full campaign with live Ollama. No expensive full AI campaign was repeated.

## Real Fusion multiplayer evidence

Two separate Windows game processes connected through the real Fusion Host/Client transport on this PC. The removable fixture seeded five finalized, population-conserving records at the election boundary. It used Turkish player names, controlled clocks and generated PCM, with physical microphone capture explicitly disabled. The fixture mode named `manual` means automated winner-triggered interaction, not a human manual test.

| Case | Result | Shared action tick | Host completion tick | Outcome |
|---|---|---:|---:|---|
| Host winner, 3-2; early balcony; Host returns first | PASS | 795 | 1179 | 384 ticks / 6 seconds; Client keeps completed results after Host leaves; both open a fresh lobby |
| Client winner, 4-1; early balcony; Client returns first | PASS | 763 | 1147 | 384 ticks / 6 seconds; same terminal results; both open a fresh lobby |
| Host winner, 5-0; balcony timeout and warehouse fallback | PASS | 730 | 1114 | Accelerated expiry of initialized 60/30-second timers; actual 6-second action; no input/service dependency |
| Client disconnects during warehouse action | PASS | 790 | Not reached | Host cancels before terminal, clears match winner and preserves historical campaign records |

The session tick rate was **64 Hz**. Each completed action lasted exactly **384 Host ticks**. Both peers recorded the identical action epoch. Clients observed terminal snapshots three ticks after the Host in these successful completion runs; this is transport/presentation delay, not a separate local completion timer.

Each run delivered **four generated audio frames in each direction** through the actual reliable-data path. This proves duplex packet delivery, not physical microphone audibility or subjective sound quality.

Additional assertions passed:

- Original avatar IDs/input authority survive balcony-to-warehouse transition; loser movement is disallowed while look remains available.
- Winner must approach; wrong-owner/distant/stale requests and old balcony End requests do not start the action. Duplicate action requests cannot retrigger it.
- Input release clears movement; Tab toggles capture; E while UI is open does not activate the prop. Physical keyboard and mouse input remain a manual check.
- Host fingerprints of immutable NPC-derived snapshots, finalized results, political progress, Overall, balances, audience visuals and adjusted election records remain unchanged.
- Client has no host snapshot dictionary, adjusted private-result dictionary or phone ledger. No opponent finances/purchases enter the new UI/cache.
- No AI requests/records, STT capture, Ready reopening or new score effects occur in victory/warehouse phases.
- Terminal audio resources are released and new audio is rejected. Post-completion cancellation cannot erase the result.
- Both return orders dispose the old Runner and presentation; a new two-player lobby has one Runner, preserved names, no winner, no finalized cities and no warehouse epoch.

Evidence directories under `Logs/Task9B/network/`:

- `manual-7d408c829a1748ca9b6233dd00f7318a`
- `client-0e970694de474a1782a8ea7a75fca70b`
- `auto-bc60da892e304e14b175fd48fc542630`
- `disconnect-6ffb590f9ebd49779da10b3e382560f7`

Each includes peer logs, result assertions, public winner records, action ticks and captures. `Logs/Task9B/network-evidence.json` summarizes the measurements. The first two runs precede only a local TextMesh readability correction; the final fallback/disconnect runs use the delivered runtime source. No gameplay/networking change followed the successful tests.

## Visual checks and corrections

Captured and inspected **1920x1080 Host** and **1366x768 Client** warehouse, theatrical action, fade, final-result and return-menu screens. The final captures in the `auto-...` directory show readable BANG signs from both sides, the bounded observer location, complete five-city results, compact return control, Turkish names and the preserved menu background. The action exposes the room rather than covering it with the detail panel. Existing public city/Overall panels and private secondary-panel rules remain unchanged.

Early captures exposed mirrored TextMesh labels and overlapping front/back lettering. The final presentation uses correct facing, one local-facing BANG label, readable white text, and a closed placeholder warehouse so the previous balcony is not visible through an open wall. These are prototype corrections, not an art overhaul.

Initial test issues were corrected, not counted as passes:

- First editor invocation omitted the existing `-phaseISourceImage` argument; later check/build invocations supplied the approved root image and passed.
- First multiplayer cleanup assertion ran between OnShutdown and completion of the async shutdown task. The fixture now waits for `stopping` to clear before asserting cleanup.
- An initial disconnect run hit a fixture evidence-file sharing race. Fixture markers/results are now published using a completed temporary file and atomic rename before peer reads. The corrected disconnect rerun passed.

Successful peer logs have no exception/error matches. One Fusion SDK warning reports the expected `ServerHasDisconnected / LeaveRequest` when the Host intentionally returns after completion; the Client retains results and rejoins successfully. It is classified as harmless expected transport shutdown, not suppressed or treated as a gameplay failure.

## Clean builds and artifact verification

| Build | Location | Build time | Shipped files | Bytes |
|---|---|---:|---:|---:|
| Development 9B.1 | `Builds/Task9B/PoliticiansNeverLie.exe` | 14.981 s | 309 | 185,946,880 |
| Release 9B.1 | `Builds/Task9BRelease/PoliticiansNeverLie.exe` | 19.417 s | 189 | 118,340,474 |

Assembly-CSharp.dll SHA256:

- Development: `b2dce26bfdc86e22908806f1593e16bcf8610553a82a516e832c0cfbbf3eee31`
- Release: `5f8420cb8b08c3cac7feb0635c7839a74694c8655e27b5573b536cb6139733f5`

The temporary probe/meta was removed before both clean builds. Binary inspection confirms no smoke probes or Editor check types, Release has no development diagnostics, and embedded durations remain AI 120 / review 30 / count 30 / phone 15 / runoff 30 / balcony 60 / warehouse 30 and 6. Every shipped file was hash-compared with the isolated build output. DoNotShip folders are excluded.

Both clean executables passed an **eight-second hidden headless startup** without exception/error/warning matches. Rendered multiplayer evidence uses the removable-fixture Development player; a full clean Release campaign/hardware acceptance was not performed.

All **10,441 previously existing build files** were hash-verified unchanged. All **67 Assets/Game C# files** match the isolated build project. Neither project's Assets contains a temporary smoke probe. `git diff --check` passed.

Evidence: `Logs/Task9B/clean-builds.log`, `build-artifacts.json`, `clean-binary-checks.txt`, `clean-startup-result.txt`, `preservation-check.json`, `source-check.json`, `runtime-log-check.json` and `network-evidence.json`.

## Changed files and reproduction

New runtime files (and Unity metas): `MatchController.Warehouse.cs`, `RallyWarehouse.cs`, `FusionLauncher.Warehouse.cs`. Integration edits append phases/roles, route E, preserve observer look while blocking movement, extend the existing voice transport, stop campaign crowd presentation, show terminal results and handle completed-session cleanup. Build identification is 9B.1. Existing balcony logic, AI/backend/rubric and election formulas were not rewritten.

New verification files: `Assets/Game/Editor/RallyWarehouseChecks.cs`, `Tools/Verification/RallyWarehouseSmokeProbe.cs`, `Tools/Verification/Run-WarehouseSmoke.ps1`. To reproduce, copy the probe only into an isolated project's Assets, run `RallyWarehouseChecks.BuildVerification` with the approved root `-phaseISourceImage`, then run the PowerShell runner with `-Mode manual`, `client`, `auto` or `disconnect`. Remove probe/meta before `BuildDeliverables`; the clean builder refuses to ship probes. No service is required by these controlled boundary fixtures. Clean game builds contain no jump-to-finale control and retain normal lobby readiness.

## Manual two-PC checklist and limitations

1. Transfer the **entire** `Builds/Task9BRelease` folder through LocalSend; run 9B.1 on both PCs. Client needs neither Unity Hub nor Ollama. Keep older builds intact.
2. For the preceding campaign, use the existing setup: independent localhost STT on port 8765 on each PC; PoliticalAI and Ollama llama3.1:8b on the Host PC only, using existing loopback configuration. Do not expose services publicly. The balcony/warehouse require no extra service and do not depend on AI/STT progression.
3. Use headphones, microphone permissions and the intended default/FIFINE device. After the normal election/balcony, confirm both PCs enter the warehouse with the same winner and original owned avatars. Test both Host-winner and Client-winner sessions.
4. Verify the winner can use WASD/mouse, Tab opens/releases UI and closes/restores FPS, and E has no effect in menus or outside prop range. The observer may look but cannot move off the mark or trigger the finale. Confirm clear instructions and timer at both supported resolutions.
5. Wait for MIC LIVE and speak from **both PCs** in the warehouse, including simultaneous speech. Confirm peer audibility, silence handling, first words, output level, pop sound and no echo/feedback. Synthetic audio tests did not verify physical recording or subjective audio quality; no physical hardware pass is claimed.
6. Approach and press E; repeat E during the action. Both players should see one comedic BANG/recoil, fade and MatchComplete, with the exact same five results and no changes to credits/Overall. Separately leave the prop untouched for the full 30 seconds and confirm the six-second automatic conclusion. Test natural 60-second and early balcony endings.
7. Stop AI/STT services or disable microphone only after victory; the finale must still finish. Recheck ordinary campaign services when starting a new game. No scoring-model calibration improvement is claimed.
8. Disconnect before terminal in each direction: the remaining player must see cancellation/no match winner. The automated preterminal case covered Client departure; abrupt Host loss, poor connectivity and two-PC hardware conditions remain manual. After MatchComplete, test both departure orders: the remaining player's completed results must persist.
9. Return both players to the main menu, confirm original names and loading image, then create/join a fresh room. Verify no old avatar/audio, duplicate Runner, prior election result or stale finale state remains.

No unresolved automated Task 9B failure remains. Prototype geometry/sound, hardware audibility, physical input, severe latency/packet loss and a full clean Release two-PC campaign remain acceptance limitations. The trusted Host still has access to its authoritative private memory, as in the existing architecture. No final cinematic/art overhaul or automatic service packaging is included.
