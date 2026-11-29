# Final UX Partial Closeout — verification

## Result

Both remaining PARTIAL requirements are now COMPLETE for this scoped implementation and local automated/visual verification. Build version: `FinalUXCloseout.1`. Physical two-PC acceptance and subjective final art approval remain manual; no such test is claimed here.

Only the small-card surface treatment and pregame/lobby anchoring changed. No Visual Phase 4, commit or push.

## Changes

- `Assets/Game/Scripts/Networking/FusionLauncher.PanelDepth.cs` (new): two soft rounded shadow layers, a narrow upper highlight and muted lower edge. Reuses the existing white/secondary surfaces and 8px corner radius. Applied only to the city, role, timer, city-ideology and Overall cards; notebook and footer treatment unchanged. Three tiny textures are cached and registered with the existing texture cleanup. No shader, camera, asset package or profiling dependency added.
- `FusionLauncher.Pregame.cs`: replaced fixed `(28,146,538,548)` placement with a viewport-aware layout, flexible space above naturally sized content and 28px left / 26px bottom logical margins. Corrects for the existing centered HUD scale. Short lobby/countdown content now stays at the bottom instead of leaving empty space beneath it. Existing translucent backing, typography, text-only buttons, colors and hover/focus states preserved.
- `FusionLauncher.UI.cs`: routes the five small surfaces to the new treatment; closes the two pregame layout groups. No action handlers or network operations changed.
- `RallyBuildInfo.cs`: version identification only.
- Added editor checks `Assets/Game/Editor/FinalUXCloseoutChecks.cs`, external fixture `Tools/Verification/CloseoutUISmokeProbe.cs`, and packaging/binary inspection script `Tools/Verification/Verify-CloseoutArtifacts.ps1`.

## Actual focused tests

Unity 6000.3.9f1, Windows x64, two concurrently rendered local Fusion players on one RTX 3070 PC: Host 1920×1080, Client 1366×768. Actual Unity player screenshots, not mockups. Controlled local HTTP evaluation responses and synthetic STT fixtures were used; real Ollama and microphone tests were intentionally not repeated.

Evidence directory: [local two-peer run](Logs/FinalUXCloseout/ui/0e1610c7ca1b49d99a0951ff5d1eacc3/). Both `host-results.txt` and `client-results.txt` end with `PASS Final notebook/modal layout verified`.

| Check | Actual result |
|---|---|
| Initial/Create/Join menu layout | PASS on both resolutions; initial menu already contains both actions and the shared name/room inputs (no new separate pages). |
| Host creation / Client connection | PASS through existing connection handlers; connecting state screenshots show disabled controls and unobstructed status. |
| Two-player lobby and Ready | PASS; distinct stable badges for deliberately duplicate Turkish names; single-ready and both-ready states captured. Host-only AI-readiness retry remains intact. |
| Natural bottom anchoring | PASS: initial content y=174, height=520; connecting y=131, height=563; Host lobby y=256, height=438; Client lobby y=299, height=395; countdown y=356, height=338. Every content bottom is y=694 in logical coordinates. |
| Screen margins | PASS: 42px left / 39px bottom at 1080p; approximately 29.87px left / 27.73px bottom at 768p. Editor math also checks 1600×1000. |
| Loading art | PASS visible through initial, connecting, lobby and countdown; absent in city preparation/rally. Missing-resource fallback rendered safely. Original PNG byte-identical. |
| Raised panels | PASS visually inspected on both peers; separate soft/contact shadows and edge highlight, legible text, no changed panel bounds or timer digits. All five cards use the effect; 148×102 logical timer unchanged. |
| Allocation check | PASS: 30 repeated calls to the surface initializer added no textures after first initialization. This is a cache check, not a claim of zero allocations across all UI. |
| Input and results | PASS through first speech/review: Tab UI/FPS and modal dismissal, input isolation, authorized early speech end, per-owner history and exact transcript assembly, stage/counterpropaganda result distinction. |
| Runtime logs | No exception/error/warning/FAIL matches in either player's log for this run. |
| Clean build bootstrap | PASS both final executables stayed alive for a seven-second hidden headless startup; no error/exception matches. This checks bootstrap, not rendered UI. |

Automation invokes existing connection/Ready handlers and Unity input paths; this does not substitute for a human mouse hit-target/hover acceptance pass. Rendered screenshots were directly inspected for overlap, clipping and legibility.

### Screenshot evidence

| State | Host 1920×1080 | Client 1366×768 |
|---|---|---|
| Initial menu and Create/Join | [image](Logs/FinalUXCloseout/ui/0e1610c7ca1b49d99a0951ff5d1eacc3/host-initial-menu.png) | [image](Logs/FinalUXCloseout/ui/0e1610c7ca1b49d99a0951ff5d1eacc3/client-initial-menu.png) |
| Connecting | [image](Logs/FinalUXCloseout/ui/0e1610c7ca1b49d99a0951ff5d1eacc3/host-connecting.png) | [image](Logs/FinalUXCloseout/ui/0e1610c7ca1b49d99a0951ff5d1eacc3/client-connecting.png) |
| Both players Ready | [image](Logs/FinalUXCloseout/ui/0e1610c7ca1b49d99a0951ff5d1eacc3/host-both-ready.png) | [image](Logs/FinalUXCloseout/ui/0e1610c7ca1b49d99a0951ff5d1eacc3/client-both-ready.png) |
| Countdown | [image](Logs/FinalUXCloseout/ui/0e1610c7ca1b49d99a0951ff5d1eacc3/host-countdown.png) | [image](Logs/FinalUXCloseout/ui/0e1610c7ca1b49d99a0951ff5d1eacc3/client-countdown.png) |
| Raised HUD in FPS mode | [image](Logs/FinalUXCloseout/ui/0e1610c7ca1b49d99a0951ff5d1eacc3/host-fps-left-panels.png) | [image](Logs/FinalUXCloseout/ui/0e1610c7ca1b49d99a0951ff5d1eacc3/client-fps-left-panels.png) |
| Notebook preserved | [image](Logs/FinalUXCloseout/ui/0e1610c7ca1b49d99a0951ff5d1eacc3/host-final-notebook.png) | [image](Logs/FinalUXCloseout/ui/0e1610c7ca1b49d99a0951ff5d1eacc3/client-final-notebook.png) |
| Transcript popup preserved | [image](Logs/FinalUXCloseout/ui/0e1610c7ca1b49d99a0951ff5d1eacc3/host-city0-slot0-transcript.png) | [image](Logs/FinalUXCloseout/ui/0e1610c7ca1b49d99a0951ff5d1eacc3/client-city0-slot0-transcript.png) |

### Incidental performance measurements

Existing fixture sampler during the concurrent local rally, not a dedicated before/after benchmark:

| Peer | Samples | Mean frame | FPS | p95 | Maximum |
|---|---:|---:|---:|---:|---:|
| Host 1080p | 1006 | 16.950ms | 59.00 | 16.896ms | 161.727ms |
| Client 768p | 1017 | 16.766ms | 59.65 | 16.798ms | 61.238ms |

Maxima are not attributed to the new panels; screenshots and test activity are included. No thermal, power or second-PC performance claim.

## Preservation evidence

[Baseline comparison](Logs/FinalUXCloseout/preservation.json) checked 15,740 existing files: 2,311 under `Assets/Game` and 13,429 previous build files. No missing files. Exactly three existing source files changed: `FusionLauncher.Pregame.cs`, `FusionLauncher.UI.cs`, `RallyBuildInfo.cs`. All previous build files remain byte-identical. New panel-depth/editor files are additional, not replacements for prior systems.

The four previously COMPLETE requirements remain intact:

1. **Notebook / spiral binding / detail and transcript popups:** dedicated implementation unchanged; rendered notebook and owner-specific transcript popup verified in this run.
2. **Expanded rally / tan floor / spectator-fence removal:** environment assets and dressing source byte-identical; rally screenshots retain the same scene. Existing stage railing remains intentionally distinct from spectator fencing.
3. **Scripted warehouse gunshot, restrained effect and WIN statistics:** dedicated presentation/result source and assets byte-identical to the previous verified state. No warehouse replay in this UI-only closeout; prior evidence remains in `FINAL_VISUAL_UX_REFINEMENT_VERIFICATION.md`.
4. **Two suited fictional avatars and semantic button colors:** avatar source/assets and semantic color implementation byte-identical. Existing characters are visible in rally captures; pregame text-only color states preserved. No new rig/art changes.

Gameplay/Fusion/AI/STT/election/private-finance implementations are unchanged. Only local drawing/layout code changed. Delivered binary constants verified: AI invalidation 120s, speech review 30s, counting 30s, phone spending 15s, runoff 30s, balcony 60s, warehouse 30s/6s. Existing five-city, Ready, voting and privacy architecture preserved by unchanged source; full campaigns were not rerun.

## Clean deliverables

| Build | Location | Files | Bytes | Unity build time |
|---|---|---:|---:|---:|
| Development | `Builds/FinalUXCloseout/PoliticiansNeverLie.exe` | 309 | 229,615,859 | 15.76s |
| Release | `Builds/FinalUXCloseoutRelease/PoliticiansNeverLie.exe` | 189 | 161,995,629 | 20.05s |

Both have `BUILD_INFO.txt` with version `FinalUXCloseout.1`. Copy the entire chosen folder, not just the EXE. Prior build directories were not overwritten.

Temporary `CloseoutUISmokeProbe` was removed from the isolated Unity clone before both deliverable builds. No probe exists under the root project's Assets. Cecil inspection confirms no `SmokeProbe` or editor-check types in either delivered Assembly-CSharp. Release excludes development diagnostics; expected visual/voice/finale types remain. Packaging omitted Unity `DoNotShip` directories and verified file-copy hashes.

Evidence:

- [Build log](Logs/FinalUXCloseout/build-deliverables.log)
- [Binary checks](Logs/FinalUXCloseout/clean-binary-checks.txt)
- [Build sizes and assembly hashes](Logs/FinalUXCloseout/build-artifacts.json)
- [Bootstrap result](Logs/FinalUXCloseout/startup-results.txt)
- [Verification build log](Logs/FinalUXCloseout/build-verification.log)

## Remaining manual checks / limitations

No scoped automated failure remains. Physical two-PC QA is still deferred. No fresh physical microphone, live Ollama, full election or finale test was needed or performed for these layout-only changes.

1. Launch the clean Release on both PCs using the existing local STT / Host-backend setup. Check each supported resolution; optionally swap Host/Client resolutions (this run used Host1080 / Client768).
2. Enter names and room using real keyboard/mouse. Hover/focus/click Create, Join, Ready, Cancel Ready and leave actions. Confirm text-only style and that all fields/status messages stay above the bottom margin.
3. Ready one player, then both; inspect the lobby and countdown. Background must disappear only when city preparation starts.
4. Toggle Tab, move/look, end a speech and open notebook/transcript/details. Confirm the soft card edges remain restrained and text readable on each monitor.
5. Subjective appearance approval and unusual DPI/window sizes beyond the two requested resolutions remain manual. Long existing name truncation in the compact Overall headings is unchanged.

STOP: this closeout does not begin Visual Phase 4.
