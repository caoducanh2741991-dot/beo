"""Real Windows CPU integration test of isolated installer, separation, translation,
Kokoro and mux. A failed metric blocks release, not a simulated pass."""
import hashlib, json, math, os, shutil, subprocess as sp, sys, tempfile, urllib.request, zipfile
from pathlib import Path
import re
assert sys.platform=="win32" and os.environ.get("GITHUB_ACTIONS")=="true"
os.environ["PYTHONUTF8"]="1"
base=Path.cwd();src=base/"source";qa=base/"qa416"
work=Path(tempfile.mkdtemp(prefix="BEO dub 53 "))
home=work/"runtime isolated";home.mkdir()
def run(*args,cwd=work,timeout=900):
    print("RUN",Path(args[0]).name,flush=True);sp.run(list(map(str,args)),cwd=cwd,check=True,timeout=timeout)
csc=Path(os.environ["WINDIR"])/"Microsoft.NET/Framework64/v4.0.30319/csc.exe"
refs=re.findall(r"/reference:\S+",(src/"BUILD_APP_530.cmd").read_text())
run("cmd","/c","BUILD_APP_530.cmd",cwd=src)
portable=work/"portable.zip"
run("curl.exe","-fLsS","--retry","3","-o",portable,
    "https://github.com/caoducanh2741991-dot/beo/releases/download/v4.1.2/BEO_Voice_Studio_4.1.2_Fresh_Kokoro_Portable.zip")
assert hashlib.file_digest(portable.open("rb"),"sha256").hexdigest()=="e6313d5f3897aa16ae3596497d50cf7c2443ed0acca4e3efa65c4c40607f965d"
with zipfile.ZipFile(portable) as z:z.extractall(work/"portable")
root=next((work/"portable").rglob("V15VoiceStudio.exe")).parent
# Reuse exact 5.2 installed data and native CPU model/runtime.
old=base/"baseline520/BEO_Voice_Studio_Lite_5.2_Update.zip"
assert hashlib.file_digest(old.open("rb"),"sha256").hexdigest()=="fe8a13b22c793f246f12b46c2ddd8f59448a964d4e6bd405d58de8a9b1a588a9"
with zipfile.ZipFile(old) as z:
    for n in z.namelist():
        if n.startswith("payload/"):
            dest=root/n[8:];dest.parent.mkdir(exist_ok=True,parents=True);dest.write_bytes(z.read(n))
shutil.copyfile(base/"build/V15VoiceStudio.exe",root/"V15VoiceStudio.exe")
runner=root/"DubReal53.exe"
run(csc,"/nologo","/codepage:65001","/platform:x64","/out:"+str(runner),*refs,"/reference:"+str(root/"V15VoiceStudio.exe"),qa/"DubReal53.cs",cwd=src)
run(runner,"bootstrap",home)
py=home/"runtime/python.exe"
run(py,src/"dub/setup_dub.py","--home",home,"--device","cpu",timeout=3600)
assert (home/"ready.json").is_file()
evidence=base/"dub-evidence";evidence.mkdir(exist_ok=True)
shutil.copyfile(home/"ready.json",evidence/"ready.json")
# Execute the real model integration script in the installed, isolated runtime.
run(py,"-X","utf8",qa/"dub_e2e53.py",home,root,src/"dub",evidence,timeout=2500)

run(py,"-X","utf8",qa/"dub_auto53.py",home,root,src/"dub",evidence,timeout=3300)
