import hashlib,zipfile,io,struct,sys
from pathlib import Path
def pack(stub,dest,files):
 data=io.BytesIO()
 with zipfile.ZipFile(data,'w',zipfile.ZIP_DEFLATED) as z:
  for name,value in files.items():z.writestr(name,value)
 raw=data.getvalue()
 dest.write_bytes(stub.read_bytes()+raw+struct.pack('<i32sq',len(raw),hashlib.sha256(raw).digest(),53910017))
if __name__=='__main__':
 root=Path("build")
 items={p.name:p.read_bytes() for p in root.glob('V15*.exe')}
 for n in ['setup_dub','dubbing_worker','auto532','captions533','edit536','preview534','publish537']:
  p=Path('source/dub/'+n+'.py')
  items[p.as_posix()]=p.read_bytes() if p.is_file() else b'# install layout smoke test only\n'
 pack(root/'Stub.exe',root/'Preview.exe',items)
