# Phase A — multiplayer rally voice fix

Date: 2026-11-30. Version: **VoiceFix.1**. Scope: rally voice only.

## Root cause and audit

The previous source had no rally voice transport. `RallyMicrophone` captured both rally roles for local STT, but did not send playable audio to the other peer. The only existing transport, `BalconyVoice`, was gated by `FinaleVoiceOpen`: winner-only balcony speech and duplex warehouse voice. `FusionLauncher.OnReliableDataReceived` forwarded packets only to that component. Consequently, the counterpropagandist had no network playback path during a rally; neither did the stage speaker. The intended rally amplification was not an implemented rally transport.

The checked-in `Phase4Mixer` did not contain a muted/solo Voice group or an attenuating snapshot. This was not a mixer-mute defect. Existing Master/Voice user volume controls are still honored; deliberately setting either to zero still mutes voice.

During implementation, sustained testing found a second issue: uncompressed 16-bit/16 kHz audio delivered about 7.8 of the required 10 packets/second through the existing reliable channel. Increasing the outstanding-packet window alone did not fix it. This was measured at about 59.7 rendered FPS, not inferred from poor frame rate.

## Implementation

- Added `Assets/Game/Scripts/Networking/RallyVoice.cs`: rally-only duplex transport, one remote playback source per peer, authenticated other-player routing, turn epoch and runner checks, stale/duplicate/malformed packet rejection, bounded buffering and acknowledgements with expiry. No local-monitoring source or audio gameplay RPC was added.
- Both roles read the **same existing hardware microphone clip** through a separate read cursor in `RallyMicrophone`. There is no second `Microphone.Start` for rally voice. STT segmentation, original samples, WAV upload, model and transcript attribution are retained.
- Voice packets use 16 kHz mono, 100 ms frames, standard 8-bit mu-law companding: 1,600 bytes/frame, 16 KB/s per speaking peer before transport overhead. STT still uses the original full-quality microphone samples. Non-finite input becomes silence. No raw audio is persisted.
- A 200 ms startup prebuffer and bounded 500 ms receive ring handle ordinary jitter. Old capture backlog is discarded after a stall rather than replayed much later. Four outstanding packets are allowed; acknowledgements older than 750 ms expire so missing acknowledgements cannot permanently mute a turn. Packets older than one simulation second are discarded.
- Remote stage speech uses non-spatial playback at full voice gain across the rally. Remote counter speech is positioned at the remote avatar's head, with directional panning, explicit distance gain and a gentle low-pass filter. Unity's separate distance rolloff is held constant to avoid applying attenuation twice.
- Counter gain is `0.32 + 0.68 / (1 + (clamp(distance - 2, 0, 100) / 9)^2)`. Near gain is 1; approximately 20 m gives 0.46 and 30 m gives 0.384. Gain never falls below 0.32. Low-pass cutoff moves from 16 kHz near to 3.5 kHz at 30 m. These are voice presentation settings, independent of the unchanged **6 m NPC influence radius**.
- `PresentationAudio.BindVoice` accepts an optional distance multiplier. Existing finale calls retain the default multiplier of 1. Voice is routed to the existing Voice mixer group at highest source priority.
- STT recognition failure still marks the transcript failed, but keeps the shared microphone open while rally speech is authorized. It no longer unnecessarily kills voice. Microphone/device failure still closes capture. Turn end, cancellation, role changes and session teardown clear voice buffers and destroy playback objects.
- `FusionLauncher` creates/routes/cleans up the new component. `RallyBuildInfo` identifies the build as VoiceFix.1.

`BalconyVoice`, MatchController and its election/finale partials, NetworkProjectConfig, scoring/backend, mixer assets, audio clips, UI, voting and NPC influence code were not changed. Election-room/runoff voice gating was not expanded: the pre-existing source does not provide general live voice there. This task adds rally voice and preserves the existing balcony/warehouse rules; it does not claim an existing election-room conversation capability that the source lacks.

## Automated evidence

All test audio was generated in memory; no physical microphone was opened. Two visible Windows player processes used real Fusion Host/Client connections, with Host at 1920x1080 and Client at 1366x768, on the local RTX 3070 system. Master/Voice were set to 1 inside the temporary fixture, with other audio categories suppressed only in fixture memory. No user volume preference was overwritten.

Final passing voice evidence:
`D:\PNL_Distribution\VoiceFix\evidence\multiplayer-ede9dc852f49441dadc85fad753b0c56`

The fixture creates a synthetic microphone AudioClip, lets production voice read it, and sends an actual production STT WAV request to a controlled loopback HTTP responder. It verifies the confirmed transcript `Kontrollü ses.` through production assembly/submission. This proves concurrent capture-buffer use and HTTP/transcript integration, **not real Whisper recognition accuracy or physical microphone compatibility**.

| Direction / remote role | Near gain | Far gain (~20 m) | Far post-mixer peak | Sent / received at 20 s |
|---|---:|---:|---:|---:|
| Client → Host, counter | 0.9995 | 0.4578 | 0.03421 | 199 / 199 |
| Host → Client, stage | 1.0000 | 1.0000 | 0.05654 | 199 / 199 |
| Client → Host, stage after swap | 1.0000 | 1.0000 | 0.05654 | 199 / 199 |
| Host → Client, counter after swap | 0.9993 | 0.4573 | 0.03419 | 199 / 198 |

The one-packet difference is the in-flight snapshot at the sampling boundary. Expected production is approximately 200 frames/20 s. Counter far cutoff was about 8.0 kHz versus 15.9 kHz near. Stage low-pass was disabled. Peaks are normalized synthetic-tone measurements, not speech intelligibility ratings or acoustic loudness measurements. Observed rendered rates were 59.75–59.90 FPS at the fixture's 60 FPS cap; no performance headroom claim is made.

Comparison: the uncompressed diagnostic run sent 158/received 155 frames in 20 s despite a four-packet window (`multiplayer-37810ae07e1f4091b03bbbaa45aa13a7`). Encoded transport delivered 198–199/20 s with typically one packet outstanding. Only the network voice copy is companded.

Passing focused checks:

- Both send directions and both roles, simultaneous sending, near/far source and post-mixer output, correct spatial mode/filter/bus and non-muted playback.
- Stale turn, duplicate sequence, malformed payload and Host self-sender rejection; one remote source and no local echo playback path.
- Simultaneous STT request/confirmed transcript; continued voice after a controlled recognition failure; expired acknowledgement recovery.
- Role transition stops old playback; natural role swap starts a fresh epoch.
- Client disconnect still cancels on Host; capture/playback cleanup; return and fresh two-peer lobby with no stale voice, no capture and exactly one Runner per process.
- Codec round-trip for 65,535 signed sample values with less than 0.021 full-scale absolute error; silence/non-finite behavior; framing and sequence/age bounds; 601 monotonic/nonzero attenuation samples; prebuffer, decode, overflow and clear tests.

Initial fixture-only failures were corrected: an overly strict far-cutoff expectation, a quoted Python path, and a cancellation assertion evaluated before Unity LateUpdate cleanup. The actual sustained-rate failure was separately fixed with the reduced payload; its acceptance threshold was not relaxed.

Existing finale regression evidence:
`D:\PNL_Distribution\VoiceFix\evidence\finale\integrated-manual-7acb91d4e734414a97d635bb2e11066f`

Both peers passed balcony placement/roles, early transition, warehouse duplex test packets, winner-only interaction, one shot/fall, grounded held pose, unchanged protected results/finances, MatchComplete, menu cleanup and a new lobby. This fixture is automated despite its historical `manual` mode name. It ran on the new rally transport probe before the rally-only codec change; finale code is unchanged. It is not physical two-PC acceptance or a sustained finale-voice quality test.

Clean-build verification uses `RallyVoiceChecks.Deliverables`, which runs the existing `OneClickBuild.Verify` chain: Task 1–9B deterministic checks, campaign/Ready/120-second invalidation/30-second review, transcript privacy, immutable vote results, phone spending, UI, audio/animation and warehouse fall checks. No real Ollama campaign was repeated.

Build/test logs: `D:\PNL_Distribution\VoiceFix\evidence\deliverables-build.log` and `clean-binary-checks.txt`. Focused probe screenshots are alongside each peer's result log. Temporary drivers exist only under `Tools/Verification` and isolated probe builds; they are removed from the isolated Unity project before deliverable compilation.

## Deliverables and reproduction

- Development: `D:\PNL_Distribution\VoiceFix\Development\PoliticiansNeverLie.exe`
- Release: `D:\PNL_Distribution\VoiceFix\Release\PoliticiansNeverLie.exe`
- Build version: `VoiceFix.1`; Unity 6000.3.9f1, Windows x64.
- Both clean builds succeeded, Unity exit 0: Development build step 26.30 s, Release 18.83 s. After archiving Unity's generated DoNotShip symbol folders under `evidence/symbols`, the deliverables contain 311 files / 231.3 MiB and 191 files / 166.8 MiB respectively. Previous artifacts were not deleted.
- Compiled-binary inspection passed for both: no temporary smoke drivers, editor check types or profiling wrappers; production voice/finale systems retained; 6 m NPC radius and existing gameplay timing constants unchanged. Release diagnostic bodies remain compiled out.
- `Assembly-CSharp.dll` SHA256: Development `03BF1F1F1368024917AE45275C8159DC647A33DE811D3FBA87EDF3D9F3C2ADD7`; Release `6AEE8C2A38269BBF759D841F1D59E4E823FC249CEB0959A4CDF8F1D289D41A45`.
- Production/test source: `RallyVoice.cs`, `RallyMicrophone.cs`, `FusionLauncher.cs`, `PresentationAudio.cs`, `RallyBuildInfo.cs`; editor checks in `RallyVoiceChecks.cs`.
- Reusable fixtures: `Tools/Verification/RallyVoiceSmokeProbe.cs`, `Run-RallyVoiceSmoke.ps1`, `Voice-SttFixture.py`, `Verify-RallyVoiceArtifacts.ps1`. The existing warehouse launcher gained optional executable/output arguments only.

For an isolated probe, add RallyVoiceSmokeProbe to the disposable Unity clone, invoke `RallyVoiceChecks.Probe -voiceOutput <new folder>`, then run `Run-RallyVoiceSmoke.ps1 -Build <new folder>/Probe`. The harness launches the controlled STT server on localhost:28769 and shuts down only its own server/player processes. For deliverables, remove all temporary probes first and invoke `RallyVoiceChecks.Deliverables -voiceOutput <new folder>`. Existing output executables are protected against overwrite. Run `Verify-RallyVoiceArtifacts.ps1 -BuildRoot <new folder>` afterward.

Previous builds and the large One-Click Host/Client distributions are preserved. They have **not** been rebuilt or silently patched and still contain their previous game binaries. The new outputs are complete Unity game builds, not new portable service packages. Both peers must use the same VoiceFix.1 payload.

## Manual two-PC acceptance — NOT PERFORMED

1. Preserve the existing Host/Client packages. Make test copies on the respective PCs. In each copy replace the complete Unity game payload with the contents of the new **Release** folder (EXE, Data, MonoBleedingEdge, UnityPlayer and associated shipped files), while retaining the existing runtime/services, deployment configuration and launcher files. Do not copy only Assembly-CSharp.dll and do not mix old/new game payload files. Alternatively run the clean build with the existing local services started separately.
2. Keep STT local on each PC at localhost:8765; keep PoliticalAI/Ollama on the designated Host exactly as before. Use the normal one-click launcher in the test copies. No service configuration/model change is required. Allow Windows microphone access; select the intended physical input/output. Use headphones initially to avoid acoustic feedback. In AUDIO SETTINGS set Master and Voice above zero; use comfortable listening levels. Check the Windows per-app mixer too.
3. Host and Client join the same room with distinct names and Ready normally. Wait for MIC LIVE. Host as stage speaker speaks while Client listens at near and far rally positions: voice should remain clearly audible without distance loss. Both should see their own confirmed Turkish STT transcript when speaking.
4. Client counterpropagandist speaks at about 2 m, 6 m, 20 m and the far playable edge. Host should hear clear near voice and quieter/slightly muffled but still audible far voice, with directional panning. NPC influence must still stop outside its existing 6 m rule; player audibility must not stop there. Speak simultaneously to confirm both streams/STT coexist without a microphone-device conflict.
5. Use authorized End Speech, wait through the existing review, then swap roles. Repeat: Client stage → Host and Host counter → Client at near/far distances. Check that neither hears their own delayed voice, there are no duplicate streams, and old-turn audio does not leak into review/new turns. Also let a normal speech timeout occur.
6. On a disposable test match, interrupt the local STT service during active speech. Voice should continue if the physical microphone remains available, while the existing transcription failure handling remains visible. Restore the service before the next match. Separately test microphone disconnection: an actual device failure cannot produce voice and should not be mistaken for a network mute.
7. Disconnect Client during a rally and verify Host cancellation and audio cleanup. In a fresh match test Host loss from Client's perspective. Return/rejoin and complete another speech in each direction; confirm no duplicate Runner, stale audio, stuck mute or competing microphone capture.
8. At the existing finale, confirm winner-only balcony voice and warehouse duplex behavior, then MatchComplete/menu cleanup. Check election/phone flow remains unchanged. Do not interpret this fix as adding new election-room voice rules.

Record hardware, input/output device, direction/role, distance, volume settings, whether local STT succeeded, perceptual delay/dropouts and pass/fail for each step. Actual physical two-PC speech intelligibility, output routing, feedback and device-specific initialization remain unverified until this checklist is performed.

## Remaining limits

- Fusion reliable transport can still suffer head-of-line delay on impaired networks. Buffer/drop/ACK limits prevent application backlog and permanent ACK mute; they do not guarantee studio-quality voice over packet loss. No WAN impairment soak or acoustic echo cancellation was added.
- Microphone unplug/permission failures require the existing device/next-capture recovery path; network recovery cannot manufacture missing input. STT service failure is distinguished from microphone failure.
- Stage full gain and counter gain floor ensure the application does not distance-mute normal rally positions. They cannot override zero user volume, OS device routing, very low microphone input or external audio mixing.
- The final physical two-PC acceptance and subjective voice-quality check remain manual. No gameplay, UI, scoring, AI model, timings, election rules or deployment-package rebuild is included. No commit or push.
