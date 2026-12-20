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
cmd=(src/'BUILD_APP_510.cmd').read_text()
refs=re.findall(r'/reference:\S+',cmd)
files=re.findall(r'\b\w+\.cs\b',cmd)
assert len(set(files))==len(files)==71

run('cmd','/c','BUILD_APP_510.cmd',cwd=src)
build=base/'build'
portable='BEO_Voice_Studio_4.1.2_Fresh_Kokoro_Portable.zip'
run('curl.exe','-fLsS','--retry','3','-o',portable,
    'https://github.com/caoducanh2741991-dot/beo/releases/download/v4.1.2/'+portable,timeout=420)
assert digest(work/portable)=='e6313d5f3897aa16ae3596497d50cf7c2443ed0acca4e3efa65c4c40607f965d'
baseline=base/'baseline/BEO_Voice_Studio_Lite_5.0_Update.zip'
assert digest(baseline)=='7a7ec554647e16dde472e4526e0810b5551ed304458e01cfcb205611d1dab6b3'
for name in ('Previous','Candidate'):
    with zipfile.ZipFile(work/portable) as z:z.extractall(work/name)
    folder=next((work/name).rglob(app)).parent
    with zipfile.ZipFile(baseline) as z:
        for f in ET.fromstring(z.read('manifest.xml')):
            n=f.get('path');p=folder/n
            p.parent.mkdir(parents=True,exist_ok=True)
            p.write_bytes(z.read('payload/'+n))
            assert digest(p)==f.get('sha256')
    if name=='Previous':previous=folder
    else:root=folder;shutil.copyfile(build/app,root/app)
run(next(root.rglob('ffmpeg.exe')),'-hide_banner','-filters')
compile_test('First',previous,'/reference:'+str(previous/app),qa/'First.cs')
test('First',previous,'logansrt',20,qa/'Kokoro_Test_US_2min.srt')
raw_logan,=list((previous/'runs').glob('*/out*.wav'))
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

print('PASS pinned Windows FFmpeg linear, speech, quiet and silence regression')
