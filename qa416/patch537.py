from pathlib import Path
storage=Path('Storage537.cs').read_text(encoding='utf-8')
for n in ['App','Updater','BeoBrand','Dubbing53','PerformancePanel','Subtitles','Core','AnchoredVoice','TextTargetVoice']:
 p=Path('source')/(n+'.cs')
 s=p.read_text(encoding='utf-8').replace('5.3.6','5.3.7')
 def rep(a,b):
  global s
  assert a in s,a
  s=s.replace(a,b)
 if n in ['App','Updater']:
  main='public static void Main(string[] args){'
  rep(main,main+'\n  if(!BeoStorage.Cache537.Start('+('true' if n=='App' else 'false')+'))return;\n')
  s+='\n'+storage
 if n=='PerformancePanel':
  a='  var view=Sheet(pages,"Giao diện");'
  rep(a,'''  AddLabel(folder,"Ổ D · CACHE VÀ FILE TẠM",true);
  folder.Controls.Add(Btn("Mở cache trên ổ D",(s,e)=>Process.Start("explorer.exe",KokoroEngine.Q(BeoStorage.Cache537.Root))));
  folder.Controls.Add(Btn("Kiểm tra đường dẫn lưu trữ",(s,e)=>{try{MessageBox.Show(this,BeoStorage.Cache537.Report(),"BÉO · Bộ nhớ");}catch(Exception ex){MessageBox.Show(this,ex.Message);}}));
'''+a)
 if n=='Subtitles':
  rep('import os,runpy,sys;sys.path.insert','import os,runpy,sys;sys.pycache_prefix=os.environ.get(\'PYTHONPYCACHEPREFIX\',sys.pycache_prefix);sys.path.insert')
 if n in ['Core','AnchoredVoice','TextTargetVoice']:
  rep('Path.Combine(parent,".v15_', 'Path.Combine(Path.GetTempPath(),".v15_')
 if n=='Core':
  rep('temp=Path.Combine(Root,leaf);','temp=Path.Combine(Path.GetTempPath(),leaf);')
  rep('a+"--output-filename="+leaf+" "','a+"--output-filename="+Q(temp)+" "')
 if n=='Dubbing53':
  rep('Path.ChangeExtension(Output,".partial.mp4")','Path.ChangeExtension(Voice,".partial.mp4"),Path.ChangeExtension(Output,".partial.mp4")')
 p.write_text(s,encoding='utf-8')
for n in ('edit536','dubbing_worker'):
 p=Path('source/dub')/(n+'.py')
 if not p.exists():continue
 s=p.read_text(encoding='utf-8')
 if n=='edit536':
  rep("part=out.with_suffix('.partial.mp4')","part=voice.resolve().with_suffix('.partial.mp4')")
  rep('os.rename(part,out)','from publish537 import publish\n            publish(part,out)')
 elif 'partial=out.with_name(out.stem+".partial.mp4")' in s:
  rep('partial=out.with_name(out.stem+".partial.mp4")','partial=voice.resolve().with_suffix(".partial.mp4")')
  rep('os.rename(partial,out)','from publish537 import publish\n        publish(partial,out)')
 p.write_text(s,encoding='utf-8')
