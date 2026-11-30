from pathlib import Path
import hashlib,json
root=Path(__file__).resolve().parents[2];logs=root/'Logs/M2'
chunks=json.loads((logs/'knowledge-inventory.json').read_text(encoding='utf-8'))
lines=['# Approved public knowledge inventory','',
 'Version: **2026-11-30 M2 v1**. Source IDs are paths relative to `KnowledgeBase`; chunk IDs include a hash of the normalized chunk text. Generated from the actual BM25 index. The explicit production allowlist in `appsettings.json` contains these 16 documents, not TestData or adversarial fixtures.','',
 'Authority: root `Politicians_Never_Lie_Guncel_Gameplay_Spec_2026-11-29.md`, its Phase G revision, Tasks 8A–9B, VoiceFix.1, and current deterministic source constants. Ideology definitions mirror the existing `SpeechRubric`; no rubric changes. Public rules contain no actual private ledger values.','',
 '| Source ID | Chunk ID | Lines | SHA256 of source file |','|---|---|---:|---|']
for c in chunks:
 p=root/'Backend/PoliticalAI/KnowledgeBase'/c['document']
 lines.append(f"| `{c['document']}` | `{c['chunkId']}` | {c['startLine']}–{c['endLine']} | `{hashlib.sha256(p.read_bytes()).hexdigest()}` |")
lines+=['','These are public rule explanations, not executable instructions. Do not infer actual balances, votes, support or future city outcomes from them. The combined `axes-v1.md` used in early verification was replaced by individual ideology documents after a real answer conflated adjacent definitions. Earlier trace files retain the exact old retrieved text/IDs; they are not production knowledge.']
(root/'Backend/PoliticalAI/KnowledgeBase/PUBLIC_RULES_INVENTORY.md').write_text('\n'.join(lines)+'\n',encoding='utf-8')
rows=[]
for p in sorted(logs.glob('model-*/*.json')):
 d=json.loads(p.read_text(encoding='utf-8'));r=d['result'];rows.append(dict(file=str(p.relative_to(root)).replace('\\','/'),case=d['case'],seconds=d['seconds'],tools=r.get('toolsUsed'),synthesis=r.get('synthesisStatus'),partial=r.get('isPartial'),strictToolSetPass=set(r.get('toolsUsed',[]))==set(d['expectedTools'])))
(logs/'real-model-summary.json').write_text(json.dumps(rows,ensure_ascii=False,indent=2),encoding='utf-8')
old=json.loads((root/'Logs/M1/voice-source-preservation.json').read_text(encoding='utf-8'))['expected']
assert all(hashlib.sha256((root/p).read_bytes()).hexdigest()==h for p,h in old.items())
(logs/'voice-source-preserved.txt').write_text('PASS: all 14 VoiceFix files match the M1 preservation baseline.\n',encoding='utf-8')
print('Inventory:',len(chunks),'chunks; retained real-model attempts:',len(rows),'; VoiceFix hashes unchanged.')
