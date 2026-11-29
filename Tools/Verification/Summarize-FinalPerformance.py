from pathlib import Path
import csv,json
root=Path('Logs/FinalPerformance')
rows=[];runs=[]
for folder in sorted(root.glob('FinalPerformance*-*')):
    if not folder.is_dir():continue
    for file in folder.glob('*-profile.jsonl'):
        values=[json.loads(line) for line in file.read_text(encoding='utf-8-sig').splitlines()]
        c=next((v for v in values if v['kind']=='conditions'),None)
        if not c or 'Null' in c['gpu']:continue
        complete=any(v['kind']=='PASS' for v in values)
        runs.append({'folder':str(folder),'peer':file.stem.split('-')[0],'complete':complete,'conditions':c})
        if not complete:continue
        for v in values:
            if v['kind']!='measurement':continue
            row={'run':folder.name,'peer':file.stem.split('-')[0],'width':c['width'],'height':c['height'],'development':c['development'],'stage':v['stage'],'fps':v['fps'],'gcCollections':v['gc0'],'managedStart':v['managedStart'],'managedEnd':v['managedEnd'],'activeRenderers':v['renderers'],'animators':v['animators'],'audioSources':v['audioSources'],'rallyNPCs':v['logicalNPCs'],'crowdDrawCalls':v['instancedCrowdCalls'],'initialOrTransitionMaxMs':v['transitionMaxMs']}
            # One D3D11 timestamp anomaly exceeded the entire capture window.
            # Raw evidence is retained; reject the whole affected GPU aggregate.
            row['gpuAggregateValid']=bool(v.get('gpuMs')) and v['gpuMs']['max'] < 10000
            for key in ['frameMs','cpuMainMs','cpuRenderMs','gpuMs','gcBytes','drawCalls','batches']:
                valid=v.get(key) and (key!='gpuMs' or row['gpuAggregateValid'])
                for stat in ['samples','mean','median','p95','p99','max']:row[key+'_'+stat]=v[key][stat] if valid else None
            for section in v['sections']:row[section['name']+'_ms']=section['meanMsPerFrame'];row[section['name']+'_maxCallMs']=section['maxCallMs']
            rows.append(row)
with (root/'measurements.csv').open('w',newline='',encoding='utf-8') as f:
    writer=csv.DictWriter(f,fieldnames=list(rows[0]));writer.writeheader();writer.writerows(rows)
(root/'runs.json').write_text(json.dumps(runs,indent=2),encoding='utf-8')
print('Complete rendered runs:',sum(x['complete'] for x in runs),'measurement rows:',len(rows))
for run in runs:
    if not run['complete']:continue
    group=[x for x in rows if x['run']==Path(run['folder']).name]
    print(Path(run['folder']).name,len(group),'min FPS',round(min(x['fps'] for x in group),1),'worst p99',round(max(x['frameMs_p99'] for x in group),3))
