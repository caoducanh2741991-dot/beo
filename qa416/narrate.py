import subprocess as sp,json,sys,hashlib,time,onnx,os
from pathlib import Path
def download(url,sha,file):
 sp.check_call(['curl.exe','--retry','3','-fsSL',url,'-o',str(file)])
 with file.open('rb') as f:assert hashlib.file_digest(f,'sha256').hexdigest()==sha
def pack(base,payload):
 import io,zipfile
 lib=base/'ICSharpCode.SharpZipLib.dll'
 with zipfile.ZipFile(io.BytesIO(sp.check_output(['curl.exe','-fsSL','--retry','3','https://api.nuget.org/v3-flatcontainer/sharpziplib/1.4.2/sharpziplib.1.4.2.nupkg']))) as z:
  lib.write_bytes(z.read('lib/netstandard2.0/ICSharpCode.SharpZipLib.dll'))
  lic=base/'SharpZipLib-LICENSE.txt'
  lic.write_bytes(sp.check_output(['curl.exe','-fsSL','--retry','3','https://raw.githubusercontent.com/icsharpcode/SharpZipLib/v1.4.2/LICENSE.txt']))
  payload['source/archive419/'+lic.name]=lic
  payload['source/archive419/'+lib.name]=lib
 path=base/'mls419' ;path.mkdir(exist_ok=True)
 url='https://huggingface.co/rhasspy/piper-voices/resolve/main/fr/fr_FR/mls/medium/fr_FR-mls-medium.onnx'
 download(url,'0ed223f78466917f2bae05ee90096ce69ab1fdeb251f55590d0e7422d234e162',base/'raw.onnx')
 download(url+'.json','252b0b0a6e4cc4949e23eccb956f9c779986c32f934f2f7e2191e5fdc2edca61',path/'config.json')
 config=json.loads((path/'config.json').read_bytes())
 model=onnx.load(str(base/'raw.onnx'))
 onnx.helper.set_model_props(model,dict(model_type='vits',comment='piper',language='French',voice='fr',has_espeak='1',n_speakers='125',sample_rate='22050'))
 onnx.save(model,str(path/'model.onnx'))
 (path/'tokens.txt').write_text(''.join(k+' '+str(v[0])+'\n' for k,v in sorted(config['phoneme_id_map'].items())),encoding='utf8')
 (path/'NOTICE.txt').write_text('Piper fr_FR-mls-medium by rhasspy / Piper contributors. '+url+'\nModified ONNX metadata for sherpa-onnx and exported tokens. Dataset Multilingual LibriSpeech, V. Pratap et al., https://openslr.org/94/ CC BY 4.0 https://creativecommons.org/licenses/by/4.0/ . Model card https://huggingface.co/rhasspy/piper-voices/blob/main/fr/fr_FR/mls/medium/MODEL_CARD\n',encoding='utf8')
 for file in path.iterdir():payload['source/mls419/'+file.name]=file
def start(work):
 file=work/'vv.7z.001'
 download('https://github.com/VOICEVOX/voicevox_engine/releases/download/0.26.2/voicevox_engine-windows-cpu-0.26.2.7z.001','55824ce0267a121c5d8f47c7d5d82a08b5c072f8417fddd20dc4096ac47aeaaa',file)
 sp.check_call(['7z','x',str(file),'-o'+str(work/'voicevox'),'-y'],stdout=sp.DEVNULL)
 exe=next((work/'voicevox').rglob('run.exe'))
 p=sp.Popen([str(exe),'--host','127.0.0.1','--port','50021'],cwd=exe.parent,stdout=sp.DEVNULL)
 for _ in range(100):
  time.sleep(1)
  if p.poll()!=None:raise RuntimeError('VOICEVOX exit')
  if sp.run(['curl.exe','-fs','http://127.0.0.1:50021/speakers'],stdout=sp.DEVNULL).returncode==0:return p
 raise RuntimeError('engine timeout')
