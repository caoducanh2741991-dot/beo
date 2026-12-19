from pathlib import Path
import os,subprocess as sp,sys,zipfile,hashlib,shutil
base=Path.cwd()
os.environ['BEO_QA_LOG']='1'
def run(*args, cwd=base,timeout=2600):
 sp.run(list(map(str,args)),cwd=cwd,check=True,timeout=timeout)
portable=base/'kokoro.zip'
run('curl.exe','-fLsS','--retry','3','-o',portable,'https://github.com/caoducanh2741991-dot/beo/releases/download/v4.1.2/BEO_Voice_Studio_4.1.2_Fresh_Kokoro_Portable.zip')
with portable.open('rb') as f:assert hashlib.file_digest(f,'sha256').hexdigest()=='e6313d5f3897aa16ae3596497d50cf7c2443ed0acca4e3efa65c4c40607f965d'
def setup(repo,ver):
 run('cmd','/c','BUILD_APP_'+ver+'.cmd',cwd=repo/'source')
 dest=base/('test'+ver)
 with zipfile.ZipFile(portable) as z:z.extractall(dest)
 app=next(dest.rglob('V15VoiceStudio.exe'))
 shutil.copy(repo/'build'/app.name,app)
 run(Path(os.environ['WINDIR'])/'Microsoft.NET/Framework64/v4.0.30319/csc.exe','/nologo','/platform:x64','/reference:'+app.name,'/r:System.Windows.Forms.dll','/r:System.Drawing.dll',base/'qa416/First.cs',cwd=app.parent)
 return app.parent
new=setup(base,'416')
def bench(d,m,n):
 run(d/'First.exe',m,n,cwd=d)
import struct
q=sp.run([new/'V15VoiceStudio.exe','--kokoro416','2'],cwd=new,capture_output=True,input=b'K'+struct.pack('<iifi',41624000,11,1,6)+b'Hello.'+struct.pack('<i',-1),timeout=50)
print("RESULT direct",q.returncode,len(q.stdout),q.stdout[:24],q.stderr[:750])
bench(new,'txt',3)
if sys.argv[1]=='soak':
 bench(new,'soak',1800)
else:
 old=setup(base/'previous415','415')
 for index,spec in enumerate(sys.argv[1:]):
  m,n=spec.split('-')
  for d in ((old,new) if index%2==0 else (new,old)):
   bench(d,m,n)
