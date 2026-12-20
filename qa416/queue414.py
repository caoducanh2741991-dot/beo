"""Real WinForms, Kokoro CPU and no-cache regression on an isolated Windows runner."""
import os, sys, pathlib, tempfile, subprocess as sp, hashlib, zipfile, shutil, re
import xml.etree.ElementTree as ET
from pathlib import Path
assert sys.platform=='win32' and os.environ.get('GITHUB_ACTIONS')=='true'
base=Path.cwd()
src=base/'source'
qa=base/'qa416'
work=Path(tempfile.mkdtemp(prefix='BEO 414 queue '))
csc=Path(os.environ['WINDIR'])/'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
refs=re.findall(r'/reference:\S+', (src/'BUILD_APP_4114.cmd').read_text())
def run(*args,cwd=work):
    sp.run(list(map(str,args)),cwd=cwd,check=True,timeout=420)
def sha(path):
    with path.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
portable=work/'portable.zip'
run('curl.exe','-fLsS','--retry','3','-o',portable,'https://github.com/caoducanh2741991-dot/beo/releases/download/v4.1.2/BEO_Voice_Studio_4.1.2_Fresh_Kokoro_Portable.zip')
assert sha(portable)=='e6313d5f3897aa16ae3596497d50cf7c2443ed0acca4e3efa65c4c40607f965d'
with zipfile.ZipFile(portable) as z:z.extractall(work)
root=next(work.rglob('V15VoiceStudio.exe')).parent
update=base/'baseline/BEO_Voice_Studio_Lite_4.1.13_Update.zip'
assert sha(update)=='2e5f59b08584ed52ea614cc8c12975ad39f6a2a02dde31e617fff50fbb0947ba'
with zipfile.ZipFile(update) as z:
    m=ET.fromstring(z.read('manifest.xml'));assert m.get('version')=='4.1.13'
    for f in m:
        p=root/f.get('path');p.parent.mkdir(parents=True,exist_ok=True)
        p.write_bytes(z.read('payload/'+f.get('path')))
        assert sha(p)==f.get('sha256')
run('cmd','/c','BUILD_APP_4114.cmd',cwd=src)
shutil.copyfile(base/'build/V15VoiceStudio.exe',root/'V15VoiceStudio.exe')
run(csc,'/nologo','/codepage:65001','/platform:x64','/main:Queue414','/out:'+str(root/'Queue414.exe'),*refs,'/reference:'+str(root/'V15VoiceStudio.exe'),qa/'Queue414.cs',cwd=src)
run(root/'Queue414.exe',cwd=root)
