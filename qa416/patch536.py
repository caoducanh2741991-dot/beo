from pathlib import Path
for name in ['App','Updater','BeoBrand','Dubbing53','DubbingUi53']:
 p=Path('source')/(name+'.cs')
 s=p.read_text(encoding='utf-8').replace('5.3.5','5.3.6')
 def sub(a,b):
  global s
  assert a in s,a
  s=s.replace(a,b,1)
 if name=='App':sub('MergeWorkspace50();BuildBeoNavigation();','MergeWorkspace50();BuildAuto536();BuildBeoNavigation();')
 if name=='DubbingUi53':
  sub('Task RunDub53(bool export,bool all)','Task RunDub53(bool export,bool all,DubJob53 editJob=null)')
  sub('SaveDubDraft53();if(dubEditing53==null){dubStatus53','SaveDubDraft53();if(editJob==null&&dubEditing53==null){dubStatus53')
  sub('var vp=dubVoice53.SelectedItem','var vp=(editJob==null?dubVoice53:av536).SelectedItem')
  sub('var chosen=all?', 'var chosen=editJob!=null?new List<DubJob53>{editJob}:all?')
  sub('bool editor=dubEditor532.Checked','''if(editJob!=null){lang="zh";m="translate";track=0;volume=Num536("bg")/100.0;fit=true;bg=Num536("sound")==0?"separate":"mute";fresh=false;}
  bool editor=(editJob==null?dubEditor532.Checked:On536("rewrite"))''')
  sub('string key=(local?', 'bool rewrite=editJob!=null&&local;string key=(rewrite?"spoken|":"")+(local?')
  sub('string prepare="prepare"+common','string prepare="prepare"+common+(rewrite?" --rewrite":"")')
  sub('result.Step="Ghép hình và tiếng";','if(editJob!=null)visual=" --edit "+KokoroEngine.Q(Path536(j));result.Step="Ghép hình và tiếng";')
  s+='\n'+Path('Auto536.cs').read_text(encoding='utf-8')
 p.write_text(s,encoding='utf-8')
