from pathlib import Path
import re,json
root=Path(r'D:\PNL_Distribution\ElectionRevamp');count=0;findings=[]
# Supplemental READ-ONLY scan. Existing packaging safeguards are left intact.
# The original package scanner handles files below 30 MB; this covers remaining data/model/Unity containers.
patterns=[rb'sk-(?:proj-)?[A-Za-z0-9_-]{40,}',rb'gh[pousr]_[A-Za-z0-9]{30,}',rb'AKIA[0-9A-Z]{16}',rb'-----BEGIN (?:RSA |EC |OPENSSH )?PRIVATE KEY-----',rb's\x00k\x00-\x00(?:[A-Za-z0-9_-]\x00){40,}']
for platform in ['Windows','macOS']:
 for p in (root/platform/'Game').rglob('*'):
  if not p.is_file() or p.stat().st_size<30000000:continue
  count+=1;previous=b''
  with p.open('rb') as f:
   for block in iter(lambda:f.read(4*1024*1024),b''):
    data=previous+block
    if any(re.search(pattern,data) for pattern in patterns):findings.append(p.relative_to(root).as_posix())
    previous=data[-1024:]
result={'large_files_scanned':count,'findings':sorted(set(findings)),'existing_packaging_checks_modified':False,'key_values_read_or_printed':False}
(root/'Verification/large-artifact-security.json').write_text(json.dumps(result,indent=2));print(result);assert not findings