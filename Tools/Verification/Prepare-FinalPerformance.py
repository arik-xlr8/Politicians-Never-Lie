from pathlib import Path
import shutil,re,uuid
root=Path.cwd(); clone=root/'Logs/Task6/CleanProject'
# Clone-only instrumentation. Root gameplay source is never instrumented.
for base in ['Assets/Game/Scripts','Assets/Game/Editor']:
    for p in (root/base).rglob('*'):
        if p.is_file():shutil.copy2(p,clone/p.relative_to(root))
shutil.copy2(root/'Tools/Verification/FinalPerformanceSmokeProbe.cs',clone/'Assets/Game/Scripts/FinalPerformanceSmokeProbe.cs')
targets=[('FusionLauncher.UI.cs','OnGUI',0),('FusionLauncher.cs','Update',1),('RallyCrowdRenderer.cs','LateUpdate',2),('PoliticianMotion.cs','LateUpdate',3),('PresentationAudio.Events.cs','Update',4),('ElectionRoomPresentation.cs','Present',5),('RallyMicrophone.cs','Update',6),('WarehouseFallPresentation.cs','LateUpdate',7)]
for filename,method,index in targets:
    paths=list((clone/'Assets/Game/Scripts').rglob(filename))
    if len(paths)!=1:raise Exception(filename)
    p=paths[0];s=p.read_text(encoding='utf-8-sig')
    pattern=r'((?:private |public |protected )?void )'+method+r'\(([^)]*)\)\s*\{'
    m=re.search(pattern,s)
    if not m:raise Exception('Missing method '+str(p))
    params=m.group(2);args=','.join(x.strip().split()[-1] for x in params.split(',') if x.strip())
    wrapper=m.group(1)+method+'('+params+'){ using(new FinalPerformanceSmokeProbe.Scope('+str(index)+')) Profiled'+method+'('+args+'); }\n    '+m.group(1)+'Profiled'+method+'('+params+') {'
    s=s[:m.start()]+wrapper+s[m.end():];p.write_text(s,encoding='utf-8')
print('Installed clone-only profiling driver and 8 inclusive time/allocation scopes')

# Deterministic fixture camera/seat/city ordering for paired comparisons; clone only.
for relative in ['Networking/MatchController.cs','Networking/MatchController.Campaign.cs']:
 p=clone/'Assets/Game/Scripts'/relative
 s=p.read_text().replace('new System.Random()', 'new System.Random(97531)').replace('new System.Random(Guid.NewGuid().GetHashCode())', 'new System.Random(97531)')
 p.write_text(s)
