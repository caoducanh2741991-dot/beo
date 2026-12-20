"""Install, test and verify exact candidate on disposable Windows x64, not a real RTX 2070."""
import ctypes, hashlib, json, os, re, shutil, subprocess as sp, sys, time
from pathlib import Path
from xml.etree import ElementTree as ET
ROOT=Path.cwd()
OUT=ROOT/'release510'
EVID=ROOT/'full-evidence'
CSC=Path(os.environ['WINDIR'])/'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
INSTALLER='BEO_Voice_Studio_Lite_5.1_Full_Setup.exe'
UPDATE=ROOT/'baseline510/BEO_Voice_Studio_Lite_5.1_Update.zip'
os.environ['BEO_SHOTS']=str(EVID)
os.environ['BEO_QA_LOG']='1'
assert sys.platform=='win32' and os.environ.get('GITHUB_ACTIONS')=='true' and os.environ.get('RUNNER_ENVIRONMENT')=='github-hosted'
EVID.mkdir();OUT.mkdir()
def sha(p):
    with Path(p).open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def run(*a,cwd=ROOT,timeout=900,**kw):
    print('RUN',Path(str(a[0])).name,flush=True)
    return sp.run(list(map(str,a)),cwd=cwd,timeout=timeout,check=True,**kw)
def check(condition,name):
    assert condition,name
    print('PASS',name,flush=True)
groups=('app','gpu','voicevox')
records=[]
for g in groups:
    folder=ROOT/'incoming'/g
    rows=[line.split('\t') for line in (folder/(g+'.tsv')).read_text(encoding='utf-8').splitlines()]
    assert all(len(r)==5 and r[1]==g for r in rows)
    for kind,group,name,size,h in rows:
        if kind=='part':
            p=folder/name
            check(p.stat().st_size==int(size) and sha(p)==h,'producer part '+name)
            p.replace(OUT/name)
    records.extend(rows)
manifest=ROOT/'full510-manifest.tsv'
manifest.write_text(''.join('\t'.join(r)+'\n' for r in records),encoding='utf-8')
shutil.copyfile(manifest,EVID/'full510-manifest.tsv')
# WinExe, no admin, official desktop icon, embedded verified manifest.
run(CSC,'/nologo','/codepage:65001','/platform:x64','/target:winexe',
    '/out:'+str(OUT/INSTALLER),'/resource:'+str(manifest)+',BEO.FullManifest',
    '/win32icon:'+str(ROOT/'source/assets/V15VoiceStudio.ico'),
    *['/r:'+n+'.dll' for n in ('System','System.Core','System.Drawing','System.Windows.Forms','System.IO.Compression','System.IO.Compression.FileSystem')],
    ROOT/'full510/Setup.cs')
setup=OUT/INSTALLER
local=Path(os.environ['LOCALAPPDATA'])
target=ROOT/'BEO install 5.1'
vv=local/'V15VoiceStudio/voicevox/cpu-0.26.2'
check(not target.exists() and not vv.exists(),'clean app and VOICEVOX installation')
def install(dest,log,success):
    p=sp.run([str(setup),'--install',str(dest),'--accept-licenses',str(EVID/log)],cwd=OUT,timeout=1800)
    check((p.returncode==0)==success,log)
    if not success:check(not dest.exists() and not vv.exists(),'failed install publishes no folder')
# Test missing and corrupt part, before the expensive success case.
first=next(OUT.glob('BEO_5.1_app.001'))
hold=first.with_suffix('.missing')
first.rename(hold)
try:install(ROOT/'missing-target','missing-part.txt',False)
finally:hold.rename(first)
with first.open('r+b') as f:
    original=f.read(1)
    f.seek(0);f.write(bytes([original[0]^1]))
try:install(ROOT/'corrupt-target','corrupt-part.txt',False)
finally:
    with first.open('r+b') as f:f.write(original)
check(sha(first)==next(r[4] for r in records if r[0]=='part' and r[2]==first.name),'corrupt fixture restored')
# Test the real interactive Setup window opens without downloading.
run('powershell','-NoProfile','-Command',f"""
$ErrorActionPreference='Stop'
$p=Start-Process -FilePath '{setup}' -PassThru
try {{
 for($i=0;$i -lt 60;$i++){{
  Start-Sleep -Milliseconds 500
  $p.Refresh()
  if($p.HasExited){{throw 'Setup exited early'}}
  if($p.MainWindowTitle.Contains('Full Offline 5.1') -and $p.Responding){{Write-Host PASS $p.MainWindowTitle; $p.CloseMainWindow() | Out-Null; if(!$p.WaitForExit(12000)){{throw 'Setup did not close'}}; exit 0}}
 }}
 throw 'Setup window timeout'
}} finally {{if(!$p.HasExited){{$p.Kill()}}}}
""",timeout=60)
install(target,'install.txt',True)
for kind,group,name,size,h in records:
    if kind=='file':
        p=(vv if group=='voicevox' else target)/name
        assert p.is_file() and p.stat().st_size==int(size) and sha(p)==h,(group,name)
check(True,'every installed file matches manifest size/SHA256')
check((vv/'ready.sha256').read_text()=='82B65585A733AFC8BC8FE48AF998F0145AF88936835FF6CE73DC7254CA74A5D2','VOICEVOX ready marker')
# Exact tested 5.1 app/updater bytes before and after an actual in-place same-version ZIP.
import zipfile
check(sha(UPDATE)=='9b0b375c3facc81b8d0567fdae3efcda7feac7d2ca56d2261a42ed4176a35f37','released 5.1 ZIP')
with zipfile.ZipFile(UPDATE) as z:
    header=ET.fromstring(z.read('manifest.xml'))
    for n in ('V15VoiceStudio.exe','V15Updater.exe'):
        check(sha(target/n)==next(row.get('sha256') for row in header if row.get('path')==n),'exact release '+n)
    update_paths={row.get('path') for row in header}
keep=target/'USER_KEEP.txt';keep.write_text('private file')
p=sp.run([str(setup),'--install',str(target),'--accept-licenses',str(EVID/'existing-target.txt')],cwd=OUT,timeout=60)
check(p.returncode!=0 and keep.read_text()=='private file','installer refuses overwrite')
# Native CUDA runtime integrity & C-API isolation, not real GPU rendering.
gpu=target/'engine/gpu';api=target/'source/kokoro413gpu'
with os.add_dll_directory(str(gpu)),os.add_dll_directory(str(api)):
    ctypes.WinDLL(str(gpu/'onnxruntime.dll'))
    lib=ctypes.CDLL(str(api/'sherpa-onnx-c-api.dll'))
    for n,v in [('SherpaOnnxGetVersionStr',b'1.13.8'),('SherpaOnnxGetOnnxruntimeVersionStr',b'1.28.2')]:
        m=getattr(lib,n);m.restype=ctypes.c_char_p;check(v in m(),n)
env=os.environ.copy();env['BEO_CUDA413']='1'
p=sp.run([str(target/'V15VoiceStudio.exe'),'--kokoro416','2'],cwd=target,env=env,input=b'K'+(41624000).to_bytes(4,'little'),capture_output=True,timeout=60)
check(p.returncode!=0 and b'CUDA' in p.stderr and not p.stdout.startswith((41624000).to_bytes(4,'little')),'official CUDA fails closed without NVIDIA device')
# Compile test harnesses only in disposable installed copy.
refs=re.findall(r'/reference:\S+', (ROOT/'source/BUILD_APP_510.cmd').read_text())
def compile(name,source,app='V15VoiceStudio.exe'):
    run(CSC,'/nologo','/codepage:65001','/platform:x64','/main:'+name,
        '/out:'+str(target/(name+'.exe')),*refs,'/reference:'+str(target/app),source)
def test(name,*args,timeout=900):run(target/(name+'.exe'),*args,cwd=target,timeout=timeout)
compile('FullSmoke',ROOT/'full510/FullSmoke.cs');test('FullSmoke',EVID)
compile('MixTest',ROOT/'qa416/MixTest.cs');test('MixTest',timeout=900)
compile('NarrateTest',ROOT/'qa416/NarrateTest.cs');test('NarrateTest');test('NarrateTest','tom');test('NarrateTest','vv',timeout=900)
compile('VoicevoxTests',ROOT/'qa416/VoicevoxTests.cs');test('VoicevoxTests','managed',timeout=900)
pid=int((target/'vvpid').read_text());time.sleep(2)
run('powershell','-NoProfile','-Command',f"if(Get-Process -Id {pid} -ErrorAction SilentlyContinue){{throw 'VOICEVOX child still running'}}")
# Actual one-/two-voice source-only workflow and WinForms opening (same existing QA except fresh catalog size/version).
smoke=ROOT/'FreshFullSmoke.cs'
s=(ROOT/'source/Fresh412Smoke.cs').read_text(encoding='utf-8-sig').replace('4.1.2.0','5.1.0.0').replace('4.1.2','5.1').replace('catalog.All.Count()==20','catalog.All.Count(p=>p.Kind==EngineKind.Kokoro)==20').replace('Fresh412Smoke','FreshFullSmoke')
smoke.write_text(s,encoding='utf-8')
compile('FreshFullSmoke',smoke);test('FreshFullSmoke',EVID,timeout=900)
compile('FreshUpdaterRunner',ROOT/'source/FreshUpdaterRunner.cs','V15Updater.exe')
test('FreshUpdaterRunner',UPDATE,target)
check(keep.read_text()=='private file','ZIP updater preserves user data')
for kind,g,n,sz,h in records:
    if kind=='file' and g!='voicevox' and n not in update_paths:
        check((target/n).is_file() and sha(target/n)==h,'preserved '+n) if n in ('model/model.onnx','engine/gpu/onnxruntime.dll','source/tom419/model.onnx','piper_john/model.onnx','voice_profiles.tsv') else None
check(sha(vv/'run.exe')==next(r[4] for r in records if r[0]=='file' and r[1]=='voicevox' and r[2]=='run.exe'),'VOICEVOX preserved after ZIP update')
# Validate the desktop shortcut points to the actual executable.
run('powershell','-NoProfile','-Command',f"""
$ErrorActionPreference='Stop'
$p=Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'BÉO Voice Studio Lite 5.1.lnk'
if(!(Test-Path $p)){{throw 'Missing desktop link'}}
$s=(New-Object -ComObject WScript.Shell).CreateShortcut($p)
if($s.TargetPath -ne '{target / 'V15VoiceStudio.exe'}'){{throw 'Wrong shortcut target'}}
Write-Host PASS shortcut
""",timeout=60)
shutil.copyfile(ROOT/'full510/HUONG_DAN_FULL_5.1.txt',OUT/'HUONG_DAN_FULL_5.1.txt')
result={'version':'5.1.0','original_update_sha256':sha(UPDATE),'full_manifest_sha256':sha(manifest),
        'windows_fresh_install':True,'all_installed_files_verified':True,'missing_and_corrupt_parts_rejected':True,
        'existing_install_protected':True,'zip_update_tested':True,'actual_windows_cpu_speech':True,'cuda_runtime_loaded_without_physical_gpu':True,
        'physical_RTX2070_tested':False,'voicevox_managed_lifecycle_tested':True,
        'groups':{g:{'files':sum(r[0]=='file' and r[1]==g for r in records),'installed_bytes':sum(int(r[3]) for r in records if r[0]=='file' and r[1]==g),'download_bytes':sum(int(r[3]) for r in records if r[0]=='part' and r[1]==g)} for g in groups}}
(OUT/'FULL_INSTALL_VALIDATION.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
(OUT/'SHA256SUMS.txt').write_text(''.join(sha(p)+'  '+p.name+'\n' for p in sorted(OUT.iterdir()) if p.is_file()),encoding='utf-8')
print('VALIDATED',json.dumps(result),flush=True)
