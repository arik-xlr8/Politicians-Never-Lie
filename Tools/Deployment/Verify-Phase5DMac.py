from pathlib import Path
import json,struct,sys,plistlib
r=Path('D:/PNL_Distribution/Phase5D_Unified');
def macho(data):
 if data[:4] in (b'\xca\xfe\xba\xbe',b'\xca\xfe\xba\xbf'):
  n=struct.unpack_from('>I',data,4)[0];out=[];wide=data[:4]==b'\xca\xfe\xba\xbf';size=32 if wide else 20
  for i in range(n):
   pos=8+i*size;off,length=struct.unpack_from('>QQ' if wide else '>II',data,pos+8);out.extend(macho(data[off:off+length]))
  return out
 if data[:4] not in (b'\xcf\xfa\xed\xfe',b'\xce\xfa\xed\xfe'):return []
 cpu,sub,kind,n,cmdsize=struct.unpack_from('<IIIII',data,4);pos=32 if data[0]==0xcf else 28;deps=[];rpaths=[];minimum=[];ids=[]
 for _ in range(n):
  cmd,size=struct.unpack_from('<II',data,pos)
  if cmd in (0xc,0xd,0x80000018,0x8000001f,0x80000023,0x8000001c):
   offset=struct.unpack_from('<I',data,pos+8)[0];s=data[pos+offset:pos+size].split(b'\0')[0].decode('utf-8')
   if cmd==0x8000001c:rpaths.append(s)
   elif cmd==0xd:ids.append(s)
   else:deps.append(s)
  if cmd==0x32:
   v=struct.unpack_from('<I',data,pos+12)[0];minimum.append('%s.%s.%s'%(v>>16,(v>>8)&255,v&255))
  elif cmd==0x24:
   v=struct.unpack_from('<I',data,pos+8)[0];minimum.append('%s.%s.%s'%(v>>16,(v>>8)&255,v&255))
  pos+=size
 return [dict(cpu=hex(cpu),kind=kind,dependencies=deps,rpaths=rpaths,minimum=minimum,ids=ids)]

app=r/'macOS/Game/PoliticiansNeverLie.app';native=[];windows=[];managed=[];missing=[];checked=0
for p in app.rglob('*'):
 if not p.is_file():continue
 with p.open('rb') as f:magic=f.read(4)
 if magic[:2]==b'MZ':
  data=p.read_bytes();pe=struct.unpack_from('<I',data,60)[0];optional=pe+24;kind=struct.unpack_from('<H',data,optional)[0];dd=optional+(112 if kind==0x20b else 96);clr=struct.unpack_from('<II',data,dd+14*8)
  (managed if all(clr) else windows).append(p.relative_to(app).as_posix());continue
 if magic not in (b'\xcf\xfa\xed\xfe',b'\xce\xfa\xed\xfe',b'\xca\xfe\xba\xbe',b'\xca\xfe\xba\xbf'):continue
 slices=macho(p.read_bytes());assert any(s['cpu']=='0x100000c' for s in slices),p
 record={'path':p.relative_to(app).as_posix(),'slices':slices};native.append(record)
 for s in slices:
  if s['cpu']!='0x100000c':continue
  exe=app/'Contents/MacOS' if 'Runtime/' not in record['path'] else (app/'Contents/Resources/PNL/Runtime/STT/python/bin' if '/STT/' in record['path'] else app/'Contents/Resources/PNL/Runtime/Services')
  def expand(x):return Path(x.replace('@loader_path',str(p.parent)).replace('@executable_path',str(exe))).resolve()
  for d in s['dependencies']:
   if d.startswith(('/usr/lib/','/System/Library/')):continue
   checked+=1
   if d.startswith('@rpath/'):
    candidates=[expand(x)/d[7:] for x in s['rpaths']+['@executable_path/../lib','@executable_path','@executable_path/../Frameworks']]
   else:candidates=[expand(d)]
   if not any(q.is_file() for q in candidates):missing.append({'path':record['path'],'dependency':d,'candidates':[str(q) for q in candidates]})
pl=plistlib.loads((app/'Contents/Info.plist').read_bytes());assert pl['LSMinimumSystemVersion']=='14.0' and '?' not in pl['NSMicrophoneUsageDescription']
result={'native':native,'managed_clr_dll_count':len(managed),'windows_native':windows,'non_system_dependencies_checked':checked,'missing':missing,'microphone_description':pl['NSMicrophoneUsageDescription'],'minimum_macos':'14.0','runtime_acceptance':'PENDING: no physical Mac'}
(r/'Verification/mac-native.json').write_text(json.dumps(result,indent=2,ensure_ascii=False),encoding='utf-8')
print({k:v for k,v in result.items() if k not in ['native','microphone_description']});print('Native files',len(native));assert not windows and not missing
