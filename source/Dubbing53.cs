using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Text.RegularExpressions;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Globalization;
using System.Collections.Generic;
using System.Runtime.Serialization;
namespace V15Voice {
 [DataContract] public sealed class DubInfo53 {
  [DataMember] public double duration;
 }
 [DataContract] public sealed class DubPrepared53 {
  [DataMember] public DubInfo53 info;
  [DataMember] public string language,separation_device,separation_model,asr_device;
 }
 public sealed class DubJob53 {
  public string Input="",Folder="",State="Chờ",Output="",Error="",Reference="";
  public string PrepareKey="";
 }
 public static class Dubbing53 {
  public const string Version="dub53-1";
  const string PythonUrl="https://www.python.org/ftp/python/3.12.10/python-3.12.10-embed-amd64.zip";
  const string PythonSha="4acbed6dd1c744b0376e3b1cf57ce906f9dc9e95e68824584c8099a63025a3c3";
  public static string Python(string home){return Path.Combine(home,"runtime","python.exe");}
  public static bool Ready(string home){return File.Exists(Python(home))&&File.Exists(Path.Combine(home,"ready.json"));}
  public static void Bootstrap(string home,Func<bool> cancel,Action<int,string> notify){
   if(cancel())throw new OperationCanceledException();
   var runtime=Path.Combine(home,"runtime");Directory.CreateDirectory(runtime);
   var archive=Path.Combine(home,"python-embed.zip");
   notify(1,"Đang kiểm tra bộ Python riêng…");
   if(!File.Exists(Path.Combine(runtime,"bootstrap.ready"))||!File.Exists(Python(home))||!File.Exists(Path.Combine(runtime,"python312.zip"))){
    if(!File.Exists(archive)||!String.Equals(StateFiles.Hash(archive),PythonSha,StringComparison.OrdinalIgnoreCase)){
     var part=archive+".part";try {
      var local=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads",Path.GetFileName(new Uri(PythonUrl).LocalPath));
      if(File.Exists(local)&&String.Equals(StateFiles.Hash(local),PythonSha,StringComparison.OrdinalIgnoreCase)){
       File.Copy(local,part,true);
      }else{
      notify(2,"Đang kết nối python.org qua HTTPS…");
      var prior=ServicePointManager.SecurityProtocol;
      try{
      if((int)prior!=0)ServicePointManager.SecurityProtocol=prior|SecurityProtocolType.Tls12;
      var req=(HttpWebRequest)WebRequest.Create(PythonUrl);req.Timeout=40000;req.ReadWriteTimeout=30000;
      using(var response=req.GetResponse())using(var src=response.GetResponseStream())using(var dst=File.Create(part)){
       var buf=new byte[65536];int n;long sum=0,last=-1;while((n=src.Read(buf,0,buf.Length))>0){if(cancel())throw new OperationCanceledException();dst.Write(buf,0,n);sum+=n;if(sum>32*1024*1024)throw new IOException("Gói Python vượt giới hạn.");if(sum/1048576!=last){last=sum/1048576;notify(3,"Tải Python riêng · "+last+" MB");}}
      }
      }catch(WebException ex){
       string curl=Path.Combine(Environment.SystemDirectory,"curl.exe");
       string help="Không tải được Python. Tải "+PythonUrl+" vào Downloads, giữ nguyên ZIP rồi bấm Cài lại. "+ex.Message;
       if(!File.Exists(curl))throw new IOException(help,ex);
       notify(2,"Thử tải bằng curl của Windows qua HTTPS…");
       var options=new System.Diagnostics.ProcessStartInfo(curl,"-q --fail --silent --proto =https --tlsv1.2 --connect-timeout 15 --max-time 150 --max-filesize 33554432 --output "+KokoroEngine.Q(part)+" "+PythonUrl){UseShellExecute=false,CreateNoWindow=true};
       using(var process=System.Diagnostics.Process.Start(options)){
        while(!process.WaitForExit(250))if(cancel()){try{process.Kill();process.WaitForExit(3000);}catch{}throw new OperationCanceledException();}
        if(process.ExitCode!=0)throw new IOException(help,ex);
       }
      }finally{ServicePointManager.SecurityProtocol=prior;}
      }
      if(!String.Equals(StateFiles.Hash(part),PythonSha,StringComparison.OrdinalIgnoreCase))throw new IOException("Sai SHA256 bộ Python.");
      if(File.Exists(archive))File.Delete(archive);File.Move(part,archive);
     }finally{if(File.Exists(part))File.Delete(part);}
    }
    using(var z=ZipFile.OpenRead(archive)){foreach(var item in z.Entries){if(cancel())throw new OperationCanceledException();if(String.IsNullOrEmpty(item.Name))continue;if(item.FullName!=item.Name)throw new IOException("Đường dẫn Python bất thường.");item.ExtractToFile(Path.Combine(runtime,item.Name),true);}}
   }
   Directory.CreateDirectory(Path.Combine(runtime,"Lib","site-packages"));
   File.WriteAllText(Path.Combine(runtime,"python312._pth"),"python312.zip\r\n.\r\nLib\r\nLib/site-packages\r\nimport site\r\n",new UTF8Encoding(false));
   File.WriteAllText(Path.Combine(runtime,"bootstrap.ready"),Version);
  }
  public static DubPrepared53 LoadPrepared(string folder){
   var d=LocalAi.Parse<DubPrepared53>(File.ReadAllText(Path.Combine(folder,"prepared.json")));
   if(d==null||d.info==null||d.info.duration<.2||d.info.duration>1800||Double.IsNaN(d.info.duration)||Double.IsInfinity(d.info.duration))throw new IOException("Mốc video không hợp lệ.");return d;
  }
  public static List<Cue> ReadSrt(string text,double duration){
   var c=Scripts.ParseSrt(text);if(c.Last().End>duration+.0005)throw new IOException("SRT vượt thời lượng video.");
   if(c.Any(x=>SpeakerScript.Role(x)=="B"))throw new IOException("5.3 dùng một giọng kể chuyện.");
   return c;
  }
  static string HashText(string s){using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(s))).Replace("-","");}
  static string Fingerprint(KokoroEngine e){
   var files=new[]{Path.Combine(e.Root,"model","model.onnx"),Path.Combine(e.Root,"model","voices.bin"),Path.Combine(e.Root,"source","nicole417.bin"),e.Executable};
   return String.Join("|",files.Select(p=>File.Exists(p)?StateFiles.Hash(p):"missing"))+"|"+e.Speaker+"|"+e.ModelFolder+"|"+e.Kind+"|"+e.DeviceMode+"|"+e.Threads+"|"+Version+"|"+typeof(Dubbing53).Assembly.GetName().Version;
  }
  public static List<Cue> Plan(List<Cue> input,bool adaptive){
   if(!adaptive)return input;
   var result=new List<Cue>();
   foreach(var x in input){
    var prev=result.LastOrDefault();
    if(prev!=null && x.Start-prev.End<=.12 && x.End-prev.Start<=5.8 &&
       (x.Duration<1.50||prev.Duration<1.50) && prev.Text.Length+x.Text.Length<320){
     prev.Text+=" "+x.Text;prev.End=x.End;
    }else result.Add(new Cue{Id=result.Count+1,Text=x.Text,Start=x.Start,End=x.End});
   }
   return result;
  }
  static string Shorten(string text){
   string[] pairs={"in order to","to","due to the fact that","because","at this point in time","now","a large number of","many","does not","doesn't","did not","didn't","will not","won't","cannot","can't","it is","it's","he is","he's","she is","she's","they are","they're","there is","there's"};
   for(int i=0;i<pairs.Length;i+=2){
    string replacement=pairs[i+1];
    text=Regex.Replace(text,@"\b"+pairs[i]+@"\b",m=>Char.IsUpper(m.Value[0])?Char.ToUpperInvariant(replacement[0])+replacement.Substring(1):replacement,RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
   }
   return text;
  }
  public static void Stage532(List<Cue> cues,KokoroEngine engine,string temp,string cache,bool fresh,Action<int,string> notify){
    Scripts.Validate(cues);
    Directory.CreateDirectory(temp);
    File.WriteAllText(Path.Combine(temp,"plan.srt"),Scripts.ToSrt(cues),new UTF8Encoding(false));
    engine.CheckFiles();engine.BypassAudioCache=true;
    string fp=fresh?"":Fingerprint(engine);if(!fresh)Directory.CreateDirectory(cache);

     foreach(var c in cues){
      if(engine.Cancelled)throw new OperationCanceledException();
      notify(66+Math.Min(12,12*c.Id/cues.Count),"Tạo giọng "+c.Id+"/"+cues.Count);
      string file=Path.Combine(temp,"speech.wav");Wave natural=null;string saved=fresh?null:Path.Combine(cache,HashText(fp+"|"+c.Text)+".wav");
      if(!fresh&&File.Exists(saved))try{natural=Wave.Read(saved);if(natural.Samples.Length<10||natural.Rate!=24000)natural=null;}catch{natural=null;}
      bool hit=natural!=null;
      if(natural==null){natural=engine.Generate(c.Text,1,file).TrimEdges().Resample(24000);if(!fresh){string partial=saved+".new";natural.Write(partial);if(File.Exists(saved))File.Delete(saved);File.Move(partial,saved);}}

      natural.Write(Path.Combine(temp,c.Id.ToString(CultureInfo.InvariantCulture)+".wav"));
     }
  }
  public static void Render(List<Cue> cues,double duration,KokoroEngine engine,string output,string cache,bool fresh,Action<int,string> notify,bool adaptive=false,bool automaticText=false){
   Scripts.Validate(cues);if(cues.Last().End>duration+.0005||duration>1800)throw new IOException("Mốc SRT vượt video.");
   string temp=Path.Combine(Path.GetDirectoryName(output),".dub-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temp);
   string raw=Path.Combine(temp,"voice.wav");var bad=new List<string>();var report=new List<string>();
   try{
    engine.CheckFiles();engine.BypassAudioCache=true;
    string fp=fresh?"":Fingerprint(engine);if(!fresh)Directory.CreateDirectory(cache);
    using(var writer=new StreamingWave(raw,24000)){
     foreach(var c in cues){
      if(engine.Cancelled)throw new OperationCanceledException();
      notify(66+Math.Min(22,22*c.Id/cues.Count),"Tạo giọng "+c.Id+"/"+cues.Count);
      string file=Path.Combine(temp,"speech.wav");Wave natural=null;string saved=fresh?null:Path.Combine(cache,HashText(fp+"|"+c.Text)+".wav");
      if(!fresh&&File.Exists(saved))try{natural=Wave.Read(saved);if(natural.Samples.Length<10||natural.Rate!=24000)natural=null;}catch{natural=null;}
      bool hit=natural!=null;
      if(natural==null){natural=engine.Generate(c.Text,1,file).TrimEdges().Resample(24000);if(!fresh){string partial=saved+".new";natural.Write(partial);if(File.Exists(saved))File.Delete(saved);File.Move(partial,saved);}}
      double oldEnd=c.End;
      if(adaptive&&natural.Duration>c.Duration-.01){
       double limit=c.Id<cues.Count?cues[c.Id].Start-.10:duration;
       double extra=Math.Min(.55,Math.Min(limit-c.End,natural.Duration+.02-c.Duration));
       if(extra>.001)c.End+=Math.Floor(extra*1000)/1000;
      }
      if(adaptive&&automaticText&&natural.Duration>(c.Duration-.01)*1.12){
       string shorter=Shorten(c.Text);
       if(shorter!=c.Text){
        var candidate=engine.Generate(shorter,1,file).TrimEdges().Resample(24000);
        if(candidate.Duration<natural.Duration){natural=candidate;c.Text=shorter;hit=false;report.Add("Rút gọn "+c.Id+" · "+shorter);}
       }
      }
      if(c.End>oldEnd)report.Add("Dùng khoảng nghỉ "+c.Id+" · "+(c.End-oldEnd).ToString("0.000",CultureInfo.InvariantCulture)+"s");
      var wave=natural;double ratio=1,available=c.Duration-.01;
      if(wave.Duration>available&&available>0){
       ratio=Math.Min(1.15,Math.Max(1,wave.Duration/available*1.025));wave=Tempo.Change(wave,ratio,engine.Root,temp,()=>engine.Cancelled);
      }
      for(int retry=0;adaptive&&retry<2&&wave.Duration>available&&ratio<1.25;retry++){
       ratio=Math.Min(1.25,ratio*wave.Duration/available*1.025);
       wave=Tempo.Change(natural,ratio,engine.Root,temp,()=>engine.Cancelled);
      }
      if(wave.Duration>available){
       bad.Add("Đoạn "+c.Id+" ("+TimeSpan.FromSeconds(c.Start).ToString(@"hh\:mm\:ss\.fff")+") · "+c.Text+" · "+wave.Duration.ToString("0.00")+"s / "+c.Duration.ToString("0.00")+"s. Rút gọn lời hoặc sửa mốc.");
       report.Add(c.Id+"\tTOO_LONG\t"+c.Text);continue;
      }
      writer.At(c.Start,wave);
      report.Add(c.Id+"\t"+(hit?"CACHE":"NEW")+"\t"+natural.Duration.ToString("F3",CultureInfo.InvariantCulture)+"\t"+wave.Duration.ToString("F3",CultureInfo.InvariantCulture)+"\t"+ratio.ToString("F3",CultureInfo.InvariantCulture));
     }
     if(bad.Count==0)writer.Finish(duration);
    }
    File.WriteAllLines(Path.Combine(Path.GetDirectoryName(output),"voice-timing.txt"),report.Concat(bad),new UTF8Encoding(false));
    if(bad.Count>0)throw new IOException("Có "+bad.Count+" đoạn không vừa; chưa xuất MP4. "+bad[0]);
    if(engine.Cancelled)throw new OperationCanceledException();
    if(File.Exists(output))throw new IOException("WAV kết quả đã tồn tại.");
    File.Move(raw,output);
   }finally{try{Directory.Delete(temp,true);}catch{}}
  }
 }
}
