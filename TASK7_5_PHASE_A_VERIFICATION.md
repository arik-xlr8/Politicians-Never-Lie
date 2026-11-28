# Task 7.5 — Phase A verification

Date: 2026-11-28 (Europe/Istanbul). Scope: Host-authoritative Ready between cities only.

## Implemented behavior

After the unchanged six-speech/final-evaluation boundary locks a city, its existing 10-second summary runs. For cities 1–4 it now leads to `WaitingForBothPlayersReady`, without a running phase timer. Each player explicitly presses **READY FOR NEXT CITY**. Both replicated Ready statuses appear in the existing private summary panel.

The Host alone consumes the two acknowledgments and starts `CityReadyCountdown`, using one replicated three-second `TickTimer`. At expiry, the existing next-city initialization and 15-second preparation run. City 5 still leads directly from its summary to `ElectionNightPending`; there is no fifth Ready gate or election gameplay.

City readiness is separate from lobby readiness. It is one-way for the current gate, resets on city completion, entry into waiting, new-city initialization and cancellation, and cannot be toggled during countdown. No automatic Ready, skip button or idle timeout was added.

`RPC_CityReady` targets State Authority and uses Fusion's authenticated source, including the Host's local player. Its session and completed-city identifiers reject stale or foreign requests. Only a connected roster member can ready themselves; repeated requests are idempotent. Phase checks reject early requests and requests during countdown/preparation. The Host rechecks both flags, city bounds and the two connected participants before authorizing the countdown. The existing roster check cancels disconnects before progression.

The two enum values are appended; old values are unchanged. No microphone, transcript, AI scoring, political arithmetic, donation, vote storage or crowd-rendering code was changed for Phase A. The critical AI deadline remains **20 seconds**. Only Ready flags are newly replicated; secret finances and vote snapshots remain in the existing private paths.

## Changed files

- `Assets/Game/Scripts/Networking/MatchController.Campaign.cs`: city flags, authenticated Ready RPC, Host countdown, gated next-city entry.
- `Assets/Game/Scripts/Networking/MatchController.cs`: appended phases, simulation dispatch, cancellation cleanup.
- `Assets/Game/Scripts/Networking/FusionLauncher.cs`: Ready statuses/button and synchronized countdown in the existing summary panel.
- `Assets/Game/Editor/RallyCityReadyChecks.cs` and `.meta`: Task 1–7 regression chain, timing/enum checks, separate Phase A build commands.
- `Tools/Verification/RallyCityReadySmokeProbe.cs` and `Run-RallyCityReadySmoke.ps1`: isolated removable network fixture and launcher.
- This verification report.

Task 7's verification report, existing test sources and delivered build folders are preserved. Earlier uncommitted Task 1–7 changes and unrelated user files are not Phase A changes. No commit or push was performed.

## Automated evidence

**PASS — four Ready gates and the final checkpoint, both peers.**

Evidence: `Logs/Task7_5PhaseA/gates/10bc6254673a476a86d4d2fce34ec2d1/` (`host-results.txt`, `client-results.txt`, player logs and peer deadline files). Both peers logged four invalid-request rejections, four single-Ready/duplicate-wait checks, four synchronized countdown checks and five preparation/reset checks. The client independently attempted to call the Host-only countdown/city-entry methods; it could not advance the match. City order/distributions matched on both peers throughout.

Measured Host countdowns at 64 ticks/second:

| Transition | Countdown observed at tick | Shared deadline | Duration | Next preparation deadline |
| --- | ---: | ---: | ---: | ---: |
| City 1 → 2 | 2492 | 2684 | 192 ticks / 3 s | 3644 |
| City 2 → 3 | 4504 | 4696 | 192 ticks / 3 s | 5656 |
| City 3 → 4 | 6517 | 6709 | 192 ticks / 3 s | 7669 |
| City 4 → 5 | 8528 | 8720 | 192 ticks / 3 s | 9680 |

Every preparation deadline is exactly 960 ticks / 15 seconds after its countdown deadline. Both peers had identical countdown deadlines. Each summary timer was asserted at creation to be exactly 640 ticks / 10 seconds. City 5's summary deadline was tick 10346; the Host entered `ElectionNightPending` at tick 10346 and the client observed it at tick 10351, without another gate. Snapshot contents remained unchanged after locking, all five snapshots remained Host-only, and they represented 495,000 voters. The fixture's balances and all six Overall axes stayed unchanged across waiting/countdown/city entry.

**PASS — disconnect while waiting with one player Ready, both peers.** Evidence: `Logs/Task7_5PhaseA/disconnect-wait/51c184b4c924406fa43f5a331ea4f14e/`. The client left during the first waiting phase; the Host cancelled without progressing, cleared both flags/timer and retained the locked private city result.

**PASS — disconnect during the three-second countdown, both peers.** Evidence: `Logs/Task7_5PhaseA/disconnect-countdown/261ee0e61c4b4c55821ae2f89ca8979a/`. Both peers observed shared deadline 2627 (Host countdown start 2435). The client left before expiry; cancellation cleared flags/timer, retained the locked result and prevented next-city preparation. These focused disconnect cases test client departure; physical connection loss and Host departure remain manual checks using the unchanged existing disconnection handling.

**PASS — compilation, Fusion weaving and Task 1–7 model checks plus Phase A timing checks.** Successful logs: `build-verification-2.log`, `build-clean-development.log`, `build-clean-release.log` under `Logs/Task7_5PhaseA/`. The original exact 19.99-second acceptance / 20-second rejection checks run in this chain. No real Ollama campaign or fault-server run was repeated.

### What the focused fixture does

The fixture runs two local Windows Photon processes. It disables physical capture and the evaluator, populates the real host audience with explicitly simulated completed-city data, and enters the existing sixth-final city completion boundary. It does **not** claim to rerun six genuine speeches or real AI finals per city. This isolates the newly changed transition behavior without repeating Task 7's expensive successful campaign tests.

All five 10-second summaries, all four three-second countdowns and all five 15-second preparations run at production durations. The real authenticated Ready RPC and Host simulation drive every gate. The fixture alternates which peer readies first, checks single-player waiting, duplicates, incorrect session/city identities, early requests, client attempts to invoke Host progression, readiness reset, matching peer deadlines, final-checkpoint behavior and disconnect cleanup. It also compares all saved host snapshot contents repeatedly, requires an empty snapshot dictionary on the remote client, and checks that balances/Overall do not change during Ready transitions.

The initial verification build failed in test-only code because comparing two Fusion `NetworkBool` values with `!=` was ambiguous. Explicit boolean casts corrected the fixture. The initial failure remains in `Logs/Task7_5PhaseA/build-verification.log`; this was not a gameplay failure.

## Builds and reproducibility

**PASS — clean Development and Release Windows builds, both Unity exit code 0.**

- Development: `Builds/Task7_5PhaseA/PoliticiansNeverLie.exe`
- Release: `Builds/Task7_5PhaseARelease/PoliticiansNeverLie.exe`
- Distribute the entire corresponding folder. Burst `DoNotShip` symbol directories were moved to `Logs/Task7_5PhaseA/Symbols/`.

Binary verification in `Logs/Task7_5PhaseA/clean-build-artifacts.json` records executable/assembly SHA-256 hashes, sizes and markers. Both gameplay assemblies include the Ready button, new phases and authenticated RPC. Neither contains any of the five removable smoke-test driver types. The existing development evaluation UI is present only in Development. No probe remains in either production or isolated-build Assets.

| Gameplay assembly | Bytes | SHA-256 |
| --- | ---: | --- |
| Development | 148480 | `BB38130109C94284780A5443B7D2AD31A2A7FC6F95954C416F8B224E0783AABB` |
| Release | 137728 | `4324B382C764C8EC93F5C16948C094C9FE9E38CAC2CB935B2A14C72A5704B7F1` |

`source-parity.json` records 86 matching Game/Resources source and metadata files between the working project and the isolated build project. `task7-preserved-before.json` and `task7-preserved-after.json` confirm both original Task 7 gameplay assembly hashes are unchanged. No writes were made to the original Task 7 delivery folders, logs, report or test sources.

Both clean executables passed separate eight-second headless startup checks with capture disabled and no logged managed exception/error. Evidence: `clean-startup.json`, `startup-Task7_5PhaseA.log` and `startup-Task7_5PhaseARelease.log` in `Logs/Task7_5PhaseA/`. These are startup checks, not visible UI or full Release multiplayer campaign tests. Multiplayer behavior was checked in the instrumented Development build with matching production source.

Use Unity 6000.3.9f1. Editor menu: **Tools > Political Mayhem > Task 7.5 Phase A**. The checks invoke the existing Task 1–7 model/scene/prefab checks, including private vote conservation, exact AI timeout boundaries, STT validation, movement constraints and political arithmetic.

To reproduce network checks, copy only `RallyCityReadySmokeProbe.cs` into the Assets directory of an isolated project, execute `RallyCityReadyChecks.BuildVerification`, then run:

```powershell
./Tools/Verification/Run-RallyCityReadySmoke.ps1 -PlayerPath '<instrumented exe>' -Mode gates
./Tools/Verification/Run-RallyCityReadySmoke.ps1 -PlayerPath '<instrumented exe>' -Mode disconnect-wait
./Tools/Verification/Run-RallyCityReadySmoke.ps1 -PlayerPath '<instrumented exe>' -Mode disconnect-countdown
```

Remove the probe and its `.meta` before building deliverables. Verification logs/project contents are not player distribution artifacts. The older Task 7 full-campaign driver remains historical Task 7 evidence; this dedicated Phase A driver explicitly supplies the newly required Ready actions.

## Manual steps and limitations

1. Use matching Phase A builds on both Windows PCs. Retain Task 7 startup dependencies: Photon, Host-local Ollama `llama3.1:8b` plus the existing PoliticalAI backend, and `Tools/SpeechToText/Start-Stt.ps1` on each microphone-owning computer. No service setup changed.
2. Complete six real speeches/final evaluations. Confirm the summary remains visible for 10 seconds, then both statuses show Not ready and neither player can move/speak.
3. Ready only one player and wait; confirm no countdown. Ready the second; confirm both statuses show READY and the same three-second countdown, followed by the next city's 15-second preparation.
4. Repeat through all four boundaries, alternating who readies first. Verify fresh readiness each time, correct next-city roles, retained private finances/public Overall and hidden vote results.
5. After city 5's summary, confirm `ElectionNightPending` without a Ready gate. Separately disconnect while waiting and during countdown; confirm cancellation without a winner.
6. Review the visible summary UI, scroll behavior and button accessibility at both computers' display sizes, in Development and Release.

Automated multiplayer evidence is two processes on one Windows computer with headless graphics. It does not establish a new physical microphone, rendered UI, WAN or two-computer pass. Task 7's real Ollama and prior physical microphone evidence remain historical evidence; no inference or hardware test was repeated for Phase A. The host remains trusted and snapshots remain in match memory. No reconnection, save/load, Phase B or Task 8 behavior was added.

No unresolved implementation or automated regression failure remains. `git diff --check` passed. All test-owned players exited or were closed by the launchers/startup checks; no new backend or Ollama service was started. Manual graphical and physical-network checks above remain limitations, not claimed passes. Phase A stops here; Phase B and Task 8 were not started.
