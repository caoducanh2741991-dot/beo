"""Real automatic multilingual integration. No human replacement of Whisper SRT.
FLEURS test split CC BY 4.0; source audio is slowed only in test fixtures to
model a calm narrator with enough time for the translated phrase.
"""
import difflib, hashlib, json, os, re, subprocess as sp, sys, time, unicodedata, urllib.parse, urllib.request, wave
from pathlib import Path
home,root,src,evidence=map(Path,sys.argv[1:5])
sys.path.insert(0,str(src))
import dubbing_worker as dub
import numpy as np
import av
from faster_whisper.audio import decode_audio
from faster_whisper import WhisperModel
evidence=evidence/"auto";evidence.mkdir()
def normalized(s):
    return "".join(c for c in unicodedata.normalize("NFKC",s).lower() if c.isalnum())
def similarity(a,b):
    return difflib.SequenceMatcher(None,normalized(a),normalized(b),autojunk=False).ratio()
def parse(s):
    result=[]
    def sec(h):
        a,b,c=h.replace(",",".").split(":");return int(a)*3600+int(b)*60+float(c)
    for block in s.strip().split("\n\n"):
        ls=block.splitlines();a,b=ls[1].split(" --> ")
        result.append((sec(a),sec(b)," ".join(ls[2:])))
    return result
def run(*args,expected=True):
    p=sp.run([str(a) for a in args],timeout=1400)
    assert (p.returncode==0)==expected, (p.returncode,args)
def frames(p):
    with av.open(str(p)) as f:
        # Hash elementary video packet data, independent of rewritten metadata.
        return hashlib.sha256(b"".join(bytes(packet) for packet in f.demux(video=0) if packet.size)).hexdigest()
def wav(path,signal,rate=44100):
    with wave.open(str(path),"wb") as w:
        w.setparams((1,2,rate,0,"NONE","not compressed"));w.writeframes(np.clip(signal*32767,-32768,32767).astype("<i2").tobytes())
fixtures=Path(os.environ["RUNNER_TEMP"])/"fleurs53"
results=[]
quality_errors=[]
for lang,config,dur,size in [("zh","cmn_hans_cn",60,"324x576"),("ja","ja_jp",180,"324x576"),("en","en_us",300,"324x576")]:
    d=evidence/lang;d.mkdir();project=d/"project";project.mkdir()
    r=json.loads((fixtures/(config+".json")).read_text(encoding="utf8"))
    original=r["transcription"];reference=r["reference"];asset=r["src"]
    sample=d/"sample.audio";sample.write_bytes((fixtures/(config+".audio")).read_bytes())
    fixture=dict(dataset="google/fleurs",license="CC BY 4.0",config=config,id=r["id"],source_url=asset,sha256=dub.sha(sample),native_reference=original,english_reference=reference,fixture_atempo=.70,video_seconds=dur)
    (d/"reference.json").write_text(json.dumps(fixture,ensure_ascii=False,indent=2),encoding="utf-8")
    slow=d/"slow.wav";dub.ffmpeg("-i",sample,"-af","atempo=0.70","-ac","1","-ar","44100","-c:a","pcm_s16le",slow)
    audio=decode_audio(str(slow),sampling_rate=44100)
    # Real natural utterance repeated separated by several seconds of silence,
    # including the long central rest of each video. No hand-edited cue timing.
    starts=[2,dur-int(np.ceil(len(audio)/44100))-3]
    assert starts[1]>starts[0]+len(audio)/44100+8
    signal=np.zeros(dur*44100,dtype=np.float32)
    for at in starts:signal[at*44100:at*44100+len(audio)]=audio*.8
    mixed=d/"source.wav";wav(mixed,signal)
    video=d/"input.mp4";dub.ffmpeg("-f","lavfi","-i",f"color=c=0x18304a:s={size}:r=25:d={dur}","-i",mixed,"-c:v","libx264","-pix_fmt","yuv420p","-c:a","aac","-t",dur,video)
    source_hash=dub.sha(video)
    if lang=="ja":assert .0001<np.max(np.abs(signal))<.02, "quiet Japanese regression fixture changed"
    # Explicit trackless background mode for this speech-only fixture.
    cmd=[sys.executable,src/"dubbing_worker.py","prepare","--home",home,"--work",project,"--input",video,"--language",lang,"--background","mute","--device","cpu"]
    start=time.monotonic();run(*cmd);prep=time.monotonic()-start
    native=(project/"source.srt").read_text(encoding="utf-8");translated=(project/"translated.srt").read_text(encoding="utf-8")
    nr=parse(native);tr=parse(translated);assert nr and len(nr)==len(tr)
    assert [(a,b) for a,b,t in nr]==[(a,b) for a,b,t in tr]
    assert all(any(a>=s-1.2 and b<=s+len(audio)/44100+1.5 for s in starts) for a,b,t in nr), "hallucination during silence"
    # Check transcription against native public truth and translation against
    # its English parallel sentence; scores are diagnostic, not equivalence %.
    def best(rows,truth):
        return min(similarity(" ".join(t for a,b,t in rows if a>=s-1.2 and b<=s+len(audio)/44100+1.5),truth) for s in starts)
    native_sim=best(nr,original);trans_sim=best(tr,reference)
    print("AUTO_TRANSLATION",lang,original,reference,native,translated,native_sim,trans_sim,flush=True)
    if not (native_sim>=.60 and trans_sim>=.40):
        quality_errors.append((lang,native_sim,trans_sim))
    stamp=(project/"prepared.json").stat().st_mtime_ns;run(*cmd);assert stamp==(project/"prepared.json").stat().st_mtime_ns
    voice=d/"english.wav";out=d/"English.mp4"
    raw_hash=dub.sha(project/"translated.srt")
    start=time.monotonic();run(root/"DubReal53.exe","render",root,project,voice);render=time.monotonic()-start
    assert dub.sha(project/"translated.srt")==raw_hash
    run(sys.executable,src/"dubbing_worker.py","mux","--home",home,"--work",project,"--input",video,"--voice",voice,"--output",out)
    assert dub.sha(video)==source_hash and dub.duration_info(out)==dub.duration_info(video) and frames(out)==frames(video)
    w=decode_audio(str(voice),sampling_rate=24000)
    assert len(w)==dur*24000
    # A silent region far from both spoken blocks must remain digitally silent.
    mid=dur//2;assert np.max(np.abs(w[(mid-2)*24000:(mid+2)*24000]))<1e-5
    model=WhisperModel(str(home/"models/large-v3"),device="cpu",compute_type="int8",local_files_only=True)
    # Decode the actual muxed MP4 as well as WAV, one speech window at a
    # time. VAD concatenation can deduplicate repeated phrases across rests.
    def audit(path):
        samples=decode_audio(str(path),sampling_rate=16000)
        words=[]
        for a,b,t in tr:
            segs,_=model.transcribe(samples[round(a*16000):round(b*16000)],language="en",vad_filter=False,condition_on_previous_text=False)
            heard=" ".join(x.text for x in segs)
            print("CUE_ASR",path.name,a,heard,flush=True)
            if similarity(heard,t)<.70:quality_errors.append((lang,path.name,a,heard,t))
            words.append(heard)
        return " ".join(words)
    recognized=audit(voice)
    mixed_asr=audit(out)
    if similarity(mixed_asr," ".join(t for a,b,t in tr))<.70:quality_errors.append((lang,"mux",mixed_asr))
    del model
    output_sim=similarity(recognized," ".join(t for a,b,t in tr))
    print("AUTO_OUTPUT",lang,recognized,output_sim,"prepare",prep,"render",render,flush=True)
    if not output_sim>=.70:quality_errors.append((lang,"output",output_sim))
    results.append(dict(language=lang,video_seconds=dur,native_similarity=native_sim,translation_similarity=trans_sim,output_similarity=output_sim,prepare_seconds=prep,render_seconds=render,raw_translation=translated,output_asr=recognized))
    # Fresh preparation should actually regenerate a manifest, not hit cache.
    if lang=="zh":
        # Verify cue-level reuse separately from prepared cache, then fresh render.
        cached=d/"cached.wav";run(root/"DubReal53.exe","render",root,project,cached,"cache")
        assert "NEW" in (d/"voice-timing.txt").read_text(encoding="utf-8")
        repeat=d/"repeat.wav";run(root/"DubReal53.exe","render",root,project,repeat,"cache")
        assert "CACHE" in (d/"voice-timing.txt").read_text(encoding="utf-8") and "NEW" not in (d/"voice-timing.txt").read_text(encoding="utf-8")
        # Independent generation is stochastic. Verify bit equality against
        # the exact PCM that populated the cache and transcribe both outputs.
        assert dub.sha(cached)==dub.sha(repeat)
        model=WhisperModel(str(home/"models/large-v3"),device="cpu",compute_type="int8",local_files_only=True)
        cached_text=audit(cached);del model
        assert similarity(cached_text," ".join(t for a,b,t in tr))>=.70
        assert similarity(cached_text,recognized)>=.80
        decoded=decode_audio(str(cached),sampling_rate=24000)
        assert len(decoded)==len(w)
        last=0
        for a,b,t in tr:
            left,right=round(a*24000),round(b*24000)
            for pcm in (w,decoded):
                assert not np.any(pcm[last:left])
                assert np.any(np.abs(pcm[left:right])>.003)
            last=right
        assert not np.any(w[last:]) and not np.any(decoded[last:])
        # Force another fresh render with cache present: no reads or writes.
        cache=project/"cue-cache"
        def snapshot():return {p.name:(dub.sha(p),p.stat().st_mtime_ns) for p in cache.glob("*.wav")}
        prior=snapshot();assert prior
        run(root/"DubReal53.exe","render",root,project,d/"fresh-again.wav")
        assert prior==snapshot() and "CACHE" not in (d/"voice-timing.txt").read_text(encoding="utf-8")
        run(*cmd,"--fresh");assert (project/"prepared.json").stat().st_mtime_ns!=stamp
# All-silence input should fail visibly, not create a prepared cache or output.
d=evidence/"silence";d.mkdir()
video=d/"input.mp4";dub.ffmpeg("-f","lavfi","-i","color=s=324x576:r=25:d=4","-f","lavfi","-i","anullsrc=r=44100:cl=mono","-t","4","-c:v","libx264","-c:a","aac",video)
run(sys.executable,src/"dubbing_worker.py","prepare","--home",home,"--work",d/"project","--input",video,"--language","en","--background","mute","--device","cpu",expected=False)
assert not (d/"project/prepared.json").is_file()
(evidence/"results.json").write_text(json.dumps(results,ensure_ascii=False,indent=2),encoding="utf-8")
assert not quality_errors,quality_errors
print("PASS raw Whisper translation -> Kokoro -> exact video, zh/ja/en, silence, cache, source")
