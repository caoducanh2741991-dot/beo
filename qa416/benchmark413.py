import os, sys, pathlib, tempfile, subprocess, hashlib, zipfile, shutil, re, statistics
import xml.etree.ElementTree as ET
from pathlib import Path
assert sys.platform=='win32' and os.environ.get('GITHUB_ACTIONS')=='true'
base=Path.cwd()
qa=base/'qa416'
work=Path(tempfile.mkdtemp(prefix='BEO 413 pair '))
csc=Path(os.environ['WINDIR'])/'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
ref=re.findall(r'/reference:\S+', (base/'source/BUILD_APP_4113.cmd').read_text())
def run(*args,cwd=work):
    subprocess.run(list(map(str,args)),cwd=cwd,check=True,timeout=420)
def sha(path):
    with path.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
portable=work/'portable.zip'
run('curl.exe','-fLsS','--retry','3','-o',portable,'https://github.com/caoducanh2741991-dot/beo/releases/download/v4.1.2/BEO_Voice_Studio_4.1.2_Fresh_Kokoro_Portable.zip')
assert sha(portable)=='e6313d5f3897aa16ae3596497d50cf7c2443ed0acca4e3efa65c4c40607f965d'
input=qa/'Kokoro_Test_US_2min.srt'
assert sha(input)=='9108a47e867c3122213c0dcb6a0b82d3a8392e240015d42e0763759de9301328'
roots={}
for version,folder,expected in [('4.1.12','baseline','f19f49e091d458510cd062a9a84534799fd5dc72526120be1016a5bae1f70dd7'),('4.1.13','candidate','2e5f59b08584ed52ea614cc8c12975ad39f6a2a02dde31e617fff50fbb0947ba')]:
    target=work/folder
    with zipfile.ZipFile(portable) as z:z.extractall(target)
    root=next(target.rglob('V15VoiceStudio.exe')).parent
    update=base/folder/('BEO_Voice_Studio_Lite_'+version+'_Update.zip')
    assert sha(update)==expected
    with zipfile.ZipFile(update) as z:
        m=ET.fromstring(z.read('manifest.xml'));assert m.get('version')==version
        for f in m:
            p=root/f.get('path');p.parent.mkdir(parents=True,exist_ok=True)
            p.write_bytes(z.read('payload/'+f.get('path')))
            assert sha(p)==f.get('sha256')
    run(csc,'/nologo','/codepage:65001','/platform:x64','/main:First','/out:'+str(root/'First.exe'),*ref,'/reference:'+str(root/'V15VoiceStudio.exe'),qa/'First.cs',cwd=base/'source')
    roots[version]=root
# Same source and same options, alternating order; new process each render.
for i,order in enumerate([['4.1.12','4.1.13'],['4.1.13','4.1.12']]):
    for ver in order:
        root=roots[ver]
        before=set(root.rglob('*.voice-report.txt'))
        print('ROUND',i+1,ver,flush=True)
        run(root/'First.exe','logansrt','20',input,cwd=root)
        created=set(root.rglob('*.voice-report.txt'))-before
        for p in created:
            s=p.read_text(encoding='utf-8-sig',errors='replace')
            for line in s.splitlines():
                if re.match(r'^(TTS_SYNTHESIS|RENDER_PCM|ATEMPO_PROCESS|KOKORO_MODEL_INIT|KOKORO_PCM_INFERENCE_IO|TTS_REQUEST|KOKORO_MODEL_STARTS|KOKORO_PCM_REQUESTS|CUE_CHECKPOINT_IO):',line):
                    print(ver,ascii(line),flush=True)
print('PASS paired no-cache Logan CPU verification',flush=True)
