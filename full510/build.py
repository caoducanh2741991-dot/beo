"""Build independent, SHA256-pinned offline groups. Only on disposable CI."""
import argparse, csv, hashlib, json, os, re, shutil, subprocess, tarfile, zipfile
from pathlib import Path, PurePosixPath
from xml.etree import ElementTree as ET

ROOT=Path(__file__).resolve().parents[1]
WORK=ROOT/'full-work'
OUT=ROOT/'full-output'
BASE='BEO_Voice_Studio_4.1.2_Fresh_Kokoro_Portable.zip'
BASE_URL='https://github.com/caoducanh2741991-dot/beo/releases/download/v4.1.2/'+BASE
BASE_HASH='e6313d5f3897aa16ae3596497d50cf7c2443ed0acca4e3efa65c4c40607f965d'
UPDATE_HASH='9b0b375c3facc81b8d0567fdae3efcda7feac7d2ca56d2261a42ed4176a35f37'
VV_SHA='82b65585a733afc8bc8fe48af998f0145af88936835ff6ce73dc7254ca74a5d2'
VV_URL='https://github.com/VOICEVOX/voicevox_engine/releases/download/0.26.2/voicevox_engine-windows-cpu-0.26.2.vvpp'
VV_SIZE=1986613433
BLOCK=4*1024*1024
PART=400*1024*1024
def hashfile(p):
    with Path(p).open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def run(*args,**kwargs):
    subprocess.run(list(map(str,args)),check=True,**kwargs)
def dl(url,sha,filename,size=None):
    p=WORK/filename
    run('curl','-fLsS','--retry','3','--connect-timeout','30','--max-time','1800','-o',p,url)
    assert hashfile(p)==sha,('SHA mismatch',filename)
    if size is not None:assert p.stat().st_size==size,filename
    print('VERIFIED',p.name,p.stat().st_size,sha,flush=True)
    return p
def safe(name):
    assert name and '\\' not in name and ':' not in name and not name.startswith('/') and not any(c in name for c in '\t\r\n\0'),name
    parts=name.rstrip('/').split('/')
    assert all(p and p not in ('.','..') and not p.endswith((' ','.')) and not re.match(r'(?i)^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(?:\.|$)',p) for p in parts),name
    return Path(*parts)
def extract_zip(z,dest):
    seen=set()
    for e in z.infolist():
        p=dest/safe(e.filename)
        if e.is_dir():p.mkdir(parents=True,exist_ok=True);continue
        key=e.filename.casefold()
        assert key not in seen,key
        seen.add(key)
        p.parent.mkdir(parents=True,exist_ok=True)
        with z.open(e) as src,p.open('xb') as dst:shutil.copyfileobj(src,dst,BLOCK)
        assert p.stat().st_size==e.file_size
def extract_tar(archive,dest):
    with tarfile.open(archive,'r|bz2') as t:
        for m in t:
            p=dest/safe(m.name)
            if m.isdir():p.mkdir(parents=True,exist_ok=True);continue
            assert m.isfile(),m.name
            p.parent.mkdir(parents=True,exist_ok=True)
            with t.extractfile(m) as src,p.open('xb') as dst:shutil.copyfileobj(src,dst,BLOCK)
            assert p.stat().st_size==m.size
def zip_dir(root,archive):
    with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED,compresslevel=1,allowZip64=True) as z:
        for p in sorted(root.rglob('*')):
            if p.is_file():z.write(p,p.relative_to(root).as_posix())
def manifest(group,archive):
    folder=OUT/group;folder.mkdir(parents=True,exist_ok=True)
    parts=[]
    with archive.open('rb') as f:
        i=0
        while True:
            chunk=f.read(BLOCK)
            if not chunk:break
            i+=1
            p=folder/('BEO_5.1_'+group+'.%03d'%i)
            h=hashlib.sha256();left=PART
            with p.open('xb') as o:
                while chunk:
                    o.write(chunk);h.update(chunk);left-=len(chunk)
                    if left==0:break
                    chunk=f.read(min(BLOCK,left))
            parts.append(('part',group,p.name,str(p.stat().st_size),h.hexdigest()))
    records=[]
    seen=set()
    with zipfile.ZipFile(archive) as z:
        for e in z.infolist():
            name=e.filename;safe(name)
            if e.is_dir():continue
            assert name.casefold() not in seen,name
            seen.add(name.casefold())
            with z.open(e) as f:h=hashlib.file_digest(f,'sha256').hexdigest()
            records.append(('file',group,name,str(e.file_size),h))
    if group=='voicevox':
        assert sum(int(r[3]) for r in records)==2258363435
        assert any(r[2]=='run.exe' for r in records) and any(r[2].startswith('engine_internal/') for r in records)
    assert parts and records
    (folder/(group+'.tsv')).write_text(''.join('\t'.join(r)+'\n' for r in parts+records),encoding='utf-8')
    print('PACK',group,len(parts),'parts',sum(int(r[3]) for r in parts),'bytes',len(records),'files',sum(int(r[3]) for r in records),flush=True)

def portable():
    return dl(BASE_URL,BASE_HASH,BASE,377842330)
def core():
    base=portable(); stage=WORK/'baseline'
    with zipfile.ZipFile(base) as z:extract_zip(z,stage)
    root=next(stage.rglob('V15VoiceStudio.exe')).parent
    original=json.loads((root/'fresh-manifest.json').read_text(encoding='utf-8'))
    for row in original['files']:
        p=root/safe(row['path'])
        assert p.stat().st_size==row['bytes'] and hashfile(p)==row['sha256'],row['path']
    update=ROOT/'baseline510/BEO_Voice_Studio_Lite_5.1_Update.zip'
    assert hashfile(update)==UPDATE_HASH
    with zipfile.ZipFile(update) as z:
        m=ET.fromstring(z.read('manifest.xml'))
        assert m.get('product')=='V15VoiceStudio' and m.get('version')=='5.1.0' and len(m)==120
        assert len({r.get('path').casefold() for r in m})==120
        for row in m:
            name=row.get('path');p=root/safe(name);p.parent.mkdir(parents=True,exist_ok=True)
            with z.open('payload/'+name) as f,p.open('wb') as o:shutil.copyfileobj(f,o,BLOCK)
            assert p.stat().st_size==int(row.get('size')) and hashfile(p)==row.get('sha256'),name
    for name in ['fresh-manifest.json','fresh-edition.json']:
        (root/name).unlink(missing_ok=True)
    # Preserve the released catalog; append missing older curated voice metadata only.
    catalog=root/'voice_profiles.tsv'
    rows=catalog.read_text(encoding='utf-8-sig').splitlines()
    columns='Key Gender Description Source Grade Recommended Name Engine Speaker ModelFolder Styles StyleReason Sample StarSource'.split()
    keys={line.split('\t')[0] for line in rows}
    for voice in json.loads((ROOT/'source/research/release_profiles_1.3.0.json').read_text(encoding='utf-8-sig')):
        if voice['Key'] in keys:continue
        if voice.get('Sample') and not (root/voice['Sample']).is_file():voice['Sample']=''
        rows.append('\t'.join(str(voice.get(k,'')).replace('\t',' ').replace('\n',' ') for k in columns))
    # No links to nonexistent samples in the fresh edition.
    for i,line in enumerate(rows):
        cells=line.split('\t')
        if cells[0]!='Key' and len(cells)>12 and cells[12] and not (root/cells[12]).is_file():
            cells[12]='';rows[i]='\t'.join(cells)
    catalog.write_text('\n'.join(rows)+'\n',encoding='utf-8-sig')
    pins=json.loads((ROOT/'full510/models.json').read_text())
    for spec in pins:
        name=spec['name'];a=dl(spec['url'],spec['sha256'],name,spec.get('size'))
        d=WORK/'model-unpacked'/name;extract_tar(a,d)
        model=next(d.rglob('*.onnx'))
        source=model.parent
        target=('libritts' if 'libritts_r' in name else 'kitten' if 'kitten-' in name else 'piper_john' if '-john-' in name else 'piper_kristin' if '-kristin-' in name else 'source/tom419')
        dest=root/target
        assert not dest.exists(),target
        shutil.copytree(source,dest)
        final=dest/('en_US-libritts_r-medium.onnx' if target=='libritts' else 'model.onnx')
        old=dest/model.name
        if old!=final:old.rename(final)
        assert final.is_file() and (dest/'tokens.txt').is_file(),target
        if target!='source/tom419':assert (dest/'espeak-ng-data').is_dir(),target
        if target=='kitten':assert (dest/'voices.bin').is_file()
        (dest/'BEO_MODEL_SOURCE.txt').write_text(spec['url']+'\nSHA256 '+spec['sha256']+'\nPreserved original model package files.\n',encoding='utf-8')
    for p in ('model/model.onnx','model/voices.bin','source/media/ffmpeg.exe','source/mls419/model.onnx','source/kokoro413gpu/sherpa-onnx-c-api.dll'):
        assert (root/p).is_file(),p
    shutil.copyfile(ROOT/'full510/HUONG_DAN_FULL_5.1.txt',root/'HUONG_DAN_FULL_5.1.txt')
    (root/'full-edition.json').write_text(json.dumps({'version':'5.1.0','base_sha256':BASE_HASH,'core_sha256':UPDATE_HASH,'models':pins,'included':['Kokoro','LibriTTS','Kitten','Piper US and FR','Kokoro FR/JP','VOICEVOX CPU 0.26.2','ONNX CUDA 12.8']},ensure_ascii=False,indent=2),encoding='utf-8')
    archive=WORK/'app.zip';zip_dir(root,archive);manifest('app',archive)
def gpu():
    info=json.loads((ROOT/'source/research/native_gpu_info_1.4.3.json').read_text())
    expected={r['name']:r for r in info['files']}
    dest=WORK/'gpu-tree/engine/gpu';dest.mkdir(parents=True)
    def verify(name):
        r=expected[name];p=dest/name
        assert r['bytes']==p.stat().st_size and r['sha256']==hashfile(p),name
    for spec in info['sources']:
        url=spec['url'];name=spec['name']
        if name.startswith('nvidia-'):
            a=dl(url,spec['sha256'],url.rsplit('/',1)[-1])
            with zipfile.ZipFile(a) as z:
                for e in z.infolist():
                    leaf=PurePosixPath(e.filename).name
                    if e.is_dir():continue
                    target=leaf if leaf.lower().endswith('.dll') and leaf in expected else 'LICENSE-'+name+'.txt' if 'license' in leaf.lower() else ''
                    if target and not (dest/target).exists():
                        with z.open(e) as f,(dest/target).open('xb') as o:shutil.copyfileobj(f,o,BLOCK)
                        verify(target)
            a.unlink()
        elif name=='sherpa-onnx':
            a=dl(url,spec['sha256'],url.rsplit('/',1)[-1])
            allowed={'sherpa-onnx-offline-tts.exe','onnxruntime.dll','onnxruntime_providers_cuda.dll','onnxruntime_providers_shared.dll'}
            with tarfile.open(a,'r|bz2') as t:
                for m in t:
                    leaf=PurePosixPath(m.name).name
                    if m.isfile() and leaf in allowed and not (dest/leaf).exists():
                        with t.extractfile(m) as f,(dest/leaf).open('xb') as o:shutil.copyfileobj(f,o,BLOCK)
                        verify(leaf)
            a.unlink()
    # Reuse the app-local x64 Microsoft CRT from the tested 4.1.2 baseline.
    base=portable()
    with zipfile.ZipFile(base) as z:
        for e in z.infolist():
            parts=PurePosixPath(e.filename).parts
            if len(parts)!=3 or parts[1]!='engine':continue
            leaf=parts[-1]
            if leaf in expected and not (dest/leaf).exists() and ('140' in leaf or leaf.startswith('LICENSE-')):
                with z.open(e) as f,(dest/leaf).open('xb') as o:shutil.copyfileobj(f,o,BLOCK)
    missing=set(expected)-{p.name for p in dest.iterdir()}
    assert not missing,missing
    # CRT and permissive licenses come from the verified baseline; all CUDA/ORT binaries must match previous pins.
    for name in expected:
        if not ('140' in name or name in ('LICENSE-Microsoft-Visual-Cpp.rtf','LICENSE-onnxruntime.txt','LICENSE-sherpa-onnx.txt')):verify(name)
    info['files']=[{'name':p.name,'bytes':p.stat().st_size,'sha256':hashfile(p)} for p in sorted(dest.iterdir())]
    info['app_local_crt_baseline_sha256']=BASE_HASH
    (dest/'info.json').write_text(json.dumps(info,indent=2,ensure_ascii=False),encoding='utf-8')
    archive=WORK/'gpu.zip';zip_dir(WORK/'gpu-tree',archive);manifest('gpu',archive)
def voicevox():
    archive=dl(VV_URL,VV_SHA,'voicevox.vvpp',VV_SIZE)
    manifest('voicevox',archive)
if __name__=='__main__':
    assert os.environ.get('GITHUB_ACTIONS')=='true'
    WORK.mkdir();OUT.mkdir()
    p=argparse.ArgumentParser();p.add_argument('group',choices=['app','gpu','voicevox'])
    {'app':core,'gpu':gpu,'voicevox':voicevox}[p.parse_args().group]()
