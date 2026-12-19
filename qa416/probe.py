import json,hashlib,subprocess as sp,zipfile,io
for n in ['libnmecab','libnmecab.ipadicbin']:
 url='https://api.nuget.org/v3-flatcontainer/'+n+'/'
 v=json.loads(sp.check_output(['curl.exe','-fsSL',url+'index.json']))['versions'][-1]
 d=sp.check_output(['curl.exe','-fsSL',url+v+'/'+n+'.'+v+'.nupkg'])
 z=zipfile.ZipFile(io.BytesIO(d))
 print(n,v,hashlib.sha256(d).hexdigest(),z.namelist()[:35])
 for a in z.namelist():
  if a.endswith('.xml') and 'lib/' in a:
   print([x.strip() for x in z.read(a).decode('utf-8-sig').splitlines() if 'IpaDicTagger.' in x or 'TaggerBase' in x and 'Parse(' in x][:9]);break
for n in 'ff_siwis jf_alpha jf_gongitsune jf_nezumi jf_tebukuro jm_kumo'.split():
 d=sp.check_output(['curl.exe','-fsSL','--retry','2','https://huggingface.co/hexgrad/Kokoro-82M/resolve/main/voices/'+n+'.pt'])
 z=zipfile.ZipFile(io.BytesIO(d));print(n,hashlib.sha256(z.read(next(a for a in z.namelist() if a.endswith('/data/0')))).hexdigest()[:10])
