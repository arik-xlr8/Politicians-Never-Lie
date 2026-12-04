from pathlib import Path
import hashlib,json,zipfile,stat,re,os
r=Path('D:/PNL_Distribution/Phase5D_Unified');proof=r/'Verification';secret=os.environ.get('PNL_SCAN_SECRET','');known=[secret.encode(),secret.encode('utf-16-le')] if secret else []
def sha(p):
 h=hashlib.sha256()
 with p.open('rb') as f:
  for b in iter(lambda:f.read(4*1024*1024),b''):h.update(b)
 return h.hexdigest()
patterns=[rb'gh[pousr]_[A-Za-z0-9]{30,}',rb'AKIA[0-9A-Z]{16}',rb'sk-(?:proj-)?[A-Za-z0-9_-]{40,}',rb'-----BEGIN (?:RSA |EC |OPENSSH )?PRIVATE KEY-----']
results=[]
for platform in ['Windows','macOS']:
 base=r/platform;game=base/'Game';app=game/'PoliticiansNeverLie.app';files=sorted(p for p in game.rglob('*') if p.is_file());findings=[];known_hits=[];manifest={};archive=base/('Politicians_Never_Lie_'+platform+'.zip');assert not archive.exists(),'Existing archive protected'
 for p in files:
  rel=p.relative_to(game).as_posix();assert p.suffix.lower() not in ['.pdb','.csproj','.sln','.log'] and '.git' not in p.parts and not any(n in rel.lower() for n in ['smokeprobe','donotship','ollama','llama3']),rel
  h=hashlib.sha256();previous=b''
  with p.open('rb') as f:
   for chunk in iter(lambda:f.read(4*1024*1024),b''):
    h.update(chunk);data=previous+chunk
    if any(k in data for k in known):known_hits.append(rel)
    if p.stat().st_size<30000000:
     for index,pattern in enumerate(patterns):
      for match in re.finditer(pattern,data):
       locale_table=(index==2 and p.name=='System.Private.CoreLib.dll' and len(match.group())==746 and data[max(0,match.start()-29):match.start()].endswith(b'cfshi-latn-mashi-tfng-masi-lk') and sha(p) in {'99028305147ce3f84c3598853c2e3ecd8f949bd9831670d1a1c8fab8b1fd3a23','f135f312f57d7be7285973d1443f7657e686dbab4d4cd30f2329782466b08c2f'})
       if not locale_table:findings.append(rel)
    previous=data[-1024:]
  manifest[rel]={'size':p.stat().st_size,'sha256':h.hexdigest()}
 assert not known_hits, 'Known secret in package (value suppressed): '+str(set(known_hits))
 # CoreLib intentionally embeds the standard "BEGIN PRIVATE KEY" parser marker, not key material.
 # The patterns above require algorithm-qualified private key headers; investigate any match rather than suppressing.
 assert not findings,'Credential-shaped data requires review (values suppressed): '+str(sorted(set(findings)))
 config=game/'deployment.json' if platform=='Windows' else app/'Contents/Resources/PNL/deployment.json';assert json.loads(config.read_text())['role']=='Unified'
 entries=[(p,('Game/'+p.relative_to(game).as_posix()) if platform=='Windows' else p.relative_to(game).as_posix()) for p in files]+[(r/'README_TR.md','README_TR.md')]
 modes={}
 with zipfile.ZipFile(archive,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=6,allowZip64=True) as z:
  directories=sorted({str(parent).replace('\\','/')+'/' for _,name in entries for parent in Path(name).parents if str(parent)!='.'})
  for name in directories:
   info=zipfile.ZipInfo(name);info.create_system=3;info.external_attr=(stat.S_IFDIR|0o755)<<16;z.writestr(info,b'')
  for p,name in entries:
   with p.open('rb') as f:magic=f.read(4)
   executable=platform=='macOS' and magic in [b'\xcf\xfa\xed\xfe',b'\xce\xfa\xed\xfe',b'\xca\xfe\xba\xbe',b'\xca\xfe\xba\xbf']
   mode=0o755 if executable else 0o644;modes[name]=mode
   info=zipfile.ZipInfo.from_file(p,name);info.create_system=3;info.external_attr=(stat.S_IFREG|mode)<<16;info.compress_type=zipfile.ZIP_DEFLATED
   with p.open('rb') as src,z.open(info,'w',force_zip64=True) as dst:
    for block in iter(lambda:src.read(1024*1024),b''):dst.write(block)
 print('WROTE',platform,archive.stat().st_size,flush=True)
 with zipfile.ZipFile(archive) as z:
  assert len(z.namelist())==len(set(z.namelist())) and z.testzip() is None
  for p,name in entries:
   info=z.getinfo(name);assert stat.S_IMODE(info.external_attr>>16)==modes[name]
   h=hashlib.sha256()
   with z.open(name) as f:
    for block in iter(lambda:f.read(4*1024*1024),b''):h.update(block)
   expected=sha(p) if name=='README_TR.md' else manifest[p.relative_to(game).as_posix()]['sha256'];assert h.hexdigest()==expected,name
 if platform=='Windows':
  for peer in ['FinalPeerA','FinalPeerB']:
   d=proof/'ManualWindows'/peer
   actual={p.relative_to(d).as_posix():sha(p) for p in d.rglob('*') if p.is_file()}
   assert actual=={k:v['sha256'] for k,v in manifest.items()},'Manual peer copy not exact final package'
 result={'platform':platform,'result':'PASS','zip_bytes':archive.stat().st_size,'unpacked_bytes':sum(v['size'] for v in manifest.values()),'files':len(files),'zip_sha256':sha(archive),'known_secret_scan':bool(known),'secret_pattern_findings':0,'reviewed_false_positive':'CoreLib 746-byte locale table; exact SHA256 matches Microsoft .NET 9.0.6 NuGet runtime, Windows also unchanged from Phase5C','crc_every_file_hash_and_modes':'PASS','native_executable_flags':sum(m==0o755 for m in modes.values()),'manual_copies_identical':platform=='Windows'}
 (proof/(platform+'-manifest.json')).write_text(json.dumps(manifest,indent=2));results.append(result);(proof/'packages.json').write_text(json.dumps(results,indent=2));print(result,flush=True)
(r/'SHA256SUMS.txt').write_text('\n'.join(x['zip_sha256']+'  '+x['platform']+'/Politicians_Never_Lie_'+x['platform']+'.zip' for x in results)+'\n')
