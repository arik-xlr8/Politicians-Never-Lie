# Visual Phase 4 â€” imported audio and animation audit

## Pre-integration selection

Audit performed before event wiring. All 376 imported WAV/OGG/MP3 files decoded successfully using the existing local STT environment's PyAV 19.0.2; no dependency installed. Full filenames, duration, sample rate, channels and measured mono downsampled peak/RMS are in `Logs/VisualPhase4/audio-inventory.json`. Preview tracks and unused sounds are not selected for the build. Third-party originals will remain unchanged; curated derivatives and import settings are project-local.

| Source under Assets/Game/Audio/ThirdParty | Intended use | License / evidence |
|---|---|---|
| Kenney/InterfaceSounds/Audio/click_001.ogg | UI click / history selection | CC0, package License.txt |
| Kenney/InterfaceSounds/Audio/select_001.ogg | Hover/focus, throttled | CC0, same |
| Kenney/InterfaceSounds/Audio/open_001.ogg, close_001.ogg | Tab / popup open and close | CC0, same |
| Kenney/InterfaceSounds/Audio/confirmation_001.ogg, error_001.ogg | Ready and local-only purchase feedback | CC0, same |
| Kenney/InterfaceSounds/Audio/bong_001.ogg | Count milestones / countdown | CC0, same |
| Kenney/MusicJingles/Audio (short suitable stinger, exact selection recorded with curated manifest) | City result, victory/end | CC0, package License.txt |
| Kenney/RPGAudio/Audio/footstep00.ogg, footstep01.ogg | Positional walking | CC0, package License.txt |
| Crowd/Applause/777709__sadiquecat__synced-applause-edited-1.wav | Rally cheer and balcony applause | Sadiquecat, CC0: https://freesound.org/people/Sadiquecat/sounds/777709/ |
| Crowd/Booing/504621__neospica__booing-crowd.mp3 | Negative public crowd reaction | NeoSpica, CC0: https://freesound.org/people/NeoSpica/sounds/504621/ |
| Crowd/Ambience/crowd_shouting.ogg | Quiet background crowd, subject to listening suitability | Matching filename/size and CC0 source: StarNinjas, https://opengameart.org/content/crowd-shoutingspeaking-ambience . Source describes shouting/protest, not a quiet indoor murmur. Manual mix acceptance required. |
| Phone/freesound_community-phone_pick_up-44550.mp3 | Receiver pickup / replacement excerpts if provenance confirmed | UNVERIFIED provenance. User explicitly authorized existing imported audio for local development/test builds; public distribution requires a later license audit. No CC0 assumption. |
| Gunshots/cz.wav | One pistol shot excerpt for existing finale | Vincent Sevedge (2009), CC BY 3.0, local creativecommons.txt. Credit author, link license, document trimming/gain changes in shipped credits. |

Kenney ImpactSounds is present and CC0 but no new impact/combat mechanic needs it. No additional package or sound download is planned.

## Measurements and suitability

- Applause: 8.939s, stereo 96kHz/24-bit source. Boo: 48.407s, stereo 48kHz MP3. Ambience: 27.383s stereo44.1kHz. Phone: 8.423s stereo24kHz. CZ: 6.835s stereo48kHz.
- The mono/resampled decoded applause and boo signals contain peaks above full scale (1.084/1.275), so curated PCM must attenuate before conversion. These are decoded/resampled overshoots; this measurement alone does not prove destructive clipping in the original recording.
- Prepare short faded one-shots, a crossfaded ambient loop, and reduced-rate local copies. Preserve originals and record exact source ranges/processing in a manifest. Check the CZ waveform for multiple transients; use one isolated shot, never the whole multi-shot recording.
- No subjective listening-quality claim is made from signal statistics. Human listening must confirm loop seams, content suitability, receiver noises, footsteps and speech intelligibility on both PCs.

## Existing animation / sound architecture

- `Assets/DavidJalbert/LowPolyPeople/Prefabs/Animations/` supplies normal/stout/strong idle, walk, run and wave clips/controllers. Existing crowd uses six variants, 16 baked frames and GPU interpolation; no 100 independent Animators/audio sources. Preserve this architecture, public reaction codes and speaker orientation.
- Two fictional suited politicians are derived static meshes from `normal man c` idle; they have no runtime skeleton. Use project-local motion sampled from the imported normal idle/walk/wave rig, transferred to the existing tailored mesh; retain identity, appearance, single renderer, hidden own body and gameplay root/camera/collider.
- Phone receivers already move using public `PhoneInUseFor`; smooth that existing presentation only.
- Existing `BalconyVoice` transport/microphone and `RallyMicrophone` STT must remain intact. Only voice playback output may be assigned to the new Voice mixer category.
- Existing balcony procedural applause and finale synthesized impulse are placeholders; replace with curated licensed imports. The finale's authoritative epoch and one-shot guards remain.

## Planned event boundaries

Use one local presentation manager per launcher, bounded sources and phase/epoch guards. Read only public phase/count/reaction/phone flags plus the local owner's receipt status. No new RPC or hidden-result access. UI and purchase feedback are local; phone pickup/replacement depend only on public usage, equally for bluffing. Crowd attenuation during speech and conservative effects levels prioritize voice. Categories: Master, Voice, Crowd/Ambience, SFX, UI, Music.

## Local-test authorization update

User authorized use of all existing imported clips despite incomplete provenance, solely for local development/testing. No public/Steam release. The phone MP3 remains UNVERIFIED; other online source matches are recorded, not a blanket clearance for future distribution. Curated phone ranges: pickup 0.58-1.05s, replace 5.85-6.55s. Human listening must confirm their receiver interpretation.

## Final curated selection

All outputs are mono 24kHz PCM16, 17 clips / 1,602,708 bytes total. Mixer import uses DecompressOnLoad and preload for these short, bounded clips. Full source recordings outside Resources are not referenced by the player.

| ID | Original source (under Assets/Game/Audio/ThirdParty/) | Output seconds | Peak |
|---|---|---:|---:|
| pickup | `Phone/freesound_community-phone_pick_up-44550.mp3` | 0.470 | 0.376 |
| replace | `Phone/freesound_community-phone_pick_up-44550.mp3` | 0.700 | 0.626 |
| hover | `Kenney/InterfaceSounds/Audio/select_001.ogg` | 0.040 | 0.720 |
| click | `Kenney/InterfaceSounds/Audio/click_001.ogg` | 0.097 | 0.483 |
| open | `Kenney/InterfaceSounds/Audio/open_001.ogg` | 0.148 | 0.362 |
| close | `Kenney/InterfaceSounds/Audio/close_001.ogg` | 0.148 | 0.368 |
| confirm | `Kenney/InterfaceSounds/Audio/confirmation_001.ogg` | 0.290 | 0.720 |
| error | `Kenney/InterfaceSounds/Audio/error_001.ogg` | 0.162 | 0.720 |
| tick | `Kenney/InterfaceSounds/Audio/bong_001.ogg` | 0.120 | 0.720 |
| result | `Kenney/MusicJingles/Audio/Pizzicato jingles/jingles_PIZZI00.ogg` | 0.494 | 0.699 |
| victory | `Kenney/MusicJingles/Audio/Pizzicato jingles/jingles_PIZZI07.ogg` | 1.324 | 0.720 |
| step0 | `Kenney/RPGAudio/Audio/footstep00.ogg` | 0.249 | 0.720 |
| step1 | `Kenney/RPGAudio/Audio/footstep01.ogg` | 0.282 | 0.720 |
| cheer | `Crowd/Applause/777709__sadiquecat__synced-applause-edited-1.wav` | 8.200 | 0.720 |
| boo | `Crowd/Booing/504621__neospica__booing-crowd.mp3` | 4.000 | 0.720 |
| ambience | `Crowd/Ambience/crowd_shouting.ogg` | 15.400 | 0.581 |
| shot | `Gunshots/cz.wav` | 1.250 | 0.720 |

Outputs: `Assets/Game/Audio/Curated/Resources/Phase4Audio/<ID>.wav`. Exact gains, source ranges and SHA256 values: `Logs/VisualPhase4/curated-manifest.json`. No original was modified. Shipped attribution inventory: `VISUAL_PHASE_4_AUDIO_CREDITS.txt` / build `AUDIO_CREDITS.txt`.

The ambience source page is a filename/size match, not a supplied download receipt: mark local origin UNVERIFIED for the future public-release audit even though that candidate page states CC0. The phone license is UNVERIFIED. These limitations do not block the explicitly authorized local test builds.
