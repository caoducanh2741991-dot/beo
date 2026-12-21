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
shutil.copy(build/app,work)
for name in ['UpdaterTests','FreshUpdaterBaseTests']:
    compile_test(name,work,'Updater.cs',name+'.cs')
    test(name,work)
failures=[]
def isolate(name):
    state=Path(os.environ['LOCALAPPDATA'])/'V15VoiceStudio'
    if state.exists():
        shutil.move(str(state),str(work/('state-before-'+name)))
def check_ui(name):
    isolate(name)
    ui=work/name
    (ui/'validation').mkdir(parents=True)
    shutil.copy(qa/'tests/voice_profiles.tsv',ui)
    (ui/'model/espeak-ng-data').mkdir(parents=True)
    for item in ['model.onnx','tokens.txt','voices.bin','lexicon-us-en.txt']:
        (ui/'model'/item).write_text('fixture')
    (ui/'engine').mkdir()
    stub=ui/'Guard.cs'
    stub.write_text('class Guard {static void Main(){System.IO.File.WriteAllText(System.IO.Path.Combine(System.AppDomain.CurrentDomain.BaseDirectory,"../auto-tts-called"),"called");}}')
    run(csc,'/nologo','/out:'+str(ui/'engine/sherpa-onnx-offline-tts.exe'),stub)
    compile_test(name,ui,*files,qa/'tests'/(name+'.cs'))
    test(name,ui)

early_evidence=base/'evidence'
early_evidence.mkdir(exist_ok=True)
os.environ['BEO_SHOTS']=str(early_evidence)
for name in ['Lite412QueueUiTests','Lite412UiTests','Unified50Tests','CloneQualityUi52','Dubbing53Tests']:
    try:
        check_ui(name)
    except Exception as err:
        print('UI FAILED',name,err,flush=True)
        failures.append(name)
isolate('Kokoro')
portable='BEO_Voice_Studio_4.1.2_Fresh_Kokoro_Portable.zip'
run('curl.exe','-fLsS','--retry','3','-o',portable,
    'https://github.com/caoducanh2741991-dot/beo/releases/download/v4.1.2/'+portable,timeout=420)
assert digest(work/portable)=='e6313d5f3897aa16ae3596497d50cf7c2443ed0acca4e3efa65c4c40607f965d'
with zipfile.ZipFile(work/portable) as z:
    z.extractall(work/'Kokoro')
root=next((work/'Kokoro').rglob(app)).parent
launch(root,'4.1.2')
# Reuse every pinned model and runtime byte of the exact released 5.0 ZIP.
old413=base/'baseline413/BEO_Voice_Studio_Lite_4.1.13_Update.zip'
assert digest(old413)=='2e5f59b08584ed52ea614cc8c12975ad39f6a2a02dde31e617fff50fbb0947ba'
old414=base/'baseline414/BEO_Voice_Studio_Lite_4.1.14_Update.zip'
assert digest(old414)=='61af7abc2454997db09e3d88d98830f4834ce12f1e81cf186aa52d79ba7c31b3'
baseline=base/'baseline/BEO_Voice_Studio_Lite_5.0_Update.zip'
assert digest(baseline)=='7a7ec554647e16dde472e4526e0810b5551ed304458e01cfcb205611d1dab6b3'
old510=base/'baseline510/BEO_Voice_Studio_Lite_5.1_Update.zip'
assert digest(old510)=='9b0b375c3facc81b8d0567fdae3efcda7feac7d2ca56d2261a42ed4176a35f37'
old520=base/'baseline520/BEO_Voice_Studio_Lite_5.2_Update.zip'
assert digest(old520)=='fe8a13b22c793f246f12b46c2ddd8f59448a964d4e6bd405d58de8a9b1a588a9'
payload={}
with zipfile.ZipFile(old520) as z:
    assert z.testzip() is None
    old=ET.fromstring(z.read('manifest.xml'))
    assert old.get('version')=='5.2.0'
    for f in old:
        n=f.get('path')
        p=work/'baseline-payload'/n
        p.parent.mkdir(parents=True,exist_ok=True)
        p.write_bytes(z.read('payload/'+n))
        assert digest(p)==f.get('sha256') and p.stat().st_size==int(f.get('size'))
        payload[n]=p
assert len(payload)==123
payload.update({app:build/app,updater:build/updater,**{'source/'+n:src/n for n in files+['Updater.cs','BUILD_APP_530.cmd','assets/V15VoiceStudio.ico']}})
payload['HUONG_DAN_5.3.txt']=base/'HUONG_DAN_5.3.txt'
for n in ['dubbing_worker.py','setup_dub.py']: payload['source/dub/'+n]=src/'dub'/n
assert digest(payload['source/kokoro413gpu/sherpa-onnx-c-api.dll'])=='5332afa35b8dc7cb432df015a3664c82b12a056d69b68dc9db6e2d84426a4f73'
manifest=ET.Element('update',product='V15VoiceStudio',version='5.3.0',kind='core',space=str(sum(p.stat().st_size for p in payload.values())*3))
package=base/'BEO_Voice_Studio_Lite_5.3_Update.zip'
with zipfile.ZipFile(package,'w',zipfile.ZIP_DEFLATED) as z:
    for n,p in payload.items():
        ET.SubElement(manifest,'file',path=n,size=str(p.stat().st_size),sha256=digest(p))
        z.write(p,'payload/'+n)
    z.writestr('manifest.xml',ET.tostring(manifest))
with zipfile.ZipFile(package) as z:
    assert z.testzip() is None
    entries=ET.fromstring(z.read('manifest.xml'))
    assert len(entries)==129 and len(set(f.get('path') for f in entries))==129
    assert all(hashlib.sha256(z.read('payload/'+f.get('path'))).hexdigest()==f.get('sha256') and len(z.read('payload/'+f.get('path')))==int(f.get('size')) for f in entries)
    for prior in (old520,old510,baseline,old414,old413):
        with zipfile.ZipFile(prior) as original:
            for f in ET.fromstring(original.read('manifest.xml')):
                name=f.get('path')
                if not name.endswith(('.cs','.cmd','.txt','.exe')) or name.startswith(('engine/','model/','source/kokoro','source/intl','source/mls','source/archive','source/tom')):
                    assert hashlib.sha256(z.read('payload/'+name)).hexdigest()==f.get('sha256'),name
print('PASS 129 manifest entries; original runtime and model bytes')
for d in ['cache','clone','runtime','queue']:
    p=root/d/'keep.txt'
    p.parent.mkdir(exist_ok=True)
    p.write_text('preserve')
before={p:digest(p) for p in root.rglob('*') if p.is_file() and p.relative_to(root).as_posix() not in payload}
compile_test('FreshUpdaterRunner',work,'/reference:'+str(root/updater),'FreshUpdaterRunner.cs')
shutil.copy(root/updater,work)
test('FreshUpdaterRunner',work,package,root)
assert all(digest(root/n)==digest(p) for n,p in payload.items())
assert all(digest(p)==h for p,h in before.items())
print('PASS preserved',len(before),'old files')
launch(root,'5.3')
launch(root,'5.3')
compile_test('CloneQualityTests52',root,'/reference:'+str(root/app),src/'CloneQualityTests52.cs')
test('CloneQualityTests52',root,root)
os.environ["BEO_SHOTS"]=str(base/"evidence")
compile_test("IntlTest",root,"/reference:"+str(root/app),qa/"IntlTest.cs")
test("IntlTest",root)
compile_test("NarrateTest",root,"/reference:"+str(root/app),qa/"NarrateTest.cs")
compile_test("VoicevoxTests",root,'/reference:'+str(root/app),qa/"VoicevoxTests.cs")
run(root/"VoicevoxTests.exe",cwd=root,timeout=810)
test("VoicevoxTests",root,"managed")
pid=int((root/"vvpid").read_text())
import time
time.sleep(2)
run("powershell","-NoProfile","-Command",f"if(Get-Process -Id {pid} -ErrorAction SilentlyContinue){{throw 'child still running'}}")
print("PASS VV engine exits with host")
test("NarrateTest",root,"vv")
exe=Path(os.environ['LOCALAPPDATA'])/'V15VoiceStudio/voicevox/cpu-0.26.2/run.exe'
vv=sp.Popen([str(exe),'--host','127.0.0.1','--port','50021'],cwd=exe.parent,stdout=sp.DEVNULL,stderr=sp.DEVNULL)
try:
 for _ in range(100):
    time.sleep(1)
    if sp.run(['curl.exe','-fs','http://127.0.0.1:50021/speakers'],stdout=sp.DEVNULL).returncode==0:break
 else:raise RuntimeError('external engine timeout')
 test("VoicevoxTests",root,"external")
 assert vv.poll() is None
 print("PASS VV external engine remains alive")
finally:vv.terminate();vv.wait(timeout=15)
test("NarrateTest",root)
test("NarrateTest",root,"tom")
compile_test('MixTest',root,'/reference:'+str(root/app),qa/'MixTest.cs')
test('MixTest',root)
# No GPU hardware on GitHub's Windows runner. Inject an explicitly failing legacy
# CUDA executable; never claim that this is real CUDA synthesis.
gpu=root/'engine/gpu';gpu.mkdir()
try:
    run(csc,'/nologo','/out:'+str(gpu/'sherpa-onnx-offline-tts.exe'),qa/'FallbackGpu413.cs')
    for name in ['onnxruntime.dll','onnxruntime_providers_cuda.dll','onnxruntime_providers_shared.dll']:
        (gpu/name).write_text('invalid test fixture')
    compile_test('Gpu413Tests',root,'/reference:'+str(root/app),qa/'Gpu413Tests.cs')
    test('Gpu413Tests',root)
finally: shutil.rmtree(gpu)
run(root/app,'--smoke-ui',cwd=root,timeout=60)
assert (Path(tempfile.gettempdir())/'v15-ui.png').stat().st_size>0
smoke=work/'Fresh414.cs'
smoke.write_text((src/'Fresh412Smoke.cs').read_text(encoding='utf-8-sig').replace('4.1.2.0','5.3.0.0').replace('4.1.2','5.3'),encoding='utf-8')
compile_test('Fresh412Smoke',root,'/reference:'+str(root/app),smoke)
test('Fresh412Smoke',root,work/'proof')
try:
    compile_test('Timeline414',root,'/reference:'+str(root/app),qa/'Timeline414.cs')
    test('Timeline414',root)
except Exception as err:
    print('Timeline test failed',err)
    failures.append('Timeline414')
# Repeat through the actual Settings button and native Windows file chooser.
with zipfile.ZipFile(work/portable) as z:
    z.extractall(work/'Previous')
previous=next((work/'Previous').rglob(app)).parent
def ui_driver(folder):
    compile_test('UpgradeUI',folder,'/reference:'+str(folder/app),qa/'UpgradeUI.cs')
test('FreshUpdaterRunner',work,baseline,previous)
launch(previous,'5.0')
# Tom is optional and installed during the narration test; use exactly the same model in both benchmarks.
shutil.copytree(root/'source/tom419',previous/'source/tom419')
for folder in (previous,root):
    compile_test('Bench',folder,'/reference:'+str(folder/app),qa/'Bench.cs')
    test('Bench',folder)
    compile_test('First',folder,'/reference:'+str(folder/app),qa/'First.cs')
    compile_test('ComparePcm',folder,'/reference:'+str(folder/app),qa/'ComparePcm.cs')
    test('ComparePcm',folder)
    if folder==previous:
        for k in range(3):shutil.copy(folder/f'pcm{k}.wav',folder/f'ref{k}.wav')
        test('ComparePcm',folder)
# Each command starts a fresh app process and uses a fresh script/checkpoint.
for mode,n in [('txt',1),('txt',6),('mlssrt',12),('tomsrt',12),('vvsrt',1),('vvsrt',6)]:
    for i in range(2):
        for folder in ((previous,root) if i%2==0 else (root,previous)):
            test('First',folder,mode,n)
for i in range(2):
    for folder in ((previous,root) if i==0 else (root,previous)):
        before_runs=set((folder/'runs').glob('*/out*.wav'))
        test("First",folder,"logansrt",20,qa/"Kokoro_Test_US_2min.srt")
        if folder==previous:
            new_wav=set((folder/'runs').glob('*/out*.wav'))-before_runs
            assert len(new_wav)==1,new_wav
            raw_logan=next(iter(new_wav))
for i in range(2):
    for folder in ((previous,root) if i==0 else (root,previous)):
        test("First",folder,"liamsrt",50,qa/"Kokoro_Test_US_5min_A.srt")
for i in range(2):
    for folder in ((previous,root) if i==0 else (root,previous)):
        test("First",folder,"logannormsrt",50,qa/"Kokoro_Test_US_5min_A.srt")
for i in range(2):
    test("First",root,"warmtxt",1)
    test("First",root,"warmvvsrt",1)
for mode in ["jp","jpsrt","fr","frsrt"]:test("First",root,mode,2)
test("First",root,"mix",6)
test("First",root,"mixsrt",4)
import wave,array,math
def pcm(file):
    with wave.open(str(file),'rb') as w:
        assert w.getframerate()==24000 and w.getnchannels()==1
        return array.array('h',w.readframes(w.getnframes()))
def metrics(x,y):
    def cos(a,b):
        return sum(u*v for u,v in zip(a,b))/math.sqrt(sum(u*u for u in a)*sum(v*v for v in b))
    def rms(a):
        return math.sqrt(sum(t*t for t in a)/len(a))
    def env(a):
        return [rms(a[j:j+480]) for j in range(0,len(a),480)]
    return cos(x,y),cos(env(x),env(y)),20*math.log10(rms(y)/rms(x)),abs(len(x)-len(y))/24000
for i in range(3):
    x,y=[pcm(folder/('pcm'+str(i)+'.wav')) for folder in (previous,root)]
    reference=pcm(previous/f'ref{i}.wav')
    control=metrics(x,reference)
    v=metrics(x,y)
    print('RESULT PCM',i,'raw,20ms envelope,dB,seconds','500 control',control,'510',v)
    assert v[1]>.985 and abs(v[2])<.6 and v[3]<.02 and max(y)>100
    assert v[1]>=control[1]-.012
evidence=base/'evidence'
evidence.mkdir(exist_ok=True)
os.environ['BEO_SHOTS']=str(evidence)
# Isolate actual normalization from model timing. Same spoken Logan PCM,
# extended to five minutes, unaltered and a headroom-controlled linear fixture.
import statistics
raw=pcm(raw_logan)
repeat=(raw*((7200000+len(raw)-1)//len(raw)))[:7200000]
fixture=work/'spoken.wav'
with wave.open(str(fixture),'wb') as w:
    w.setparams((1,2,24000,0,'NONE','not compressed'));w.writeframes(repeat.tobytes())
# The pinned minimal Windows FFmpeg deliberately lacks alimiter.
# Generate deterministic headroom-controlled spoken PCM using Python only.
def write_pcm(path,samples):
    with wave.open(str(path),'wb') as w:
        w.setparams((1,2,24000,0,'NONE','not compressed'));w.writeframes(samples.tobytes())
linear=work/'linear.wav'
write_pcm(linear,array.array('h',(round(6553*math.tanh(x/1000)) for x in repeat)))
# Force dynamic fallback with a greater-than-12 dB boost required while
# retaining real speech; silence uses the exact legacy copy branch.
quiet=work/'quiet.wav'
write_pcm(quiet,array.array('h',(round(x*10**(-28/20)) for x in repeat)))
silence=work/'silence.wav'
with wave.open(str(silence),'wb') as w:
    w.setparams((1,2,24000,0,'NONE','not compressed'));w.writeframes(bytes(24000*2*4))
for folder in (previous,root):
    compile_test('Loudness510',folder,'/reference:'+str(folder/app),qa/'Loudness510.cs')
def loud(folder,source,tag,extra=False):
    dest=work/(tag+'.wav')
    cmd=[str(folder/'Loudness510.exe'),str(source),str(dest),'-18']
    if extra:cmd.append('edge')
    result=sp.run(cmd,cwd=folder,check=False,timeout=240,capture_output=True,text=True,encoding='utf-8',errors='replace')
    print(result.stdout,flush=True)
    if result.stderr:print(result.stderr,flush=True)
    result.check_returncode()
    m=re.search(r'LOUDNESS_RESULT (\S+) (\S+) (\S+) (\S+)',result.stdout)
    assert m,result.stdout
    return tuple(float(x.replace('-Infinity','-inf')) for x in m.groups()),dest,result.stdout
def compare_loud(source,name,rounds):
    times=[[],[]]
    for i in range(rounds):
        results={}
        for k in ([0,1] if i%2==0 else [1,0]):
            folder=(previous,root)[k]
            results[k]=loud(folder,source,name+str(i)+'-'+str(k),extra=name=='linear' and k==1 and i==0)
            times[k].append(results[k][0][0])
        old,new=results[0],results[1]
        if 'LOUDNESS_FAST_ACCEPTED' in new[2]:
            assert name not in ('quiet','silence')
            assert abs(new[0][1]+18)<=.3 and new[0][2]<=-1.05
            assert abs(new[0][1]-old[0][1])<=.35
            x,y=pcm(old[1]),pcm(new[1])
            assert len(x)==len(y)
            # PCM similarity: ordinary gain only, no altered timing.
            v=metrics(x,y)
            assert v[0]>.999 and v[1]>.999 and abs(v[2])<.35 and v[3]==0,v
            print('PASS fast linear',name,v)
        else:
            assert 'LOUDNESS_FAST_FALLBACK' in new[2],new[2]
            assert name!='linear','controlled linear speech did not accept the fast path'
            assert pcm(old[1])==pcm(new[1]),'Legacy PCM changed on fallback'
            print('PASS exact fallback',name)
        old[1].unlink();new[1].unlink()
    a,b=map(statistics.median,times)
    print('LOUDNESS_BENCH',name,'old',a,'new',b,'ratio',a/max(.001,b),flush=True)
    if name=='linear':assert b<a,'Linear normalization did not accelerate on Windows'
compare_loud(linear,'linear',3)
compare_loud(fixture,'speech',2)
compare_loud(quiet,'quiet',1)
compare_loud(silence,'silence',1)
def wait_relaunch(folder):
    run('powershell','-NoProfile','-Command',"""
for($i=0;$i -lt 120;$i++){
    Start-Sleep -Milliseconds 500
    $p=Get-Process V15VoiceStudio -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowTitle.Contains('5.3') -and $_.Responding }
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
# 5.0 -> 5.3 installation through its existing updater, preserving all nonpayload files.
before414={p:digest(p) for p in previous.rglob('*') if p.is_file() and p.relative_to(previous).as_posix() not in payload}
ui_driver(previous)
run(previous/'UpgradeUI.exe',package,cwd=previous,timeout=65)
wait_relaunch(previous)
assert digest(previous/app)==digest(build/app)
assert all(digest(p)==h for p,h in before414.items())
print('PASS native 5.0 to 5.3 and preserved',len(before414),'original files')
launch(previous,'5.3')
# The verified real VOICEVOX installation is under the current LocalAppData
# state directory. Test its automatic warm-up before the direct-4.1.13
# scenario isolates (moves) that directory, not against a missing fixture.
assert exe.is_file() and (exe.parent/'ready.sha256').is_file() and (exe.parent/'engine_internal').is_dir(), 'Installed VOICEVOX fixture missing before warm-up'
compile_test('WarmUi4112',root,'/reference:'+str(root/app),qa/'WarmUi4112.cs')
test('WarmUi4112',root)
# The user's actual path: 4.1.13 directly to 5.3 via native Settings.
isolate('direct413')
with zipfile.ZipFile(work/portable) as z:
    z.extractall(work/'Direct413')
previous=next((work/'Direct413').rglob(app)).parent
test('FreshUpdaterRunner',work,old413,previous)
launch(previous,'4.1.13')
for d in ['cache','clone','runtime','queue']:
    marker=previous/d/'direct413-keep.txt'
    marker.parent.mkdir(exist_ok=True)
    marker.write_text('do not overwrite')
before413={p:digest(p) for p in previous.rglob('*') if p.is_file() and p.relative_to(previous).as_posix() not in payload}
ui_driver(previous)
run(previous/'UpgradeUI.exe',package,cwd=previous,timeout=65)
wait_relaunch(previous)
assert digest(previous/app)==digest(build/app)
assert all(digest(p)==h for p,h in before413.items())
print('PASS direct 4.1.13 to 5.3 and preserved',len(before413),'original files')
ui_driver(previous)
run(previous/'UpgradeUI.exe',cwd=previous,timeout=50)

if failures: raise RuntimeError(failures)
normal=Path(os.environ["LOCALAPPDATA"])/"V15VoiceStudio"
snapshot={p:digest(p) for p in normal.glob("*.xml")}
run("powershell","-NoProfile","-Command","""
$p=Start-Process .\\V15VoiceStudio.exe -ArgumentList '--safe-mode' -PassThru
Start-Sleep -Seconds 5
$p.Refresh()
if(!$p.Responding -or !$p.MainWindowTitle.Contains('phiên tạm')){throw 'safe mode'}
if(!$p.CloseMainWindow() -or !$p.WaitForExit(15000) -or $p.ExitCode -ne 0){throw 'safe close'}
""",cwd=root)
assert snapshot and all(digest(p)==v for p,v in snapshot.items())
print('PASS safe mode left original profile XML intact')
isolate('PowerTests')
compile_test('PowerTests',root,'/reference:'+str(root/app),qa/'PowerTests.cs')
test('PowerTests',root)
compile_test('SessionChecks',root,'/reference:'+str(root/app),qa/'SessionChecks.cs')
test('SessionChecks',root)
# Simulate an old installation without the shared C library, in our temporary copy only.
engine_dll=root/'engine'/'sherpa-onnx-c-api.dll'
engine_dll.rename(work/'old-api.dll')
try:
    test('First',root,'txt','3')
    print('PASS private CPU runtime on legacy installation')
finally:
    (work/'old-api.dll').rename(engine_dll)
# Ensure direct update through the already-released 5.1 updater.
with zipfile.ZipFile(work/portable) as z:z.extractall(work/'Direct510')
prior510=next((work/'Direct510').rglob(app)).parent
test('FreshUpdaterRunner',work,old510,prior510)
launch(prior510,'5.1')
for name in ['cache','clone','runtime','queue']:
    marker=prior510/name/'clone52-keep.txt';marker.parent.mkdir(exist_ok=True);marker.write_text('preserve existing data')
prior_files={p:digest(p) for p in prior510.rglob('*') if p.is_file() and p.relative_to(prior510).as_posix() not in payload}
ui_driver(prior510)
run(prior510/'UpgradeUI.exe',package,cwd=prior510,timeout=65)
wait_relaunch(prior510)
assert digest(prior510/app)==digest(build/app) and all(digest(p)==h for p,h in prior_files.items())
print('PASS exact native 5.1 -> 5.3, preserved',len(prior_files),'old files')
# Verify direct 5.2 -> 5.3 using old updater and actual Settings UI.
with zipfile.ZipFile(work/portable) as z:z.extractall(work/'Direct520')
prior520=next((work/'Direct520').rglob(app)).parent
test('FreshUpdaterRunner',work,old520,prior520)
launch(prior520,'5.2')
for name in ['cache','clone','runtime','queue']:
    marker=prior520/name/'dub53-keep.txt';marker.parent.mkdir(exist_ok=True);marker.write_text('preserve existing data')
prior_files={p:digest(p) for p in prior520.rglob('*') if p.is_file() and p.relative_to(prior520).as_posix() not in payload}
ui_driver(prior520)
run(prior520/'UpgradeUI.exe',package,cwd=prior520,timeout=65)
wait_relaunch(prior520)
assert digest(prior520/app)==digest(build/app) and all(digest(p)==h for p,h in prior_files.items())
print('PASS exact native 5.2 -> 5.3, preserved',len(prior_files),'old files')
print('PACKAGE',digest(package),package.stat().st_size)




