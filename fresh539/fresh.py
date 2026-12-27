from pathlib import Path
for n in ['App','Updater','PerformancePanel','DubbingUi53']:
 p=Path('source',n+'.cs')
 s=p.read_text(encoding='utf-8')
 if n in ('App','Updater'):
  a=s.index('  public const string Root=');b=s.index('  public static string Home=',a)
  s=s[:a]+r'''  public static readonly string BaseDir=File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"local-storage.flag"))?Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BEO_DATA"):@"D:\BEO_DATA";
  public static readonly string Volume=Path.GetPathRoot(BaseDir);
  public static readonly string Root=Path.Combine(BaseDir,"Cache537");
  public static readonly string Data=Path.Combine(BaseDir,"V15VoiceStudio");
'''+s[b:]
  s=s.replace('@"D:\\"','Volume').replace('new DriveInfo("D")','new DriveInfo(Volume)').replace('"Ổ D còn trống "', '"Ổ "+Volume+" còn trống "').replace('khỏi ổ D','khỏi ổ dữ liệu').replace('ổ D','ổ dữ liệu').replace('trên D','trên ổ dữ liệu').replace('sang D.','sang ổ dữ liệu.').replace('để tránh ghi cache lên ổ C','để bảo vệ dữ liệu')
  s=s.replace('  static void SelectData(){','''  static void SelectData(){
   if(!Directory.Exists(Data)&&!File.Exists(Path.Combine(Root,"data-folder.txt"))&&File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"fresh539.flag"))){
    Directory.CreateDirectory(Path.Combine(Data,"text_audio"));
   }''')
  s=s.replace('5.3.9.0','5.3.9.1')
 if n=='PerformancePanel':s=s.replace('trên ổ D','trên ổ dữ liệu')
 if n=='DubbingUi53':
  s=s.replace('async Task SetupDubbing53(){','async Task SetupDubbing53(bool cpuSetup=false){').replace('string install=SelectedDevice()=="cpu"?','string install=cpuSetup||SelectedDevice()=="cpu"?')
  a='  dubPage53=new TabPage('
  assert a in s
  s=s.replace(a,'''  Shown+=async(sender,evt)=>{
   var options=Environment.GetCommandLineArgs();
   if(!options.Contains("--fresh-dub")||Program.SafeMode)return;
   await Task.Yield();
   if(busy||IsDisposed)return;
   tabs.SelectedTab=dubPage53;
   if(!Dubbing53.Ready(dubHome53))await SetupDubbing53(!options.Contains("--fresh-cuda"));
   if(!Dubbing53.Ready(dubHome53))return;
   if(options.Contains("--fresh-qwen")&&!File.Exists(Path.Combine(dubHome53,"mt532","installed.txt"))){
    try{dubCancel53=false;SetBusy(true);StopBackgroundWarm();await DubWorker53("dubbing_worker.py","install-editor --home "+KokoroEngine.Q(dubHome53)+" --work "+KokoroEngine.Q(dubHome53));}
    catch(Exception err){DubError53(err);MessageBox.Show(this,err.Message,"Qwen");return;}
    finally{SetBusy(false);}
   }
   MessageBox.Show(this,"Đã chuẩn bị xong bộ lồng tiếng. Bạn có thể thêm video trong Auto Edit.","BÉO 5.3.9");
  };
'''+a,1)
 p.write_text(s,encoding='utf-8')
