from pathlib import Path
for name in ['App','Updater','BeoBrand','Dubbing53','DubbingUi53']:
 p=Path('source')/(name+'.cs')
 s=p.read_text(encoding='utf8').replace('5.3.4','5.3.5')
 if name=='Dubbing53':
  s=s.replace('public string PrepareKey=""','public string Report535="",PrepareKey=""')
  i=s.index('    string fp=',s.index('public static void Stage532'));j=s.index('  public static void Render(',i)
  s=s[:i]+'''    var generated=new Dictionary<string,string>();
    foreach(var c in cues){
      if(engine.Cancelled)throw new OperationCanceledException();
      notify(66+Math.Min(12,12*c.Id/cues.Count),"Tạo giọng "+c.Id+"/"+cues.Count);
      string dest=Path.Combine(temp,c.Id.ToString(CultureInfo.InvariantCulture)+".wav"),prior;
      if(!fresh&&generated.TryGetValue(c.Text,out prior)){File.Copy(prior,dest);continue;}
      var wave=engine.Generate(c.Text,1,Path.Combine(temp,"speech.wav")).TrimEdges().Resample(24000);
      wave.Write(dest);generated[c.Text]=dest;
    }
  }
'''+s[j:]
  s+='\\n'.replace('\\n','\n')+Path("Results535.cs").read_text(encoding='utf8')
 if name=='DubbingUi53':
  i=s.index('var folder=Path.Combine(Path.GetDirectoryName(input)');j=s.index('dubQueue53.Add(',i)
  s=s[:i]+'var folder=Results535.NewWork(dubHome53);'+s[j:]
  s=s.replace('string f=Path.Combine(dubEditing53.Folder,"dub-error.txt");','string f=dubEditing53.Report535;if(!File.Exists(f))f=Path.Combine(dubEditing53.Folder,"dub-error.txt");')
  s=s.replace('new XAttribute("input",j.Input)','new XAttribute("report535",j.Report535),new XAttribute("input",j.Input)')
  s=s.replace('Input=StateFiles.S(row,"input")','Report535=StateFiles.S(row,"report535")??"",Input=StateFiles.S(row,"input")')
  s=s.replace('   try{\n    await Task.Run(()=>{KokoroSession.Reset();VoicevoxHost.Stop();});','''   Results535 result=null;
   try{
    Results535.Migrate(j,dubHome53);
    result=new Results535(j);
    result.Options="voice="+vp.Name+" | speaker="+vp.Speaker+" | language="+lang+" | mode="+m+" | bg="+bg+" | volume_pct="+(int)Math.Round(volume*100)+" | track="+(track+1)+" | device="+dev+" | adaptive="+fit+" | fresh="+fresh;
    result.Start();
    await Task.Run(()=>{KokoroSession.Reset();VoicevoxHost.Stop();});''')
  assert 'result.Start()' in s
  s=s.replace('    string key=(local?', '''    result.Options+=" | qwen="+local+" | imported_srt="+(!String.IsNullOrEmpty(j.Reference));
    result.Step="Chuẩn bị âm thanh, nhận dạng và dịch";
    string key=(local?''')
  s=s.replace('    string after=File.ReadAllText(manifest);','    result.Prepared=true;result.Step="Kiểm tra phụ đề";string after=File.ReadAllText(manifest);')
  i=s.index('     string output=Path.Combine(j.Folder,"English_');j=s.index('     string srt=',i)
  s=s[:i]+'''     string output=result.Output,voice=result.Voice;
     result.Step="Tạo giọng";
'''+s[j:]
  s=s.replace('if(fit)await DubWorker53("dubbing_worker.py","fit"', 'result.Step="Căn thời lượng";if(fit)await DubWorker53("dubbing_worker.py","fit"')
  s=s.replace('     await DubWorker53("dubbing_worker.py","mux"', '''     result.Step="Ghép hình và tiếng";result.Options+=" | visual="+visual;
     Directory.CreateDirectory(result.Folder);
     await DubWorker53("dubbing_worker.py","mux"''')
  s=s.replace('j.Output=output;j.State="Xong";File.Delete(Path.Combine(j.Folder,"dub-error.txt"));','''j.Output=output;result.Step="Đã xuất MP4";result.Save("OK","");j.Report535=result.Report;j.State="Xong";''')
  i=s.index('   }catch(OperationCanceledException){j.State="Đã dừng"');j=s.index('  }}finally{SetBusy(false)',i)
  s=s[:i]+'''   }catch(OperationCanceledException){j.State="Đã dừng";break;}
   catch(Exception ex){
    j.State="Lỗi";j.Error=ex.Message.Split('\\n')[0];
    try{
     if(result==null)result=new Results535(j);
     if(!File.Exists(result.Report))result.Save("FAILED",ex.ToString());
     j.Report535=result.Report;
    }catch(Exception err){j.Report535="";DubError53(err);}
    DubError53(ex);
   }
   finally{if(result!=null&&export)result.Clean();RefreshDub53();SaveDub53();}
'''+s[j:]
 p.write_text(s,encoding="utf8")
p=Path('source/DubbingUi53.cs')
s=p.read_text(encoding='utf8').replace('string srt=Path.ChangeExtension(output,".srt");','string srt=Path.ChangeExtension(voice,".srt");')
s=s.replace('}catch(OperationCanceledException){j.State="Đã dừng";break;}', '''}catch(OperationCanceledException){j.State="Đã dừng";try{if(result!=null&&export){result.Save("CANCELLED","Người dùng đã dừng tác vụ.");j.Report535=result.Report;}}catch(Exception stopError){DubError53(stopError);}break;}''')
s=s.replace('if(result!=null&&export)result.Clean();','if(result!=null)result.Clean();')
p.write_text(s,encoding='utf8')
