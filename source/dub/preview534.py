"""Silent seekable Windows preview. Frame data goes straight to the UI pipe."""
from pathlib import Path
import sys,struct,subprocess,os
sys.path.insert(0,str(Path(__file__).resolve().parent))
from masktest import soft_mask,rectangle

def preview(exe,source,start,play,selection,style,folder,info):
    w,h=info['width'],info['height']
    duration=info['duration']
    start=min(max(0,start/1000),max(0,duration-max(.1,2/info['fps'])))
    graph='[0:v:0]fps=12:round=up,format=yuv420p'
    extra=[]
    if selection!='off':
        rect=rectangle(selection)
        extra,filters=soft_mask(exe,source,folder,w,h,(rect[1],rect[3]),False,None,rect,style)
        graph+=filters.replace('[2:v]','[1:v]')
    scale=min(1,1200/w,800/h)
    graph+=f',scale={2*round(w*scale/2)}:{2*round(h*scale/2)}:flags=bilinear,format=bgr24[view]'
    return [str(exe),'-nostdin','-v','error','-ss',str(start),'-i',str(source),*extra,'-filter_complex',graph,'-map','[view]','-an',*([] if play else ['-frames:v','1']),'-c:v','bmp','-f','image2pipe','pipe:1']

if __name__=='__main__':
    import imageio_ffmpeg
    from dubbing_worker import duration_info
    source,start,run,selection,style,folder=sys.argv[1:]
    info=duration_info(Path(source))
    args=preview(imageio_ffmpeg.get_ffmpeg_exe(),source,int(start),run=='1',selection,int(style),Path(folder),info)
    sys.stdout.buffer.write(struct.pack('<i',round(info['duration']*1000)))
    sys.stdout.buffer.flush()
    with subprocess.Popen(args,cwd=folder,stdout=subprocess.PIPE,stderr=sys.stderr,stdin=subprocess.DEVNULL,creationflags=getattr(subprocess,'CREATE_NO_WINDOW',0)) as child:
        while True:
            part=child.stdout.read1(262144)
            if not part:break
            sys.stdout.buffer.write(part)
            sys.stdout.buffer.flush()
        sys.exit(child.wait())
