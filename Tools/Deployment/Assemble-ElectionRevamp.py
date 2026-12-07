from pathlib import Path
import shutil,json,hashlib,sys,plistlib
r=Path(__file__).resolve().parents[3];s=r/'Source';old=Path('D:/PNL_Distribution/Phase5D_Unified/Windows/Game')
def copy(a,b):shutil.copytree(a,b,ignore=shutil.ignore_patterns('*DoNotShip*','*.pdb','__pycache__','*.pyc'))
def same(a,b):return hashlib.sha256(a.read_bytes()).digest()==hashlib.sha256(b.read_bytes()).digest()
platform=sys.argv[1];rid='win-x64' if platform=='Windows' else 'osx-arm64'
dest=r/platform/'Game';assert not dest.exists(),'Existing output protected'
if platform=='Windows':
 copy(r/'Staging/WindowsFinal',dest);root=dest
 copy(old/'Runtime/STT',root/'Runtime/STT')
else:
 dest.mkdir(parents=True);app=dest/'PoliticiansNeverLie.app';copy(r/'Staging/MacFinal/PoliticiansNeverLie.app',app)
 root=app/'Contents/Resources/PNL';root.mkdir(parents=True)
 copy(Path('D:/PNL_Distribution/Phase5D_Unified/macOS/Game/PoliticiansNeverLie.app/Contents/Resources/PNL/Runtime/STT'),root/'Runtime/STT')
 # Service/decoder/model comes from the exact Phase5C baseline, not the historical Mac gameplay.
 for rel in ['server.py','model/config.json','model/model.bin','model/tokenizer.json','model/vocabulary.txt']:
  shutil.copy2(old/'Runtime/STT'/rel,root/'Runtime/STT'/rel)
 p=app/'Contents/Info.plist';pl=plistlib.loads(p.read_bytes());pl['LSMinimumSystemVersion']='14.0';pl['LSArchitecturePriority']=['arm64'];pl['CFBundleIdentifier']='com.politiciansneverlie.game';pl['CFBundleShortVersionString']='5.1.0';pl['CFBundleVersion']='510';pl['NSMicrophoneUsageDescription']='Sesinizi diğer oyuncuya iletmek ve bu bilgisayarda Türkçe yazıya çevirmek için mikrofon kullanılır.';p.write_bytes(plistlib.dumps(pl,sort_keys=False))
copy(r/'Staging/Published'/rid/'PoliticalAI',root/'Runtime/Services')
shared=0
for p in (r/'Staging/Published'/rid/'PNL.ServiceHost').rglob('*'):
 if not p.is_file() or p.suffix=='.pdb':continue
 q=root/'Runtime/Services'/p.relative_to(r/'Staging/Published'/rid/'PNL.ServiceHost')
 if q.exists():
  assert same(p,q),'Shared runtime mismatch '+str(p);shared+=1
 else:q.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,q)
shutil.copy2(s/'Tools/Deployment/stt_entry.py',root/'Runtime/STT/stt_entry.py')
copy(old/'Licenses',root/'Licenses')
if platform=='macOS':
 (root/'Licenses/MAC_RUNTIME_NOTICES.md').write_text("ElectionRevamp unified local-test package. Python is python-build-standalone 3.12.16 (20261124), Apple Silicon; original runtime and 24 wheel license/notice metadata are retained. macOS PyAV includes native FFmpeg libraries; consult av-*.dist-info/licenses for their notices. Windows-specific binary configuration/inventory notices in this inherited license set describe Windows only, not Mac binaries. Self-contained .NET/ASP.NET osx-arm64 backend and supervisor ARE included for Host mode. No Llama or Ollama. Whisper Small model/server are identical to Phase5D. Retained ffmpeg source archive is corresponding licensing material, not game source/development payload. Audio with incomplete provenance remains UNVERIFIED for a future public-release audit. No public-distribution licensing clearance is claimed.\n",encoding='utf-8')
(root/'deployment.json').write_text(json.dumps({'role':'Unified','version':'ElectionRevamp.1','provider':'openai','architecture':rid},indent=2))
(root/'BUILD_INFO.txt').write_text('ElectionRevamp.1 / Release / '+rid+'\nSource baseline 8913d77 + isolated ElectionRevamp changes\n3 cities / 40s speech / 5s preparation / Ready / 120s AI / 60 FPS\nNo temporary test drivers. Select Host or Client in the same application.\n')
assert not list(dest.rglob('*.pdb'))
print('ASSEMBLED',platform,'shared runtime files stored once',shared,'files',sum(p.is_file() for p in dest.rglob('*')),flush=True)
