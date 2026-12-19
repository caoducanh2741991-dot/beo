using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Globalization;
namespace V15Voice {
// Isolate the native x64 runtime from WinForms. One supervised child per process.
// A broken or incompatible installation still has its original CLI path.
public static class KokoroSession {
 const string dll="sherpa-onnx-c-api.dll";
 const string hash="300E0C88400903FC4CFC88BE88A8AE587A24CC658653E0E1FD1C2B8DBBC68557";
 const int Magic=41624000;
 // sherpa-onnx v1.13.8 x64 C ABI, only after checking the exact binary.
 [StructLayout(LayoutKind.Explicit,Size=448)]
 struct Config {
  [FieldOffset(0)] public IntPtr vitsModel;
  [FieldOffset(16)] public IntPtr vitsTokens;
  [FieldOffset(24)] public IntPtr vitsData;
  [FieldOffset(32)] public float noise;
  [FieldOffset(36)] public float noiseW;
  [FieldOffset(40)] public float lengthScale;
  [FieldOffset(56)] public int threads;
  [FieldOffset(64)] public IntPtr provider;
  [FieldOffset(128)] public IntPtr model;
  [FieldOffset(136)] public IntPtr voices;
  [FieldOffset(144)] public IntPtr tokens;
  [FieldOffset(152)] public IntPtr data;
  [FieldOffset(160)] public float scale;
  [FieldOffset(176)] public IntPtr lexicon;
  [FieldOffset(184)] public IntPtr language;
  [FieldOffset(424)] public int sentences;
  [FieldOffset(440)] public float silence;
 }
 [StructLayout(LayoutKind.Sequential)]struct Audio {public IntPtr samples;public int count,rate;}
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr LoadLibraryEx(string file,IntPtr reserved,uint flags);
 [DllImport(dll,CallingConvention=CallingConvention.Cdecl)]static extern IntPtr SherpaOnnxCreateOfflineTts(ref Config c);
 [DllImport(dll,CallingConvention=CallingConvention.Cdecl)]static extern IntPtr SherpaOnnxOfflineTtsGenerate(IntPtr t,byte[] text,int speaker,float speed);
 [DllImport(dll,CallingConvention=CallingConvention.Cdecl)]static extern void SherpaOnnxDestroyOfflineTtsGeneratedAudio(IntPtr a);
 [DllImport(dll,CallingConvention=CallingConvention.Cdecl)]static extern void SherpaOnnxDestroyOfflineTts(IntPtr t);
 static bool Match(string file,string expected){
  try{return File.Exists(file)&&String.Equals(StateFiles.Hash(file),expected,StringComparison.OrdinalIgnoreCase);}
  catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
 }
 static string RuntimeFolder(string root){
  if(!Environment.Is64BitProcess)return null;
  // Prefer the supported installed pair. Legacy engines remain untouched.
  foreach(string folder in new[]{Path.Combine(root,"engine"),Path.Combine(root,"source","kokoro416")})
   if(Match(Path.Combine(folder,dll),hash)&&Match(Path.Combine(folder,"onnxruntime.dll"),"7F66F939A881BAF4F46A2216496798EDF4A1429878B646D12674AA62F27D8A25"))return folder;
  return null;
 }
 public static int Child(int threads){
  try{
   string root=AppDomain.CurrentDomain.BaseDirectory;
   string folder=RuntimeFolder(root);
   if(threads<1||threads>64||folder==null)return 2;
   if(LoadLibraryEx(Path.Combine(folder,dll),IntPtr.Zero,0x1100)==IntPtr.Zero)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
   Directory.SetCurrentDirectory(root);
   var strings=new System.Collections.Generic.List<IntPtr>();
   Func<string,IntPtr> arg=x=>{var p=Marshal.StringToHGlobalAnsi(x);strings.Add(p);return p;};
   string lang=Environment.GetEnvironmentVariable("BEO_LANG418");Config c=new Config{threads=threads,provider=arg("cpu"),model=arg("model/model.onnx"),voices=arg("model/"+Path.GetFileName(Environment.GetEnvironmentVariable("BEO_BANK417")??"voices.bin")),
    tokens=arg("model/tokens.txt"),data=arg("model/espeak-ng-data"),language=lang=="French"?arg("fr"):IntPtr.Zero,lexicon=lang=="French"?IntPtr.Zero:arg(lang=="Japanese"?"source/intl418/kana.txt":"model/lexicon-us-en.txt"),scale=1,sentences=1,silence=.2f};
   string vits=Environment.GetEnvironmentVariable("BEO_VITS4111");
   if(!String.IsNullOrEmpty(vits)){
    if(vits!="mls419"&&vits!="tom419")return 12;
    string v="source/"+vits+"/";
    // The C API treats numeric zero as unspecified. Near-zero preserves CLI noise-scale-w=0.
    c=new Config{threads=threads,provider=arg("cpu"),vitsModel=arg(v+"model.onnx"),vitsTokens=arg(v+"tokens.txt"),vitsData=arg("model/espeak-ng-data"),noise=.667f,noiseW=1e-12f,lengthScale=1,sentences=1,silence=.2f};
   }
   if(String.IsNullOrEmpty(vits)&&Environment.GetEnvironmentVariable("BEO_TEST_PREPACK4112")=="1")c.provider=arg("cpu:prepack.ini");
   var input=new BinaryReader(Console.OpenStandardInput());
   var output=new BinaryWriter(Console.OpenStandardOutput());
   var t=SherpaOnnxCreateOfflineTts(ref c);
   if(t==IntPtr.Zero)return 4;
   try{
    // Process.StandardInput may emit the console encoding preamble before raw bytes.
    int skip=0;while(input.ReadByte()!=0x4b)if(++skip>4)return 10;
    if(input.ReadInt32()!=Magic)return 11;
    output.Write(Magic);output.Flush();
    for(;;){
     int sid=input.ReadInt32();if(sid<0)break;
     float speed=input.ReadSingle();int length=input.ReadInt32();
     if(length<=0||length>1048576||!(speed>0&&speed<=4))return 5;
     byte[] bytes=input.ReadBytes(length);if(bytes.Length!=length)return 6;
     Array.Resize(ref bytes,length+1);
     IntPtr ptr=SherpaOnnxOfflineTtsGenerate(t,bytes,sid,speed);
     if(ptr==IntPtr.Zero)return 7;
     try{
      var a=(Audio)Marshal.PtrToStructure(ptr,typeof(Audio));
      if(a.rate<8000||a.rate>48000||a.count<=0||a.count>48000*1200||a.samples==IntPtr.Zero)return 8;
      var chunk=new float[16384];byte[] pcm=new byte[chunk.Length*2];
      output.Write(Magic);output.Write(a.rate);output.Write(a.count);
      for(int start=0;start<a.count;start+=chunk.Length){
       int n=Math.Min(chunk.Length,a.count-start);
       Marshal.Copy(IntPtr.Add(a.samples,4*start),chunk,0,n);
       for(int i=0;i<n;i++){int v=Math.Max(-32768,Math.Min(32767,(int)(chunk[i]*32767f)));pcm[i*2]=(byte)v;pcm[i*2+1]=(byte)(v>>8);}
       output.Write(pcm,0,2*n);
      }
      output.Flush();
     }finally{SherpaOnnxDestroyOfflineTtsGeneratedAudio(ptr);}
    }
   }finally{SherpaOnnxDestroyOfflineTts(t);foreach(var item in strings)Marshal.FreeHGlobal(item);}
   return 0;
  }catch(EndOfStreamException){return 0;}catch(Exception ex){Console.Error.WriteLine(ex.Message);return 9;}
 }
 static readonly object gate=new object();
 static Process worker;
 static BinaryWriter writer;
 static BinaryReader reader;
 static string key="",failed="";
 static DateTime last;
 public static volatile bool Enabled=true;
 public static int Starts,Requests;
 public static volatile int IdleSeconds=90;
 public static volatile string LastDevice="";
 public static volatile string Status="Chưa nạp";
 static readonly Timer idle=new Timer(x=>{lock(gate){if(worker!=null&&(DateTime.UtcNow-last).TotalSeconds>=IdleSeconds)Close();}},null,5000,5000);
 static KokoroSession(){AppDomain.CurrentDomain.ProcessExit+=(s,e)=>{if(Monitor.TryEnter(gate))try{Close();}finally{Monitor.Exit(gate);}};}
 static void Close(){
  var p=worker;worker=null;key="";writer=null;reader=null;
  if(p==null)return;
  try{if(!p.HasExited){p.Kill();p.WaitForExit(2000);}}catch{}finally{p.Dispose();}
  Status="Đã giải phóng RAM";
 }
 public static long MemoryMb(){
  if(!Monitor.TryEnter(gate))return 0;
  try{if(worker==null||worker.HasExited)return 0;worker.Refresh();return worker.WorkingSet64/1048576;}catch{return 0;}finally{Monitor.Exit(gate);}
 }
 public static void Reset(){lock(gate){Close();failed="";}}
 static void Wait(Task task,KokoroEngine e){
  var clock=Stopwatch.StartNew();
  while(!task.Wait(80)){if(e.Cancelled)throw new OperationCanceledException();if(clock.Elapsed.TotalMinutes>10)throw new TimeoutException();}
  if(e.Cancelled)throw new OperationCanceledException();
 }
 static Wave ReadResult(BinaryReader r){
  if(r.ReadInt32()!=Magic)throw new IOException("Invalid PCM header");
  int rate=r.ReadInt32(),n=r.ReadInt32();if(rate<8000||rate>48000||n<1||n>48000*1200)throw new IOException("Invalid PCM length");
  var samples=new short[n];var bytes=new byte[32768];int total=0;
  while(total<n*2){int got=r.Read(bytes,0,Math.Min(n*2-total,bytes.Length));if(got==0)throw new EndOfStreamException();Buffer.BlockCopy(bytes,0,samples,total,got);total+=got;}
  return new Wave{Samples=samples,Rate=rate};
 }
 public static Wave TryRun(KokoroEngine e,string text,double speed,string voiceBin,int sid){
  return Run(e,text,speed,voiceBin,sid,false);
 }
 // A null text prepares the actual model without synthesizing dummy audio.
 public static bool Prepare(KokoroEngine e,string voiceBin){
  return Run(e,null,1,voiceBin,0,true)!=null;
 }
 static Wave Run(KokoroEngine e,string text,double speed,string voiceBin,int sid,bool prepare){
  bool vits=Narration419.Mls(e);
  string model=vits?(e.Speaker==650?"tom419":"mls419"):"";
  string label=vits?"Piper":"Kokoro";
  if(!Enabled||Program.SafeMode||(!e.International&&e.Kind!=EngineKind.Kokoro)||e.DeviceMode=="gpu"||
    (e.DeviceMode!="cpu"&&NativeGpu.Installed(e.Root)&&!e.NativeForcedCpu)||Environment.OSVersion.Platform!=PlatformID.Win32NT)return null;
  string root=Path.GetFullPath(e.Root);
  if(!String.Equals(e.Root,AppDomain.CurrentDomain.BaseDirectory,StringComparison.OrdinalIgnoreCase)&&!String.Equals(root.TrimEnd('\\'),Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory).TrimEnd('\\'),StringComparison.OrdinalIgnoreCase))return null;
  string id=root+"|"+e.Threads+"|"+(vits?model+"|"+File.GetLastWriteTimeUtc(Path.Combine(root,"source",model,"model.onnx")).Ticks+"|"+File.GetLastWriteTimeUtc(Path.Combine(root,"source",model,"tokens.txt")).Ticks:File.GetLastWriteTimeUtc(e.ModelFile).Ticks+"|"+File.GetLastWriteTimeUtc(Path.Combine(e.VoiceFolder,voiceBin)).Ticks+"|"+voiceBin+"|"+e.Kind);
  lock(gate){
   if(id==failed)return null;
   if(e.Cancelled)throw new OperationCanceledException();
   try{
    bool pipeline=false;
    if(worker==null||worker.HasExited||key!=id){
     Close();
     if(!File.Exists(Path.Combine(root,"engine",dll))&&!File.Exists(Path.Combine(root,"source","kokoro416",dll))){failed=id;Status="Dùng chế độ tương thích";return null;}
     var info=new ProcessStartInfo(Path.Combine(root,"V15VoiceStudio.exe"),"--kokoro416 "+e.Threads){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=root,RedirectStandardOutput=true,RedirectStandardInput=true,RedirectStandardError=true};
     info.EnvironmentVariables["BEO_VITS4111"]=model;info.EnvironmentVariables["BEO_LANG418"]=e.Kind.ToString();info.EnvironmentVariables["BEO_BANK417"]=voiceBin;worker=new Process{StartInfo=info};worker.ErrorDataReceived+=(sender,line)=>{if(line.Data!=null&&Environment.GetEnvironmentVariable("BEO_QA_LOG")=="1")Console.WriteLine("CHILD "+line.Data);};
     worker.Start();worker.BeginErrorReadLine();
     writer=new BinaryWriter(worker.StandardInput.BaseStream);reader=new BinaryReader(worker.StandardOutput.BaseStream);
     writer.Write((byte)0x4b);writer.Write(Magic);writer.Flush();key=id;Starts++;last=DateTime.UtcNow;Status="Đang nạp "+label;
     // Send the first Kokoro request while the child loads the model.
     // Piper and explicit preloading keep their verified 4.1.12 handshake.
     pipeline=!vits&&!prepare;
     if(!pipeline){
      var initReader=reader;
      var ready=Task.Run(()=>initReader.ReadInt32());
      Wait(ready,e);
      if(ready.Result!=Magic)throw new IOException("Invalid model handshake");
      last=DateTime.UtcNow;
     }
     if(RenderPerformance.Current!=null)RenderPerformance.Current.Count("KOKORO_MODEL_STARTS");
    }
    if(prepare){last=DateTime.UtcNow;Status="CPU · "+e.Threads+" luồng · "+label+" đã nạp";return new Wave();}
    var r=reader;var w=writer;
    var task=Task.Run(()=>{var data=Encoding.UTF8.GetBytes(text);w.Write(sid);w.Write((float)Math.Round(speed,3,MidpointRounding.AwayFromZero));w.Write(data.Length);w.Write(data);w.Flush();if(pipeline&&r.ReadInt32()!=Magic)throw new IOException("Invalid model handshake");return ReadResult(r);});
    Wait(task,e);
    Requests++;last=DateTime.UtcNow;
    Status="CPU · "+e.Threads+" luồng · "+label+" đã nạp";
    e.ReportDevice(Status);
    if(RenderPerformance.Current!=null)RenderPerformance.Current.Count("KOKORO_PCM_REQUESTS");
    return task.Result;
   }catch(OperationCanceledException){Close();throw;}
   catch(Exception problem){
    if(Environment.GetEnvironmentVariable("BEO_QA_LOG")=="1"){
     if(worker!=null&&worker.WaitForExit(1000))Console.WriteLine("RESULT worker exit "+worker.ExitCode);
     Console.WriteLine("RESULT fallback "+problem);
    }
    Close();failed=id;Status="Dùng chế độ tương thích";if(RenderPerformance.Current!=null)RenderPerformance.Current.Count("KOKORO_FALLBACK");return null;}
  }
 }
}
}
