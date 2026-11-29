# Final UI color, role and timer polish

2026-11-29 • Version **7.5I.4** • Unity **6000.3.9f1** • Windows x64.

## Visual changes

- Stage speaker text is teal; counterpropaganda text is blue; non-speech states remain neutral. Role assignment is unchanged.
- One centralized `IdeologyColor(axis)` mapping supplies city labels/percentages, both public Overall columns, individual/history ideology scores and explanations, and the optional development evaluation display. Each name/value pair uses the same GUIStyle/color. No score or transcript is transformed.
- Preparation headings are dark amber, active speech green, AI waiting/review blue, invalid review/cancellation muted red. City Ready is neutral while the local player waits and green after their Ready; the synchronized countdown is green. Status wording remains visible, so color is not the sole signal.
- Speech history/Overall headings use restrained blue, Economy/donation headings green, and city summary headings amber. Buttons and their semantic colors/dimensions are unchanged.
- The right timer card now has a fixed 184×24 heading rectangle and 96×40 digit rectangle, with the existing 24×24 clock centered at exactly the same Y as the digit area. Eight logical pixels separate the clock and reserved digit areas. The heading does not wrap. All three rectangles stay fixed across phase titles and 120/60/30/single-digit values; digits remain right-aligned within their reserved area.

### Central palette and contrast

The suggested hues were darkened for small-text readability on existing light panels. Ratios below use the configured text RGB values against the darker of the two text surfaces, `#F6F7F4`; contrast on white is higher.

| Ideology | Color | Minimum contrast |
| --- | --- | --- |
| Communist | `#AC3F4D` | 5.47:1 |
| Capitalist | `#88621F` | 5.12:1 |
| Liberal | `#286D9E` | 5.18:1 |
| Socialist | `#A45327` | 5.08:1 |
| Democrat | `#17766B` | 5.09:1 |
| Fascist | `#75538E` | 5.77:1 |

Role green/blue use `#17766B` / `#286D9E`; preparation amber `#946515` achieves 4.73:1, warning red `#A54149` achieves 5.66:1. No ideology receives positive/negative icons, labels or gameplay meaning. Styles are initialized once; the change adds no texture/icon dependency.

## Actual verification

**PASS — focused editor checks:** centralized six-color identity; city/name/value/style bindings; role/phase/invalid/Ready palette; ≥4.5:1 text contrast; timer containment and center alignment at both resolutions; all phase labels and 120/60/30/15/3/0/dash glyphs fit. The prior Task 1–7, Phase A/D/E/F/G/H/I, header and player-name regression chain also passed. [Verification build log](Logs/FinalUIColorPolish/build-verification-final.log).

**PASS — real Fusion peers with controlled evaluation data:** Host at **1920×1080**, Client at **1366×768**, D3D11/windowed on this PC. Six slots in the first city, summary/Ready/countdown, next-city preparation and one next-city slot completed. Both peers rendered both speaking roles and preserved duplicate Turkish names, history navigation, public ideology percentages, owner-only results/finances, input-mode handlers and disconnect cancellation. Each peer passed **20 phase-specific runtime color/style assertions**. [Host results](Logs/FinalUIColorPolish/render/77b19dcae4da40428109c4dea3fd4247/host-results.txt), [Client results](Logs/FinalUIColorPolish/render/77b19dcae4da40428109c4dea3fd4247/client-results.txt).

The first review elapsed for the real 30 seconds. Later reviews used simulated clock advances after confirming equal target ticks. Controlled evaluations checked success before 120 seconds, timeout/service-failure atomic invalidation, rejected late results, preserved prior effects and locked city data. These are regression fixtures, **not real Ollama scoring or microphone evidence**. No full five-city AI campaign was repeated.

**PASS — rendered evidence:** 74 campaign screenshots plus two dedicated Release timer sample sheets. Inspected representative captures:

- [1366×768 preparation, public ideology and compact Overall](Logs/FinalUIColorPolish/render/77b19dcae4da40428109c4dea3fd4247/client-preparation-0.png).
- [1366×768 stage role, owner history, matching ideology scores/reasons](Logs/FinalUIColorPolish/render/77b19dcae4da40428109c4dea3fd4247/client-ideology-0-0.png).
- [1920×1080 stage role after rotation, both Overall profiles and history](Logs/FinalUIColorPolish/render/77b19dcae4da40428109c4dea3fd4247/host-ideology-0-3.png).
- [1920×1080 timer sample sheet](Logs/FinalUIColorPolish/gallery/fbfb4215964d44be8c7f22c230b64891/host-timer-color-gallery.png).
- [1366×768 timer sample sheet](Logs/FinalUIColorPolish/gallery/fbfb4215964d44be8c7f22c230b64891/client-timer-color-gallery.png).

The sample sheets explicitly render production timer styles/geometry with 15/60/120/30/0/3 values; they are isolated presentation samples, not six simultaneous gameplay timers. No text clipping, card overlap or timer-heading wrapping was observed. History remains scrollable, so not all six long explanations are visible at once. The first campaign's test-gallery layer drew behind the normal UI; that test-only depth issue was corrected and the dedicated Release gallery rerun passed. Use the `gallery/` images linked above as sample-sheet evidence, not the earlier campaign files named `timer-color-gallery`.

The four rendered-player logs contain no detected exceptions/assertion failures: [log check](Logs/FinalUIColorPolish/runtime-log-check.txt). Physical mouse/keyboard input and two separate PCs are not claimed by these programmatic checks.

## Preservation and changed files

Only three existing runtime files changed:

- `FusionLauncher.UI.cs`: cached text colors/styles, small heading accents and fixed timer geometry.
- `MatchController.AI.cs`: only the development-only `DrawEvaluationStatus` ideology labels now use the central palette. All evaluation/network code before that display method is byte-identical to the pre-task file.
- `RallyBuildInfo.cs`: version `7.5I.4`.

Added: `Assets/Game/Editor/RallyFinalUIColorChecks.cs`/metadata, Tools-only `RallyFinalUIColorSmokeProbe.cs` and `Run-FinalUIColorGallery.ps1`, and this report. The probe is removed from the isolated project before deliverable builds.

[Scope audit](Logs/FinalUIColorPolish/scope-audit.json) compares 202 existing files. [Method comparison](Logs/FinalUIColorPolish/unchanged-methods.json) confirms the compact button wrapper, button palette/state selection, name-entry menu, microphone setup, history navigation/data lookup and pre-game backdrop are unchanged. STT, backend/model/rubric, PlayerRef/name registration, Ready authority, gameplay timing, voting, NPCs and donations are unchanged. Source image and importer are unchanged.

All **7,951** previously present build files retain their original hashes: [preservation evidence](Logs/FinalUIColorPolish/prior-build-preservation.json). No previous output folder was overwritten.

## Clean builds

| Configuration | New output | Build time | Packaged files / bytes |
| --- | --- | --- | --- |
| Development | [Builds/FinalUIColorPolish](Builds/FinalUIColorPolish/) | 25.62 s | 309 / 185,837,691 |
| Release | [Builds/FinalUIColorPolishRelease](Builds/FinalUIColorPolishRelease/) | 19.06 s | 189 / 118,257,729 |

Run `PoliticiansNeverLie.exe` from the complete folder. Both PCs should use the same version.

- [Clean build log](Logs/FinalUIColorPolish/build-clean.log): both succeeded; Unity exited successfully.
- [Binary checks](Logs/FinalUIColorPolish/clean-binary-checks.txt): version 7.5I.4, no smoke probes or editor-check types, Release development diagnostics excluded, AI timeout **120 s**, review **30 s**.
- [Artifact manifest](Logs/FinalUIColorPolish/build-artifacts.json): all 498 packaged files hash-verified against isolated build outputs; `DoNotShip` folders excluded.
- [Source comparison](Logs/FinalUIColorPolish/clone-source-check.txt): all 44 C# files match the isolated clean build project; neither Assets/Game tree contains a temporary probe.
- [Startup checks](Logs/FinalUIColorPolish/clean-startup-result.txt): each clean executable ran headlessly for eight seconds without unexpected exit, detected exception or probe startup, then was deliberately stopped. This is startup evidence, not rendering evidence.

Assembly-CSharp SHA-256:

- Development: `efcb10def7d6260ab87ddeaf019fd2613af3227b0ddb94d77c7f9cce22453d94`
- Release: `5c1719311e5e3746be34a0c4be00a031510cfc38b684bf257c359cecf26ec509`

## Manual acceptance / limitations

1. Transfer the entire new Release folder to the second PC; retain existing per-PC STT and designated Host backend/Ollama services. No setup/model change is needed.
2. At 1920×1080 and 1366×768, confirm stage/counterpropaganda colors on both peers, amber preparation, green speech, blue waiting/review, warning text on invalid turns and Ready states. Check long player names remain readable through full labels/tooltips.
3. Compare each city ideology name and percentage with the same ideology in both Overall columns and stage/counterpropaganda history. Scroll through all six explanations; confirm exact transcript text is unchanged.
4. Observe 120/60/30/single-digit countdowns: fixed title and icon positions, centered clock/digit areas, no clipping. Verify the three cards and left panels remain unobstructed.
5. Physically test hover/click/keyboard activation of compact controls, Tab into/out of FPS, history scrolling, alt-tab, Ready and authorized End Speech. Automated tests invoke the existing handlers rather than supplying physical input.

No unresolved automated failure remains. Unusual DPI/aspect ratios, monitor color rendering and individual/color-vision accessibility preferences still need manual review; textual labels/statuses remain available independently of color. No manual two-PC hardware, live microphone or live Ollama test was performed. Verification players under Logs include test drivers and must not be distributed.

No Task 8, unrelated refactor, commit or push.
