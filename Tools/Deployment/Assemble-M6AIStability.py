"""Create fresh portable packages from verified M6 services and verified fixed Release."""
from pathlib import Path
import hashlib,json,shutil
base=Path('D:/PNL_Distribution/M6AIStabilityFix')
old=Path('D:/PNL_Distribution/M6')
evidence=base/'evidence/packaging';evidence.mkdir(exist_ok=True)
assert not (base/'Host').exists() and not (base/'Client').exists(), 'Never overwrite packages'
def sha(p):
 h=hashlib.sha256()
 with p.open('rb') as f:
  for b in iter(lambda:f.read(8*1024*1024),b''):h.update(b)
 return h.hexdigest()
def allowed(p):return not any('DoNotShip' in s or s=='__pycache__' for s in p.parts) and p.suffix not in ['.pdb','.pyc']
def inventory(root):
 result={}
 for p in root.rglob('*'):
  assert not p.is_symlink() and not p.is_junction(),str(p)
  if p.is_file():result[p.relative_to(root).as_posix()]={'size':p.stat().st_size,'sha256':sha(p)}
 return result
release={p.relative_to(base/'Release').as_posix():p for p in (base/'Release').rglob('*') if p.is_file() and allowed(p)}
assert sha(release['PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll'])=='f68bb228db4e172a035fbe20f9a1b5a188e609bc95f34cff4a8ee05c739d64d9'
summary=[]
for role in ['Host','Client']:
 original=inventory(old/role)
 (evidence/(role+'-original-manifest.json')).write_text(json.dumps(original,indent=2))
 package=base/role;package.mkdir()
 for name,p in release.items():
  dest=package/name;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,dest)
 for name in ['Runtime','Licenses']:
  shutil.copytree(old/role/name,package/name,ignore=shutil.ignore_patterns('*DoNotShip*','__pycache__','*.pyc','*.pdb'))
 cfg=json.loads((old/role/'deployment.json').read_text(encoding='utf-8-sig'));cfg['version']='M6AIStabilityFix.1'
 (package/'deployment.json').write_text(json.dumps(cfg,indent=2),encoding='utf-8')
 (package/'README-FIRST.txt').write_text('''POLITICIANS NEVER LIE / M6 AI Stability Fix / '''+role+'''
Built with Llama. PRIVATE LOCAL TEST ONLY.

Open PoliticiansNeverLie.exe; keep this entire folder together.
Host PC: use Host and Create Room. Client PC: use Client and Join Room.
Runtime services are automatic; Python, .NET, Unity Hub and Ollama need not be installed.
Host includes STT, PoliticalAI, Ollama and llama3.1:8b; Client includes local STT only.
Internet is required for Photon. Local model inference requires no model download.
Windows x64, current GPU driver and microphone permission are required.

This is the M6 version: 90-second speeches and M1-M6 features are preserved.
Fixed: production 60 FPS render pacing and 14 evaluation records per full dual-player turn.
The 120-second critical AI deadline remains unchanged.
One packaged game per Windows user. For two players use two PCs.
Compatible existing local services may be reused; foreign/incompatible services are never killed.
No fixed Host credential is shipped. M6 creates a process-local credential at startup.
Do not expose ports 8765, 5166 or 11434 to the LAN or public internet.
Do not mix with Classic60 files or copy only the executable.
Close normally before copying. Transfer the complete folder with LocalSend.
Logs: %LOCALAPPDATA%/PoliticiansNeverLie/Deployment.
Preserve Licenses and AUDIO_CREDITS.txt; unresolved public-release asset licenses remain unresolved.
Physical two-PC microphone/speaker acceptance remains manual.
''',encoding='utf-8')
 files=inventory(package)
 for name in release:assert files[name]['sha256']==sha(release[name]),name
 runtime=[name for name in files if name.startswith(('Runtime/','Licenses/'))]
 for name in runtime:assert files[name]==original[name],name
 if role=='Client':assert not (package/'Runtime/PoliticalAI').exists() and not (package/'Runtime/Ollama').exists()
 else:
  manifest=package/'Runtime/Ollama/models/manifests/registry.ollama.ai/library/llama3.1/8b'
  assert sha(manifest)==cfg['manifestDigest']
  doc=json.loads(manifest.read_text())
  for layer in [doc['config']]+doc['layers']:
   name='Runtime/Ollama/models/blobs/'+layer['digest'].replace(':','-')
   assert files[name]['sha256']==layer['digest'].split(':')[1] and files[name]['size']==layer['size']
 assert inventory(old/role)==original, 'Original package changed'
 (evidence/(role+'-manifest.json')).write_text(json.dumps(files,indent=2))
 entry={'role':role,'path':str(package),'files':len(files),'bytes':sum(x['size'] for x in files.values()),'identicalRuntimeLicenseFiles':len(runtime),'identicalReleaseFiles':len(release),'gameSHA256':files['PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll']['sha256'],'originalPackageUnchanged':True}
 summary.append(entry);print(json.dumps(entry),flush=True)
(evidence/'package-summary.json').write_text(json.dumps(summary,indent=2))
print('PASS: independent copies, exact Release, original M6 runtimes, all model hashes, originals preserved.',flush=True)
