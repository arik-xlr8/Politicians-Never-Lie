# Final Performance Verification

Status: local profiling and focused verification complete. No production performance optimization was justified by these measurements. The implementation and visual quality are retained; the only production runtime-source change is build identification `FinalPerformance.1`.

## Scope and method

Measured on Ryzen 5 5600X / RTX 3070, Windows, Unity 6000.3.9f1, D3D11. The GTX 1070 Ti / i3-13100F computer was NOT tested. Each run used one visible rendered process plus one local headless Fusion peer. This is a real two-peer session on one PC, not physical two-PC acceptance. Other existing desktop/editor processes remained open. No CPU utilization, power or temperature is inferred.

The isolated fixture disables VSync and sets the rendered process FPS cap to -1. The headless peer is capped at 60. Engine FPS is throughput, not monitor refresh rate. Deliverables retain their existing production frame-rate policy. No profiling driver ships.

Fixed fixture seeds, matched scene settings and cameras, 12-second stages: first 2 seconds excluded, next 8 seconds sampled. The real six-second warehouse action uses approximately 0.1–5.8 seconds. Initial/transition maxima are recorded separately in CSV; screenshot capture, serialization and diagnostic forced collections happen after measurement windows. These short windows are not a long-session soak or a guarantee against all cold-load hitches.

Campaign/city history/results are deterministic synthetic fixtures, advanced with controlled timers; all 100 logical rally NPCs remain present. This avoids replaying a full AI campaign. Rally roles, crowd reaction changes, local history/popups, public TV, confidential phone UI, balcony, fall and menu cleanup execute existing presentation code. No real microphone capture or Whisper inference ran. A separate real Ollama load is described below.

Release profiling builds add eight inclusive Stopwatch scopes and frame-timing support in the isolated clone only. They are not byte-identical to the original release, so instrumentation overhead is included. Main/render/GPU times come from supported FrameTimingManager data; draw/batch/Main Thread counters are available. The separate Render Thread ProfilerRecorder is unsupported. Release GC-allocation counter is unsupported; null means unavailable. GetAllocatedBytesForCurrentThread fails its allocation probe on this runtime, so per-method allocation values are unavailable, not zero. Development GC Allocated In Frame works. Counters are not a full Unity CPU/GPU profiler capture.

## Uncapped steady-state results

All time columns are milliseconds. Average FPS = 1000 / mean frame time. Percentiles are sorted observed samples. The 1080p confirmation includes resident Ollama and one request during evaluation_pending; 768p is the rendered Client with resident model idle.

| Scenario | 1080p FPS | median | p95 | p99 | max | 768p FPS | median | p95 | p99 | max |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| main_menu | 1331.7 | 0.54 | 1.41 | 5.86 | 7.89 | 1776.9 | 0.53 | 0.71 | 1.31 | 3.42 |
| lobby | 977.1 | 0.75 | 2.57 | 6.33 | 7.68 | 1498.6 | 0.64 | 0.81 | 1.09 | 5.79 |
| preparation_100 | 685.1 | 1.18 | 3.31 | 5.89 | 7.50 | 873.5 | 1.08 | 1.41 | 2.50 | 5.36 |
| stage_counter | 592.6 | 1.45 | 3.19 | 5.34 | 6.87 | 688.1 | 1.38 | 1.87 | 2.77 | 4.69 |
| reactions_100 | 580.3 | 1.49 | 3.27 | 5.53 | 6.50 | 690.2 | 1.38 | 1.77 | 2.78 | 4.51 |
| evaluation_pending | 545.2 | 1.52 | 4.02 | 6.13 | 8.03 | 682.1 | 1.39 | 1.83 | 2.80 | 4.94 |
| notebook | 476.5 | 1.88 | 3.51 | 4.98 | 6.80 | 585.0 | 1.61 | 2.44 | 3.11 | 6.25 |
| transcript_popup | 440.1 | 2.03 | 3.61 | 5.21 | 6.45 | 563.7 | 1.64 | 2.82 | 3.42 | 17.48 |
| city_2 | 582.8 | 1.49 | 3.23 | 5.51 | 6.67 | 686.3 | 1.39 | 1.81 | 2.77 | 4.83 |
| city_3 | 593.3 | 1.46 | 3.15 | 5.41 | 6.95 | 710.1 | 1.34 | 1.71 | 2.72 | 5.02 |
| city_4 | 584.1 | 1.47 | 3.25 | 5.69 | 7.04 | 694.6 | 1.37 | 1.79 | 2.73 | 4.94 |
| city_5 | 590.2 | 1.47 | 3.17 | 5.50 | 6.69 | 700.4 | 1.37 | 1.71 | 2.72 | 4.61 |
| election_counting_tv | 494.5 | 1.72 | 3.75 | 5.44 | 7.51 | 588.9 | 1.60 | 2.21 | 3.26 | 4.94 |
| confidential_phone | 517.2 | 1.71 | 3.44 | 5.20 | 6.83 | 589.0 | 1.60 | 2.28 | 3.21 | 9.81 |
| balcony_100 | 501.6 | 1.76 | 3.55 | 5.03 | 10.78 | 571.8 | 1.64 | 2.48 | 3.42 | 5.28 |
| warehouse | 555.1 | 1.55 | 3.60 | 5.63 | 6.97 | 636.3 | 1.47 | 2.16 | 3.17 | 7.04 |
| fall | 687.4 | 1.15 | 3.43 | 5.89 | 7.23 | 634.7 | 1.41 | 2.57 | 3.53 | 12.35 |
| win | 942.4 | 0.78 | 2.90 | 6.27 | 7.63 | 940.1 | 1.01 | 1.35 | 2.26 | 4.49 |
| menu_after | 1275.7 | 0.58 | 1.75 | 5.90 | 7.83 | 1614.8 | 0.57 | 0.89 | 1.78 | 5.04 |

## Baseline versus retained implementation

There is no optimized variant: no measured steady-state frame-budget violation warranted altering the working systems. The table is baseline versus unchanged-source confirmation, not an improvement claim. Model residency/load, run-to-run noise and the corrected fixture connection gate prevent attributing small differences to an optimization. Initial baseline lobby included connection activity and is excluded here.

| Scenario | Baseline FPS | Retained FPS | Baseline p99 ms | Retained p99 ms |
|---|---:|---:|---:|---:|
| main_menu | 1323.9 | 1331.7 | 5.78 | 5.86 |
| preparation_100 | 725.3 | 685.1 | 5.84 | 5.89 |
| stage_counter | 596.5 | 592.6 | 5.45 | 5.34 |
| reactions_100 | 607.0 | 580.3 | 5.45 | 5.53 |
| evaluation_pending | 609.9 | 545.2 | 5.42 | 6.13 |
| notebook | 498.0 | 476.5 | 4.91 | 4.98 |
| transcript_popup | 461.3 | 440.1 | 5.29 | 5.21 |
| city_2 | 604.7 | 582.8 | 5.51 | 5.51 |
| city_3 | 619.9 | 593.3 | 5.41 | 5.41 |
| city_4 | 614.9 | 584.1 | 5.22 | 5.69 |
| city_5 | 622.5 | 590.2 | 5.33 | 5.50 |
| election_counting_tv | 517.3 | 494.5 | 5.29 | 5.44 |
| confidential_phone | 545.7 | 517.2 | 5.30 | 5.20 |
| balcony_100 | 517.7 | 501.6 | 5.20 | 5.03 |
| warehouse | 578.3 | 555.1 | 5.54 | 5.63 |
| fall | 705.7 | 687.4 | 5.89 | 5.89 |
| win | 983.6 | 942.4 | 6.37 | 6.27 |

## CPU, GPU and rendering evidence

Mean milliseconds; inclusive CPU timings are not additive. Render-thread time can include waiting. GPU samples may lag frames and have a different sample count. D3D11 GPU timing intermittently returned impossible values exceeding the entire capture window. Affected aggregates are unavailable in the CSV (gpuAggregateValid=false), with raw JSON preserved: 1080p city_5; 768p reactions_100/city_3/city_4/city_5; several Development stages. No fabricated replacement or average using these invalid samples is reported. Active Renderer components exclude the instanced audience; rally NPC count is separately 100. Balcony uses its own 100 instanced spectators and is not represented by the rally counter.

| 1080p scenario | CPU main | CPU render | GPU | Draws/batches mean | Active renderers | AudioSources | Animators |
|---|---:|---:|---:|---:|---:|---:|---:|
| main_menu | 0.733 | 0.208 | 0.570 | 45.0/45.0 | 0 | 10 | 0 |
| preparation_100 | 1.457 | 0.534 | 1.426 | 179.0/179.0 | 11 | 10 | 0 |
| stage_counter | 1.685 | 0.525 | 1.273 | 164.0/164.0 | 12 | 10 | 0 |
| reactions_100 | 1.721 | 0.524 | 1.293 | 164.0/164.0 | 12 | 10 | 0 |
| evaluation_pending | 1.832 | 0.547 | 1.397 | 164.0/164.0 | 12 | 10 | 0 |
| transcript_popup | 2.270 | 0.797 | 1.845 | 228.0/228.0 | 12 | 10 | 0 |
| election_counting_tv | 2.020 | 0.638 | 1.826 | 354.0/354.0 | 67 | 10 | 0 |
| confidential_phone | 1.931 | 0.647 | 1.731 | 357.0/357.0 | 67 | 10 | 0 |
| balcony_100 | 1.991 | 0.612 | 1.525 | 168.0/168.0 | 75 | 10 | 0 |
| warehouse | 1.799 | 0.546 | 1.372 | 144.0/144.0 | 78 | 11 | 0 |
| fall | 1.451 | 0.492 | 1.345 | 142.2/142.2 | 78 | 11 | 0 |

## Allocation and lifecycle diagnostic

Separate Development run; instrumentation/development overhead and alternating movement mean its FPS is not directly compared with Release. Existing Fusion input drives movement during speech/reaction/pending stages. GC byte counts include engine, gameplay, UI, Fusion and the fixture; they do not isolate UI allocation or represent production Release allocation. Forced GC checkpoints are outside capture windows and only in this diagnostic build.

| Scenario | FPS | p99 ms | GC bytes/frame mean | GC bytes/frame max | Managed retained MiB after collection |
|---|---:|---:|---:|---:|---:|
| main_menu | 980.7 | 5.91 | 14318 | 14366 | 10.26 |
| lobby | 851.6 | 6.34 | 13892 | 80565 | 12.65 |
| preparation_100 | 591.7 | 5.74 | 43467 | 47202 | 12.79 |
| stage_counter | 477.1 | 5.26 | 45381 | 47664 | 17.05 |
| reactions_100 | 510.0 | 5.06 | 45381 | 52900 | 17.07 |
| evaluation_pending | 519.1 | 5.27 | 45397 | 47682 | 17.07 |
| notebook | 418.6 | 5.10 | 78696 | 82213 | 17.21 |
| transcript_popup | 394.9 | 5.18 | 128649 | 130922 | 18.59 |
| city_2 | 523.3 | 5.31 | 43467 | 45752 | 18.64 |
| city_3 | 507.4 | 5.20 | 43514 | 70384 | 18.55 |
| city_4 | 529.3 | 5.09 | 43470 | 43906 | 18.57 |
| city_5 | 514.8 | 5.24 | 43533 | 184897 | 18.55 |
| election_counting_tv | 438.3 | 5.32 | 68592 | 195728 | 20.65 |
| confidential_phone | 452.2 | 5.41 | 65420 | 72938 | 20.78 |
| balcony_100 | 419.9 | 5.22 | 74727 | 75790 | 19.77 |
| warehouse | 508.0 | 5.15 | 51655 | 52726 | 19.82 |
| fall | 582.6 | 5.66 | 43640 | 125894 | 19.95 |
| win | 845.3 | 6.31 | 23409 | 25726 | 19.86 |
| menu_after | 1008.7 | 5.75 | 14358 | 14406 | 14.29 |

Repeated forced collections and stable city checkpoints are bounded evidence only, not proof against every leak. Managed totals include retained assets, caches, synthetic history and fixture buffers. GC.CollectionCount deltas are recorded in raw data and CSV but do not measure pause duration; incremental collection accounting must not be read as that many full stop-the-world stalls.

## Evidence files

- Baseline: [FinalPerformanceBaselineFixed-host-1920-dcc5582d95fe400fb1a77b991966430d](Logs/FinalPerformance/FinalPerformanceBaselineFixed-host-1920-dcc5582d95fe400fb1a77b991966430d/). Includes peer logs, JSONL, stage captures and cleanup results.
- 1080p Host confirmation: [FinalPerformanceConfirm-host-1920-ac7e585289be4575a9feb86c6fb8505a](Logs/FinalPerformance/FinalPerformanceConfirm-host-1920-ac7e585289be4575a9feb86c6fb8505a/). Includes peer logs, JSONL, stage captures and cleanup results.
- 768p Client confirmation: [FinalPerformanceConfirm-client-1366-4b15234ae2df475d906a1896618bfc5f](Logs/FinalPerformance/FinalPerformanceConfirm-client-1366-4b15234ae2df475d906a1896618bfc5f/). Includes peer logs, JSONL, stage captures and cleanup results.
- Development diagnostic: [FinalPerformanceDiagnosticFinal-host-1920-2a3fca5077a5434ba225610a7d953f05](Logs/FinalPerformance/FinalPerformanceDiagnosticFinal-host-1920-2a3fca5077a5434ba225610a7d953f05/). Includes peer logs, JSONL, stage captures and cleanup results.
- [All metrics CSV](Logs/FinalPerformance/measurements.csv) and [run conditions](Logs/FinalPerformance/runs.json).
- [Initial protected-file hashes](Logs/FinalPerformance/baseline-hashes.json); final preservation audit is recorded separately.

The failed first 768p attempt was a fixture joining before its Host published the room (GameNotFound). It was excluded and corrected by waiting for Host readiness. Baseline lobby sampling was subsequently gated on both named players. A mistaken namespaced editor build invocation failed before building and was rerun with the correct method. These were verification-tool corrections, not production networking or gameplay changes.

## Findings and decision

- No measured steady-state bottleneck threatens the 16.67 ms budget on this RTX 3070 test machine. The lowest Release scenario average was 440.1 FPS at 1080p and 563.7 FPS at 768p. Worst confirmation p99 was 6.33 ms / 3.53 ms respectively. These are short controlled runs, not minimum instantaneous FPS or guarantees for the other PC. Host and Client viewpoints differ, so the two resolutions are not an isolated resolution-scaling experiment.
- The largest sampled script section was IMGUI `OnGUI`: 0.964 ms/frame in the transcript popup, versus 0.554 ms for stage gameplay. The Development popup allocated 128,649 bytes/frame across the whole instrumented process, versus 45,381 during stage gameplay. This is a measurable relative hotspot and possible future optimization target, but no corresponding frame-budget failure was observed. A UI rewrite or privacy-sensitive caching was not justified here. Allocations include the test driver and cannot be attributed entirely to UI.
- Crowd `LateUpdate` averaged 0.042–0.047 ms/frame in rally scenes. Existing shared baked meshes/materials and instanced submission avoid 100 Animator components; all 100 independent logical NPCs remain. Reaction transitions did not produce a measured performance cliff. No culling, crowd reduction or animation changes were made.
- Election room has more draws (354–357) than rally (about 164), but measured GPU mean was 1.73–1.83 ms in valid samples. The existing TV updates text only on changes at a bounded refresh rate and uses no secondary camera. No lighting/shadow/material reduction was warranted.
- AudioSource counts remained bounded at 10 normally and 11 in the warehouse, with zero Animator components in sampled scenes. The diagnostic movement run accumulated 144 footsteps across two actors and retained all 100 balcony spectators. Event deduplication is covered by focused regressions; source counts alone do not prove audible correctness.
- After explicit outside-window collections, city 2–5 managed usage was 18.64, 18.55, 18.57, 18.55 MiB. Post-menu retained usage was 14.29 MiB versus 10.26 MiB initially. That residual includes lazy-loaded assets/caches and fixture data; it is not claimed to be zero retention or a proven leak. Actors, balcony spectators, NetworkRunners and warehouses reached zero on menu return. Longer repeated-match native/GPU-memory soak remains manual QA.
- Existing microphone buffering uses bounded capture/segment windows and cleanup of clips/jobs/requests. It was inspected and deterministic STT-related checks are retained; live audio capture, inference and voice-network throughput were not benchmarked. No STT/audio-buffer optimization was made without measurements.

No production optimization, quality reduction, new dependency or gameplay change was applied. Runtime source changes are limited to `RallyBuildInfo.Version`. New Editor/Tools files implement isolated measurement, reporting and artifact checks. Profiling wrappers, fixed random seeds, accelerated timers, synthetic history and diagnostic input are confined to test builds and removed before delivery.

## Local Ollama contention

The existing localhost PoliticalAI backend and `llama3.1:8b` were used without changing the model, rubric or 120-second deadline. A readiness warmup returned HTTP 200, ready=true, worst pair 7.296 seconds (whole warmup request 15.242 seconds). One existing coherent Turkish fixture request ran during evaluation_pending: HTTP 200, 8.875 seconds end-to-end, backend latency 8.849 seconds, inference 6.723 seconds. This response was not inserted into the synthetic game's scoring state.

The 3,753 frame samples overlapping that real request averaged 539.6 FPS, p95 4.06 ms, p99 6.20 ms, max 8.03 ms. UTC/frame alignment is approximate to a frame; this includes request/queue/inference time, not GPU utilization. The same window's 609 non-overlap samples averaged 582.7 FPS. This supports modest observed contention for one request, not a sustained two-speaker or combined Whisper/Ollama stress guarantee. See `ollama-load.json`, `host-pending-frames.json` and `ollama-overlap-summary.json` in the 1080p confirmation folder.

A single NVIDIA snapshot with model, game and existing desktop/editor processes resident reported **7,531 / 8,192 MiB total GPU memory used** (driver 621.40). This is combined device usage, not game-only memory or a peak measurement. Limited remaining VRAM is a QA concern for concurrent workloads; no memory-pressure stall was established in this capture. The GTX 1070 Ti's actual Ollama-free Client performance remains unmeasured.

## Visual checks and measurement limits

Actual Unity screenshots were captured at both resolutions. Representative stage/crowd, notebook, phone, balcony and finale/menu captures were reviewed. No missing-material appearance or HUD overlap was observed in those checked frames. Screenshots cannot establish absence of all temporal flicker. Phone menus show the local owner's seeded balance only. The profile's late `fall.png` is the existing fade, not proof of the grounded pose; the focused warehouse regression captures/checks the fall separately.

Initial loading and stage transitions are deliberately outside steady windows. The CSV retains `initialOrTransitionMaxMs`; initial startup included multi-second work. The test is warmed, windowed D3D11 with an existing desktop workload, not a cold-boot loading benchmark. Intermittent GPU timestamp anomalies are excluded as documented above. No full CPU call-stack capture, game-specific VRAM allocation, CPU utilization, thermal or power measurements are claimed.

A final log audit found a test-environment limitation: the headless helper cannot execute the balcony's GPU-instanced decorative drawing. It logged 720/720/719/717 `Instancing is not supported` exceptions in the baseline/1080p/768p/Development runs respectively. Rendered peers had no such errors and completed their captures; helper gameplay continued, but balcony measurements include that helper's logging/CPU overhead. They are not clean dedicated-server measurements. The supported application is a rendered Host/Client game, not a headless server; production visuals were not changed to accommodate the fixture. The initial headless-only warehouse regression correctly failed on this condition and was rerun with both peers rendered. A fixture `PASS` denotes its completed state sequence, not an assertion of error-free headless rendering. This limitation must be removed from the test harness before using it for fine-grained balcony optimization comparisons.

## Focused regressions and clean artifacts

All following checks ran during this task. Full real-Ollama campaigns were not repeated.

| Check | Actual result / evidence |
|---|---|
| Unity compile, deterministic Task 1–9B chain | PASS, [clean-builds.log](Logs/FinalPerformance/clean-builds.log). Includes 256 city orders / 1,280 distributions; movement/identity; transcript ordering, duplicate/stale and WAV boundaries; scoring validation; independent NPC state; 80/20 Overall; private finances; immutable five-city snapshots; Ready transitions. |
| Approved timing/invalidation | PASS: 30 atomic slots across five cities, including 10 invalid turns; 119/119.99/120/120+ deadline cases; no surviving invalid effects or late mutations. Review 30s, counting 30s, phone 15s, runoff 30s, balcony 60s, warehouse 30/6s retained. |
| Election/victory/finale | PASS: 1,383,120 counting tick samples; 15,360 spending combinations; 51,005 runoff weighted-score cases; all 32 city-winner permutations; 151 grounded fall samples for each avatar. |
| UI, privacy, audio assets | PASS: both layout sizes, Tab edge/repeat gates, exact long Turkish transcripts, hidden diagnostics, technical error mapping, public-only TV schema, mixer categories, 17 curated audio clips and animation topology. |
| Current-source rendered multiplayer finale | PASS on both peers, [run evidence](Logs/FinalPerformance/finale/integrated-client-336d602759464de39e6b1ba99ff99ddc/). Client wins 4–1; synthetic bidirectional PCM transport; winner/observer roles; invalid activation rejected; one shot/fall; same action epoch; grounded pose held; unchanged finances/votes/Overall; terminal screen; return to menu; fresh lobby with original names, one Runner and empty finale/election state. |
| Current-source rendered phone/network/privacy | PASS on both peers, [run evidence](Logs/FinalPerformance/phone/complete-a8d7d626cea747d1a8324011f819ea2b/). Real Fusion movement and footsteps; Tab switching; both bluff without spending; authenticated simultaneous purchases, exact costs and duplicate/invalid/insufficient-fund/stale rejection; own budgets only; synchronized 15s clock; same public TV; four future cities hidden; disconnect cancels and cleans phones/timer without changing snapshots. |
| Rendered regression runtime logs | Zero matched exceptions, instancing errors or missing-reference exceptions on both peers in both successful runs; [audit](Logs/FinalPerformance/rendered-regression-log-audit.json). |
| Deliverable binary inspection | PASS, [clean-binary-checks.txt](Logs/FinalPerformance/clean-binary-checks.txt). No SmokeProbe/editor-check types or Profiled wrappers. Expected visual/audio/fall/voice types remain. Development diagnostics retained; Release diagnostic bodies empty. Timing/version constants checked. |
| Deliverable launch | Both new builds stayed alive for an eight-second no-room/no-microphone bootstrap, zero matched runtime errors; [results](Logs/FinalPerformance/bootstrap-results.json). These bootstrap processes were then closed by the harness; clean in-game lifecycle was tested separately above. |
| Preservation | Of 3,399 baseline files, only `Assets/Game/Scripts/Networking/RallyBuildInfo.cs` changed; none missing. WarehouseFallRelease is byte-preserved. Clone matches root production files/settings except three unused source ZIP archives intentionally absent from the clone; extracted assets match. [Preservation audit](Logs/FinalPerformance/preservation-audit.json). |

The focused network build uses the same production source as the baseline (plus isolated existing regression drivers); clean deliverables add only the new version string. Controlled fixtures are not proof of physical microphone audibility, human mouse interactions or wide-area network quality.

Clean new build folders (previous outputs preserved):

| Configuration | Location | Files / bytes | Unity build duration |
|---|---|---:|---:|
| Development | [Builds/FinalPerformanceDevelopment](Builds/FinalPerformanceDevelopment/) | 311 / 242,509,985 | 25.686 s |
| Release | [Builds/FinalPerformanceRelease](Builds/FinalPerformanceRelease/) | 191 / 174,877,423 | 19.758 s |

Assembly-CSharp SHA-256: Development `12a6a114b20d9e49adb76f55403e1acc5a96f594d2b022b4232fe4102c260f57`; Release `1ccb1d8ccc3b53dd116e44a61e36c4335b45c8165e30444681a57d41e5336382`. Every copied artifact was hash-compared with its isolated build source; DoNotShip folders were excluded. See [build manifest](Logs/FinalPerformance/build-artifacts.json). Both include existing audio credits and local-test provenance notices. No public release, commit or push occurred.

## Reproduction and physical two-PC Final QA checklist

The physical test is intentionally deferred. No acceptance on the GTX 1070 Ti is claimed.

1. Transfer the complete clean Release folder, including `_Data`, DLLs and credits, to each PC. Do not transfer only the EXE. Keep existing verified builds separately. Client needs neither Unity Hub nor Ollama. Keep independent localhost STT services on port 8765 on both PCs; existing PoliticalAI and Ollama remain on the designated Host PC with no public internet exposure. No service packaging was added.
2. Start at 1920×1080 with the same quality/fullscreen/VSync/frame-cap settings on both PCs; record GPU/CPU, driver, resolution, cap, window mode and background services. Repeat at 1366×768. A capped 60 FPS observation demonstrates the frame target, not spare capacity. For current in-game diagnostics use the Development build, Tab → Debug → Reset performance sample; record average/peak frame time and managed memory. That overlay does not provide percentile or GPU metrics.
3. For advanced uncapped reproduction on the development machine: `Prepare-FinalPerformance.py` instruments only `Logs/Task6/CleanProject`; build using `FinalPerformanceBuild.Profile`, then `Run-FinalPerformance.ps1` with `-Build`, `-Width`, `-Height` and `-Rendered`. `-OllamaLoad` adds the single controlled external request. `FinalPerformanceBuild.Diagnostic` plus `-Diagnostic` enables allocation/movement checkpoints. These are TEST outputs, never deliverables. Account for the documented headless balcony limitation. Restore production sources using `Restore-FinalPerformance.py` before any clean build. The report generator writes the measured sections; preserve the appended audit/manual sections if regenerating.
4. Check a full 100-NPC rally from both viewpoints: idles, simultaneous stage/counter speech, reaction changes, active microphone capture/Whisper and real Ollama overlap. Open/close notebook and long transcript popups, verify Tab/FPS and exact text. Listen for missing/duplicated audio and confirm voice in both directions. This combined live workload was not measured automatically here.
5. Continue all five cities and Ready gates. Compare memory after equivalent settled phases, then return to menu and start another match. Check no accumulating avatars, crowd, audio, runners or degraded FPS; investigate sustained memory growth separately from caches. Record cold transitions separately from warmed steady state.
6. In election night check TV/phone readability, reachability, bluffing and confidential spending; neither peer may see the other's finances or future results. Check synchronized count/phone timers and disconnect cancellation.
7. Watch balcony cheering and the warehouse fall on both PCs. Verify one shot, no repeated fall, no floor clipping or stand-up, unchanged winner, WIN screen and fresh-session cleanup. Review actual flickering and audio quality in motion; screenshots alone cannot verify these.
8. Capture 30–60 second settled windows under equal workloads for final hardware acceptance. For headroom use a dedicated approved uncapped diagnostic run and restore normal settings afterward. Record median/p95/p99/max if an available frame-capture tool supports them; mark unsupported CPU/GPU counters unavailable. Do not derive thermal or power claims from FPS.

Remaining limitations are the physical Client hardware, live microphone/STT/voice load, extended concurrent AI load, long-session/native/GPU memory soak, cold loading, intermittent GPU timing validity and the headless balcony fixture. No demonstrated gameplay regression or new production performance defect remains from this phase.
