# Task 7.5 Phase C — STT reliability and Turkish transcription

**Implemented and automated verification passed, 29 November 2026.** Physical microphone accuracy and second-computer operation still require the manual checks below. No claim of a new hardware transcription pass is made.

## Audit and preserved behavior

Each computer still captures its own microphone and sends WAVs only to its independent loopback STT service, default `http://127.0.0.1:8765`. Fusion carries confirmed text/identity only. Recognition remains faster-whisper **Small**, Python **3.12**, **CPU INT8**, four CPU threads, Turkish transcription, beam size 5, word timestamps, VAD enabled with 500 ms minimum silence and 300 ms padding, and `condition_on_previous_text=False`. Model, VAD parameters and dependencies were not changed.

Capture already retains sample zero and displays MIC LIVE only after Unity observes samples. Four logical 15-second intervals use approximately one second of context on either side; word midpoints select interval ownership, with crossing-word recovery. Live segments are decoded after their right context is available. Early ending trims capture to the authoritative end and flushes the shorter final interval. These timings and selection boundaries are unchanged.

The host ledger already rejects wrong owners/roles, duplicate/out-of-order fragments, stale identities, invalid time ranges and late/sealed submissions. It assembles accepted segment text in index order and keeps the two players separate. No network or ledger modification was needed. Silence stays empty; failure remains explicit and does not become invented words. A failed stream is not silently retried or reopened within that speech; a later capture window starts fresh.

The existing 25-second STT HTTP timeout and 30-second final-transcript receipt window remain distinct from the unchanged **20-second critical AI timeout**. The gameplay clock does not pause for microphone or recognition failure. Pending recognition can finish in the local service after the client cancels, but the discarded response cannot enter a new turn.

## Demonstrated problems and changes

| Problem | Evidence and retained fix |
|---|---|
| Separate word tokens without leading whitespace were concatenated | Pre-fix `Merhaba` + `dünya` became `Merhabadünya`. Join recognized word tokens with appropriate spacing, attach existing closing punctuation, and normalize whitespace. No lexical words or punctuation are invented. |
| Intentional repeated words with overlapping approximate timestamps were deleted | Pre-fix two `evet` tokens became one. Deduplicate against prior **segments**, not newly accepted words within the same decode. Match each prior word at most once so it cannot remove two new repetitions. |
| Turkish casing changes defeated boundary deduplication | Pre-fix overlapping `İstanbul` / `istanbul` was appended twice. Compare overlap keys using Turkish casing; preserve the actual recognized text/case. |
| Rejected STT responses partly mutated confirmed history | Pre-fix a valid first word followed by a NaN timestamp left a history entry. Validate the entire response and size before committing history. Oversized-response rollback is also tested. |
| An in-flight managed WAV had no explicit discard owner | The coroutine normally cleared its buffer only after its network yield. Add explicit `activeWav` ownership and clear it on cancellation/discard, including repeated cleanup calls. Queued audio and capture samples retain their existing clearing behavior. |
| A malformed WAV with a trailing incomplete PCM frame was silently rounded down | Python `getnframes()` hid the dangling byte. Read one extra frame and require an exact PCM frame byte count; reject malformed data rather than truncate it. |
| Inference failure left decoded samples uncleared | A synthetic exception reproduced the uncleared array. Clear decoded samples in `finally` and release the bounded admission slot on all completion/failure paths. Subsequent recognition succeeds in the recovery test. |
| The installation script used unversioned `python` | Code audit showed a different default Python could create the environment. Select `py -3.12` or an explicit `-PythonPath`, verify 3.12 before creation/startup, and fail visibly for an existing incompatible environment. |

No LLM transcript rewriting, keyword replacement, fabricated first words, scoring changes or speculative VAD tuning was added. The historical missing “Merhaba” cannot be diagnosed retrospectively because no recording was retained. The existing first-sample/MIC LIVE precautions remain; they cannot ensure Whisper recognizes every spoken word.

## Actual automated evidence

Evidence directory: `Logs/Task7_5PhaseC/`. Original affected files are preserved in `before/`.

| Check | Result |
|---|---|
| Pre-fix focused Unity reproduction | **1 passed, 5 failed**: concatenation, repetition deletion, Turkish overlap casing, partial history mutation, and absent in-flight cleanup ownership. `unity-before.log`. The last is a lifecycle ownership check, not a physical device test. |
| Post-fix focused Unity checks | **8 passed, 0 failed**, in both clean builds. Covers spacing/punctuation, overlapping repetitions, Turkish casing, one-to-one overlap matching, invalid/oversized rollback, all four interval boundaries, a short final interval, sample-zero first word, silence, and repeated discard of synthetic buffers. |
| Existing Unity regression chain | Task 1–7 plus Phase A checks passed: transcript order/duplicates/attribution/early flush, final evaluation validation and exact 20-second boundary, Overall 80/20, counter cap, donation-once behavior, private/immutable city snapshots and 10/3/15-second city transition timings. These are existing model/scene checks, not a rerun of the multiplayer campaign. |
| Pre-fix Python reproduction | **1 passed, 2 failed**: dangling PCM byte accepted and samples retained on inference failure. `python-before.txt`. |
| Final Python suite | **11 passed**, 2.511 seconds: `python-after.txt`. Malformed/truncated/oversized WAVs, 48 kHz resampling, short stereo input, browser-origin rejection, bounded queue, failure cleanup/recovery and real cached-engine silence. |
| Real Whisper silence | Two concurrent generated-silence requests returned distinct empty confirmed Turkish results, reported inference/queue latency **0.003 / 0.006 seconds**. Additional 50 ms and 17-second generated-silence inputs stayed empty. These are **not speech-accuracy or microphone-latency measurements**. |
| Offline startup script | Cached Small model started with `HF_HUB_OFFLINE=1` and `TRANSFORMERS_OFFLINE=1`; `/health` reported Small / tr / CPU INT8. `offline-startup.log`, `offline-health.json`. Existing port 8765 was occupied and left untouched, so the isolated startup check used temporary port **18765**. Production defaults on both PCs remain 8765. |
| Environment | Python **3.12.3** locally; `pip check`: no broken requirements. Existing pinned requirements unchanged. Fresh installation/download on another machine was not performed. |
| Scope protection | `protected-after.json`: of 92 pre-recorded files, only the two intended Unity speech files changed. Backend evaluator/rubric/API, existing gameplay sources, Task 7/Phase A build assemblies and Phase A/B reports stayed unchanged. |

PowerShell's redirected native stderr adds `NativeCommandError` formatting to the unittest logs; the actual unittest summaries above are the recorded pass/fail results. The simulated failure deliberately prints `STT failed: RuntimeError`; it is expected test evidence, not an unhandled production failure.

To reproduce focused checks:

```powershell
& .\Temp\Task4\venv\Scripts\python.exe -m unittest discover -s Tools/SpeechToText -p 'test*.py' -v
```

Unity menu: **Tools > Political Mayhem > Task 7.5 Phase C > Run focused checks**. Batch `RallySttReliabilityChecks.RunChecks` also invokes the existing Task 1–7/Phase A chain. Tests use synthetic word timestamps/buffers and generated silence; they never activate a physical microphone or save WAVs.

## Clean builds

Built with Unity **6000.3.9f1** in the existing isolated project, without smoke drivers:

- Development: `Builds/Task7_5PhaseC/PoliticiansNeverLie.exe`
- Release: `Builds/Task7_5PhaseCRelease/PoliticiansNeverLie.exe`

Distribute each complete folder. Development exposes the existing transcript/error debug UI; Release retains its existing recording cue. The new checks are Editor-only and excluded from player assemblies. Binary checks found no `RallyTurnSmokeProbe`, `RallyCampaignSmokeProbe`, `RallyCityReadySmokeProbe` or `RallySttReliabilityChecks` type in either gameplay assembly. `build-artifacts.json` contains hashes; `build-development.log` and `build-release.log` contain build/check evidence. Burst `DoNotShip` artifacts remain outside the copied deliverable folders. Prior verified builds were not overwritten.

Both new builds also completed headless startup observations of **118.8 / 118.9 seconds** with `-rallyNoMicrophone`, without logged managed exceptions/errors (`startup-results.json`). This checks startup only, not a physical microphone, visible UI, real speech or multiplayer session. All test-owned players and the temporary port-18765 service were stopped afterward; the pre-existing service on 8765 was preserved. `source-parity.json` confirms 84 Game source/metadata files match the isolated build project. `git diff --check` passed, with existing line-ending warnings only.

## Second Windows PC and manual verification

Use [the concise second-PC setup guide](Tools/SpeechToText/SECOND_PC_SETUP.md): Python 3.12, pinned dependencies, initial online model download, subsequent cached/offline startup, and one independent localhost:8765 service per PC. Restart your existing STT service when adopting this code; the already-running 8765 process was deliberately not replaced during testing.

Manual tests still required on matching Phase C builds:

1. Start each local service and select the intended independent microphone/headset. Wait for each **MIC LIVE** cue, then say a distinct opening, such as “Merhaba, bugün mikrofonu deniyorum.” Verify the actual first word rather than assuming it appears.
2. Speak across 15/30/45-second boundaries, including “İstanbul”, “eğitim”, “ulaşım” and an intentional “evet evet”. Compare the actual development transcripts for lost/duplicated words and punctuation. Do not substitute the suggested input for observed output.
3. End a speech early after a short phrase, repeat just before/after an interval boundary, and test the normal full window. Confirm final words, correct ordering, no post-end audio and a clean new capture after role changes. Include a silent turn and a very short utterance; silence must not invent political speech.
4. Have both players speak different phrases simultaneously on separate PCs. Confirm no transcript mixing and correct session/city/turn/role attribution through the existing host boundary. This is not established by the same-machine silence tests.
5. Unplug/deny the microphone, stop/restart STT, and leave/disconnect while capture or recognition is pending. Expect explicit errors and unchanged gameplay timers; verify buffers/device/request cleanup and that no old result enters the next turn. Restore the service for a later window; do not expect automatic recovery of a failed current stream.
6. Record observed text, STT latency and errors in notes, **without saving raw audio**. Repeat under normal Host Ollama load to assess real CPU contention within existing receipt deadlines.

## Limitations and stopping point

Word timestamps and Whisper recognition remain approximate. Overlap matching can still miss a duplicate if the model changes the word or shifts its timestamps out of overlap; it cannot recover a word the recognizer never emitted. The changes preserve recognized lexical tokens rather than reconstructing supposed speech. Generated silence and synthetic boundaries do not establish a Turkish word-error rate or prove removal of first-word clipping on hardware.

No physical microphone test was performed in Phase C. The user's earlier report of successful Unity microphone flow is historical evidence only. No new two-computer/WAN rally, full AI campaign or second-PC fresh installation was run. The VAD settings were left unchanged because no retained real recording demonstrated a safe accuracy improvement. Owned decoded/managed buffers are cleared; this is not a claim of forensic erasure of all Python/native-library temporary copies. No audio or transcript persistence was added.

`llama3.1:8b`, scoring rubric/API, Photon Host authority, private finances/votes, Ready gates, Overall formulas and critical 20-second AI timeout are unchanged. Phase B semantic limitations remain deferred. No Phase D/E/Task 8, unrelated refactor, commit or push was performed. Phase C ends with the passing automated checks and the explicit manual limitations above.
