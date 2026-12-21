"""Install only into BEO's new dubbing runtime. Network used only by this command."""
import argparse, hashlib, json, os, shutil, subprocess, sys, urllib.request, zipfile
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from dubbing_worker import progress, sha, write

PIP_URL="https://files.pythonhosted.org/packages/c9/bc/b7db44f5f39f9d0494071bddae6880eb645970366d0a200022a1a93d57f5/pip-25.0.1-py3-none-any.whl"
PIP_SHA="c46efd13b6aa8279f33f2864459c8ce587ea6a1a59ee20de055868d8f7688f7f"
DEMUCS_URL="https://dl.fbaipublicfiles.com/demucs/hybrid_transformer/955717e8-8726e21a.th"
ASR_REV="edaa852ec7e145841d8ffdb056a99866b5f0a478"

def download(url,path,expected):
    path.parent.mkdir(parents=True,exist_ok=True)
    if path.is_file() and sha(path).startswith(expected):return
    tmp=path.with_name(path.name+".download")
    with urllib.request.urlopen(url,timeout=90) as src,tmp.open("wb") as out:
        shutil.copyfileobj(src,out,1024*1024)
    if not sha(tmp).startswith(expected):
        tmp.unlink(missing_ok=True);raise IOError("Sai mã kiểm tra "+path.name)
    tmp.replace(path)

def pip(*args):
    env=dict(os.environ,PYTHONNOUSERSITE="1",PIP_DISABLE_PIP_VERSION_CHECK="1")
    with subprocess.Popen([sys.executable,"-m","pip","install",*args],stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True,encoding="utf-8",errors="replace",env=env) as p:
        tail=[]
        for line in p.stdout:
            if line.strip():
                tail=(tail+[line.strip()])[-25:]
                progress(15,line.strip()[:190])
        if p.wait():raise RuntimeError("Chưa cài được thư viện:\n"+"\n".join(tail))

def install_models(home):
    os.environ.pop("HF_HUB_OFFLINE",None);os.environ.pop("TRANSFORMERS_OFFLINE",None)
    os.environ["HF_HUB_DISABLE_XET"]="1"
    from huggingface_hub import snapshot_download
    progress(50,"Tải model Whisper đa ngôn ngữ (vài GB)...")
    snapshot_download("Systran/faster-whisper-large-v3",revision=ASR_REV,local_dir=home/"models/large-v3",
                      allow_patterns=["model.bin","config.json","tokenizer.json","preprocessor_config.json","vocabulary.*"])
    progress(85,"Tải model tách thoại thử nghiệm Demucs...")
    checkpoint=home/"models/demucs/955717e8-8726e21a.th"
    # Verify pinned weights before loading either model.
    download(DEMUCS_URL,checkpoint,"8726e21a993978c7ba086d3872e7608d7d5bfca646ca4aca459ffda844faa8b4")
    for name,digest in {
        "models/demucs/955717e8-8726e21a.th": "8726e21a993978c7ba086d3872e7608d7d5bfca646ca4aca459ffda844faa8b4",
        "models/large-v3/config.json": "a9306624f5ec14270a014b647e5c316b6e03a662c369758d1b90697a7b0655b9",
        "models/large-v3/model.bin": "69f74147e3334731bc3a76048724833325d2ec74642fb52620eda87352e3d4f1",
        "models/large-v3/preprocessor_config.json": "7ccc62c6f2765af1f3b46c00c9b5894426835a05021c8b9c01eecb6dfb542711",
        "models/large-v3/tokenizer.json": "6d8cbd7cd0d8d5815e478dac67b85a26bbe77c1f5e0c6d76d1ce2abc0e5f21ca",
        "models/large-v3/vocabulary.json": "c69260f2ab26d659b7c398f9a2b2b48ed0df16c3b47d7326782fd9cba71690c1"
}.items():
        if sha(home/name)!=digest:raise IOError("Sai SHA256 "+name)
    return checkpoint

def main():
    p=argparse.ArgumentParser()
    p.add_argument("--home",required=True)
    p.add_argument("--device",choices=["cpu","gpu"],default="gpu")
    p.add_argument("--models-only",action="store_true",help="CI with dependencies already installed")
    args=p.parse_args();home=Path(args.home)
    home.mkdir(parents=True,exist_ok=True);ready=home/"ready.json";ready.unlink(missing_ok=True)
    if not args.models_only:
        runtime=home/"runtime"
        if Path(sys.executable).resolve().parent!=runtime.resolve():raise RuntimeError("Không cho phép sửa runtime ngoài module lồng tiếng.")
        existing=sum(x.stat().st_size for x in home.rglob("*") if x.is_file())
        if shutil.disk_usage(home).free<max(2*1024**3,13*1024**3-existing):raise IOError("Cần thêm dung lượng trống (bộ model và CUDA tải vài GB).")
        archive=home/"downloads/pip.whl";download(PIP_URL,archive,PIP_SHA)
        site=runtime/"Lib/site-packages";site.mkdir(parents=True,exist_ok=True)
        with zipfile.ZipFile(archive) as z:z.extractall(site)
        os.environ["PIP_CACHE_DIR"]=str(home/"downloads/pip-cache")
        index="https://download.pytorch.org/whl/"+("cu124" if args.device=="gpu" else "cpu")
        pip("--upgrade","--only-binary=:all:","torch==2.5.1"+("+cu124" if args.device=="gpu" else "+cpu"),"torchaudio==2.5.1"+("+cu124" if args.device=="gpu" else "+cpu"),"--index-url",index,"--extra-index-url","https://pypi.org/simple")
        pip("--upgrade","numpy==1.26.4","av==14.2.0","requests==2.32.5","huggingface-hub==0.34.4","soundfile==0.13.1","faster-whisper==1.1.1","ctranslate2==4.6.0","demucs==4.0.1","imageio-ffmpeg==0.6.0","setuptools==75.8.2")
        subprocess.run([sys.executable,"-m","pip","check"],check=True)
    # Check the exact decoder call used by faster-whisper before downloading weights.
    import av, io, wave
    buf=io.BytesIO()
    with wave.open(buf,"wb") as w:
        w.setparams((1,2,16000,0,"NONE",""));w.writeframes(bytes(3200))
    buf.seek(0)
    with av.open(buf,mode="r",metadata_errors="ignore") as container:
        if not list(container.decode(audio=0)):raise IOError("PyAV decode failed")
    checkpoint=install_models(home)
    import gc,torch,imageio_ffmpeg,torchaudio,tempfile
    from demucs.pretrained import get_model
    from faster_whisper import WhisperModel
    m=get_model("955717e8",repo=checkpoint.parent);del m;gc.collect()
    m=WhisperModel(str(home/"models/large-v3"),device="cpu",compute_type="int8",local_files_only=True);del m;gc.collect()
    if not Path(imageio_ffmpeg.get_ffmpeg_exe()).is_file():raise IOError("Thiếu FFmpeg.")
    # Exercise the bundled Windows audio backend before marking the installation ready.
    with tempfile.TemporaryDirectory(dir=home) as t:
        path=str(Path(t)/"check.wav")
        torchaudio.save(path,torch.zeros(2,4410),44100,encoding="PCM_F",bits_per_sample=32,backend="soundfile")
        audio,sr=torchaudio.load(path,backend="soundfile")
        if sr!=44100 or audio.shape!=(2,4410):raise IOError("Backend âm thanh không hoạt động.")
    files={str(f.relative_to(home)).replace(os.sep,"/"):sha(f) for f in [checkpoint,*[p for p in (home/"models/large-v3").iterdir() if p.is_file()]]}
    write(ready,json.dumps(dict(version="dub53-1",files=files,cuda_available=torch.cuda.is_available(),install_device=args.device),indent=2))
    progress(100,"Đã cài và nạp thử model. Có thể chạy offline.")
if __name__=="__main__":
    try:main()
    except Exception as e:
        progress(0,str(e));raise
