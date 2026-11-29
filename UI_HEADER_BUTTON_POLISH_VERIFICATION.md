# UI header and button polish

Date: 2026-11-29. Version: **7.5I.2**. Scope: visual polish only.

Result: **PASS** for focused automated and rendered verification. No unresolved blocking layout/color defect remains at the tested resolutions. Manual acceptance limits are listed below.

## Changes

- Three independent light header cards replace the continuous bar. City/progress and role/speaker form the left group; phase/countdown is on the right. The former `HudHeader` rectangle remains only as a bounds envelope for existing layout checks and is not drawn.
- City names use blue `#2879AC`. All five names and the lobby title were checked against the actual runtime font/card width.
- A small clock icon sits immediately left of the timer. It is generated once as a 48×48 anti-aliased ring/hands texture and displayed at 24 logical pixels; it uses the existing texture cleanup. No icon package or external dependency was added.
- Buttons use purpose-based colors keyed by existing control IDs. Disabled buttons select the neutral style. Existing selected-history markers and blue outlines remain.

| Purpose | Normal | Hover / keyboard focus | Pressed | Text |
| --- | --- | --- | --- | --- |
| Primary: Create / Join | `#327BAD` | `#286A98` | `#235B84` | White |
| Confirmation: lobby/city Ready | `#247F70` | `#1E6E61` | `#195D52` | White |
| Important secondary: End Speech / AI retry | `#F0AA91` | `#ED997D` | `#E58B6D` | `#26343C` |
| Navigation / inactive | Existing neutral surface | Light surface with blue outline | Blue-tinted surface | Existing dark text |

The existing development-only acknowledgement control shares the confirmation palette; its authorization/visibility is unchanged. No button action, enable condition, input guard or RPC changed. Cancel Ready retains the Ready control's purpose color.

Enabled colored-button text contrast across normal/hover/pressed states is **4.593:1–7.695:1**. City-name blue against white is approximately **4.75:1**. Disabled controls intentionally retain the existing subdued appearance. Panels/buttons retain the existing **8/6 logical-pixel radii**, borders and minimal shadows.

## Layout

Coordinates use the existing 1280×720 HUD design space and proportional screen scaling.

| Card | X / Y | Width / height |
| --- | --- | --- |
| City and campaign progress | 24 / 20 | 270 / 90 |
| Local role and current speaker | 310 / 20 | 380 / 90 |
| Phase and countdown | 1036 / 20 | 220 / 90 |

Left-group gap is 16 logical pixels; the larger group-to-timer gap is 346. Internal horizontal padding is 18. The timer card ends at the same right margin as the existing HUD. Main card typography remains readable without stretching the cards across the screen.

| Resolution | Left-group gap | Group-to-timer gap | Gap below header before city/results panels |
| --- | --- | --- | --- |
| 1366×768 | 17.07 px | 369.07 px | 19.20 px |
| 1920×1080 | 24 px | 519 px | 27 px |

Automated bounds/overlap checks passed. The left city ideology/Overall boxes and right results area have unchanged bounds. Actual captures show separate cards, a visible flexible gap, role differences and aligned clock/digits at both resolutions.

## Verification evidence

The new `RallyHeaderButtonPolishChecks` runs the existing focused Task 1–7 / Phase A–I regression chain, then checks the three header rectangles, spacing, purpose-to-color mappings, every colored button state's contrast, city-name contrast, absence of the old continuous surface and the unchanged synchronized timer source. Checks run in verification and clean builds.

The short visual fixture uses **real Fusion Host and Client processes on one PC**, at 1920×1080 and 1366×768 respectively. It traverses initial menu, Create/Join connection, lobby, Ready wait, initial countdown, preparation and the start of a rally. AI readiness is explicitly simulated in this isolated fixture; no model evaluation or microphone recording is performed. The fixture then captures FPS mode and a test-only matrix of the actual production button styles, explicitly drawing normal/hover/pressed/disabled states. The matrix does not ship.

Final Release verification evidence is under [the final capture directory](Logs/UIHeaderButtonPolish/render/84798458299d47c3a500dc734cd11ced/):

- [1920×1080 Host rally / coral End Speech](Logs/UIHeaderButtonPolish/render/84798458299d47c3a500dc734cd11ced/host-rally-interactive.png)
- [1366×768 Client rally / counterpropaganda role](Logs/UIHeaderButtonPolish/render/84798458299d47c3a500dc734cd11ced/client-rally-interactive.png)
- [1920×1080 button states](Logs/UIHeaderButtonPolish/render/84798458299d47c3a500dc734cd11ced/host-button-states.png)
- [1366×768 button states](Logs/UIHeaderButtonPolish/render/84798458299d47c3a500dc734cd11ced/client-button-states.png)
- [Blue primary menu actions](Logs/UIHeaderButtonPolish/render/84798458299d47c3a500dc734cd11ced/host-initial-menu.png)
- [Teal Ready action](Logs/UIHeaderButtonPolish/render/84798458299d47c3a500dc734cd11ced/client-two-player-waiting-ready.png)
- [Initial countdown with unchanged artwork](Logs/UIHeaderButtonPolish/render/84798458299d47c3a500dc734cd11ced/host-initial-countdown.png)
- [First preparation without artwork](Logs/UIHeaderButtonPolish/render/84798458299d47c3a500dc734cd11ced/client-first-preparation.png)
- [Host result](Logs/UIHeaderButtonPolish/render/84798458299d47c3a500dc734cd11ced/host-result.txt), [Client result](Logs/UIHeaderButtonPolish/render/84798458299d47c3a500dc734cd11ced/client-result.txt)

Both peers passed the final run, producing **18 screenshots** without detected player/GUI exceptions. Host checked 16,066 pre-game frames with the background enabled and 10,301 preparation/rally frames without it; Client checked 10,266 / 10,374 respectively. Both passed the actual-font city-name/timer-height checks and programmatic FPS/UI toggle checks.

Pixel samples inside each captured button matched all nine specified normal/hover/pressed colors on both peers, while every disabled action sampled the same neutral `#F2F5F4`. [Button pixel evidence](Logs/UIHeaderButtonPolish/button-pixel-evidence.json). Selected/neutral styles were also visually inspected. [Final source/runtime checks](Logs/UIHeaderButtonPolish/final-source-and-runtime-checks.json).

### Issues found and corrected during verification

The first captures exposed timer digits clipped at the top: the inherited label style allowed wrapping in the precisely measured timer width. The timer now explicitly disables wrapping, removes inherited padding and adds four logical pixels of width tolerance. The corrected captures show complete digits aligned with the clock. The fixture checks single-line timer height and all five city names against the actual runtime font.

A subsequent two-window run lost OS focus between FPS capture and the return-to-UI assertion. Production correctly releases cursor capture on focus loss, so the harness's assumed starting state was no longer true. The test now re-establishes FPS capture immediately before testing the return toggle. Production focus/Tab logic was not changed. That interrupted run eventually exceeded its intended rally-only phase range; it is not counted as a passing run. Earlier captures remain archived under `e3581ddbf0754c79b5a9bcb8fa0ba780` and `b0f4d52cf0354bb0852f846923d329eb` for traceability.

## Preservation

Only two existing runtime files changed: `FusionLauncher.UI.cs` (presentation) and `RallyBuildInfo.cs` (version). Added files are the editor check/build entry point and Tools-only visual probe/runner. [Source comparison](Logs/UIHeaderButtonPolish/source-preservation.json).

Loading visibility/rendering and all methods from `DrawHudFooter()` onward are byte-identical to the pre-task source. These include Ready controls, speech history, owner economy, city summary and debug content. The button wrapper retains its original enable/action semantics; only style selection changes.

The image and importer are unchanged. Runtime uses the previously user-approved `Assets/Game/Resources/load_screen.jpg`, copied from root `load_screen.jfif`; the task's `load_screen.png` wording refers to this existing image. Its SHA-256 remains:

`d08c7d6e56cf55ed01b3d43177fe1cef50cbd90f058b8653cede7d2437f4a8cb`

Timer values still come from `match.SpeechDeadline` / `match.PhaseTimer`, using `RemainingTime(runner)` and the same ceiling-to-seconds conversion. An em dash means no running countdown; no local timer or substitute value was introduced.

All scoring, networking, Ready gates, privacy, NPC/voting/donation behavior, microphone/STT and backend files are unchanged. The 30-second review and 120-second atomic invalidation rules remain intact. No expensive Ollama campaign or scoring benchmark was repeated. All **6,955** prior build files match the pre-task hash snapshot: [preservation evidence](Logs/UIHeaderButtonPolish/prior-build-preservation.json).

## Clean builds

| Configuration | New output | Build time | Files / bytes |
| --- | --- | --- | --- |
| Development | [Builds/UIHeaderButtonPolish](Builds/UIHeaderButtonPolish/) | 24.95 s | 309 / 185,826,807 |
| Release | [Builds/UIHeaderButtonPolishRelease](Builds/UIHeaderButtonPolishRelease/) | 18.74 s | 189 / 118,249,089 |

Run `PoliticiansNeverLie.exe` from the complete folder. Both are **7.5I.2**, Unity **6000.3.9f1**, Windows x64. [Clean build/check log](Logs/UIHeaderButtonPolish/build-clean.log).

The probe was removed before both builds. Binary inspection found no smoke-probe or editor-check types. Release excludes development diagnostics. Compiled constants remain AI **120 seconds** / review **30 seconds**. All 40 root/isolated-clone C# files match; no temporary driver remains in either Assets/Game tree. [Binary evidence](Logs/UIHeaderButtonPolish/clean-binary-checks.txt).

All 498 packaged files were hash-verified against the isolated outputs; `DoNotShip` folders were excluded. [Artifact manifest](Logs/UIHeaderButtonPolish/build-artifacts.json). Assembly-CSharp SHA-256:

- Development: `93e355b89f958c36f7aa7145d4d1a2c3853be59a39d4567e0c4d5677aca52091`
- Release: `82d8bbbb6a6298ca362f37ab1a018c062b5991cc8f4ca32c1d0739e6829ee979`

Both clean executables also passed eight-second headless startup checks without unexpected exit, detected runtime errors or probe startup, then were deliberately stopped. [Startup evidence](Logs/UIHeaderButtonPolish/clean-startup-result.txt). Rendering evidence comes from the isolated verification player, not this headless startup check.

Verification builds under `Logs/Task6/CleanProject/Builds/*Verification` are test-only and must not be distributed. The final deliverable directories above contain no verification driver.

## Manual acceptance and limitations

1. Transfer the entire new Release folder to the second PC. Keep the existing local STT services and designated Host backend/Ollama arrangement; no setup or model changes are required.
2. At 1366×768 and 1920×1080, with normal Windows scaling, check all three cards, city-name blue, the speaker/counterpropaganda text and complete countdown digits. Confirm city ideology/Overall and history remain unobstructed.
3. Physically hover, press, focus and activate Create/Join, Ready and End Speech. Confirm blue/teal/coral purposes, neutral disabled controls and visibly distinct states. Automated state captures directly invoke GUIStyle rendering; they are not physical mouse evidence.
4. Use Tab in and out of FPS mode, alt-tab away/back, and interact with the existing history/finance panels. Confirm no accidental movement/look or speech action during UI interaction. Programmatic mode checks supplement, not replace, physical input testing.
5. Confirm the unchanged image persists throughout pre-game and disappears at first preparation. Check the same header during review, summary and between-city Ready; verify the synchronized countdown with the second PC.

This is a one-PC automated/rendered check, not a manual two-PC or microphone test. Other aspect ratios, unusual DPI scaling and individual readability preferences remain manual checks. No Task 8, unrelated refactor, commit or push.
