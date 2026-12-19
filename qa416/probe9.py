import subprocess as sp,json,sys,hashlib,tarfile,io
import onnx,numpy as np
sys.stdout.reconfigure(encoding='utf8')
def get(url):return sp.check_output(['curl.exe','-fsSL','--retry','2',url])
url='https://huggingface.co/rhasspy/piper-voices/resolve/main/fr/fr_FR/mls/medium/fr_FR-mls-medium.onnx'
for link in [url+'.json',url]:
 b=get(link);print('HASH',hashlib.sha256(b).hexdigest(),len(b))
 if link==url:
  m=onnx.load_from_string(b);print('MLS',m.metadata_props,[(x.name) for x in m.graph.input])
 else:
  info=json.loads(b);print('MLS',info['espeak'],info['audio'])
d=get("https://github.com/k2-fsa/sherpa-onnx/releases/download/tts-models/vits-piper-fr_FR-tom-medium-int8.tar.bz2")
with tarfile.open(fileobj=io.BytesIO(d)) as z:
 for f in z:
  if f.name.endswith('.onnx'):
   m=onnx.load_from_string(z.extractfile(f).read());print('META',[(x.key,x.value) for x in m.metadata_props],[(x.name) for x in m.graph.input])
  if f.name.endswith('tokens.txt'):print('TOK',repr(z.extractfile(f).read().decode()[:180]))
import concurrent.futures
def pitch(i):
 try:
  data=get(url.rsplit('/',1)[0]+'/samples/speaker_'+str(i)+'.mp3')
  import soundfile as sf
  a,s=sf.read(io.BytesIO(data))
  p=[]
  for n in range(0,len(a)-s//20,s//25):
   x=a[n:n+s//20]
   if np.std(x)<.025:continue
   c=np.correlate(x,x,'full')[len(x)-1:]
   peaks=[k for k in range(s//300,s//75) if c[k-1]<c[k]>=c[k+1] and c[k]>.4*c[0]]
   if peaks:p.append(s/peaks[0])
  if len(p)>20:print('PITCH',i,round(np.median(p)),round(np.std(p)))
 except Exception as e:
  if i==0:print(e)
with concurrent.futures.ThreadPoolExecutor(4) as pool:list(pool.map(pitch,range(42)))
