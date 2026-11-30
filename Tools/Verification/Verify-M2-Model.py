"""Limited actual llama3.1 acceptance over controlled authenticated PUBLIC state.
No speech scoring, no private match ledger, no writes to gameplay. Not two-PC acceptance.
"""
import json, os, secrets, subprocess, threading, time, uuid, urllib.request, urllib.error, sys
from pathlib import Path
root=Path(__file__).resolve().parents[2]
folder=root/'Logs/M2'/('model-'+uuid.uuid4().hex);folder.mkdir(parents=True)
base='http://127.0.0.1:5166'; key=secrets.token_hex(32);session=uuid.uuid4().hex
def call(route,body=None,token=None):
 headers={'Content-Type':'application/json'}
 if token:headers['Authorization']='Bearer '+token
 elif route.startswith('/api/live/'):headers['X-PNL-Host-Key']=key
 data=None if body is None else json.dumps(body,ensure_ascii=False).encode()
 try:
  with urllib.request.urlopen(urllib.request.Request(base+route,data,headers),timeout=100 if route.endswith('/ask') else 2) as r:return r.status,json.loads(r.read())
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
  phase=dict(name='WaitingForBothPlayersReady',speaker=0,counterpropagandist=0,remainingSeconds=0,speechIndex=5),events=[])
 def publish():
  while not stop.is_set():
   snapshot['revision']+=1
   try:
    code,data=call('/api/live/publish',snapshot)
    if code!=200:fail.append(data)
   except Exception as e:fail.append(str(e))
   stop.wait(.5)
 thread=threading.Thread(target=publish);thread.start();time.sleep(.2)
 cases=[
 ('overall','İlk Overall nasıl oluşur ve sonraki konuşmalarda nasıl güncellenir?',{'search_game_knowledge'}),
 ('phone','Telefonla çiğ köfte almanın PartyCredits maliyeti ve yayımlanmış etki aralığı nedir?',{'search_game_knowledge'}),
 ('socialism','Oyunumuzda sosyalizm ideoloji ekseni neyi temsil ediyor?',{'search_game_knowledge'}),
 ('compound','Bu şehrin kamusal ideoloji dağılımını ve iki oyuncunun mevcut Overall profillerini incele. Overall güncelleme kurallarına göre tutarlı konuşma için öneri ver.',{'get_current_city_public','get_public_overall_profiles','search_game_knowledge'})]
 for name,question,expected in cases:
  if len(sys.argv)>1 and name not in sys.argv[1:]:continue
  t=time.perf_counter();status,result=call('/api/commander/ask',dict(question=question),caps['one']);seconds=time.perf_counter()-t
  record=dict(case=name,question=question,expectedTools=sorted(expected),seconds=seconds,http=status,result=result)
  (folder/(name+'.json')).write_text(json.dumps(record,ensure_ascii=False,indent=2),encoding='utf-8')
  print(name,status,round(seconds,3),result.get('toolsUsed'),result.get('synthesisStatus'),result.get('warnings'),flush=True)
  assert status==200,(status,result)
  assert set(result['toolsUsed'])==expected,(name,result['toolsUsed'])
  assert result['sources'] and not result['isMock'] and not result['isTestData']
 assert not fail,fail
 print('Evidence:',folder,flush=True)
finally:
 stop.set()
 if 'thread' in locals():thread.join(3)
 try:call('/api/live/close',dict(sessionId=session))
 except Exception:pass
 p.terminate();p.wait(10);log.close()
