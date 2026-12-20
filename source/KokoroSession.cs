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
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool SetDefaultDllDirectories(uint flags);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr AddDllDirectory(string folder);
 [DllImport("cudart64_12.dll",CallingConvention=CallingConvention.Cdecl)]static extern int cudaGetDeviceCount(out int count);
 [DllImport("cudart64_12.dll",CallingConvention=CallingConvention.Cdecl)]static extern int cudaMemGetInfo(out UIntPtr free,out UIntPtr total);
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
 // The original CUDA pack is never changed. Only this private child can load CUDA.
 public static volatile bool GpuEnabled=false;
 public static volatile int AdaptiveCpuThreads;
 const string gpuOrt="F202B5C9B0025993996D60F5B528CDB92AD12AA9B709B12A8089BB3403DA30BD";
 const string gpuProvider="0204055E745B092B0D946558B914B61AA395A9FA41FC6E082904C1441DE3EF4D";
 const string gpuShared="F55A8A6216A63C5678F0CCCA531403FD34E7325E0B43C771E134A3898C3E5120";
 const string gpuCudart="C2C9A9C22A9BCBA90E261825968836787B331038047A26770CFFB7A583C28344";
 const string gpuApi="5332AFA35B8DC7CB432DF015A3664C82B12A056D69B68DC9DB6E2D84426A4F73";
 static string GpuApiFolder(string root){return Path.Combine(root,"source","kokoro413gpu");}
 public static bool GpuAvailable(string root){return Environment.Is64BitProcess&&NativeGpu.Installed(root)&&File.Exists(Path.Combine(GpuApiFolder(root),dll));}
 public static void ApplyAuto(KokoroEngine e){
  if(e.Kind==EngineKind.Kokoro&&e.DeviceMode=="auto"&&AdaptiveCpuThreads>0&&AdaptiveCpuThreads==e.Threads&&Enabled&&!Program.SafeMode){
   e.NativeForcedCpu=true;e.NativeFallbackReason="CPU được ưu tiên theo phép đo Kokoro";
  }
 }
 public static bool WantsGpu(KokoroEngine e){
  ApplyAuto(e);
  return GpuEnabled&&Enabled&&!Program.SafeMode&&e.Kind==EngineKind.Kokoro&&e.DeviceMode!="cpu"&&!e.NativeForcedCpu&&GpuAvailable(e.Root);
 }
 static void LoadChecked(string path,string sha){
  if(!Match(path,sha))throw new IOException("GPU 4.1.13: thư viện không khớp phiên bản: "+Path.GetFileName(path));
  if(LoadLibraryEx(path,IntPtr.Zero,0x1100)==IntPtr.Zero)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
 }
 static string LoadGpu(string root){
  var gpu=NativeGpu.Folder(root);var api=GpuApiFolder(root);
  if(!GpuAvailable(root))throw new IOException("Thiếu gói CUDA tương thích.");
  // Use a per-process safe search path. Never resolve ORT from the CPU folder.
  if(!SetDefaultDllDirectories(0x1000)||AddDllDirectory(gpu)==IntPtr.Zero||AddDllDirectory(api)==IntPtr.Zero)throw new IOException("Không thiết lập được thư mục DLL CUDA.");
  if(!Match(Path.Combine(gpu,"onnxruntime_providers_cuda.dll"),gpuProvider)||!Match(Path.Combine(gpu,"onnxruntime_providers_shared.dll"),gpuShared))
   throw new IOException("Gói CUDA không khớp ONNX Runtime 1.28.2.");
  LoadChecked(Path.Combine(gpu,"cudart64_12.dll"),gpuCudart);
  int count;UIntPtr free,total;
  if(cudaGetDeviceCount(out count)!=0||count<1||cudaMemGetInfo(out free,out total)!=0)throw new IOException("CUDA không có GPU hoạt động.");
  if(free.ToUInt64()<2UL*1024*1024*1024)throw new IOException("CUDA cần ít nhất 2 GB VRAM trống để giữ model.");
  LoadChecked(Path.Combine(gpu,"onnxruntime.dll"),gpuOrt);
  LoadChecked(Path.Combine(api,dll),gpuApi);
  return api;
 }
 public static int Child(int threads){
  try{
   string root=AppDomain.CurrentDomain.BaseDirectory;
   bool gpu=Environment.GetEnvironmentVariable("BEO_CUDA413")=="1";
   if(threads<1||threads>64)return 2;
   string folder=gpu?LoadGpu(root):RuntimeFolder(root);
   if(folder==null)return 2;
   if(!gpu&&LoadLibraryEx(Path.Combine(folder,dll),IntPtr.Zero,0x1100)==IntPtr.Zero)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
   Directory.SetCurrentDirectory(root);
   var strings=new System.Collections.Generic.List<IntPtr>();
   Func<string,IntPtr> arg=x=>{var p=Marshal.StringToHGlobalAnsi(x);strings.Add(p);return p;};
   string lang=Environment.GetEnvironmentVariable("BEO_LANG418");Config c=new Config{threads=threads,provider=arg(gpu?"cuda":"cpu"),model=arg("model/model.onnx"),voices=arg("model/"+Path.GetFileName(Environment.GetEnvironmentVariable("BEO_BANK417")??"voices.bin")),
    tokens=arg("model/tokens.txt"),data=arg("model/espeak-ng-data"),language=lang=="French"?arg("fr"):IntPtr.Zero,lexicon=lang=="French"?IntPtr.Zero:arg(lang=="Japanese"?"source/intl418/kana.txt":"model/lexicon-us-en.txt"),scale=1,sentences=1,silence=.2f};
   string vits=Environment.GetEnvironmentVariable("BEO_VITS4111");
   if(!String.IsNullOrEmpty(vits)){
    if(gpu||(vits!="mls419"&&vits!="tom419"))return 12;
    string v="source/"+vits+"/";
    // The C API treats numeric zero as unspecified. Near-zero preserves CLI noise-scale-w=0.
    c=new Config{threads=threads,provider=arg("cpu"),vitsModel=arg(v+"model.onnx"),vitsTokens=arg(v+"tokens.txt"),vitsData=arg("model/espeak-ng-data"),noise=.667f,noiseW=1e-12f,lengthScale=1,sentences=1,silence=.2f};
   }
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
 static string key="",failed="",failedGpu="";
 static bool workerGpu;
 sealed class NativeLog {public readonly object Gate=new object();public readonly StringBuilder Text=new StringBuilder();public bool Fallback;
  public void Add(string line){lock(Gate){if(NativeGpu.FellBack(line))Fallback=true;Text.AppendLine(line);if(Text.Length>8000)Text.Remove(0,Text.Length-8000);}}
  public void Verify(){lock(Gate){if(Fallback)throw new IOException("CUDA fallback: "+Text);}}
 }
 static NativeLog workerLog;
 static DateTime last;
 public static volatile bool Enabled=true;
 public static int Starts,Requests;
 public static volatile int IdleSeconds=90;
 public static volatile string LastDevice="";
 public static volatile string Status="Chưa nạp";
 static int gpuFileLeases;
 sealed class GpuFileLease:IDisposable {
  bool done;public GpuFileLease(){lock(gate)gpuFileLeases++;}
  public void Dispose(){lock(gate){if(done)return;done=true;gpuFileLeases--;if(workerGpu)last=DateTime.UtcNow;}}
 }
 public static IDisposable KeepGpuDuringFile(KokoroEngine e){return e.Kind==EngineKind.Kokoro&&e.DeviceMode!="cpu"&&GpuEnabled&&!Program.SafeMode?new GpuFileLease():null;}
 static readonly Timer idle=new Timer(x=>{lock(gate){if(worker!=null&&(!workerGpu||gpuFileLeases==0)&&(DateTime.UtcNow-last).TotalSeconds>=IdleSeconds)Close();}},null,5000,5000);
 static KokoroSession(){AppDomain.CurrentDomain.ProcessExit+=(s,e)=>{if(Monitor.TryEnter(gate))try{Close();}finally{Monitor.Exit(gate);}};}
 static void Close(){
  var p=worker;worker=null;key="";writer=null;reader=null;
  if(p==null)return;
  try{if(!p.HasExited){p.Kill();p.WaitForExit(2000);}}catch{}finally{p.Dispose();}
  workerGpu=false;workerLog=null;Status="Đã giải phóng RAM";
 }
 public static long MemoryMb(){
  if(!Monitor.TryEnter(gate))return 0;
  try{if(worker==null||worker.HasExited)return 0;worker.Refresh();return worker.WorkingSet64/1048576;}catch{return 0;}finally{Monitor.Exit(gate);}
 }
 public static void Reset(){lock(gate){Close();failed=failedGpu="";}}
 public static void ReleaseGpu(){lock(gate){if(workerGpu)Close();}}
 static void Wait(Task task,KokoroEngine e,int timeoutSeconds=600){
  var clock=Stopwatch.StartNew();
  while(!task.Wait(80)){if(e.Cancelled)throw new OperationCanceledException();if(clock.Elapsed.TotalSeconds>timeoutSeconds)throw new TimeoutException();}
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
  ApplyAuto(e);
  bool gpu=WantsGpu(e);
  if(!Enabled||Program.SafeMode||(!e.International&&e.Kind!=EngineKind.Kokoro)||
    (!gpu&&(e.DeviceMode=="gpu"||(e.DeviceMode!="cpu"&&NativeGpu.Installed(e.Root)&&!e.NativeForcedCpu)))||Environment.OSVersion.Platform!=PlatformID.Win32NT)return null;
  string root=Path.GetFullPath(e.Root);
  if(!String.Equals(e.Root,AppDomain.CurrentDomain.BaseDirectory,StringComparison.OrdinalIgnoreCase)&&!String.Equals(root.TrimEnd('\\'),Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory).TrimEnd('\\'),StringComparison.OrdinalIgnoreCase))return null;
  string id=root+"|"+(gpu?"cuda":"cpu")+"|"+e.Threads+"|"+(vits?model+"|"+File.GetLastWriteTimeUtc(Path.Combine(root,"source",model,"model.onnx")).Ticks+"|"+File.GetLastWriteTimeUtc(Path.Combine(root,"source",model,"tokens.txt")).Ticks:File.GetLastWriteTimeUtc(e.ModelFile).Ticks+"|"+File.GetLastWriteTimeUtc(Path.Combine(e.VoiceFolder,voiceBin)).Ticks+"|"+voiceBin+"|"+e.Kind);
  lock(gate){
   if(id==failed||gpu&&failedGpu==root)return null;
   if(e.Cancelled)throw new OperationCanceledException();
   try{
    bool pipeline=false;var perf=RenderPerformance.Current;Stopwatch modelClock=null;
    string device=gpu?"NVIDIA CUDA · Kokoro · phiên giữ model (một số toán tử có thể dùng CPU)":"CPU · "+e.Threads+" luồng · "+label+" đã nạp";
    // Synchronous startup/ack validation for GPU, CPU keeps its established pipeline.
    
    if(worker==null||worker.HasExited||key!=id){
     Close();
     if(!gpu&&!File.Exists(Path.Combine(root,"engine",dll))&&!File.Exists(Path.Combine(root,"source","kokoro416",dll))){failed=id;Status="Dùng chế độ tương thích";return null;}
     var info=new ProcessStartInfo(Path.Combine(root,"V15VoiceStudio.exe"),"--kokoro416 "+e.Threads){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=root,RedirectStandardOutput=true,RedirectStandardInput=true,RedirectStandardError=true};
     info.EnvironmentVariables["BEO_CUDA413"]=gpu?"1":"0";
     if(gpu)info.EnvironmentVariables["PATH"]=NativeGpu.Folder(root)+Path.PathSeparator+GpuApiFolder(root)+Path.PathSeparator+(info.EnvironmentVariables["PATH"]??"");
     info.EnvironmentVariables["BEO_VITS4111"]=model;info.EnvironmentVariables["BEO_LANG418"]=e.Kind.ToString();info.EnvironmentVariables["BEO_BANK417"]=voiceBin;worker=new Process{StartInfo=info};var logs=new NativeLog();workerLog=logs;
     worker.ErrorDataReceived+=(sender,line)=>{if(line.Data==null)return;logs.Add(line.Data);if(Environment.GetEnvironmentVariable("BEO_QA_LOG")=="1")Console.WriteLine("CHILD "+line.Data);};
     modelClock=Stopwatch.StartNew();workerGpu=gpu;
     worker.Start();worker.BeginErrorReadLine();
     writer=new BinaryWriter(worker.StandardInput.BaseStream);reader=new BinaryReader(worker.StandardOutput.BaseStream);
     writer.Write((byte)0x4b);writer.Write(Magic);writer.Flush();key=id;Starts++;last=DateTime.UtcNow;Status="Đang nạp "+label;
     // Send the first Kokoro request while the child loads the model.
     // Piper and explicit preloading keep their verified 4.1.12 handshake.
     pipeline=!gpu&&!vits&&!prepare;
     if(!pipeline){
      var initReader=reader;
      var ready=Task.Run(()=>initReader.ReadInt32());
      Wait(ready,e,gpu?60:600);
      if(ready.Result!=Magic)throw new IOException("Invalid model handshake");
      if(gpu)workerLog.Verify();
      if(perf!=null)perf.Record("KOKORO_MODEL_INIT",modelClock.Elapsed.TotalSeconds);
      last=DateTime.UtcNow;
     }
     if(perf!=null){perf.Count("KOKORO_MODEL_STARTS");if(gpu)perf.Count("KOKORO_CUDA_STARTS");}
    }
    if(prepare){last=DateTime.UtcNow;Status=device;return new Wave();}
    if(gpu&&perf!=null)perf.FlagUnlessCounted("KOKORO_CUDA_WARM_REUSE","KOKORO_CUDA_STARTS");
    var r=reader;var w=writer;
    var task=Task.Run(()=>{var data=Encoding.UTF8.GetBytes(text);w.Write(sid);w.Write((float)Math.Round(speed,3,MidpointRounding.AwayFromZero));w.Write(data.Length);w.Write(data);w.Flush();if(pipeline){if(r.ReadInt32()!=Magic)throw new IOException("Invalid model handshake");if(perf!=null)perf.Record("KOKORO_MODEL_INIT",modelClock.Elapsed.TotalSeconds);}
     using(perf==null?null:perf.Time("KOKORO_PCM_INFERENCE_IO"))return ReadResult(r);});
    Wait(task,e);
    if(gpu)workerLog.Verify();
    Requests++;last=DateTime.UtcNow;
    Status=device;
    e.ReportDevice(Status);
    if(perf!=null){perf.Count("KOKORO_PCM_REQUESTS");if(gpu)perf.Count("KOKORO_CUDA_REQUESTS");}
    return task.Result;
   }catch(OperationCanceledException){Close();throw;}
   catch(Exception problem){
    if(Environment.GetEnvironmentVariable("BEO_QA_LOG")=="1"){
     if(worker!=null&&worker.WaitForExit(1000))Console.WriteLine("RESULT worker exit "+worker.ExitCode);
     Console.WriteLine("RESULT fallback "+problem);
    }
    if(gpu&&e.RunReport!=null){string log="";if(workerLog!=null)lock(workerLog.Gate)log=workerLog.Text.ToString();e.RunReport.ProcessFailure("Kokoro CUDA persistent",null,log+"\r\nPhiên CUDA không tương thích hoặc không phản hồi; thử đường CUDA cũ.",problem,true);}
    Close();if(gpu)failedGpu=root;else failed=id;Status="Dùng chế độ tương thích";if(RenderPerformance.Current!=null){RenderPerformance.Current.Count("KOKORO_FALLBACK");if(gpu)RenderPerformance.Current.Count("KOKORO_CUDA_FALLBACK");}return null;}
  }
 }
}
}
