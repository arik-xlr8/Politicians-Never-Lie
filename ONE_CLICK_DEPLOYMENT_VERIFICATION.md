# One-click Windows deployment — verification

Date: 2026-11-29. Version: **OneClick.1**. Scope: **private, same-owner local testing only**.

The portable Host and Client folders are assembled and locally verified. No system Python, .NET SDK/runtime, Ollama installer, pip, PowerShell setup or Unity Editor is invoked by the packaged game. **Clean-Windows acceptance remains unverified**: this PC already has development software installed, and Windows Sandbox/Hyper-V VM support was not available. Physical two-PC gameplay remains deferred to Final QA. No public/Steam release clearance is claimed.

## Deliverables and storage

| Package | Location | Files | Exact bytes | Approximate size |
|---|---|---:|---:|---:|
| Host | `D:\PNL_Distribution\Host` | 3,336 | 8,440,192,286 | 8.44 GB / 7.86 GiB |
| Client | `D:\PNL_Distribution\Client` | 2,910 | 1,039,472,216 | 1.04 GB / 0.97 GiB |

Launch **`PoliticiansNeverLie.exe`** inside the appropriate folder. Both folders contain the same clean Release game, not different gameplay versions. All **191 shared Unity files** match byte-for-byte. `Assembly-CSharp.dll` SHA256: `dceb9f031c77297304d4f7f481368c4092d54fef651a8b151ea1e51b29cb2795`.

The Host adds self-contained PoliticalAI and official standalone Ollama plus the exact existing Llama model. The Client contains neither backend nor Ollama. Both contain embedded Python 3.12.3, the tested dependencies and offline Whisper Small. The helper itself is self-contained .NET. No symlinks/junctions, temporary test drivers, PDB files, `__pycache__`, pip or developer build directories are needed in the deliverables.

Final file hashes/sizes: `D:\PNL_Distribution\evidence\Host-manifest.json`, `Client-manifest.json`, `package-sizes.json`. Copy the entire folder through USB/LocalSend; do not copy only the EXE. Close the game before moving its folder. The folders are the final artifacts; no extra compressed archive is required.

Large downloads, runtimes, model copies, publish output, test copies and TEMP/TMP were placed on D:. The Unity project and its existing isolated build clone/cache remain on C:. Last measured free space: **C: 4.52 GiB; D: 153.91 GiB** (`storage-final.json`). C: remains tight for future Unity editor imports/build caches; no previous builds were deleted or moved. All **191 files of `Builds/FinalPerformanceRelease` still match the pre-task hash manifest**. Other existing work was preserved; no commit/push.

## Architecture and source changes

The architecture audit was written before implementation in `ONE_CLICK_DEPLOYMENT_ARCHITECTURE.md`; implementation discoveries are appended separately. Licensing details and exact versions are in `ONE_CLICK_DEPENDENCY_INVENTORY.md` and each package's `Licenses` folder (24 Python and 20 backend NuGet dependencies).

- `LocalDeployment.cs`: local-only packaged launch/readiness/Retry controller. Starts a hidden helper, polls bounded status, requests Host preparation before creating a Fusion session. Missing `deployment.json` preserves ordinary developer-build behavior.
- `FusionLauncher.cs` / `.UI.cs`: add the local component and preparation gate before connection; show friendly service status/Retry in the existing lower-left menu. No RPC, network property, match transition, scoring or authority changes.
- `Tools/Deployment/Supervisor`: relative-path service launch; exact identity checks; per-user lease; parent PID **and start-time** validation; suspended child creation followed by Windows Job Object assignment; owned-descendant cleanup on exit/crash. No system installers or model downloads.
- `Tools/SpeechToText/server.py`: optional `PNL_STT_MODEL` points to the bundled model. Existing decoder, Turkish language, Small/CPU INT8, segmentation, VAD, word timestamps, limits and privacy behavior are unchanged. Developer defaults remain supported.
- `RallyBuildInfo.cs`: version `OneClick.1`. `OneClickBuild.cs`: isolated clean build and regression entrypoint. Deployment staging/inventory/test tools are outside runtime Unity code.

The backend source was not changed. Its existing `Commander__LocalServerUrl` setting binds the packaged backend to **127.0.0.1:5166**; STT remains **127.0.0.1:8765**, Ollama **127.0.0.1:11434**. No public service binding or firewall rule was added. Model stays `llama3.1:8b`; API/rubric remain unchanged.

## Lifecycle and player experience

1. Launch game; local STT starts automatically with no console.
2. Enter a name and select Create/Host or Join/Client as before. Host additionally checks/starts Ollama and PoliticalAI and calls the real warmup endpoint before connecting. The existing authoritative lobby readiness gate still runs.
3. Existing compatible healthy services are reused and **never owned/killed**. An occupied port with incompatible identity produces a friendly error. The Client package explains that creating a room requires the Host package.
4. Startup is bounded: 300 seconds helper / 310 seconds UI; STT 90 seconds, service start 45 seconds, warmup request 150 seconds within the overall bound. These pregame limits do **not** change the critical gameplay AI deadline of **120 seconds** or its invalid-turn behavior.
5. Retry issues a new local request; it does not open duplicate runners. One packaged game per Windows user at a time is supported. A second helper reports “Oyun zaten açık…” and starts no child services.
6. Exiting or terminating the Unity parent stops its helper; closing the helper's job stops only its owned service tree. Reused services remain running. Leaving a lobby and opening another in the same game retains healthy local services.

Writable service status/log/temp/cache data lives in `%LOCALAPPDATA%\PoliticiansNeverLie\Deployment\<session-id>`. Unity retains its standard user-writable Player.log location. No mutable state is intentionally written into the installation folder. Lifecycle logs contain service state, revision and owned PIDs, **not audio, transcripts, hidden votes, purchases or opponent finances**. Child stdout/stderr is not continuously captured; the bounded status/error code and ownership log are the diagnostic trail. No per-frame log stream was introduced.

## Actual verification evidence

All paths below are under `D:\PNL_Distribution\evidence` unless stated otherwise.

| Test | Actual result / evidence |
|---|---|
| Clean Unity compile/build | PASS, `unity-release.log`; `OneClickBuild.Release` completed with exit 0. Full existing Task 1–9B / visual / audio / privacy check chain passed. No full real-Ollama campaign rerun. |
| Release binary inspection | PASS, `unity-binary-checks.txt`: no probe/editor check/profiling wrapper types; deployment and existing voice/audio/crowd/TV/fall systems retained; Release diagnostic bodies remain empty. |
| Gameplay constants | PASS: AI120, review30, count30, phone15, runoff30, balcony60, warehouse30+6 seconds. Existing authoritative/immutable/private state checks passed in the Unity regression chain. |
| Embedded STT dependency isolation | PASS, `offline-stt-imports.json`: Python 3.12.3, NumPy/PyAV/CTranslate2/ONNX/Whisper loaded from D:; PATH limited to Windows, invalid system PYTHONHOME/PYTHONPATH, offline model. Generated silence returned no words (about 0.095 s in that probe). |
| STT focused regressions | **11 passed**, `stt-unit-tests.txt`, 2.814 seconds. Malformed/truncated WAV, PCM, short/stereo/silence, failure cleanup and concurrent synthetic peers. Real simultaneous silent inference returned empty words at 0.003/0.009 s. No physical microphone test was performed in this phase. |
| Real owned local services | PASS, `service-tests.txt`: packaged STT on isolated ports, self-contained PoliticalAI on 25166, correct warmup model/120s contract; owned processes cleaned. Existing Ollama11434 deliberately reused, not terminated. |
| Official standalone Ollama | PASS: owned official executable on 21434 read the packaged exact model offline and cleaned up. Separate real one-token inference succeeded: **13.480 s total**, **13.352 s load**, `done=true`, `done_reason=length`, `eval_count=1` (`ollama-owned-inference.json`). This proves runtime/model loading, not a new scoring benchmark. |
| Retry/errors/ownership | PASS, `service-tests.txt`: incompatible occupied port rejected, missing executable and corrupt manifest blocked, Client hosting blocked, malformed WAV400, compatible service reuse survives disposal, failed preparation → Retry → ready → explicit stop, suspended child/grandchild job cleanup. |
| Parent crash / duplicate / restart | PASS, `parent-lifecycle.txt`: exact parent identity accepted, duplicate helper exits3, parent termination stops helper, lease released, new session ready, explicit stop exits0. Only dedicated test processes were terminated. |
| Unity Host integration | PASS, `unity-host/result.txt`: actual Fusion Host lobby at **1920×1080**, name “Çağrı İpek”, portable helper/readiness. Full copied test package under `D:\PNL_Distribution\tests\Taşınabilir Çağrı İpek`; restricted PATH and invalid system Python/.NET environment. Existing default-port services were safely reused. |
| Unity Client preparation | PASS, `unity-client/result.txt`: **1366×768** readiness and readable menu; Client request prepared STT only. This was not a second-peer network join. The actual Client deliverable has no Host runtime directories. |
| Same-process new room | PASS, `unity-restart2/result.txt`: Host lobby → LeaveSession → old runner shutdown completes → new named Host room connects in the same game process → clean quit. This verifies reconnect/session lifecycle, not a replay of the complete match. |
| Unicode STT executable/model paths | PASS, `unicode-stt-health.json`: actual bundled Python/Small launched from the relocated Turkish/spaced path on 28768, offline/isolated environment; reported tr/cpu-int8 ready; only that test process stopped. |
| Final artifact integrity | PASS, `package-checks.txt`: complete SHA256 manifests, exact Llama config/layer hashes, matched Host/Client game, no reparse links/test files/cache/PDB, preserved original verified build. |
| Final process/port audit | PASS, `process-cleanup-final.txt` / `final-listeners.json`: no process from the package/test directory remains; all isolated test ports are closed. The three pre-existing services remain listening on loopback 8765/5166/11434. Deployment runtime source scan found no developer-machine C:/D: path or username dependency. |

Real rendered screenshots were inspected: `unity-host/ready.png` (1920×1080), `unity-client/ready.png` (1366×768), `unity-restart2/restarted.png` (1366×768). Loading art, lower-left layout, Turkish name, microphone status and compact actions remain readable. The Host screenshot is immediately after lobby creation and correctly shows the existing lobby AI preparation status; it is **not** evidence that a two-player match started.

Relevant regression counts retained by the build: 256 city-order / 1,280 profile cases, 64 five-city simulations, 1,383,120 election-count samples, 15,360 spending cases, 51,005 runoff score cases, all 32 match-winner permutations, plus existing transcript, ownership, timing, privacy and warehouse fall checks. These are deterministic automated tests, not manual gameplay claims.

## Problems found and resolved

- Old app-local MSVC14.36 caused ONNX native initialization failure. App-local **14.44.35211.0** from the verified official runtime archive fixed imports and real STT startup. No system DLL replacement/installer was used.
- `--urls` alone did not control the backend's existing Commander binding. Use its supported `Commander__LocalServerUrl` environment setting; isolated backend startup/warmup then passed. Backend code remains unchanged.
- Existing Ollama's cached API digest differed from the exact current on-disk manifest. Verified both identities against the same immutable model blobs; allow only those two specific digests. Fresh bundled Ollama health/inference passed.
- The first reconnect fixture attempted Create while the asynchronous shutdown's `stopping` flag was still true. Corrected **only the test driver** to await full shutdown; repeat passed. The production guard behaved correctly.
- Final artifact scanning caught two debug PDBs accidentally copied during helper refresh. Removed only those files from the new packages; final scan passed. A bare-system-Python unit-test attempt lacked dependencies; rerunning with the correct tested environment passed. These intermediate failures are not hidden as successful runs.

Temporary probe builds and test-only alternate ports are isolated in `staging`/`tests`, never in Host/Client. The isolated Unity clone was restored to production sources after testing.

## Remaining limitations and release gates

- **Clean-machine test pending.** Isolated PATH/env and local native-file checks do not prove a clean OS lacks no further prerequisite. No standard-user/read-only installation ACL test or SmartScreen/signing acceptance was performed. No admin request is made by the runtime launcher, but this is not claimed as tested on a fresh standard-user account.
- No full cold start of all three owned default-port services in one clean VM: default ports already had user services. Owned STT/backend and standalone Ollama were tested separately on isolated ports; Unity integrated readiness reused the healthy originals without stopping them. Final QA must verify the combined no-preexisting-services case.
- Physical two-PC / GTX1070Ti acceptance, real microphone/voice, WAN/Photon/firewall conditions and sustained Host model/game memory contention remain manual. No model or gameplay performance guarantee is inferred from these startup tests.
- Packages are unsigned local-test artifacts. GPU driver, Windows microphone permission and internet access for Photon remain external prerequisites. STT/model files work offline; multiplayer does not become offline.
- Runtime/license inventory is **not public redistribution clearance**. Existing phone/crowd/ambient provenance remains UNVERIFIED. FFmpeg's native codec configuration/source provenance, Microsoft/NVIDIA conditions and Llama/Unity/Fusion/Asset Store obligations require the documented separate public-release review. FFmpeg source and available notices are included, but full transitive native-source compliance is not claimed. The fallback, if a component cannot be approved, is separately approved user-provided runtime/installer reuse, explicitly labeled non-self-contained; no such fallback was silently substituted.
- No package self-updater, Steam integration, installer, new model, AI rubric change or unrelated gameplay change was introduced. Logs/session directories are retained for diagnosis; routine retention/cleanup policy can be decided in a later deployment phase.

## Manual clean-Windows / two-PC checklist (deferred)

1. Copy **Host** to PC1 (RTX3070) and **Client** to PC2 (GTX1070Ti), keeping every file. Use a standard user and a folder with spaces/Turkish characters; try a later whole-folder move after closing. Do not install Unity Hub, Codex, Python, .NET or Ollama for this test.
2. Initially disable internet and open each game: local STT should reach “Mikrofon konuşma hizmeti hazır.” without downloads/console windows. Host model preparation is local, but connection requires internet. Re-enable network for Photon; do not expose 8765/5166/11434 or forward router ports.
3. Enter distinct names. PC1 creates a room; wait for Host preparation and existing lobby AI readiness. PC2 joins the identical room name. Verify both names, both Ready states and synchronized start. Client should have only STT/helper child processes; Host adds PoliticalAI/Ollama.
4. Allow Windows desktop microphone access and choose the intended default microphone. Speak Turkish simultaneously in the authorized stage/counter windows; verify separate exact transcript histories, voice, real AI result and unchanged invalid-turn deadline behavior. No raw recording should be created.
5. Check 1920×1080 and 1366×768, Tab/FPS, audio, history, Ready gates, private finances, election TV/phones, balcony/fall/WIN and return to menu according to existing Final QA checklist. No expensive campaign is required just to confirm deployment readiness.
6. Leave and create/join a new room. Quit and reopen. Confirm only game-owned services disappear. With an independently running compatible Ollama, quit must leave it untouched. A second packaged game under the same Windows user should show the friendly duplicate-session message.
7. In a **disposable package copy only**, rename a runtime/model file; startup should fail safely and offer Retry. Restore the file and Retry. Do not kill arbitrary processes to resolve occupied ports. Retain the relevant session `lifecycle.log` and status for diagnosis.
8. Observe startup on a cold Host, storage/VRAM and service failures; record evidence. Approve public distribution only after the separate licensing/security/signing review. No public upload is part of this delivery.

## Reproduction (developer only)

`Tools/Deployment/Stage-Runtimes.py` materializes exact inputs; `Assemble-Packages.py` refuses existing final folders. Self-contained `dotnet publish` outputs and TEMP/TMP/NUGET_PACKAGES/DOTNET_CLI_HOME should point to D:. Build Unity through `OneClickBuild.Release` with an explicit **new** output folder. Run `Deployment.Tests.exe D:\PNL_Distribution`, `Test-ParentLifecycle.ps1`, `Verify-UnityBinary.ps1`, `Verify-Packages.py`; temporary `DeploymentSmokeProbe.cs` belongs only in the isolated clone. Players never run these tools.

**Local deployment verification is complete with the limitations above. Physical/clean-machine and public-release acceptance remain explicitly deferred.**
