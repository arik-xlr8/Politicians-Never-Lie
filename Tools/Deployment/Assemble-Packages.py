from pathlib import Path
import shutil,sys,json,hashlib
root=Path(sys.argv[1]).resolve();dist=Path(sys.argv[2]).resolve();stage=dist/'staging'
assert dist.name=='PNL_Distribution'
def tree(src,dst):shutil.copytree(src,dst,dirs_exist_ok=True,ignore=shutil.ignore_patterns('*DoNotShip*','__pycache__','*.pyc','*.pdb'))
def hashfile(p):
 h=hashlib.sha256()
 with p.open('rb') as f:
  for b in iter(lambda:f.read(4*1024*1024),b''):h.update(b)
 return h.hexdigest()
inventory=[]
for role in ['Host','Client']:
 package=dist/role
 if package.exists():raise RuntimeError('Refusing to overwrite '+str(package))
 tree(stage/'GameRelease',package)
 tree(stage/'CommonRuntime/STT',package/'Runtime/STT')
 tree(stage/'Supervisor',package/'Runtime/Supervisor')
 tree(stage/'CommonRuntime/Licenses',package/'Licenses')
 if role=='Host':
  tree(stage/'PoliticalAI',package/'Runtime/PoliticalAI')
  tree(stage/'Ollama',package/'Runtime/Ollama')
 (package/'deployment.json').write_text(json.dumps({'role':role,'modelDigest':(stage/'model-digest.txt').read_text().strip(),'manifestDigest':(stage/'manifest-digest.txt').read_text().strip(),'version':'OneClick.1'},indent=2))
 (package/'README-FIRST.txt').write_text('POLITICIANS NEVER LIE / '+role+' / PRIVATE LOCAL TEST ONLY\n\nBuilt with Llama\n\nOpen PoliticiansNeverLie.exe. Enter your name, then Create room / Host or Join room / Client.\n'+('This Client package joins rooms; creating one requires the Host package.\n' if role=='Client' else '')+'Services prepare automatically. No system Python/.NET/Ollama, pip or terminal is required.\nKeep every file in this folder together when moving/copying it. Windows 10/11 x64 and current GPU drivers required.\nInternet/Photon and Windows microphone permission remain required for multiplayer.\nOne packaged game per Windows user at a time. Healthy existing compatible services are reused, never killed.\nClose the game before moving its folder. Logs: %LOCALAPPDATA%/PoliticiansNeverLie/Deployment.\nMissing/corrupt files: copy the full package again and use Tekrar dene.\nRead Licenses and deployment verification before sharing. Audio provenance and public-release license audit remain unresolved. No public/Steam distribution approved.\n',encoding='utf-8')
 manifest={str(p.relative_to(package)).replace('\\','/'):{'size':p.stat().st_size,'sha256':hashfile(p)} for p in package.rglob('*') if p.is_file()}
 (dist/'evidence'/(role+'-manifest.json')).write_text(json.dumps(manifest,indent=2))
 inventory.append({'role':role,'files':len(manifest),'bytes':sum(v['size'] for v in manifest.values()),'gameSHA256':manifest['PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll']['sha256'],'path':str(package)})
assert inventory[0]['gameSHA256']==inventory[1]['gameSHA256']
(dist/'evidence/package-sizes.json').write_text(json.dumps(inventory,indent=2))
print(json.dumps(inventory,indent=2))
