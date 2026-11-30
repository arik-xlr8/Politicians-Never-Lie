"""Isolated Release-mode instrumentation; never copies test drivers into production Assets."""
from pathlib import Path
import runpy,shutil
root=Path(__file__).resolve().parents[2]
runpy.run_path(str(root/'Tools/Verification/Restore-FinalPerformance.py'),run_name='__main__')
clone=root/'Logs/Task6/CleanProject'
shutil.copy2(root/'Tools/Verification/AssistantSmokeProbe.cs',clone/'Assets/Game/Scripts/AssistantSmokeProbe.cs')
p=clone/'Assets/Game/Scripts/Networking/LiveMcpBridge.Assistant.cs'
s=p.read_text(encoding='utf-8')
s=s.replace('try { result = PresentAssistant(request.downloadHandler.text); }','try { AssistantSmokeProbe.Record(request.downloadHandler.text); result = PresentAssistant(request.downloadHandler.text); }')
p.write_text(s,encoding='utf-8')
print('M2 temporary raw public-response recorder present only in isolated probe project.')
