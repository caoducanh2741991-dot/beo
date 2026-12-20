# Additional targeted preflight; the full Windows workflow remains mandatory.
from pathlib import Path
p=Path(__file__).with_name('windows.py')
prefix=p.read_text(encoding='utf-8').split("isolate('Kokoro')",1)[0]
assert "for name in ['Lite412QueueUiTests','Lite412UiTests','Unified50Tests']" in prefix
exec(compile(prefix+"\nif failures: raise RuntimeError(failures)\n",str(p),'exec'),{"__file__":str(p)})
