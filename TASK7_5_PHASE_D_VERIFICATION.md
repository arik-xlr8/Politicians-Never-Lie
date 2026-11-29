# Task 7.5 Phase D — Clean gameplay UI

Project: Politicians Never Lie · Unity 6000.3.9f1 · 29 November 2026

Status: Phase D implementation, focused automated verification, target-resolution screenshot inspection and clean builds complete. Physical control and two-PC microphone checks remain explicitly manual below.

## Scope and audit

Phase D reorganizes the existing IMGUI presentation. No UI framework, package, character art or environment was added. Production remains `llama3.1:8b`; Phase B semantic calibration remains deferred.

The previous launcher combined the connection menu, lobby, role/timer HUD, microphone diagnostics, AI transcript/results, public Overall and economy in several overlapping areas. Microphone/AI/Overall information was repeated. The legacy speech/commander tools could open separate prototype overlays. Detailed owner-targeted evaluation displays were compiled out of Release, preventing ordinary Release players from inspecting their scores. The old economy text also advertised future election-night spending.

## Changes

- A resolution-scaled header contains current city, five-city progress, live speaker/role, phase and the existing authoritative countdown. The footer contains microphone/STT and essential AI status, panel controls, explicit FPS capture and the existing authorized End Speech action. During captured FPS play, the footer shows control hints instead of overlapping disabled buttons.
- Overall shows all six axes for both **public** profiles. An unestablished profile says so rather than inventing a score. Available owner-only stage explanations identify the speech they explain; they are not presented as explanations of the weighted Overall aggregate.
- Speech Results shows only the local owner's updates/finals, distinguishes stage speech from counterpropaganda, and includes effectiveness, all five criteria, explanation and errors. Silence remains explicitly unscored. A bounded local history retains at most 30 city/speech finals and replaces duplicate updates.
- Economy contains only own balance and own donation receipts. City Summary contains own three stage scores and own city donations. Neither reads NPC allegiances, locked vote snapshots, host-wide evaluation records or opponent finances.
- The existing ten-second city summary, four Ready gates, both Ready flags, three-second countdown and final ElectionNightPending boundary have dedicated presentation. All buttons call the existing authority-checked methods. There is no final-city Ready gate or election-night gameplay.
- Verbose owner STT/transcript and AI diagnostics are in a collapsible Development/Editor-only overlay, hidden initially. Legacy speech/commander panels stay disabled. No raw transcript or network log appears in the normal HUD.
- Opening/closing a panel clears accumulated movement/look and releases capture. Closing a panel never captures automatically. Resume FPS explicitly captures; Escape releases/closes; Tab opens Overall **only while FPS is captured**, leaving Tab available to normal UI focus navigation otherwise. New sessions reset local panel/history selection.
- Existing owner-targeted result delivery is enabled in Release, with ideology reasons added to the presentation DTO. Release excludes the raw transcript from that DTO. A long Development transcript cannot crowd out scores/reasons: presentation falls back to omitting that text under the existing 16,000-byte limit. The owner's local STT diagnostics remain available. No scoring or backend API contract changed.
- The existing microphone-selection code is callable from the clean connection/lobby panel. Capture, segmentation, transcription and cleanup logic are unchanged.

## Automated and rendered evidence

Evidence root: `Logs/Task7_5PhaseD/`. All scoring values in UI fixtures are **synthetic verification data**, not new Ollama measurements. Physical microphones were disabled. These tests do not establish speech recognition accuracy or model quality.

| Check | Actual result / evidence |
|---|---|
| Existing model/regression chain | `checks.log` and clean build log: Task 1–7, Phase A and eight Phase C checks pass. Includes 256 city orders/1,280 distributions, six-speech rules, transcript identity/order/duplicates/flush/failure checks, strict AI results and exact 20-second deadline, NPC cap/decay, 80/20 Overall, donations, 64 five-city simulations and private immutable snapshots. |
| Focused HUD checks | Non-overlapping regions at 1366×768 and 1920×1080; minimum 14-point design text scales to approximately 14.93 and 21 pixels. Default panels/debug hidden; all panel open/close actions clear movement/look and leave capture off; owner filtering, Host-only targeted RPC metadata, unscored silence and distinct phase labels pass. |
| Four Ready gates, Development | `network/8979d18ae6434e03a0c8b1be2754bf07`: two real local Fusion peers complete all four gates/five cities using seeded final city data. Single Ready waits; duplicate, stale, wrong-session and premature requests are rejected; both peers share countdown deadlines; all readiness resets and 15-second preparation checks pass. Five locked snapshots remain private and immutable; City 5 reaches ElectionNightPending without a gate. |
| Private presentation | Both peers receive their own distinct quality values, six reasons, history and balances through production owner delivery. Repeated delivery replaces the final instead of appending it. Foreign-owner local updates are rejected. Own history survives the next city. Release asserts raw transcript text is absent. These checks appear in each peer's `*-hud.txt`. |
| Release countdown/disconnect | `release-network/73bffdf7f83641ae9c9506e1d6d639dd`: owner result delivery and a real three-second Ready countdown pass in Release; client disconnect cancels, clears Ready/timer state and preserves locked votes with no winner. |
| Development rendered UI | `screens/bb614c1b9cde4324a2bb792d6043d7e3`: actual visible-window screenshots, Host at 1920×1080 and Client at 1366×768. Inspected minimal HUD, Overall, results, economy, summary, debug, single-Ready and countdown captures. Turkish text renders correctly; longer explanations scroll within the panel; End Speech is present for the stage speaker and absent for the counterpropagandist. No managed/UI exceptions in this successful run. Countdown-disconnect regression also passes. |
| Release rendered UI | `release-screens/3bd414b1e4f94fa99182bbcc328ad886`: final-source Release passes owner delivery, all eight panel actions and disconnect while waiting after single Ready. Inspected 1366×768 counterpropaganda results and 1920×1080 stage-speaker economy: own values only, correct role/actions and no Debug control. No managed/UI exceptions in this successful run. |

The gates fixture seeds six completed speeches per city and retains the real transition timers and authenticated RPCs. It is **not** a repeat of a 30-speech real-Ollama campaign. The normal gameplay inputs were not used to create those synthetic scores.

Screenshot acquisition had two discarded approaches: hidden player windows produced black ScreenCapture images (and did not dispatch IMGUI repaint); an attempted render-target probe caused a URP reentrancy exception. Neither is accepted as visual evidence or shipped. After explicit user permission for visible windows, the corrected probe used ordinary ScreenCapture on the actual UI. The successful `screens/` evidence supersedes those attempts. Native computer-use inspection could not connect to its Windows pipe; no OS mouse/keyboard click test is claimed.

## Builds and reproducibility

Deliver the complete folders, not just the executable:

- Development: `Builds/Task7_5PhaseD/PoliticiansNeverLie.exe`
- Release: `Builds/Task7_5PhaseDRelease/PoliticiansNeverLie.exe`

`build-clean.log` records successful clean builds in **26.37 seconds Development / 19.82 seconds Release**, with the complete focused check chain passing for each. Copied deliverables contain **308 files / 173,115,058 bytes** and **188 files / 105,548,264 bytes**, respectively. Burst `DoNotShip` output is excluded. `build-artifacts.json` records every delivered file's SHA-256 hash.

Gameplay assembly SHA-256:

- Development: `232a0256c6c5cbef062f39522384824b430f0b3e06477c622f2c932279edf61b`
- Release: `e4e65b1c19c14421a4ebac4b187d7354bf6ce19fd8fb5225c4872af314e51310`

Binary checks found none of the HUD, Ready, turn, campaign, evaluation or audience smoke-driver types, nor the Editor-only HUD check type, in either delivered gameplay assembly. Both retain `RPC_PrivateEvaluationView` and own result history. `source-parity.json` confirms **88 source/metadata files** match the clean isolated build project, which contains no smoke drivers.

`protected-after.json` compares **99 recorded files**: only the four intended existing files changed (launcher, evaluation presentation DTO/bridge and microphone selector); none disappeared. Recorded backend/STT/gameplay sources and prior build assemblies stayed unchanged. The new UI partial and Editor checks are additional files. Existing Task 7, Phase A and Phase C builds were not overwritten. `git diff --check` passes with line-ending notices only.

Both copied clean builds also remained running for **20 seconds** in a headless startup smoke check with microphone capture disabled and **zero detected managed errors** (`startup-results.json` and `startup-*.log`). This is startup evidence only, separate from the instrumented visible screenshots. Test-owned players were stopped after checks; no existing STT/backend service was replaced.

Unity menu: **Tools > Political Mayhem > Task 7.5 Phase D > Run checks**. Batch entry point: `RallyHudChecks.RunChecks`. Clean build entry points: `RallyHudChecks.BuildWindows`, `BuildRelease`, or `BuildDeliverables`.

The removable probe is stored under `Tools/Verification/RallyHudSmokeProbe.cs`, outside Unity Assets. To reproduce multiplayer captures in an isolated project only:

1. Copy that probe and the existing `RallyCityReadySmokeProbe.cs` into the isolated project's Assets. For the Ready fixture's Release verification build only, remove its outer Development conditional. Increase its first-city seed delay from `.4f` to `21f` to allow the eight UI capture steps; other city delays/timers remain unchanged. Increase its fixture deadline from 280 to 320 seconds.
2. Build `RallyHudChecks.BuildVerification` or `BuildReleaseVerification`. Never distribute those instrumented folders.
3. Run `Tools/Verification/Run-RallyHudSmoke.ps1 -VisibleCapture` with the matching player path. `-Mode disconnect-wait` and `disconnect-countdown` provide shorter focused cases. The visible switch opens two test windows and they close automatically. Hidden runs can verify networking but cannot verify rendering on this machine.
4. Remove both probes and their metas from the isolated Assets before clean builds. No test driver belongs in the main project Assets or deliverables.

## Manual two-PC verification

1. Copy the same complete Phase D build to both Windows PCs. Follow [the existing second-PC STT guide](Tools/SpeechToText/SECOND_PC_SETUP.md): Python 3.12, local Whisper Small CPU INT8, one independent localhost service on port 8765 per PC, no audio persistence. Start the existing PoliticalAI backend/Ollama on the Host with `llama3.1:8b`; retain the existing 20-second deadline. Client STT must point to its own localhost, not the Host.
2. Create/join the same room. Verify connection/loading/error feedback, independent microphone selection and lobby Ready. Test one PC at 1920×1080 and the other at 1366×768, then swap. Wait for **MIC LIVE** before speaking.
3. With both roles, explicitly Resume FPS; test WASD/look, Escape release, Tab-to-Overall while captured, panel opening/closing and focus loss. While any panel is open, keyboard/mouse actions must not move the avatar or end speech. Verify Tab/Shift+Tab and keyboard activation of focused buttons, scrolling long explanations and mouse hit targets. Closing a panel must require explicit Resume FPS to recapture. Only the stage speaker gets End Speech.
4. Use distinct simultaneous real Turkish speech on the two PCs. Inspect own transcripts/errors in Development Debug and own scored results in Speech Results. Release must show results without Debug. Verify stage/counter labels, all five criteria, public Overalls, own-only reasons/finances and city receipts. Confirm no opponent balance, transcript, NPC allegiance or locked vote totals appear anywhere.
5. After six speeches/final evaluations, observe the ten-second summary. Ready one player only; verify the wait and both status labels. Ready the other; compare the synchronized three-second countdown and subsequent fifteen-second preparation. Repeat across four gates; readiness resets. After City 5, verify ElectionNightPending with no winner or extra Ready gate.
6. Exercise a stopped STT service, unavailable microphone, AI wait/failure and disconnect while waiting/while counting down. Verify readable feedback, unchanged cancellation rules, no winner and no accidental control capture. Do not extend the AI timeout to make a test pass.

## Limitations

- The successful visible screenshots and automated panel actions verify presentation and local action-state handling, not physical mouse hit testing, keyboard focus/activation or actual cursor-lock feel. Those checks remain manual because native UI automation was unavailable.
- No new physical microphone test, two-computer/WAN rally or expensive Ollama campaign was run in Phase D. Existing STT/AI workflow evidence is preserved; synthetic display scores are not semantic scoring evidence.
- No clipped or overlapping content was found in the inspected target-resolution captures. Long explanations intentionally require scrolling. Other aspect ratios, smaller resolutions, unusual OS DPI/accessibility settings and localization are not exhaustively verified. The UI is still IMGUI with standard button styling, not final visual art.
- Explanations are available only for the local player's scored stage speech. Opponent Overall is public; opponent private explanations are not replicated. Historical panels are session-local, not persisted across restarts.
- Gameplay rules, authority, scoring, model, votes, NPC influence and financial formulas remain unchanged. No Phase E, Task 8, commit or push is included.
