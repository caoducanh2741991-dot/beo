"""Offline Auto Edit renderer. All timeline operations use one source clock."""
import math,os,re,json,tempfile,argparse,subprocess,sys,xml.etree.ElementTree as ET
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
import dubbing_worker as d
import imageio_ffmpeg
try: import captions533 as cap
except ImportError: import masktest as cap
exe=imageio_ffmpeg.get_ffmpeg_exe()

def run(args,cwd=None,level='error'):
    p=subprocess.run([exe,'-nostdin','-hide_banner','-loglevel',level,'-y',*map(str,args)],cwd=cwd,capture_output=True)
    if p.returncode:raise RuntimeError(p.stderr.decode(errors='replace')[-1450:])
    return p.stdout if level=='error' else p.stderr.decode(errors='replace')

def saliency(src,dur):
    import numpy as np
    frames=[]
    for f in (.13,.42,.74):
        data=run(['-ss',dur*f,'-i',src,'-frames:v','1','-vf','scale=96:54,format=gray','-f','rawvideo','-'])
        if len(data)==5184:frames.append(np.frombuffer(data,np.uint8).reshape(54,96).astype(float))
    if not frames:return .5,.5
    a=np.stack(frames)
    y,x=np.mgrid[0:54,0:96];x=(x+.5)/96;y=(y+.5)/54
    weight=(np.abs(np.gradient(a,axis=2)).mean(0)+a.std(0)+1)*np.exp(-3*((x-.5)**2+(y-.5)**2))
    return float(np.average(x,weights=weight)),float(np.average(y,weights=weight))

def gaps(src,dur,rows):
    if rows:pairs=[(a[1]/1000,b[0]/1000) for a,b in zip(rows,rows[1:])]
    else:
        log=run(['-i',src,'-vn','-af','silencedetect=noise=-38dB:d=1.5','-f','null','-'],level='info')
        pairs=list(zip(*[[float(x) for x in re.findall('silence_'+k+r': ([0-9.]+)',log)] for k in ('start','end')]))
    return [(math.ceil((l+.35)*10)/10,math.floor((r-.35)*10)/10) for l,r in pairs if r-l>=1.5 and l>.05 and r<dur-.05]

def strip(src,dur,dst,tmp):
    if not dst or Path(dst).exists():return
    try:
        for k in range(8):
            run(['-ss',dur*(k+.25)/8,'-i',src,'-frames:v','1','-vf','scale=100:54:force_original_aspect_ratio=increase,crop=100:54',tmp/('%d.jpg'%k)])
        run(['-i',tmp/'%d.jpg','-i',src,'-filter_complex','[0:v]tile=8x1[t];[1:a:0]aresample=8000,aformat=channel_layouts=mono,showwavespic=s=800x28:colors=0x20c7bd[w];[t][w]vstack','-frames:v','1',tmp/'strip.jpg'])
        Path(dst).write_bytes((tmp/'strip.jpg').read_bytes())
    except Exception:pass

def render(source,audio,voice,out,config,preview=False,position=0,thumb=None):
    source=Path(source).resolve();out=Path(out).resolve()
    if out.exists():raise ValueError('Tệp đã tồn tại.')
    cfg=ET.parse(config).getroot()
    def n(key,default=0,low=0,high=100):
        val=int(cfg.get(key,default))
        if not low<=val<=high:raise ValueError(key)
        return val
    info=d.duration_info(source);w,h=info['width'],info['height'];dur=info['duration']
    speed=1+n('speed',high=6)*.05
    ratio=[w/h,9/16,16/9,1][n('ratio',high=3)]
    short=[min(w,h),720,1080][n('res',high=2)]
    if preview:short=min(short,360)
    W,H=[max(2,round(v/2)*2) for v in (short*max(1,ratio),short*max(1,1/ratio))]
    if max(W,H)>8192:raise ValueError('Khung hình quá lớn.')
    start=min(max(0,dur-.16),dur*position/1000) if preview else 0
    args=(['-ss',start] if preview else [])+['-i',source]
    count=1
    if audio:
        args+=['-i',Path(audio).resolve()];count+=1
    rows=[]
    if audio:
        from auto532 import parse
        rows=parse(voice.with_suffix('.srt').read_text(encoding='utf-8-sig'))
    cuts=gaps(source,dur,rows) if n('trim') and not preview else []
    def clock(t):return (t-sum(max(0,min(r,t)-l) for l,r in cuts))/speed
    length=clock(dur)
    if length<.15:raise ValueError('Video quá ngắn.')
    cx,cy=saliency(source,dur) if n('focus') and n('ratio') else (.5,.5)
    graph='[0:v:0]setpts=PTS-STARTPTS,format=yuv420p'
    with tempfile.TemporaryDirectory() as td:
        tmp=Path(td)
        if preview:strip(source,dur,thumb,tmp)
        zones=[z for z in cfg.findall('zone') if z.get('off')!='1']
        if not cfg.findall('zone') and n('autoMask'):zones=[ET.Element('auto')]
        if len(zones)>8:raise ValueError('Tối đa 8 vùng.')
        for i,z in enumerate(zones):
            sub=tmp/str(i);sub.mkdir()
            rect=cap.rectangle(z.get('rect')) if z.tag=='zone' else None
            band=(rect[1],rect[3]) if rect else cap.detect(exe,source,info)
            if not band:raise ValueError('Không thấy chữ ổn định. Vui lòng vẽ vùng che.')
            kwargs={} if cap.__name__=='masktest' else dict(opacity=n('opacity',100)/100,edge=n('edge',40)/40)
            extra,g=cap.soft_mask(exe,source,sub,w,h,band,not rect,d.progress,rect,int(z.get('style',0)),**kwargs)
            extra[-1]=sub/'mask.gray'
            if preview and not rect:extra[-1].write_bytes(extra[-1].read_bytes()[int(start*5)*384*64:] or bytes(384*64))
            graph+=re.sub(r'\[([a-z]+)\]',lambda m:'[z%d%s]'%(i,m[1]),g).replace('[2:v]',f'[{count}:v]')
            args+=extra;count+=1
        graph+=',fps=30'
        expr='+'.join(f'between(t,{l-.00001:.5f},{r-.00001:.5f})' for l,r in cuts)
        if cuts:graph+=f",select='not({expr})'"
        graph+=f',setpts=N/(30*{speed}*TB),fps=30'
        graph+=fr',scale={W}:{H}:force_original_aspect_ratio=increase,crop={W}:{H}:max(0\,min(iw-ow\,iw*{cx}-ow/2)):max(0\,min(ih-oh\,ih*{cy}-oh/2)),setsar=1'
        if n('mirror'):graph+=',hflip'
        if n('zoom'):graph+=f",zoompan=z='1+{n('zoom')/200}*(1-cos((on+{start*30/speed})*PI/120))':x='iw/2-iw/zoom/2':y='ih/2-ih/zoom/2':d=1:s={W}x{H}:fps=30"
        graph+=",eq=brightness=%.3f:contrast=%.3f:saturation=%.3f"%(n('bright',0,-30,30)/100,n('contrast',100,50,150)/100,n('sat',100,0,180)/100)
        if n('grain'):graph+=f",noise=alls={n('grain')*.25}:allf=t+u"
        at=n('start',high=1800)
        def asset(key):
            f=Path(cfg.get(key))
            if not f.is_absolute() or str(f).startswith(('\\\\','//')) or not f.is_file():raise ValueError('Thiếu tệp cục bộ: '+key)
            return f
        if cfg.get('roll'):
            args+=['-i',asset('roll')]
            graph+=f'[base];[{count}:v:0]scale={W//6*2}:-2,setpts=PTS-STARTPTS+({at-start/speed})/TB[inset];[base][inset]overlay=W-w-16:16:eof_action=pass:repeatlast=0'
            count+=1
        if n('fade'):
            fade=min(.35,length/4)
            graph+=f',fade=in:st={max(0,-start/speed)}:d={fade},fade=out:st={max(0,length-start/speed-fade)}:d={fade}' if not preview or not start else ''
        if preview:
            motion=out.suffix=='.gif'
            graph+=',fps=10' if motion else ''
            run([*args,'-filter_complex_threads','2','-filter_complex',graph+'[v]','-map','[v]','-frames:v','30' if motion else '1',out],td)
            if not out.is_file():raise ValueError('Không đọc được khung hình này.')
            Path(str(out)+'.txt').write_text('%.1f s / %.1f s'%(start,dur),encoding='utf-8')
            return
        if rows:
            final=voice.with_suffix('.srt')
            final.write_text(d.srt([(clock(a/1000),clock(min(b/1000,dur)),t) for a,b,t in rows if a<dur*1000]),encoding='utf-8')
            if n('burn'):
                cap.subtitles(tmp/'us.ass',final,W,H,None);graph+=',ass=us.ass'
        graph+=f'[video];[{1 if audio else 0}:a:0]aresample=48000:async=1:first_pts=0,asetnsamples=n=4800:p=0'
        if cuts:graph+=f",aselect='not({expr})'"
        graph+=f',asetpts=N/SR/TB,atempo={speed},apad,atrim=duration={length:.8f},aformat=channel_layouts=stereo'
        for key in ('music','sfx'):
            if cfg.get(key):
                args+=(['-stream_loop','-1'] if key=='music' else [])+['-i',asset(key)]
                delay=at*1000 if key=='sfx' else 0
                graph+=f'[dry{key}];[{count}:a:0]aresample=48000,volume={n(key+"Vol",15)/100},adelay={delay}:all=1[{key}];[dry{key}][{key}]amix=inputs=2:duration=first:normalize=0,alimiter=limit=0.94:latency=1'
                count+=1
        graph+='[sound]'
        (tmp/'fx.txt').write_text(graph,encoding='ascii')
        crf=[18,21,24][n('quality',1,0,2)]
        part=out.with_suffix('.partial.mp4')
        gpu=bool(n('gpu'));fallback=False
        try:
            d.progress(95 if audio else 20,'Auto Edit · Đang xuất video…')
            for use in ([True,False] if gpu else [False]):
                codec=['-c:v','h264_nvenc','-cq',crf,'-b:v','0'] if use else ['-c:v','libx264','-preset','veryfast','-crf',crf]
                try:
                    run([*args,'-filter_complex_threads','3','-filter_complex_script','fx.txt','-map','[video]','-map','[sound]','-map_metadata','-1','-map_chapters','-1',*codec,'-pix_fmt','yuv420p','-c:a','aac','-b:a','192k',*(['-metadata:s:a:0','language=eng'] if audio else []),'-movflags','+faststart',part],td)
                    break
                except RuntimeError:
                    if not use:raise
                    fallback=True
            result=d.duration_info(part)
            if result['width']!=W or result['height']!=H or abs(result['duration']-length)>.12 or result['audio']!=1 or result['codec']!='h264':raise ValueError('Thông số đầu ra chưa đạt.')
            report=dict(speed=speed,removed_intervals_s=cuts,source_seconds=dur,output=result,encoder=codec[1],gpu_fallback=fallback,focus=[cx,cy],zones=[z.attrib for z in zones],settings={k:v for k,v in cfg.attrib.items() if k not in ['roll','sfx','music']},assets=[k for k in ['roll','sfx','music'] if cfg.get(k)],timing='Voice measurements before edit. Final SRT uses output clock.')
            d.write(voice.with_suffix('.captions.json'),json.dumps(report,ensure_ascii=False))
            os.rename(part,out)
        finally:part.unlink(missing_ok=True)
    d.progress(100,'Đã xuất Auto Edit.')

if __name__=='__main__':
    p=argparse.ArgumentParser()
    for k in ['input','config','preview','strip','output','voice']:p.add_argument('--'+k,type=Path)
    p.add_argument('--position',type=int,default=0)
    a=p.parse_args()
    try:render(a.input,None,a.voice,a.preview or a.output,a.config,bool(a.preview),a.position,a.strip)
    except Exception as e:d.progress(0,str(e));raise
