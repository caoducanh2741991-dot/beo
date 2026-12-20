using System;using System.IO;using System.Text;using System.Text.RegularExpressions;using System.Diagnostics;using System.Globalization;
namespace V15Voice {
public static class AudioProcess {
 public static string Run(string root,string args,Func<bool> cancel,int timeout=120000){
  if(cancel())throw new OperationCanceledException();string log="";var gate=new object();
  var si=new ProcessStartInfo(Tempo.Executable(root),"-nostdin -hide_banner -nostats "+args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true};
  using(var p=new Process{StartInfo=si}){p.ErrorDataReceived+=(s,e)=>{if(e.Data!=null)lock(gate){log+=e.Data+"\n";if(log.Length>262144)log=log.Substring(log.Length-262144);}};p.OutputDataReceived+=(s,e)=>{if(e.Data!=null)lock(gate){log+=e.Data+"\n";if(log.Length>262144)log=log.Substring(log.Length-262144);}};
   p.Start();p.BeginErrorReadLine();p.BeginOutputReadLine();var clock=Stopwatch.StartNew();
   while(!p.WaitForExit(100)){if(cancel()||clock.ElapsedMilliseconds>timeout){try{p.Kill();p.WaitForExit(2000);}catch{}if(cancel())throw new OperationCanceledException();throw new TimeoutException("Xử lý âm thanh quá thời gian cho phép.");}}
   p.WaitForExit();if(cancel())throw new OperationCanceledException();if(p.ExitCode!=0){var ex=new IOException("Không xử lý được âm thanh: "+log.Substring(Math.Max(0,log.Length-2500)));ex.Data["ProcessExitCode"]=p.ExitCode;ex.Data["Process"]=si.FileName;ex.Data["CapturedOutput"]=log;throw ex;}return log;
  }
 }
}
public sealed class LoudnessStats {
 public double Integrated,TruePeak,Range,Threshold,Offset;
 static double Number(string log,string name){var m=Regex.Match(log,"\\\""+name+"\\\"\\s*:\\s*\\\"([^\\\"]+)\\\"");if(!m.Success)throw new IOException("Thiếu kết quả đo âm lượng: "+name);string s=m.Groups[1].Value;if(s=="-inf")return Double.NegativeInfinity;if(s=="inf")return Double.PositiveInfinity;double v;if(!Double.TryParse(s,NumberStyles.Float,CultureInfo.InvariantCulture,out v)||Double.IsNaN(v))throw new IOException("Kết quả đo âm lượng không hợp lệ: "+name);return v;}
 public static LoudnessStats Parse(string log){int i=log.LastIndexOf('{');if(i<0)throw new IOException("Không nhận được kết quả đo âm lượng.");log=log.Substring(i);return new LoudnessStats{Integrated=Number(log,"input_i"),TruePeak=Number(log,"input_tp"),Range=Number(log,"input_lra"),Threshold=Number(log,"input_thresh"),Offset=Number(log,"target_offset")};}
}
public static class FinalAudio {
 static string N(double x){return x.ToString("0.000000",CultureInfo.InvariantCulture);}
 public static void Validate(RenderOptions o){if(Double.IsNaN(o.TargetLufs)||Double.IsInfinity(o.TargetLufs)||o.TargetLufs< -24||o.TargetLufs> -14)throw new Exception("Âm lượng đích cần nằm trong -24 đến -14 LUFS.");}
 public static LoudnessStats Measure(string root,string input,Func<bool> cancel,int timeout=120000,double target=-18){return LoudnessStats.Parse(AudioProcess.Run(root,"-i "+KokoroEngine.Q(input)+" -af loudnorm=I="+N(target)+":TP=-1:LRA=11:print_format=json -f null -",cancel,timeout));}
 public static long PcmFrames(string path){long offset;return PcmLayout(path,out offset);}
 static long PcmLayout(string path,out long offset){offset=0;using(var f=new BinaryReader(File.OpenRead(path))){if(new string(f.ReadChars(4))!="RIFF")throw new IOException("WAV không có RIFF.");f.ReadUInt32();if(new string(f.ReadChars(4))!="WAVE")throw new IOException("WAV không hợp lệ.");bool format=false;while(f.BaseStream.Position+8<=f.BaseStream.Length){string id=new string(f.ReadChars(4));uint size=f.ReadUInt32();long next=f.BaseStream.Position+size+(size%2);if(next>f.BaseStream.Length)throw new IOException("WAV bị thiếu dữ liệu.");if(id=="fmt "){if(size<16)throw new IOException("WAV thiếu định dạng.");format=f.ReadInt16()==1&&f.ReadInt16()==1&&f.ReadInt32()==24000;f.ReadInt32();format=format&&f.ReadInt16()==2&&f.ReadInt16()==16;}else if(id=="data"){if(!format||size%2!=0)throw new IOException("Kết quả phải là WAV PCM mono 24 kHz/16-bit.");offset=f.BaseStream.Position;return size/2;}f.BaseStream.Position=next;}throw new IOException("WAV thiếu dữ liệu âm thanh.");}}
 // The pinned Windows FFmpeg has loudnorm, but not every standalone
 // audio filter. Use loudnorm's linear unity-gain mode for EBU R128 stats.
 // Its 24 kHz probe measures sample peak for cheap rejection; the final
 // measurement upsamples to 192 kHz (the legacy loudnorm true-peak rate).
 static LoudnessStats Probe(string root,string input,Func<bool> cancel,int timeout,bool truePeak){
  const string unity="loudnorm=I=-18:TP=-1:LRA=11:measured_I=-18:measured_TP=-10:measured_LRA=1:measured_thresh=-28:offset=0:linear=true:print_format=json";
  string filter=(truePeak?"aresample=192000,":"")+unity;
  string log=AudioProcess.Run(root,"-v info -i "+KokoroEngine.Q(input)+" -af "+KokoroEngine.Q(filter)+" -f null -",cancel,timeout);
  int i=log.LastIndexOf('{');
  if(i<0||!Regex.IsMatch(log.Substring(i),"\"normalization_type\"\\s*:\\s*\"linear\""))throw new IOException("Không xác minh được chế độ EBU R128 tuyến tính.");
  return LoudnessStats.Parse(log);
 }
 static void ReadExact(Stream input,byte[] buffer,int count){
  int read=0;while(read<count){int n=input.Read(buffer,read,count-read);if(n==0)throw new IOException("PCM bị thiếu dữ liệu.");read+=n;}
 }
 static void ApplyLinear(string input,string output,long frames,double gain,Func<bool> cancel){
  long start;if(PcmLayout(input,out start)!=frames)throw new IOException("Độ dài PCM không khớp.");
  double multiplier=Math.Pow(10,gain/20.0);
  byte[] buffer=new byte[65536];
  // Keep the original WAV layout/chunks, sample rate, and frame count. Work in
  // bounded blocks so long scripts do not allocate a second whole WAV.
  using(var src=File.OpenRead(input))using(var dst=new FileStream(output,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
   for(long left=start;left>0;){if(cancel())throw new OperationCanceledException();int n=(int)Math.Min(left,buffer.Length);ReadExact(src,buffer,n);dst.Write(buffer,0,n);left-=n;}
   for(long left=frames*2;left>0;){if(cancel())throw new OperationCanceledException();int n=(int)Math.Min(left,buffer.Length);ReadExact(src,buffer,n);
    for(int j=0;j<n;j+=2){int sample=(short)(buffer[j]|(buffer[j+1]<<8));int scaled=(int)Math.Round(sample*multiplier,MidpointRounding.AwayFromZero);
     if(scaled<short.MinValue||scaled>short.MaxValue)throw new IOException("Gain tuyến tính vượt PCM an toàn.");
     buffer[j]=(byte)(scaled&255);buffer[j+1]=(byte)((scaled>>8)&255);}
    dst.Write(buffer,0,n);left-=n;
   }
   int tail;while((tail=src.Read(buffer,0,buffer.Length))>0){if(cancel())throw new OperationCanceledException();dst.Write(buffer,0,tail);}
  }
 }
 static bool TryLinear(string root,string input,string output,long frames,double target,Func<bool> cancel,Action<string> activity,int timeout){
  // Short/silent/atypical material and non-PCM inputs stay on the old path.
  if(frames<3*24000L)return false;
  var perf=RenderPerformance.Current;bool accepted=false;
  try{
   if(PcmFrames(input)!=frames)return false;
   LoudnessStats s;
   using(perf==null?null:perf.Time("LOUDNESS_FAST_PROBE"))
   using(perf==null?null:perf.Time("LOUDNESS_MEASURE"))s=Probe(root,input,cancel,timeout,false);
   // A sample-peak precheck is cheap. The output still requires true peak verification.
   double gain=target-s.Integrated;
   if(Double.IsInfinity(s.Integrated)||Double.IsInfinity(s.TruePeak)||Double.IsInfinity(s.Range)||s.Integrated<=-60||s.Range>10.5||s.Range<0||Math.Abs(gain)>12||s.TruePeak+gain> -1.4)return false;
   if(activity!=null)activity("Cân âm lượng · thử mức tuyến tính");
   // PCM s16, original sample rate and exact duration, without the dynamic
   // limiter/resampling stage. Reject anything outside conservative margins.
   using(perf==null?null:perf.Time("LOUDNESS_FAST_GAIN"))
   using(perf==null?null:perf.Time("LOUDNESS_APPLY"))ApplyLinear(input,output,frames,gain,cancel);
   if(PcmFrames(output)!=frames)return false;
   LoudnessStats v;
   using(perf==null?null:perf.Time("LOUDNESS_FAST_VERIFY"))
   using(perf==null?null:perf.Time("LOUDNESS_MEASURE"))v=Probe(root,output,cancel,timeout,true);
   if(Double.IsInfinity(v.Integrated)||Double.IsInfinity(v.TruePeak)||Double.IsInfinity(v.Range)||Math.Abs(v.Integrated-target)>.15||v.TruePeak> -1.2||Math.Abs(v.Range-s.Range)>.3)return false;
   if(cancel())throw new OperationCanceledException();
   accepted=true;return true;
  }catch(OperationCanceledException){throw;}
  catch(IOException){return false;}
  catch(TimeoutException){return false;}
  finally{if(!accepted&&File.Exists(output))File.Delete(output);}
 }
 public static void Normalize(string root,string input,string output,long frames,double target,Func<bool> cancel,Action<string> activity){
  Validate(new RenderOptions{TargetLufs=target});if(File.Exists(output))throw new IOException("File trung gian đã tồn tại.");
  if(cancel())throw new OperationCanceledException();
  int timeout=(int)Math.Min(3600000L,Math.Max(120000L,frames/24000L*3000L));
  if(activity!=null)activity("Cân âm lượng · đang đo WAV");
  var perf=RenderPerformance.Current;
  if(TryLinear(root,input,output,frames,target,cancel,activity,timeout)){if(perf!=null)perf.Count("LOUDNESS_FAST_ACCEPTED");return;}
  if(perf!=null)perf.Count("LOUDNESS_FAST_FALLBACK");
  NormalizeLegacy(root,input,output,frames,target,cancel,activity);
 }
 // Exact 5.0 two-pass fallback, also used as the regression-test reference.
 public static void NormalizeLegacy(string root,string input,string output,long frames,double target,Func<bool> cancel,Action<string> activity){
  Validate(new RenderOptions{TargetLufs=target});if(File.Exists(output))throw new IOException("File trung gian đã tồn tại.");int timeout=(int)Math.Min(3600000L,Math.Max(120000L,frames/24000L*3000L));
  if(activity!=null)activity("Cân âm lượng · đang đo WAV");var perf=RenderPerformance.Current;LoudnessStats s;using(perf==null?null:perf.Time("LOUDNESS_MEASURE"))s=Measure(root,input,cancel,timeout,target);
  try{
   if(Double.IsNegativeInfinity(s.Integrated)){if(cancel())throw new OperationCanceledException();File.Copy(input,output,false);}
   else{if(Double.IsInfinity(s.TruePeak)||Double.IsInfinity(s.Range)||Double.IsInfinity(s.Threshold)||Double.IsInfinity(s.Offset))throw new IOException("Không thể cân âm lượng với kết quả đo này.");
    if(activity!=null)activity("Cân âm lượng · "+s.Integrated.ToString("0.0",CultureInfo.InvariantCulture)+" → "+target.ToString("0.0",CultureInfo.InvariantCulture)+" LUFS");
    string filter="loudnorm=I="+N(target)+":TP=-1:LRA=11:measured_I="+N(s.Integrated)+":measured_TP="+N(s.TruePeak)+":measured_LRA="+N(s.Range)+":measured_thresh="+N(s.Threshold)+":offset="+N(s.Offset)+":linear=true:print_format=json,aresample=24000,apad=whole_len="+frames+",atrim=end_sample="+frames+",asetpts=PTS-STARTPTS";
    using(perf==null?null:perf.Time("LOUDNESS_APPLY"))AudioProcess.Run(root,"-v info -y -i "+KokoroEngine.Q(input)+" -af "+KokoroEngine.Q(filter)+" -ac 1 -ar 24000 -c:a pcm_s16le "+KokoroEngine.Q(output),cancel,timeout);
   }
   if(cancel())throw new OperationCanceledException();if(PcmFrames(output)!=frames)throw new IOException("Cân âm lượng làm thay đổi độ dài WAV; chưa xuất kết quả.");
  }catch{try{File.Delete(output);}catch{}throw;}
 }
}
}
