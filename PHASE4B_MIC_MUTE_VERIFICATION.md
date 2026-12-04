# Phase 4B — Microphone mute / unmute verification

2026-12-04. **Automated/local verification complete. Physical two-PC microphone/speaker acceptance and native mouse/Tab acceptance remain manual.** Only the authorized microphone control was implemented. No commit, merge or push.

## Exact source baseline and isolation

- Baseline: `D:/PNL_Distribution/Phase4A_Overall/Host` and `Client`, with the matching `Source/PHASE4A_OVERALL_VERIFICATION.md` read in full.
- Original game DLL SHA256: `2c410b17963aa628f92a095046b7e1b3c90639456526a36231a12f7b1b3c2900` on both packages.
- Git base `32f670678e2cc277e714c5ce43338410faf38396`, **plus the complete verified Phase4A uncommitted overlay**; the bare commit is not the working baseline.
- New worktree `D:/PNL_Distribution/Phase4B_MicMute/Source`, branch `revision/phase4b-mic-mute`. All 4,805 baseline source files matched byte-for-byte before implementation (143 overlay entries).
- Final preservation: 4,798 existing files identical, seven explicitly scoped existing files changed. Original Phase4A source and complete Host/Client package manifests remain intact. Previous packages/builds and academic releases were not overwritten.
- Importer-only changes to six orphan PDB `.meta` files and ShaderGraphSettings serialization were restored to baseline bytes after builds. No third-party art modification.

## Behavior and audio routing

The lower-right HUD has a **44 × 32 logical-pixel** microphone button, inside the existing status/footer area. It is teal with a white mic when unmuted, coral-red with a struck-through mic when muted. The existing status line says `Mikrofon kapalı · Ses ve konuşma kaydı susturuldu`. Tooltip names the current state/action. No new panel, global Windows setting, push-to-talk or automatic muting was added.

Use **Tab** to unlock the cursor, click once to mute, click again to unmute. The icon remains visible in FPS mode but the button obeys the existing input-capture and modal guards. Timer, role/city, PartyCredits, advisor and other controls retain their positions. The first status row reserves the icon's space; the second button row is unchanged.

`RallyMicrophone` owns a local `MicrophoneRoutingGate`. Its single mute state is used by both STT and the existing shared-clip `RallyVoice` reader. The existing finale-only `BalconyVoice` recorder checks the same state. Normal phase transitions still decide when the device opens/closes; **mute itself never calls Microphone.Start/End, destroys a recorder, ends a speech or resets a timer**.

- Voice: mute prevents new frames at the capture reader and sender. Both toggle edges discard unsent local frame scratch/cursor backlog. A tiny reliable, authenticated presentation marker shares the audio sequence; the peer clears its jitter buffer and rejects older/in-flight frames. Control markers remain valid after transport delay within the same epoch; newer sequence/epoch wins. Remote playback and the shared Voice mixer remain active, so the muting player can still hear their opponent. Stage PA and the Phase3 distance/band-pass formulas are unchanged.
- STT: muted sample intervals are zeroed **before WAV encoding/upload**, retaining the original wall-clock coordinates, 15-second boundaries and overlap context. No muted physical samples reach Whisper. A wholly muted interval yields a null WAV and an empty ordered ledger part, with **no STT HTTP request**. Partly permitted speech retains only allowed audio; it is not rewritten or time-compressed.
- Previously permitted speech may still finish STT after mute, including an already-running request: it is valid pre-mute speech, not muted audio. Completed permitted transcript text is not deleted. Muting is not a retroactive transcript eraser.
- Network audio already heard cannot be recalled. Audio already delivered to an OS/DSP buffer can have a small tail; the remote jitter queue is flushed when the reliable mute marker arrives. Physical end-to-end mute latency was not measured.
- Unmute starts voice at the current hardware cursor. If polling that cursor throws, unmute fails closed instead of permitting stale samples. STT excludes the entire muted interval. Existing job/clip cleanup still clears in-memory buffers at role/turn/session boundaries; no raw audio is persisted.
- Mute persists through role/city/finale transitions. Session teardown/new match resets it to unmuted. No authoritative PlayerRef, voting, scoring or finance field is added/changed.

## Automated results

| Check | Actual result / evidence |
|---|---|
| Unity compile and clean builds | PASS, `evidence/unity-deliverables.log`, exit 0; clean Development and Release |
| Backend and advisor regressions | **186/186 PASS**, `evidence/backend/*.trx`; all Phase4A tests retained |
| Local STT regressions | **11/11 PASS** in 5.830 s; `evidence/stt-tests.txt`; real local Whisper Small CPU INT8 generated silence/malformed/recovery, no physical mic |
| Routing mask tests | **1,392,088 sample-frame assertions**, 1,000 deterministic patterns, stereo channels, interval/overlap boundaries, repeated same-state setter, role/window persistence, fresh-session reset |
| UI bounds | 1920×1080 and 1366×768; icon within footer, no overlap with any main card/content/assistant; ≥44×34 physical click target at these resolutions |
| New two-process mute fixture | PASS both peers, `multiplayer-cd235b6c28824b5f87108ae7fe881997`; independent Host/Client mute, both muted, unmute resumes, old cursor discarded, receiver buffer empty while peer muted, simultaneous filtered STT |
| Partial transcript / barrier | Two ordered permitted STT segments per role; controlled final scores through existing atomic completion; no timer reset; Ready review reached |
| Entirely muted speech | Actual production empty final path, after role swap and early End Speech; no WAV/HTTP, no AI requests, no fabricated score, no extra Overall sample, summary reachable |
| Disconnect/new match | Both peers return to a fresh lobby, unmuted by default; no recorder/voice/Runner leak; disconnect still cancels |
| Existing two-process VoiceFix/Phase3 | PASS `multiplayer-b647ea2f85c246f19ab8646f900f0856`; stage/counter both directions, near/mid/far mixer output, smoothing, stale/duplicate/self rejection, STT failure preserves voice, lost-ACK recovery and reconnect |
| Three-city actual Fusion campaign | PASS both peers, `campaign-campaign-485f2cc4ed694272aab3ec7c92b2db8f`; six stages, nine Ready gates, three immutable city snapshots/345,000 voters, equal-average Overall, spending/elections, balcony, warehouse, MatchComplete |
| Mute through campaign/finale | Campaign fixture kept mute across cities; actual balcony and warehouse sender calls rejected while muted; unchanged state/winner/finance fingerprint through finale |
| Portable service lifecycle | PASS `evidence/service-tests.txt`: real offline STT, authenticated real backend startup, compatible reuse, foreign-key/occupied-port rejection, retry, Client-only STT, owned child cleanup |
| Clean package startup | PASS restricted PATH and Turkish/space Client path; offline STT health, parent-exit cleanup; `evidence/packaging/clean-startup/results.txt` |
| Compiled isolation | 1,381 identical production methods between final diagnostic probe and clean Development; test-only methods removed. Only authorized local audio/HUD methods differ from Phase4A Release |
| Package safety | 6,158 files scanned; no unexplained key patterns, source/PDB/test drivers, Ollama or local LLM. Client has no backend. All runtime bytes equal Phase4A |

The full campaign used explicitly **SIMULATED** scores and accelerated transitions, not a real paid OpenAI campaign. Backend models/prompts/provider/advisor source and packaged backend bytes are unchanged; no new paid inference was necessary for this microphone-only change. The 186 tests cover the existing OpenAI/assistant contracts; they do not establish new real-API semantic accuracy.

The two-process audio fixture sends synthetic 440/660 Hz tones through actual Fusion transport. Its HTTP STT fixture returns controlled Turkish words; this is not a claim that Whisper transcribed tones. WAV measurements confirm masked windows are all zero (approximately nine seconds in each first 16-second overlapped chunk, then approximately two seconds in each final chunk). Fully muted turn adds **zero** further STT uploads. Only measurements and screenshots are saved, never WAV/PCM files.

Preserved voice regression example: 2.28 m / 7.91 m / 19.90 m counter voice gains approximately `.2812 / .05724 / .01167`, with real nonzero post-mixer output at each distance. Each peer sent/received about **199 frames per 20-second turn**, local capped rendering approximately **59–60 FPS**. These are one-PC capped observations, not performance headroom or physical two-PC/audio acceptance.

The final public campaign Overall matched both peers: first `[65.6666641,0,0,0,0,0]`, second six axes `65.3333359`, valid count3 each. Phase4A specialization, immutable snapshots, phone costs, NPC data, 30-second speeches, two slots/city, two STT segments/role, 120-second invalidation and 60 FPS remain unchanged. Compiled bounds are in `evidence/packaging/compiled-package-checks.json`.

## Visible UI evidence

Actual non-batchmode Unity render captures, not mockups. Inspected enabled/muted controls and layout at both sizes. Physical microphone disabled; capture cues in the fixture are explicitly simulated. Development build watermark/Debug button are expected and excluded by the existing Release guards.

![1920×1080 Host — muted](../evidence/multiplayer-cd235b6c28824b5f87108ae7fe881997/host-mute-3.png)

![1366×768 Client — muted](../evidence/multiplayer-cd235b6c28824b5f87108ae7fe881997/client-mute-7.png)

![1920×1080 Host — enabled](../evidence/multiplayer-cd235b6c28824b5f87108ae7fe881997/host-resumed.png)

![1366×768 Client — enabled](../evidence/multiplayer-cd235b6c28824b5f87108ae7fe881997/client-resumed.png)

All eight original captures and exact dimensions are listed in `evidence/ui-evidence.json`. Real OS mouse clicks/keyboard focus could not be automated: the Computer Use Windows native pipe returned `os error 2` on repeated initialization attempts. Button input uses Unity's existing GUI.Button and Tab/modal capture guards; physical click/keyboard usability is specifically listed below rather than claimed passed.

## Verification corrections

1. Initial test helper inherited a UTF-8 BOM through the wrong Windows text decoder. Corrected test/helper encoding before running it; no production changes.
2. First visible screenshot exposed a `GUILayoutUtility.GetLastRect` warning: the new fixed-rectangle icon used a GUILayout hover helper. Replaced only this icon's feedback with its known rectangle. Final visible run has no such warning; existing buttons unchanged.
3. An intermittent **test-only** wait was traced to forcing `FirstSpeaker=Host` without updating `CityFirstSpeakers[city]`. When the original random first player was Client, owner-history role validation correctly rejected the fixture's inconsistent result. Gameplay had reached RallyComplete; the fixture was waiting for a rejected view. Corrected both deterministic fixture fields and added a mapping assertion. Did not weaken privacy or alter production match logic. Failed/diagnostic runs are retained, including `multiplayer-00d34950b4994052a59798a76c604d94` and the stopped diagnostic `multiplayer-04530656b78442e88e78f83610b7e99a`. The final corrected run passes both peers through fresh-session cleanup.
4. Inherited Unity import warnings about existing Fusion settings and the existing service-test CS9107 warning remain nonfatal; settings hashes and final successful build exits checked. No unrelated warning cleanup.

## Changed files

Production edits:

- `Assets/Game/Scripts/Speech/RallyMicrophone.cs`: shared local mute state, voice cursor flush, STT mask/no-upload empty jobs, session reset.
- New `Assets/Game/Scripts/Speech/MicrophoneRoutingGate.cs` (+meta): local interval mask with original sample-time coordinates.
- `Assets/Game/Scripts/Networking/RallyVoice.cs`: sender guard, sequenced mute marker and receiver jitter clearing; attenuation/mixer formulas untouched.
- `Assets/Game/Scripts/Networking/BalconyVoice.cs`: same local gate for existing finale capture/transport; no STT or gameplay change.
- `Assets/Game/Scripts/Networking/FusionLauncher.cs`: mute reset during session cleanup.
- `Assets/Game/Scripts/Networking/FusionLauncher.UI.cs`: draw icon, muted status and reserved footer space.
- New `Assets/Game/Scripts/Networking/FusionLauncher.MicrophoneUI.cs` (+meta): cached lightweight icons, existing theme/Tab/modal/click rules.

Verification/build only:

- `Assets/Game/Editor/RevisionPhase1Checks.cs`: build identification `Phase4B.MicMute.1`.
- New `Assets/Game/Editor/Phase4BChecks.cs` (+meta).
- `Tools/Verification/RevisionCampaignSmokeProbe.cs`: city/finale mute-persistence assertions.
- New `Tools/Verification/MicrophoneMuteSmokeProbe.cs`, `Mute-SttFixture.py`, `Run-MicrophoneMuteSmoke.ps1`, `Run-Phase4BCampaign.ps1`.
- New Phase4B assemble/audit/compiled-check/startup helpers under `Tools/Deployment`.
- This report. Temporary driver copies were moved out of Assets; compiled deliverables contain none.

All backend, model/prompt/RAG, advisor, voting/formula, Ready/state-machine, art and crowd/audio asset files remain byte-identical. The service compatibility contract deliberately remains **Phase4A.Overall.1**, because its API/rules have not changed; the game/package label is **Phase4B.MicMute.1**.

## Packages and startup

| Output | Exact location |
|---|---|
| Portable Host | `D:\PNL_Distribution\Phase4B_MicMute\Host` |
| Portable Client | `D:\PNL_Distribution\Phase4B_MicMute\Client` |
| Clean Development | `D:\PNL_Distribution\Phase4B_MicMute\Development` |
| Clean Release | `D:\PNL_Distribution\Phase4B_MicMute\Release` |
| Matching source/report | `D:\PNL_Distribution\Phase4B_MicMute\Source\PHASE4B_MIC_MUTE_VERIFICATION.md` |

Host: 3,257 files, 1,147,249,939 bytes. Client: 2,901 files, 1,039,228,095 bytes.

Release/Host/Client game DLL SHA256: `cf2035df4ca87abbf37d49091d3e7f2171b07354f0dd5c8a36c74e7f859ea0ed`.

Keep each complete folder intact and launch `PoliticiansNeverLie.exe`. Use this version on both PCs. Host creates the room; Client joins. Host retains its secure Windows-user `OPENAI_API_KEY` configuration and internet access. Client needs no API key, Unity, Ollama or system Python/.NET. Each PC runs its own localhost:8765 Whisper; only Host runs localhost:5166 PoliticalAI. No key is included in either package. Original packages remain untouched.

## Manual two-PC acceptance still required

1. Start the two complete packages with headphones. At 1920×1080 and 1366×768, verify the icon is visible, correctly colored and does not cover End Speech, timer, credits, advisor or footer controls.
2. Tab into interactive mode; click the mic once (red/off), again (teal/on). Confirm hover/focus feedback and that Tab back to FPS restores camera/movement. Clicking while captured or behind a transcript modal must not trigger mute/Ready/End Speech accidentally.
3. Host as stage: speak, mute while speaking, continue talking while muted, then unmute and say a different sentence. Client should stop hearing Host after transport/output buffering, then hear only new speech on resume. Review exact transcript: permitted earlier/later speech may remain; muted words must not appear.
4. Repeat with Client as stage and Host as counter; then reverse roles. Test near/far counter audibility and normal stage PA. Muting oneself must not mute received stage voice, crowd or other effects.
5. Both mute for the whole 30-second speech; also try early End Speech and a short permitted opening followed by mute. Timers and Ready barriers must advance normally with unscored empty/silent speech, no invented scores/donations or extra Overall sample.
6. Keep mute across speech review and the next city. Unmute mid-speech and verify microphone/STT recovery without device churn or echo. Inspect history ordering and valid scores; retain Phase4A arithmetic/bonus behavior.
7. Test balcony winner-only and warehouse duplex voice, mute/unmute, finale and return-to-menu. Disconnect during speech; reconnect/start a new match: icon defaults unmuted, no residual audio/transcript or duplicate recorder.
8. External service/network failure behavior remains the existing one. No new real-API scoring campaign, physical mic/speaker or real two-machine latency claim is made here.

No known failing automated production check remains after the fixture correction. Native input acceptance, hardware mute tail/latency, real speech recognition quality and two-PC audibility are the remaining limitations.

## Reproduction

- `dotnet test Backend/PoliticalAI/Tests/PoliticalAI.Tests.csproj`.
- Run the 11 `Tools/SpeechToText/test_*.py` tests using the package's Python with `PYTHONDONTWRITEBYTECODE=1`, `HF_HUB_OFFLINE=1`, `PNL_STT_MODEL` pointing at its model directory.
- Unity batchmode `-executeMethod Phase4BChecks.Verify`; clean builds use `Phase4BChecks.Deliverables -revisionOutput <NEW output>` and protect existing executables.
- In an isolated verification copy only, temporarily include the three named SmokeProbe source drivers, build `Phase4BChecks.Probe`, then use `Run-MicrophoneMuteSmoke.ps1 -Build <probe> -Output <new evidence>` and the preserved voice/campaign helpers. Remove those copies before deliverables. Controlled scores/audio are clearly labeled; no physical recording.
- Packaging/IL/startup safety evidence and complete manifests are under `evidence/packaging`; source and runtime preservation are recorded separately. Do not rerun paid inference or overwrite earlier packages for this check.
