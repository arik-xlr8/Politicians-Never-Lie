# M6 AI Stability Fix - Portable Package Verification

2026-11-30. **PASS: packaging, startup, service-health, real inference and local two-process tests.** Physical two-PC microphone/speaker acceptance remains manual.

## Exact deliverables

| Package | Directory | Files | Bytes |
|---|---|---:|---:|
| Host | `D:\PNL_Distribution\M6AIStabilityFix\Host` | 3349 | 8,440,363,658 |
| Client | `D:\PNL_Distribution\M6AIStabilityFix\Client` | 2910 | 1,039,535,391 |

Launch `PoliticiansNeverLie.exe`. Transfer the **entire** appropriate folder, including Runtime, Data, Licenses and DLLs. These are independent copies, not links to the original packages.

All **191 distributable game files** match the verified Release in both packages. Assembly SHA256: `f68bb228db4e172a035fbe20f9a1b5a188e609bc95f34cff4a8ee05c739d64d9`. Direct compiled-IL checks confirm **60 FPS**, **14 evaluation records**, unchanged **120-second deadline**, and no temporary SmokeProbe types. DoNotShip outputs, PDBs and Python caches are excluded.

Host includes embedded Python3.12/Whisper Small CPU INT8, self-contained supervisor and PoliticalAI, portable Ollama and complete llama3.1:8b. Client includes its own local STT and supervisor, with no Ollama/backend. No system Python/.NET or Unity Hub is required. Backend deployment contract remains M6.1; package version labels are M6AIStabilityFix.1.

All runtime/license files match original M6 byte-for-byte: **3156 Host**, **2717 Client**. Exact model manifest and all blob hashes/sizes passed. Original M6 package hashes match before/after assembly; Classic60 and previous builds were untouched. Full post-test hashing confirms every new package file remained unchanged. No reparse links exist inside the delivered packages.

## Actual test results

### Clean Release startup

Both delivered EXEs launched sequentially with PATH restricted to Windows System32 and no inherited Host key. Both automatically reached STT ready; health confirmed faster-whisper Small, Turkish, CPU/INT8. The STT server loads its bundled offline model and completes startup silence recognition before serving health.

Client also launched through a Turkish/space path. That test junction exists only under evidence. Forced parent-process exit stopped each supervisor and its owned STT. This verifies parent-exit cleanup, not an interactive click on Exit.

Evidence: `evidence/packaging/clean-startup/`.

### Real packaged services, two Fusion players

A removable Host fixture used the new package's exact Runtime. Unmodified LocalDeployment generated a process-local Host key, started packaged STT/PoliticalAI and reached `ready-host`. It reused the existing compatible installed Ollama, as the architecture permits. No fake scoring endpoint was used.

The per-Windows-user service mutex intentionally prevents two packaged supervisors on the same account. A simultaneously launched clean Client package correctly reported `already-running`; then a bare Client fixture joined the Host through real Fusion without a second supervisor. Both packages' independent local STT startup was checked separately above. This is not physical two-PC acceptance.

The fixture submitted synthetic public Turkish text through the real transcript RPC path every15s. No physical microphone or STT speech recording was used. The full90s speech was retained.

| Measurement | Result |
|---|---:|
| Real successful AI requests | **14/14: 12 segments + 2 finals** |
| Separate segments per player | 6 |
| Observed speech duration | 89.998s (frame-observed 90s timer) |
| Model inference range | 2.416–4.250s |
| Mean inference | 3.391s |
| Maximum request age including queue | 9.533s |
| Speech end to valid turn | 11.567s |
| Both peers | Valid → RoleTransition |
| Unauthenticated protected backend health | HTTP401 |
| Service listening addresses | 127.0.0.1 only |

Target FPS60 was logged. The test was headless; sampled ~60FPS does **not** establish rendered GPU headroom.

The fixture has **1333 identical runtime methods** compared with clean Development; only the Unity-generated script registry and added driver methods differ. Driver files were removed from Assets and never shipped.

Evidence: `evidence/packaging/real-fusion-31e114681fd241bd900d2e0523a51ad1/`, `real-inference-summary.json`, `probe-isolation.json`.

### Independent bundled Ollama

Separately started the **new Host package's own Ollama executable and model**, isolated home/temp, System32 PATH, loopback port21434. Actual inference returned **3 tokens in12.358s**, including model loading. Owned server/runner processes then exited. No download or installed-Ollama dependency was used in this test; the pre-existing installed service was not stopped.

Evidence: `evidence/standalone-inference.txt`.

### Error-path checks and test setup issue

Actual service checks passed for malformed/incompatible identities, corrupt model manifest, offline STT startup/malformed WAV rejection, reuse ownership, foreign occupied ports, Retry after conflict, missing runtime, Client-as-Host rejection, authenticated backend reuse, foreign-key rejection without killing the owner, and child/grandchild cleanup.

One initial test-tool invocation failed and remains recorded in `evidence/service-tests.txt`: an older prebuilt tester ignored the newer standalone-only argument and ran its full suite. Its last tag/manifest check required two staging markers absent during its30s wait; timestamps show they were created2.5s after that failed check. The preceding individual cases passed, but the overall old suite is **not** counted as passing. The current tester was compiled from unchanged source into evidence, and its dedicated real bundled-inference test passed. Package/model hashes independently passed.

The test-tool build emitted existing CS9107 (DeploymentException constructor capture), with no compile error. Production runtimes were copied unchanged, not rebuilt.

## Preservation and cleanup

- No gameplay, scoring, network, MCP/RAG, STT, UI, economy or timing changes in this packaging task. The earlier verified two-file fix remains unchanged on `fix/m6-ai-render-pacing`.
- No academic documents, source branches or previous distributions were rebuilt/merged/overwritten. No commit or push.
- Host credentials remain process-local; none were added to the packages. Existing licenses/audio credits are preserved; unresolved public-release provenance remains unresolved.
- Final full package hashes passed after tests. No owned game/service process remains; test ports8765/5166/21434/25166/28765/28767 are closed. Pre-existing user game and installed Ollama remain running.
- Large artifacts are on D:. Final free space: approximately18.7GB C: /102.7GB D:.

## Manual two-PC acceptance

1. Transfer complete Host to PC1 and complete Client to PC2 using LocalSend. Do not mix with Classic60 or older M6 files.
2. Enable Windows microphone access and select intended input/output devices. Photon needs internet; local services must remain loopback-only, without public port forwarding.
3. Open Host EXE, enter a name, create room and wait for AI readiness. On PC2 open Client EXE and join. Client needs no Ollama installation.
4. Verify bidirectional stage/counterpropaganda voice and separate local transcripts; complete full90s simultaneous speech and final evaluation, then swap roles. Confirm bounded FPS on rendered gameplay.
5. Exercise M6 assistant/approval separately. Close normally, verify cleanup, then reopen and create/join a fresh session.

Not performed here: physical microphone/speaker acceptance, two independent PCs, clean Windows VM, rendered1080p performance, full campaign or worst-case commander-plus-speech inference concurrency. No claim is made for those.

## Reproduction and evidence

Scripts under `Source/Tools/Deployment`: `Assemble-M6AIStability.py` (refuses existing packages), `Test-M6AIStabilityStartup.ps1`, `Test-M6AIStabilityRealFusion.ps1`, `Verify-M6AIStabilityPackages.ps1`, `Verify-M6AIStabilityProbe.ps1`, `Summarize-M6AIStabilityPackages.py`.

Manifests, compiled checks, timing summaries, startup logs and cleanup evidence: `D:\PNL_Distribution\M6AIStabilityFix\evidence\packaging`. Test-only Probe/HostProbe/ServiceTests remain under evidence and must not be copied into the delivered folders.
