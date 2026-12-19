from pathlib import Path
from faster_whisper import WhisperModel
import sys
sys.stdout.reconfigure(encoding='utf-8')
model=WhisperModel('small',device='cpu',compute_type='int8',cpu_threads=3)
for f in Path('evidence').glob('*.wav'):
 lang='fr' if f.stem.startswith(('MLS_','TOM_')) or f.stem in ('Siwis','Luc','Marc','Claire') else 'ja'
 segments,_=model.transcribe(str(f),language=lang,beam_size=3)
 print("TRANSCRIPT",f.stem,''.join(s.text for s in segments),flush=True)
