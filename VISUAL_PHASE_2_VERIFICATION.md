# Visual Phase 2 — Election headquarters, public TV and imported telephones

Version: `Visual2.1`. Scope: presentation only, plus the explicitly approved election-card visibility adjustment: hide the large card in FPS mode and restore it with Tab. Physical two-PC acceptance is deferred to final QA as requested.

## Assets and implementation

Inspected the actual imported folders and `VISUAL_PHASE_1_VERIFICATION.md` before integration. The supplied Office pack is named **OfficeEssentialsPack**, and the actual phone folder is lowercase **corded-phone-with-buttons**.

| Imported source | Used assets |
| --- | --- |
| `Assets/nappin/OfficeEssentialsPack/Prefabs/` | `(Prb)ConferenceTable.prefab` ×2, `(Prb)OfficeChair.prefab` ×6, `(Prb)Desk1.prefab` ×2, `(Prb)Plant1.prefab` ×2, `(Prb)Shelves1.prefab` ×2, `(Prb)CeilingLight1.prefab` ×2, `(Prb)Window.prefab` ×2, `(Prb)DocumentHolder.prefab` ×2 |
| `Assets/Game/Art/ThirdParty/Sketchfab/corded-phone-with-buttons/source/Phone Buttons Seperated.fbx` | Two telephones, each using the imported Phone Base, Phone Keypad and separate Phone Handset meshes |
| Existing Visual Phase 1 player assets | Existing visible remote player avatars, unchanged |

The project-local wrapper is `Assets/Game/Art/Prefabs/ElectionRoom/Resources/ElectionHeadquarters.prefab`. Local URP material copies are in `Assets/Game/Art/Materials/ElectionRoom/`. Walls, floor joints, ceiling, TV frame and phone nameplates use simple geometry. Office furnishings are fitted around the existing room and phone collision footprints. No imported source asset was edited.

The room uses shared materials, one additional shadowless point light and decorative ceiling-light meshes. It adds no network objects, colliders, cameras, RenderTextures or Animators. Existing movement bounds, phone reach, player spawns, desk/wall/phone colliders and receiver collision movement remain unchanged. Chairs and decorations are deliberately non-colliding. The original primitive presentation remains a fallback if the wrapper resource is absent.

`ElectionTelevisionState` reads only already-public match presentation fields: current city/population, reported count, revealed election results, candidate names and city-win tallies. Future results are rejected by city index as well as the existing reveal flag. It never reads the host's snapshot dictionaries, private phone ledger, balances, purchases or adjusted pending results. No vote calculation or mutation occurs here. Percentages during counting are shares of counted votes; zero counted votes display `--`. Authorized final results replace the pre-spending count only after the existing reveal boundary.

`ElectionRoomPresentation` updates a non-interactive World Space Canvas at most 10 times per second, with no secondary camera and no graphic raycaster. It updates text only when changed. Phone handset movement mirrors the existing public phone-in-use state, including bluffing. It is a simple lift/tilt of the imported separate receiver, not a new interaction or character animation system.

The only UI change is the user-approved condition in `FusionLauncher.UI.cs`: the large election card is hidden while `gameplayCaptured` is true and returns through the existing Tab toggle. Public city/Overall HUD, phone menu, secondary panels, input logic and other phase cards are preserved.

## Changed files

- `Assets/Game/Scripts/Networking/RallyElectionRoom.cs`: attach the optional local room wrapper, hide old renderers while retaining colliders, forward existing public presentation updates.
- `Assets/Game/Scripts/Networking/FusionLauncher.UI.cs`: one approved visibility condition; all other bytes match the prior version.
- `Assets/Game/Scripts/Networking/RallyBuildInfo.cs`: `Visual2.1` identification.
- `Assets/Game/Scripts/Presentation/ElectionTelevisionState.cs` and `ElectionRoomPresentation.cs`: public-only TV and phone visuals.
- `Assets/Game/Editor/RallyVisualPhase2Build.cs`, `RallyVisualPhase2Assets.cs`, `RallyVisualPhase2Checks.cs`: inspection, repeatable wrapper generation, focused checks and separate build entry points.
- Generated wrapper/materials and Unity `.meta` files in the project-local art folders above.
- `Tools/Verification/ElectionRoomVisualSmokeProbe.cs`, `Run-ElectionRoomVisualSmoke.ps1`, `Verify-VisualPhase2Artifacts.ps1`: verification sources outside Unity's Assets tree. The temporary copied probe was removed before deliverable builds.

## Automated and rendered evidence

Final two-process Fusion session:

`Logs/VisualPhase2/network/complete-07366a4863e8489a9dd98f50dfb5bda8/`

Both peers finish with PASS results. This is a real Host/Client Fusion connection on one PC, with deterministic campaign fixtures and controlled clocks, not a replay of a physical microphone/Ollama campaign.

| Check | Actual result |
| --- | --- |
| Public TV formatting | PASS: 303 partial-count cases across three populations, count conservation, zero-count handling, revealed finals and unresolved ties. Poisoned unrevealed/future records cannot appear on the TV. |
| Room structure | PASS: no new colliders, network behaviours/objects, cameras or animation controllers; one shadowless local light; valid materials/fonts and separate imported handsets. |
| Host/Client presentation | PASS: both see the imported room, candidate names and public count. Final TV DTOs agree exactly between peers. Four future city results remain hidden. |
| Real phone path | PASS: existing E handler/RPC path, both players using phones without purchasing, public lifted handsets, owner-only menus/budgets, reopen/close through existing controls. |
| Spending and privacy | PASS: all five Host choices and affordable Client choices, exact costs, duplicate/invalid IDs, insufficient funds and stale requests; no premature adjusted results on TV. The real 15-second phone window is retained. |
| Ownership/movement | PASS: far/unauthorized requests rejected by the existing logic; movement remains blocked during phone use. Physics capsule samples from both spawns towards their reachable phones encounter no furniture obstruction. |
| State preservation | PASS: original locked campaign snapshots and prior Overall/history fingerprints unchanged; phone spending changes only the existing authorized private/adjusted state. TV switches to the existing authorized final result and city tally. |
| Disconnect and lifecycle | PASS: Client departure cancels the Host match through the existing rule, clears phone/timer state, and destroys the Client room/presenter during session cleanup. |
| FPS/Tab | PASS on both peers: FPS capture hides the large election card; Tab releases cursor and restores it; another Tab returns to FPS. No new TV input handler exists. |
| Rendering | Visually inspected 1920×1080 Host and 1366×768 Client captures: no pink/missing materials, room/phone/player meshes visible, modern UI retained, Turkish names render correctly. Runtime logs contain no exceptions or missing-reference/material warnings. |
| Existing rules | Existing Task 1–9B regression chain and Visual Phase 1 asset checks pass, including campaign/Ready, transcripts, 120-second invalidation, Overall, donations, privacy, counting, spending, runoff, victory and warehouse. These are focused model/structure tests, not a new full end-to-end campaign. |
| Preservation | SHA256 comparison: all 11,437 previous build files and all 2,366 baseline third-party source files unchanged. `Logs/VisualPhase2/preservation-checks.txt`. |

Key captures in the final session:

- `host-counting-fps-hud.png`, `client-counting-fps-hud.png`: actual FPS HUD with the large card hidden and the TV visible.
- `host-counting-tab-ui.png`, `client-counting-tab-ui.png`: existing large card restored through Tab.
- `*-bluff-menu.png`, `*-purchased-menu.png`: unchanged private spending menu states.
- `*-phones-in-use.png`: imported receivers lifted and remote avatar visible.
- `*-authorized-final-room.png`: authorized final city count and city-win scoreboard, future cities still hidden.

The `counting-room`, `phones-in-use` and `authorized-final-room` captures briefly suppress the launcher UI in the **test driver only**, to inspect 3D geometry. They are not evidence that normal HUD elements disappear in production. The `counting-fps-hud` and `counting-tab-ui` images retain the actual production HUD behavior.

During iteration, an oversized phone label blocked the TV; it was moved beside the phone. The existing large election card also obscured the TV; the user explicitly authorized FPS-only hiding. A file-write encoding defect was detected in screenshots, repaired, and the final fixture rerun. None of those earlier captures are the final acceptance evidence.

## Measured performance

Test conditions: one Windows PC, AMD Ryzen 5 5600X, NVIDIA RTX 3070, two simultaneous visible D3D11 game processes, Development verification build, 60 FPS cap, VSync off. Approximately 12 seconds sampled per peer during counting and phone phases, after setup. No concurrent Unity build, Ollama inference, STT or microphone workload during measurement.

| Peer | Resolution | Frame samples | Mean FPS | Mean ms | p95 ms | Maximum ms |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Host | 1920×1080 | 709 | 59.06 | 16.933 | 16.933 | 61.184 |
| Client | 1366×768 | 716 | 59.61 | 16.777 | 16.901 | 33.829 |

Raw measurements: `host-metrics.json`, `client-metrics.json` in the final session. Managed-memory samples were 10,846,208 / 9,887,744 bytes. Generation-0 collections over the fixture's measurement lifetime were 87 / 52. The driver performs repeated reflection, JSON serialization, fingerprint checks and screenshots; these figures include that substantial test overhead and are **not** allocation measurements of the production TV. Native/GPU memory and GPU timings were not measured. The observed cap is a focused stability check, not an uncapped benchmark or proof of GTX 1070 Ti performance. No temperature/power inference is made.

## Builds

Clean Windows x64 outputs, Unity 6000.3.9f1:

| Configuration | Executable | Delivered files / bytes | Unity build time |
| --- | --- | --- | --- |
| Development | `Builds/VisualPhase2/PoliticiansNeverLie.exe` | 309 / 233,789,198 | 14.871 s |
| Release | `Builds/VisualPhase2Release/PoliticiansNeverLie.exe` | 189 / 166,175,873 | 19.369 s |

Both have `BUILD_INFO.txt` identifying `Visual2.1`, their configuration, Unity version and UTC build time. Previous build directories were not overwritten. DoNotShip folders were excluded from the deliverables; all copied files were hash-verified against the isolated build outputs.

Evidence:

- `Logs/VisualPhase2/build-deliverables.log`: both builds succeeded and the existing Task 1–9B/visual regression chain passed for each. Phase C focused checks report 8 passed / 0 failed.
- `Logs/VisualPhase2/clean-binary-checks.txt`: Cecil inspection confirms both assemblies contain the new presentation types and existing gameplay types, no smoke probes or Editor check classes, AI 120 s, review 30 s, counting 30 s, phone 15 s, runoff 30 s, balcony 60 s and warehouse 30/6 s. Development diagnostics exist only in the Development binary.
- `Logs/VisualPhase2/build-artifacts.json`: file counts, sizes, absolute locations and assembly hashes. Development Assembly-CSharp SHA256: `e2577893afd65b0e048003be7191c55c0e98aaf8e7c3599c91258c3bccf8e32f`; Release: `a5fd78ba6c1bab25fe618e73ee4b9b5cb141eb25a621fe4a047300945b78da4e`.
- `Logs/VisualPhase2/startup-VisualPhase2.log` and `startup-VisualPhase2Release.log`: both clean executables remained running through an 8-second hidden, headless startup check with no runtime exceptions. The test processes were then stopped. This is startup evidence, not rendering evidence.
- Final project-local `Assets/Game` sources/assets match the isolated build project byte-for-byte, excluding untouched third-party folders; neither Assets tree contains the temporary smoke driver.

Editor-only pre-existing warnings remain: Fusion postpones dependency refresh until asset postprocessing, and Unity Cloud token availability prevents native symbol upload. Local compilation and both builds succeed. No missing material, animation or script references appeared in the focused runtime logs. Cloud symbol upload and editor authentication are not required for these local player builds.

## Remaining limitations and deferred manual two-PC checklist

- Physical two-PC acceptance, GTX 1070 Ti performance, microphone/voice hardware and service-loaded performance were intentionally not tested. No full Ollama campaign was replayed. AI/STT/voice implementations and configuration were not changed.
- This is functional first-pass art: a simple large meeting room, repeated office furniture, existing static avatar pose and a floating receiver lift without hand IK or cable animation. No new sitting mechanic or final cinematic art.
- At 1366×768, the TV's small five-city rows/scoreboard are secondary text at a distance; moving closer or opening the existing Tab results card remains useful. The Host's small desk nameplate is partly behind the preserved left HUD from the default view; the phone, candidate identity in the HUD/TV, and existing E interaction remain available. Final monitor/readability judgement is deferred to manual QA.
- Furniture/decor has no new collision. Existing primitive desk/wall collision footprints remain authoritative; visual chairs/shelves can be passed through away from essential interactions. This deliberately avoids changing movement gameplay.
- Current local test final results agree exactly; intermediate captured counts can differ slightly between screenshots taken at different ticks. Each TV follows its peer's existing replicated public state and presentation refresh interval, not a separate counting system.

When final physical QA is scheduled:

1. Transfer the **entire** `Builds/VisualPhase2Release` folder to each PC, preserving previous folders. No Unity installation is required for the player. Keep existing local STT on port 8765 on each PC and PoliticalAI/Ollama on the designated Host; do not expose services publicly.
2. Join the same room with distinct names and use the existing campaign/Ready flow. At election night, verify both player avatars, conference furnishings, lighting, phones and TV are present.
3. At both resolutions, use WASD/mouse and Tab. Confirm the TV is visible in FPS mode, the large card returns in interactive mode, and names/current city/count/timer are legible. Check long names and closer/farther TV viewing positions.
4. Compare the TV's current revealed totals and count progress on both PCs. Future cities must remain NOT REVEALED; no opponent balance or purchases should appear on the TV or other player's screen.
5. During the existing 15-second phone phase, approach each assigned phone, press E, bluff without buying, close/reopen and make affordable choices. Confirm visible receiver usage on the other PC and private purchase details only locally.
6. Confirm authorized final city results, tally, any existing runoff and subsequent cities still follow the established flow. Watch for furniture obstruction, cursor capture problems or unexpected material errors.
7. Use the hidden-by-default Development diagnostics on the target machines with their normal STT/AI/voice load; record hardware/resolution/FPS/frame spikes. Test disconnect and return-to-menu cleanup. These checks remain deferred, not claimed as passed here.

No gameplay rule, networking authority, scoring rubric/model, election result computation, voice pipeline, rally art or finale system was changed. No commits, pushes or unrelated features.
