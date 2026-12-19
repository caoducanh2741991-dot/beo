import os, subprocess as sp, tempfile, hashlib, zipfile, shutil, re
from pathlib import Path
base=Path(__file__).resolve().parents[1];src=base/'source';qa=base/'qa416';work=Path(tempfile.mkdtemp(prefix='BEO PROBE '))
csc=Path(os.environ['WINDIR'])/'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
def run(*args,cwd=work,timeout=420):sp.run(list(map(str,args)),cwd=cwd,timeout=timeout,check=True)
cmd=(src/'BUILD_APP_4111.cmd').read_text();refs=re.findall(r'/reference:\S+',cmd)
run('cmd','/c','BUILD_APP_4111.cmd',cwd=src)
portable='BEO_Voice_Studio_4.1.2_Fresh_Kokoro_Portable.zip'
run('curl.exe','-fLsS','--retry','3','-o',portable,'https://github.com/caoducanh2741991-dot/beo/releases/download/v4.1.2/'+portable)
assert hashlib.sha256((work/portable).read_bytes()).hexdigest()=='e6313d5f3897aa16ae3596497d50cf7c2443ed0acca4e3efa65c4c40607f965d'
with zipfile.ZipFile(work/portable) as z:z.extractall(work/'Kokoro')
root=next((work/'Kokoro').rglob('V15VoiceStudio.exe')).parent
with zipfile.ZipFile(base/'baseline/BEO_Voice_Studio_Lite_4.1.11_Update.zip') as z:
 for n in z.namelist():
  if n.startswith('payload/'):
   f=root/n[len('payload/'):];f.parent.mkdir(parents=True,exist_ok=True);f.write_bytes(z.read(n))
shutil.copy(base/'build/V15VoiceStudio.exe',root)
run(csc,'/nologo','/codepage:65001','/platform:x64','/main:WarmUi4112','/out:'+str(root/'WarmUi4112.exe'),'/reference:'+str(root/'V15VoiceStudio.exe'),*refs,qa/'WarmUi4112.cs',cwd=src)
install=work/'InstallVV.cs'
install.write_text('using System;using V15Voice;class InstallVV {static void Main(){using(var e=new KokoroEngine{Kind=EngineKind.Japanese,Speaker=900})VoicevoxHost.Install(e,Console.WriteLine);}}')
run(csc,'/nologo','/codepage:65001','/platform:x64','/main:InstallVV','/out:'+str(root/'InstallVV.exe'),'/reference:'+str(root/'V15VoiceStudio.exe'),*refs,install,cwd=src)
run(root/'InstallVV.exe',cwd=root,timeout=420)
run(root/'WarmUi4112.exe',cwd=root,timeout=180)
