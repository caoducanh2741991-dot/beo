"""Render in the job directory and exclusively create the requested output."""
import errno,os,shutil
from pathlib import Path

def publish(part,out):
    part,out=Path(part),Path(out)
    if out.exists():raise FileExistsError(out)
    if os.name=='nt':
        try:
            os.rename(part,out)
            return
        except OSError as ex:
            if ex.errno!=errno.EXDEV and getattr(ex,'winerror',None)!=17:raise
    with part.open('rb') as src:
        dst=out.open('xb')
        try:
            with dst:
                shutil.copyfileobj(src,dst,1024*1024)
                dst.flush()
                if dst.tell()!=part.stat().st_size:raise IOError('Incomplete video')
        except BaseException:
            out.unlink(missing_ok=True)
            raise
    part.unlink(missing_ok=True)
