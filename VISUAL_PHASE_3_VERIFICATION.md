# Visual Phase 3 — Victory balcony and warehouse art

Version `Visual3.1`, Windows x64 / Unity 6000.3.9f1. Visual integration only. Physical two-PC acceptance remains deferred to final QA; no commits or pushes.

## Scope and inspected sources

Read `VISUAL_PHASE_2_VERIFICATION.md`, `TASK9A_VERIFICATION.md`, `TASK9B_VERIFICATION.md`, the complete November 27 specification and the current root-level `Politicians_Never_Lie_Guncel_Gameplay_Spec_2026-11-29.md`. Later approved gameplay rules remain authoritative. The historical Task 9A pending boundary continues through the existing Task 9B finale; it was not reimplemented here.

Actual imported paths and usage:

| Source | Used assets |
| --- | --- |
| `Assets/Game/Art/ThirdParty/Kenney/kenney_city-kit-commercial_2.1/Models/FBX format/` | `building-a.fbx`, `building-c.fbx`, `building-g.fbx`, `building-k.fbx`: eight civic/plaza background buildings |
| `Assets/Game/Art/ThirdParty/Kenney/kenney_factory-kit_3.0/Models/FBX format/` | `structure-yellow-tall.fbx`, `structure-window.fbx`, `pipe-large-long.fbx`, `box-large.fbx`, `machine-fortified.fbx`, `machine-connection-pipe.fbx`, `conveyor.fbx`, `robot-arm-a.fbx`, `door-wide-closed.fbx` |
| `Assets/DavidJalbert/LowPolyPeople/` | Existing normal man a / normal woman b / stout man c / stout woman a / strong man b / strong woman c visuals; existing normal/stout/strong wave animations |
| `Assets/Game/Art/Prefabs/Characters/Resources/RallyCrowdModels.asset` | Reuse the verified six-character baked pose/material data. No rebake or imported animation edits. |

The Factory sample/preview images were inspected, followed by Unity inspection of actual mesh bounds, vertices, materials and textures. Evidence: `Logs/VisualPhase3/asset-inspection.log`. Other inspected assets such as `floor-large` and `structure-wall` were not needed in the final wrappers. The imported atlas textures are referenced by local URP material copies; no third-party source assets were modified.

## Integration

Project-local assets:

- `Assets/Game/Art/Prefabs/Finale/Resources/VictoryBalconyArt.prefab`
- `Assets/Game/Art/Prefabs/Finale/Resources/WarehouseArt.prefab`
- Static combined geometry beside those wrappers in `Assets/Game/Art/Prefabs/Finale/`.
- Nine shared local materials in `Assets/Game/Art/Materials/Finale/`.

The balcony has a raised civic platform, thin rails/posts, lectern, campaign banners, plaza paving, stage lamp props and a City Kit backdrop. All 100 spectators use the existing imported wave poses, facing the balcony. They are cosmetic and always celebrate during the existing balcony window, regardless of content, silence or microphone failure. Existing synthesized applause is unchanged.

The warehouse has a closed industrial shell, overhead girders and emissive strip-light props, pipes, columns, crates, machinery, conveyor and static robot arm. A clear central aisle, painted approach marks and striped pedestal identify the existing toy-prop interaction. The observer stays at the existing mark with a clear view of the winner. The original toy prop, BANG flag, text cues, recoil, sound and synchronized fade remain intact. No combat, damage or graphic injury was added.

Both wrappers are local presentation only: **zero new colliders, cameras, Animators or network objects**. Existing floor/wall/rail/lectern/desk/crate colliders, spawn positions, constrained movement regions and 2.2 m warehouse interaction reach are preserved. New decorative machines/rails do not create additional gameplay barriers. If a wrapper resource is missing, the previous primitive presentation is retained.

Static geometry is combined by material: **seven balcony mesh batches plus one sign**, and **six warehouse mesh batches**. The crowd uses **18 instanced wave submissions**, with no crowd shadows or live skeletons. The only shared renderer change adds optional world bounds; its original rally default bounds remain byte-for-byte equivalent. Correct balcony bounds prevent the relocated instances from being culled as if they were still at the rally.

There is one new shadowless balcony fill light. Warehouse illumination reuses the existing light; its new ceiling fixtures are emissive meshes, not extra realtime lights. There are no particle systems, secondary cameras, RenderTextures or postprocessing dependencies.

A rendered check found the new balcony TextMesh sign visible through a distant warehouse wall. The final presenter now disables its whole local balcony-art object when celebration ends, preventing that text leak and retiring its light/draws. The parent gameplay/audio object and phase logic are unchanged.

## Changed source

- `RallyBalcony.cs`: attach optional art, hide primitive renderers, forward the existing synchronized celebration clock; keep original audio/collision/fallback behavior.
- `RallyWarehouse.cs`: attach optional static art and hide only replaced static renderers. Preserve action props, signs, colliders and the complete `Present` action method.
- `RallyImportedCrowd.cs`: optional culling bounds; default rally behavior unchanged.
- `RallyBuildInfo.cs`: `Visual3.1` identification.
- New `Assets/Game/Scripts/Presentation/FinaleBalconyPresentation.cs`: cosmetic wave rendering and art lifecycle only; no MatchController, transcript, vote, Overall, credits or microphone dependency.
- New Editor files `RallyVisualPhase3Build.cs`, `RallyVisualPhase3Assets.cs`, `RallyVisualPhase3Checks.cs`: asset inspection/generation, structural checks and separate build entry points.
- New verification sources under `Tools/Verification/`: `FinaleVisualSmokeProbe.cs`, `Run-FinaleVisualSmoke.ps1`, `Verify-VisualPhase3Artifacts.ps1`. These are not production runtime drivers.

All other pre-existing project-local files retain their baseline SHA256, including UI, player/controller/network authority, AI/STT/voice, result logic, Visual Phase 1 assets and Visual Phase 2 TV/phones. All 11,935 previous build files and 2,366 imported source files retain their original hashes. Evidence: `Logs/VisualPhase3/preservation-checks.txt`.

## Focused verification

The removable fixture uses real Fusion Host/Client processes, existing avatars/RPCs and deterministic finalized five-city records. It bypasses the expensive preceding campaign only inside the test driver. Microphones are disabled. Generated PCM frames exercise the existing reliable voice transport; they do not prove physical audibility. The normal deliverable retains ordinary lobby/service readiness and has no jump-to-finale control.

Checks include:

- Existing Task 1–9B and Visual Phase 1/2 regression chains, including 120-second invalidation, 30-second review, Ready gates, NPC/Overall/donation rules, hidden votes, phone spending, runoff, winner selection and terminal lifecycle.
- Valid URP materials and baked meshes, 100 valid imported spectators, bounding volume coverage, limited static batches and absence of new collision/network/camera/Animator components.
- Original balcony spawns/roles and stable avatar IDs/input authority on both peers; existing 60-second tick duration, invalid/stale End requests, winner early ending and accelerated expiry.
- Continuous imported cheering and applause with no microphone speech, STT or AI evaluation.
- Physics capsule checks along original spawn/walk/interaction paths; winner movement permissions and observer look/fixed position; existing Tab methods and E suppression while UI owns input.
- Wrong-owner, distant, stale and duplicate warehouse activation; authorized interaction and bounded automatic fallback; identical action epoch and exact six-second Host action deadline.
- Four synthetic warehouse voice frames delivered in each direction; no STT capture or AI requests; original finalized results, locked snapshots, Overall, balances and public audience-state fingerprints unchanged.
- MatchComplete on both peers, unchanged public terminal results, terminal audio cleanup, return to menu and a new two-player lobby with one Runner and no stale finale/identity state.
- Preterminal disconnect cancellation and cleanup.

All listed sessions passed. Evidence directories under `Logs/VisualPhase3/network/`:

| Case | Directory | Outcome |
| --- | --- | --- |
| Original-art baseline, Host 3–2 | `baseline-manual-188e51bb1ec14de28ef530ca4719503b` | Baseline measurement, early End, authorized interaction, completion and fresh lobby |
| Integrated Host winner 3–2 | `integrated-manual-b85e8a1ff87447b1b4d310c2b0e5953d` | Early End, invalid requests rejected, single action, Host returns first, Client retains public results, fresh lobby |
| Integrated Client winner 4–1 | `integrated-client-74535574f73c4495babfddbe43da4b4b` | Opposite roles and reciprocal balcony views, Client-authorized action, Client returns first, fresh lobby |
| Final source, Host 5–0 / expiry | `integrated-auto-f6da761376094acdb7d1fde0962521c6` | 60-second balcony and 30-second interaction durations initialized correctly, accelerated expiry, automatic six-second finale, completion and fresh lobby |
| Final source, disconnect during action | `integrated-disconnect-591d095b7b824962b2a47fe161aad5f0` | Client clean shutdown; Host cancels and retains immutable campaign records |

Each folder contains `host-result.txt`, `client-result.txt`, peer runtime logs and captures. Completed sessions include exact public winner/result JSON agreement and action-epoch files. At 64 Hz, completed actions last exactly **384 Host ticks / six seconds**. Client completion is observed three or four ticks after the Host in these runs, reflecting normal replication delay rather than a separate local timer.

The first two integrated completion runs precede only the cosmetic post-balcony deactivation fix; their authority, controls, geometry, timer, audio and lifecycle source is otherwise identical. The final expiry/disconnect runs assert that balcony art is inactive in the warehouse and verify the delivered source. No gameplay-source changes followed those passes. The mode name `manual` denotes automated winner-triggered activation, not a human hardware test.

## Measured performance

One Windows PC: Ryzen 5 5600X / RTX 3070, two simultaneous visible D3D11 game processes, Host 1920×1080 and Client 1366×768, **60 FPS cap, VSync off**, Development fixture. Eight sampled seconds per scene/peer after setup; no concurrent Unity build, live STT, microphone or Ollama inference during these samples. Existing Editor/background environment was retained. The same reflection/JSON assertion and screenshot instrumentation is used in baseline and integrated runs.

| Scene / peer | Version | Samples | Mean FPS | Mean ms | p95 ms | Max ms |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Balcony / Host | Original art | 473 | 59.22 | 16.887 | 16.996 | 61.713 |
| Balcony / Host | Final integrated art | 474 | 59.25 | 16.878 | 16.881 | 68.983 |
| Balcony / Client | Original art | 477 | 59.65 | 16.764 | 17.000 | 32.407 |
| Balcony / Client | Final integrated art | 477 | 59.62 | 16.772 | 16.887 | 39.223 |
| Warehouse / Host | Original art | 476 | 59.50 | 16.808 | 16.763 | 76.475 |
| Warehouse / Host | Final integrated art | 477 | 59.58 | 16.783 | 16.671 | 66.566 |
| Warehouse / Client | Original art | 478 | 59.71 | 16.746 | 16.874 | 44.388 |
| Warehouse / Client | Final integrated art | 479 | 59.81 | 16.721 | 16.788 | 35.224 |

Raw data: `*-balcony-metrics.json` and `*-warehouse-metrics.json` in the baseline and final `integrated-auto` folders. The final Host scene measurements sampled approximately 10.38–10.42 MB managed memory; Client 10.25–10.33 MB. These exclude native/GPU allocations and include fixture overhead. The baseline uses a 3–2 tally and final expiry test a 5–0 tally, with the same Host-winner positions, geometry views and sampling windows. No claim of a controlled GPU benchmark or measured speedup is made.

No material frame-rate regression was observed near the cap. Maxima include captures/test work; uncapped GPU headroom, real service/voice load, lower-end hardware, temperature and power were not measured. The earlier integrated manual run independently measured approximately 59.16/59.53 FPS on the balcony and 59.56/59.75 FPS in the warehouse.

## Clean builds

Both new Windows x64 builds passed compilation and the full focused regression chain in `Logs/VisualPhase3/build-deliverables.log`:

| Configuration | Executable | Files | Bytes | Unity build time |
| --- | --- | ---: | ---: | ---: |
| Development | `Builds/VisualPhase3/PoliticiansNeverLie.exe` | 309 | 235,739,754 | 15.196 s |
| Release | `Builds/VisualPhase3Release/PoliticiansNeverLie.exe` | 189 | 168,125,089 | 19.288 s |

Transfer each entire folder, not only its EXE. Both `BUILD_INFO.txt` files identify `Visual3.1`, configuration, Unity version and build UTC time. Earlier folders were not overwritten. DoNotShip directories are excluded, and every delivered file was hash-compared with its isolated build output.

- `Logs/VisualPhase3/clean-binary-checks.txt`: no smoke probe or Editor check types in either Assembly-CSharp; new art presenter and original gameplay/presentation types present. Embedded durations remain AI 120 / review 30 / counting 30 / phone 15 / runoff 30 / balcony 60 / warehouse 30 and 6 seconds. Development diagnostics remain absent from Release.
- `Logs/VisualPhase3/build-artifacts.json`: file counts/sizes/paths and hashes. Assembly-CSharp SHA256: Development `50285db36d0e20cee7cec248b9255d89512deb58fae3af726d38676d27f84105`; Release `b1dbc9a0218ae83e18eae1f87ea79de5edfb04608d763e260883b43503136745`.
- `Logs/VisualPhase3/clean-startup-result.txt` and `startup-*.log`: both final executables passed an eight-second hidden headless startup; no runtime exception/reference errors. These test processes were then stopped. This is not rendering or physical hardware evidence; rendered multiplayer evidence uses the removable-fixture Development player.
- `Logs/VisualPhase3/network-evidence.json`: all five baseline/integrated sessions end with passing peer assertions and matching action epochs. `runtime-log-check.json` has zero exception/reference/material matches.
- Neither root nor isolated `Assets/Game` contains a temporary smoke driver. Final project-local source/assets match the isolated project used to build the deliverables.

Existing Editor warnings remain: Fusion defers dependency refresh until asset postprocessing, and missing Unity Cloud authentication prevents optional native-symbol upload. They did not prevent compilation/builds. Expected transport shutdown messages may occur when a peer intentionally leaves. No unresolved automated failure or missing model/material/animation reference was found in this scope.

## Visual evidence and manual limits

Captured 1920×1080 Host and 1366×768 Client: balcony UI/FPS/crowd, reciprocal winner/observer views, warehouse UI/FPS, theatrical BANG, fade, complete results and main menu. Imported models and materials are visible without missing/pink references. Existing modern HUD, public city/Overall panels, names, timers and Tab hierarchy remain unchanged.

`*-fps.png` and `*-ui.png` captures retain normal production UI. `*-art.png` and `*-peer-view.png` briefly suppress the launcher UI in the removable driver to inspect geometry. Peer-view captures also use controlled Host camera orientation after the performance sampling window. These are rendered automated views, not manual mouse input or proof that the normal HUD is removed.

Remaining art limits: simple repeated buildings, deliberately static machine/robot props, sampled looping crowd waves and existing static avatar pose. New decorative objects have no additional collision; essential paths retain original collision, but peripheral machinery can be walked through. Low balcony rails and the lectern partially occlude the nearest audience rows as expected from the original positions; players can look/move within the unchanged balcony bounds. The existing toy prop/synthesized sounds/fade remain prototype theatre. No final art overhaul is claimed.

Physical two-PC/GTX 1070 Ti acceptance, microphone audibility, subjective lighting/readability and real keyboard/mouse input remain deferred. No full Ollama campaign, scoring calibration or service packaging was performed.

## Deferred final-QA checklist

1. Transfer the complete `Builds/VisualPhase3Release` folder to both PCs; keep earlier builds separately. The Client needs neither Unity nor Ollama. Keep the existing local STT service on each PC and PoliticalAI/Ollama only on the designated Host, using the existing private/local setup.
2. Reach victory through the normal campaign/election. Test both Host-winner and Client-winner roles. Confirm names, five results and city-win tally, original owned avatars and correct balcony positions.
3. At both resolutions, inspect the plaza/crowd/rails/lighting while moving and looking within existing bounds. Confirm the observer can see the winner, own avatar does not obstruct FPS, Tab opens/closes UI and the winner's End Speech remains reachable.
4. Check normal microphone speech, silence and microphone error: applause/waves must continue and no AI/STT/Overall/donation/vote effect may occur. Test early ending and an actual natural 60-second ending; accelerated tests do not replace this hardware check.
5. In the warehouse, check the clear approach aisle, existing movement limits, observer mark, lighting and prop prompt. E must work only for the nearby winner in FPS mode, never for the observer or while UI owns input. Repeat E during the scripted action; both PCs should see one non-graphic BANG/fade.
6. Test the actual 30-second no-interaction fallback and six-second conclusion. Verify duplex warehouse voice with headphones, both PCs reaching MatchComplete, both return orders, retained names and clean new-session creation.
7. Disconnect before completion and confirm cancellation; disconnect after completion and confirm preserved finished results. Check no balcony signage/light remains in the warehouse and no old scene/audio objects remain at the menu.
8. Record hardware, resolution and frame pacing using the existing hidden Development diagnostics, with normal service/voice workload. Compare each PC separately; this local capped test does not establish lower-end hardware performance or thermal/power behavior.

Stop point: Visual Phase 3 only. No gameplay redesign or unrelated work.
