"""One warmup and one existing-rubric request. External load only; never game results."""
import argparse,json,time,urllib.request,urllib.error,uuid
from pathlib import Path
p=argparse.ArgumentParser();p.add_argument('--output',required=True);p.add_argument('--folder');p.add_argument('--url',default='http://127.0.0.1:5166');args=p.parse_args()
out=Path(args.output)
def post(path,body):
    began=time.time()
    try:
        request=urllib.request.Request(args.url+path,json.dumps(body,ensure_ascii=False).encode(),{'Content-Type':'application/json'})
        with urllib.request.urlopen(request,timeout=125) as r: status=r.status;value=json.load(r)
    except Exception as e:status=0;value=str(e)
    return {'startUnixMs':began*1000,'endUnixMs':time.time()*1000,'status':status,'response':value}
if not args.folder:
    result={'mode':'warmup','result':post('/api/speech/warmup',{})}
else:
    stage=Path(args.folder)/'stage.txt';deadline=time.time()+150
    while time.time()<deadline:
        if stage.exists() and stage.read_text()=='5':break
        time.sleep(.05)
    else:raise RuntimeError('No pending performance window')
    time.sleep(3)
    corpus=json.loads(Path('Tools/Verification/speech-calibration-corpus.json').read_text(encoding='utf-8-sig'))
    f=next(x for x in corpus['fixtures'] if x['id']=='tr_coherent_first')
    body={'text':f['text'],'previousContext':'','gameplay':True,'identity':{'requestId':uuid.uuid4().hex,'match':uuid.uuid4().hex,'city':0,'speech':0,'startTick':100,'player':1,'role':'Speaker','segment':-1,'final':True}}
    result={'mode':'external existing-rubric GPU workload; no game mutation','fixture':f['id'],'request':body,'result':post('/api/speech/evaluate',body)}
out.write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8');print(result['mode'],result['result']['status'],(result['result']['endUnixMs']-result['result']['startUnixMs'])/1000,flush=True)
