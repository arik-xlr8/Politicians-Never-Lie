# Task 9A ? Match victory and balcony speech

Verified 2026-11-29, Unity 6000.3.9f1, Windows x64, version **9A.1**.

Task 9A implements the city-majority winner announcement, a synchronized balcony microphone speech and the `WarehouseFinalPending` boundary. No warehouse finale, cinematic polish, service packaging, model/rubric change, commit or push is included. Physical microphone/speaker and separate-PC acceptance remain manual.

## Approved rules and implementation

Read `Political_Mayhem_Final_Gameplay_Spec.md`, root-level `Politicians_Never_Lie_Guncel_Gameplay_Spec_2026-11-29.md`, `GAMEPLAY_SPEC_COMPLIANCE_AUDIT.md` and `TASK8C_VERIFICATION.md`. The later 30-second review, 120-second atomic AI invalidation, player names, four Ready gates and public/private information boundaries remain unchanged.

`ElectionNightComplete` now validates the five finalized records against the Host's retained city identities/populations, verifies exactly one roster PlayerRef winner per city, ballot conservation and the stored tally/winner, then enters an **8-second synchronized VictoryAnnouncement**. Eight seconds is a presentation duration, consistent with the existing result announcement, not a new Ready gate. At least three city wins decides the match; popular votes never participate in winner selection. No finalized result or original snapshot is rewritten.

Both existing network avatars are then teleported by the Host to a simple shared balcony. Their ownership and network IDs remain intact. The new `BalconySpeech` phase has a **60-second Host TickTimer**. Only the authenticated winner may request early completion with the matching balcony epoch. Duplicate, loser and stale requests cannot finish another speech. The ordinary campaign End RPC remains restricted to campaign speech windows.

The local balcony contains 100 visual-only cheering spectators, animated raised arms and quiet synthesized placeholder applause. Animation uses the synchronized speech clock and is independent of microphone audio, silence, words and errors. These spectators have no campaign allegiance, donation or evaluation component. Existing campaign crowd rendering is hidden during the balcony.

On expiry or early completion, audio and recording stop, the timer clears and both peers enter **WarehouseFinalPending**. This is an explicit completed Task 9A boundary: results remain viewable, FPS observation and Leave remain usable; there is no hidden service wait or unfinished coroutine blocking progression. The warehouse itself is intentionally absent. Disconnect/Leave still cancels and clears the match winner, including after this boundary, while historical city records remain intact.

## Microphone and audio transport

The audit and Task 8C report correctly identified that local STT was not peer voice chat. Task 9A adds **balcony-only** microphone capture/playback, without recreating or replacing campaign STT and without extending general campaign/election voice chat.

- Only the local winner opens the selected/default Windows microphone. The existing microphone selection is reused; permission/device/format errors are displayed and never pause or cancel the speech timer.
- `MIC LIVE` appears only after samples arrive. Sample zero is retained during ordinary startup. Speak after the cue; no physical first-word test was performed here.
- Mono 16 kHz PCM16, 100 ms frames, approximately **32 KB/s audio payload** before transport overhead (format calculation, not a measured bandwidth benchmark).
- Audio uses Fusion's dedicated reliable-data API, **not gameplay RPCs**. No HTTP/STT/AI call, transcription, file recording, donation or scoring is performed for balcony audio.
- At most two unacknowledged frames; a bounded 0.5-second playback ring. Old capture backlog is dropped under a stalled connection. Wrong epochs, duplicates, invalid frame sizes, non-winner traffic and stale audio are rejected; discarded validly framed late/duplicate packets are acknowledged so the bounded sender can recover.
- The server authenticates the callback PlayerRef. In the installed Fusion version, Host-to-client reliable-data callbacks report the local recipient; the Client therefore associates that transport with its authenticated Host connection. Both directions were tested. No packet-supplied player name or identity authorizes audio or gameplay.
- All recording clips, playback clips, PCM buffers and pending send bookkeeping are released/cleared on phase exit, disconnect, disable and destruction. No raw audio is saved. The transcript recorder is explicitly stopped and its health polling bypassed throughout victory/balcony/pending phases.

The stream is a minimal two-peer implementation: no external voice dependency, codec, echo cancellation, sophisticated jitter concealment or general voice-chat system. Hardware audibility and adverse-network quality still require the checklist below.

## Focused automated evidence

### Model/editor regression chain ? PASS

`RallyVictoryChecks.RunChecks`, also run by both clean builds:

- All **32** five-city winner permutations, covering 3?2, 4?1, 5?0 and both player directions; popular-vote totals deliberately favor player two regardless of the winning-city assignment.
- Missing winner/records, duplicate network identities/city IDs, unrevealed records and nonconserving totals rejected.
- 60-second balcony constant, Host-targeted source-authenticated End RPC, bounded PCM packet schema, stale/duplicate/malformed audio rejection.
- Existing Task 1?8C chain passes: five-city/Ready/transcript/privacy/Overall/donation rules, 120-second AI and 30-second campaign review, 1,383,120 count-tick samples, 15,360 phone combinations, 2,500 spending samples, 51,005 runoff scores, 1,000 seeded fallback cases and focused STT cases.

Evidence: `Logs/Task9A/verification-final.log` and `Logs/Task9A/clean-builds.log`. These are deterministic fixtures and editor tests, not a fresh full Ollama campaign or semantic-scoring benchmark.

### Actual Fusion two-process checks ? PASS

Windows Host **1920?1080**, Client **1366?768**. Temporary verification-only driver seeds existing snapshot/result types at the completed-election boundary, preserving real Fusion spawning, RPCs, replication, movement ownership, audio transport and cleanup. Microphones are disabled; injected PCM is a generated tone, not captured speech. Timers are accelerated after asserting their initialized tick lengths.

| Case | Result | Evidence directory under `Logs/Task9A/network/` |
|---|---|---|
| Host 3?2; early End twice | Both peers agree; winner has only **114,750** popular votes versus **380,250**; four PCM frames received; duplicate/3-second-old frames rejected; pending then disconnect cancellation | `3-early-24eb40d7949041a3893c6ed91248fb32` |
| Client 4?1; early End twice | Both peers agree (roster tally 1?4); Client audio reaches Host; duplicate/late audio rejected; pending and cleanup | `4-client-ba1ebf81fee640f8946270c9bddf0c65` |
| Host 5?0; expiry | Initial **3,840 ticks at 64 Hz = 60 seconds**; controlled timer expiry enters pending with early flag false | `5-timeout-dd625db460d84cc39095a3bcc2ad8fbf` |
| Disconnect during balcony | Host cancels, winner/timer clear; immutable campaign records retained | `disconnect-442781442c714033ad9ca682ead14184` |

Every listed run passed its runner assertions. The first two use the final runtime source exactly. The expiry/disconnect runs precede only the subsequent late-packet acknowledgement recovery change; their phase/clock/authority code is identical. Initial audio debugging runs are **not** counted as successful acceptance: tracing revealed the Fusion callback-recipient behavior, which was corrected. Temporary trace statements are absent from final source/builds. The initial tests also observed natural 60-second expiry, but failed their overall early/audio expectations and are retained as failed diagnostic evidence.

Additional assertions: byte-identical public winner/result JSON on both peers; five historical city records and original electorates preserved; persistent Overall/history/balances and public audience visuals unchanged; Client retains no Host snapshot/adjusted-result dictionaries or phone ledger; no AI requests/records or STT capture during victory. Existing avatar IDs and input owners survive the transition. Wrong-owner/old-epoch End requests leave the speech active. Authorized duplicate End requests produce one terminal transition. Late audio cannot send after pending, and clips are cleared. Tab/FPS toggling and movement-intent clearing were invoked and asserted through production methods. This is not physical keypress testing.

### Visual checks

Inspected rendered captures at both resolutions, including winner/observer roles, five city rows, Turkish names, countdown, enabled winner-only End Speech, microphone error feedback, and the cheering crowd with panels closed. The initial opaque railing obstructed the view; a thin rail and nearer starting position corrected it. The modern UI, left panels and loading background behavior are retained. No confidential finances or NPC allegiances appear in the new view.

Representative final-source captures:

- `Logs/Task9A/network/3-early-24eb40d7949041a3893c6ed91248fb32/host-crowd-cheering.png`
- `Logs/Task9A/network/4-client-ba1ebf81fee640f8946270c9bddf0c65/client-balcony-ui.png`
- Both folders also contain announcement, FPS and pending captures plus `host/client-result.txt` and matching `host/client-winner.json`.

## Clean builds and preservation

| Configuration | Executable | Files | Bytes | Unity build time |
|---|---|---:|---:|---:|
| Development | `Builds/Task9A/PoliticiansNeverLie.exe` | 309 | 185,923,005 | 14.694 s |
| Release | `Builds/Task9ARelease/PoliticiansNeverLie.exe` | 189 | 118,322,751 | 19.557 s |

Both new folders are version **9A.1**. Transfer the complete folder, not only the EXE. Assembly-CSharp SHA256:

- Development: `fd7eee7be70901f25afdfd3d8da5156ca411d6415657762fa7ba83a786779ac7`
- Release: `1adc57d7e062999f8e3924f250153d828edf98edf249767b7d559ba26e5675aa`

The temporary driver/meta was removed before building. Binary checks exclude smoke probes/Editor checks from both deliverables; Development diagnostics are absent from Release. Embedded timing constants remain AI 120 / review 30 / count 30 / phone 15 / runoff 30, with balcony 60. Every shipped file was hash-compared with its isolated build output. Both clean players passed an **8-second hidden headless startup** check without exception/error/warning matches. Rendered multiplayer evidence uses the verification Development player; a clean Release hardware campaign remains manual.

All **9,943 previously existing build files** remained unchanged in the preservation hash check. All **63 current Assets/Game C# files** match the isolated clean build project; neither project's Assets contains a temporary probe. No temporary audio callback trace is present in the deliverables. Evidence: `Logs/Task9A/build-artifacts.json`, `clean-binary-checks.txt`, `clean-startup-result.txt`, `preservation-check.json`, `source-check.json`, `clean-builds.log`.

## Changed source and reproduction

New runtime files: `MatchController.Victory.cs` (including pure `MatchVictoryRules`), `RallyBalcony.cs`, `BalconyVoice.cs`, `FusionLauncher.VictoryUI.cs`, with Unity metas. Small integration edits append phases/roles, route End Speech and reliable-data callbacks, preserve/position avatars, add HUD labels, hide the campaign crowd, expose the existing microphone selection and stop STT in victory. Build label is 9A.1. Backend/model/rubric, campaign calculations, election counting/spending/runoff rules, finalized results schema and project dependencies are unchanged.

`Assets/Game/Editor/RallyVictoryChecks.cs` provides `RunChecks`, `BuildVerification` and `BuildDeliverables`. Verification sources remain outside game Assets: `Tools/Verification/RallyVictorySmokeProbe.cs` and `Run-VictorySmoke.ps1`. To reproduce, copy only that probe into an isolated project's Assets, build via `BuildVerification`, then run the runner with `-Mode 3-early`, `4-client`, `5-timeout` or `disconnect`. No AI/STT service is needed by these controlled boundary fixtures. Remove the probe/meta before building deliverables; the builder refuses to ship probes. The normal clean game retains real lobby/backend readiness and contains no skip-to-victory control.

## Manual two-PC acceptance checklist

1. Transfer the **entire** `Builds/Task9ARelease` directory through LocalSend. Both PCs must use 9A.1. Client needs neither Unity Hub nor Ollama. Preserve older build folders.
2. For the preceding campaign, keep the existing services: each PC's localhost STT on port 8765; Host only, PoliticalAI loopback 5166 and Ollama `llama3.1:8b`. Do not expose services publicly. No additional service is required for balcony audio.
3. Use headphones to avoid acoustic feedback. Select the intended microphone (Windows default/FIFINE or existing microphone selector), enable Windows microphone permissions and verify the output device.
4. Complete the normal campaign and election. Confirm the five final city winners, names and city-win tally are identical on both computers. A popular-vote lead must never override losing three cities. Verify the short announcement transitions automatically, without a Ready gate.
5. On the balcony, verify the same owned avatars and winner/observer roles. Wait for **MIC LIVE**, then say a short Turkish sentence. The other PC should hear it, with no local sidetone. Check first words, clarity, interruption/silence and applause level. The observer's microphone must remain closed. This hardware audibility test has **not** been performed automatically.
6. Verify Tab opens controls and releases the cursor, and Tab restores FPS view/movement. Check readable winner-only End Speech at 1366?768 and 1920?1080. Confirm the audience visibly cheers with speech, silence or microphone error.
7. Test winner early completion in one session and natural 60-second completion in another. Disconnect/disable the microphone or stop STT/AI services only after victory: the balcony timer must continue, with no score, donation, Overall or city-vote change. Service availability is irrelevant to this stage.
8. Confirm `WarehouseFinalPending` stops capture/playback, shows the completed-stage message and retains result navigation/Leave. No warehouse scene should start. Separately disconnect during the announcement/balcony and after pending: the peer must cancel with no match winner. Check a new session has no lingering audio or old state.

## Remaining limitations

- No physical two-PC microphone/speaker acceptance, real first-word test, manual keyboard/mouse test or fresh full AI campaign was performed. Automated evidence proves packet delivery/phase behavior, not subjective audio quality.
- Placeholder balcony/crowd/applause are functional rather than final artwork. Audio has no echo cancellation or production voice codec; test latency, device changes, packet loss and shared-PC contention manually. A microphone failure does not retry continuously or block the timer.
- General campaign/election-room voice chat remains the pre-existing deferred feature. Task 9A adds only the winning balcony speech. Phase B semantic-scoring limitations remain deferred; no scoring/model fix is claimed.
- The finite pending state is the deliberate Task 9A endpoint; warehouse gameplay remains unimplemented. The trusted Host can inspect its own authoritative memory, as before.
- No unresolved automated Task 9A failure remains after the documented corrections. Clean-build startup evidence and hardware limitations are distinct from verification-player multiplayer evidence.
