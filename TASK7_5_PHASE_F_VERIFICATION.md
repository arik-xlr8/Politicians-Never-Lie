# Task 7.5 Phase F — verification

**Completed 2026-11-29. Build 7.5F.1, Unity 6000.3.9f1, Windows x64.**

Scope: public city demographics, Tab UI/FPS switching, and the approved 120-second atomic-turn failure rule. No Task 8, scoring calibration, model migration, commits or pushes.

## Authority and original behavior

The complete November 29 specification was located and read at the repository root: [Politicians_Never_Lie_Guncel_Gameplay_Spec_2026-11-29.md](Politicians_Never_Lie_Guncel_Gameplay_Spec_2026-11-29.md). The requested `docs/` copy was absent. This file overrides the older November 27 rules; it was not moved or edited.

Before Phase F, the compact HUD omitted city demographics, mouse capture required the FPS button, and critical evaluation failure cancelled the match after 20 seconds. Segment contributions immediately changed the permanent audience state, and a successful stage final could award donations/update Overall before the counterpropaganda final completed. Merely extending the timeout would therefore have left partial effects behind.

Existing uncommitted work was preserved. Starting hashes and source copies are in `Logs/Task7_5PhaseF/before-hashes.json` and `before/`. Prior verification reports remain historical records of their approved rules.

## Changes

### Public city distribution

- Permanent left HUD card reads the six fields of replicated `match.Cities[CurrentCityIndex]`: Communist, Capitalist, Liberal, Socialist, Democrat and Fascist. It displays the authoritative total, without generating or normalizing values.
- Visible during preparation and rally, including when secondary panels are closed. Secondary/debug panels occupy the area to its right.
- No candidate vote share, NPC profile/allegiance, locked vote or opponent finance is accessed by this card.
- Initial captures exposed clipped label endings. A fixed label-column width corrected this; fresh Release captures were inspected at both target resolutions.

### Tab switching

- An edge detector consumes a Tab press once; held/repeated key events do not toggle repeatedly. IMGUI's separate Tab focus traversal is suppressed.
- In an authorized rally window, Tab closes secondary/debug panels and locks/hides the cursor for FPS; the next press unlocks/shows it and returns to interactive UI. The FPS-entry button is removed; the HUD displays the Tab hint.
- Switching clears accumulated movement/look and suppresses gameplay input/button activation on the switching frame. UI buttons cannot activate while FPS capture is active. Losing application focus releases capture.
- Lobby, preparation, summary, Ready/countdown and cancellation retain a free cursor: Tab cannot grant FPS movement in a phase where gameplay does not authorize it. It can close optional panels while leaving mandatory controls accessible.
- Ready and End Speech still use their original authenticated, Host-validated paths.

### Critical AI failure

- Backend and Unity use **120 seconds including queue/wait time for each critical request**. A valid response must arrive **before** 120 seconds; exactly 120 is expired. Unity's request timeout uses the remaining allowance, and the Host watchdog also checks queued/running requests. Backend cancellation includes inference queue wait.
- Lobby warmup/readiness reports the new deadline. Unready/backend failure blocks startup and retains retry feedback. The warmup transport allowance accommodates the existing cold-load and paired checks; it does not extend gameplay request deadlines.
- A stage/counter slot now works on a private audience preview: profiles, support, exposures, recipient budget, deduplication and visual state are copied. Public reactions may be provisional. Permanent audience state, stage Overall and donation commit only when **both finals** succeed.
- On timeout or evaluation failure, the Host marks that exact slot Invalid, discards its preview, restores permanent visual state, retires transcripts/requests and clears result values. Neither role keeps a partial contribution or spends permanent counterpropaganda budget. Prior successful turns remain intact. Invalid slots never update prior-speech evaluation context.
- Both owners receive their own Invalid final with no numeric score (`quality = -1` is the existing absent-score sentinel). Speech results and the city summary label the slot SKIPPED / INVALID. Only slot validity is added to public network state.
- Timeout feedback is exactly: **“AI değerlendirmesi zaman aşımına uğradı — bu tur etkisiz.”** Other critical service/invalid-evaluation failures show a distinct failure message and also consume the slot safely.
- Normal slots 1–5 advance through the existing synchronized five-second role transition. Slot 6 follows the existing ten-second city-summary boundary. Late, duplicate, old-turn and old-city results cannot commit again. Player disconnect still cancels the match.

The `llama3.1:8b` model, prompt/schema/options block and scoring rubric are unchanged. First Overall initialization, subsequent 80/20 update, donation formula, counter influence formula/cap, six slots per city and four Ready gates are unchanged.

## Actual test evidence

All evidence paths below are relative to the repository. Synthetic evaluation values are explicitly test-only; they are not Ollama accuracy or microphone evidence.

| Check | Observed result | Evidence |
|---|---|---|
| Backend regressions | **93 passed, 0 failed**, approximately 2 seconds test execution | `Logs/Task7_5PhaseF/backend/phase-f-backend.trx`, `backend-isolated.txt` |
| Backend simulated deadlines | 119 and 119.999 seconds accepted; 120 and 120.001 rejected with 504. Two queued requests expire at 120; both can succeed at 119.99 without resetting queue wait. Inference concurrency remains one. | New deadline tests in `SpeechTests.cs`, `ManualSpeechClock.cs` |
| Backend startup/DI | Updated evaluator resolves; invalid speech returns HTTP 400 on temporary loopback port 5171. No model request. | `backend-startup-result.txt`, `backend-restart.log` |
| Unity focused chain | Task 1–7 and Phases A/C/D/E model checks plus Phase F checks pass; repeated as part of both clean builds | `editor-checks.log`, `build-clean.log` |
| Atomic state model | Five cities, 30 slots: 20 valid and 10 discarded. Invalid previews leave support, exposures, cap budget, Overall and balances unchanged. Five locked snapshots remain immutable; locked cities reject new previews. | `RallyPhaseFChecks.RunChecks`, `build-clean.log` |
| Unity deadline/parser | 119/119.99 accepted, 120/120+ rejected; Invalid record rejects late response and has no fabricated score. Existing schema, ownership and stale-identity checks pass. | Same Editor chain |
| Real Fusion two-peer atomic flow | Six slots: **Valid, Invalid, Invalid, Valid, Valid, Invalid**. Slots 2 and 6 simulated timeout; slot 3 simulated service failure after the stage final was complete. No lasting partial effects; duplicate commits/invalidation and late results rejected. Both peers received their own final status. | `atomic-network/3e11bd2993564f30842d57c14a34154b/{host,client}-results.txt` |
| Timing/continuation | Slot 1 transition began at Host tick 1849 and next speech at 2169: 320 ticks = 5 seconds at 64 Hz. Final invalid slot entered summary at tick 4115 and Ready at 4755: 640 ticks = 10 seconds. Continued to City 2, then actual Client shutdown caused Host cancellation. | Same atomic network logs |
| Lobby block | Both players Ready remained in lobby until controlled readiness success; no fake turn or city started while AI unavailable. | Same atomic network logs |
| Four Ready gates | Five-city seeded-boundary fixture passed single Ready, duplicate/stale/foreign Ready rejection, Host authority, identical 3-second countdown deadlines, 15-second preparation, resets, five private immutable snapshots and ElectionNightPending without a fifth gate. | `ui-network/5aca37a375df4d1dab3d80de5e4a2536/`, `ui-run.txt` |
| Development UI | Host 1920×1080 / Client 1366×768: all secondary panels, owner filtering, private finance, local history, Tab toggle/cursor properties and non-gameplay authority checks passed. Debug stayed separate. | Same directory, `*-hud.txt`, PNG captures |
| Corrected Release UI | Same resolutions: complete city labels, owner-only results/history/finances, no raw transcript in display payload, no Debug button; Tab capture/release and Ready-wait disconnect passed. | `release-ui/8ebcccd2bd5b4b4fb196175586706668/`, `release-ui-run.txt` |
| Clean deliverables | Both builds succeeded, contain no temporary driver/Editor types, and both stayed running during an eight-second headless startup smoke check without exceptions. | `clean-build-checks.txt`, `clean-start-result.txt`, `*-clean-start.log` |

The two-peer atomic fixture uses controlled evaluator records and an injected clock, exercising production Host update/commit/failure paths and real Fusion RPC/snapshot delivery. Backend HTTP/model-response handling is covered separately by focused tests. It is **not** a real Ollama campaign. The five-city Ready fixture seeds the already-verified speech boundary instead of repeating 30 model evaluations.

Inspected corrected captures include [Client preparation](Logs/Task7_5PhaseF/release-ui/8ebcccd2bd5b4b4fb196175586706668/client-preparation.png), [Client minimal rally HUD](Logs/Task7_5PhaseF/release-ui/8ebcccd2bd5b4b4fb196175586706668/client-hud.png) and [Host Overall panel](Logs/Task7_5PhaseF/release-ui/8ebcccd2bd5b4b4fb196175586706668/host-overall.png). Their city distribution was 44/4/12/24/10/6%, totaling 100%, and matched both peers' authoritative public city data. Development Ready-countdown captures also show both players Ready and the synchronized three-second clock.

### Failed attempts and corrections

- First backend test output targeted files held by the existing running service. Tests were rerun successfully in isolated artifacts; the service was not stopped.
- First atomic fixture asserted readiness before the Client finished joining. The fixture now waits for both Ready before measuring the blocked lobby. Corrected six-slot run passed.
- First city-list captures clipped some label endings. Fixed column width; corrected Release captures passed inspection.
- First isolated backend startup used `--urls`, which the existing Commander loopback configuration overrides. Retried with `--Commander:LocalServerUrl=http://127.0.0.1:5171`; startup and validation passed. No production binding/configuration was changed.

No unresolved automated gameplay/build failure remains. Headless clean starts report the expected Null graphics/video-decoding notice. No new recurring runtime exception was found in the focused successful player logs.

## Deliverables and preservation

| Configuration | Complete build folder | Build time | Files |
|---|---|---:|---:|
| Development | [Builds/Task7_5PhaseF](Builds/Task7_5PhaseF) | 24.643 s | 309 |
| Release | [Builds/Task7_5PhaseFRelease](Builds/Task7_5PhaseFRelease) | 21.060 s | 189 |

Launch `PoliticiansNeverLie.exe` inside the chosen folder. Both identify **7.5F.1** in `BUILD_INFO.txt` and the connection screen. Burst `DoNotShip` artifacts were excluded from delivery.

Gameplay assembly SHA-256:

- Development: `198c60c06aea6eebc936583a09a5d1002f1577418ab72a2ff16621ff7c416ea0`
- Release: `ae428e350c5edcde6dc74539648e665732a6b62fced38511c551f965732f64d0`

`Logs/Task7_5PhaseF/build-artifacts.json` records every delivered file hash. All `Assets/Game` C# sources matched the clean clone at build time. Temporary probes and their metadata were removed before both clean builds; binary checks found no Phase F/HUD/Ready/campaign/turn/evaluation/audience/performance/lifecycle probe or Editor checker. Development diagnostics are present only in Development. Verification-only builds under `Logs/Task6/CleanProject/Builds/*Verification` must not be distributed.

Prior build directories were not overwritten; their captured gameplay assembly hashes remain unchanged. `preservation.txt` records baseline checks. The rubric and exact model/prompt/schema/options block are unchanged; microphone and project settings match the starting copies. The STT service source tree has no Git diff. Historical Phase E instructions still describe the former rules; use the following Phase F overrides.

## Startup and manual two-PC checklist

1. Send the **entire** matching Phase F build folder through LocalSend, preferably as a ZIP; extract it on PC 2. Include `_Data`, `MonoBleedingEdge`, `UnityPlayer.dll` and all other delivered files, not just the executable. Preserve old builds. LocalSend transfer was not performed here.
2. Each PC runs its own microphone and STT at `127.0.0.1:8765`. Follow [SECOND_PC_SETUP.md](Tools/SpeechToText/SECOND_PC_SETUP.md), substituting these Phase F builds for its older build reference: Python 3.12, Whisper Small, CPU INT8, first model download, then local-cache/offline startup. No audio persistence or new STT dependency was introduced. Client needs neither Unity Hub nor Ollama/backend.
3. Keep Ollama `llama3.1:8b` and PoliticalAI on the designated Host only. **Restart/rebuild the Host backend with the updated source before using Phase F.** The old running backend was deliberately left untouched and may still advertise 20 seconds; Phase F readiness rejects that mismatch. Stop the old backend in its own console, then from the repository root run:

   ```powershell
   dotnet run --project .\Backend\PoliticalAI\PoliticalAI.csproj --no-launch-profile
   ```

   Existing configuration binds the backend to `http://127.0.0.1:5166`. Keep backend, Ollama and STT on loopback; no public exposure or Client-to-Host backend proxy is needed. Leave model/rubric settings unchanged.
4. On Host choose Create room; Client joins the same room. With backend stopped/unready, both Ready must stay in the lobby with error/retry feedback. Start the backend and use Retry AI readiness. Photon connectivity is required.
5. Test physical Tab presses and holding Tab at lobby, preparation, both rally roles, summary and each Ready gate. During rally, verify lock/hide → unlock/show, zero unintended movement/look, retained HUD/city list, and no accidental Ready or End Speech. Check focus loss/return, Escape, button keyboard activation and mouse clicking. Outside authorized rally control, the cursor must remain free.
6. Check the six city values and 100% total on both PCs during preparation and live speech, with panels closed/open. Check 1920×1080 and 1366×768, then swap resolutions and Host/Client roles. Read public Overalls and only your own finances/results. No hidden votes or NPC allegiance should be visible.
7. Wait for MIC LIVE and speak different Turkish phrases simultaneously. Verify each player's own STT/final results. A valid turn commits its effects once; first Overall and later 80/20 updates retain their established behavior. No new microphone test or real Ollama benchmark was run for Phase F.
8. For one optional manual timeout check, use a controlled test evaluator/blocked response on Host loopback; do not alter the 120-second game setting. Affected stage and counter must both become unscored Invalid, show the Turkish timeout message, leave prior Overall/money/permanent support unchanged, consume just that slot and continue. A stopped/unavailable service should fail safely too. Do not use this fault injection in a real match.
9. After six slots, verify ten-second summary, single-player Ready waiting, both Ready, three-second countdown, fifteen-second preparation and reset at all four boundaries. City 5 must stop at ElectionNightPending. Disconnect during speech, wait and countdown must still cancel with no winner.

## Remaining limitations

- No physical two-PC, microphone, real Ollama inference or manual OS keyboard/mouse test was performed in Phase F. Automated method/cursor checks and rendered captures do not establish physical input feel or hardware/service-contention latency.
- Clock tests avoid repeated two-minute waits. They establish deadline/state behavior, not warmed/cold inference speed or worst-case network scheduling.
- First-frame IMGUI captures at phase changes can show transient button-label layout clipping; settled rally/panel captures are readable. Physical transition smoothness and unusual DPI/aspect ratios remain manual checks. The corrected city labels were readable in both target-resolution preparation and rally captures.
- Public crowd reactions are provisional until both finals commit; invalidation restores the previous permanent visual state. They must not be interpreted as permanent votes before success.
- Phase B semantic scoring concerns remain deferred exactly as requested. No new scores, political rubric changes or fallback model were introduced.

**Stop point: Phase F verified, subject to the explicitly listed manual hardware/UI checks.**
