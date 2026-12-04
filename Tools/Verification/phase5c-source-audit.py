from pathlib import Path
import json,hashlib,subprocess
r=Path('D:/PNL_Distribution/Phase5C_SecretaryCall');s=r/'Source';ev=r/'evidence'
b=json.loads((ev/'phase5b-baseline.json').read_text());old=Path(b['source'])
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
for n,h in b['files'].items():assert (old/n).is_file() and sha(old/n)==h,'Prior source changed: '+n
changed=[n for n,h in b['files'].items() if not (s/n).is_file() or sha(s/n)!=h]
allowed={
'Assets/Game/Editor/RevisionPhase1Checks.cs',
'Assets/Game/Scripts/Networking/FusionLauncher.Assistant.cs',
'Assets/Game/Scripts/Networking/FusionLauncher.UI.cs',
'Assets/Game/Scripts/Networking/FusionLauncher.cs',
'Assets/Game/Scripts/Networking/MatchController.Phone.cs',
'Assets/Game/Scripts/Networking/MatchController.cs',
'Assets/Game/Scripts/Networking/PhoneSpendingLedger.cs',
'Assets/Game/Scripts/Presentation/PresentationAudio.cs',
'Tools/Verification/RevisionCampaignSmokeProbe.cs'}
assert set(changed)<=allowed,changed
critical={n:h for n,h in b['files'].items() if n.startswith(('Assets/Game/Scripts/AI/','Assets/Game/Scripts/Speech/','Backend/PoliticalAI/','Tools/SpeechToText/')) or
(n.startswith('Assets/Game/Scripts/Networking/') and any(x in n for x in ('Voice','Overall','Specialization','Election','Runoff','Victory','Warehouse','Campaign','ActionPlan','LiveMcp','RallyPlayer')))}
for n,h in critical.items():assert sha(s/n)==h,n
assert not list((s/'Assets/Game').rglob('*SmokeProbe*.cs'))
status=subprocess.check_output(['git','-C',str(s),'status','--porcelain=v1','-z']).decode('utf-8').split('\0')
(ev/'source-scope-audit.json').write_text(json.dumps({'result':'PASS','baselineFiles':len(b['files']),'unchanged':len(b['files'])-len(changed),'changed':changed,
'criticalFilesUnchanged':len(critical),'critical':critical,'priorSourceIntact':True,'temporaryDriversInAssets':0,'branch':subprocess.check_output(['git','-C',str(s),'branch','--show-current']).decode().strip()},indent=2))
print('PASS exact Phase5B source intact;',len(changed),'approved existing file changes;',len(critical),'critical files byte-identical; no temporary drivers in Assets')
