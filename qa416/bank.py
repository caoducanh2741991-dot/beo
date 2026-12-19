import hashlib,io,zipfile,subprocess as sp
def pack(root,base,payload):
 raw=(root/'model/voices.bin').read_bytes()
 assert hashlib.sha256(raw).hexdigest()=='1c5a5b983d3d50d8586d437a51f3faa2da7919ce76a013c081e65671a3447c29'
 data=b''
 for name,sha in [('rmhq','9692ca83f3fee4014fa7675a69e3c7407e0099f78ea154b8cdaeec8987d849a8'),('rmfi','b6f51e509446297b9853f75ec6f1167f8c9b543e7e3b47b42c179ec0f98fcafb')]:
  link='https://huggingface.co/dynafire/kokoro-evovoice-voices/resolve/main/voices/af_nicole_'+name+'.pt'
  with zipfile.ZipFile(io.BytesIO(sp.check_output(['curl.exe','-fsSL','--retry','3',link]))) as z:
   d=z.read(next(x for x in z.namelist() if x.endswith('/data/0')))
   assert len(d)==522240 and hashlib.sha256(d).hexdigest()==sha
   data+=d
 p=base/'nicole417.bin'
 p.write_bytes(data)
 payload['source/nicole417.bin']=p
 lic=base/'Apache-2.0.txt'
 sp.check_call(['curl.exe','-fsSL','--retry','3','-o',str(lic),'https://www.apache.org/licenses/LICENSE-2.0.txt'])
 assert 'Apache License' in lic.read_text()
 payload['source/Nicole-Apache-2.0.txt']=lic
