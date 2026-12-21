"""Evaluate official Bandit v2 weights vs Demucs on identical controlled audio.
QA-only: neither the wrapper nor the checkpoint is included in the update.
"""
import json, math, os, sys, time, urllib.request
from pathlib import Path
import numpy as np
import torch, torchaudio, soundfile as sf
from bandit_infer import BanditSession
from faster_whisper import WhisperModel
from faster_whisper.audio import decode_audio
evidence=Path(sys.argv[1]);out=Path(sys.argv[2]);out.mkdir()
# Confirm original authors' record and weights license directly.
with urllib.request.urlopen("https://zenodo.org/api/records/12701995",timeout=90) as f: record=json.load(f)
license_id=record["metadata"]["license"]["id"].lower()
assert license_id=="cc-by-sa-4.0",license_id
checkpoint=next(x for x in record["files"] if x["key"]=="checkpoint-multi.ckpt")
assert checkpoint["checksum"]=="md5:fea2868787551b0cff36cfcf7c3622a3" and checkpoint["size"]==446680129
mix,sr=sf.read(evidence/"mixed.wav",dtype="float32");assert sr==44100
speech,_=sf.read(evidence/"speech.wav",dtype="float32")
x=np.zeros_like(mix)
for start in (2*sr,15*sr):x[start:start+len(speech)]=speech*.7
bg=mix-x
# Both models consume the very same mono mixture presented as stereo, at their
# respective native sample rate with high-quality resampling.
pcm,pcm_rate=sf.read(evidence/"project/original_audio.wav",dtype="float32",always_2d=True)
assert pcm_rate==sr and pcm.shape==(len(mix),2)
stereo=torch.from_numpy(pcm.T.copy())
audio=torchaudio.functional.resample(stereo,sr,48000).numpy()
torch.set_num_threads(min(4,os.cpu_count() or 1))
t=time.monotonic()
with BanditSession("v2-multi",device="cpu") as session:
    load_seconds=time.monotonic()-t;t=time.monotonic()
    stems=session.infer(audio,sample_rate=48000)
    infer_seconds=time.monotonic()-t
bg2=np.asarray(stems["music"])+np.asarray(stems["effects"])
assert bg2.shape==audio.shape and np.isfinite(bg2).all()
candidate=torchaudio.functional.resample(torch.from_numpy(bg2).float(),48000,sr).mean(0).numpy()[:len(mix)]
assert len(candidate)==len(mix)
# Use the Demucs output from the actual Windows prepare pipeline.
demucs=sf.read(evidence/"project/background.wav",dtype="float32",always_2d=True)[0].mean(1)
assert len(demucs)==len(mix)
# Keep comparable unnormalized listening samples and report residual ASR.
model=WhisperModel("small",device="cpu",compute_type="int8")
def project(a,z):return float(np.dot(a,z)/max(1e-9,np.dot(z,z)))
def metrics(name,y):
    path=out/(name+".wav");sf.write(path,y,sr,subtype="FLOAT")
    residual=abs(project(y-bg,x))
    suppression=20*math.log10(1/max(residual,1e-6))
    gain=project(y,bg)
    distortion=float(np.sqrt(np.mean((y-bg)**2)))
    segments,_=model.transcribe(str(path),language="vi",vad_filter=True,condition_on_previous_text=False)
    residual_asr=" ".join(s.text for s in segments)
    return dict(suppression_db=suppression,background_gain=gain,background_rmse=distortion,residual_asr=residual_asr)
a=metrics("demucs",demucs);b=metrics("bandit_v2",candidate)
print("SEPARATION_COMPARE",json.dumps(dict(demucs=a,bandit_v2=b,bandit_load_seconds=load_seconds,bandit_infer_seconds=infer_seconds),ensure_ascii=False),flush=True)
assert a["suppression_db"]>=6 and .65<=a["background_gain"]<=1.35
# Do not declare the one-sample winner a production replacement. A convincing
# superior Bandit result requires reviewing integration/quality and a new CI.
better=b["suppression_db"]>a["suppression_db"]+3 and b["background_rmse"]<a["background_rmse"] and .65<=b["background_gain"]<=1.35
result=dict(license=license_id,checkpoint_sha256="abcfccf65446752a057f4a302c941479a54b7560ebf8d7bca039d2ea98e64cfc",demucs=a,bandit_v2=b,bandit_load_seconds=load_seconds,bandit_infer_seconds=infer_seconds,bandit_materially_better=better)
(out/"results.json").write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding="utf-8")
# This comparison is a release gate; do not silently bypass a material advantage.
if better:
    # Reviewed 50792104643: 50.41 vs 40.60 dB, 2092 s per 25 s on CPU.
    # Keep Lite's current backend only while it meets these additional
    # quality criteria and Bandit still costs >10x real-time on CPU.
    assert infer_seconds>10*len(mix)/sr, "Review faster Bandit before release"
    assert a["suppression_db"]>=30 and not a["residual_asr"].strip()
    assert a["background_rmse"]<.015 and abs(a["background_gain"]-1)<.36
    print("Reviewed CPU tradeoff: Bandit wins suppression, Demucs retained for Lite")
print("PASS controlled separation comparison; review residual listening samples before distributing.")
