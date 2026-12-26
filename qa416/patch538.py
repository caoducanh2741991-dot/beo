from pathlib import Path
root=Path("source")
for name in ['App','Updater','BeoBrand','Dubbing53','AudioRepair','Core','ExternalSpeech','RenderCheckpoint','RenderReuse','Vietnamese','VoiceReports','VoicevoxHost','WorkflowReports','ProjectState']:
 p=root/(name+'.cs')
 s=p.read_text(encoding='utf-8').replace("5.3.7","5.3.8")
 a='Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"V15VoiceStudio"'
 s=s.replace(a+',','BeoStorage.Cache537.Home,').replace('stateDir=Path.Combine('+a+');','stateDir=BeoStorage.Cache537.Home;')
 if name=='ProjectState':
  assert 'return XElement.Load(reader);' in s
  s=s.replace('return XElement.Load(reader);','return Remap538(XElement.Load(reader));')
  s=s.replace('public static class StateFiles {','''public static class StateFiles {
 static XElement Remap538(XElement data){
  string src=BeoStorage.Cache537.State;
  foreach(var element in data.DescendantsAndSelf()){
   foreach(var attr in element.Attributes()){
    if(attr.Value.StartsWith(src+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))attr.Value=BeoStorage.Cache537.Home+attr.Value.Substring(src.Length);
   }
  }
  return data;
 }''')
 if name in ['App','Updater']:
  s=s.replace('if(!BeoStorage.Cache537.Start(false))return;','try{BeoStorage.Cache537.Configure();}catch(IOException){}catch(UnauthorizedAccessException){}')
  s=s.replace('  public static string State {',r'''  public static string Home=Data;
  public static bool ValidHome(string path){
   try{
    if(String.IsNullOrWhiteSpace(path)||!path.StartsWith(@"D:\",StringComparison.OrdinalIgnoreCase)||!Directory.Exists(path))return false;
    if(!Physical(path).StartsWith(@"D:\",StringComparison.OrdinalIgnoreCase))return false;
    foreach(var part in new[]{"dubbing","subtitles","text_audio","voicevox","vietnamese_pack","stage-checkpoints","source","reports"})
     if(Directory.Exists(Path.Combine(path,part)))return true;
    return File.Exists(Path.Combine(path,"session.xml"));
   }catch{return false;}
  }
  static void SelectData(){
   var file=Path.Combine(Root,"data-folder.txt");
   string path=Data;
   if(!ValidHome(path)&&File.Exists(file))path=File.ReadAllText(file).Trim();
   if(!ValidHome(path)){
    using(var dlg=new System.Windows.Forms.FolderBrowserDialog()){
     dlg.Description="Chọn thư mục dữ liệu BÉO đã sao chép trên D (chứa dubbing, text_audio hoặc voicevox). Không chọn thư mục trống.";
     dlg.ShowNewFolderButton=false;dlg.SelectedPath=@"D:\";
     if(dlg.ShowDialog()!=System.Windows.Forms.DialogResult.OK||!ValidHome(dlg.SelectedPath))throw new IOException("Chưa chọn được thư mục dữ liệu BÉO trên D. Kiểm tra "+Data);
     path=dlg.SelectedPath;File.WriteAllText(file,path);
    }
   }
   Home=path;
  }
  public static string State {''')
  s=s.replace('if(state)CheckState(State,Data);Configure();return true;', 'Configure();if(state)SelectData();return true;')
  s=s.replace('   CheckState(State,Data);','   if(!ValidHome(Home))throw new IOException("Không mở được "+Home);').replace('"+Physical(State));','"+Physical(Home));')
 p.write_text(s,encoding='utf-8')
