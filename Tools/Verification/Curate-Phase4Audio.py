"""Offline derivatives only; run with existing Temp/Task4/venv Python. Never alters source packs."""
import pathlib, json, wave, hashlib
import av
import numpy as np

ROOT = pathlib.Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'Assets/Game/Audio/ThirdParty'
OUT = ROOT / 'Assets/Game/Audio/Curated/Resources/Phase4Audio'
OUT.mkdir(parents=True, exist_ok=True)
RATE = 24000
clips = {
    'pickup': ('Phone/freesound_community-phone_pick_up-44550.mp3', .58, 1.05),
    'replace': ('Phone/freesound_community-phone_pick_up-44550.mp3', 5.85, 6.55),
    'hover': ('Kenney/InterfaceSounds/Audio/select_001.ogg', 0, None),
    'click': ('Kenney/InterfaceSounds/Audio/click_001.ogg', 0, None),
    'open': ('Kenney/InterfaceSounds/Audio/open_001.ogg', 0, None),
    'close': ('Kenney/InterfaceSounds/Audio/close_001.ogg', 0, None),
    'confirm': ('Kenney/InterfaceSounds/Audio/confirmation_001.ogg', 0, None),
    'error': ('Kenney/InterfaceSounds/Audio/error_001.ogg', 0, None),
    'tick': ('Kenney/InterfaceSounds/Audio/bong_001.ogg', 0, None),
    'result': ('Kenney/MusicJingles/Audio/Pizzicato jingles/jingles_PIZZI00.ogg', 0, None),
    'victory': ('Kenney/MusicJingles/Audio/Pizzicato jingles/jingles_PIZZI07.ogg', 0, None),
    'step0': ('Kenney/RPGAudio/Audio/footstep00.ogg', 0, None),
    'step1': ('Kenney/RPGAudio/Audio/footstep01.ogg', 0, None),
    'cheer': ('Crowd/Applause/777709__sadiquecat__synced-applause-edited-1.wav', 0, 8.8),
    'boo': ('Crowd/Booing/504621__neospica__booing-crowd.mp3', 4, 8),
    'ambience': ('Crowd/Ambience/crowd_shouting.ogg', 2, 18),
    # First transient only. Later shots begin at 2.8, 4.0 and 5.5s.
    'shot': ('Gunshots/cz.wav', .20, 1.45),
}

def decode(path):
    with av.open(str(path)) as c:
        r = av.AudioResampler(format='fltp', layout='mono', rate=RATE)
        chunks = [f.to_ndarray().flatten() for fr in c.decode(audio=0) for f in r.resample(fr)]
        chunks += [f.to_ndarray().flatten() for f in r.resample(None)]
        return np.concatenate(chunks)

manifest = []
for key, (file, start, end) in clips.items():
    source = SOURCE / file
    raw = decode(source)
    x = raw[int(start*RATE):int(end*RATE) if end else len(raw)].copy()
    if key == 'shot':
        # Remove silence up to the first actual attack for muzzle/audio alignment.
        attack = np.flatnonzero(np.abs(x) > .04)[0]
        x = x[max(0, attack-24):]
    loop = key in ('ambience', 'cheer')
    if loop:
        n = int(.6*RATE)
        ramp = np.linspace(0, 1, n)
        seam = x[-n:]*(1-ramp) + x[:n]*ramp
        x = np.concatenate([seam, x[n:-n]])
    else:
        n = min(int(.015*RATE), len(x)//5)
        x[:min(n,48)] *= np.linspace(0,1,min(n,48))
        x[-n:] *= np.linspace(1,0,n)
    peak = float(np.max(np.abs(x)))
    gain = min(1, .72/max(peak,.0001))
    x *= gain
    path = OUT/(key+'.wav')
    with wave.open(str(path),'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE)
        w.writeframes((x*32767).astype('<i2').tobytes())
    manifest.append(dict(id=key, source=source.relative_to(ROOT).as_posix(), output=path.relative_to(ROOT).as_posix(),
        sourceSHA256=hashlib.sha256(source.read_bytes()).hexdigest(), start=start,end=end,seconds=len(x)/RATE,
        attenuation=gain,peak=float(np.max(np.abs(x))),loopCrossfadeSeconds=.6 if loop else 0))
(ROOT/'Logs/VisualPhase4/curated-manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
print('Curated',len(manifest),'clips; all mono 24kHz PCM16 peak <= .72; source originals unchanged')
