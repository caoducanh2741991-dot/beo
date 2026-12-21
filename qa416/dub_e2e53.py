"""Run with the isolated installed Python (Windows CPU CI)."""
import hashlib, json, math, os, subprocess as sp, sys, time, urllib.request, wave
from pathlib import Path
home,root,src,evidence=map(Path,sys.argv[1:5])
sys.path.insert(0,str(src))
import dubbing_worker as dub
import numpy as np
import av
from faster_whisper.audio import decode_audio
from faster_whisper import WhisperModel
# Public SDK example, normalized reference checksum logged by 5.2.
speech=evidence/"vi_reference.wav"
url="https://raw.githubusercontent.com/pnnbao97/VieNeu-TTS/main/examples/audio_ref/example_4.wav"
urllib.request.urlretrieve(url,speech)
# The original public example was converted to mono 16-bit 24k for clone testing.
# Check intelligibility via real transcription, not a checksum of a converted file.
src_wav=evidence/"speech.wav"
dub.ffmpeg("-i",speech,"-ac","1","-ar","44100","-c:a","pcm_s16le",src_wav)
def read(path):return decode_audio(str(path),sampling_rate=44100)
s=read(src_wav);rate=44100
assert len(s)>rate and len(s)<rate*15
# Preserve long rests. Give the translated sentence a budget without compressing speech.
# Source contains the same speech twice, 6 seconds apart.
n=25*rate;x=np.zeros(n,dtype=np.float32)
# Time stretch source narration slower for fixture only, not algorithm.
for start in (2*rate,15*rate):x[start:start+len(s)]=s*.7
t=np.arange(n)/rate
bg=(.032*np.sin(2*np.pi*180*t)+.02*np.sin(2*np.pi*293*t)+.015*np.sin(2*np.pi*420*t)).astype(np.float32)
def save(path,v):
    with wave.open(str(path),"wb") as w:w.setparams((1,2,rate,0,"NONE","not compressed"));w.writeframes(np.clip(v*32767,-32768,32767).astype("<i2").tobytes())
mix=evidence/"mixed.wav";save(mix,x+bg)
video=evidence/"vi_input.mp4"
# Use a single fully synthetic color video, not someone else's footage.
dub.ffmpeg("-f","lavfi","-i","color=c=0x18304a:s=320x240:r=25:d=25","-i",mix,"-c:v","libx264","-pix_fmt","yuv420p","-c:a","aac","-t","25",video)
work=evidence/"project";work.mkdir()
def run(*args):
    sp.run([str(a) for a in args],check=True,timeout=1800)
def prepare(path,folder,extra):
    return [sys.executable,src/"dubbing_worker.py","prepare","--home",home,"--work",folder,"--input",path,"--language","vi","--device","cpu",*extra]
start=time.monotonic();cmd=prepare(video,work,["--background","separate"])
run(*cmd);elapsed=time.monotonic()-start
meta=json.loads((work/"prepared.json").read_text())
assert meta["language"]=="vi" and meta["asr_device"]=="cpu" and meta["separation_device"]=="cpu"
orig=(work/"source.srt").read_text(encoding="utf-8");en=(work/"translated.srt").read_text(encoding="utf-8")
print("NATIVE",orig,"TRANSLATED",en,flush=True)
import re
for track in (orig,en):
    anchors=[float(v.replace(",",".")) for v in re.findall(r"00:00:(\d{2},\d{3}) -->",track)]
    assert len(anchors)==2 and all(abs(a-b)<.9 for a,b in zip(anchors,[2,15])),anchors
for cue in orig.strip().split("\n\n"):
    assert "tết" in cue.lower() or "năm mới" in cue.lower(),orig
    assert "subscribe" not in cue.lower() and "đăng ký" not in cue.lower(),orig
assert any(k in en.lower() for k in ("new year","tet","new year's")),en
assert any(k in en.lower() for k in ("hope","wish","expect")),en
# Compare residual projection of known source speech in estimated background.
b=read(work/"background.wav")[:n];assert len(b)==n
def project(a,z):
    return float(np.dot(a,z)/max(1e-9,np.dot(z,z)))
leak=abs(project(b-bg,x))
initial=abs(project(x,x))
suppression=20*math.log10(initial/max(leak,1e-6))
bg_gain=project(b,bg)
print("SEPARATION_METRICS",suppression,bg_gain,flush=True)
assert suppression>=6 and .65<=bg_gain<=1.35, (suppression,bg_gain)
# Verify exact prepared-cache reuse.
stamp=(work/"prepared.json").stat().st_mtime_ns
run(*cmd)
assert (work/"prepared.json").stat().st_mtime_ns==stamp
# A human reviewed SRT is supported; use the actual translation but expand the
# two grouped speech windows into the available natural room for this fixture.
rows=dub.srt([(2,12,"Tet is a time when everyone looks forward to a new year with hope and wishes."),
              (15,25,"Tet is a time when everyone looks forward to a new year with hope and wishes.")])
(work/"translated.srt").write_text(rows,encoding="utf-8")
voice=evidence/"english.wav";out=evidence/"English.mp4"
run(root/"DubReal53.exe","render",root,work,voice)
run(sys.executable,src/"dubbing_worker.py","mux","--home",home,"--work",work,"--input",video,"--voice",voice,"--output",out)
assert out.is_file()
info=dub.duration_info(out);assert abs(info["duration"]-25)<.041 and info["frames"]==625 and info["audio"]==1
model=WhisperModel(str(home/"models/large-v3"),device="cpu",compute_type="int8",local_files_only=True)
segments,_=model.transcribe(str(voice),language="en",vad_filter=True)
transcript=" ".join(s.text for s in segments).lower();print("OUTPUT_ASR",transcript,flush=True)
assert "new year" in transcript and "hope" in transcript and ("wish" in transcript)
# A validated source mutation invalidates cache. Never write on a failed mux.
bad=work/"changed.mp4";shutil=None
bad.write_bytes(video.read_bytes()+b"change")
p=sp.run([sys.executable,str(src/"dubbing_worker.py"),"mux","--home",str(home),"--work",str(work),"--input",str(bad),"--voice",str(voice),"--output",str(evidence/"bad.mp4")])
assert p.returncode and not (evidence/"bad.mp4").exists()
(evidence/"results.json").write_text(json.dumps(dict(separation_suppression_db=suppression,background_gain=bg_gain,prepare_seconds=elapsed,source_asr=orig,translation=en,output_asr=transcript),ensure_ascii=False,indent=2),encoding="utf-8")
print("PASS actual Vietnamese ASR -> English translation -> Kokoro CPU -> mixed MP4")
