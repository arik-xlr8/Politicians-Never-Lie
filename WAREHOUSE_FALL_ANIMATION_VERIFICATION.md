# Warehouse fall animation verification

Date: 2026-11-29. Build version: `WarehouseFall.1`. Scope: the existing fictional warehouse finale presentation only.

## Implementation

The previous `FinaleShotPresentation` applied a short sinusoidal rotation and restored the standing avatar. The current politician avatars use one mesh with baked idle/walk/wave samples, not a runtime skeletal Animator. The imported Low Poly People animations contain idle/walk/run/wave; no compatible death/fall clip was found. No assets or packages were imported.

`WarehouseFallPresentation` now supplies a controlled procedural fall using the existing Host `WarehouseActionTick`. It starts from the same existing idle mesh sample for each appearance on both peers, disables `PoliticianMotion` for the loser, and animates only the visible mesh. The Fusion player root, capsule, ownership, input authority and winner are untouched. There is no ragdoll, damage, health or combat system.

| Time from existing action epoch | Presentation |
|---|---|
| 1.00s | Existing single gunshot and muzzle flash; unchanged sound/event guard |
| 1.06s | Existing brief impact; begin recoil and controlled loss of balance |
| 1.30–2.12s | Backward fall with restrained hip flex and side roll |
| 2.12–2.45s | Small damped settling motion into a grounded pose |
| 2.45s onward | Fixed final pose, no idle/walk or recovery |
| 3–5s | Existing fade, unchanged; 0.55s clear settled pause before it starts |
| 6s | Existing synchronized MatchComplete and detailed WIN screen |

Each sampled vertex contributes to floor support, keeping the lowest point at/above Y=0.035m, just above the existing 0.03m floor marking. The final body footprint stays in the clear observer area and away from the back wall and machinery. Only the local losing player temporarily sees their own mesh and an elevated viewing angle, using the existing camera; no secondary camera is created. The winner's camera is unchanged. Existing authoritative action-phase movement blocking remains in force. The mesh, visibility, motion component and camera pose are restored/disposed during presentation cleanup.

The first valid epoch starts once. Time is monotonic and capped at the settled pose; older samples and different epochs cannot restart it. Late presentation catches up directly to the correct pose. The body stays down through the fade/terminal boundary until scene cleanup.

## Automated and live local evidence

- [Initial compilation/regression log](Logs/WarehouseFall/verification-build.log): Unity compilation and the existing Task1–9B deterministic chain passed, including election conservation/privacy, phone spending, winner rules, timers, authority, UI and audio/animation checks. No full AI campaign was replayed.
- `WarehouseFallChecks`: both actual politician meshes, 151 samples each; no floor penetration, horizontal grounded rest, unchanged network root, no duplicate/rewind, visibility/mesh/transform cleanup. Final checks additionally cover nonfinite inputs, the clear floor footprint, late-observer equality and inactive samples holding the settled pose.
- [Final Host-winner / Client-loser run](Logs/WarehouseFall/finale/integrated-manual-4815cfe302d04d77858c4b174b38eaef/): PASS both peers, politician B falls, 3–2 result retained.
- [Final Client-winner / Host-loser run](Logs/WarehouseFall/finale/integrated-client-e2636215e86a4a3dabcd64651948cc6c/): PASS both peers, politician A falls, 1–4 result retained.
- These were two visible Windows players using real Fusion sessions on one PC, with deterministic seeded finalized results and accelerated earlier clocks. The actual six-second finale elapsed. Both roles exercised authorized activation, wrong-owner/distant/stale requests, duplicate requests, existing TAB/input gates, single shot, correct loser, disabled idle, floor contact, held pose, WIN timing, unchanged protected state, terminal acknowledgement, return to menu and a fresh two-player lobby with one Runner and no old finale state.
- [Peer pose comparison](Logs/WarehouseFall/peer-pose-comparison.json): same loser, action epoch, one start, final position/rotation within 0.00001 on both peers. Lowest Y approximately 0.035m; highest Y 0.5110m for A / 0.5098m for B. No body standing, floor penetration or prop overlap observed in reviewed frames.
- Separate `*-audio-results.txt` files passed: one existing imported pistol playback on each peer, unchanged mixer categories and completion/menu cleanup. Four synthetic PCM voice frames each way were exercised; this is not a physical microphone or listening test.
- Both final runs preserved finalized votes, winner, Overall, donations, balances, NPC state and private-data boundaries; no AI request/STT capture during the finale. Existing balcony early completion, original spawn/movement paths and public terminal results after a peer leaves also passed.

## Visual review

Actual gameplay captures were inspected at Host 1920×1080 and Client 1366×768:

- A: [mid-fall, winner view](Logs/WarehouseFall/finale/integrated-client-e2636215e86a4a3dabcd64651948cc6c/client-fall-mid.png), [settled, loser view](Logs/WarehouseFall/finale/integrated-client-e2636215e86a4a3dabcd64651948cc6c/host-fallen-rest.png).
- B: [mid-fall, loser view](Logs/WarehouseFall/finale/integrated-manual-4815cfe302d04d77858c4b174b38eaef/client-fall-mid.png), [settled, loser view](Logs/WarehouseFall/finale/integrated-manual-4815cfe302d04d77858c4b174b38eaef/client-fallen-rest.png), [settled, winner view](Logs/WarehouseFall/finale/integrated-manual-4815cfe302d04d77858c4b174b38eaef/host-fallen-rest.png), [existing detailed WIN](Logs/WarehouseFall/finale/integrated-manual-4815cfe302d04d77858c4b174b38eaef/client-match-complete.png).

The first trial passed functional tests but its losing-player camera was partly obstructed by machinery. That angle was corrected to the open central corridor and both role assignments were rerun. The final captures show the complete fall/rest clearly. This is deliberately stylized procedural motion, not a new motion-captured skeletal animation. Existing UI, gun prop, short non-graphic impact and warehouse art remain unchanged.

## Measured performance

Two simultaneous visible players, Windows/D3D11, Ryzen 5 5600X + RTX 3070, 60 FPS target, VSync off. Final fixture runs only; no Unity build ran during these measurements. Samples cover the active fall (~1.3–2.9s), including screenshot requests. This is a bounded local check, not a GPU benchmark or measurement of the second physical PC.

| Falling character / peer | Resolution | Samples | FPS | Mean ms | p95 ms | Max ms |
|---|---|---:|---:|---:|---:|---:|
| B / Host winner | 1920×1080 | 95 | 59.89 | 16.698 | 16.985 | 17.043 |
| B / Client loser | 1366×768 | 96 | 59.88 | 16.701 | 16.990 | 17.338 |
| A / Host loser | 1920×1080 | 96 | 59.89 | 16.698 | 16.950 | 17.050 |
| A / Client winner | 1366×768 | 95 | 59.90 | 16.695 | 16.901 | 17.101 |

In the B run, preceding warehouse samples averaged 59.94 FPS / 16.684–16.685ms on both peers. No significant frame-time regression was observed at this capped workload. Raw `*-metrics.json` files accompany each run. Mesh work stops once the final pose is cached; only the transform/camera hold remains.

## Builds and preservation

| Configuration | New complete folder | Files | Bytes | Unity build time |
|---|---|---:|---:|---:|
| Development | [Builds/WarehouseFallDevelopment](Builds/WarehouseFallDevelopment/) | 311 | 242,509,995 | 25.12s |
| Release local test | [Builds/WarehouseFallRelease](Builds/WarehouseFallRelease/) | 191 | 174,877,433 | 18.99s |

Launch `PoliticiansNeverLie.exe` from the complete folder. Both contain version/configuration information and unchanged audio credits. Previous build folders were not overwritten.

- [Clean build log](Logs/WarehouseFall/clean-builds.log): complete deterministic regression chain including the extended floor/late-arrival tests passed; both builds succeeded; Unity exit0; no C# compiler warning/error or exception matches.
- [Removed temporary drivers](Logs/WarehouseFall/removed-drivers.json): the fall and audio fixture scripts/metas were removed from the isolated project before deliverable compilation. Test sources remain outside player Assets under `Tools/Verification`.
- [Final binary checks](Logs/WarehouseFall/clean-binary-checks.txt): no test/probe/editor-check types; the fall and existing presentation/audio systems are included. Release diagnostics are compiled out as before; Development diagnostics retained. AI120/review30/count30/phone15/runoff30/balcony60/warehouse30+6 constants unchanged.
- [Artifact manifest](Logs/WarehouseFall/build-artifacts.json): each copied build file hash checked, DoNotShip folders excluded. Release `Assembly-CSharp.dll` SHA256: `898569d203c1cfdf9c6dd7ad1ce722dbc953853f3acc7b15082ee966c711510b`.
- [Startup checks](Logs/WarehouseFall/startup-results.txt): both final deliverable EXEs passed seven-second hidden headless bootstrap with no error/warning/exception matches; no session or microphone requested.
- [Focused result summary](Logs/WarehouseFall/focused-results.json): final two runs / four peer results and all separate audio checks passed.
- [Preservation audit](Logs/WarehouseFall/preservation.json): 18,108 baseline files checked, including 14,931 prior-build files. None missing; no previous build file changed. The only changed existing project files are `FinaleShotPresentation.cs`, `RallyBuildInfo.cs` and the old hit-recovery assertion in `FinalVisualUXChecks.cs`. All gameplay controllers, input/lifecycle/networking, camera controller, player prefab, AI/STT, audio, votes/finances, UI, and third-party art retain their baseline bytes.

New files: `WarehouseFallPresentation.cs` (+ meta), `WarehouseFallChecks.cs` and `WarehouseFallBuild.cs` (+ metas), the three scoped test/build-artifact helpers under `Tools/Verification`, and this report. Runtime implementation changes are limited to the new fall presentation and its call from the existing shot presentation; build identification is `WarehouseFall.1`.

Known log noise: the final client-winner Host log has one `Curl error 42: Callback aborted` while the fixture cancels the controlled evaluator request, matching previous fixture behavior. It did not fail the runtime checks. Clean deliverable startup logs have no such match. No new asset/material/animation-reference or C# error was observed.

## Remaining manual checks and limitations

1. Use the complete matching clean Release folder on both PCs. Reach the warehouse normally, try each winner identity, activate E from several permitted approach angles, and verify one shot, impact, fall, stillness, pause and WIN on both monitors.
2. Check TAB/focus changes and the losing player's cinematic camera on the physical displays; confirm no prop obscures the body. The winner retains their existing view, so looking away can naturally hide the action.
3. Listen to the unchanged shot/impact timing and check real microphones/voice. Automated PCM and event counters do not establish physical audio quality.
4. Test a disconnect during the fall, then return/reconnect; existing authoritative cancellation logic is unchanged and deterministic regressions pass, but a new physical mid-fall disconnect test was not performed here.
5. Confirm target GTX 1070 Ti performance and visual smoothness during physical two-PC Final QA. No hardware-temperature, power-use or second-PC performance claim is made.

No unresolved focused automated failure. Network delay is handled through existing authoritative ticks; peers can render nearby ticks at different wall-clock instants, while the final pose and deadline agree. The procedural pose is tailored to the two current meshes and fixed warehouse floor; changing those assets/geometry requires rerunning the floor/footprint checks. Existing audio provenance limitations remain in `AUDIO_CREDITS.txt`; these are local test builds. No commits or pushes.
