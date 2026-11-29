# One-click Windows deployment architecture

Pre-implementation audit and design. Private local test distribution only; no publishing. Existing Unity project/builds remain on C:. User-approved packaging/staging root: `D:\PNL_Distribution`. Large downloads, publishing output, models and temporary paths go there. Installed runtime paths must never depend on this staging location.

## Audited dependencies

| Component | Actual source/configuration | Packaging decision |
|---|---|---|
| Unity | `Builds/FinalPerformanceRelease`, Unity 6000.3.9f1 Windows x64 | Preserve baseline; create one new shared game build for both packages, with only local deployment/UI integration. Full executable, Data and native libraries required. |
| STT | `Tools/SpeechToText/server.py`; tested Python 3.12.3; pinned `requirements.txt`; CPU INT8/faster-whisper 1.2.1; Turkish; 4 CPU threads | Official CPython 3.12.3 embeddable runtime plus tested site-packages, dependency/native DLL/license inventory; isolated Python path, no pip or system Python at runtime. Verify actual imports/recognition, do not assume venv portability. |
| Whisper | Existing Systran faster-whisper-small snapshot `536b0662742c02347bc0e980a01041f333bce120`; approximately 484 MB weights | Materialize actual cached files (not symlinks/cache placeholders) into a package-local model folder, offline-only. Preserve decoder/VAD/word-timestamp behavior. |
| PoliticalAI | `Backend/PoliticalAI`, net9.0 ASP.NET; `/api/speech/evaluate`, `/api/speech/warmup`; model `llama3.1:8b`; critical 120 s including queue | Windows x64 self-contained publish; preserve API, prompts, schema, timing and authority. Bind explicitly to 127.0.0.1:5166. No system .NET required. |
| Ollama | Local API reports 0.40.18; 127.0.0.1:11434; existing llama3.1:8b manifest and 4,920,738,944-byte primary model blob | Prefer official standalone Windows CLI/GPU archive for the tested version, with exact model manifest/blobs and notices. Investigate provenance/availability before declaring redistributable/portable. Do not copy the installer application directory blindly or substitute another model. |
| Fusion/voice | Existing Unity Fusion Host mode, stable PlayerRefs, Photon service and microphone/PCM transport | Unchanged. Internet/Photon availability and Windows microphone permission remain necessary; offline STT does not mean offline multiplayer. No raw audio through gameplay RPCs is added. |

Existing STT startup assumes a developer venv and repository cache directories. Add explicit optional package model/cache configuration; defaults preserve existing developer workflows. Writable caches, diagnostic status and logs live under `%LOCALAPPDATA%\PoliticiansNeverLie\Deployment`; service temporary directories inherit that writable location. Installation directories contain immutable assets only.

## Layout and lifecycle

Both packages contain the same Unity executable/data, a package descriptor and a self-contained Windows service supervisor. Both contain `Runtime/STT` with embedded Python, the original STT application and offline Small model. Host additionally contains `Runtime/PoliticalAI`, `Runtime/Ollama` and the exact existing Llama model store. Client does not contain or launch backend/Ollama.

Unity starts the supervisor without a console when the packaged game launches. Supervisor starts STT; progress/error/Retry is shown inside the existing lower-left UI. Host selection requests backend/Ollama readiness and the existing warmup endpoint before connecting. Existing Host lobby readiness checks remain authoritative and unchanged. Client selection needs only STT. Missing descriptor in ordinary developer/test builds leaves existing manual-service behavior intact.

Use bounded local status/request IPC under a unique session directory; no additional public listener. A per-user single-instance service lease avoids two launchers fighting over ports. One packaged game session per Windows user is supported; normal two-PC play is unaffected. TCP occupancy plus expected HTTP identity/model checks distinguish reusable compatible existing services from unrelated listeners. No existing process is terminated. Owned child services are placed in a Windows kill-on-close Job Object; supervisor watches the Unity parent and closes only its own job on exit/crash. Process creation must assign the job before child execution to avoid orphan grandchildren. Readiness has a finite startup deadline and actionable Retry; no endless download/warmup loop.

All paths resolve from package descriptor/application directory. No shell commands or player-supplied process paths. No admin requirement, execution-policy changes, automatic model pulls, cloud scoring or service exposure. App-local writable user directories and Unicode-safe argument handling support spaces/Turkish names and moving the whole package.

## Licensing basis and gates

- Python supports application embedding via the official [embeddable distribution](https://docs.python.org/3.12/using/windows.html#the-embeddable-package). Include PSF and bundled third-party notices. Installed binary dependencies require their own licenses/native-library inventory; Python alone does not cover them.
- .NET supports [self-contained publishing](https://learn.microsoft.com/en-us/dotnet/core/deploying/); include runtime/NuGet notices and publish all required native dependencies.
- Ollama documents a [standalone Windows CLI/GPU ZIP for embedding](https://github.com/ollama/ollama/blob/main/docs/windows.mdx). Its [MIT license](https://github.com/ollama/ollama/blob/main/LICENSE) does not replace bundled GPU/llama.cpp component licenses. Official archive availability and tested-version provenance must be verified.
- Llama 3.1 has a [Community License](https://github.com/meta-llama/llama-models/blob/main/models/llama3_1/LICENSE) and [Acceptable Use Policy](https://github.com/meta-llama/llama-models/blob/main/models/llama3_1/USE_POLICY.md), not a blanket MIT license. Bundle the exact model license, NOTICE and prominent Built with Llama documentation; preserve applicable use restrictions. Public/Steam release requires a separate legal/license review.
- Existing Unity/Fusion/Asset Store assets stay inside the compiled game, never distributed as editable asset packs. Existing phone/ambient audio provenance remains UNVERIFIED and is recorded without blocking private tests. Retain existing audio credits.

If official runtime/provenance or local storage prevents safe complete bundling, report that component as a blocker and separate fallback from the self-contained package; do not label a developer-machine-dependent copy self-contained.

## Verification plan

Controlled supervisor tests: startup, bounded failure/retry, port identity conflicts, reuse without killing, ownership/job cleanup including parent death, missing/corrupt runtime/model, Unicode/relocation and Client-only behavior. Real offline bundled STT import/health/silence/malformed WAV; real self-contained backend/model health and bounded warmup; matching game hashes; clean Unity regression/build and package manifests/sizes. Sanitize PATH/PYTHONHOME/DOTNET_ROOT/HOME during isolated probes where possible. A real clean Windows VM is stronger evidence; if unavailable, explicitly mark clean-machine acceptance unverified. Physical two-PC gameplay stays deferred.

## Implementation findings (appended after the design)

- The official Ollama 0.40.18 standalone archive was available and its SHA256 matched the release asset digest: `ca97292ac1e9acc77fcf473bb2741fa6acd12e3798f261b419680068b7cc4c16`. The package contains this archive's runtime, not a blind copy of the installed application.
- The exact current manifest hashes to `3fc95d284915704cf140b825abf5150af0d32fde95f55c081c9602d49d4547c0`. The previously running Ollama reports cached digest `46e0c10c039e019119339687c3c1757cc81b9da49709a3b3924863ba87ca666e`. Both identities were traced to the same unchanged 4,920,738,944-byte weight blob. Health checks accept only these two specific identities, not any model carrying the same tag. Packaging hashes every config/layer blob; startup checks the manifest hash and layer presence/size, followed by real warmup.
- The backend's existing Commander setup determines Kestrel's address. `Commander__LocalServerUrl` is the effective existing setting; `--urls` alone is overridden. The supervisor sets it to loopback. No backend source, prompt, model selection or evaluation timeout was modified.
- ONNX initialization failed with app-local MSVC 14.36. The official runtime archive supplies 14.44.35211.0; using those app-local DLLs resolved the crash. Embedded Python, NumPy, PyAV, CTranslate2, ONNX and Whisper then ran with isolated paths and offline models.
- Startup is bounded to 300 seconds in the supervisor and 310 seconds in the UI; individual STT/backend/runtime/warmup waits are also bounded. These are pregame deployment deadlines, not the unchanged 120-second gameplay evaluation deadline.
- Status polling is 0.5 seconds in Unity; healthy-service polling is 5 seconds in the helper. Lifecycle logs contain service labels, revisions, ownership counts and PIDs, not audio, transcripts, purchases or hidden votes. Child stdout/stderr is not continuously persisted; failures surface through friendly status and bounded process/health checks.
- Final private test folders contain no symlinks/junctions, temporary drivers, PDBs or Python caches. Both use identical game files. The relocated Unicode-path Unity test copy is separate from the deliverables.
- No clean Windows Sandbox/Hyper-V VM was available. Isolated-path tests on this development PC provide useful evidence but do not establish clean-machine, standard-user or physical two-PC acceptance.
- Exact licensing inventory and unresolved native/codec, Microsoft/NVIDIA and existing audio provenance conditions are documented in `ONE_CLICK_DEPENDENCY_INVENTORY.md`. No public or Steam distribution clearance is claimed. Approved runtime fallback is separately described there.
