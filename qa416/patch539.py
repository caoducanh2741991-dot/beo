from pathlib import Path
for n in ('App','Updater','BeoBrand','Dubbing53','PerformancePanel','LongText'):
 p=Path('source')/(n+'.cs')
 s=p.read_text(encoding='utf-8').replace('5.3.8','5.3.9')
 if n=='App':
  assert '   StartStudio(args);' in s
  s=s.replace('   StartStudio(args);','   if(!SafeMode&&args.Length==0)Cleanup539.Startup();\n   StartStudio(args);')
 if n=='PerformancePanel':
  a='  folder.Controls.Add(Btn("Kiểm tra dung lượng cache"'
  assert a in s
  s=s.replace(a,'  folder.Controls.Add(Btn("Dọn cache và đặt lịch",(s,e)=>ShowCleanup539(),true));\n'+a)
  s+='\n'+Path('Cleanup539.cs').read_text(encoding='utf-8')
 if n=='LongText':
  start=s.index(' void Prune(){')
  end=s.index('\n',start)
  s=s[:start]+''' void Prune(){/* Explicit cleanup policy replaces the old unconditional size cap. */}'''+s[end:]
 p.write_text(s,encoding='utf-8')
