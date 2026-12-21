"""Get parallel, attributed FLEURS test utterances without the viewer API."""
import json, subprocess, tempfile, os
from pathlib import Path
import pyarrow.parquet as pq
root=Path(os.environ['RUNNER_TEMP'])/'fleurs53'
root.mkdir(exist_ok=True)
rev='73c36572c7f01dea15fe27266e26c29f4cda9a83'
def get(config):
    url=f'https://huggingface.co/datasets/google/fleurs/resolve/{rev}/{config}/test-00000-of-00001.parquet'
    path=root/(config+'.parquet')
    subprocess.run(['curl.exe','-fLsS','--retry','4','--max-time','600','-o',path,url],check=True)
    table=pq.read_table(path,columns=['id','transcription','audio'])
    return url,table
url,english=get('en_us')
refs={i:s for i,s in zip(english['id'].to_pylist(),english['transcription'].to_pylist()) if 6<=len(s.split())<=12 and not any(c.isdigit() for c in s)}
for config in ('en_us','cmn_hans_cn','ja_jp'):
    src,table=(url,english) if config=='en_us' else get(config)
    for idx,i in enumerate(table['id'].to_pylist()):
        if i not in refs:continue
        row=table.slice(idx,1).to_pylist()[0]
        data=row.pop('audio')['bytes']
        assert data
        (root/(config+'.audio')).write_bytes(data)
        row.update(reference=refs[i],src=src,row_index=idx)
        print(config,ascii(row),flush=True)
        (root/(config+'.json')).write_text(json.dumps(row),encoding='utf8')
        break
    else:raise AssertionError("No aligned sample "+config)
    del table
