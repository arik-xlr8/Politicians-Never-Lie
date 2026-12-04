from pathlib import Path
import hashlib,json,re
root=Path(r'D:\PNL_Distribution\Phase5C_SecretaryCall');old=Path(r'D:\PNL_Distribution\Phase5B_SpeechTiming');ev=root/'evidence'
def sha(p):
 h=hashlib.sha256()
 with p.open('rb') as f:
  for b in iter(lambda:f.read(8*1024*1024),b''):h.update(b)
 return h.hexdigest()
def inv(p):return {f.relative_to(p).as_posix():{'size':f.stat().st_size,'sha256':sha(f)} for f in p.rglob('*') if f.is_file()}
base=json.loads((ev/'phase5b-baseline.json').read_text())
for item in base['overlay']:
 p=old/'Source'/item['path']
 assert (not p.exists()) if item.get('deleted') else sha(p)==item['sha256'],item['path']
for item in base['overlay']:
 if 'PhotonAppSettings.asset' in item['path']:assert sha(root/'Source'/item['path'])==item['sha256'],'Photon local configuration changed'
count=0;hits=[];bad=[];benign=[];summary=[]
for role in ('Host','Client'):
 manifest=json.loads((ev/f'packaging/{role}-manifest.json').read_text())
 actual=inv(root/role);assert actual==manifest,'Post-startup package mutation '+role
 for n,v in actual.items():
  count+=1;p=root/role/n
  if p.suffix in ('.cs','.pdb','.gguf') or p.name=='.env' or p.name.startswith('.env.') or any(x in n.lower() for x in ('smokeprobe','ollama','donotship')):bad.append(role+'/'+n)
  with p.open('rb') as stream:
   tail=b''
   for block in iter(lambda:stream.read(1024*1024),b''):
    data=tail+block
    if re.search(rb'sk-(?:proj-|svcacct-)?[A-Za-z0-9_-]{40,}',data) or re.search(rb's\x00k\x00-\x00(?:[A-Za-z0-9_-]\x00){40,}',data):
     prior=old/role/n
     if p.name=='System.Private.CoreLib.dll' and prior.is_file() and v['sha256']==sha(prior):benign.append({'file':role+'/'+n,'reason':'Unchanged .NET framework binary contains broad pattern match, not added credential'})
     else:hits.append(role+'/'+n)
     break
    tail=data[-256:]
 assert not(root/role/'.assembling').exists()
 summary.append({'role':role,'files':len(actual),'bytes':sum(v['size'] for v in actual.values()),'afterStartupUnchanged':True})
assert not hits and not bad,(hits,bad)
assert not(root/'Client/Runtime/PoliticalAI').exists()
(ev/'package-safety.json').write_text(json.dumps({'result':'PASS','filesScanned':count,'unexplainedCredentialPatternHits':hits,'knownFrameworkPatternMatches':benign,'forbiddenFiles':bad,'clientHasBackend':False,'phase5bSourceOverlayIntact':True,'packages':summary},indent=2))
print('PASS: complete package hash stability after startup,',count,'files screened; no unexpected keys, local LLM or test drivers. Original Phase5B source overlay intact.')
