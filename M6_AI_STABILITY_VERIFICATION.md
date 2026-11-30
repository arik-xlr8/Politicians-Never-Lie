# M6 AI stability fix verification

2026-11-30. Applied to an isolated worktree based on `main` / `f43350926c592045d5dd7e390450146ad28a5b81`, branch `fix/m6-ai-render-pacing`.

## Findings and narrowly scoped fixes

1. M6 had no production `Application.targetFrameRate` limit and its existing quality settings had VSync off. The earlier Classic60 investigation reproduced local GPU/inference contention with real Ollama: uncapped rally rendering approximately 247?372 FPS, first evaluation pair 56.237s, then the 120s queue deadline; with 60 FPS pacing, first pair 11.862s and all ten Classic60 requests succeeded. That is prior Classic60 evidence, NOT a new M6 real-model benchmark. Evidence: `D:/PNL_Distribution/Classic60/Source/AI_TIMEOUT_INVESTIGATION.md`.
2. Added the same unconditional production 60 FPS cap to `FusionLauncher.Start()`. No graphics-quality, simulation tick, scoring, model, timeout or speech-duration change.
3. M6 has 90s speeches and six transcript segments per player. `AIManager` retained the old ten-record limit, but two complete streams require 12 segment records plus two finals. Capacity now derives from `2 * (RallyTranscriptLedger.MaxSegments + 1)` = 14. Expiry is checked before admitting new records; both admission paths fail through existing atomic invalid-turn handling if a genuine overflow occurs. No queue concurrency or backend change.

## Actual verification

- Unity 6000.3.9f1 clean Development and Release builds succeeded. Final log: `evidence/unity-clean-configured.log`; no C# compile errors or exception entries in this final build log.
- Existing `M5Checks.Verify()` chain passed, including inherited Task1?9B, visuals/audio/voice, M1 live-state privacy, M2 assistant admission, M3 ActionPlan validation and M5 two-slot/90s campaign checks. Existing deterministic 119/119.99/120/120+ deadline/atomic invalidation cases passed. No new backend, RAG or model benchmark was necessary.
- Actual two local Fusion processes, controlled HTTP AI on loopback port 25172, no microphone: full 90-second speech, six ordered segments per player, 14 unique request identities, 12 successful segment evaluations plus two successful finals. Both peers reached `Valid` then `RoleTransition`. Test was headless; its ~60 FPS samples are not GPU-performance measurements.
- Successful run: `evidence/queue-8e50e305cffe4f7c981886422cd753da`. Host final success 08:23:39.136 UTC, Client 08:23:39.312 UTC. Final request ages about 0.016s are synthetic-fixture timings, not Ollama latency.
- Compiled IL check: production 60 FPS setter and capacity14/deadline120 verified in both builds; no temporary SmokeProbe types. Compared clean Release against existing M6 Host assembly: every method outside `AIManager` and `FusionLauncher.Start()` remains identical. The added constant renumbers compiler-generated AIManager helper/coroutine types; these are recorded separately, not missing gameplay APIs. See `evidence/compiled-preservation.json`.
- Runtime source diff is confined to two files: `FusionLauncher.cs` and `AIManager.cs`. Additional files are Editor verification/build helper, removable fixture source under Tools, test scripts and this report. `git diff --check` passed.

## Test setup issues (retained honestly)

- Initial new-worktree build had an empty, generated Photon App ID; first connection failed `InvalidAuthentication`. Provisioned the existing working local `PhotonAppSettings.asset` and its metadata; both are Git-ignored. No identity value is included here. A one-time asset registration exception occurred while refreshing the changed metadata in the probe import; the subsequent final clean build log has no exception entries.
- The first controlled evaluator incorrectly set response `final=true` for a segment. Production correctly rejected the response and invalidated that slot. Fixed the TEST fixture to echo `identity.final`; production schema/validation was not weakened. Re-run passed all14 requests.
- Unconfigured outputs are retained only under `evidence/unconfigured-*`; do not use these for play.

## Clean outputs

- Development: `D:/PNL_Distribution/M6AIStabilityFix/Development/PoliticiansNeverLie.exe`
- Release: `D:/PNL_Distribution/M6AIStabilityFix/Release/PoliticiansNeverLie.exe`
- Source: `D:/PNL_Distribution/M6AIStabilityFix/Source`
- Test-only probe: `D:/PNL_Distribution/M6AIStabilityFix/Verification` (not a deliverable).

These are standalone Unity builds, not rebuilt One-Click Host/Client service bundles. Their `BUILD_INFO.txt` identifies the M6 AI stability correction; existing in-game version constant was preserved. Use the existing M6 local service setup for manual testing. Previous M6 packages and Classic60 artifacts were not overwritten. Main remains at f433509; no commit, merge or push.

## Reproduction and remaining manual checks

`M6AIStabilityChecks.Deliverables` runs the inherited checks and builds to an explicit NEW `-stabilityOutput` path. For the multiplayer fixture, temporarily copy `Tools/Verification/M6AIStabilitySmokeProbe.cs` into Assets/Game/Scripts in an isolated test copy, use `M6AIStabilityChecks.Probe`, then `Tools/Verification/Run-M6AIStability.ps1`. Remove the temporary Assets driver and metadata before deliverable builds. `Tools/Verification/Verify-M6AIStability.ps1` checks clean compiled outputs against the preserved M6 Host.

Physical two-PC microphone/STT/real-Ollama acceptance was not performed here. With the new game build and existing M6 services, confirm 60 FPS pacing, both players' full 90-second simultaneous speech, successful finals and role swap on each target PC. M6's runtime assistant can also compete for model resources; this change does not establish a worst-case simultaneous commander-plus-speech inference guarantee. Keep the 120-second deadline unchanged. No full campaign or repeated expensive real-model test was run.
