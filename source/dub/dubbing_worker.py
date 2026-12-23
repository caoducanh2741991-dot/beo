"""BEO 5.3 isolated, offline video dub worker. No network in prepare/mux."""
import argparse, base64, hashlib, json, math, os, re, shutil, subprocess, sys, time
from pathlib import Path

VERSION = "dub532-1"
sys.path.insert(0,str(Path(__file__).resolve().parent))
os.environ.setdefault("HF_HUB_OFFLINE", "1")
os.environ.setdefault("TRANSFORMERS_OFFLINE", "1")
os.environ.setdefault("HF_HUB_DISABLE_TELEMETRY", "1")

def progress(percent, message):
    print("V15_ASR\t%d\t%s" % (percent, base64.b64encode(str(message).encode()).decode()), flush=True)

def sha(path):
    with open(path, "rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()

def write(path, data):
    path = Path(path)
    temp = path.with_name(path.name + ".pending")
    temp.write_text(data, encoding="utf-8")
    os.replace(temp, path)

def ffmpeg(*args):
    import imageio_ffmpeg
    exe = imageio_ffmpeg.get_ffmpeg_exe()
    env = dict(os.environ)
    cmd = [exe, "-nostdin", "-hide_banner", "-loglevel", "error", "-y", *map(str,args)]
    p = subprocess.run(cmd, capture_output=True, encoding="utf-8", errors="replace", env=env)
    if p.returncode:
        raise RuntimeError("FFmpeg: " + p.stderr[-2500:])

def duration_info(path):
    import av
    with av.open(str(path)) as f:
        if not f.streams.video or not f.streams.audio:
            raise ValueError("Video phải có hình và âm thanh.")
        v = f.streams.video[0]
        if v.duration is None or not v.time_base:
            raise ValueError("Không xác định được thời lượng hình chính xác. Hãy chuyển nguồn sang MP4.")
        duration = float(v.duration*v.time_base)
        fps = float(v.average_rate or 25)
        origin = float((v.start_time or 0)*v.time_base)
        if not math.isfinite(duration) or not .2 <= duration <= 1800:
            raise ValueError("Bản đầu hỗ trợ video 0,2 giây – 30 phút.")
        if abs(origin - (f.start_time or 0)/1e6) > .05:
            raise ValueError("Mốc bắt đầu hình/âm lệch; cần chuẩn hóa video trước.")
        return dict(duration=duration, fps=fps, width=v.width,height=v.height,codec=v.codec_context.name, audio=len(f.streams.audio),frames=v.frames)

def extract(input_path, target, track, duration):
    ffmpeg("-i",input_path,"-map",f"0:a:{track}","-vn","-af",
           f"aresample=44100:async=1:first_pts=0,apad,atrim=duration={duration:.9f}",
           "-ar","44100","-ac","2","-c:a","pcm_s16le",target)

def device_choice(choice):
    import torch
    if choice=="cpu": return "cpu"
    if torch.cuda.is_available(): return "cuda"
    if choice=="gpu": raise RuntimeError("Không tìm thấy CUDA. Chọn Auto hoặc CPU.")
    return "cpu"

def separate(audio, work, home, method, device, allow_fallback):
    # Local pinned Demucs checkpoint only. Do not invoke download code at render time.
    if method=="mute":
        shutil.copyfile(audio,work/"speech.wav")
        ffmpeg("-i",audio,"-af","volume=0","-c:a","pcm_s16le",work/"background.wav")
        return "none", "mute"
    import torch
    import torchaudio
    from demucs.pretrained import get_model
    from demucs.apply import apply_model
    model_repo=home/"models"/"demucs"
    if not (model_repo/"955717e8-8726e21a.th").is_file():
        raise RuntimeError("Thiếu checkpoint tách giọng. Cài bộ lồng tiếng trước.")
    checkpoint=model_repo/"955717e8-8726e21a.th"
    manifest=json.loads((home/"ready.json").read_text(encoding="utf-8"))
    if sha(checkpoint)!=manifest["files"]["models/demucs/955717e8-8726e21a.th"] or not sha(checkpoint).startswith("8726e21a"):
        raise RuntimeError("Checkpoint tách giọng không đúng; cài lại.")
    model=get_model("955717e8",repo=model_repo)
    model.eval()
    wav,sr=torchaudio.load(str(audio),backend="soundfile")
    if sr!=44100 or wav.shape[0]!=2: raise ValueError("PCM đầu vào không đúng.")
    # Model inference on bounded overlapping chunks; no simultaneous ASR/TTS.
    def infer(dev,segment):
        out=apply_model(model,wav[None],device=dev,shifts=0,split=True,overlap=.25,segment=segment,progress=False)[0].cpu()
        vocal=model.sources.index("vocals")
        speech=out[vocal]
        bg=wav-speech  # mixture-consistent, preserve original sound outside estimated dialogue
        for v,p in [(speech,"speech.wav"),(bg,"background.wav")]:
            if not torch.isfinite(v).all() or v.shape!=wav.shape:raise ValueError("Stem không hợp lệ.")
            # Float WAV avoids independently clipping separated stems.
            torchaudio.save(str(work/p),v,sr,encoding="PCM_F",bits_per_sample=32,backend="soundfile")
    try: infer(device,5.0)
    except Exception:
        if not allow_fallback or device=="cpu":raise
        progress(15,"CUDA tách thoại thất bại; thử CPU.")
        model.cpu(); torch.cuda.empty_cache();device="cpu";infer(device,5.0)
    del model,wav
    if torch.cuda.is_available():torch.cuda.empty_cache()
    return device,"htdemucs"

def refine_japanese(native, english):
    """Use written disambiguation and retain partial negation in simple clauses."""
    jp = re.sub(r"\s+", "", native)
    # Whisper translates sound directly and can confuse homophones even
    # when its native transcript has already resolved the reading.
    for spelling, exclude, wrong, term in (
        ("群島", "軍", r"military islands?", "archipelago"),
        ("海峡", "海況", r"sea conditions", "strait"),
    ):
        if spelling in jp and exclude not in jp and term not in english.lower():
            english = re.sub(r"\b"+wrong+r"\b", term, english, count=1, flags=re.I)
    if not re.search(r"[.!?。！？].+\w", english) and "必ずしも" in jp and re.search(r"必要[はが]?(?:ありません|ない)", jp):
        english = re.sub(r"^There is no need for ", "You don't necessarily need ", english, flags=re.I)
        english = re.sub(r"\b(don't|doesn't|do not|does not) need\b", r"\1 necessarily need", english, flags=re.I)
    return english

def zh_groups(rows):
    # Share translation context across rapid adjacent fragments only.
    groups=[]
    for a,b,t in rows:
        if groups:
            x,y,prev=groups[-1]
            if a-y<=.12 and b-x<=6.5 and (y-x<3 or b-a<1.5) and len(prev)+len(t)<95:
                groups[-1]=(x,b,prev+" "+t)
                continue
        groups.append((a,b,t))
    return groups

def usable_english(src,en):
    if not re.search("[a-zA-Z]",en) or re.search(r"[一-鿿ぁ-ヿ가-힣]",en):return False
    if re.search(r"geographical terms are written|following is a faithful English translation",en,re.I):return False
    if re.search(r"thank(s| you) for watching|end of (this|the) video|subscribe to|comments? section|please like and",en,re.I) and not re.search("感谢|谢谢|观看|视频|订阅|关注|评论|留言|点赞",src):return False
    if re.search(r"\b(.{9,}?)\s+\1\s+\1\b",en,re.I):return False
    return True

def english_terms(text,en):
    # Resolve unambiguous written place names only when the matching
    # literal translation occurs, never append terms to a sentence.
    locations=(
        ("剑桥",r"(?:the )?(?:sword )?bridge","Cambridge"),
        ("牛津",r"(?:the )?ox ford","Oxford"),
        ("纽约",r"new york","New York"),
        ("洛杉矶",r"los angeles","Los Angeles"),
        ("旧金山",r"(?:the )?old gold mountain","San Francisco"),
        ("新泽西",r"new jersey","New Jersey"),
        ("华盛顿",r"washington","Washington"),
        ("波士顿",r"boston","Boston"),
        ("芝加哥",r"chicago","Chicago"),
        ("西雅图",r"seattle","Seattle"),
    )
    for zh,literal,name in locations:
        if zh not in text:continue
        if zh=="剑桥" and ("桥" in text.replace(zh,"") or "cambridge" in en.lower()):continue
        en=re.sub(r"\b"+literal+r"\b",name,en,count=1,flags=re.I)
    return en

def translate_zh(m,clip,text,seconds):
    budget=max(3,round(seconds*3.1))
    candidates=[]
    # Short fragments tend to echo prompts. For longer utterances use
    # target context once, then retry unprompted on leakage or overflow.
    prompt="The following is a faithful English translation. Names, places and geographical terms are written in standard English." if seconds>=4 and len(text)>=10 else None
    attempts=[(5,1.0,None),(3,.65,None),(1,.45,None)]
    if prompt:attempts.insert(0,(5,1.0,prompt))
    for beam,penalty,hint in attempts:
        segments,_=m.transcribe(clip,language="zh",task="translate",
            initial_prompt=hint,beam_size=beam,length_penalty=penalty,temperature=0.0,
            condition_on_previous_text=False,vad_filter=False)
        en=" ".join(" ".join(x.text.split()) for x in segments).strip()
        if not usable_english(text,en):continue
        if hint and (en.casefold().strip(" .") in hint.casefold() or "standard English" in en):continue
        en=english_terms(text,en)
        words=len(en.split())
        if not candidates and words<=budget:return en
        if candidates:
            base=candidates[0]
            # Keep key facts, polarity and content words across shorter alternatives.
            facts=lambda v:re.findall(r"\d+(?:[.,]\d+)*|\b(?:never|no|not|without|one|two|three|four|five|six|seven|eight|nine|ten)\b|n't\b",v.lower())
            key=lambda v:set(re.findall(r"[a-z]{4,}",v.lower()))
            if facts(base)!=facts(en) or len(key(en)&key(base))<.65*len(key(base)):continue
        candidates.append(en)
        if words<=budget:break
    return min(candidates,key=lambda v:len(v.split()),default="")

def asr(home, work, lang, device, translate, allow_fallback,editor=False):
    import onnxruntime as ort
    ort.disable_telemetry_events()
    import torch
    import numpy as np
    # On Windows include only the isolated runtime's CUDA DLL folder.
    dll=Path(torch.__file__).parent/"lib"
    dll_handle=os.add_dll_directory(str(dll)) if os.name=="nt" and dll.exists() else None
    if dll.exists():os.environ["PATH"]=str(dll)+os.pathsep+os.environ.get("PATH","")
    from faster_whisper import WhisperModel
    from faster_whisper.audio import decode_audio
    model_dir=home/"models"/"large-v3"
    if not (model_dir/"model.bin").is_file():raise RuntimeError("Chưa cài Whisper large-v3.")
    audio=decode_audio(str(work/"speech.wav"),sampling_rate=16000)
    # Give quiet recordings enough headroom for Silero and Whisper. Work on
    # the private mono recognition buffer only, never the mix or saved stems.
    peak=float(np.max(np.abs(audio),initial=0))
    if not math.isfinite(peak) or peak<.0001:
        raise ValueError("Không phát hiện lời nói rõ ràng.")
    if peak<.125:
        audio*=min(100.,.5/peak)
    def run(dev):
        m=WhisperModel(str(model_dir),device=dev,compute_type="int8_float16" if dev=="cuda" else "int8",local_files_only=True)
        # Keep time in the original PCM coordinate system. Concatenating VAD
        # chunks before ASR can place the next line in the preceding silence.
        from faster_whisper.vad import get_speech_timestamps, VadOptions
        windows=get_speech_timestamps(audio,VadOptions(min_silence_duration_ms=1000,speech_pad_ms=480))
        source=[]
        detected=None if lang=="auto" else lang
        for window in windows:
            first,last=window["start"],window["end"]
            # Keep generous speech context for the recognizer, even when the
            # VAD boundary is late. Limit timestamps to the speech window.
            context=max(0,first-4800)
            segs,info=m.transcribe(audio[context:last+4800],task="transcribe",language=detected,
                beam_size=5,vad_filter=False,condition_on_previous_text=False,word_timestamps=False)
            kept=[]
            for seg in segs:
                start=max(first/16000,context/16000+seg.start)
                end=min(last/16000,context/16000+seg.end)
                text=" ".join(seg.text.strip().split())
                if not text or end-start<.08 or (seg.no_speech_prob>.6 and seg.avg_logprob< -1):continue
                kept.append((start,end,text))
            if not kept:continue
            detected=info.language
            # Translate one complete short utterance, preserving its outer
            # boundaries, so fragments do not lose their sentence context.
            if last-first<=(7 if detected=="zh" else 20)*16000:
                kept=[(kept[0][0],kept[-1][1]," ".join(x[2] for x in kept))]
            for start,end,text in kept:
                start=max(round(start,3),source[-1][1] if source else 0)
                end=round(end,3)
                if end-start<.08:raise ValueError("Mốc lời chồng nhau. Hãy kiểm tra SRT.")
                source.append((start,end,text))
        if not source:raise ValueError("Không phát hiện lời nói rõ ràng.")
        if not translate and detected!="en":raise ValueError("Chỉ thay giọng yêu cầu nguồn tiếng Anh.")
        if translate and detected=="zh":source=zh_groups(source)
        if editor and translate and detected=="zh":
            return source,None,detected
        translated=[]
        if detected=="en":translated=source[:]
        else:
            previous={}
            for i,(start,end,text) in enumerate(source):
                # Keep proper names consistent for repeated identical lines.
                if text in previous:
                    translated.append((start,end,previous[text]))
                    continue
                left=max(0,source[i-1][1] if i else 0,start-.25)
                right=min(end+.25,source[i+1][0] if i+1<len(source) else len(audio)/16000)
                clip=audio[round(left*16000):round(right*16000)]
                if detected=="zh":
                    en=translate_zh(m,clip,text,end-start)
                    if not en:
                        raise ValueError(f"Đoạn {i+1} ({start:.2f}s) không có bản dịch tin cậy. Hãy nhập SRT Anh.")
                    previous[text]=en
                    translated.append((start,end,en))
                    progress(35+int(28*(i+1)/len(source)),f"Dịch Trung → Anh Mỹ {i+1}/{len(source)}")
                    continue
                # Normalize very slow Japanese narration in a separate
                # pitch-preserving inference buffer. Never retime the video.
                if detected=="ja" and len(re.findall(r"[一-鿿ぁ-ヿ]",text))/(end-start)<4:
                    import tempfile
                    with tempfile.TemporaryDirectory(dir=work) as temp:
                        wav=Path(temp)/"asr.wav"
                        ffmpeg("-ss",str(left),"-t",str(right-left),"-i",work/"speech.wav",
                               "-af","atempo=1.35","-ac","1","-ar","16000",wav)
                        clip=decode_audio(str(wav),sampling_rate=16000)
                        gain=float(np.max(np.abs(clip),initial=0))
                        if .0001<=gain<.125:clip*=min(100.,.5/gain)
                # Source-language prompts can cause verbatim copies. Use only
                # target-language context for CJK, retry without it on script leakage.
                prompt="The following is a faithful English translation. Names, places and geographical terms are written in standard English." if detected in ("ja","ko") else None
                for context_prompt in ([prompt,None] if prompt else [None]):
                    result,_=m.transcribe(clip,language=detected,task="translate",beam_size=5,
                                          initial_prompt=context_prompt,vad_filter=False,condition_on_previous_text=False)
                    en=" ".join(" ".join(x.text.strip().split()) for x in result).strip()
                    if not en or en.casefold()==text.casefold() or re.search(r"[一-鿿ぁ-ヿ가-힣]",en):
                        en=""
                        continue
                    break
                if not en:raise ValueError(f"Chưa dịch được đoạn {i+1}. Hãy nhập SRT Anh.")
                if detected=="ja":en=refine_japanese(text,en)
                previous[text]=en
                translated.append((start,end,en))
                progress(35+int(28*(i+1)/len(source)),f"Dịch {i+1}/{len(source)}")
        return source,translated,detected
    try:return (*run(device),device)
    except Exception as e:
        if device!="cuda" or not allow_fallback:raise
        progress(33,"CUDA nhận dạng thất bại; thử CPU.")
        # Release traceback (and any CUDA model held by it) before CPU retry.
        error=str(e)
    import gc
    gc.collect()
    if torch.cuda.is_available():torch.cuda.empty_cache()
    return (*run("cpu"),"cpu")

def stamp(seconds):
    ms=round(seconds*1000)
    return f"{ms//3600000:02}:{ms//60000%60:02}:{ms//1000%60:02},{ms%1000:03}"

def srt(rows):
    return "".join(f"{i+1}\n{stamp(a)} --> {stamp(b)}\n{t}\n\n" for i,(a,b,t) in enumerate(rows))

def prepare(a):
    home,work=Path(a.home),Path(a.work)
    work.mkdir(parents=True,exist_ok=True)
    source=Path(a.input)
    info=duration_info(source)
    if a.track<0 or a.track>=info["audio"]:raise ValueError("Không có track thoại đã chọn.")
    key=dict(version=VERSION,editor=getattr(a,"editor",False),model_manifest=sha(home/"ready.json"),source_hash=sha(source),track=a.track,language=a.language,mode=a.mode,background=a.background,device=a.device,reference=sha(a.reference) if a.reference else "")
    manifest=work/"prepared.json"
    reuse=False
    if manifest.is_file() and not a.fresh:
        old=json.loads(manifest.read_text(encoding="utf-8"))
        if old.get("key")==key and all((work/n).is_file() and sha(work/n)==h for n,h in old.get("files",{}).items()) and {"speech.wav","background.wav","translated.srt"}<=set(old.get("files",{})):
            progress(65,"Dùng lại phân tách và bản dịch đã xác minh.")
            return
        # Reuse only verified separation from the same source and model.
        oldkey=old.get("key",{})
        reuse=(oldkey.get("version") in ("dub53-6","dub531-1","dub531-2",VERSION)
               and all(oldkey.get(k)==key[k] for k in ("model_manifest","source_hash","track","background","device"))
               and all((work/n).is_file() and sha(work/n)==old.get("files",{}).get(n) for n in ("speech.wav","background.wav")))
    # Invalid partial stage must never become a cache hit.
    manifest.unlink(missing_ok=True)
    if reuse:
        progress(28,"Dùng lại giọng gốc và nền đã xác minh.")
        sep,model=old.get("separation_device"),old.get("separation_model")
    else:
        progress(5,"Trích âm thanh video...")
        mix=work/"original_audio.wav"
        extract(source,mix,a.track,info["duration"])
        if a.background=="track":
            # Explicit choice: track N+1 is a separate clean background stereo track.
            if a.track+1>=info["audio"]:raise ValueError("Không có track nền kế tiếp.")
            shutil.copyfile(mix,work/"speech.wav")
            extract(source,work/"background.wav",a.track+1,info["duration"])
            sep,model="none","separate-track"
        else:
            dev=device_choice(a.device) if a.background!="mute" else "cpu"
            progress(12,"Tách giọng gốc khỏi âm nền...")
            sep,model=separate(mix,work,home,a.background,dev,a.device=="auto")
    progress(30,"Nhận diện và dịch lời...")
    if a.reference:
        # Caller validates the imported English SRT before render.
        shutil.copyfile(a.reference,work/"translated.srt")
        (work/"source.srt").unlink(missing_ok=True)
        lang,asd="provided","none"
    else:
        dev=device_choice(a.device)
        original,english,lang,asd=asr(home,work,a.language,dev,a.mode!="replace",a.device=="auto",getattr(a,"editor",False))
        write(work/"source.srt",srt(original))
        if english is None:
            import gc, auto532
            gc.collect()
            progress(35,"Đang dịch Trung → Anh Mỹ bằng Qwen trên máy…")
            english=auto532.translate(home,original,progress)
        write(work/"translated.srt",srt(english))
    if sha(source)!=key["source_hash"]:raise RuntimeError("Video nguồn đã thay đổi.")
    files={n:sha(work/n) for n in ("speech.wav","background.wav","translated.srt","source.srt") if (work/n).is_file()}
    write(manifest,json.dumps(dict(key=key,info=info,language=lang,separation_device=sep,separation_model=model,asr_device=asd,files=files),ensure_ascii=False,indent=2))
    progress(65,"Đã chuẩn bị lời Anh; có thể sửa trước khi lồng tiếng.")

def mux(a):
    import av
    source,work,voice,out=map(Path,(a.input,a.work,a.voice,a.output))
    data=json.loads((work/"prepared.json").read_text(encoding="utf-8"))
    if sha(source)!=data["key"]["source_hash"]:raise ValueError("Video nguồn thay đổi; chuẩn bị lại.")
    bg=work/"background.wav"
    if sha(bg)!=data["files"]["background.wav"]:raise ValueError("Âm nền đã bị thay đổi.")
    info=duration_info(source)
    dur=info["duration"]
    if not 0<=a.volume<=1:raise ValueError("Âm nền ngoài giới hạn.")
    if out.exists():raise ValueError("Không ghi đè video cũ.")
    partial=out.with_name(out.stem+".partial.mp4")
    audio=out.with_name(out.stem+".mix.wav")
    progress(90,"Phối nền và giọng mới...")
    try:
        # Sidechain ducking only while voice is present; limiter protects peaks.
        filt=(f"[0:a]aresample=48000,volume={a.volume:.4f}[bg];"
              "[1:a]aresample=48000,pan=stereo|c0=c0|c1=c0,asplit=2[v][sc];"
              "[bg][sc]sidechaincompress=threshold=0.04:ratio=4:attack=30:release=350[duck];"
              f"[duck][v]amix=inputs=2:duration=first:normalize=0,alimiter=limit=0.89:latency=1,apad,atrim=duration={dur:.9f}[mix]")
        ffmpeg("-i",bg,"-i",voice,"-filter_complex",filt,"-map","[mix]","-c:a","pcm_s16le",audio)
        ffmpeg("-i",source,"-i",audio,"-map","0:v:0","-map","1:a:0","-map_metadata","-1","-map_chapters","-1",
               "-c:v","copy","-c:a","aac","-b:a","192k","-metadata:s:a:0","language=eng","-movflags","+faststart",partial)
        new=duration_info(partial)
        if abs(new["duration"]-dur)>max(.04,1/info["fps"]) or any(new[k]!=info[k] for k in ("width","height","codec")) or new["audio"]!=1:
            raise RuntimeError("Kiểm tra thời lượng/hình/track đầu ra không đạt.")
        # Verify frame count when source provides it.
        if info["frames"] and new["frames"] and info["frames"]!=new["frames"]:raise RuntimeError("Số frame video bị thay đổi.")
        if sha(source)!=data["key"]["source_hash"]:raise ValueError("Video nguồn thay đổi khi ghép.")
        os.rename(partial,out)  # Windows fails rather than overwrites
    finally:
        partial.unlink(missing_ok=True);audio.unlink(missing_ok=True)
    progress(100,"Đã xuất video tiếng Anh.")

def main():
    p=argparse.ArgumentParser()
    p.add_argument("command",choices=["prepare","mux","fit","install-editor"])
    p.add_argument("--home",required=True)
    p.add_argument("--work",required=True)
    p.add_argument("--input")
    p.add_argument("--editor",action="store_true")
    p.add_argument("--stage")
    p.add_argument("--track",type=int,default=0)
    p.add_argument("--language",choices=["auto","en","vi","zh","ja","fr","ko","es","de"],default="auto")
    p.add_argument("--mode",choices=["translate","replace"],default="translate")
    p.add_argument("--background",choices=["separate","mute","track"],default="separate")
    p.add_argument("--device",choices=["auto","gpu","cpu"],default="auto")
    p.add_argument("--reference")
    p.add_argument("--fresh",action="store_true")
    p.add_argument("--voice")
    p.add_argument("--output")
    p.add_argument("--volume",type=float,default=.8)
    a=p.parse_args()
    if a.command=="install-editor":
        import auto532
        auto532.install(a.home,progress)
    elif a.command=="fit":
        import auto532
        auto532.fit(a.stage,a.voice,a.work,duration_info(Path(a.input))["duration"],progress)
    else:
        (prepare if a.command=="prepare" else mux)(a)

if __name__=="__main__":
    try:main()
    except Exception as e:
        progress(0,str(e))
        raise

