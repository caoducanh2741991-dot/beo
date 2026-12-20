"""Windows CPU runner: validate exact CUDA binaries, then prove no-GPU fails closed."""
from pathlib import Path
import hashlib, subprocess as sp, tarfile, zipfile, os, ctypes
base=Path.cwd()
src=base/'source'
def digest(p):
 with p.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def fetch(url,path,sha):
 sp.run(['curl.exe','-fLsS','--retry','3','-o',str(path),url],check=True)
 assert digest(path)==sha
archive=base/'gpu413-real.tar.bz2'
url='https://github.com/k2-fsa/sherpa-onnx/releases/download/v1.13.8/sherpa-onnx-v1.13.8-cuda-12.x-cudnn-9.x-onnxruntime1.28.2-win-x64-cuda.tar.bz2'
fetch(url,archive,'066c5b54dbafaa1388001a9c9837ac1374dbba6d6678f193ca06aa0d8e94d8c3')
root=base/'build'
gpu=root/'engine/gpu';gpu.mkdir(parents=True,exist_ok=True)
api=root/'source/kokoro413gpu';api.mkdir(parents=True)
pins={'onnxruntime.dll':'f202b5c9b0025993996d60f5b528cdb92ad12aa9b709b12a8089bb3403da30bd','onnxruntime_providers_cuda.dll':'0204055e745b092b0d946558b914b61aa395a9fa41fc6e082904c1441de3ef4d','onnxruntime_providers_shared.dll':'f55a8a6216a63c5678f0ccca531403fd34e7325e0b43c771e134a3898c3e5120','sherpa-onnx-offline-tts.exe':'fa066cfe83b2206a614e1be36dff14f3850e6b6e86e16720d68aef7d7b8610b0','sherpa-onnx-c-api.dll':'5332afa35b8dc7cb432df015a3664c82b12a056d69b68dc9db6e2d84426a4f73'}
got=set()
with tarfile.open(archive,'r:bz2') as t:
 for m in t:
  leaf=Path(m.name).name
  if m.isfile() and leaf in pins and leaf not in got:
   dest=(api if leaf=='sherpa-onnx-c-api.dll' else gpu)/leaf
   with dest.open('wb') as f:
    import shutil
    shutil.copyfileobj(t.extractfile(m),f)
   assert digest(dest)==pins[leaf],leaf
   got.add(leaf);print('PASS verified exact',leaf,flush=True)
   if len(got)==len(pins):break
assert got==set(pins)
wheel=base/'cudart.whl'
fetch('https://files.pythonhosted.org/packages/30/a5/a515b7600ad361ea14bfa13fb4d6687abf500adc270f19e89849c0590492/nvidia_cuda_runtime_cu12-12.8.90-py3-none-win_amd64.whl',wheel,'c0c6027f01505bfed6c3b21ec546f69c687689aad5f1a377554bc6ca4aa993a8')
with zipfile.ZipFile(wheel) as z:
 name=next(n for n in z.namelist() if n.endswith('/cudart64_12.dll'))
 (gpu/'cudart64_12.dll').write_bytes(z.read(name))
assert digest(gpu/'cudart64_12.dll')=='c2c9a9c22a9bcba90e261825968836787b331038047a26770cffb7a583c28344'
# Exercise native loader on exact GPU modules, without claiming CUDA inference.
with os.add_dll_directory(str(gpu)),os.add_dll_directory(str(api)):
 ort=ctypes.WinDLL(str(gpu/'onnxruntime.dll'))
 lib=ctypes.CDLL(str(api/'sherpa-onnx-c-api.dll'))
 for name,expected in [('SherpaOnnxGetVersionStr',b'1.13.8'),('SherpaOnnxGetOnnxruntimeVersionStr',b'1.28.2')]:
  method=getattr(lib,name);method.restype=ctypes.c_char_p
  value=method();print('NATIVE',name,value,flush=True);assert expected in value
 print('PASS official GPU C API loads against exact installed GPU ORT',flush=True)
sp.run(['cmd','/c','BUILD_APP_4114.cmd'],cwd=src,check=True)
env=os.environ.copy();env['BEO_CUDA413']='1'
run=sp.run([str(root/'V15VoiceStudio.exe'),'--kokoro416','2'],cwd=root,env=env,input=b'K'+(41624000).to_bytes(4,'little'),capture_output=True,timeout=60)
print('CUDA child exit',run.returncode,ascii(run.stderr.decode('utf-8',errors='replace')),flush=True)
assert run.returncode!=0 and b'CUDA' in run.stderr and not run.stdout.startswith((41624000).to_bytes(4,'little'))
print('PASS real CUDA pack on a machine without NVIDIA GPU is rejected before model load',flush=True)

