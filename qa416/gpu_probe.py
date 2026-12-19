import hashlib, subprocess, tarfile, pathlib, pefile, json
from pathlib import Path
url='https://github.com/k2-fsa/sherpa-onnx/releases/download/v1.13.8/sherpa-onnx-v1.13.8-cuda-12.x-cudnn-9.x-onnxruntime1.28.2-win-x64-cuda.tar.bz2'
archive=Path('gpu413.tar.bz2')
subprocess.run(['curl.exe','-fLsS','--retry','3','-o',str(archive),url],check=True)
with archive.open('rb') as f: assert hashlib.file_digest(f,'sha256').hexdigest()=='066c5b54dbafaa1388001a9c9837ac1374dbba6d6678f193ca06aa0d8e94d8c3'
dst=Path('gpu413-upstream'); dst.mkdir(exist_ok=True)
names={}
with tarfile.open(archive,'r:bz2') as t:
 for m in t:
  leaf=Path(m.name).name
  if m.isfile() and leaf.lower().endswith('.dll') or m.isfile() and leaf.lower().startswith('license'):
   print('MEMBER',m.name,m.size,flush=True)
   if m.isfile() and ('sherpa' in leaf.lower() or leaf.lower() in ['onnxruntime.dll','onnxruntime_providers_cuda.dll','onnxruntime_providers_shared.dll']):
    data=t.extractfile(m).read()
    h=hashlib.sha256(data).hexdigest()
    if leaf in names: assert names[leaf]==h
    names[leaf]=h
    print('SHA',leaf,h,flush=True)
    if leaf.lower().endswith('.dll') and 'sherpa' in leaf.lower():
     pe=pefile.PE(data=data)
     print('IMPORTS',leaf,[x.dll.decode() for x in pe.DIRECTORY_ENTRY_IMPORT],flush=True)
     (dst/leaf).write_bytes(data)
assert (dst/'sherpa-onnx-c-api.dll').exists()
(dst/'pins.json').write_text(json.dumps(names,indent=2))
