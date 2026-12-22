"""Offline regressions using synthetic subtitles and temporary isolated stems."""
import sys, tempfile, json
from types import SimpleNamespace
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"source/dub"))
import dubbing_worker as d
assert not d.usable_english("准备好食物","The following is a faithful English translation.")
assert not d.usable_english("开始","Thanks for watching!")
assert d.usable_english("谢谢观看","Thanks for watching!")
assert not d.usable_english("目标","Please subscribe to our channel.")
assert d.zh_groups([(0,1,"甲"),(1,2,"乙"),(5,6,"丙")])==[(0,2,"甲 乙"),(5,6,"丙")]
class Model:
 def __init__(self):self.answers=iter(["Thanks for watching!", "She packed three books in the bag.", "She packed two books."])
 def transcribe(self,*args,**kw):return [SimpleNamespace(text=next(self.answers))],None
assert d.translate_zh(Model(),None,"她把三本书放进了书包",1)=="She packed three books in the bag."
with tempfile.TemporaryDirectory() as tmp:
 p=Path(tmp)
 d.duration_info=lambda f:dict(duration=12,audio=1)
 for n in ['ready.json','input.mp4','speech.wav','background.wav','new.srt']:(p/n).write_text(n)
 a=SimpleNamespace(home=p,work=p,input=p/'input.mp4',track=0,language='zh',mode='translate',device='cpu',background='separate',reference=p/'new.srt',fresh=False)
 key=dict(version='dub53-6',model_manifest=d.sha(p/'ready.json'),source_hash=d.sha(a.input),track=0,background='separate',device='cpu')
 d.write(p/'prepared.json',json.dumps(dict(key=key,files={n:d.sha(p/n) for n in ('speech.wav','background.wav')})))
 d.prepare(a)
 assert (p/'translated.srt').read_text()=='new.srt'
 (p/'speech.wav').write_text('corrupt')
 def reject(*args):raise RuntimeError('recomputed')
 d.extract=reject
 try:d.prepare(a);raise AssertionError("stale data")
 except RuntimeError as e:assert str(e)=='recomputed'
print("PASS Chinese retry, preserved facts, group boundaries, verified 5.3 stem reuse and corruption rejection")

assert d.english_terms("车停在桥上","The car stopped on the bridge.")=="The car stopped on the bridge."
assert d.english_terms("剑桥和桥","Cambridge and the bridge")=="Cambridge and the bridge"
assert d.english_terms("在旧金山","In the old gold mountain")=="In San Francisco"
class Echo:
 def transcribe(self,*args,**kw):
  return [SimpleNamespace(text=kw.get("initial_prompt") or "They flew to Boston.")],None
assert d.translate_zh(Echo(),None,"他们坐飞机去了波士顿",5)=="They flew to Boston."
print("PASS long utterance prompt rejection and guarded place names")
