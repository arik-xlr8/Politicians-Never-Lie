# Fresh portable packages: STT is preserved byte-for-byte, no local LLM files.
from pathlib import Path
import json,hashlib,shutil,sys
base=Path('D:/PNL_Distribution/Phase5C_SecretaryCall')
old=Path('D:/PNL_Distribution/Phase5B_SpeechTiming')
ev=base/'evidence/packaging';ev.mkdir(parents=True,exist_ok=True)
def sha(p):
 h=hashlib.sha256()
 with p.open('rb') as f:
  for b in iter(lambda:f.read(8*1024*1024),b''):h.update(b)
 return h.hexdigest()
def inventory(path):
 return {p.relative_to(path).as_posix():{'size':p.stat().st_size,'sha256':sha(p)} for p in path.rglob('*') if p.is_file()}
def tree(a,b):shutil.copytree(a,b,ignore=shutil.ignore_patterns('*DoNotShip*','__pycache__','*.pyc','*.pdb'))
if '--runtimes' in sys.argv:
 for role in ('Host','Client'):
  dest=base/role;assert not dest.exists(),'Prior package protected'
  original=inventory(old/role);(ev/(role+'-original-manifest.json')).write_text(json.dumps(original,indent=2))
  dest.mkdir();(dest/'.assembling').write_text('Phase5C.SecretaryCall.1')
  tree(old/role/'Runtime/STT',dest/'Runtime/STT')
  tree(base/'Published/Supervisor',dest/'Runtime/Supervisor')
  if role=='Host':tree(base/'Published/PoliticalAI',dest/'Runtime/PoliticalAI')
  shutil.copytree(old/role/'Licenses',dest/'Licenses',ignore=shutil.ignore_patterns('*Ollama*','*Llama*','*CUDA*','DEPENDENCY_INVENTORY.md'))
  (dest/'Licenses/DEPENDENCY_INVENTORY.md').write_text('OpenAI migration: game, Fusion/Unity, self-contained .NET, MCP SDK (Host), Python 3.12, faster-whisper/Whisper Small CPU INT8. No bundled local LLM, Ollama or CUDA runtime. See individual preserved license files. Audio provenance limitations remain; private local testing only.\n')
  (dest/'deployment.json').write_text(json.dumps({'role':role,'version':'Phase5C.SecretaryCall.1','provider':'openai'},indent=2))
  print(role+' portable runtime prepared',flush=True)
elif '--game' in sys.argv:
 summary=[]
 for role in ('Host','Client'):
  dest=base/role;assert json.loads((dest/'deployment.json').read_text())['version']=='Phase5C.SecretaryCall.1'
  prior=json.loads((ev/(role+'-manifest.json')).read_text()) if (ev/(role+'-manifest.json')).exists() else {}
  (dest/'.assembling').write_text('Phase5C.SecretaryCall.1 final visual verification')
  for f in (base/'Deliverables/Release').rglob('*'):
   if not f.is_file() or any('DoNotShip' in p for p in f.parts) or f.suffix=='.pdb':continue
   target=dest/f.relative_to(base/'Deliverables/Release')
   if target.exists():assert sha(target) in (prior.get(target.relative_to(dest).as_posix(),{}).get('sha256'),sha(f)),'Candidate package changed outside assembler'
   target.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(f,target)
  shutil.copy2(base/'Source/Assets/Game/Resources/Secretary/PROVENANCE.md',dest/'Licenses/SECRETARY_ASSETS.md')
  (dest/'README-FIRST.txt').write_text('''POLITICIANS NEVER LIE / Phase5C.SecretaryCall.1 / '''+role+'''
PRIVATE LOCAL TEST BUILD. Keep the entire folder together; transfer with LocalSend.
Open PoliticiansNeverLie.exe. Both computers must use this version.
Host: Create Room. Client: Join Room with the same room name.
Host one-time setup: configure OPENAI_API_KEY as a Windows USER environment variable
using Windows Environment Variables settings. Do not put it in package files or chat.
Only the Host backend reads that credential. Missing configuration blocks Host startup
with an explicit setup message; configure it and press Retry. Client needs no API key.
Optional Host model settings: OPENAI_SPEECH_MODEL=gpt-6.1-terra,
OPENAI_ADVISOR_MODEL=gpt-6-luna. Defaults are built in; no key is supplied.
Internet required for Photon and Host OpenAI API; API usage incurs account charges.
Host requires working OpenAI billing, model access and sufficient rate limits.
No Unity Hub, system Python/.NET, Ollama or Llama installation is required.
Each computer runs its OWN offline Whisper Small CPU INT8 STT on localhost:8765.
Host additionally runs PoliticalAI on localhost:5166. Never expose those ports publicly.
The supervisor owns and cleans up only its own child services. Unrelated services
on occupied ports are never killed. One packaged game per Windows user is preserved.
Old M6/Classic60/RevisionPhase1 services are incompatible; close them normally first.

Preserved game: Izmir 150000, Konya 120000, Erzincan 75000, random order; 345000 voters.
Two 40-second stage slots per city, six total. Simultaneous counterpropaganda.
60 FPS, 120-second AI invalidation, Ready preparation/review/summary; 5-second HAZIRLAN countdown immediately before each stage slot, count30, phone15, balcony60.
Phase5C: eligible close election results can trigger one private Secretary call per city/player.
Approve/reject within the existing 15 seconds. Rule-generated, no extra API call. Desk phones still work.
Optional Secretary advisor: ask during preparation, speech review or city summary.
Current public city, own Overall and current completed-turn feedback only. Ready never waits for advice.
Phase3 remote counter voice distance-based band-pass and stage PA are preserved.
Whisper/STT, voice transport, crowd audio, AI scoring, privacy and endings remain unchanged.
Phase5A preserved: Turkish compact UI, Secretary, dollar display, hand-held single-shot finale with left click; election TV view starts unobstructed.
Phase4B preserved: Tab releases the cursor; click the small microphone icon in the lower-right HUD to mute/unmute.
Mute suppresses local voice and STT input, not the other player or game sound. New matches start unmuted.
Phase4A retained: equal-weight valid stage Overall; city-aligned specialization transfer capped at 3pp once at lock.
API failures never receive substitute scores. An invalid atomic slot has no lasting effect.
Physical two-PC microphone acceptance remains manual. Preserve licenses/audio credits.
Logs: %LOCALAPPDATA%/PoliticiansNeverLie/Deployment.
''',encoding='utf-8')
  (dest/'.assembling').unlink(missing_ok=True)
  inv=inventory(dest);oldinv=json.loads((ev/(role+'-original-manifest.json')).read_text())
  for n,v in inv.items():
   if n.startswith('Runtime/STT/'):assert v==oldinv[n],n
  assert inventory(old/role)==oldinv,'Previous verified package changed'
  assert not (dest/'Runtime/Ollama').exists()
  if role=='Client':assert not (dest/'Runtime/PoliticalAI').exists()
  assert inv['PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll']['sha256']==sha(base/'Deliverables/Release/PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll')
  (ev/(role+'-manifest.json')).write_text(json.dumps(inv,indent=2))
  row={'role':role,'path':str(dest),'files':len(inv),'bytes':sum(x['size'] for x in inv.values()),'originalUnchanged':True,'STTByteIdentical':True,'backendContract':'Phase5B.SpeechTiming.1','gameSHA256':inv['PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll']['sha256']}
  summary.append(row);print(json.dumps(row),flush=True)
 (ev/'package-summary.json').write_text(json.dumps(summary,indent=2))
else:raise SystemExit('--runtimes or --game required')
