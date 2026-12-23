"""BEO 5.3.3 — use the final voice timeline, no OCR or remote services."""
from pathlib import Path
import math,subprocess,tempfile,textwrap
BANDS={'bottom':(.85,.98),'lower':(.73,.88),'middle':(.55,.73),'top':(.03,.18)}
def rectangle(value):
    vals=[int(k) for k in value.split(',')]
    if len(vals)!=4:raise ValueError("Vùng che cần bốn tọa độ.")
    l,t,r,b=vals
    if not (0<=l<r<=10000 and 0<=t<b<=10000 and r-l>=99 and b-t>=99):
        raise ValueError("Hãy kéo lại vùng che lớn hơn.")
    return tuple(n/10000 for n in vals)

def soft_mask(exe,source,folder,w,h,band,automatic,progress,rect=None,style=0):
    import numpy as np
    # Sample only the subtitle strip. Reconstruct its colors from clean
    # pixels just above and below the letters, feathering all four edges.
    top,bottom=band
    if automatic:
        margin=(bottom-top)*.15
        top+=margin
        bottom-=margin
    height=max(8,(bottom-top)*h)
    feather=max(6,min(height*.72,h*.043))
    y=max(0,int((top*h-feather)/2)*2)
    end=min(h,int(math.ceil((bottom*h+feather)/2))*2)
    bh=end-y
    mw,mh=384,64
    if rect:
        mw,mh=w,bh
    x=(np.arange(mw)+.5)/mw
    v=(np.arange(mh)+.5)*bh/mh+y
    def smooth(z):
        z=np.clip(z,0,1)
        return z*z*(3-2*z)
    vert=smooth(np.minimum(v-top*h+feather,bottom*h-v+feather)/feather)


    if rect:
        left,top,right,bottom=rect
        fy=0 if style==3 else min((bottom-top)*h*.12,h*.009)
        fx=0 if style==3 else min((right-left)*.08,fy/w)
        vert=smooth(np.minimum(v-top*h,bottom*h-v)/fy) if fy else ((v>=top*h)&(v<bottom*h))
        if top==0:vert[v<=top*h+fy]=1
        if bottom==1:vert[v>=bottom*h-fy]=1
    intervals=[]
    if automatic:
        progress(93,'Đo chiều rộng phụ đề và làm mềm viền…')
        sw=768
        sh=max(16,round(sw*bh/w))
        cmd=[exe,'-nostdin','-v','error','-i',str(source),'-an','-vf',f'fps=5:round=up,crop=iw:{bh}:0:{y},scale={sw}:{sh},format=gray','-f','rawvideo','pipe:1']
        with subprocess.Popen(cmd,stdout=subprocess.PIPE,stderr=subprocess.DEVNULL) as scan:
            while True:
                raw=scan.stdout.read(sw*sh)
                if len(raw)!=sw*sh:break
                a=np.frombuffer(raw,np.uint8).reshape(sh,sw)
                u=max(0,int((top*h-y)*sh/bh));b=min(sh,math.ceil((bottom*h-y)*sh/bh))
                a=a[u:b]
                hits=np.zeros_like(a,dtype=bool)
                for k in (2,3,4,5,6):
                    hits[:,k:-k]|=(a[:,k:-k]>191)&(a[:,:-2*k]<88)&(a[:,2*k:]<88)
                cols=np.convolve(hits.sum(axis=0),np.ones(13),'same')
                z=np.flatnonzero(cols>max(7,len(a)*.75))
                z=z[(z>sw*.042)&(z<sw*.958)]
                if len(z)<12 or not np.any(abs(z-sw/2)<sw*.115):
                    intervals.append((.5,.5))
                else:
                    groups=np.split(z,np.flatnonzero(np.diff(z)>sw*.037)+1)
                    main=min(groups,key=lambda g:abs(g-sw/2).min())
                    radius=min(.5,max(.083,max(abs(main[0]/sw-.5),abs(main[-1]/sw-.5))+.026))
                    intervals.append((.5-radius,.5+radius))
            if scan.wait()!=0:raise RuntimeError('Không đọc được vùng phụ đề.')
    if not intervals:intervals=[(0.,1.)]
    with (folder/'mask.gray').open('wb') as out:
        data=np.asarray(intervals)
        if automatic and not np.any(data[:,0]<.5):
            data[:]=[0.,1.]
        elif automatic and len(data)>2:
            data=np.median(np.stack([np.pad(data,((1,1),(0,0)),mode='edge')[k:k+len(data)] for k in (0,1,2)]),axis=0)
        # Expand before cuts, release gently after a caption disappears.
        for i in range(len(data)):
            alpha=np.zeros(mw)
            for k,gain in ((0,1),(-1,1),(1,1),(-2,.65),(2,.65),(-3,.22),(3,.22)):
                l,r=data[min(len(data)-1,max(0,i+k))]
                if l==r:continue
                row=smooth(np.minimum(x-l+.050,r-x+.050)/.050)
                alpha=np.maximum(alpha,gain*row)
            if rect:
                alpha=smooth(np.minimum(x-left,right-x)/fx) if fx else ((x>=left)&(x<right))
                if left==0:alpha[x<=left+fx]=1
                if right==1:alpha[x>=right-fx]=1
            out.write(np.rint(255*vert[:,None]*alpha).astype('uint8').tobytes())
    # Select adjacent clean strips from the same frame, avoiding letterbox bars.
    n=max(2,min(12,int(height*.14)//2*2))
    t=max(0,min(bh-n,int((top*h-y)/2)*2-n))
    b=max(0,min(bh-n,math.ceil((bottom*h-y)/2)*2))
    blur=max(1,min(26,int(height*.22),bh//4-1))
    graph=(f',split[main][region];[region]crop=iw:{bh}:0:{y},split=3[above][below][local];'
           f'[above]crop=iw:{n}:0:{t},scale=iw:{bh}:flags=bilinear[hi];'
           f'[below]crop=iw:{n}:0:{b},scale=iw:{bh}:flags=bilinear[lo];'
           f"[hi][lo]blend=all_expr='A*(1-Y/H)+B*Y/H',boxblur={blur}:2:{max(1,blur//2)}:2[interp];"
           f'[local]boxblur={blur}:3:{max(1,blur//2)}:3[soft];'
           f'[interp][soft]blend=all_expr=0.72*A+0.28*B,noise=alls=3:allf=u[fill];' 
           f'[2:v]scale={w}:{bh}:flags=bilinear,format=gray[alpha];'
           f'[fill][alpha]alphamerge=repeatlast=1[patch];[main][patch]overlay=0:{y}:repeatlast=1')
    if style:
        effect={1:f'boxblur={blur}:4:{max(1,blur//2)}:3',
                2:f'scale={max(2,w//max(10,h//38))}:{max(2,bh//max(10,h//38))}:flags=area,scale={w}:{bh}:flags=neighbor',
                3:'drawbox=color=black:t=fill'}[style]
        graph=(f',split[main][region];[region]crop=iw:{bh}:0:{y},{effect}[fill];'
               f'[2:v]scale={w}:{bh}:flags=bilinear,format=gray[alpha];'
               f'[fill][alpha]alphamerge=repeatlast=1[patch];[main][patch]overlay=0:{y}:repeatlast=1')
    return ['-f','rawvideo' ,'-pixel_format','gray','-video_size',f'{mw}x{mh}','-framerate','5','-i','mask.gray'],graph

