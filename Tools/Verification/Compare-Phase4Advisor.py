import os, pathlib, subprocess, json, urllib.request, time, threading, uuid, sys
root=pathlib.Path(r'D:\PNL_Distribution\Phase4_AIAdvisor')
old=pathlib.Path(r'D:\PNL_Distribution\Phase3_Audio\Host\Runtime\PoliticalAI')
prefix='baseline'
if '--after' in sys.argv:
 old=root/'Source/Backend/PoliticalAI/bin/Debug/net9.0';prefix='after'
if '--unestablished' in sys.argv:
 old=root/'Source/Backend/PoliticalAI/bin/Debug/net9.0';prefix='unestablished'
env=os.environ.copy(); key=uuid.uuid4().hex+uuid.uuid4().hex
env.update(PNL_MCP_HOST_KEY=key,Commander__LocalServerUrl='http://127.0.0.1:5174',PNL_OPENAI_USAGE_LOG=str(root/f'evidence/{prefix}-usage.jsonl'),TEMP=str(root/'Temp'),TMP=str(root/'Temp'))
def req(route,body=None,token=None):
 h={'Content-Type':'application/json'}
 h.update({'Authorization':'Bearer '+token} if token else {'X-PNL-Host-Key':key})
 r=urllib.request.Request('http://127.0.0.1:5174'+route,data=None if body is None else json.dumps(body).encode(),headers=h)
 with urllib.request.urlopen(r,timeout=95) as f:return json.load(f)
log=open(root/f'evidence/{prefix}-backend.log','w'); p=subprocess.Popen([str(old/'PoliticalAI.exe')],cwd=old,env=env,stdout=log,stderr=log,creationflags=subprocess.CREATE_NO_WINDOW)
stop=threading.Event(); rows=[]
try:
 for i in range(100):
  try:req('/api/live/health');break
  except Exception:time.sleep(.2)
 sid=uuid.uuid4().hex; caps=req('/api/live/open',dict(sessionId=sid,playerOne=1,playerTwo=2))
 def scores(v):return dict(zip(['communist','capitalist','liberal','socialist','democrat','fascist'],v))
 snap=dict(sessionId=sid,revision=1,city=dict(index=0,name='İzmir',population=150000,percentages=scores([10,20,15,25,25,5])),players=[dict(networkId=1,name='Çağrı',established=True,overall=scores([10,20,30,40,50,0])),dict(networkId=2,name='Şule',established=True,overall=scores([55,15,20,25,10,5]))],phase=dict(name='RoleTransition',speaker=0,counterpropagandist=0,remainingSeconds=0,speechIndex=0),events=[])
 if prefix=='unestablished':
  for player in snap['players']:player.update(established=False,overall=scores([0]*6))
  snap['phase'].update(name='CityPreparation',speechIndex=-1)
 req('/api/live/publish',snap)
 def tick():
  while not stop.wait(.75):
   snap['revision']+=1
   try:req('/api/live/publish',snap)
   except Exception:pass
 thread=threading.Thread(target=tick);thread.start()
 questions=[('one','Bu şehirde mevcut Overall profilimi koruyarak neye odaklanmalıyım? Şehir dağılımını ve Overall güncelleme kuralını birlikte değerlendir.'),('two','30 saniyelik konuşmamı bu şehirde kendi Overall profilime uygun nasıl yapılandırmalıyım?')]
 if prefix=='unestablished':questions=[('one','Bu şehirde ilk 30 saniyelik konuşmamda neye odaklanmalıyım? Overall ve önceki değerlendirmem açısından önerin ne?')]
 for who,q in questions:
  start=time.perf_counter()
  try:r=req('/api/commander/ask',dict(question=q),caps[who]);rows.append(dict(player=who,question=q,seconds=time.perf_counter()-start,result=r))
  except Exception as e:rows.append(dict(player=who,error=type(e).__name__,seconds=time.perf_counter()-start))
  print(json.dumps({'player':who,'seconds':rows[-1]['seconds'],'partial':rows[-1].get('result',{}).get('isPartial')},ensure_ascii=True),flush=True)
finally:
 stop.set()
 if 'thread' in globals():thread.join()
 p.terminate();p.wait(timeout=10);log.close()
 (root/f'evidence/{prefix}-advisor.json').write_text(json.dumps(dict(context=snap,rows=rows),ensure_ascii=False,indent=2),encoding='utf8')
