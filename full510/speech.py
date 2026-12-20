"""Independently check intelligibility of the installed extra English engines."""
import re, difflib
from pathlib import Path
from faster_whisper import WhisperModel
model=WhisperModel('small.en',device='cpu',compute_type='int8',cpu_threads=3)
def words(x):return re.findall('[a-z]+',x.lower())
for name in ['LibriTTS_0','LibriTTS_1','Kitten_0','Kitten_1','Piper_0','Piper_1','auto']:
    path=Path('full-evidence')/(name+'.wav')
    assert path.is_file(),path
    segments,_=model.transcribe(str(path),language='en',beam_size=3,vad_filter=False)
    actual=' '.join(s.text for s in segments)
    expected='The new installation can read its first sentence offline.' if name=='auto' else 'At sunrise, the village was still quiet.'
    score=difflib.SequenceMatcher(None,words(expected),words(actual)).ratio()
    print('TRANSCRIPT',name,round(score,3),actual,flush=True)
    assert score>=.65,(name,actual)
