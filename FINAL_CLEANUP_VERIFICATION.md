# Final Cleanup — player UI and development diagnostics

**PASS — Final Cleanup completed.** Version: `FinalCleanup.1`. Scope: presentation text and diagnostic visibility only. Local test builds, no public distribution, commit or push. Physical two-PC acceptance remains deferred.

## Audit and changes

| Area | Before cleanup | Final behavior |
|---|---|---|
| Menu / connection | Raw `ShutdownReason`, exception message and missing-prefab/build details could reach the normal menu. | `PlayerStatusText.ConnectionError` supplies actionable room/full/not-found, input-validation, connection or scene-load feedback without echoing arbitrary technical strings. Existing logs/callbacks remain. |
| Lobby / Ready | Readiness line plus raw `AIState` (Ollama warmup, paired timing, backend errors). | One player-friendly readiness line, with the existing Host retry control. Readiness authorization and Ready gating are unchanged. |
| Rally HUD | Raw capture/service strings, segment details and raw AI status/deadline text. | Recording cue, opening/waiting/transcribing/unavailable messages and concise evaluation status. Exact approved invalid-turn timeout/failure messages retained. |
| Speech notebook / popups | Exact transcripts with `COMPLETE CONFIRMED STT` / `PARTIAL STT / TURN INVALIDATED`; arbitrary evaluation error text. | `COMPLETE CONFIRMED TRANSCRIPT` / `PARTIAL TRANSCRIPT / TURN SKIPPED`; safe evaluation error explanation. Transcript body, punctuation, length, owner/city/role/slot selection, scores and explanations are unchanged. |
| City summary / Ready gates | Obsolete “next boundary” / “checkpoint” election wording. | Election-night preparation wording; same city scores, donations, names, 10-second summary, four Ready gates and synchronized countdown. |
| Election / runoff | “Runoff AI / STT”, “Host-seeded draw”, “Final scenes pending”, TV “AUTHORIZED FINAL CITY VOTES”. | Plain evaluation, draw, victory-celebration and final-city-votes labels. Same public current-city data and revealed-result guards. |
| Phone | “Purchase confirmed by Host.” | “Purchase confirmed.” All own balances, options, costs, receipts and bluffing retained. |
| Balcony / warehouse | Raw voice error/status text, including “no STT or AI”. | Clear microphone/listening/delayed/error status. Existing controls, timers, celebration, one shot, WIN statistics and menu lifecycle retained. |
| Developer HUD | In-match Debug button already Development-only; hidden by default. Setup errors had no optional dedicated panel. | Existing in-game performance/verbose owner-only panel retained, with voice status. New optional Development-only setup diagnostics at right; normal lower-left menu remains unchanged in Release. |
| Legacy standalone AI test GUIs | Disabled by launcher normally, but their `OnGUI` methods still compiled into Release. | Both legacy `OnGUI` methods compile only for Editor/Development, even if a component is accidentally re-enabled. Request/evaluation logic is not changed. |

Concrete replacements include `Warming Ollama and checking two-player latency...` → `Yapay zekâ hazırlanıyor...`; `STT unavailable: start Tools/SpeechToText/Start-Stt.ps1` → `Mikrofon konuşma hizmeti kullanılamıyor. Yerel hizmeti başlatın.`; `ElectionNightPending` presentation → `Seçim gecesi hazırlanıyor`; backend exception text → an understandable retry/error message. This is not a complete localization pass; existing English gameplay labels are intentionally retained.

## Diagnostic and privacy boundaries

- Normal Release UI contains no Debug/Diagnostics entry, build/version label, frame profiler, legacy AI test GUI or manual evaluation acknowledgment button.
- Development: **Diagnostics** in setup/lobby opens the optional right-hand panel. During gameplay, **Debug** opens performance diagnostics; verbose own STT/AI details are opt-in. Default is closed. Version appears only there (Unity's Development watermark is expected in Development players).
- New setup diagnostics reads only local connection state, existing public readiness and local microphone diagnostics. In-match diagnostics continues using owner-targeted evaluation data. No host-private snapshots, purchase ledger, opponent balance or opponent transcript accessor was added.
- The public TV still reads only current reported/revealed information. Future-city poisoned-record regression remains enforced.
- Exact own transcript review is an approved player feature and is deliberately not filtered, shortened or rewritten. Synthetic text mentioning test/STT in verification screenshots is fixture transcript content, not a shipping overlay.
- Errors still prevent startup or indicate the affected invalid turn as before. No error causes a substitute score, changed timeout or changed cancellation path. No per-frame logs were added.

## Focused automated evidence

Unity `6000.3.9f1`, Windows64. Local rendered Host at 1920×1080 and Client at 1366×768; deterministic fixtures/accelerated clocks, no full Ollama campaign and no microphone capture.

- [Successful verification/build log](Logs/FinalCleanup/verification-build-final.log): existing Task1–9B deterministic chain, UI contrast/layout/input/history/privacy, Phase4 mixer/17 clips/96 motion samples, plus new status sanitization/gates. Includes 1,383,120 election tick samples, 15,360 phone mask/population cases, history ownership/exact text, first/subsequent Overall, timeout atomicity, Ready gates and winner/finale rules.
- New sentinel-error tests ensure arbitrary HTTP/URL/stack/error payloads do not reach normal player messages; opening microphone cannot falsely show MIC LIVE. All known phases have presentation labels. Safe fallback messages remain nonempty.
- [Release rally run](Logs/FinalCleanup/rally/4f3f8fd9b56b4655a64742d8ce18b129/): both peers passed custom Turkish names/duplicate badges, lobby/readiness retry/countdown, preparation, authorized early speech end, stage/counter evaluation display, exact transcript modal and Tab/input isolation. Audio checks passed 17 clips, six buses, hover throttling/mute and authoritative boo→cheer→neutral once per edge.
- [Menu/configuration captures](Logs/FinalCleanup/menu/): Release and Development at both resolutions; configuration reflection checks assert legacy OnGUI/setup diagnostic fields absent in Release and present in Development. Captures include normal menu, controlled connection failure, audio settings and opt-in Development diagnostics.
- [Corrected Release election/phone run](Logs/FinalCleanup/phone/complete-722a78492f5246a08bca31bdc15a72f4/): PASS both peers. Public TV agreement, four hidden future-city records, correct pre/final reveal, own-only balances/purchases, bluffing, receipt sounds, exact costs, duplicate/stale rejection, 15-second clock, movement blocking, footsteps, Tab and disconnect cancellation/cleanup. Original five snapshots/Overall unchanged.
- [Release balcony/warehouse run](Logs/FinalCleanup/finale/integrated-client-d4dae583d8124966a781f916c04ab04e/): PASS both peers. Same winner/roles, 60-second balcony clock and early completion, imported cheering/motion, winner-only E, duplicate/stale rejection, one imported shot per peer, synchronized six-second action, unchanged election/finance/Overall, terminal WIN, menu return and fresh lobby. Synthetic PCM transport checked, not physical microphone/listening.
- Both ordinary fixture results and separate `*-audio-results.txt` files were inspected: no FAIL in the successful runs. Actual capture sizes are recorded in peer logs.

Inspected examples: [768p safe connection error](Logs/FinalCleanup/menu/release-1366-error.png), [768p opt-in Development diagnostics](Logs/FinalCleanup/menu/dev-1366-diagnostics.png), [1080p audio settings](Logs/FinalCleanup/menu/release-1920-audio.png), [768p notebook](Logs/FinalCleanup/rally/4f3f8fd9b56b4655a64742d8ce18b129/client-final-notebook.png), [768p private phone](Logs/FinalCleanup/phone/complete-722a78492f5246a08bca31bdc15a72f4/client-purchased-menu.png), [1080p balcony](Logs/FinalCleanup/finale/integrated-client-d4dae583d8124966a781f916c04ab04e/host-balcony-ui.png), [768p WIN](Logs/FinalCleanup/finale/integrated-client-d4dae583d8124966a781f916c04ab04e/client-match-complete.png). No new overlap/clipping observed. Empty WIN campaign statistics in the seeded finale fixture are correctly shown as unavailable, not fabricated.

## Verification corrections and warnings

- Initial isolated check run lacked the approved root `load_screen.png` needed by an existing image-hash test. Copied the existing approved root file into the isolated project; imported image unchanged.
- A new source assertion initially assumed LF instead of Windows CRLF. Normalized only that assertion; subsequent full check chain passed.
- Removing Release test GUIs exposed two legacy unused-field warnings. The GUI-only question field is now Development-only; the retained legacy loading-state field has a narrow documented CS0414 suppression because its reader is the Development GUI. No evaluation behavior changed.
- Two initial phone test attempts failed the second Tab assertion. The fixture assumed FPS capture persisted across frames despite window focus/capture changes; the old runs did not instrument that precondition, so an exact OS-event cause was not established. Existing input code releases on focus loss. The corrected temporary fixture establishes the FPS precondition immediately before testing Tab release and records focus/capture state; it passed both peers without changing production input code. Physical foreground interaction remains a manual check.
- One `Curl error 42: Callback aborted` appears in the successful Host finale log during controlled request cancellation, as in prior Phase4 evidence. It did not fail the fixture. Unity batch licensing token-refresh warnings remain environmental. Final clean builds contain no C# compiler warnings/errors; both clean player startup logs contain no error/exception/warning matches.

## Build and preservation evidence

| Configuration | New complete build folder | Files | Bytes | Unity build time |
|---|---|---:|---:|---:|
| Development | [Builds/FinalCleanupDevelopment](Builds/FinalCleanupDevelopment/) | 311 | 242,503,994 | 25.89s |
| Release local test | [Builds/FinalCleanupRelease](Builds/FinalCleanupRelease/) | 191 | 174,873,672 | 18.93s |

Launch `PoliticiansNeverLie.exe` within the complete folder. Both include `BUILD_INFO.txt` and unchanged `AUDIO_CREDITS.txt`. Prior verified builds were not overwritten.

- [Clean build log](Logs/FinalCleanup/clean-builds.log): fresh clean Development and Release builds, successful Unity exit0 and the full deterministic check chain.
- [Binary checks](Logs/FinalCleanup/clean-binary-checks.txt): no SmokeProbe/editor-check types; required audio/animation/presentation types retained. Release has no legacy test `OnGUI`, setup diagnostic fields or diagnostic draw-method content. Development retains diagnostics. Constants remain AI120/review30/count30/phone15/runoff30/balcony60/warehouse30+6 seconds.
- [Artifact hashes](Logs/FinalCleanup/build-artifacts.json): copied files individually hash-verified; DoNotShip directories excluded. Release Assembly-CSharp SHA256 `2701f657522707909e4dc01a1cb73928d82974cc48dcd55c3fef0fd6f36c8579`.
- [Removed drivers](Logs/FinalCleanup/removed-drivers.json): six temporary drivers removed before clean builds; external verification source retained under Tools only.
- [Clean startup](Logs/FinalCleanup/startup-results.txt): both final EXEs passed seven-second hidden headless bootstrap, no session started and no microphone captured.
- [Preservation audit](Logs/FinalCleanup/preservation.json): 17,600 baseline files, including 14,429 prior build files; no missing file or changed prior build. Only eight existing presentation/legacy-GUI/version files changed. Gameplay controllers, launcher lifecycle/input/networking, microphone/STT, AIManager/scoring, voice transport, audio/animation assets and imported art retain baseline bytes.

Changed existing files: `FusionLauncher.UI.cs`, `.Notebook.cs`, `.ResultsUI.cs`, `.PhoneUI.cs`, `ElectionTelevisionState.cs`, `RallyBuildInfo.cs`, and the GUI compile guards/storage in `CommanderClient.cs` / `SpeechEvaluationClient.cs`. New runtime presentation files: `PlayerStatusText.cs`, `FusionLauncher.DiagnosticsUI.cs`. New editor/build/verification helpers and this report are scoped to cleanup. No new dependencies.

The complete Task1–9B loop was checked through deterministic regressions and focused local multiplayer fixtures, not replayed end-to-end with physical microphones/Ollama. City-summary/Ready/runoff combinations have source/model/layout coverage here; exhaustive live interaction in those screens remains in the manual checklist. No remaining focused automated failure or observed new layout issue.

## Manual Final QA checklist

1. Transfer the complete matching Release directory to each PC; use the existing independent local STT services and designated Host backend/Ollama. Do not use temporary verification builds.
2. At both target resolutions, enter Turkish names, create/join, observe readiness/error/retry, Ready and countdown. Verify the background remains until gameplay and the menu stays lower-left.
3. Confirm actual MIC LIVE/recognizing/unavailable messages against real hardware. Review exact full and partial transcripts, all notebook tabs/popups, own donations, city summaries and four Ready gates. Try Tab, Escape, End Speech and focus loss/re-entry.
4. Verify election TV/public counts, private phone purchases/bluffs, runoff, balcony, warehouse interaction and WIN/menu return. The exact public/private information boundaries must remain unchanged.
5. Verify all six audio categories, feedback, crowd reactions, phone sounds, footsteps, applause, one finale shot and avatar animation while using panels. Automated event counters are not a listening or physical microphone test.
6. Development only: open/close setup Diagnostics and gameplay Debug; confirm normal Release has neither. Detailed own-data diagnostics are for local developers, not a public support-data export.
7. Existing limitations remain: balcony voice is winner→observer; warehouse transport is duplex. This cleanup does not widen voice permissions. Some imported audio provenance remains UNVERIFIED as documented in the shipped credits; these are local test builds, not public-release clearance.

No UI redesign, AI/STT/model/rubric change, gameplay timer change, networking/authority change, new art/audio asset or unrelated system work.
