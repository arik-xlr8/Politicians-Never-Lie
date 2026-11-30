"""Limited actual llama3.1 acceptance over controlled authenticated PUBLIC state.
No speech scoring, no private match ledger, no writes to gameplay. Not two-PC acceptance.
"""
import json, os, secrets, subprocess, threading, time, uuid, urllib.request, urllib.error, sys
from pathlib import Path
root=Path(__file__).resolve().parents[2]
folder=root/'Logs/M3'/('model-'+uuid.uuid4().hex);folder.mkdir(parents=True)
base='http://127.0.0.1:5166'; key=secrets.token_hex(32);session=uuid.uuid4().hex
def call(route,body=None,token=None):
 headers={'Content-Type':'application/json'}
 if token:headers['Authorization']='Bearer '+token
 elif route.startswith('/api/live/'):headers['X-PNL-Host-Key']=key
 data=None if body is None else json.dumps(body,ensure_ascii=False).encode()
 try:
  with urllib.request.urlopen(urllib.request.Request(base+route,data,headers),timeout=100 if '/commander/' in route else 2) as r:return r.status,json.loads(r.read())
 except urllib.error.HTTPError as e:return e.code,json.loads(e.read())
try:call('/');raise RuntimeError('Existing backend preserved; port 5166 is in use')
except urllib.error.URLError:pass
env=os.environ.copy();env['PNL_MCP_HOST_KEY']=key
env['Logging__LogLevel__PoliticalAI.Commander']='Debug'
log=open(folder/'backend.log','w',encoding='utf-8')
p=subprocess.Popen(['dotnet',str(root/'Backend/PoliticalAI/bin/Debug/net9.0/PoliticalAI.dll')],cwd=root/'Backend/PoliticalAI',env=env,stdout=log,stderr=subprocess.STDOUT,creationflags=subprocess.CREATE_NO_WINDOW)
stop=threading.Event();fail=[]
try:
 for _ in range(100):
  if p.poll() is not None:raise RuntimeError('Backend startup failed; see backend.log')
  try:
   if call('/')[0]==200:break
  except urllib.error.URLError:time.sleep(.1)
 status,caps=call('/api/live/open',dict(sessionId=session,playerOne=1,playerTwo=2));assert status==200
 scores=dict(communist=10,capitalist=20,liberal=15,socialist=25,democrat=25,fascist=5)
 snapshot=dict(sessionId=session,revision=0,city=dict(index=0,name='İzmir',population=150000,percentages=scores),
  players=[dict(networkId=1,name='Çağrı',established=True,overall=dict(communist=11,capitalist=12,liberal=13,socialist=14,democrat=15,fascist=16)),dict(networkId=2,name='Şule',established=False,overall=dict.fromkeys(scores,0))],
  phase=dict(name='ElectionCounting',speaker=0,counterpropagandist=0,remainingSeconds=30,speechIndex=5),events=[])
 def publish():
  while not stop.is_set():
   snapshot['revision']+=1
   try:
    code,data=call('/api/live/publish',snapshot)
    if code!=200:fail.append(data)
   except Exception as e:fail.append(str(e))
   stop.wait(.5)
 thread=threading.Thread(target=publish);thread.start();time.sleep(.2)
 question='Sonraki telefon harcamasında en düşük maliyetli tek seçeneği öner. Bakiye bilinmiyor.'
 t=time.perf_counter();status,result=call('/api/commander/propose-phone',dict(question=question),caps['one']);seconds=time.perf_counter()-t
 record=dict(question=question,seconds=seconds,http=status,result=result)
 (folder/'real-plan.json').write_text(json.dumps(record,ensure_ascii=False,indent=2),encoding='utf-8')
 print('Real plan:',status,round(seconds,3),result.get('toolsUsed'),flush=True)
 assert status==200,(status,result)
 assert result['plan']['draft']['actions'][0]['type']=='phone_purchase'
 assert result['plan']['actor']==1
 assert result['plan']['draft']['sources']
 assert not fail,fail
 print('Evidence:',folder,flush=True)
finally:
 stop.set()
 if 'thread' in locals():thread.join(3)
 try:call('/api/live/close',dict(sessionId=session))
 except Exception:pass
 p.terminate();p.wait(10);log.close()
