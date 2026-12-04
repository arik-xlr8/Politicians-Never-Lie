from pathlib import Path
import struct,hashlib,json,plistlib
b=Path('D:/PNL_Distribution/Phase5D_Unified');app=b/'macOS/Game/PoliticiansNeverLie.app';listing=json.loads((b/'Verification/mac-native.json').read_text(encoding='utf-8'))['native'];total_pages=0;total_slices=0;proof=[]
def slices(data):
 if data[:4] in [b'\xca\xfe\xba\xbe',b'\xca\xfe\xba\xbf']:
  wide=data[3]==0xbf;n=struct.unpack_from('>I',data,4)[0]
  for i in range(n):
   pos=8+i*(32 if wide else 20);offset,size=struct.unpack_from('>QQ' if wide else '>II',data,pos+8);yield data[offset:offset+size]
 else:yield data
for item in listing:
 p=app/item['path'];verified=[]
 for d in slices(p.read_bytes()):
  assert d[:4]==b'\xcf\xfa\xed\xfe'
  cpu=struct.unpack_from('<I',d,4)[0];n=struct.unpack_from('<I',d,16)[0];pos=32;sig=None
  for _ in range(n):
   cmd,size=struct.unpack_from('<II',d,pos)
   if cmd==0x1d:
    off,length=struct.unpack_from('<II',d,pos+8);sig=d[off:off+length]
   pos+=size
  assert sig is not None
  magic,length,count=struct.unpack_from('>III',sig,0);assert magic==0xfade0cc0
  blobs={}
  for i in range(count):
   typ,off=struct.unpack_from('>II',sig,12+i*8);blen=struct.unpack_from('>I',sig,off+4)[0];blobs[typ]=sig[off:off+blen]
  cd=blobs[0];magic,length,version,flags,ho,ident,ns,nc,limit=struct.unpack_from('>9I',cd,0);hs,ht,platform,pg=struct.unpack_from('4B',cd,36)
  assert magic==0xfade0c02 and flags&2
  if limit==0xffffffff and version>=0x20300:limit=struct.unpack_from('>Q',cd,56)[0]
  algo={1:'sha1',2:'sha256',3:'sha256',4:'sha384'}[ht]
  page_size=(1<<pg) if pg else limit
  assert nc==(limit+page_size-1)//page_size
  for i in range(nc):assert hashlib.new(algo,d[i*page_size:min((i+1)*page_size,limit)]).digest()[:hs]==cd[ho+i*hs:ho+(i+1)*hs],(item['path'],i)
  total_pages+=nc;total_slices+=1
  # Validate embedded special blobs and main app metadata/resource seal.
  for slot in range(1,ns+1):
   expected=cd[ho-slot*hs:ho-(slot-1)*hs]
   if not any(expected):continue
   data=blobs.get(slot)
   if item['path'].startswith('Contents/MacOS/'):
    if slot==1:data=(app/'Contents/Info.plist').read_bytes()
    if slot==3:data=(app/'Contents/_CodeSignature/CodeResources').read_bytes()
   if data is not None:assert hashlib.new(algo,data).digest()[:hs]==expected,(item['path'],slot)
  verified.append({'cpu':hex(cpu),'pages':nc,'algorithm':algo,'adhoc':True})
 proof.append({'path':item['path'],'slices':verified})
seal=plistlib.loads((app/'Contents/_CodeSignature/CodeResources').read_bytes());checked=0
for table in ('files','files2'):
 for rel,v in seal.get(table,{}).items():
  p=app/'Contents'/rel
  if isinstance(v,bytes):assert hashlib.sha1(p.read_bytes()).digest()==v,rel;checked+=1
  elif isinstance(v,dict):
   for key,algorithm in [('hash','sha1'),('hash2','sha256')]:
    if key in v:assert hashlib.new(algorithm,p.read_bytes()).digest()==v[key],rel;checked+=1
result={'native_files':len(proof),'native_slices':total_slices,'code_pages_verified':total_pages,'resource_hashes_verified':checked,'result':'PASS','scope':'Offline CodeDirectory/code-page/resource hash integrity. Not macOS codesign/Gatekeeper or notarization acceptance.','binaries':proof}
(b/'Verification/mac-adhoc-hashes.json').write_text(json.dumps(result,indent=2));print({k:v for k,v in result.items() if k!='binaries'})
