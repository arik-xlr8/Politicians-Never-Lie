# Visual Phase 1 — rally asset integration

Status: completed with focused automated and rendered two-peer verification. Build identifier: **Visual1.1**. No commit or push.

## Delivered builds

Copy the entire directory, not just the executable.

| Configuration | Executable | Files / size |
| --- | --- | --- |
| Development | `Builds/VisualPhase1/PoliticiansNeverLie.exe` | 309 files / 222,670,893 bytes |
| Release | `Builds/VisualPhase1Release/PoliticiansNeverLie.exe` | 189 files / 155,059,073 bytes |

Unity 6000.3.9f1, Windows x64. Clean build times: Development 15.43 s; Release 19.30 s. Generated in the existing isolated Unity project, then copied with per-file SHA256 verification. The isolated project's `Assets/Game` files matched the main project after integration (unused ThirdParty directories excluded from that comparison). Unused Office assets contain no C# scripts.

`Logs/VisualPhase1/build-artifacts.json` records paths, sizes and assembly hashes. Binary inspection confirms no smoke probes or Editor check/build classes ship; development diagnostics exist only in Development. Both final executables passed an eight-second hidden, offline menu-startup smoke test with no logged exception/error. Rendering evidence below comes from the dedicated Development verification build, not that headless startup test.

## Assets inspected and used

Actual imported paths differ from the suggested short paths:

- `Assets/DavidJalbert/LowPolyPeople/`: six original prefab variants — normal man a, normal woman b, stout man c, stout woman a, strong man b, strong woman c. Their original palette textures and the normal/stout/strong **idle** and **wave** clips supply the crowd appearance and motion.
- `Assets/Game/Art/ThirdParty/Kenney/kenney_city-kit-commercial_2.1/Models/FBX format/`: building-a/c/g/e/f/k and detail-parasol-a, using the included colormap. Twelve buildings and two parasols dress the square perimeter.
- Inspected but deliberately unused: `Assets/nappin/OfficeEssentialsPack`, Kenney `kenney_factory-kit_3.0`, and Sketchfab `corded-phone-with-buttons`. Election-room and warehouse artwork remain untouched.

Existing imported license/source files remain in place. Third-party materials, models, animations and import settings were not edited. SHA256 verification preserved all **2,366** pre-existing imported files.

## Implementation and changed files

- `Assets/Game/Art/Prefabs/Rally/RallySquare.prefab`: project-owned rally dressing with paved square, stage surface, podium trim, sign/backdrop, PA speaker props, fences/barriers and streetlamp props. Decorative primitive meshes are combined into six material groups; the imported buildings retain their source references. No new gameplay colliders or lights were added.
- `Assets/Game/Scripts/Presentation/RallyVisualDressing.cs`: attaches that visual wrapper to the original arena. Disables only the old renderers; retains the original geometry's collision components, spawns and gameplay bounds. A missing wrapper reference leaves the prototype visible.
- `Assets/Game/Prefabs/PrototypeRallyArena.prefab`: adds the wrapper component/reference. Every existing transform, collider and script component remains byte-identical to the pre-integration prefab.
- `Assets/Game/Scripts/Networking/RallyCrowdRenderer.cs`: adds the imported visual path while retaining the primitive fallback. Existing 100 positions, public reaction inputs, look-at behavior and phase visibility rules are unchanged.
- `Assets/Game/Scripts/Presentation/RallyCrowdModels.cs`, `RallyImportedCrowd.cs`, `Assets/Game/Art/Materials/RallyImportedCrowd.shader`: shared instanced character rendering. Six variants, two animation states, 16 sampled poses per clip and three phase-offset cohorts. Vertex interpolation smooths the samples on the GPU. Idle/negative use idle motion; positive uses the package's wave. Negative body tilt/head-direction impression remains a simple whole-body visual reaction.
- `Assets/Game/Art/Prefabs/Characters/Resources/RallyCrowdModels.asset`: 192 baked mesh subassets, about 35.6 MB on disk. No per-NPC GameObjects, Animators, colliders or NetworkObjects. The presenter uses at most 36 instanced groups; homogeneous reaction tests used 18. Imported crowd characters do not cast shadows in this pass.
- `Assets/Game/Art/Materials/`: project-owned URP city/stage materials and six palette materials. Original Standard-shader source materials remain untouched.
- `Assets/Game/Prefabs/RallyPlayer.prefab`: replaces only the capsule visual with one imported idle-pose mesh and hides its old facing-marker object. Original camera, CharacterController, NetworkCharacterController, NetworkObject, ownership and two network behaviours are unchanged. The existing owner-renderer hiding still works. Player locomotion animation is intentionally deferred.
- `Assets/Game/Scripts/Networking/RallyBuildInfo.cs`: build label only, `Visual1.1`.
- `Assets/Game/Editor/RallyVisualPhase1Assets.cs` and `RallyVisualPhase1Build.cs`: repeatable asset preparation, structural validation and build entry points. Editor-only; not shipped.
- `Tools/Verification/RallyVisualSmokeProbe.cs`, `Run-VisualSmoke.ps1`, `Verify-VisualPhase1Artifacts.ps1`: retained verification source outside Unity's Assets tree. The temporary probe was removed from the isolated project before both deliverable builds.

## Verification evidence

Evidence directory: `Logs/VisualPhase1/`.

| Check | Actual result |
| --- | --- |
| Asset inspection/baking | PASS: six valid people, idle/wave samples, expected dimensions, valid materials/shaders; dressing has no Animator, collider or Fusion NetworkBehaviour. `asset-inspection.log`, `prepare-assets.log`. |
| Unity compile and clean builds | PASS: `build-verification.log`, `build-deliverables.log`; both clean build invocations ran the existing regression chain. |
| Existing Task 1–9B checks | PASS: city generation, movement/prefab wiring, transcript identity/order, AI validation/deadline, NPC influence, Overall/donations, private state, immutable snapshots, five-city flow, Ready gates, UI/name checks, election counting, spending, runoff, victory and warehouse rule checks. |
| Timings in final binaries | PASS: AI 120 s, review 30 s, election count 30 s, phone 15 s, runoff 30 s, balcony 60 s, warehouse 30/6 s. `clean-binary-checks.txt`. |
| Real Fusion Host + Client | PASS: same room; local-owner avatar hidden; two original player network behaviours; 100 spectators; imported models active; no runtime Animator. Client fixture checks host-private vote/adjusted-result dictionaries and phone ledger remain absent. |
| Visual reactions | PASS: controlled neutral, negative and positive public reactions rendered on both peers; positive waves and counter-speaker-facing response visible. No AI inference was used to manufacture test reactions. |
| Resolutions/UI | Captured and visually inspected 1920×1080 Host and 1366×768 Client screens. Models/materials, stage signage, city buildings and crowd render correctly; existing public ideology/Overall HUD remains readable. Existing Tab toggle into FPS was exercised; no UI source changed. |
| Preservation | PASS: original arena/player simulation components unchanged; only four previously tracked presentation/prefab files modified. All **10,939** previous build files are SHA256-identical. `preservation-checks.txt`. |
| Clean artifacts | PASS: no smoke drivers or Editor classes; no DoNotShip directories copied; final binaries start successfully. |

The first integrated build invocation stopped because an existing Phase I check needed the original loading-image path. Supplying `-phaseISourceImage <project>/load_screen.jfif` resolved the test setup issue; no loading asset or UI behavior was changed.

Multiplayer capture directory:

`Logs/VisualPhase1/network/integrated-a05505589fba499a94de77c573034230/`

- `host-reaction-0.png`, `host-reaction-2.png`: audience-side view of the stage and imported speaker at 1920×1080.
- `client-reaction-0.png`, `client-reaction-2.png`: stage-side view of idle/waving crowd and surrounding buildings at 1366×768.
- Both `*-result.txt` end with `PASS Visual scope complete`; `*-metrics.jsonl` contain the measured samples. Negative-reaction and final captures are also retained.
- Baseline evidence: `network/baseline-abe76f336abd42b6a384e1c682dbd254/`.

## Measured performance

One Windows PC, Ryzen 5 5600X, RTX 3070, two simultaneous visible game processes, D3D11, 60 FPS cap, VSync off. Approximately 15 sampled seconds per peer across three reaction states after setup. Development verification builds; no microphone, STT inference or Ollama workload. Screenshots occur during the session, so maxima include capture/test overhead.

| Scene / peer | Samples | Mean FPS | Mean frame ms | Per-window p95 ms | Max frame ms | Crowd presenter CPU ms/frame |
| --- | ---: | ---: | ---: | --- | ---: | ---: |
| Prototype / Host 1080p | 893 | 59.52 | 16.801 | 16.669–16.761 | 55.04 | 0.155 |
| Prototype / Client 768p | 897 | 59.80 | 16.722 | 16.670–16.783 | 31.45 | 0.156 |
| Integrated / Host 1080p | 891 | 59.42 | 16.829 | 16.721–16.805 | 61.10 | 0.062 |
| Integrated / Client 768p | 896 | 59.70 | 16.750 | 16.670–16.739 | 39.67 | 0.061 |

Managed-memory samples: integrated Host 7.96–8.84 MiB, Client 8.04–8.43 MiB; baseline ranges 7.96–8.22 and 7.90–8.46 MiB. These exclude native/GPU mesh/texture memory. Each integrated measurement window recorded 11 generation-0 collections; baseline windows recorded 10–12. These are whole-process/test measurements, not allocations attributed solely to the crowd.

The new visuals maintained the cap on this hardware. The crowd CPU timer covers preparation/submission, **not GPU rendering time**. Baseline and integrated sessions randomized different cities/speaker assignments: the Host was stage speaker in the baseline and counter-speaker in the integrated run. Therefore this is a practical smoke comparison, not a controlled GPU benchmark or proof of improvement on weaker PCs. No temperature/power claims are made.

## Intentionally unchanged and limitations

- No gameplay, networking authority, campaign flow, Ready rules, STT, AI prompts/model, scoring, phone spending, election-night or result logic changed. No UI redesign. Factory/office/phone art and finale environments were not integrated.
- The same initial city-square art is reused across cities; city-specific art is deferred. City identities/demographics remain supplied by the existing system.
- This is a first low-poly pass, not final art: repeated buildings, static player idle mesh, sampled crowd animations, simple stage props and no individual crowd shadows. Transitions between idle and wave are direct rather than animation crossfades. Existing NPC spacing/collision behavior is preserved; close-range crowd overlap remains possible.
- The GPU-baked poses trade approximately 35.6 MB of source asset storage plus native/GPU memory for avoiding 100 live skeletons/Animators. No new dependencies were introduced.
- No physical microphone test, real two-PC hardware test, full Ollama campaign, or new full election/finale multiplayer run was performed. Existing deterministic regressions passed; those are distinct from end-to-end hardware evidence.
- Runtime captures showed no missing/pink materials or logged exceptions. The Editor still reports the existing Fusion dependency-refresh scheduling warning during import; compilation and builds complete successfully.

## Manual two-PC checklist

1. Transfer the complete `Builds/VisualPhase1Release` folder to both PCs. Keep older builds separate. Continue the existing service setup: local STT on port 8765 on each PC; PoliticalAI/Ollama on the designated Host. No deployment/service settings changed here.
2. Enter distinct names, Host/Create and Client/Join the same room, Ready normally. Confirm the existing loading background disappears at city preparation.
3. Check both roles: stage player sees the crowd and city background; counter-speaker sees the stage. Confirm own body never obstructs FPS view and the other player's imported avatar remains visible.
4. Use WASD/mouse and Tab open/close at both resolutions. Check stage/audience bounds, rails and podium collision, End Speech, results/history and city Ready controls.
5. Speak through the normal local microphone pipeline. Check neutral/negative/positive crowd responses and nearby counter-speaker attention. Verify meaningful frame pacing with actual STT/Ollama load on the intended hardware.
6. At a city transition, confirm the environment persists correctly and the new city's public demographics update normally. Later election/balcony/warehouse phases should hide the rally crowd/dressing through their existing arena lifecycle.
7. Compare the existing hidden-by-default development FPS diagnostics on one PC versus two separate PCs. Record resolution, hardware and service load; inspect close-range animation, repetition and any stutter before final art approval.

Stop point: this rally visual integration only; no further gameplay or art phases started.
