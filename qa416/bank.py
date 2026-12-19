import zipfile, subprocess as sp, hashlib, pathlib,concurrent.futures
def fetch(name):
 try:
  url="https://huggingface.co/"+("dynafire/kokoro-evovoice-voices" if "nicole" in name else "gushilabs/gushilabs-voices-for-kokoro-v1" if "vivien" in name else "hexgrad/Kokoro-82M")+"/resolve/main/voices/"+name+".pt"
  data=sp.check_output(['curl.exe','-fsSL','--retry','2',url])
  import io
  with zipfile.ZipFile(io.BytesIO(data)) as z:
   d=z.read(next(x for x in z.namelist() if x.endswith('/data/0')))
   print('BANK',name,len(d),hashlib.sha256(d).hexdigest(),flush=True)
 except Exception as e:print(str(e))
with concurrent.futures.ThreadPoolExecutor(5) as pool:list(pool.map(fetch,'am_adam bf_alice bf_emma bf_isabella bf_lily bm_daniel bm_fable bm_george bm_lewis af_vivien af_nicole_rmhq af_nicole_rmfi'.split()))
from pathlib import Path
work=Path.cwd()
app='V15VoiceStudio.exe'
def run(*a,**kw):sp.check_call(a)
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
portable='BEO_Voice_Studio_4.1.2_Fresh_Kokoro_Portable.zip'
run('curl.exe','-fLsS','--retry','3','-o',portable,
    'https://github.com/caoducanh2741991-dot/beo/releases/download/v4.1.2/'+portable,timeout=420)
assert digest(work/portable)=='e6313d5f3897aa16ae3596497d50cf7c2443ed0acca4e3efa65c4c40607f965d'
with zipfile.ZipFile(work/portable) as z:
    z.extractall(work/'Kokoro')
root=next((work/'Kokoro').rglob(app)).parent
d=(root/'model/voices.bin').read_bytes()
print("BANK",len(d),hashlib.sha256(d).hexdigest(),hashlib.sha256(d[len(d)*11//20:len(d)*12//20]).hexdigest(),d[:10])
print("BANK ORDER", [hashlib.sha256(d[i:i+522240]).hexdigest()[:10] for i in range(0,len(d),522240)])
print(ascii([x[:70] for x in (root/"voice_profiles.tsv").read_text(encoding="utf-8-sig").splitlines() if x.startswith("K:")][:21]))
