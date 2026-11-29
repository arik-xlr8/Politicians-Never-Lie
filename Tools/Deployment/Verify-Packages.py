"""Read-only final artifact checks and hashes. Writes evidence only; no build deletion."""
from pathlib import Path
import hashlib,json,sys
root=Path(sys.argv[1]).resolve();dist=Path(sys.argv[2]).resolve()
def digest(p):
    h=hashlib.sha256()
    with p.open('rb') as f:
        for b in iter(lambda:f.read(4*1024*1024),b''):h.update(b)
    return h.hexdigest()
checks=[]
old=json.loads((root/'Logs/OneClick/verified-release-hashes.json').read_text(encoding='utf-8-sig'))
for path,sha in old.items():assert digest(root/path)==sha,path
checks.append(f'PASS all {len(old)} previously verified FinalPerformanceRelease files unchanged')
manifests={};sizes=[]
for role in ['Host','Client']:
    package=dist/role;manifest={}
    for p in package.rglob('*'):
        assert not p.is_symlink() and not p.is_junction(),p
        if not p.is_file():continue
        rel=p.relative_to(package).as_posix()
        assert not any(t in rel.lower() for t in ['smokeprobe','donotship','__pycache__','.pdb','deployment.tests']),rel
        manifest[rel]={'size':p.stat().st_size,'sha256':digest(p)}
    cfg=json.loads((package/'deployment.json').read_text(encoding='utf-8-sig'));assert cfg['role']==role
    assert 'Lib/site-packages' in (package/'Runtime/STT/python/python312._pth').read_text()
    for runtime in ['STT/python/python312.dll','Supervisor/coreclr.dll','Supervisor/hostfxr.dll']:
        assert (package/'Runtime'/runtime).is_file(),runtime
    if role=='Client':
        assert not (package/'Runtime/Ollama').exists() and not (package/'Runtime/PoliticalAI').exists()
    else:
        assert (package/'Runtime/PoliticalAI/coreclr.dll').is_file()
        assert (package/'Runtime/PoliticalAI/hostfxr.dll').is_file()
        model=package/'Runtime/Ollama/models';m=model/'manifests/registry.ollama.ai/library/llama3.1/8b'
        assert digest(m)==cfg['manifestDigest']
        doc=json.loads(m.read_text())
        for layer in [doc['config']]+doc['layers']:
            entry=manifest['Runtime/Ollama/models/blobs/'+layer['digest'].replace(':','-')]
            assert entry['sha256']==layer['digest'].split(':')[1] and entry['size']==layer['size']
    manifests[role]=manifest
    (dist/'evidence'/f'{role}-manifest.json').write_text(json.dumps(manifest,indent=2))
    sizes.append({'role':role,'files':len(manifest),'bytes':sum(v['size'] for v in manifest.values()),'gameSHA256':manifest['PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll']['sha256'],'path':str(package)})
    checks.append(f'PASS {role}: relative embedded runtime layout, no test files/PDB/cache/reparse links; exact model hashes (Host); no AI runtime (Client)')
game=dist/'staging/GameRelease';count=0
for p in game.rglob('*'):
    if not p.is_file() or 'DoNotShip' in str(p) or p.suffix=='.pdb':continue
    rel=p.relative_to(game).as_posix()
    assert manifests['Host'][rel]==manifests['Client'][rel],rel
    assert manifests['Host'][rel]['sha256']==digest(p),rel
    count+=1
checks.append(f'PASS all {count} shared clean Unity game files identical in Host and Client')
(dist/'evidence/package-sizes.json').write_text(json.dumps(sizes,indent=2))
(dist/'evidence/package-checks.txt').write_text('\n'.join(checks)+'\n')
print('\n'.join(checks));print(json.dumps(sizes,indent=2))
