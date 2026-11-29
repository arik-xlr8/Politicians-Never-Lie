# Final visual and UX refinements

Version `FinalVisualUX.1`, Unity 6000.3.9f1, Windows x64. Three isolated packages; no commit or push. Physical two-PC acceptance remains deferred to final QA.

## Approved scope and implementation

The attached final-refinements request supersedes the previous toy-only warehouse presentation. Winner determination, interaction authority, timers, fail-safe progression and terminal lifecycle remain unchanged. The latest Visual Phase 3 report/builds, existing scene wrappers, UI, speech history, imported art and warehouse implementation were inspected first.

**Package A — notebook and compact HUD.** The secondary results/history container now has a light paper surface, cached metallic ring texture, layered page edge and restrained shadow. Existing city/stage/role selectors remain. The transcript and explanation controls are pinned above the scroll area. Five quality criteria, all six speech ideology scores and the donation summary fit without scrolling in the normal completed-result examples at both supported resolutions. Long errors or unusually large supplementary content may still scroll safely.

The modal copies the selected owner/city/speech/role record, rather than using the latest evaluation. Complete text is preserved verbatim; invalidated partial STT is explicitly labelled. Counterpropaganda has its own history and transcript control. X, Escape or Tab dismiss the modal without losing selection; dismissal does not enter FPS mode. While open, underlying controls are disabled and the input loop returns before movement/look/E processing. A later phase that resets the selected panel also clears the modal. Text remains plain, with rich text disabled.

The timer is a fixed 148 x 102 logical-pixel card, with a wrapped phase heading and aligned clock/digits. It uses the original Host-synchronized timer. Left city/Overall bounds and data are unchanged. Modern palette and small corner radii remain; no parchment-wide theme replacement.

**Package B — rally and pregame.** The local RallySquare wrapper now uses 20 varied Kenney buildings instead of 12, with varied widths, setbacks, six model shapes and three shared atlas tints. Buildings are combined into three material batches. Visible perimeter fencing and the audience barrier are removed; original stage rails, arena colliders, role constraints, spawn points and all 100 NPC positions remain. The rally ground is warm tan. No networked decoration or crowd Animators were added.

The user supplied root `load_screen.png` during this task. It is copied byte-for-byte to `Assets/Game/Resources/load_screen.png`, retaining the prior image GUID/import settings. The obsolete Unity `load_screen.jpg` resource was removed to avoid ambiguous lookup; root `load_screen.jfif` and prior builds remain. The new image is 1672 x 941, uses aspect-preserving ScaleAndCrop, a 22% black veil and localized translucent text backing. Main actions and lobby Ready use borderless text buttons with blue hover/focus and green pressed feedback. Player/room inputs remain normal readable fields. The image persists through menu, connection, lobby and initial countdown, and disappears at preparation. In-match Ready screens retain their established presentation and behavior.

Actual assets: `Assets/Game/Art/ThirdParty/Kenney/kenney_city-kit-commercial_2.1/Models/FBX format/building-{a,c,g,e,f,k}.fbx` and `detail-parasol-a.fbx`; existing `Assets/Game/Art/Prefabs/Characters/Resources/RallyCrowdModels.asset` and its six Low Poly People idle/wave variants. No imported third-party source was edited.

**Package C — scripted shot and WIN screen.** `FinaleShotPresentation` reads the existing replicated warehouse action epoch through `RallyWarehouse.Present`. It has no input, RPC, damage, scoring or vote logic. There is at most one sound/shot event per room instance. Muzzle flash lasts from action time 1.00 to 1.10 s; seven small red impact flecks last 1.06 to 1.51 s; a 14-degree maximum cosmetic avatar reaction recovers by 1.56 s. Effects use local primitives and existing URP Lit; no persistent decals, blood pools, gore or combat system. The impact follows the visible avatar surface, and cosmetic rotation is restored during cleanup. The original six-second finale/fade, 30-second interaction fallback and winner-only authenticated E remain.

No suitable imported gunshot audio asset was found. The sound is an original short synthesized impulse, not a downloaded/licensing-unknown recording. Its audibility and subjective quality require manual headphones/speaker QA.

The completed screen adds each finalized city's public vote totals and percentages, winner/runner-up names and city-win tally. It copies only the local player's recorded completed-stage count/average quality and earned donation receipts. Missing seeded-fixture history is labelled unavailable rather than fabricated. Opponent purchases, balances and private influence are never copied. Existing terminal acknowledgment, return-to-menu and fresh-session lifecycle remain.

## Incremental checks and corrected findings

- `Logs/FinalVisualUX/package-a-focused.log`: Package A compilation, prior regression chain, 60 full/partial long Turkish transcript cases (20,000 characters), missing-text handling, modal/input integration and both-resolution geometry passed.
- `Logs/FinalVisualUX/package-b.log`: Package A rerun, asset generation, current PNG hash/import, rendering structure, no new colliders/network objects, absence of decorative enclosure and previous gameplay checks passed before Package C work.
- The inherited UI fixture initially expected an in-game phase-color header in the new minimalist lobby. That obsolete presentation assertion was updated to apply only to actual gameplay headers; authority/readiness checks were retained. The timer assertion now measures wrapped text height rather than requiring every heading on one line.
- Visual review found the transcript action below the initial fold. Actions were moved into a fixed notebook toolbar and redundant summary lines condensed. Final screenshots show all essential result values and actions at 1366 x 768 and 1920 x 1080.
- The first finale run completed its gameplay assertions but exposed a stripped runtime-only Unlit shader and resulting exceptions. **That run is rejected as visual acceptance.** The effect now uses the already-shipped URP Lit shader. The removable fixture treats runtime errors/exceptions as failures. A subsequent run passed without those errors. Impact placement was then attached to the reacting avatar surface for visibility.
- An encoding error and a Unity/Fusion `LogType` ambiguity in new test code were corrected before successful checks/builds; these were not accepted as passing runs.

## Multiplayer and rendered evidence

Tests use real local Fusion Host/Client processes, deterministic synthetic speech/election fixtures and accelerated clocks. They do not replay a full Ollama campaign or record physical microphones. Test-only drivers are outside production Assets and copied only into the isolated verification project.

Evidence under `Logs/FinalVisualUX/`:

| Fixture | Evidence directory | Result |
| --- | --- | --- |
| Campaign/history | `campaign/bff50418ab234070a8578e9a725dcd9c` | Both peers pass: Turkish duplicate names and identity badges, pregame readiness, full/partial transcript selection, separate roles, invalid-turn rollback, old-city history, synchronized review/Ready, Tab/input clearing, owner-only data, disconnect cancellation. |
| Final notebook layout | `campaign/6d0d079143354026a828cfbc0a117b35` | Short first-speech rerun passes on both peers; fixed transcript buttons, exact selected text, modal close/selection preservation and both-resolution captures. |
| Client-winner finale after shader fix | `finale/integrated-client-160404b69e5440498785f126da377207` | 1-4 tally, early balcony End, unauthorized/distant/stale/duplicate E rejected, one shot per peer, unchanged results/Overall/finances, six-second conclusion, terminal cleanup, new two-player lobby. No runtime exception. |

The synthetic election fixture can contain extreme 0/100 city results; these are deliberately locked fixture values, not AI-generated results or changed vote formulas. The warehouse fixture also exercises existing synthetic PCM transport; it is not proof of physical audibility.

Final source Host-winner/fail-safe evidence: `finale/integrated-auto-b3e4936bc8c34cd9a3532cb70ee45eda`. Both peers passed 5-0 winner synchronization, accelerated balcony/interaction expiry, actual rendered muzzle/impact windows, one shot, six-second action, immutable protected state, terminal acknowledgment, Host-first return, retained Client results and fresh lobby. `host-muzzle-flash.png`, `host-brief-impact.png`, `client-muzzle-flash.png`, `client-brief-impact.png` and terminal captures show the final presentation. The Client-winner run predates only impact-surface placement and independent world-font refinement; authority, event/score logic and terminal lifecycle are identical.

Exact shot-edge captures exposed transient HUD glyph loss when warehouse world labels changed. Warehouse signs now use a separate dynamic Windows font atlas (Arial, with Liberation Sans fallback), and text is assigned only when it changes. No font file or external package is distributed. The final rerun's shot-edge captures show complete HUD text. This is isolated to local warehouse presentation.

`accepted-evidence.json` records passing peer endpoints and zero matching runtime exception/reference/shader errors in the four accepted runs. The earlier stripped-shader run is deliberately excluded.

## Manual final-QA checklist and limitations

1. Transfer the complete new Release folder to both PCs; keep previous builds. Use existing per-PC localhost STT and designated-Host backend/Ollama setup. No new service or dependency is required.
2. At 1920 x 1080 and 1366 x 768 inspect the new image, player/room fields, borderless Host/Client/Ready actions and focus/hover states. Confirm image continuity through the five-second countdown and immediate disappearance at preparation/in-match Ready.
3. Open stage and counterpropaganda history in several cities. Check exact original STT, long scrollable text, explanations, X/Escape/Tab dismissal and preserved selectors. While modal is open, try WASD, mouse look, E, Ready and End Speech: none may affect gameplay.
4. Walk the original rally bounds, inspect 100 spectators, tan floor, city variety and stage sightlines. Invisible legal boundaries deliberately remain; peripheral building decoration has no new collision.
5. Test both winner identities in the warehouse. Approach and E once, repeat E, try it as loser and with UI open. Observe one brief flash, sound, restrained impact/reaction and normal fade. Also test no-interaction fallback. No outcomes, funds, Overall or votes may change.
6. Check the five public WIN rows and own recorded statistics, then return in both orders and create a fresh room. Confirm no old objects/audio/Runner remain. Disconnect before terminal completion must still cancel.
7. With headphones, verify existing two-way warehouse voice and the synthesized shot sound. These were not physically auditioned in automated tests.
8. Measure the GTX 1070 Ti PC separately with normal services/voice active. Local capped RTX 3070 results do not establish lower-end GPU headroom, thermal behavior or real two-PC network performance.

This remains functional stylized art: existing grid-based NPC placement, simple avatar reaction and synthesized sound. No detailed weapon animation/hand IK, general combat, AI calibration or unrelated gameplay feature is included.


## Final measurements and clean deliverables

One Windows PC, Ryzen 5 5600X / RTX 3070, two visible D3D11 Development fixture processes: Host 1920 x 1080, Client 1366 x 768, VSync off / 60 FPS cap. No concurrent build, real STT capture or Ollama inference during samples. Existing Editor/background environment retained. Screenshot/reflection/JSON fixture work is included.

| Scene / peer | Mean FPS | Mean ms | p95 ms | Maximum ms |
| --- | ---: | ---: | ---: | ---: |
| Rally / Host | 59.37 | 16.843 | 16.817 | 161.475 |
| Rally / Client | 59.76 | 16.733 | 16.762 | 57.929 |
| Balcony / Host | 59.19 | 16.894 | 16.866 | 68.631 |
| Balcony / Client | 59.66 | 16.761 | 16.807 | 35.916 |
| Warehouse / Host | 59.62 | 16.773 | 16.731 | 61.439 |
| Warehouse / Client | 59.79 | 16.724 | 16.787 | 36.024 |

Raw samples: `Logs/FinalVisualUX/performance.json` and the referenced per-peer metric files. Rally samples span approximately 29 seconds per peer across the controlled speech windows; finale scene samples cover approximately eight seconds each after setup. Warehouse measurements cover the steady interaction phase, not an isolated shot-burst benchmark. Maxima include captures/fixture work. No material steady frame-rate regression was observed near the cap: prior Visual Phase 3 comparable Host/Client balcony values were 59.25/59.62 FPS and warehouse 59.58/59.81 FPS. This is not a controlled uncapped GPU benchmark or proof of GTX 1070 Ti performance. No temperature/power conclusions are made.

Both final clean builds compiled and passed the focused Task 1-9B/visual regression chain in `Logs/FinalVisualUX/build-deliverables-final.log`:

| Build | Executable | Files | Bytes | Unity build time |
| --- | --- | ---: | ---: | ---: |
| Development | `Builds/FinalVisualUX/PoliticiansNeverLie.exe` | 309 | 229,370,643 | 15.336 s |
| Release | `Builds/FinalVisualUXRelease/PoliticiansNeverLie.exe` | 189 | 161,752,333 | 18.007 s |

Transfer the entire folder. `BUILD_INFO.txt` explicitly identifies `FinalVisualUX.1` and its configuration. The editor build-metadata writer was corrected to derive configuration from BuildOptions, rather than the Editor's always-Development constant; corresponding text metadata was corrected before packaging, without altering the already-verified runtime assemblies.

Assembly-CSharp SHA256:

- Development: `4b7efd20360a9600f87c15c3960a8c2a130be2af4f2bae627953ea3d9fa2f8bf`
- Release: `b29fe73fac4bf4329b9a2e583a39f588308b635e16871e797b2bc67924172ce1`

`clean-binary-checks.txt` confirms no temporary smoke drivers or Editor checks in either runtime assembly, expected visual/voice classes present, and unchanged embedded AI 120 / review 30 / counting 30 / spending 15 / runoff 30 / balcony 60 / warehouse 30 and 6-second constants. Development diagnostics are absent from Release. DoNotShip directories are excluded and delivered files match their isolated outputs by hash. Neither production nor isolated Assets/Game contains a smoke driver.

Both final executables passed an eight-second hidden headless startup without runtime errors (`clean-startup-result.txt`, `startup-*.log`); these test processes were stopped. This is a startup check, not a rendered Release finale or physical hardware test. Rendered multiplayer evidence comes from the removable-fixture Development player with the same production presentation source.

Preservation evidence (`preservation.json`): all **12,433** earlier build files, **2,366** third-party source files and **111** explicitly protected gameplay/service/presentation files retain their original hashes. All remaining changed pre-existing files are listed there and belong to the approved presentation/check/art scope. Root and isolated project-local Assets/Game contents match. Source and imported PNG SHA256 are both `3eebfd1dc802c2a6b226a920b7c4055d4dbd0159afd3b6587329e2dd1d4e3ed2`.

`final-editor-check.log` additionally passes compilation and the final Package A-C checks after the editor-only metadata correction. `git diff --check` passes.

Existing harmless Editor warnings remain: Fusion dependency refresh deferred until postprocessing and optional Unity Cloud native-symbol upload without authentication. Intentional peer shutdown may produce transport leave warnings. No unresolved automated failure or runtime exception remains in accepted runs. Physical two-PC input/audio, GTX 1070 Ti performance and subjective final-art acceptance remain manual, as requested.

## Changed files overview

- `FusionLauncher.UI.cs`, new `FusionLauncher.Notebook.cs`, new `FusionLauncher.Pregame.cs`: notebook, pinned details, compact timer, depth and pregame styling/image integration.
- `FusionLauncher.cs`: modal input guard and dismissal; network authority/input payloads unchanged.
- `FusionLauncher.Warehouse.cs`: public completed vote percentages and owner-only recorded statistics; existing cleanup remains.
- `RallyWarehouse.cs`, new `FinaleShotPresentation.cs`: one cosmetic shot, short reaction/impact and isolated world-sign font; original bounds/interaction state machine untouched.
- `RallyBuildInfo.cs`: delivery version identification.
- `RallyVisualPhase1Assets.cs` and regenerated local Rally materials/meshes/prefab: tan ground, removed visible fencing, varied batched city dressing.
- `Assets/Game/Resources/load_screen.png` and retained image GUID/import settings; obsolete imported JPG removed.
- `FinalVisualUXChecks.cs`, targeted updates to `RallyPhaseIChecks.cs` and `RallyFinalUIColorChecks.cs`: current-image, notebook and timer assertions, focused checks and separate build entry points.
- `Tools/Verification/FinalUX*SmokeProbe.cs`, corresponding runners and artifact verifier: removable deterministic fixtures, never shipped.

Stop point: approved packages A-C complete. No unrelated gameplay, model/scoring, election/phone logic, commit or push.


## Approved addendum - fictional politicians and semantic buttons

The addendum is version `FinalVisualUX.2`. The original `FinalVisualUX.1` builds and evidence above remain historical and unchanged. The new changes below supersede only the avatar appearance and button-color description above.

### Assets and implementation

Inspected six male prefab variants in `Assets/DavidJalbert/LowPolyPeople/Prefabs/`, their materials/palette textures, the 21-bone generic skeleton and included idle animation. The pack has no configured Humanoid Avatar. The existing player already used a static baked idle mesh, with no Animator. That architecture is retained: this is not a new rig or animation retargeting implementation.

Both fictional candidates derive from `normal man c.prefab` sampled with `Prefabs/Animations/normal idle.anim`. Local copies add tailored lapels, white shirt/collar, colored ties, full-length suit sleeves, different silhouette proportions and hair treatment. A has a navy suit, red tie, swept blond hair and pale temple accents; B has a charcoal suit, burgundy tie and compact black hair. These are simplified stylized fictional characters, not exact real-person portraits. Final subjective likeness/age/art approval remains a manual check.

Generated meshes, 16-pixel shared-per-character palette textures, URP Lit materials and standalone visual wrapper prefabs are under `Assets/Game/Art/Prefabs/Characters/Politicians/`. A has 1,146 triangles; B has 1,142. Each uses one existing MeshRenderer and one material. There are no added character colliders, network objects, runtime Animator instances, root motion, packages or downloaded art. Source assets and the 100-person crowd are untouched.

`PoliticianAvatarPresentation` selects A for the existing authoritative PlayerOne identity and B for PlayerTwo, identically on both peers. It only reads the public PlayerRef mapping and replaces mesh/material references. It does not use names, winner status, scoring or local Host/Client UI role to select an identity. The existing `Visible Avatar` transform and serialized renderer remain in place, so RallyPlayer controls own-body hiding and the warehouse cosmetic hit reaction still targets the same child. Movement, camera, mic/voice and simulation code were not edited.

Buttons retain compact label-derived widths, padding and 6 px radii. Stable control IDs select blue navigation, teal Ready/confirmation/purchase, warm coral-orange details/options/End Speech, and coral-red close/back/cancel. Abandon-session controls additionally use bold type. Cancel Ready now has a separate presentation ID, but invokes the identical readiness method. Selection retains its existing bullet and adds a darker fill/bold text. Inactive controls use neutral gray. The pregame menu remains text-only in its original lower-left layout, with cached semantic text/hover/focus/pressed styles; no filled button surfaces or borders were added. The X detail control uses the shared close style.

### Focused automated and multiplayer evidence

- `Logs/FinalUXAddendum/inspect.log`, `palette.log`: real asset/rig/color-region inspection; imported-character preview captured before changes.
- `build-verification.log`: Unity compilation, the existing Task 1-9B and Visual 1-3/Final UX regression chain, both-resolution layout and enabled-button contrast checks, new appearance/reference/visibility structure and semantic mappings passed.
- `finale/integrated-client-75951dda2b1d4471aecc442bd22f9395/`: two actual Fusion peers, Host at 1920x1080 and Client at 1366x768. Both peers confirmed PlayerOne=A and PlayerTwo=B; own renderer disabled, remote renderer enabled; stable network ownership; no Animator. Both remote appearances were captured and inspected. Controlled Client victory (1-4), 60-second timer configuration, early End Speech, existing warehouse positioning/reach, winner-only E, stale/wrong-owner/duplicate rejection, synchronized six-second finale and exactly one cosmetic shot passed. Finalized results, Overall, finances and AI request count remained unchanged. Both peers reached MatchComplete, returned to menu with no orphan Runner/avatar, and joined one fresh clean lobby. Dedicated synthetic PCM transport was exercised; this was not a physical microphone test.
- `campaign/db1f27c105df4af7a3020508b0bf67aa/`: focused first-turn fixture with controlled local HTTP responses and synthetic STT, not an Ollama campaign. Both peers passed duplicate Turkish-name handling, Ready/start, preparation, Tab/FPS input clearing, own-history/privacy association, full selected transcript preservation, modal input isolation and Tab dismissal. Final notebook screenshots at both resolutions were inspected: compact colored controls fit, and city/Overall/header/loading layout remained intact.
- The initial button gallery exposed overly dark pressed pregame text under the linear-color player. Text color conversion and pressed luminance were corrected without changing controls. A final reimported character preview also exposed small forehead gaps caused by raising fringe boundary vertices; that optional deformation was removed. These rejected intermediate previews are not the final visual evidence.

### Measured performance

Conditions: one Ryzen 5 5600X / RTX 3070 PC, two visible D3D11 Development players simultaneously, Host 1920x1080, Client 1366x768, 60 FPS cap, VSync off, no concurrent Unity build, no real inference or microphone. Approximately eight seconds per phase; screenshots and verification work are included. This is a comparison with the previous same-PC fixture, not GTX 1070 Ti or physical two-PC acceptance.

| Phase / peer | Samples | FPS | Mean ms | P95 ms | Max ms |
|---|---:|---:|---:|---:|---:|
| Balcony / Host | 473 | 59.21 | 16.890 | 16.914 | 65.231 |
| Balcony / Client | 477 | 59.60 | 16.778 | 16.957 | 36.438 |
| Warehouse / Host | 476 | 59.56 | 16.790 | 16.786 | 67.686 |
| Warehouse / Client | 478 | 59.79 | 16.726 | 16.819 | 36.782 |

Raw `*-metrics.json` files are alongside the finale evidence. Previous same-PC results were 59.19/59.66 FPS on the balcony and 59.62/59.79 FPS in the warehouse. No material regression is visible in these short capped samples; they do not establish uncapped capacity or eliminate longer-session stalls. Managed memory samples were approximately 10.6-10.9 MB.

### Manual acceptance still required

1. Transfer the entire new Release folder to each PC. Use the existing local STT service on each machine and existing designated Host backend/Ollama setup; configuration is unchanged.
2. Enter different Turkish names, Host/Create and Client/Join. Check colored text actions, hover/focus/pressed feedback and Cancel Ready on the actual background. Check mouse clicks and keyboard navigation on each physical PC.
3. In rally, election, balcony and warehouse, confirm A/B appearances remain assigned to the same network identities, the opponent is visible and one's own body does not intrude into the FPS camera. Review the fictional character design/age cues subjectively.
4. At both resolutions, use Tab, compact Ready/End Speech, history selectors, transcript/explanation X, phone purchase/close and final return. Confirm semantic colors/readability and existing gameplay behavior.
5. Verify real bidirectional voice/microphones and subjective sound/animation quality. Physical two-PC and GTX 1070 Ti acceptance remain intentionally deferred; no such manual hardware test is claimed here.

The avatar poses remain static as before; no walking, lip-sync or new skeletal animations were added. The warehouse's existing cosmetic whole-avatar reaction was verified. No gameplay scoring, AI prompts, timers, votes, financial privacy, STT, networking authority or campaign/election rules were changed. No commit or push.


### Final addendum delivery

- Development: `Builds/FinalUXAddendum/PoliticiansNeverLie.exe` (309 shipped files, 229,612,233 bytes).
- Release: `Builds/FinalUXAddendumRelease/PoliticiansNeverLie.exe` (189 shipped files, 161,993,579 bytes).
- `build-deliverables-final.log`: clean Development build 15.299 s; clean Release build 17.651 s; both succeeded after final corrections and the full focused editor regression chain passed. `BUILD_INFO.txt` identifies `FinalVisualUX.2` and the correct configuration.
- `build-artifacts.json` and `clean-binary-checks.txt`: copied files hash-verified; Assembly-CSharp inspected with Mono.Cecil; politician presentation included, no temporary smoke drivers/editor checks in either deliverable. Release omits the development diagnostics type. Embedded AI/review/election/phone/runoff/balcony/warehouse durations remain 120/30/30/15/30/60/30+6 seconds.
- `buttons-final/buttons-1920x1080.png` and `buttons-final/buttons-1366x768.png`: final corrected normal/hover/focus/pressed/selected/inactive gameplay styles and text-only pregame styles captured and visually inspected. Gallery uses actual cached styles with forced states; it does not claim physical mouse/keyboard acceptance. Both gallery assertions passed.
- `final-politicians-front.png` and `final-politicians-three-quarter.png`: final reloaded prefab renders, inspected after correcting the fringe boundary. The earlier multiplayer run used the same appearance/visibility code and mesh structure, before this small fringe correction and pregame luminance correction; these final cosmetic changes were covered by the final render/gallery/editor/build checks, without replaying the complete multiplayer fixture.
- `preservation-partial.json`: all 12,931 pre-existing build files unchanged; all 2,366 imported source files unchanged; project-local runtime/editor/art files match the isolated build project. Eight pre-existing ThirdParty archive/folder-metadata exclusions remain in the isolated clone; no used model/material source differs.
- `clean-startup-result.txt`: both copied clean Development and Release players stayed running through the seven-second headless/no-microphone startup smoke; no matched startup exceptions.
- `accepted-evidence.json`: no matched runtime exceptions in accepted multiplayer/gallery logs. Test drivers live only under `Tools/Verification/`; neither deliverable project Assets tree contains them.

Changed existing project files for this addendum: `FusionLauncher.UI.cs`, `FusionLauncher.Pregame.cs`, `FusionLauncher.Notebook.cs`, `RallyBuildInfo.cs`, `RallyPlayer.prefab`, and the superseded palette assertions in `RallyHeaderButtonPolishChecks.cs`. Added: `PoliticianAvatarPresentation.cs`, three `Politician*` editor asset/check/build helpers, the local Politicians art folder and focused verification scripts. The existing verification report is extended here; no unrelated working changes were reverted.
