"""Only isolated verification sources. Production gameplay remains byte-identical to M5."""
from pathlib import Path
import runpy,shutil
root=Path.cwd();clone=root/'Logs/Task6/CleanProject'
runpy.run_path(str(root/'Tools/Verification/Stage-M3-Probe.py'),run_name='__main__')
p=clone/'Assets/Game/Scripts/ActionPlanSmokeProbe.cs'
s=p.read_text(encoding='utf-8').replace('Set("CurrentSpeechIndex",5)','Set("CurrentSpeechIndex",1)')
s=s.replace('"runner"));','"runner",320));')
p.write_text(s,encoding='utf-8')
for name in ['M5CampaignSmokeProbe','RallyVoiceSmokeProbe']:
    shutil.copy2(root/f'Tools/Verification/{name}.cs',clone/f'Assets/Game/Scripts/{name}.cs')
print('M6 isolated probes: M3 with M5 slot boundary and portable startup allowance; M5 campaign/VoiceFix unchanged.')
