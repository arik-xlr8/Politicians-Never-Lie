# Phase 3 — Spatial Voice Mixing & Audio Balance

Verified 2026-12-04. **Automated verification PASS; physical two-PC listening acceptance remains manual.**

## Baseline and scope

- Exact starting source: `D:\PNL_Distribution\Phase2_ReadyFlow\Source`, branch `revision/phase2-ready-flow`, Git base `32f670678e2cc277e714c5ce43338410faf38396` **plus its complete uncommitted overlay**. A bare checkout of that commit alone is not Phase 2.
- Isolated source: `D:\PNL_Distribution\Phase3_Audio\Source`, branch `revision/phase3-spatial-voice`.
- `../evidence/phase2-baseline.json` records 103 overlay entries, all 74 runtime source hashes and the matching Phase 2 Host/Client assembly hash `c2cd39be7665f6e7ec59f8a8c55a0d5230bd3ce6de60808333bc6542f6dc5e10`.
- Original Phase 2 source overlay and both complete package inventories remain intact. No commit, push, merge, destructive reset or earlier-build replacement.
- **Only production runtime source modified: `Assets/Game/Scripts/Networking/RallyVoice.cs`.** All 73 other runtime C# files, backend source, gameplay data, UI, scenes and audio assets retain their baseline bytes.

## Cause and fix

The old counter voice curve started at gain 1 and had a 0.32 lower bound. At the measured ~20 m rally distance its gain was still ~0.457, with an approximately 8 kHz low-pass. This intentionally broad audibility from the earlier VoiceFix made counter speech compete with stage speech.

The revised **remote counter playback only** uses:

```text
gain(d) = 0.004 + 0.296 / (1 + (max(0, d - 1.5) / 3)^2)
t = clamp01((d - 1.5) / 22.5)
u = t*t*(3 - 2*t)
low-pass  = 9000 - 7200*u Hz
high-pass = 100 + 400*u Hz
```

- Distance remains derived from the actual two Fusion player-object transforms. Directional 3D panning and the existing flat Unity rolloff curve are preserved, so distance attenuation is applied once.
- Gain and cutoff changes settle with a 120 ms exponential time constant; duplicate Receive/LateUpdate calls use actual elapsed time once. Approximately 95% of a step settles in 360 ms. Ordinary movement follows a continuous, monotonic curve.
- Filters live only on the dedicated `Remote rally voice` object, with resonance Q=1. No pitch change, new audio assets, global EQ, mixer edits or extra ducking.
- Stage playback remains the existing full-gain, nonspatial PA presentation: gain 1, spatial blend 0, **both filters disabled**. Stage settings restore immediately on role change. The displayed filter cutoffs on a disabled stage filter do not filter stage audio.
- Turn teardown clears smoothing values along with the preexisting stream buffer and destroys the dedicated playback object. Capture, PCM encoding/decoding, packet authentication, transport, jitter buffer and acknowledgement recovery are unchanged.
- Shared Master/Voice user volume controls still multiply these gains. The NPC influence radius remains 6 m and is unrelated to voice audibility.

### Before / after

These are analytic curve values before the shared user-volume scalar; full values are in `../evidence/analytic-curve-comparison.json`.

| Distance | Phase 2 counter gain | Phase 3 counter gain | Phase 3 filter band |
|---|---:|---:|---:|
| 1.5 m | 1.000 | 0.300 | 100–9000 Hz |
| 2.24 m | ~1.000 | ~0.283 | ~101–8977 Hz |
| 7.87 m | ~0.797 | ~0.0577 | ~178–7594 Hz |
| 19.86 m | ~0.458 | ~0.0117 | ~464–2442 Hz |
| 30 m | ~0.384 | ~0.00724 | 500–1800 Hz |
| Stage, all distances | 1.000 | 1.000 | No enabled filters |

This is amplitude/gain data, not a claim about perceived loudness on arbitrary speakers.

## Actual two-process measurements

Real Fusion Host and Client processes on the same Ryzen 5 5600X / RTX 3070 Windows PC; D3D11, 1920×1080 Host / 1366×768 Client, 60 FPS cap. Both transmit controlled 16 kHz synthetic microphone tones simultaneously through the production transport. Both roles are exercised, then exchanged. Master and Voice are set to 1 in the removable fixture; non-voice buses are muted **in fixture memory only** to isolate measurement. No production audio defaults or saved crowd settings are changed.

| Observer hearing remote counter | Measured distance | Source gain | HP–LP band | Measured post-mixer listener peak |
|---|---:|---:|---:|---:|
| Host | 2.24 m | 0.28313 | 101–8977 Hz | 0.018032 |
| Host | 7.87 m | 0.05768 | 178–7594 Hz | 0.004741 |
| Host | 19.86 m | 0.01170 | 464–2442 Hz | 0.001026 |
| Client | 2.28 m | 0.28122 | 101–8975 Hz | 0.018938 |
| Client | 7.91 m | 0.05724 | 179–7582 Hz | 0.004880 |
| Client | 19.90 m | 0.01167 | 465–2431 Hz | 0.000850 |

- Remote stage gain was **1.000** at all six observations across both peers and both roles. Both filters were disabled. Source and listener peak remained **0.05653747**, matching Phase 2.
- Prior measured Phase 2 counter listener peaks: near 0.05675–0.05685, far 0.03419–0.03421. Phase 3 measured far peaks: 0.000850–0.001026. Historical baseline measurements were reused rather than repeating an already successful baseline test.
- Both streams sent 199 frames in each ~20 s measurement window and received 198–200, within network-window skew. No unexpected clipping for the controlled tones; one remote playback source per peer. Self/duplicate/stale/malformed injected packets were rejected.
- 649–656 sampled movement frames per role-window passed step-size/monotonic checks. No per-frame gain jump exceeded 0.025 in the tested smooth sweeps.
- Throughput-window FPS: Host 59.26, Client 59.55–59.56, versus previous capped Phase 2 ~59.5–59.8. These are comparable local functional measurements, **not uncapped performance headroom** or physical PC 2 results.
- Stream teardown, role-specific filter reset, retained voice during a controlled STT failure, expired-ACK recovery, disconnect cancellation and a fresh two-peer lobby with one Runner each all passed.

Evidence: `../evidence/multiplayer-1c2c91f544d0489081a3743d490a3d8a/host-result.txt`, `client-result.txt`, player logs, `stt-capture-measurements.jsonl`; consolidated `../evidence/voice-measurement-summary.json`. Hidden/batch screenshots are not claimed as visual or acoustic acceptance.

### Microphone / STT evidence

Four actual production STT upload paths (both players × both roles) were validated by the controlled localhost service. Each WAV contained **256,000 mono PCM16 frames at 16 kHz**: the existing 15 s segment plus its 1 s boundary context. Measured peak **0.07998657**, RMS **0.05656646–0.05656669**, and tone **440 / 660 Hz** matched the unfiltered synthetic source, independent of remote playback gain/filter. The service returned the controlled confirmed text `Kontrollü ses.`; no raw audio was saved.

The first run stopped because the newly strengthened test expected exactly 15 s and omitted the existing context second. Only the test expectation was corrected; the same production probe then passed. Failed evidence is retained under `../evidence/multiplayer-dc34d65a5d86430a997475edf010463c`.

The real bundled faster-whisper Small CPU INT8 service also passed its 11 existing tests, including generated silence, malformed input and cleanup. This does not substitute for real spoken Turkish microphone acceptance.

## Preservation and regression evidence

| Check | Actual result / evidence |
|---|---|
| Unity compile + inherited deterministic chain | PASS, `../evidence/probe-build.log`, `clean-builds.log`; Ready, AI invalidation, privacy, Task 1–9B, audio and visual checks |
| Gain/filter mathematics | PASS, 601 distance samples, bounds/monotonicity, 60/120 Hz smoothing equivalence; codec error/invalid packet/jitter/cleanup tests retained |
| Three-city real Fusion campaign | PASS on both peers, `../evidence/campaign-campaign-0675c76575934177b9a640483613f81f`; six stage slots, nine Ready gates, duplicate/stale/one-player Ready checks and evaluation barriers; three elections/purchases, city-majority winner, balcony, warehouse and MatchComplete |
| Backend | **162/162 PASS**, `../evidence/backend/phase3-backend.trx`; controlled responses, no new paid API calls |
| Local Whisper tests | **11/11 PASS**, `../evidence/stt-tests.log`; expected injected `STT failed: RuntimeError` is a tested recovery path |
| Crowd and all other audio | **856 audio/capture records byte-identical**, including original imported/curated clips, Phase4Audio resources, Phase4Mixer, PresentationAudio and event code; `../evidence/preservation.json` |
| Gameplay/source preservation | **4,771 existing files identical**, only seven existing files changed (listed below); 73/74 runtime files unchanged |
| Compiled code preservation | Only eight RallyVoice presentation methods differ from Phase 2 Release; no other production method added/removed/changed. `../evidence/compiled-changed-methods.txt` |
| Clean/probe isolation | **1,341 identical production methods**, 109 probe-only methods excluded; only Unity script registry differs; `../evidence/packaging/probe-isolation.json` |
| Packaged rules | Three cities, 30 s, two slots, two STT segments, six evaluation records, AI120, FPS60 confirmed in all four deliverables; `compiled-package-checks.json` |
| One-click startup | Actual clean Host and Client Release start with restricted PATH; offline Turkish Small CPU INT8 health, Turkish/space path and owned-service shutdown PASS; `../evidence/packaging/clean-startup` |
| Package integrity | All **6,158 files** stable after startup; every bundled runtime byte-identical to Phase 2; previous complete Host/Client inventories unchanged |
| Package screening | No temporary drivers, .pdb, source C#, .env, Ollama/GGUF payload or unexplained API-key-pattern matches. Three broad-pattern matches are unchanged .NET framework DLLs; `../evidence/package-safety.json` |
| Cleanup | No test game/supervisor or listeners on 5166/8765/28769/25172/28765/25166; `../evidence/final-cleanup.json` |

All crowd gains, source settings, pitch, triggers, mixer routing, cheering, booing, ambience, phone/warehouse/UI/music code and assets are preserved. Capture, STT service, OpenAI evaluator/prompts, NPC data, private finances, locked votes, UI and advisor retain baseline code. The 120-second atomic invalidation rule and 6 m NPC influence remain unchanged.

**AI evidence scope:** No live OpenAI inference was rerun in Phase 3; scoring is protected by source/compiled preservation, 162 tests and exact copied backend runtimes. Phase 2's existing real-API evidence remains at `D:\PNL_Distribution\Phase2_ReadyFlow\evidence\packaging\real-fusion-82bbde8e5b1340b29dac63ea3b3435f6`. The old startup helper's final sentence refers to that earlier workflow; `clean-startup/PHASE3_SCOPE.txt` explicitly corrects the scope. The new Phase 3 reproduction helper uses accurate wording.

## Exact changed / added files

Existing files modified:

1. `Assets/Game/Scripts/Networking/RallyVoice.cs` — remote counter gain/filter/smoothing, stage isolation and teardown only.
2. `Assets/Game/Editor/RallyVoiceChecks.cs` — replace obsolete loud-counter expectations with approved curves/filter/smoothing checks; keep transport tests.
3. `Assets/Game/Editor/RevisionPhase1Checks.cs` — build-file identity `Phase3.Audio.1` only.
4. `Tools/Verification/RallyVoiceSmokeProbe.cs` — near/mid/far sweeps, filters/stage-reset/source-count/clip checks.
5. `Tools/Verification/Run-RallyVoiceSmoke.ps1` — isolated Phase 3 defaults, hidden batch launch and STT measurement output path.
6. `Tools/Verification/Voice-SttFixture.py` — validate upload peak/RMS/tone and context length; persist only measurements.
7. `Tools/Verification/Run-RevisionCampaign.ps1` — isolated Phase 3 build/evidence paths only.

New files: `Tools/Deployment/Assemble-Phase3.py`, `Verify-Phase3.ps1`, `Test-Phase3Startup.ps1`, and this report. Evidence and build products live outside source under `../evidence` and the listed output folders. Two temporary drivers and their metadata were moved out of Unity Assets into `../evidence/removed-test-drivers` before clean builds. Unity's orphan PDB metadata removals and a newline-only ShaderGraph settings normalization were restored to baseline bytes, as recorded in `preservation.json`.

## Deliverables

- Portable Host: **`D:\PNL_Distribution\Phase3_Audio\Host`**
- Portable Client: **`D:\PNL_Distribution\Phase3_Audio\Client`**
- Clean Development: `D:\PNL_Distribution\Phase3_Audio\Development`
- Clean Release: `D:\PNL_Distribution\Phase3_Audio\Release`
- Test-only probe, never a deliverable: `D:\PNL_Distribution\Phase3_Audio\Probe`

Both packages contain identical updated game assemblies, SHA-256 **`d2ea61be30288053c2196a633717d828aba037c40c7de2964c3176e1ca19f9be`**. Package identity is `Phase3.Audio.1`; backend/supervisor health contract deliberately remains the unchanged `Phase2.ReadyFlow.1`. Fusion identities, RPC/voice wire format and game protocol are preserved. Use the new package on **both** PCs so each listener has the new mix.

Host: 3,257 files / 1,147,217,574 bytes. Client: 2,901 files / 1,039,214,446 bytes. Copy entire respective folders, including Runtime and Licenses. Launch `PoliticiansNeverLie.exe`. Host keeps its existing secure Windows-user `OPENAI_API_KEY` setup; Client needs no key or backend. Each PC runs its own bundled localhost Whisper. No system Python, Unity Hub or Ollama installation is needed. No API key is included or read by the audit.

## Manual two-PC listening acceptance

1. Close previous packaged games normally. Transfer the entire new Host/Client folders to their respective PCs. Prefer headphones initially to distinguish acoustic feedback from game playback. Keep OS microphone gain and in-game volumes consistent with the Phase 2 comparison.
2. Host creates a room; Client joins. Verify both local STT services and Host OpenAI readiness, then use the existing Ready flow.
3. First stage speaker reads continuously. Counter player speaks simultaneously while standing very close (~2–3 m), then ~8 m, then at the opposite rally edge (~20 m). Confirm stage remains clear; counter is understandable nearby, much quieter/thinner midway, faint far away. Walk continuously in both directions and listen for clicks/pumping.
4. Swap roles in the second speech and repeat, covering Host→Client and Client→Host. Confirm no residual counter filtering on the new stage speaker, no self-echo, duplicate playback or old-turn audio.
5. Speak distinct Turkish sentences simultaneously. Review each player's exact transcript and actual OpenAI results; remote distance changes must not affect microphone input or scoring. Human recognition quality and perceived intelligibility are not established by synthetic tones.
6. Compare cheering, booing and ambience against Phase 2 using identical audio settings. Check UI sounds and phone/warehouse sounds remain familiar. Their byte identity is automatically verified; speaker/headphone balance is manual.
7. Use Ready through all cities, then check election/balcony/warehouse two-way voice and normal audio controls. Quit/disconnect and create a fresh session; verify no lingering voice or duplicate services.
8. Record both PCs' output devices, volumes, distances and subjective near/far intelligibility. The GTX 1070 Ti PC and a physical two-PC microphone/speaker run were **not** exercised here.

Reproduction: run `RallyVoiceChecks.Verify` / `Phase2ReadyChecks.Verify` in Unity for focused/inherited checks. For multiplayer probes, temporarily copy the two `Tools/Verification/*SmokeProbe.cs` drivers named above into Assets, build via `Phase2ReadyChecks.Probe -revisionOutput <new isolated folder>`, run the voice/campaign PowerShell helpers, then remove the drivers before deliverable builds. `Verify-Phase3.ps1` checks compiled isolation; `Test-Phase3Startup.ps1` checks clean package startup. Preserve existing outputs when reproducing.

No remaining automated failure. Remaining acceptance is physical two-PC listening/microphone quality, real-world network jitter and hardware-specific perceived balance. No new gameplay, AI provider/rubric, audio assets or later-phase features were introduced.
