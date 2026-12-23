"""Run only in a disposable Windows CI workspace."""
import os, sys, subprocess as sp, tempfile, hashlib, zipfile, shutil, re
from pathlib import Path
import xml.etree.ElementTree as ET

if os.environ.get('GITHUB_ACTIONS')!='true' or os.environ.get('RUNNER_ENVIRONMENT')!='github-hosted':
    raise RuntimeError('Only on disposable GitHub runners')
os.environ["BEO_QA_LOG"]="1"
sys.stdout.reconfigure(encoding="utf-8",errors="replace")
sys.stderr.reconfigure(encoding="utf-8",errors="replace")
base = Path(__file__).resolve().parents[1]
src, qa = base/'source', base/'qa416'
work = Path(tempfile.mkdtemp(prefix='BEO QA 416 '))
csc = Path(os.environ['WINDIR'])/'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
app, updater = 'V15VoiceStudio.exe', 'V15Updater.exe'
def run(*args, cwd=work, timeout=120):
    print("Running",Path(args[0]).name,flush=True)
    sp.run(list(map(str,args)),cwd=cwd,check=True,timeout=timeout)
def digest(p):
    with p.open('rb') as f:
        return hashlib.file_digest(f,'sha256').hexdigest()
def launch(root,version):
    run('powershell','-NoProfile','-Command',"""
$ErrorActionPreference='Stop'
$s=(New-Object -ComObject WScript.Shell).CreateShortcut("$pwd\\BEO.lnk")
$s.TargetPath="$pwd\\V15VoiceStudio.exe"
$s.WorkingDirectory=$pwd.Path
$s.Save()
$p=Start-Process "$pwd\\BEO.lnk" -PassThru
try {
  for($i=0; $i -lt 60; $i++){
    Start-Sleep -Milliseconds 500
    $p.Refresh()
    if($p.HasExited){throw 'Exited before startup'}
    if($p.MainWindowTitle.Contains('VERSION') -and $p.Responding){
      Write-Host PASS $p.MainWindowTitle
      if(!$p.CloseMainWindow() -or !$p.WaitForExit(12000) -or $p.ExitCode -ne 0){throw 'Close failed'}
      exit 0
    }
  }
  throw "Startup timeout $($p.MainWindowTitle)"
} finally {
  if(!$p.HasExited){$p.Kill()}
  if(Test-Path "$env:TEMP\\BEO_Startup_416.txt"){Get-Content "$env:TEMP\\BEO_Startup_416.txt"}
}
""".replace('VERSION',version),cwd=root,timeout=60)
def compile_test(name,root,*sources):
    run(csc,'/nologo','/codepage:65001','/platform:x64','/main:'+name,
        '/out:'+str(root/(name+'.exe')), *refs,*sources,cwd=src)
def test(name,root,*args):
    run(root/(name+'.exe'),*args,cwd=root,timeout=420)

assert sys.platform=='win32'
cmd=(src/'BUILD_APP_530.cmd').read_text()
refs=re.findall(r'/reference:\S+',cmd)
files=re.findall(r'\b\w+\.cs\b',cmd)
assert len(set(files))==len(files)==74
run('cmd','/c','BUILD_APP_530.cmd',cwd=src)
build=base/'build'
run(csc,'/nologo','/codepage:65001','/platform:x64','/target:winexe','/out:'+str(build/updater),
    '/resource:assets/V15VoiceStudio.ico,V15VoiceStudio.Icon',*refs,'Updater.cs',cwd=src)
portable='BEO_Voice_Studio_4.1.2_Fresh_Kokoro_Portable.zip'
run('curl.exe','-fLsS','--retry','3','-o',portable,
    'https://github.com/caoducanh2741991-dot/beo/releases/download/v4.1.2/'+portable,timeout=420)
assert digest(work/portable)=='e6313d5f3897aa16ae3596497d50cf7c2443ed0acca4e3efa65c4c40607f965d'
with zipfile.ZipFile(work/portable) as z:
    z.extractall(work/'Kokoro')
root=next((work/'Kokoro').rglob(app)).parent

old530=base/'baseline530/BEO_Voice_Studio_Lite_5.3.1_Update.zip'
assert digest(old530)=='9a9ba7d6e3b312817502cc2ab8e1d56cb53125b7c74ccb9cdc1c721fac4d630b'
payload={}
with zipfile.ZipFile(old530) as z:
    assert z.testzip() is None
    old=ET.fromstring(z.read('manifest.xml'))
    assert old.get('version')=='5.3.1'
    for f in old:
        n=f.get('path')
        p=work/'baseline-payload'/n
        p.parent.mkdir(parents=True,exist_ok=True)
        p.write_bytes(z.read('payload/'+n))
        assert digest(p)==f.get('sha256') and p.stat().st_size==int(f.get('size'))
        payload[n]=p
assert len(payload)==129
payload.update({app:build/app,updater:build/updater,**{'source/'+n:src/n for n in files+['Updater.cs','BUILD_APP_530.cmd','assets/V15VoiceStudio.ico']}})
payload['HUONG_DAN_5.3.txt']=base/'HUONG_DAN_5.3.txt'
for n in ['dubbing_worker.py','setup_dub.py','auto532.py']: payload['source/dub/'+n]=src/'dub'/n
assert digest(payload['source/kokoro413gpu/sherpa-onnx-c-api.dll'])=='5332afa35b8dc7cb432df015a3664c82b12a056d69b68dc9db6e2d84426a4f73'
manifest=ET.Element('update',product='V15VoiceStudio',version='5.3.2',kind='core',space=str(sum(p.stat().st_size for p in payload.values())*3))
package=base/'BEO_Voice_Studio_Lite_5.3.2_Update.zip'
with zipfile.ZipFile(package,'w',zipfile.ZIP_DEFLATED) as z:
    for n,p in payload.items():
        ET.SubElement(manifest,'file',path=n,size=str(p.stat().st_size),sha256=digest(p))
        z.write(p,'payload/'+n)
    z.writestr('manifest.xml',ET.tostring(manifest))
with zipfile.ZipFile(package) as z:
    assert z.testzip() is None
    entries=ET.fromstring(z.read('manifest.xml'))
    assert len(entries)==130 and len(set(f.get('path') for f in entries))==130
    for f in entries:assert hashlib.sha256(z.read('payload/'+f.get('path'))).hexdigest()==f.get('sha256')
compile_test('FreshUpdaterRunner',work,'/reference:'+str(root/updater),'FreshUpdaterRunner.cs')
shutil.copy(root/updater,work)
test('FreshUpdaterRunner',work,old530,root)
launch(root,'5.3.1')
for name in ['model','validation','dubbing','archive']:
    marker=root/name/'keep531.txt';marker.parent.mkdir(exist_ok=True);marker.write_text('preserve')
prior={p:digest(p) for p in root.rglob('*') if p.is_file() and p.relative_to(root).as_posix() not in payload}
def wait_relaunch(folder):
    run('powershell','-NoProfile','-Command',"""
for($i=0;$i -lt 120;$i++){
    Start-Sleep -Milliseconds 500
    $p=Get-Process V15VoiceStudio -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowTitle.Contains('5.3.2') -and $_.Responding }
    if($p){
        $handle=$p.Handle
        Start-Sleep -Seconds 3
        $p.Refresh()
        if($p.HasExited -or !$p.Responding){throw 'Not responsive after update'}
        Write-Host PASS Auto-restarted $p.MainWindowTitle
        if(!$p.CloseMainWindow()){throw 'Window refused close'}
        if(!$p.WaitForExit(25000)){throw 'Close timeout'}
        Write-Host Exit $p.ExitCode
        if($p.ExitCode -ne 0){throw 'Bad exit code'}
        exit 0
    }
}
Get-Process V15* | Format-Table Name,MainWindowTitle
throw 'Automatic relaunch failed'
""",cwd=folder,timeout=90)

compile_test('UpgradeUI',root,'/reference:'+str(root/app),qa/'UpgradeUI.cs')
run(root/'UpgradeUI.exe',package,cwd=root,timeout=90)
wait_relaunch(root)
assert all(digest(root/n)==digest(p) for n,p in payload.items())
assert all(digest(p)==h for p,h in prior.items())
print('PASS Windows 5.3.1 -> 5.3.2',len(prior),'preserved',digest(package))
compile_test('Fit531',root,'/reference:'+str(root/app),qa/'Fit531.cs')
test('Fit531',root,root)

sys.path.insert(0,str(src/'dub'))
import auto532 as auto, dubbing_worker as d
import wave
home=work/'mt-home'
home.mkdir()
auto.install(home,d.progress)
rows=[(1.,6.,'他在山里发现了一间旧木屋'),(6.,10.,'门已经坏了'),(12.,18.,'他决定修好木门，今晚就住在这里。')]
translated=auto.translate(home,rows,d.progress)
print("AUTO532",translated,flush=True)
assert len(translated)==3 and all(d.usable_english(x[2],y[2]) for x,y in zip(rows,translated))
assert 'door' in ' '.join(t[2] for t in translated).lower()
inp=work/'input.srt'
inp.write_text(d.srt(translated),encoding='utf8')
compile_test('Stage532',root,'/reference:'+str(root/app),qa/'Stage532.cs')
stage=work/'stage'
test('Stage532',root,root,stage,inp)
out=work/'checked.wav'
auto.fit(stage,out,work,20,d.progress)
with wave.open(str(out)) as v:
    assert v.getnframes()==20*24000
    for a,b,t in auto.parse(out.with_suffix('.srt').read_text()):
        v.setpos(a*24);assert any(v.readframes((b-a)*24))
assert len(auto.parse(out.with_suffix('.srt').read_text()))==3
assert auto.schedule([(0,200,'Too short')],[8000],2000) is None
print('PASS Qwen offline translation, Windows Logan, adaptive SRT and WAV, no truncation')
