# Visual Phase 4 — audio, animation and atmosphere

## Status and scope

Implemented and locally verified as `VisualPhase4.1`. Clean Windows Development and Release **local test** builds are available below. No commit, push, public distribution, new package download, deployment packaging or gameplay redesign.

Automated playback/event checks do not establish subjective sound quality. Physical two-PC/microphone/listening acceptance remains deferred to Final QA. The existing balcony voice permission limitation is explicitly recorded below.

## Asset audit and credits

- [Audio asset audit](VISUAL_PHASE_4_AUDIO_ASSET_AUDIT.md): actual imported filenames, pre-integration choices, source links, licensing and final 17-clip table.
- [Shipped credits](VISUAL_PHASE_4_AUDIO_CREDITS.txt): copied as `AUDIO_CREDITS.txt` in both builds.
- [376-file decode inventory](Logs/VisualPhase4/audio-inventory.json): zero decode failures using already-installed PyAV 19.0.2, not a new dependency.
- [Curated manifest](Logs/VisualPhase4/curated-manifest.json): exact original paths/SHA256, source ranges, attenuation, output lengths and peaks.

Kenney Interface/RPG/Music clips use the supplied CC0 notices. Sadiquecat applause and NeoSpica booing source pages state CC0. The candidate StarNinjas ambience page matches filename/size and states CC0, but local origin remains **UNVERIFIED** without a download receipt. Phone MP3 license/provenance is **UNVERIFIED**. User expressly authorized these existing files for local testing; this is not public-release clearance. Vincent Sevedge (2009), CC BY 3.0 attribution and license link are retained for `cz.wav`, with modification details. Originals were not overwritten.

The pistol source contains four attacks; only the first isolated attack is used. Full recording is not played. Curated assets total 1,602,708 bytes, mono 24kHz PCM16. Peaks are at most .72 after conversion. Applause/boo/other decoded stereo-to-mono signals can exceed full scale before attenuation; the audit distinguishes this from proof of clipping in the original. Ambient/applause loops use .6-second crossfades; one-shots have short edge fades. Listening is still needed to judge loop seams and character.

## Implementation

### Local audio architecture

`PresentationAudio.cs` and `.Events.cs` attach once to the launcher. Ten fixed AudioSources: four positional SFX, two local UI, murmur, balcony applause, public reaction and music. Existing voice playback is additional and remains bounded by its original lifecycle. No per-NPC source, per-frame AudioSource creation, audio RPC or new audio transport.

`Assets/Game/Audio/Mixers/Resources/Phase4Mixer.mixer` has Master, Voice, Crowd, SFX, UI and Music groups. Adjustable category gains are applied at the sources routed through those groups. Initial levels: Master85%, Voice100%, Crowd30%, SFX45%, UI35%, Music20%. Values persist locally in PlayerPrefs. Audio settings are accessible from pregame, lobby and the in-match Audio panel. Voice playback has highest priority; no voice capture/packet logic changed.

Murmur fades in during preparation, drops during speeches and fades out when leaving rally phases. Balcony applause has its own quiet continuous loop, independent of speech content. Phase-based attenuation and conservative levels protect dialogue; no new voice-activity detector or microphone tap was added. Hover/focus sounds are edge-triggered and throttled to .12s. Two UI sources/four SFX sources bound overlapping requests instead of growing a queue.

### Gameplay event presentation

- Crowd reads only the existing public `AudienceVisuals` reaction codes. Existing score boundaries remain 0–39 boo, 40–59 neutral, 60–100 cheer. Aggregate majority of the existing boo/cheer codes selects one low-volume layer; ties remain neutral. No scoring or affiliation inference. Three-second reaction cooldown and edge observation prevent per-tick restarts.
- Phone pickup/replacement depend only on public use flags, so bluffing has identical public audio. Receivers ease toward their existing raised/rest poses. Owner-targeted receipt status produces local success/error feedback; no balance, option or effect is included in public sound selection. A read-only local receipt-sequence accessor was added; no network field/RPC changed.
- Election cues cover count start, 25/50/75% milestones, count-complete/phone start as one restrained cue, authorized city-result/winner reveal, runoff start/end and election/victory completion. Initial observation baselines current state instead of replaying missed cues. Only current public counted totals and revealed results are read.
- UI feedback covers existing compact actions, Ready, history selection, transcript/detail opening, popup closing, Tab switching, countdown and return actions. Existing input handling is retained.
- Footsteps use each actual rendered player's movement distance (1.5m cadence, minimum .25s interval), reject stationary/disallowed movement and teleport-size deltas, and play at that player's position. No animation-event duplicate source.
- Warehouse uses the existing authoritative action epoch and one-shot guard, with the imported pistol attack aligned to the 1s muzzle/recoil onset, existing 1.06s brief impact/hit reaction, and existing fade/WIN flow. Completion has a short imported jingle. No combat/damage mechanic added.

### Animation

- Existing 100-NPC instanced Low Poly People idle/wave rendering, sampled-pose interpolation, restrained negative body language and speaker orientation remain intact. No new NPC Animator, collider or network object; no extra animation library.
- Existing suited politician meshes retain their palettes, tailoring and one visible MeshRenderer. `PoliticianMotion.asset` contains 96 project-local samples: two characters × idle/walk/restrained wave-derived speaking ×16 frames, from the imported `normal man c` rig and normal idle/walk/wave clips. Nearest source-vertex motion transfers to the existing tailored meshes; no replacement costume or authority identity.
- Runtime interpolates samples and eases state changes on the visible mesh only. Own FPS body stays hidden and skips mesh animation. Root movement, collider, camera, ownership and finale transform hit reaction stay untouched. Speaking gestures follow the authorized speech window, not lip-sync or inferred transcript content.

## Focused verification evidence

Unity6000.3.9f1, Windows64, Ryzen5 5600X / RTX3070, two concurrent local rendered players, target60FPS, vSync disabled. Host1920×1080, Client1366×768. Controlled snapshots/transcripts/HTTP responses and accelerated long clocks; no full Ollama campaign or physical microphone capture.

| Test | Result / evidence |
|---|---|
| Asset/compile checks | PASS: six mixer categories, 17 valid mono24k clips, single-shot excerpt, 96 compatible motion meshes, changing walk poses, bounds/topology, reaction boundaries, milestone math, movement gating, unchanged HUD/timing constants. `prepare-fixed.log`, `build-deliverables.log`. |
| Crowd/audio/UI rally | PASS on both peers: controlled authoritative boo→cheer→neutral produces one respective clip per change, no per-tick replay; 20 same-frame hover requests produce one sound; independent UI mute. Notebook/transcript ownership, exact synthetic transcript, Tab/input isolation and existing first-turn result flow pass. [Final rally run](Logs/VisualPhase4/rally-final/d5da1bf4634a4e8b9481d230a5a8f888/). |
| Phone/election | PASS actual Fusion handlers, two public receiver interactions/bluffs, local receipt cues, movement-blocking, simultaneous purchases, exact costs, invalid IDs/stale receipts, 15s deadline, original snapshot/Overall immutability, current-city TV agreement and hidden future results. Actual network walking produced footsteps. Disconnect cancellation and cleanup pass. [Phone run](Logs/VisualPhase4/phone/complete-4280adb758714fc0b0be5e882308aef6/). |
| Balcony/finale | PASS winner/observer roles, same owned avatars, original positions/colliders, 100 cheering spectators independent of transcript, imported applause, early balcony end, authorized winner-only E interaction, stale/duplicate activation rejection, same six-second action epoch, exactly one imported gunshot on each peer, brief muzzle/impact, unchanged protected results/finances, MatchComplete and fresh lobby cleanup. [Finale run](Logs/VisualPhase4/finale/integrated-client-570251a67006478ebce2c22119ffb62b/). |
| Existing voice | PASS four synthetic PCM frames received in each direction in warehouse (`host-duplex`/`client-duplex` both 4); bounded existing stream and terminal cleanup. This is transport evidence, not a microphone/listening test. |
| Audio bounds/cleanup | PASS ten presentation sources excluding existing Voice source; no growth across phases. Loops stop on menu return. Existing voice input/output clips released at completion. |
| UI resolutions | Actual initial/settings, lobby, rally/history, phone and finale screenshots at both sizes. Inspected layout/readability, retained lower-left menu, background boundary, raised cards, timer and notebook. |
| Clean artifacts | PASS no SmokeProbe/editor-check types; Release excludes development diagnostics; required audio/animation/voice/finale types present; original timing constants retained. Both final EXEs passed a seven-second hidden headless bootstrap with no error/exception/warning matches. |

The final phone/finale/rally `*-audio-results.txt` files contain no FAIL. Ordinary fixture results and audio-specific logs were inspected separately. Automated UI actions use existing handlers/input paths; human mouse/keyboard and subjective audio acceptance remain below.

Failures corrected during this work:

1. Unity6 moved preloadAudioData to per-platform AudioImporterSampleSettings; corrected the editor preparation API and recompiled successfully.
2. The first finale test incorrectly counted the pre-existing Voice AudioSource as part of the ten-source effect pool. Corrected the test to count the owned child pool separately; corrected run passed.
3. The first crowd test continued asserting its initial synthetic reaction counts after a new evaluation legitimately supplied a fresh reaction. Limited that test's synthetic injection/assertions to the pre-evaluation window; corrected run passed. Production reaction behavior was not changed to satisfy the test.

One `Curl error 42: Callback aborted` occurred in the final Host finale log during controlled HTTP cancellation; no fixture exception/failure resulted. Editor batch logs also include the pre-existing licensing access-token refresh warning while builds successfully exit0. Final source compilation has no C# warnings/errors.

## Visual evidence

- [768p audio settings](Logs/VisualPhase4/menu/audio-1366.png), [1080p settings](Logs/VisualPhase4/menu/audio-1920.png)
- [Imported walk pose](Logs/VisualPhase4/motion-1.png), [restrained speaking pose](Logs/VisualPhase4/motion-2.png), [idle](Logs/VisualPhase4/motion-0.png)
- [Client phones in use](Logs/VisualPhase4/phone/complete-4280adb758714fc0b0be5e882308aef6/client-phones-in-use.png)
- [Host notebook / Audio control](Logs/VisualPhase4/rally-final/d5da1bf4634a4e8b9481d230a5a8f888/host-final-notebook.png)
- [Host sees winning politician on balcony](Logs/VisualPhase4/finale/integrated-client-570251a67006478ebce2c22119ffb62b/host-balcony-peer-view.png)
- Both peers' muzzle, brief-impact, MatchComplete and main-menu captures are in the finale directory above. No rendered capture is evidence of subjective audio quality.

## Performance measurements

Concurrent local players under the same target60FPS conditions; not a physical two-PC/GTX1070Ti benchmark. Fixture assertions, screenshots and synthetic-state checks contribute to spikes and allocations.

| Scene / peer | Average FPS | Mean ms | p95 ms | Max ms |
|---|---:|---:|---:|---:|
| Rally Host1080 | 59.19 | 16.894 | 16.972 | 67.05 |
| Rally Client768 | 59.47 | 16.815 | 16.908 | 68.43 |
| Election/phone Host1080 | 59.01 | 16.946 | 16.767 | 70.95 |
| Election/phone Client768 | 59.54 | 16.795 | 16.786 | 43.99 |
| Balcony Host1080 | 59.08 | 16.926 | 16.686 | 91.90 |
| Balcony Client768 | 59.54 | 16.795 | 16.723 | 51.65 |
| Warehouse Host1080 | 59.61 | 16.774 | 16.671 | 63.74 |
| Warehouse Client768 | 59.83 | 16.714 | 16.671 | 34.48 |

Raw `*-metrics.json` and `*-rally-metrics.json` are in the linked runs. Prior Closeout rally samples were Host59.00 / Client59.65FPS on this PC; different sampling windows preclude a precise improvement claim. No sustained performance regression was observed in these focused runs; spikes remain and are not attributed to temperature/power or a single subsystem. No performance overhaul was undertaken.

## Preservation / changed files

[Preservation comparison](Logs/VisualPhase4/preservation.json): 16,631 baseline files, including **13,927 previous build files**; no missing files and no changed previous build file. All existing art assets, third-party source audio, crowd renderer/data/shader and microphone/STT/AI implementations retain baseline hashes.

Existing changes are confined to:

- `FusionLauncher.cs/.UI.cs/.Notebook.cs`: attach local audio, existing UI event cues and Audio settings entry.
- `BalconyVoice.cs`: playback mixer group/gain/priority only; capture, permission, reliable packet and ring-buffer logic unchanged.
- `MatchController.Phone.cs`: read-only local receipt sequence accessor; no replicated state or authority change.
- `RallyBalcony.cs`, `FinaleShotPresentation.cs`: replace synthesized sound placeholders with local mixed imported audio, keep presentation epoch/timing.
- `ElectionRoomPresentation.cs`: ease existing public receiver pose.
- `PoliticianAvatarPresentation.cs`: attach local motion after stable appearance selection.
- `RallyBuildInfo.cs`: version.

New runtime files: `PresentationAudio.cs`, `.Events.cs`, `PoliticianMotion.cs`, `PoliticianMotionData.cs`, `FusionLauncher.AudioUI.cs`; local curated clips/mixer/motion data; editor preparation/check/build files and external removable verification tools. No campaign/election calculation, timer, AI model/prompt, authority, new RPC or privacy rule changed. Binary checks retain AI120s, review30s, counting30s, phone15s, runoff30s, balcony60s, warehouse30/6s.

## Deliverables

| Configuration | EXE | Files | Bytes |
|---|---|---:|---:|
| Development | `Builds/VisualPhase4/PoliticiansNeverLie.exe` | 311 | 242,498,021 |
| Release local test | `Builds/VisualPhase4Release/PoliticiansNeverLie.exe` | 191 | 174,871,947 |

Build times15.64s /19.15s. Version `VisualPhase4.1`. Copy complete folders. Both include BUILD_INFO and AUDIO_CREDITS; no prior output overwritten. Five temporary verification drivers removed from clone before clean builds; none in root Assets. Binary inspection excludes probe/editor types and confirms Release diagnostics stripped. Packaging omits DoNotShip folders and verifies copy hashes.

- [Clean build log](Logs/VisualPhase4/build-deliverables.log)
- [Binary verification](Logs/VisualPhase4/clean-binary-checks.txt)
- [Artifact hashes](Logs/VisualPhase4/build-artifacts.json)
- [Clean startup check](Logs/VisualPhase4/startup-results.txt)

## Remaining limitations / Final QA checklist

1. **Voice permissions inherited:** actual current code allows winner→observer voice on the balcony and duplex voice in the warehouse. Bidirectional balcony voice was not present in the audited source. This phase preserves the existing permissions/transport rather than silently widening them; a future explicit gameplay/voice change is needed if duplex balcony communication is intended. No new rally/election voice transport was introduced.
2. **Manual listening:** verify level balance on headphones and speakers, intelligibility with both players talking where allowed, loop seams, no objectionable intelligible words in the crowd-shouting recording, receiver interpretation, footsteps, one pistol attack and stinger character. The available ambience is shouting/protest material, mixed very low; a suitable quiet murmur has not been subjectively confirmed. No new download/replacement was requested.
3. **Physical hardware:** copy the complete matching build to both PCs; preserve existing independent localhost STT services and Host-only PoliticalAI/Ollama setup. Test GTX1070Ti performance, microphones, packet loss and actual listening in Final QA. No claim of such testing here.
4. At1080p/768p, use actual mouse/keyboard to adjust all six categories, hover/click/select history, open/close transcript, Ready, Tab/FPS, and return to menu. Ensure microphone transcription is not contaminated by loud local playback; headphones are useful for this check.
5. Walk and stop each politician, observe the other player's idle/walk/speaking transition and hidden own body. Imported-motion transfer is a lightweight prototype; inspect extreme pose silhouettes. NPCs retain the existing baked idle/wave/negative motion, not a new full animator state machine.
6. Verify both phone bluffs sound identical to purchases for the observer; only the purchaser hears local confirmation/error. Check pickup/replacement and movement reach, then listen to milestones/result cues and both runoff speech transitions. A full new live runoff audio session was not replayed; phase mapping/source checks cover those added cues, and manual listening remains necessary.
7. On the balcony verify cheering with silence/any speech; in warehouse listen to duplex voice, one synchronized shot/flash/recoil/brief hit, the WIN jingle, and clean return/new lobby. Existing controlled fixture verifies these state/transport boundaries, not subjective timing perception over two real machines.
8. **Licensing:** phone license and ambience local provenance remain UNVERIFIED. Resolve during the future public-release audit; these builds are authorized local tests only. Retain Vincent Sevedge CC BY3.0 attribution.

No remaining focused automated failure. STOP after Visual Phase4; no final deployment or unrelated gameplay work started.
