"""Fresh private M6 packages. No previous package is modified; no credentials are copied."""
from pathlib import Path
import shutil, json, hashlib

dist=Path('D:/PNL_Distribution/M6'); previous=dist.parent/'staging'; stage=dist/'staging'
assert dist.name=='M6'
def tree(src,dst):
    shutil.copytree(src,dst,ignore=shutil.ignore_patterns('*DoNotShip*','__pycache__','*.pyc','*.pdb'))
def digest(path):
    h=hashlib.sha256()
    with path.open('rb') as f:
        for chunk in iter(lambda:f.read(4*1024*1024),b''):h.update(chunk)
    return h.hexdigest()
(dist/'evidence').mkdir(exist_ok=True)
for name in ['model-digest.txt','manifest-digest.txt']:shutil.copy2(previous/name,stage/name)
inventory=[]
for role in ['Host','Client']:
    package=dist/role
    if package.exists():raise RuntimeError('Refuse overwrite: '+str(package))
    tree(stage/'GameRelease',package)
    tree(previous/'CommonRuntime/STT',package/'Runtime/STT')
    tree(stage/'Supervisor',package/'Runtime/Supervisor')
    tree(previous/'CommonRuntime/Licenses',package/'Licenses')
    if role=='Host':
        tree(stage/'PoliticalAI',package/'Runtime/PoliticalAI')
        tree(previous/'Ollama',package/'Runtime/Ollama')
    (package/'deployment.json').write_text(json.dumps(dict(role=role,version='M6.1',modelDigest=(stage/'model-digest.txt').read_text().strip(),manifestDigest=(stage/'manifest-digest.txt').read_text().strip()),indent=2))
    (package/'README-FIRST.txt').write_text('POLITICIANS NEVER LIE / M6.1 / '+role+'\nBuilt with Llama\n\nPRIVATE LOCAL TEST ONLY. Open PoliticiansNeverLie.exe. Keep the entire folder together.\nWindows x64, current GPU driver, microphone permission and Photon internet connection required.\nNo system Python/.NET/Ollama installation or terminal needed. Host owns AI; Client joins through Fusion.\nOne packaged game per Windows user. Services start automatically, compatible services are reused.\nA fresh Host credential is generated in process memory; no key file is needed. An explicit existing PNL_MCP_HOST_KEY is respected.\nIf an incompatible/foreign service owns a required port, startup is blocked; it is never killed. Close that service yourself or use its correctly configured Host key, then Retry.\nDo not expose 8765, 5166 or 11434 to LAN/internet. Logs: %LOCALAPPDATA%/PoliticiansNeverLie/Deployment.\nClose the game normally before copying. Preserve Licenses and AUDIO_CREDITS.txt. Public redistribution is NOT cleared.\nPhysical two-PC and full 90-second microphone acceptance still require manual QA.\n',encoding='utf-8')
    files={p.relative_to(package).as_posix():dict(size=p.stat().st_size,sha256=digest(p)) for p in package.rglob('*') if p.is_file()}
    (dist/'Verification'/f'{role}-manifest.json').write_text(json.dumps(files,indent=2))
    inventory.append(dict(role=role,path=str(package),files=len(files),bytes=sum(v['size'] for v in files.values()),gameSHA256=files['PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll']['sha256']))
assert inventory[0]['gameSHA256']==inventory[1]['gameSHA256']
(dist/'Verification/package-sizes.json').write_text(json.dumps(inventory,indent=2))
print(json.dumps(inventory,indent=2))
