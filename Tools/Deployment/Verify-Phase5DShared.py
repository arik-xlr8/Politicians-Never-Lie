from pathlib import Path
import hashlib,json,re
r=Path('D:/PNL_Distribution/Phase5D_Unified');win=r/'Windows/Game';mac=r/'macOS/Game/PoliticiansNeverLie.app/Contents/Resources/PNL';old=Path('D:/PNL_Distribution/Phase5C_SecretaryCall/Host')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
shared={}
for rel in ['Runtime/STT/server.py','Runtime/STT/model/config.json','Runtime/STT/model/model.bin','Runtime/STT/model/tokenizer.json','Runtime/STT/model/vocabulary.txt']:
 assert sha(win/rel)==sha(mac/rel)==sha(old/rel),rel;shared[rel]=sha(win/rel)
rag=0
for p in (win/'Runtime/Services/KnowledgeBase/Approved').rglob('*'):
 if p.is_file():rel=p.relative_to(win);assert sha(p)==sha(mac/rel),rel;rag+=1
versions={}
for platform,root in [('Windows',win),('macOS',mac)]:
 v={}
 for p in (root/'Runtime/STT/python').rglob('METADATA'):
  if not p.is_file():continue
  t=p.read_text(encoding='utf-8',errors='replace');n=re.search(r'^Name: (.+)$',t,re.M);a=re.search(r'^Version: (.+)$',t,re.M)
  if n and a:v[re.sub('[-_.]+','-',n[1].strip().lower())]=a[1].strip()
 versions[platform]=v
critical=['faster-whisper','ctranslate2','av','numpy','tokenizers','huggingface-hub','onnxruntime']
for k in critical:assert versions['Windows'][k]==versions['macOS'][k],k
(r/'Verification/shared-stt-rag-contracts.json').write_text(json.dumps({'result':'PASS','baseline_model_server_hashes':shared,'critical_stt_versions_match':{k:versions['Windows'][k] for k in critical},'approved_knowledge_files':rag,'platform_packages':versions},indent=2))
print('PASS same baseline STT/model, native package versions and RAG: ',rag)
