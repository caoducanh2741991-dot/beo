"""Real Qwen quality A/B on a public model-card reference; not GPU or private voice validation."""
import base64, json, os, pathlib, re, shutil, subprocess, sys, tempfile, time, urllib.request
import numpy as np
import soundfile as sf
from huggingface_hub import HfApi, snapshot_download
from faster_whisper import WhisperModel
ROOT=pathlib.Path(__file__).resolve().parents[1]
OUT=ROOT/'clone-evidence'
OUT.mkdir(exist_ok=True)
TEXT="Sometimes the smallest detail changes the whole story."
REF_TEXT="Okay. Yeah. I resent you. I love you. I respect you. But you know what? You blew it! And thanks to you."
def enc(t):return base64.b64encode(t.encode()).decode()
def normalize(t):return re.findall(r"[a-z]+",t.lower())
def main():
 with tempfile.TemporaryDirectory(prefix='beo-clone-qa-') as temp:
  root=pathlib.Path(temp)
  model_id="Qwen/Qwen3-TTS-12Hz-0.6B-Base"
  revision=HfApi().model_info(model_id).sha
  print('MODEL',model_id,revision,flush=True)
  snapshot_download(model_id,revision=revision,local_dir=root/'models/qwen_base')
  for n in ('worker.py','gpu_policy.py'):shutil.copy(ROOT/'ai'/n,root/n)
  urllib.request.urlretrieve('https://qianwen-res.oss-cn-beijing.aliyuncs.com/Qwen3-TTS-Repo/clone.wav',root/'raw.wav')
  subprocess.run(['ffmpeg','-v','error','-y','-i',str(root/'raw.wav'),'-ac','1','-ar','24000','-c:a','pcm_s16le',str(OUT/'reference.wav')],check=True)
  info=sf.info(OUT/'reference.wav')
  assert 3<=info.duration<=30,info
  results={}
  for key,transcript in [('full',REF_TEXT),('embedding','')]:
   dest=OUT/(key+'.wav')
   start=time.monotonic()
   cmd=[sys.executable,str(root/'worker.py'),'--model','qwen_base','--device','cpu','--threads','4','--reference',str(OUT/'reference.wav'),'--ref-text',transcript]
   request='SYNTH\t'+enc(TEXT)+'\t'+enc(str(dest))+'\t1.0\nQUIT\n'
   r=subprocess.run(cmd,input=request,text=True,encoding='utf-8',stdout=subprocess.PIPE,stderr=subprocess.PIPE,timeout=1200)
   (OUT/(key+'.log')).write_text(r.stdout+'\n'+r.stderr,encoding='utf-8')
   print(key,r.stdout[-3000:],flush=True)
   assert r.returncode==0 and 'V15_READY\t' in r.stdout and 'V15_OK\t' in r.stdout and 'V15_ERR\t' not in r.stdout
   w,sr=sf.read(dest,dtype='float32')
   assert sr==24000 and w.ndim==1 and np.isfinite(w).all() and np.max(np.abs(w))>.001 and .1<len(w)/sr<15
   results[key]={'seconds':len(w)/sr,'elapsed':time.monotonic()-start}
  whisper=WhisperModel('tiny.en',device='cpu',compute_type='int8')
  for key in results:
   segments,_=whisper.transcribe(str(OUT/(key+'.wav')),language='en',beam_size=5,condition_on_previous_text=False)
   recognized=' '.join(s.text for s in segments).strip()
   results[key]['asr']=recognized
   print(key,results[key],flush=True)
   assert normalize(recognized)==normalize(TEXT),(key,recognized)
  # Report, but do not claim the index is a percentage of voice resemblance.
  import torch
  from speechbrain.inference.speaker import EncoderClassifier
  torch.set_num_threads(4)
  enc_model=EncoderClassifier.from_hparams(source='speechbrain/spkrec-ecapa-voxceleb',savedir=str(root/'ecapa'),run_opts={'device':'cpu'})
  vectors={}
  for key in ('reference','full','embedding'):
   tempwav=root/(key+'16k.wav')
   subprocess.run(['ffmpeg','-v','error','-y','-i',str(OUT/(key+'.wav')),'-ac','1','-ar','16000',str(tempwav)],check=True)
   wav,sr=sf.read(tempwav,dtype='float32')
   with torch.inference_mode():vectors[key]=enc_model.encode_batch(torch.from_numpy(wav).unsqueeze(0)).flatten()
  for key in results:
   results[key]['ecapa_cosine']=torch.nn.functional.cosine_similarity(vectors['reference'],vectors[key],dim=0).item()
   assert np.isfinite(results[key]['ecapa_cosine'])
  (OUT/'results.json').write_text(json.dumps({'model':model_id,'revision':revision,'reference':'public official model-card clip','text':TEXT,'results':results},indent=2),encoding='utf-8')
  print('REAL CLONE A/B',json.dumps(results),flush=True)
if __name__=='__main__':main()
