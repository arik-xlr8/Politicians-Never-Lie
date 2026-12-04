"""Independent revision packages. Run --runtimes, then --game after clean builds."""
from pathlib import Path
import hashlib,json,shutil,sys
base=Path('D:/PNL_Distribution/RevisionPhase1_3Cities30s_v1')
old=Path('D:/PNL_Distribution/M6AIStabilityFix')
evidence=base/'evidence/packaging';evidence.mkdir(exist_ok=True)
def sha(p):
 h=hashlib.sha256()
 with p.open('rb') as f:
  for b in iter(lambda:f.read(8*1024*1024),b''):h.update(b)
 return h.hexdigest()
def inventory(root):
 d={}
 for p in root.rglob('*'):
  assert not p.is_symlink() and not p.is_junction(),str(p)
  if p.is_file():d[p.relative_to(root).as_posix()]={'size':p.stat().st_size,'sha256':sha(p)}
 return d
def tree(a,b):shutil.copytree(a,b,ignore=shutil.ignore_patterns('*DoNotShip*','__pycache__','*.pyc','*.pdb'))
if '--runtimes' in sys.argv:
 for role in ['Host','Client']:
  dest=base/role;assert not dest.exists(),'Existing package protected'
  original=inventory(old/role);(evidence/(role+'-original-manifest.json')).write_text(json.dumps(original,indent=2))
  dest.mkdir();(dest/'.assembling').write_text('RevisionPhase1.1')
  tree(old/role/'Runtime/STT',dest/'Runtime/STT');tree(old/role/'Licenses',dest/'Licenses')
  tree(base/'Staging/Supervisor',dest/'Runtime/Supervisor')
  if role=='Host':
   tree(old/role/'Runtime/Ollama',dest/'Runtime/Ollama');tree(base/'Staging/PoliticalAI',dest/'Runtime/PoliticalAI')
  cfg=json.loads((old/role/'deployment.json').read_text(encoding='utf-8-sig'));cfg['version']='RevisionPhase1.1'
  (dest/'deployment.json').write_text(json.dumps(cfg,indent=2),encoding='utf-8')
  (base/'Staging/model-digest.txt').write_text(cfg['modelDigest']);(base/'Staging/manifest-digest.txt').write_text(cfg['manifestDigest'])
  print(role+' independent runtimes ready',flush=True)
elif '--game' in sys.argv:
 summary=[]
 for role in ['Host','Client']:
  dest=base/role;assert (dest/'.assembling').read_text()=='RevisionPhase1.1'
  for f in (base/'Release').rglob('*'):
   if not f.is_file() or any('DoNotShip' in x for x in f.parts) or f.suffix=='.pdb':continue
   target=dest/f.relative_to(base/'Release');assert not target.exists(),str(target)
   target.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(f,target)
  (dest/'README-FIRST.txt').write_text("""POLITICIANS NEVER LIE / Revision Phase 1.1 / """+role+"""
Built with Llama. PRIVATE LOCAL TEST ONLY.

Open PoliticiansNeverLie.exe. Keep the entire folder together; copy it via LocalSend.
Both players must use RevisionPhase1.1 (do not mix M6 or Classic60 packages).
Host PC: Host/Create Room. Client PC: Client/Join Room with the same room name.
Windows x64, current GPU driver, microphone permission and Photon internet required.
No system Python/.NET/Unity Hub/Ollama installation is needed.
Host runs local STT + PoliticalAI + Ollama llama3.1:8b. Client runs its own local STT.
Models are included; no initial download is required. Runtime paths are relative.

3 cities: Izmir 150000, Konya 120000, Erzincan 75000; random order; 345000 voters.
2 stage slots per city, one per player, maximum 30 seconds each; 6 stage speeches total.
Simultaneous counterpropaganda, early End Speech, 2 STT segments per role.
Unchanged: FPS cap60, AI deadline120, review30, count30, phone15, balcony60.
Winner: at least 2 of 3 cities. Donations/prices/scoring/voice remain unchanged.
One packaged game per Windows user. Use two PCs for normal multiplayer.
Compatible local services may be reused. Incompatible services are never killed.
The new backend contract rejects an old M6 backend. Close the old game normally;
if an unrelated service occupies a port, close it yourself and press Retry.
No fixed Host credential is shipped. Do not expose 8765/5166/11434 to LAN/internet.
Logs: %LOCALAPPDATA%/PoliticiansNeverLie/Deployment.
Physical two-PC microphone acceptance remains manual.
Preserve Licenses and AUDIO_CREDITS.txt. Public redistribution is not cleared.
""",encoding='utf-8')
  (dest/'.assembling').unlink()
  files=inventory(dest);original=json.loads((evidence/(role+'-original-manifest.json')).read_text())
  preserved=[n for n in files if n.startswith(('Runtime/STT/','Runtime/Ollama/','Licenses/'))]
  for n in preserved:assert files[n]==original[n],n
  assert inventory(old/role)==original,'Original package changed'
  assert files['PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll']['sha256']==sha(base/'Release/PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll')
  if role=='Client':assert not (dest/'Runtime/PoliticalAI').exists() and not (dest/'Runtime/Ollama').exists()
  else:
   cfg=json.loads((dest/'deployment.json').read_text());m=dest/'Runtime/Ollama/models/manifests/registry.ollama.ai/library/llama3.1/8b'
   assert sha(m)==cfg['manifestDigest'];doc=json.loads(m.read_text())
   for layer in [doc['config']]+doc['layers']:
    name='Runtime/Ollama/models/blobs/'+layer['digest'].replace(':','-')
    assert files[name]['sha256']==layer['digest'].split(':')[1] and files[name]['size']==layer['size']
  (evidence/(role+'-manifest.json')).write_text(json.dumps(files,indent=2))
  row={'role':role,'path':str(dest),'files':len(files),'bytes':sum(v['size'] for v in files.values()),'preservedRuntimeAndLicenseFiles':len(preserved),'originalUnchanged':True,'gameSHA256':files['PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll']['sha256']};summary.append(row);print(json.dumps(row),flush=True)
 (evidence/'package-summary.json').write_text(json.dumps(summary,indent=2))
else:raise SystemExit('Use --runtimes or --game')
