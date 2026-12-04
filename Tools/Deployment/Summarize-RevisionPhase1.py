from pathlib import Path
import json,hashlib,statistics,re,datetime
base=Path('D:/PNL_Distribution/RevisionPhase1_3Cities30s_v1');ev=base/'evidence/packaging'
run=ev/'real-fusion-0c0a9fede78c444eb4a2d9e4ad1df1b5'
s=(run/'host-result.txt').read_text(encoding='utf-8-sig')
records=[]
for line in s.splitlines():
 m=re.search(r'REQUEST p=(\d+) segment=(-?\d+) final=(True|False) status=Complete queueAge=([\d,.]+) inference=([\d,.]+)',line)
 if m:records.append({'player':int(m[1]),'segment':int(m[2]),'final':m[3]=='True','ageSeconds':float(m[4].replace(',','.')),'inferenceSeconds':float(m[5].replace(',','.'))})
assert len(records)==6 and len({(x['player'],x['segment'],x['final']) for x in records})==6
assert sum(x['final'] for x in records)==2 and all(x['inferenceSeconds']>.01 for x in records)
for role in ['host','client']:
 assert 'PASS full 30s dual-stream slot outcome=Valid' in (run/f'{role}-result.txt').read_text()
lines=s.splitlines()
def stamp(line):return datetime.datetime.fromisoformat(line.split()[0][:26]+'+00:00')
start=stamp(next(x for x in lines if 'PHASE RallySpeech' in x))
end=stamp(next(x for x in lines if 'PHASE AwaitingFinalEvaluation' in x))
valid=stamp(next(x for x in lines if 'PASS full' in x))
summary={'result':'PASS','backend':'Revision packaged PoliticalAI; unchanged model/rubric; existing compatible installed Ollama reused','model':'llama3.1:8b','realInference':True,'physicalMicrophone':False,'processes':2,'headless':True,'speechSecondsObserved':(end-start).total_seconds(),'secondsAfterSpeechToValid':(valid-end).total_seconds(),'successfulEvaluations':6,'maxAgeSeconds':max(x['ageSeconds'] for x in records),'meanInferenceSeconds':statistics.mean(x['inferenceSeconds'] for x in records),'minInferenceSeconds':min(x['inferenceSeconds'] for x in records),'maxInferenceSeconds':max(x['inferenceSeconds'] for x in records),'records':records}
(ev/'real-inference-summary.json').write_text(json.dumps(summary,indent=2))
print(json.dumps({k:v for k,v in summary.items() if k!='records'}),flush=True)
def sha(p):
 h=hashlib.sha256()
 with p.open('rb') as f:
  for b in iter(lambda:f.read(8*1024*1024),b''):h.update(b)
 return h.hexdigest()
checks=[]
for role in ['Host','Client']:
 expected=json.loads((ev/f'{role}-manifest.json').read_text())
 root=base/role;actual={}
 for p in root.rglob('*'):
  assert not p.is_symlink() and not p.is_junction(),str(p)
  if p.is_file():actual[p.relative_to(root).as_posix()]={'size':p.stat().st_size,'sha256':sha(p)}
 assert actual==expected,'Runtime changed package contents: '+role
 checks.append({'role':role,'files':len(actual),'allFilesUnchangedAfterStartupTests':True,'reparsePoints':0})
 print('PASS post-test complete package hash verification: '+role,flush=True)
(ev/'post-test-integrity.json').write_text(json.dumps(checks,indent=2))
