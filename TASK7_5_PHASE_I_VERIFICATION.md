# Task 7.5 Phase I — Modern UI Visual Refresh

Verified: 2026-11-29. Version: **7.5I.1**. Phase I only; no Task 8, commit or push.

## Result

Replaced the parchment UI with a soft modern theme, retained the established layout and installed the user-confirmed replacement loading artwork. Focused editor checks, actual two-process Fusion tests and rendered evidence passed at **1920×1080 Host** and **1366×768 Client**. Clean Development and Release builds passed compilation, binary inspection and startup checks. No blocking Phase I defect was found. Physical controls, monitor/DPI comfort and a two-PC session remain manual acceptance items.

## Changes and scope

| File | Change |
| --- | --- |
| `Assets/Game/Scripts/Networking/FusionLauncher.UI.cs` | Shared modern palette, small rounded surfaces/buttons, subtle shadows, blue selected/focus states, white text-field surfaces and modern scrollbars. Loading image is drawn without tint. |
| `Assets/Game/Scripts/Networking/RallyBuildInfo.cs` | Version `7.5I.1`. |
| `Assets/Game/Resources/load_screen.jpg` and `.meta` | Byte-identical copy of the approved root JPEG; original resource GUID retained. Old runtime PNG and its metadata removed. Import size raised to 4096 to retain the new 2752×1536 dimensions. |
| `Assets/Game/Editor/RallyPhaseHChecks.cs` | Resolves the texture importer from the actual resource path instead of assuming a PNG extension. Existing regression assertions retained. |
| `Assets/Game/Editor/RallyPhaseIChecks.cs` and `.meta` | Focused palette, contrast, corner-radius, source-hash/resource checks and isolated build entry points. |
| `Tools/Verification/RallyPhaseISmokeProbe.cs` | Tools-only extension of the existing fixture: initial/connecting captures and economy, summary, profile and debug captures. |
| `Tools/Verification/Run-PhaseIPreGameSmoke.ps1` | Reuses the existing short pre-game probe against the Phase I Release verification build, with separate evidence paths. |

Existing uncommitted work was preserved. The [source snapshot delta](Logs/Task7_5PhaseI/source-delta.txt) shows only the three existing code files above changed, plus replacement of the old image. Backend, STT, scoring, networking, match state, input handling and privacy implementations are unchanged. All UI data/control rendering methods from `DrawConnectionCard()` onward are byte-identical to the pre-change copy; only shared styling and the selected-button style choice changed earlier in the file. The 39 root/isolated-clone C# files match: [source check](Logs/Task7_5PhaseI/source-clone-check.txt).

No dependency was added. Rounded texture corners are generated once as tiny nine-sliced textures, then reused; existing destruction cleanup is retained. No per-frame texture generation or decorative image assets were added.

## Theme and layout

| Use | Value |
| --- | --- |
| Background / missing-image fallback | `#F6F7F4` |
| Main panels | `#FFFFFF` |
| Secondary controls | `#E6ECEA` |
| Primary text | `#26343C` |
| Secondary text | `#566A73` (slightly darker than the suggestion for contrast) |
| Blue outline/focus accent | `#6F91A3` |
| Caption text | `#43677A` (darker blue for readable text) |
| Border | `#DEE5E2` |
| Selected controls | `#DCE7EB` with blue border |

No aged-paper textures, beige/brown UI surfaces or heavy gradients remain in the shared HUD theme. Menu, lobby, Ready, status/error text, city/Overall, history/results, score details, economy, summaries and development diagnostics use the same skin. Existing disabled controls remain visibly disabled; selected history buttons retain their bullet and gain a blue outlined surface.

Panel/control radii are **8/6 logical HUD pixels** (scaled with the existing HUD), with a two-pixel subtle shadow offset. Existing 1280×720 design-space bounds, font sizes and padding were preserved. At 1366×768, city/Overall values render at 17.07/13.87 pixels; at 1920×1080, 24/19.5 pixels. City and Overall remain separate left boxes, with detailed history on the right.

Automated bounds checks found no overlapping or out-of-screen main panels at either target resolution. Measured palette contrast for primary, secondary and caption text across the three light surfaces ranges from **4.737:1 to 12.814:1**. These checks concern enabled text; disabled controls intentionally use Unity's disabled appearance.

Actual renders were inspected for city/Overall readability, three speech selectors, stage/counter navigation, scrolling transcripts, current versus older-city results, economy, profile evidence, diagnostics, preparation, FPS-only HUD and inter-city Ready. No overlap or clipped essential controls was found in the sampled states.

Selected visual evidence:

- [1366×768 history and separate left Overall](Logs/Task7_5PhaseI/render-network/89808292b407428692ede1c7f5f0457b/client-city0-slot0-history.png)
- [1920×1080 FPS HUD and both permanent left boxes](Logs/Task7_5PhaseI/render-network/89808292b407428692ede1c7f5f0457b/host-fps-left-panels.png)
- [1366×768 older speech versus current Overall](Logs/Task7_5PhaseI/render-network/89808292b407428692ede1c7f5f0457b/client-older-city-current-overall.png)
- [1366×768 inter-city Ready](Logs/Task7_5PhaseI/render-network/89808292b407428692ede1c7f5f0457b/client-ready.png)
- [Own economy](Logs/Task7_5PhaseI/render-network/89808292b407428692ede1c7f5f0457b/client-economy.png), [profile explanations](Logs/Task7_5PhaseI/render-network/89808292b407428692ede1c7f5f0457b/host-profile-evidence.png), [development diagnostics](Logs/Task7_5PhaseI/render-network/89808292b407428692ede1c7f5f0457b/client-debug.png)

## Exact replacement loading image

The request named a root `load_screen.png`, but that file was absent. The user explicitly confirmed that **root `load_screen.jfif` is the new image**. No old image was silently substituted.

- Approved source: `C:\Users\yagiz\Masaüstü\Politicians Never Lie\Politicians Never Lie\load_screen.jfif`
- Imported asset: `C:\Users\yagiz\Masaüstü\Politicians Never Lie\Politicians Never Lie\Assets\Game\Resources\load_screen.jpg`
- Actual format: JPEG/JFIF; dimensions **2752×1536**.
- Source and imported SHA-256: **`d08c7d6e56cf55ed01b3d43177fe1cef50cbd90f058b8653cede7d2437f4a8cb`**.
- Replaced old PNG SHA-256: `a682223e8f19a303681ea9b7487cbbe2f3c6d18696986c044fb40308892688f9`.

The copy changes only the filename extension for Unity import. The encoded bytes are identical: no recompression, recoloring, destructive crop, regeneration or image editing. `Resources.Load<Texture2D>("load_screen")` resolves to exactly one resource, the new JPG. The prior PNG is absent from game resources. Unity force-reimport and resource/path/hash/dimension checks passed in all Phase I builds. The importer retains sRGB, no mipmaps, no NPOT resizing, uncompressed pixels, clamp and non-readable CPU data.

Rendering uses white tint and `ScaleMode.ScaleAndCrop`: aspect ratio is preserved and any screen-edge cropping is nondestructive. Opaque cards provide text contrast. The same existing visibility predicate covers the entire pre-game flow and excludes all generated-city/in-match phases. Missing resources fall back to the light background; deliberate null-resource captures were readable on both peers.

### Actual runtime image verification

This was verified in rendered game windows, not only by compilation or a non-null texture check. The new image is visually distinct: a two-line title on the left and a red-eyed politician with a megaphone on the right.

The short **Release verification** run captured six states on each peer: initial Host/Create and Client/Join menu, connecting, lobby, two-player Ready wait, initial match-start countdown and first preparation. Both peers passed continuous frame-by-frame visibility checks:

| Peer | Resolution | Pre-game frames with background predicate true | Preparation frames with background predicate false |
| --- | --- | --- | --- |
| Host | 1920×1080 | 16,193 | 886 |
| Client | 1366×768 | 11,050 | 929 |

An unobstructed image-region sample (x=3–20%, y=30–70%, nine-pixel spacing) was compared against each peer's initial-menu capture. All **1,776 Host / 910 Client** samples matched exactly in connecting, lobby, Ready wait and countdown. At first preparation, **0** samples matched. This supplements the visual inspection and phase assertions; it does not claim every rendered pixel was measured continuously.

- [Host initial menu](Logs/Task7_5PhaseI/render-pregame/fd8f68a99ae14a8ca761c0883fd3d699/host-initial-menu.png)
- [Client join/connecting](Logs/Task7_5PhaseI/render-pregame/fd8f68a99ae14a8ca761c0883fd3d699/client-join-connecting.png)
- [Client two-player Ready wait](Logs/Task7_5PhaseI/render-pregame/fd8f68a99ae14a8ca761c0883fd3d699/client-two-player-waiting-ready.png)
- [Host initial countdown with new art](Logs/Task7_5PhaseI/render-pregame/fd8f68a99ae14a8ca761c0883fd3d699/host-initial-countdown.png)
- [Client first preparation without art](Logs/Task7_5PhaseI/render-pregame/fd8f68a99ae14a8ca761c0883fd3d699/client-first-preparation.png)
- [Safe missing-image fallback](Logs/Task7_5PhaseI/render-network/89808292b407428692ede1c7f5f0457b/client-lobby-fallback.png)
- [Pixel measurements](Logs/Task7_5PhaseI/background-pixel-evidence.json), [Host frame checks](Logs/Task7_5PhaseI/render-pregame/fd8f68a99ae14a8ca761c0883fd3d699/host-result.txt), [Client frame checks](Logs/Task7_5PhaseI/render-pregame/fd8f68a99ae14a8ca761c0883fd3d699/client-result.txt)

## Automated and multiplayer evidence

`RallyPhaseIChecks.RunChecks` passed, including the existing Task 1–7 and Phase A/D/E/F/G/H focused check chain. It ran again in both clean deliverable builds. The old Phase H log label still says “parchment contrast”; that inherited assertion now checks the new palette, not an old runtime theme.

The chain verifies deterministic city populations, six speeches, five-city model progression, all four Ready gates, movement/role setup, transcript identity/order/duplicates, evaluation validation, 120-second deadline, atomic invalidation, Overall 80/20, donations, counter influence limits, immutable snapshots, owner history/privacy and 30-second review. Phase I adds the modern contrast/surface/radius and exact replacement-resource assertions. [Clean build/check log](Logs/Task7_5PhaseI/build-clean.log).

The Development verification player also completed the existing focused **real Photon Fusion Host/Client** fixture on one PC. It used synthetic transcripts and controlled HTTP/evaluator responses, clearly labelled in the screenshots. It did not use real microphone capture or real Ollama inference.

- Six first-city slots plus one second-city slot; seven retained owner history records each. Three stage and three counter histories remained separately accessible for the completed city.
- Six controlled HTTP evaluations exercised the actual Unity transport/parsing boundary. Other results and timeout clocks used the existing controlled fixture.
- First review: **1,920 ticks / 64 Hz = 30 seconds**. All **seven** recorded timer targets matched on both peers. Later clocks were accelerated by the test harness only.
- Valid turns committed. Simulated 119.99-second pending / 120-second invalidation and service failures discarded partial results, retaining no Overall, donation or NPC effect. Late/duplicate responses could not replace terminal history.
- Lobby readiness gating, Ready submissions, duplicates, synchronized next-city progression and older-city history preservation passed. The full four-gate/five-city checks are model tests, not a new full live campaign.
- Tab mode paths cleared movement/look and respected phase authorization. Authorized End Speech/Ready paths passed; unauthorized End Speech did not advance the turn. These were programmatic interactions, not physical keyboard/mouse testing.
- Only owner history/finances and public city/Overall state were exposed. Client host-only vote/audience state remained absent. Disconnect still cancelled the match and preserved the prior locked city.

[Host results](Logs/Task7_5PhaseI/render-network/89808292b407428692ede1c7f5f0457b/host-results.txt), [Client results](Logs/Task7_5PhaseI/render-network/89808292b407428692ede1c7f5f0457b/client-results.txt), [timing/request measurements](Logs/Task7_5PhaseI/render-network/89808292b407428692ede1c7f5f0457b/measurements.json). There are **54** Development fixture captures plus **12** Release pre-game captures. No detected runtime exceptions or GUI errors occurred in these player logs.

## Clean builds

| Configuration | New output folder | Build time | Packaged files / bytes |
| --- | --- | --- | --- |
| Development | [Builds/Task7_5PhaseI](Builds/Task7_5PhaseI/) | 25.27 s | 309 / 185,823,458 |
| Release | [Builds/Task7_5PhaseIRelease](Builds/Task7_5PhaseIRelease/) | 18.70 s | 189 / 118,247,041 |

Run `PoliticiansNeverLie.exe` from the complete folder. Both identify themselves as **7.5I.1**. Builds use Unity **6000.3.9f1**, Windows x64. The verification builds under `Logs/Task6/CleanProject/Builds/*Verification/` contain test drivers and are **not deliverables**.

Both temporary probes were removed from the isolated source before building clean outputs. The clean builder rejects probe sources. Binary inspection found no `SmokeProbe` or editor check types; Release also excludes `RallyFrameDiagnostics`. Compiled constants remain **120-second AI / 30-second review**. [Binary checks](Logs/Task7_5PhaseI/clean-binary-checks.txt).

All **498** packaged files were hash-verified against the isolated build outputs; `DoNotShip` folders were excluded. [Artifact manifest](Logs/Task7_5PhaseI/build-artifacts.json). Assembly-CSharp SHA-256:

- Development: `8e0a006f968a5503ae42cfd0f75f272016bce6b954b7406947695903a06467cf`
- Release: `c3a5cc8074a89d7b9eb0f50e16b30910a93438a2172bc9c151f6af8e530a8797`

Both clean executables ran for eight seconds without unexpected exit or detected runtime errors/probe startup, then were deliberately stopped. This final smoke check was headless and does not verify rendering or hardware. [Startup evidence](Logs/Task7_5PhaseI/clean-startup-result.txt).

All **6,457** files in the pre-task build snapshot remain unchanged. No previous verified build was overwritten. [Preservation evidence](Logs/Task7_5PhaseI/prior-build-preservation.json).

## Manual two-PC checks and remaining limitations

1. Transfer the **entire Phase I Release folder** through LocalSend. Keep STT local on each PC at `127.0.0.1:8765`; keep PoliticalAI and `llama3.1:8b` on the designated Host. Follow the existing [two-PC setup](PHASE_E_TWO_PC_SETUP.md). Client requires neither Unity Hub nor Ollama.
2. Confirm `7.5I.1 / Release`. On both PCs, inspect the new artwork from initial menu through Create/Join, connection, lobby, Ready wait and initial countdown. It must disappear at first preparation and stay absent in rally, review, city summary and inter-city Ready.
3. Inspect both requested resolutions at actual monitor scaling. City demographics should stay prominent; Overall should be smaller directly underneath. Check all six scores and both public Overall columns, selected/disabled history tabs, long transcript scrolling, Economy and Profile evidence. Artwork edges may crop slightly; cards intentionally obscure part of the decorative image.
4. Physically press/release and hold Tab, use the mouse and WASD, open/close panels, and use authorized End Speech/Ready. Confirm no movement/look or accidental speech action while interacting with UI. Programmatic control-path checks do not replace this physical-input check.
5. Inspect older-city stage/counter histories while current Overall remains unchanged by selection. Confirm only own finances/transcripts/results appear. Complete a Ready gate and confirm synchronized countdown; disconnect a peer and confirm cancellation.
6. In Development, open Debug to inspect the themed diagnostics and return to the HUD. It is hidden by default and absent from Release. Verify real microphone/STT/backend operation using the existing setup; no hardware or real-model claim is made by this visual-only phase.

No unresolved blocking visual defect was found at the tested resolutions. Human readability preference, compact Overall legend comfort, other aspect ratios/DPI settings, physical controls and two independent Windows PCs remain manual checks. Phase B semantic calibration remains deferred. No model, rubric, scoring, microphone, network, privacy or campaign rule changed.
