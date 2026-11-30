"""Isolated M3 instrumentation. Never puts a driver in production Assets."""
from pathlib import Path
import runpy, shutil
root=Path(__file__).resolve().parents[2]
runpy.run_path(str(root/'Tools/Verification/Restore-FinalPerformance.py'),run_name='__main__')
clone=root/'Logs/Task6/CleanProject'
shutil.copy2(root/'Tools/Verification/ActionPlanSmokeProbe.cs',clone/'Assets/Game/Scripts/ActionPlanSmokeProbe.cs')
p=clone/'Assets/Game/Scripts/Networking/LiveMcpBridge.ActionPlans.cs'
s=p.read_text(encoding='utf-8').replace('try{result=match.RegisterPhonePlan','try{ActionPlanSmokeProbe.Record(request.downloadHandler.text);result=match.RegisterPhonePlan')
p.write_text(s,encoding='utf-8')
print('M3 fixture and public-only response recorder staged in isolated clone.')
