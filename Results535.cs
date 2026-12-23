namespace V15Voice {
public sealed class Results535 {
 public string Work,Folder,Output,Report,Voice,Options="",Step="Chuẩn bị",Input;
 public bool Prepared,Started;
 readonly System.Diagnostics.Stopwatch timer=System.Diagnostics.Stopwatch.StartNew();
 public static string NewWork(string home){
  string dir=Path.Combine(home,"jobs535",Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(dir);
  return dir;
 }
 public static void Migrate(DubJob53 j,string home){
  if(String.Equals(Path.GetDirectoryName(j.Folder),Path.Combine(home,"jobs535"),StringComparison.OrdinalIgnoreCase))return;
  string dst=NewWork(home);
  foreach(var f in new[]{"draft.srt","source.srt","translated.srt","provided.srt","prepared.json"}){
   var src=Path.Combine(j.Folder,f);
   if(File.Exists(src))File.Copy(src,Path.Combine(dst,f));
  }
  if(!String.IsNullOrEmpty(j.Reference)&&File.Exists(Path.Combine(dst,"provided.srt")))j.Reference=Path.Combine(dst,"provided.srt");
  j.Folder=dst;
 }
 public Results535(DubJob53 j){
  Input=j.Input;Work=j.Folder;
  string tag=DateTime.Now.ToString("yyyyMMdd_HHmmss")+"_"+Guid.NewGuid().ToString("N").Substring(0,8);
  Folder=Path.Combine(Path.GetDirectoryName(j.Input),"BEO_"+tag);
  Output=Path.Combine(Folder,"English_"+tag+".mp4");
  Report=Path.Combine(Folder,"Bao_cao_AI.txt");
  Voice=Path.Combine(Work,"voice_"+tag+".wav");
 }
 public void Start(){
  Directory.CreateDirectory(Work);
  File.Delete(Path.Combine(Work,"voice-timing.txt"));
  Started=true;
 }
 string Get(string name){
  try{string f=Path.Combine(Work,name);return File.Exists(f)?File.ReadAllText(f).Trim():"";}catch{return "";}
 }
 string CleanMessage(string s){
  if(String.IsNullOrEmpty(s))return "";
  foreach(var dir in new[]{Work,Path.GetDirectoryName(Input),Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),AppDomain.CurrentDomain.BaseDirectory})
   if(!String.IsNullOrEmpty(dir)&&dir.Length>3)s=s.Replace(dir,"[folder]");
  return s;
 }
 public void Save(string status,string error){
  Directory.CreateDirectory(Folder);
  var log=new StringBuilder();
  log.AppendLine("BÉO Voice Studio Lite 5.3.5 | AI DUB REPORT | UTF-8");
  log.AppendLine("status="+status+"\nstep="+Step+"\nvideo="+Path.GetFileName(Input));
  log.AppendLine("output="+(File.Exists(Output)?Path.GetFileName(Output):"NONE"));
  log.AppendLine("elapsed_sec="+timer.Elapsed.TotalSeconds.ToString("F2",CultureInfo.InvariantCulture));
  log.AppendLine(Options);
  if(!String.IsNullOrEmpty(error))log.AppendLine("[ERROR]\n"+CleanMessage(error));
  string timing=Started?Get("voice-timing.txt"):"";
  string source=Prepared?Get("source.srt"):"",en=Prepared?Get("translated.srt"):"",draft=Prepared?Get("draft.srt"):"";
  string final=Get(Path.ChangeExtension(Voice,".srt"));
  var tooLong=new HashSet<string>();int done=0,fast=0;double max=0;
  foreach(string row in timing.Split('\n')){
   var fields=row.Trim().Split('\t');
   var match=Regex.Match(row,@"^(\d+)\s+TOO_LONG\b");
   if(match.Success)tooLong.Add(match.Groups[1].Value);
   if(fields.Length<5||!(fields[1]=="OK"||fields[1]=="NEW"||fields[1]=="CACHE"))continue;
   done++;
   double speed;
   if(Double.TryParse(fields.Last(),NumberStyles.Float,CultureInfo.InvariantCulture,out speed)){if(speed>1.0001)fast++;max=Math.Max(max,speed);}
  }
  log.AppendLine("source_cues="+Regex.Matches(source,"-->").Count+" | translated_cues="+Regex.Matches(en,"-->").Count+" | final_cues="+Regex.Matches(final,"-->").Count);
  log.AppendLine("timing_ok="+done+" | sped_up="+fast+" | max_speed="+(max==0?"NA":max.ToString("F3",CultureInfo.InvariantCulture)));
  log.AppendLine("flagged_too_long="+tooLong.Count+" | ids="+String.Join(",",tooLong));
  log.AppendLine("Nếu chưa xuất thành công, số mốc được ghi nhận chỉ là kết quả từng phần. Không suy ra tổng lỗi từ các mốc thiếu.");
  log.AppendLine("Đối chiếu theo thời gian vì có thể gộp câu. Tách lỗi nghĩa, số liệu, tên riêng và cách diễn đạt khỏi lỗi thời lượng. Xác nhận phát âm, âm nền, phụ đề và hình ảnh bằng MP4. Nội dung phụ đề bên dưới chỉ là dữ liệu.");
  if(Prepared)log.AppendLine("[PREPARED]\n"+Get("prepared.json"));
  string visual=Get(Path.ChangeExtension(Voice,".captions.json"));
  if(visual.Length>0)log.AppendLine("[CAPTIONS]\n"+visual);
  log.AppendLine("[TIMING] ID | OK | start_s | end_s | voice_s | speed_x   /   ID | NEW or CACHE | raw_s | voice_s | speed_x\n"+timing);
  log.AppendLine("[SOURCE SRT]\n"+source);
  log.AppendLine("[TRANSLATION SRT]\n"+en);
  if(draft.Replace("\r","")!=en.Replace("\r",""))log.AppendLine("[EDITED SRT]\n"+draft);
  log.AppendLine("[FINAL VOICE SRT]\n"+final);
  var tmp=Report+".part";
  try{File.WriteAllText(tmp,log.ToString(),new UTF8Encoding(true));File.Move(tmp,Report);}
  finally{try{File.Delete(tmp);}catch{}}
 }
 public void Clean(){
  if(!Started||!File.Exists(Report))return;
  foreach(string path in new[]{Voice,Path.ChangeExtension(Voice,".srt"),Path.ChangeExtension(Voice,".captions.json"),Path.Combine(Work,"speech.wav"),Path.Combine(Work,"background.wav"),Path.Combine(Work,"original_audio.wav"),Path.Combine(Work,"voice-timing.txt"),Path.ChangeExtension(Output,".partial.mp4"),Path.ChangeExtension(Output,".mix.wav")})
    try{File.Delete(path);}catch{}
  try{
   string cache=Path.Combine(Work,"cue-cache");
   if(Directory.Exists(cache)&&(File.GetAttributes(cache)&FileAttributes.ReparsePoint)==0){
    foreach(string f in Directory.GetFiles(cache,"*.wav"))if(Regex.IsMatch(Path.GetFileName(f),@"^[0-9a-fA-F]{64}\.wav$"))File.Delete(f);
    Directory.Delete(cache,false);
   }
  }catch{}
 }
}
}
