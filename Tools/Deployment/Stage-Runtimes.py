"""Build-machine tool only. Explicit source/destination; never delete existing builds."""
from pathlib import Path
import hashlib,json,shutil,sys,zipfile,importlib.metadata as metadata

root=Path(sys.argv[1]).resolve(); target=Path(sys.argv[2]).resolve()
assert target.name=='PNL_Distribution' and target.drive.upper()=='D:'
stage=target/'staging'; downloads=target/'downloads'; common=stage/'CommonRuntime'
def copy(source,dest):
    dest.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(source,dest)
def tree(source,dest):
    shutil.copytree(source,dest,dirs_exist_ok=True,ignore=shutil.ignore_patterns('__pycache__','*.pyc','pip','pip-*.dist-info'))
def sha(p):
    h=hashlib.sha256()
    with p.open('rb') as f:
        for b in iter(lambda:f.read(4*1024*1024),b''):h.update(b)
    return h.hexdigest()
ollama_zip=downloads/'ollama-windows-amd64.zip'
assert sha(ollama_zip)=='ca97292ac1e9acc77fcf473bb2741fa6acd12e3798f261b419680068b7cc4c16'
ollama=stage/'Ollama';ollama.mkdir(exist_ok=True)
with zipfile.ZipFile(ollama_zip) as z:z.extractall(ollama)
stt=common/'STT'; python=stt/'python'; python.mkdir(parents=True,exist_ok=True)
with zipfile.ZipFile(downloads/'python-3.12.3-embed-amd64.zip') as z:z.extractall(python)
(python/'python312._pth').write_text('python312.zip\n.\nLib/site-packages\nimport site\n',encoding='utf-8')
site=root/'Temp/Task4/venv/Lib/site-packages';tree(site,python/'Lib/site-packages')
copy(root/'Tools/SpeechToText/server.py',stt/'server.py')
model=root/'Temp/Task4/models/models--Systran--faster-whisper-small/snapshots/536b0662742c02347bc0e980a01041f333bce120'
for name in ['config.json','model.bin','tokenizer.json','vocabulary.txt']:copy(model/name,stt/'model'/name)
assert (stt/'model/model.bin').stat().st_size==483546902
# App-local Microsoft CRT 14.44 from verified official archive. VS 14.36 crashed ONNX.
vc=ollama/'lib/ollama/cuda_v12'
for dll in vc.glob('*140*.dll'):copy(dll,python/dll.name)
notices=common/'Licenses';notices.mkdir(parents=True,exist_ok=True)
copy(Path('C:/Program Files/Microsoft Visual Studio/2022/Community/Licenses/1055/Redist.txt'),notices/'Microsoft-VC-REDIST.txt')
copy(Path('C:/Python312/LICENSE.txt'),notices/'Python-LICENSE.txt')
inventory=[]
for d in metadata.distributions(path=[str(site)]):
    if d.metadata['Name'].lower()=='pip':continue
    license_files=[]
    for entry in d.files or []:
        if any(x in str(entry).lower() for x in ['license','licence','notice','copying']):
            src=Path(d.locate_file(entry))
            if src.is_file() and src.suffix!='.pyc':
                out=notices/'PythonPackages'/str(entry);copy(src,out);license_files.append(str(out.relative_to(common)))
    inventory.append({'name':d.metadata['Name'],'version':d.version,'license':d.metadata.get('License-Expression') or d.metadata.get('License'),'home':d.metadata.get('Home-page'),'projectUrls':d.metadata.get_all('Project-URL'),'licenseFiles':license_files})
(notices/'python-dependencies.json').write_text(json.dumps(inventory,indent=2),encoding='utf-8')
models=Path.home()/'.ollama/models'; manifest=models/'manifests/registry.ollama.ai/library/llama3.1/8b'
doc=json.loads(manifest.read_text());copy(manifest,ollama/'models'/manifest.relative_to(models))
for layer in [doc['config']]+doc['layers']:
    name=layer['digest'].replace(':','-');src=models/'blobs'/name
    assert src.stat().st_size==layer['size'] and sha(src)==layer['digest'].split(':')[1],name
    copy(src,ollama/'models/blobs'/name)
    if layer['mediaType'].endswith('.license'):copy(src,notices/'Llama-3.1-License-and-Use-Policy.txt')
api_digest=next((l['digest'].split(':')[1] for l in doc['layers'] if l['mediaType']=='application/vnd.docker.distribution.manifest.v2+json'),sha(manifest))
(stage/'model-digest.txt').write_text(api_digest)
(stage/'manifest-digest.txt').write_text(sha(manifest))
(notices/'NOTICE-Llama.txt').write_text('Built with Llama\nLlama 3.1 is licensed under the Llama 3.1 Community License, Copyright © Meta Platforms, Inc. All Rights Reserved.\n',encoding='utf-8')
evidence={'pythonArchiveSHA256':sha(downloads/'python-3.12.3-embed-amd64.zip'),'ollamaArchiveSHA256':sha(ollama_zip),'llamaManifestDigest':sha(manifest),'whisperFiles':{p.name:{'bytes':p.stat().st_size,'sha256':sha(p)} for p in (stt/'model').iterdir()}}
(target/'evidence/runtime-inputs.json').write_text(json.dumps(evidence,indent=2),encoding='utf-8')
print('Staged embedded Python/dependencies, actual offline Whisper files, official Ollama archive and verified existing Llama blobs.')
