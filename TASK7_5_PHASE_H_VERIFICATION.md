# Task 7.5 Phase H — UI theme and layout verification

Date: 2026-11-29. Original Phase H: **7.5H.1**; latest loading-background correction: **7.5H.2**. Unity **6000.3.9f1**, Windows x64.

**Result: Phase H implemented and focused verification passed.** No Task 8, commits or pushes. Existing uncommitted work was preserved. Physical two-PC, microphone and human keyboard/mouse testing were not performed in this phase.

## Loading-background correction — 7.5H.2

**PASS.** The existing Unity-managed `Assets/Game/Resources/load_screen.png` now stays visible from the initial game menu through Host/Create, Client/Join, connecting, the two-player lobby, waiting for Ready and the initial match-start countdown. The shared Create/Join menu was retained; no new menu or gameplay screen was introduced. The background disappears at the first `CityPreparation` phase and remains excluded from speeches, counterpropaganda, results/review, city summaries and inter-city Ready screens.

The only runtime behavior change is the `ShowLoadingBackground` visibility predicate: an idle menu no longer requires `connecting == true`. The existing aspect-preserving full-screen drawing, texture import, tint, missing-image fallback, parchment cards, Overall placement and input handling are unchanged. The version label changed to 7.5H.2. No match, networking, Ready, scoring, STT or backend code changed.

### Focused verification

- Updated `RallyPhaseHChecks` covers initial Host/Create and Client/Join menus, connecting/non-connecting states, lobby/Ready wait, initial countdown and both generated/not-yet-generated first-preparation boundaries. Every active campaign phase still rejects the artwork. The existing focused regression chain also passed in the verification and clean Release builds: [clean build log](Logs/Task7_5PhaseHLoadingFix/build-clean-release.log).
- Ran a short real Photon Fusion Host/Client session on one PC, at **1920×1080 Host / 1366×768 Client**, stopping in the first city preparation. No speech evaluations or full campaigns were repeated. The isolated UI probe supplied AI readiness without inference and disabled microphone capture; this is not evidence of real STT/Ollama operation.
- Both peers captured initial menu, Create/Join connection, lobby, two-player Ready wait, initial countdown and first preparation: **12 screenshots**. Host checked 16,680 pre-game update frames and 920 preparation frames; Client checked 10,331 and 961 respectively, with no visibility mismatch. These are assertion counts, not a performance benchmark.
- Pixel comparison outside the UI panels found **1,776/1,776 Host and 910/910 Client samples identical to the initial artwork** in every subsequent pre-game capture. In first preparation, **0 samples** matched the original artwork. The rendered menu text/buttons and gameplay boundary were also visually inspected. [Pixel evidence](Logs/Task7_5PhaseHLoadingFix/render/ef09478db486454fa4ff3c42d6d52a7b/pixel-continuity.json).
- [Host results](Logs/Task7_5PhaseHLoadingFix/render/ef09478db486454fa4ff3c42d6d52a7b/host-result.txt) and [Client results](Logs/Task7_5PhaseHLoadingFix/render/ef09478db486454fa4ff3c42d6d52a7b/client-result.txt) both passed. No detected NullReference, Argument, IndexOutOfRange or GUI errors.

Selected corrected captures:

- [Initial menu, before connecting](Logs/Task7_5PhaseHLoadingFix/render/ef09478db486454fa4ff3c42d6d52a7b/client-initial-menu.png)
- [Host initial countdown, background still visible](Logs/Task7_5PhaseHLoadingFix/render/ef09478db486454fa4ff3c42d6d52a7b/host-initial-countdown.png)
- [Client first preparation, background absent](Logs/Task7_5PhaseHLoadingFix/render/ef09478db486454fa4ff3c42d6d52a7b/client-first-preparation.png)

### New clean Release

**Use [Builds/Task7_5PhaseHLoadingFixRelease/PoliticiansNeverLie.exe](Builds/Task7_5PhaseHLoadingFixRelease/PoliticiansNeverLie.exe), with its complete folder.** Version 7.5H.2; build time 14.48 seconds; 189 files, 110,279,313 bytes. No updated Development build was requested or produced.

The temporary `RallyPreGameBackgroundSmokeProbe` was removed before building. Binary inspection confirms no verification drivers, editor checks or development diagnostics in Release; compiled review/AI deadlines remain 30/120 seconds. The clean executable passed an eight-second headless startup smoke test and was intentionally stopped. [Binary checks](Logs/Task7_5PhaseHLoadingFix/clean-binary-checks.txt), [startup result](Logs/Task7_5PhaseHLoadingFix/clean-startup-result.txt).

Assembly-CSharp SHA-256: `c69407085215c9feac0f0896a7d1909ffa23d78654b6ecb7315e0ecf16dbc9c4`. Every copied file matches the isolated clean build; [artifact manifest](Logs/Task7_5PhaseHLoadingFix/build-artifacts.json). All **6,268 prior build files**, including both original Phase H deliverables, remain unchanged: [preservation evidence](Logs/Task7_5PhaseHLoadingFix/preservation.json).

Changed files for this correction: `FusionLauncher.UI.cs` (one predicate and comment), `RallyBuildInfo.cs` (version), `RallyPhaseHChecks.cs` (focused checks/new build entry points), this report, and two Tools-only verification files: `RallyPreGameBackgroundSmokeProbe.cs` / `Run-PhaseHBackgroundSmoke.ps1`. The existing image and metadata are unchanged.

Manual acceptance: launch this Release and leave the initial menu idle; confirm the artwork is present immediately in the game UI. On two physical PCs, Create/Join, wait without Ready, then Ready both players. Confirm continuous artwork through the initial countdown, readable controls, and its complete removal in first preparation. Existing inter-city Ready remains an in-match screen without this background. Physical two-PC and human input checks were not repeated; no unresolved issue was found in the focused automated/rendered verification.

The remaining sections preserve the original 7.5H.1 verification evidence. Use the new Release above for the corrected behavior.

## Changes

- The permanent city demographics box retains its original virtual rectangle `(24,128,270,310)`, 16-point labels, public authoritative values and 100% total.
- Current Overall is now a separate left sibling box at `(24,450,270,156)`. It shows all six public axes for **You / Rival**, independently of the selected historical speech. Unestablished profiles display a dash with an explanatory legend, not invented scores. Main values use 13-point text; the legend uses 12-point text.
- Removed the repeated Overall table above the right history selectors. The right area retains detailed history, results, finances and city summaries. The former Overall button is now **Profile evidence**, retaining the latest own stage explanations; public Overall values remain visible on the left even when panels close or FPS mode is active.
- Panels use opaque parchment beige with brown borders, warm button states and dark text. Text fields, scrollbars and development toggle text follow the theme. Existing IMGUI and font assets are reused; there are no new dependencies. Three tiny control textures are created once and destroyed with the launcher.
- Copied the supplied root `load_screen.png`, byte for byte, to `Assets/Game/Resources/load_screen.png`. The original is unchanged. The texture uses canonical Unity metadata, sRGB, Texture2D, no mipmaps, no power-of-two resizing, clamp wrapping and uncompressed import to preserve the supplied aspect ratio. It is cached through `Resources.Load` and bundled in both builds; no loose image is required alongside the executable.
- Loading artwork is drawn behind readable opaque cards throughout the pre-game flow. Version 7.5H.2 additionally covers the idle initial/Create/Join menu, correcting the original 7.5H.1 exclusion. It is never drawn over an active match's city preparation, rally, AI waiting, speech review, city summary, inter-city Ready/countdown, cancellation or ElectionNightPending. A missing texture produces a plain readable parchment background.

### Changed files

| File | Purpose |
| --- | --- |
| `Assets/Game/Scripts/Networking/FusionLauncher.UI.cs` | Left Overall box, theme, loading artwork and fallback |
| `Assets/Game/Scripts/Networking/FusionLauncher.cs` | Destroy owned theme textures during existing cleanup |
| `Assets/Game/Scripts/Networking/RallyBuildInfo.cs` | Version 7.5H.1 |
| `Assets/Game/Resources/` and metadata | Supplied loading image, correctly configured import |
| `Assets/Game/Editor/RallyPhaseHChecks.cs` and metadata | Focused checks and separate Phase H build entry points |
| `Tools/Verification/RallyPhaseHSmokeProbe.cs` | Isolated test-only rendering harness, based on the existing G fixture |
| `Tools/Verification/Run-PhaseHLoadingSmoke.ps1` | Short loading/image-fallback capture at both resolutions |
| `TASK7_5_PHASE_H_VERIFICATION.md` | This evidence and manual checklist |

Only the three listed pre-existing runtime source files changed relative to the start-of-phase snapshot. Backend/model/rubric, STT, match state, RPCs, campaign/Ready logic, audience influence and financial calculations are unchanged. See [preservation evidence](Logs/Task7_5PhaseH/preservation.json). All **5,770 previously built files** were rehashed after the new builds and are unchanged.

## Automated and rendered evidence

### Layout and theme

`RallyPhaseHChecks.RunChecks` passed, including the existing Phase A–G / Task 1–7 focused regression chain. It ran again for each clean deliverable. See [clean build/check log](Logs/Task7_5PhaseH/build-clean.log).

| Check | Result |
| --- | --- |
| City box retains original bounds | PASS |
| Overall shares the city's left edge and width, directly below it | PASS |
| Header / city / Overall / content / footer do not overlap or exceed either screen | PASS |
| History selector code no longer renders Overall | PASS |
| City labels at 1366×768 / 1920×1080 | 17.07 / 24 rendered pixels |
| Overall values at 1366×768 / 1920×1080 | 13.87 / 19.5 rendered pixels |
| Main / accent / muted text contrast against parchment | 11.82:1 / 7.17:1 / 6.86:1 |
| Loading visibility across every MatchPhase, generated-city state and connecting flag | PASS; no in-match loading artwork |
| Texture import/resource availability and null fallback guard | PASS |

Actual Unity renders were inspected at **1920×1080 Host** and **1366×768 Client**. City demographics, smaller Overall, history selectors, results, transcript scrolling, preparation, FPS-only HUD and inter-city Ready were legible without panel overlap. The right panel now has more room for speech details. Current Overall 78.0 and an older speech's 75/100 were simultaneously displayed in separate boxes, confirming the distinction is preserved.

Selected captures from the two-process fixture:

- [1366×768 FPS HUD with permanent left boxes](Logs/Task7_5PhaseH/render-network/a30d8bd67bc14f3b8aeaa125c63035e9/client-fps-left-panels.png)
- [1366×768 history/results](Logs/Task7_5PhaseH/render-network/a30d8bd67bc14f3b8aeaa125c63035e9/client-city0-slot0-history.png)
- [1920×1080 old speech versus current Overall](Logs/Task7_5PhaseH/render-network/a30d8bd67bc14f3b8aeaa125c63035e9/host-older-city-current-overall.png)
- [1366×768 Ready screen](Logs/Task7_5PhaseH/render-network/a30d8bd67bc14f3b8aeaa125c63035e9/client-ready.png)

The Ready capture is on the same frame as the harness's Tab toggles, so the existing one-frame input guard visibly disables buttons. Subsequent Ready submissions succeeded; this guard was not changed.

### Loading image and fallback

Initial captures exposed an import problem: the image resource was non-null but rendered black with incomplete texture metadata. Removing a separate dimming overlay did not resolve it. Regenerating canonical Unity importer metadata and explicitly retaining Texture2D, sRGB and the original aspect ratio resolved the issue. Failed captures remain archived under `loading-before-import-fix/`; they are not counted as passing image evidence.

The final short test was rerun at both resolutions, with the corrected source and metadata. It captured connecting, lobby image, a deliberately null texture (the missing-resource path), and restored image. This avoided repeating the already successful multiplayer fixture. See [final loading evidence](Logs/Task7_5PhaseH/loading-final/).

- [1366×768 connecting with actual supplied artwork](Logs/Task7_5PhaseH/loading-final/1366x768/host-connecting.png)
- [1920×1080 lobby with actual artwork](Logs/Task7_5PhaseH/loading-final/1920x1080/host-lobby-image.png)
- [1366×768 safe fallback](Logs/Task7_5PhaseH/loading-final/1366x768/host-lobby-fallback.png)
- [Pixel checks](Logs/Task7_5PhaseH/loading-final/pixel-checks.json): 2,220 / 1,118 unobstructed background samples; image intensity standard deviation 41.38 / 41.30, fallback 0; restored artwork samples exactly match the original image capture. This detects the black-image failure missed by a non-null resource check alone.

Opaque UI cards intentionally cover parts of the artwork. The background uses aspect-preserving crop, so other aspect ratios may crop the supplied image's edges. The image is decorative and carries no required controls or gameplay information.

### Multiplayer and gameplay preservation

Reused `Run-PhaseGSmoke.ps1` with the isolated **Phase H Release verification player**, controlled HTTP evaluation responses and simulated clocks. No Ollama benchmark or full five-city campaign was repeated. The two visible game processes used real Photon Fusion Host/Client networking on this PC; transcripts and scores were synthetic, clearly labelled test data.

Both peers completed the fixture. Evidence: [Host results](Logs/Task7_5PhaseH/render-network/a30d8bd67bc14f3b8aeaa125c63035e9/host-results.txt), [Client results](Logs/Task7_5PhaseH/render-network/a30d8bd67bc14f3b8aeaa125c63035e9/client-results.txt), [measurements](Logs/Task7_5PhaseH/render-network/a30d8bd67bc14f3b8aeaa125c63035e9/measurements.json).

- Six first-city slots, then one second-city slot; seven retained owner records each. Stage/counter selectors, exact transcript text, criteria/reasons and donation association remained correct.
- First review lasted exactly **1,920 ticks at 64 Hz = 30 seconds**. All seven review/summary deadline targets matched between peers. Later review clocks were accelerated only by the isolated harness after confirming the shared targets.
- Six controlled HTTP evaluations exercised the real Unity transport/parsing boundary. Other responses used the existing controlled evaluator fixture. No real model performance or semantic calibration claim is made.
- Valid turns committed; invalid turns retained no lasting Overall/donation/audience effects. Duplicate/stale results could not replace terminal history. The 120-second atomic invalidation rule remained enforced with simulated time.
- Ready submissions, duplicate submissions, synchronized next-city progression and retained older-city history passed. The unchanged editor regression chain covers all four Ready gates and the five-city boundary.
- Tab mode paths cleared movement/look and respected phase authorization. Ready and authorized End Speech paths succeeded; unauthorized End Speech did not progress the turn. These were programmatic interactions, not physical key or mouse input.
- Owner-targeted history remained private. Client host-only audience/vote state remained absent. New UI reads only existing public city/Overall data and existing owner views.
- Client disconnect still cancelled the match while preserving the prior locked city.

The final loading import/tint corrections do not affect these gameplay or input paths. Their final source was recompiled and the full focused check chain reran in both clean builds. Player logs contain no detected NullReference, Argument, IndexOutOfRange or GUI errors.

## Clean deliverables

| Configuration | Location | Build time | Files / size |
| --- | --- | --- | --- |
| Development | [Builds/Task7_5PhaseH](Builds/Task7_5PhaseH/) | 14.63 s | 309 files / 177,857,555 bytes |
| Release | [Builds/Task7_5PhaseHRelease](Builds/Task7_5PhaseHRelease/) | 19.20 s | 189 files / 110,281,537 bytes |

Run `PoliticiansNeverLie.exe` from the complete folder. Both identify themselves as **7.5H.1**. Previous build directories were preserved; verification players remain only under the isolated `Logs/Task6/CleanProject/Builds/` paths and are not deliverables.

All 498 copied deliverable files were hash-verified against their build outputs; `DoNotShip` directories were excluded. [Artifact manifest](Logs/Task7_5PhaseH/build-artifacts.json).

Assembly-CSharp SHA-256:

- Development: `c960c4fc3a8cd7c6643cee813d3aacc0619ad83f3a22f362618979af2980af0f`
- Release: `80c7d97d05d549ff8217d85cf72454ec68f881625c0103f771922353ef1b6668`

The temporary harness was removed before both builds. Root and clean-clone C# sources match. Binary inspection found **no SmokeProbe or editor check types** in either deliverable; Release also excludes development diagnostics. Compiled constants remain AI=120 seconds and review=30 seconds. [Binary checks](Logs/Task7_5PhaseH/clean-binary-checks.txt).

Both clean executables also ran for eight seconds in headless startup smoke tests without unexpected exit or detected runtime exceptions, then were intentionally stopped. No probe auto-started. This checks startup, not rendering or microphone hardware. [Startup result](Logs/Task7_5PhaseH/clean-startup-result.txt).

## Manual two-PC checklist and limitations

1. Transfer the **entire Release folder**, not just the EXE, through LocalSend. Keep each PC's local STT service on `127.0.0.1:8765`; retain Ollama `llama3.1:8b` and PoliticalAI on the designated Host PC. Existing [two-PC setup](PHASE_E_TWO_PC_SETUP.md) remains applicable. No Unity Hub or Ollama is required on the Client.
2. Use the corrected 7.5H.2 Release above. Confirm the supplied picture is already visible in the idle initial menu and remains visible while creating/joining a room, connecting, waiting in the lobby and during the initial countdown. It should disappear when city preparation begins and remain absent throughout rally, review, summary and city Ready screens.
3. Test 1366×768 and 1920×1080 on the actual monitors, including the users' normal Windows scaling. Confirm all six city percentages and both public Overall columns are readable. This phase inspected rendered images; different DPI settings and human comfort still need this check.
4. During each role, press Tab to enter/leave UI, hold it briefly to confirm no repeated toggle, move the mouse and use WASD. Confirm UI interaction does not move/look, and FPS mode retains both left boxes. Use authorized End Speech, then check the 30-second review and history scrolling.
5. Select prior cities and stage/counter entries. Confirm the left current Overall does not change with selection, while right-side speech results do. Open Profile evidence and Economy; only your financial details should be visible.
6. At a city boundary, test each player's Ready button and the synchronized countdown. Check that the loading artwork does not replace this in-match screen. Briefly disconnect a Client and verify the existing cancellation behavior.
7. In Development, open Debug and verify its text/toggles with the theme; close it and return to the normal HUD. It stays hidden by default and is absent in Release.
8. Developers can reproduce the missing-image case with `Run-PhaseHLoadingSmoke.ps1` against an isolated build containing the Tools-only probe. It deliberately clears/restores the texture reference. Do not put that probe into a deliverable build or delete packaged game data to test fallback.

No unresolved blocking Phase H layout or loading-image defect was found. The smaller Overall legend, monitor/DPI comfort, physical button clicks/Tab presses and two-PC microphone/backend operation remain manual acceptance items. No microphone capture, STT quality, AI semantics or real Ollama latency was retested here. Phase B semantic calibration remains deferred; model and rubric are unchanged.
