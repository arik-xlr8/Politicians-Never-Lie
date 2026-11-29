# Task 7.5 Phase E — Performance, Cleanup & Stabilization

Verified locally on **2026-11-29**, build **7.5E.1**, Unity **6000.3.9f1**, Fusion **2.1.4**, Windows x64. Phase E implementation and focused automated verification are complete. Physical two-PC/microphone testing remains manual. Phase B remains deferred; **llama3.1:8b**, scoring and the **20-second critical AI deadline** are unchanged. No Task 8, election-night gameplay, commit or push.

## Audit and changes

| Area | Observed behavior and decision |
|---|---|
| 100 audience NPCs | Existing single presenter uses four instanced draw submissions and preallocated transform arrays, with no per-NPC GameObjects, Animator components, network objects, colliders or Update callbacks. Measured crowd update/draw-submission CPU averaged 0.155–0.164 ms. Retained unchanged. |
| Rendering | Actual rendered two-peer captures include all 100 neutral/cheering/booing NPCs. GPU frame timings were available in the measurement build. No measured rendering bottleneck justified a graphics rewrite. |
| Runtime arena | The arena is an existing prefab instantiated once per connection, followed by Physics.SyncTransforms; it is not regenerated every frame. Fresh-session tests verify removal on leave and recreation. No arena change or unsupported claim about its isolated startup cost. |
| Multiplayer | Existing Host authority, tick simulation, public reaction bytes and owner-targeted results remain intact. No new network properties, RPCs, traffic or polling were introduced. Fixed runner ownership and explicit scene initialization as described below. |
| UI | Baseline recorded 718–720 OnGUI passes per six-second sample. Each footer pass constructed a GUIStyle and RectOffset. These objects are now cached with the other styles, avoiding that repeated construction. Other IMGUI layout/string allocations remain; no broad UI rewrite. |
| Diagnostics | Added a Development/Editor-only sampler inside the existing hidden Debug panel: average FPS/frame ms, peak frame, count above 33.33 ms, sample duration/frame count, approximate managed heap, phase and role. Sampling runs only while open. Formatted metrics and heap lookup refresh at most twice per second; no forced GC, profiler recording, continuous logging or network data. Reset button and automatic reset on reopening. Verbose own STT/AI details now require a separate collapsed toggle. |
| Microphone/STT | Existing 61-second 16 kHz mono sample array is 3,904,000 bytes, plus Unity's native AudioClip. Segment copies/encoding occur approximately every 15 seconds, not every frame; health checks are throttled to ten seconds. A synthetic 17-second mono WAV conversion produced 544,044 bytes, averaging **9.49 ms** over ten warmed conversions in the successful Release lifecycle run. This excludes microphone GetData, resampling and Whisper inference. An earlier instrumented run measured 11.40 ms. Capture, overlap, bounded queues and buffer clearing remain unchanged. |
| Build workflow | Added version/configuration labels to the connection screen and diagnostics; each new build has BUILD_INFO.txt with Unity version and UTC build time. Build checks reject temporary probe sources/instrumentation in clean builds. Detailed FrameTiming instrumentation exists only in isolated test builds. No dependencies added. |

The audio conversion can consume a noticeable part of a frame at a segment boundary. The measured steady-state samples do not include that work or real STT/Ollama contention. This is recorded as a limitation rather than used to justify an untested microphone rewrite.

## Measured performance

Machine: **AMD Ryzen 5 5600X**, **NVIDIA RTX 3070**, **32,690 MB system RAM**. Two visible Windows players on this one PC; Host **1920×1080**, Client **1366×768**, Direct3D 11, VSync disabled, target **60 FPS** by the removable fixture. 100 NPCs react each second. Synthetic private display results exercise the real owner-targeted RPC; no physical microphone, speech recognition inference or Ollama evaluation runs in these samples.

Each row covers about **six seconds / 359–360 frames**, after one second of settling. The measurement probe wraps OnGUI with a stopwatch, reads the existing crowd CPU counter and enables Unity FrameTiming statistics. Both peers carry this instrumentation. Performance sampling finished before subsequent builds/regressions started. Final builds retain existing production frame-rate settings and disable detailed frame-timing instrumentation.

| Peer / panel | Before FPS | After FPS | Before mean / p95 / max ms | After mean / p95 / max ms | Before → after OnGUI ms/pass |
|---|---:|---:|---|---|---|
| Host / HUD | 59.93 | 59.85 | 16.69 / 16.82 / 17.19 | 16.71 / 17.00 / 17.25 | 0.132 → 0.110 |
| Client / HUD | 59.91 | 59.86 | 16.69 / 16.89 / 17.19 | 16.71 / 17.00 / 17.40 | 0.128 → 0.119 |
| Host / Overall | 59.93 | 59.96 | 16.69 / 16.87 / 17.23 | 16.68 / 16.71 / 17.07 | 0.263 → 0.238 |
| Client / Overall | 59.93 | 59.94 | 16.69 / 16.81 / 17.43 | 16.68 / 16.86 / 17.07 | 0.227 → 0.275 |
| Host / Debug | 59.94 | 59.93 | 16.68 / 16.84 / 17.20 | 16.69 / 16.83 / 17.28 | 0.380 → 0.164 |
| Client / Debug | 59.94 | 59.92 | 16.68 / 16.84 / 17.20 | 16.69 / 16.83 / 17.19 | 0.297 → 0.169 |

**Zero frames exceeded 33.33 ms in these samples.** After-change crowd CPU means were 0.156–0.160 ms; maximum observed individual crowd submission/update was 0.396 ms. GPU mean frame times across panels/peers ranged **1.31–4.15 ms before**, **0.98–3.74 ms after**. These are whole-frame GPU measurements, not an isolated NPC GPU cost or a claim of graphics speedup.

Approximate managed used heap at sample endpoints ranged **9.00–15.98 MiB before**, **8.14–9.06 MiB after**. GC.CollectionCount(0) deltas per six-second sample were Host HUD/Overall/Debug **4/8/26 → 5/10/8**, Client **5/9/12 → 5/12/8**. These counts are Mono runtime observations, not pause durations or proof that all allocation pressure was removed. No long-duration leak test was performed.

Interpretation: no FPS improvement is established at a 60 FPS cap. The new default diagnostics does less UI work than the previous verbose panel. The small footer cache removes known recurring object construction, but there is no isolated byte-savings measurement. `GC.GetAllocatedBytesForCurrentThread()` returned zero throughout the baseline on this Unity Mono runtime and is treated as **unavailable**, not zero allocation; later JSON uses null. City order and randomly assigned starting roles differed between runs (baseline Host speaker, after Host counterpropagandist), so camera composition, heap, GPU and CPU differences are not controlled causal comparisons. These short observations justify retaining the functioning crowd/rendering design, not claims about all hardware or worst-case play.

Raw evidence and merged metrics:

- `Logs/Task7_5PhaseE/baseline/ddfb037573bf4c1490a16f400bf3c38c/`: original measured player, JSONL, captures and countdown-disconnect results.
- `Logs/Task7_5PhaseE/after/9452e873b23543dbb8c0a8906f51be1f/`: updated Development measurements, captures and four-gate campaign fixture.
- `Logs/Task7_5PhaseE/performance-summary.json`: combined measurements with exact samples, times, heap and GC observations.

## Warning investigation

| Warning | Classification / outcome |
|---|---|
| Unused receivingSequence | Historical/outdated; not reproduced in either clean build. It is read to reject stale result chunks and retained in both assemblies. Removing it would weaken display ordering validation. No change. |
| DontDestroyOnLoad only works for root GameObjects | **Actionable; fixed.** Reproduced in baseline. Fusion Session previously parented the runner under the launcher. It is now a disposable root, with a local RallySessionLink back to its owning launcher. The player/spawner use that link. Launcher destruction explicitly shuts down its owned runner. No authority change. Absent in final multiplayer/lifecycle logs. |
| NetworkRunner started without an explicit scene | **Actionable initialization ambiguity; fixed.** Reproduced in baseline; the old prefab-only game happened to work without scene objects. StartGame now receives the active build scene in NetworkSceneInfo using additive takeover by the existing NetworkSceneManagerDefault. No new gameplay scenes or city loading rules. Both peers report scene ready and attached local avatars; movement, Ready, leave/recreate tests pass. [Photon scene-loading documentation](https://doc.photonengine.com/fusion/v2/manual/scene-loading), plus the vendored Fusion bootstrap/scene manager used for version-specific behavior. |
| Curl error 42: Callback aborted | **Harmless in the observed shutdown context.** Occurs on lifecycle teardown while pending HTTP work is aborted, with successful cleanup and no surviving runner/arena. No suppression or service change. Not treated as a successful live STT request. |
| Fusion Editor custom dependency refresh deferred during asset import | **Harmless observed Editor scheduling warning.** The plugin explicitly schedules OnPostprocessAllAssets; prefab registration checks and builds pass. No vendor edits. |
| Unity licensing validation/access-token startup messages | **Unresolved environment warning, nonblocking in this run.** The subsequent entitlement handshake/license update succeeds and both builds complete. No account/licensing changes attempted. |
| Empty Unity Cloud access token; native symbols not uploaded | **Nonblocking local build limitation.** Local builds succeed; cloud crash-symbol upload is unavailable without the user's Unity Cloud sign-in. Not silently suppressed. |
| Null graphics device disables hardware video decoding | **Harmless headless-test limitation.** Headless tests verify logic/startup only; actual UI evidence uses visible D3D11 players. |

No recurring managed exception was found in the accepted multiplayer or corrected lifecycle runs. The first lifecycle probe failed because it attempted another StartConnection before asynchronous shutdown cleared the launcher's busy flag. Production correctly rejected that call. The corrected probe waits for idle; no production workaround or gameplay-rule change was made. Both failed and corrected logs are retained.

## Focused regression results

| Test | Actual outcome / evidence |
|---|---|
| Editor regression chain | Passed in both clean builds: Task 1–7, Phase A, Phase C and Phase D checks. Includes 256 city orders, population/profile checks, movement/authority setup, six-speech timing, transcript identity/order/duplicates, strict evaluation validation and exact 20-second boundary, 100 NPCs, geometric counter decay/+10pp cap, consistency once, Overall 80/20, donations once, 64 five-city simulations, private immutable history and 10/3/15-second Ready transitions. `build-clean.log`. |
| New diagnostics checks | Passed: deterministic average FPS/ms, >33.33 ms spike count, peak, reset, rejecting zero/negative/NaN/infinite samples. Existing hidden-panel/input/bounds tests pass at both target resolutions. |
| Four Ready gates / final boundary | Both peers passed real Fusion authentication and synchronized ticks: early/foreign/stale Ready rejection, one Ready waits, duplicate Ready does not reset countdown, both Ready progresses, all resets, 15-second preparation, five locked private immutable city snapshots, unchanged money/Overall during gates, ElectionNightPending without a final gate, disconnect/no winner. Uses seeded six-final boundaries, **not a new 30-speech Ollama campaign**. `after/.../*-results.txt`. |
| Six real networked turn transitions | Both peers passed early-ending six-turn fixture: movement bounds/authority attacks, stale input, duplicate End Speech, stage/counter swaps and freeze, attributed synthetic transcripts, duplicate/stale rejection, final boundary once, three speeches each, disconnect avatar cleanup and menu camera/audio restoration. `turns/e98dc20258b841cb846dec742517f70b/`. No AI inference. |
| Development and Release private UI | Both peers passed owner-targeted results/reasons/history, duplicate replacement, foreign-owner rejection, own finance delivery, panel action clears movement/look/capture. Release also asserts raw transcript absence and passes countdown disconnect. `after/.../*-hud.txt`, `release/ef1a60f3f6e54191a41fb58a2229d063/`. |
| Actual UI captures | Inspected new diagnostics at Host 1920×1080 and Client 1366×768, showing both roles and crowd with non-overlapping HUD. Inspected Release build identification and private result panel with no Debug button. Screenshots are real rendered frames; values seeded by the fixture are explicitly synthetic. No physical mouse/keyboard automation is claimed. |
| Release lifecycle | **Passed** two fresh Host sessions with leave/menu preservation and zero orphan runners/arenas, then launcher destruction cleanup. Three separate Photon rooms; no reconnecting a cancelled match. `lifecycle-corrected-results.txt` / `lifecycle-corrected-player.log`. |
| STT Python regression | **11 passed, 2.649 seconds.** Includes malformed WAV/bounded queue/failure cleanup and real cached-engine generated silence (concurrent reported latencies 0.003 / 0.007 seconds). `stt-tests.txt`. No speech accuracy or physical capture claim. |
| Clean copied build startup | Both stayed running for 20 seconds with zero detected managed errors and microphone disabled. `startup-results.json` and startup logs. Separate from instrumented multiplayer screenshots. |
| Scope protection | `protected-after.json`: **186 recorded files**, only FusionLauncher.cs, FusionLauncher.UI.cs, RallyPlayer.cs and RallyPlayerSpawner.cs changed; none missing. Backend/model/prompts, STT implementation, gameplay authority/formulas/state, ProjectSettings and recorded prior build assemblies unchanged. `source-parity.json`: **96** Game source/metadata files match the cleaned isolated build project. `git diff --check` passes with line-ending notices only. |

No expensive real Ollama campaign was rerun. Existing verified evidence remains intact; Phase E does not resolve deferred semantic AI calibration.

## Clean deliverables

Preserved all previous build directories. New complete folders:

- **Development:** `Builds/Task7_5PhaseE/PoliticiansNeverLie.exe` — 309 files / 173,121,102 bytes; build 25.96 seconds.
- **Release:** `Builds/Task7_5PhaseERelease/PoliticiansNeverLie.exe` — 189 files / 105,549,972 bytes; build 19.93 seconds.

Both identify **7.5E.1**. Distribute the entire folder, including BUILD_INFO.txt. Burst DoNotShip artifacts are excluded. `Logs/Task7_5PhaseE/build-artifacts.json` records SHA-256 for every delivered file.

Gameplay assembly hashes:

- Development: `dc7414cde43aad2a1d08c6920182fe4cc6ed19d9bcf0ea7fcf60e21893caf11b`
- Release: `b7667436ee5bd18517332837117ecaf131678d0efb67d737187ca59d1aa939f2`

Binary name checks found no performance/lifecycle/HUD/Ready/turn/campaign/evaluation/audience smoke-driver types, Editor performance checker or OnGUI measurement wrapper. Both retain the private-result RPC, receivingSequence and session ownership link. RallyFrameDiagnostics is present only in Development. Temporary sources and instrumentation were removed from the isolated Assets; probes remain under Tools/Verification for reproduction, outside compiled deliverables.

Reproduction: Editor/batch `RallyPerformanceChecks.RunChecks` invokes the focused chain; `BuildDeliverables` creates the two Phase E outputs. Preserve/archive any existing verified output before deliberately rebuilding it. For isolated performance verification only, copy the HUD, Ready and performance probes into the clone, remove the Ready probe's outer Development conditional for Release, delay only the fixture's first-city synthetic boundary to 46 seconds (other cities .4 seconds), and allow 340 seconds fixture deadline. Wrap OnGUI with the probe's ObserveUI stopwatch callback, enable frame timing via BuildVerification, then use `Run-RallyHudSmoke.ps1 -VisibleCapture`. Never distribute instrumented outputs. The independent lifecycle probe uses `-lifecycleOutput`; turn regression uses `Run-RallyTurnSmoke.ps1 -TranscriptFixtures -QuickSpeeches`. Remove probes/instrumentation before clean builds; the clean-build guard checks this.

## Manual verification and remaining limits

See [PHASE_E_TWO_PC_SETUP.md](PHASE_E_TWO_PC_SETUP.md) for complete LocalSend transfer, Python/STT setup, Host backend/Ollama startup, Client requirements, comparable performance sampling and the two-PC checklist. Client requires neither Unity Hub nor Ollama; each PC keeps STT on its own localhost:8765. Backend/Ollama stay loopback-only on the Host. No service was exposed publicly or replaced during these checks.

- No physical two-PC run, new microphone speech, LocalSend transfer, power/temperature measurement or long-duration memory soak was performed. Current hardware/service contention and first-run setup on PC 2 remain manual.
- Actual click targets, keyboard activation/focus, cursor feel and expanded verbose-panel scrolling need the manual checklist. Automated panel actions and inspected captures are not physical input tests.
- Performance results cover short, instrumented, capped steady-state windows on one machine. They do not establish cold-start latency, uncapped throughput, dedicated NPC GPU cost, total RAM/VRAM use, network bandwidth/loss behavior or a worst-case frame bound. Release fixture performance rows are not used for before/after claims because its run overlapped build/check work and has no Development overlay.
- IMGUI still allocates and collections still occur. STT segment WAV conversion remains on the main thread; real microphone GetData/inference contention could introduce additional spikes. The existing 20-second critical AI timeout remains enforced even on slow hardware.
- No unresolved focused gameplay or build-test failure remains. Environmental warnings and manual checks above are explicitly retained. Stop point: **Phase E only**.
