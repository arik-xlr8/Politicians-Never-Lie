"""Stage removable M5 campaign and shared-microphone fixtures in the isolated clone."""
from pathlib import Path
import runpy, shutil
root = Path(__file__).resolve().parents[2]
runpy.run_path(str(root / 'Tools/Verification/Restore-FinalPerformance.py'), run_name='__main__')
for name in ('M5CampaignSmokeProbe', 'RallyVoiceSmokeProbe'):
    shutil.copy2(root / f'Tools/Verification/{name}.cs', root / f'Logs/Task6/CleanProject/Assets/Game/Scripts/{name}.cs')
print('M5 controlled campaign and voice drivers staged only in isolated clone.')
