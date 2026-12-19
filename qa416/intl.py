import io,zipfile,hashlib,subprocess as sp
def pack(root,base,payload):
 home=base/'intl418'
 home.mkdir(exist_ok=True)
 def put(name,b):
  f=home/name
  f.write_bytes(b)
  payload['source/intl418/'+name]=f
 for n,v,h in [('libnmecab','0.10.2','46ef1e1dab007f8fb350fe730c1dfac8ede090ed7e812245cd271ccdb112a500'),('libnmecab.ipadicbin','0.10.0','275b9b15a7191b639c7f20fac93b3a8fc6af1c300a8d596a8396c6d6aa396a83')]:
  d=sp.check_output(['curl.exe','-fsSL','--retry','3','https://api.nuget.org/v3-flatcontainer/'+n+'/'+v+'/'+n+'.'+v+'.nupkg'])
  assert hashlib.sha256(d).hexdigest()==h
  with zipfile.ZipFile(io.BytesIO(d)) as z:
   for name in z.namelist():
    if name.endswith('LibNMeCab.dll') or name.startswith('content/IpaDic/') or name.endswith('.nuspec'):put(name.split('/')[-1],z.read(name))
 tokens=(root/'model/tokens.txt').read_text(encoding='utf-8-sig').splitlines()
 chars=set(x.split()[0] for x in tokens if len(x.split())==2)
 symbols='aiueokgsztdnhfbpmjrwvɕʥʨʦɴʔːçɲᶀᶃᶄᶆᶈᶉ,.!?'
 print('MISSING',ascii(set(symbols)-chars),ascii(tokens[:12]),flush=True)
 sub=dict(zip('ᶀᶃᶄᶆᶈᶉg',['b j','ɡ j','k j','m j','p j','r j','ɡ']))
 assert all(set(sub.get(ch,ch).split())<=chars for ch in symbols)
 put('kana.txt',''.join(chr(0x4e00+i)+' '+sub.get(x,x)+'\n' for i,x in enumerate(symbols)).encode())
