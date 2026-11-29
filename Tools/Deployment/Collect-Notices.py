"""Build-machine inventory only; does not alter any runtime or installed service."""
from pathlib import Path
import json, shutil, sys, xml.etree.ElementTree as ET
dist=Path(sys.argv[1]).resolve(); root=Path(sys.argv[2]).resolve()
assert dist.name=='PNL_Distribution'
notices=dist/'staging/CommonRuntime/Licenses'
deps=json.loads((dist/'staging/PoliticalAI/PoliticalAI.deps.json').read_text())
records=[]
for key,info in deps['libraries'].items():
    if info['type']!='package': continue
    name,version=key.split('/')
    package=dist/'staging/nuget'/name.lower()/version
    nuspec=next(package.glob('*.nuspec'),None)
    if not nuspec: raise RuntimeError('Missing package provenance: '+key)
    doc=ET.parse(nuspec)
    for node in doc.iter():node.tag=node.tag.split('}')[-1]
    meta=doc.getroot().find('metadata')
    def field(tag):
        element=meta.find(tag)
        return element.text if element is not None else None
    dest=notices/'NuGet'/key.replace('/','-');dest.mkdir(parents=True,exist_ok=True)
    shutil.copy2(nuspec,dest/nuspec.name)
    files=[]
    for p in package.rglob('*'):
        if p.is_file() and any(s in p.name.lower() for s in ['license','notice','copying']):
            out=dest/p.relative_to(package);out.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,out);files.append(str(out.relative_to(notices)))
    records.append({'name':name,'version':version,'license':field('license'),'licenseURL':field('licenseUrl'),'projectURL':field('projectUrl'),'copyright':field('copyright'),'noticeFiles':files})
(notices/'nuget-dependencies.json').write_text(json.dumps(records,indent=2),encoding='utf-8')
py=json.loads((notices/'python-dependencies.json').read_text())
for record in py:
    record['licenseFiles']=[p for p in record['licenseFiles'] if not p.endswith('.pyc')]
(notices/'python-dependencies.json').write_text(json.dumps(py,indent=2),encoding='utf-8')
shutil.copy2(root/'VISUAL_PHASE_4_AUDIO_CREDITS.txt',notices/'GAME_AUDIO_CREDITS.txt')
shutil.copy2(dist/'evidence/ffmpeg-meta.json',notices/'FFmpeg-binary-configuration.json')
lines=['# Exact bundled dependency inventory','','Private local testing only. This is an inventory and documented redistribution basis, not public-release clearance. See unresolved conditions below.','','## Top-level components','',
'| Component | Version / origin | Included license / restrictions |','|---|---|---|',
'| Unity game | Unity 6000.3.9f1; OneClick.1 | Compiled player only; existing Unity, Photon Fusion and Asset Store terms. No editable third-party asset packs. |',
'| CPython | Official embeddable 3.12.3 win-amd64 | PSF/Python notices in Python-LICENSE.txt; no system install/pip used at runtime. |',
'| Whisper Small | Systran snapshot 536b0662742c02347bc0e980a01041f333bce120 | MIT; materialized existing cached model, no changed model. |',
'| .NET / ASP.NET | Self-contained 9.0.6 win-x64 | MIT plus runtime third-party notices. No system framework required. |',
'| Ollama | Official standalone Windows ZIP 0.40.18 | MIT plus bundled llama.cpp, Go, GPU/native notices. |',
'| Llama | Existing llama3.1:8b, 4,920,738,944-byte primary weights | Llama 3.1 Community License and AUP; NOTICE and Built with Llama attribution included. Not MIT. |',
'| MSVC runtime | App-local 14.44.35211.0 from official Ollama ZIP | Microsoft Visual C++ redistribution conditions; installed licensed VS Community REDIST list retained. Not an open-source blanket permission. |',
'| FFmpeg native DLLs in PyAV | Runtime reports 9.0.2 / LGPL version 3 or later | LGPLv3 text, exact upstream release source tarball, configuration recorded. External codec/native source provenance needs public-release review. |',
'| NVIDIA CUDA libraries | Unchanged official Ollama archive libraries | NVIDIA CUDA EULA retained; driver is an OS prerequisite, not bundled. |','',
'## Python packages (exact existing tested environment)','','| Name | Version | Package metadata license |','|---|---|---|']
for p in py: lines.append('| '+p['name']+' | '+p['version']+' | '+(p['license'] or 'See included upstream license; metadata unspecified')+' |')
lines+=['','Full upstream URLs and notice paths: `python-dependencies.json`. Source modules ship unchanged in the runtime; native DLLs retain their own notices. CTranslate2, FlatBuffers and Tokenizers notices supplement missing wheel metadata.','','## Backend NuGet dependencies','','| Name | Version | NuGet declared license |','|---|---|---|']
for p in records:lines.append('| '+p['name']+' | '+p['version']+' | '+str(p['license'])+' |')
lines+=['','Exact nuspecs/copyrights and available notices are retained under `NuGet`; full records in `nuget-dependencies.json`. Apache-2.0, MIT, runtime and ASP.NET notices are included separately where the NuGet archive only declares a license expression.','','## Provenance / redistribution references','',
'- Python official archive: https://www.python.org/ftp/python/3.12.3/python-3.12.3-embed-amd64.zip',
'- Ollama standalone support: https://github.com/ollama/ollama/blob/main/docs/windows.mdx',
'- Exact Ollama archive: https://github.com/ollama/ollama/releases/download/v0.40.18/ollama-windows-amd64.zip',
'- Ollama MIT: https://github.com/ollama/ollama/blob/main/LICENSE',
'- Llama license/AUP: https://github.com/meta-llama/llama-models/tree/main/models/llama3_1',
'- Whisper MIT: https://huggingface.co/Systran/faster-whisper-small/blob/main/README.md',
'- FFmpeg license and compliance: https://ffmpeg.org/legal.html',
'- FFmpeg source included: https://ffmpeg.org/releases/ffmpeg-9.0.2.tar.xz',
'- MSVC redistribution: https://learn.microsoft.com/en-us/cpp/windows/redistributing-visual-cpp-files?view=msvc-170',
'- NVIDIA CUDA terms: https://docs.nvidia.com/cuda/eula/index.html','',
'## Unresolved conditions — no public/Steam distribution clearance','',
'Existing phone/ambient/crowd audio provenance remains UNVERIFIED (see GAME_AUDIO_CREDITS.txt); Vincent Sevedge CC BY 3.0 attribution is retained. The user expressly authorized these assets for private local testing only.',
'FFmpeg reports LGPLv3 but its configure string also names x264/x265 and other codecs. We have not independently rebuilt or audited all transitive native components, their exact source revisions, patent terms or relinking obligations. Including the FFmpeg source archive alone is NOT claimed to close every native source-distribution obligation.',
'NVIDIA and Microsoft redistribution eligibility/conditions, Llama license/AUP obligations, Unity/Fusion/Asset Store entitlements and all native transitive licenses require a dedicated public-release audit. These are not assumed to be covered by Ollama MIT or PyAV BSD. The current folders are same-owner private local test artifacts, not publicly cleared redistributables.',
'If redistribution approval for a bundled component cannot be obtained, keep it out of the public package. A separately approved installer/user-provided runtime with identity-checked reuse is the fallback; that fallback is NOT fully self-contained and must be labeled accordingly. No fallback installation or alternate model was silently substituted here.','']
(root/'ONE_CLICK_DEPENDENCY_INVENTORY.md').write_text('\n'.join(lines),encoding='utf-8')
shutil.copy2(root/'ONE_CLICK_DEPENDENCY_INVENTORY.md',notices/'DEPENDENCY_INVENTORY.md')
print('Inventoried',len(py),'Python and',len(records),'NuGet packages; retained source/notices and explicit public-release limitations.')
