using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using System.IO.Compression;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Security.Cryptography;
namespace V15Voice {
public static class VoicevoxHost {
 const string url="https://github.com/VOICEVOX/voicevox_engine/releases/download/0.26.2/voicevox_engine-windows-cpu-0.26.2.vvpp";
 const string sha="82B65585A733AFC8BC8FE48AF998F0145AF88936835FF6CE73DC7254CA74A5D2";
 const long length=1986613433L;
 static readonly string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"V15VoiceStudio","voicevox");
 static readonly string folder=Path.Combine(home,"cpu-0.26.2");
 public static string Executable{get{return Path.Combine(folder,"run.exe");}}
 public static bool Installed{get{try{return File.Exists(Executable)&&File.ReadAllText(Path.Combine(folder,"ready.sha256"))==sha&&Directory.Exists(Path.Combine(folder,"engine_internal"));}catch{return false;}}}
 static void Check(KokoroEngine e){if(e.Cancelled)throw new OperationCanceledException();}
 static void Download(string file,KokoroEngine e,Action<string> tell){
  var request=(HttpWebRequest)WebRequest.Create(url);request.UserAgent="BeoVoice/4.1.12";request.Timeout=60000;request.ReadWriteTimeout=90000;
  ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
  using(var cancel=new System.Threading.Timer(s=>{if(e.Cancelled)request.Abort();},null,100,200))
  using(var response=request.GetResponse())
  using(var input=response.GetResponseStream())
  using(var output=File.Create(file))
  using(var hash=SHA256.Create()){
   long done=0;int last=-1,n;byte[] block=new byte[262144];
   while((n=input.Read(block,0,block.Length))>0){
    Check(e);done+=n;if(done>length)throw new IOException("Tệp tải vượt kích thước dự kiến.");
    output.Write(block,0,n);hash.TransformBlock(block,0,n,null,0);
    int p=(int)(done*100/length);if(p!=last){tell("Tải VOICEVOX · "+p+"% · "+(done/1000000)+" / 1987 MB");last=p;}
   }
   hash.TransformFinalBlock(new byte[0],0,0);
   if(done!=length||BitConverter.ToString(hash.Hash).Replace("-","")!=sha)throw new IOException("Gói VOICEVOX thiếu dữ liệu hoặc sai SHA-256. Hãy tải lại.");
  }
 }
 public static void Install(KokoroEngine e,Action<string> tell){
  Check(e);Directory.CreateDirectory(home);
  using(var fileLock=new FileStream(Path.Combine(home,"install.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
   if(Installed){tell("VOICEVOX CPU 0.26.2 đã cài.");return;}
   if(new DriveInfo(Path.GetPathRoot(home)).AvailableFreeSpace<4600000000L)throw new IOException("Cần trống ít nhất 4,6 GB trên ổ "+Path.GetPathRoot(home));
   string tmp=Path.Combine(home,"stage-"+Guid.NewGuid().ToString("N")),stage=Path.Combine(tmp,"engine"),file=Path.Combine(tmp,"engine.zip");
   Directory.CreateDirectory(stage);
   try{
    tell("Đang kết nối kho VOICEVOX…");Check(e);Download(file,e,tell);Check(e);
    tell("SHA-256 hợp lệ · Đang giải nén…");
    using(var zip=ZipFile.OpenRead(file)){
     byte[] block=new byte[262144];long total=0;int last=-1;
     foreach(var entry in zip.Entries){
      Check(e);string path=Path.GetFullPath(Path.Combine(stage,entry.FullName));
      if(!path.StartsWith(stage+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||entry.FullName.Contains(":"))throw new IOException("Đường dẫn trong gói không hợp lệ.");
      if(entry.Name.Length==0){Directory.CreateDirectory(path);continue;}
      Directory.CreateDirectory(Path.GetDirectoryName(path));
      using(var input=entry.Open())using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write)){
       int n;while((n=input.Read(block,0,block.Length))>0){
        Check(e);output.Write(block,0,n);total+=n;int p=(int)(total*100/2258363435L);
        if(last!=p){tell("Giải nén VOICEVOX · "+p+"%");last=p;}
       }
       if(output.Length!=entry.Length)throw new IOException("Giải nén không đủ dữ liệu.");
      }
     }
     if(total!=2258363435L||!File.Exists(Path.Combine(stage,"run.exe")))throw new IOException("Thiếu bộ đọc VOICEVOX.");
    }
    Check(e);File.WriteAllText(Path.Combine(stage,"ready.sha256"),sha);
    if(Directory.Exists(folder))Directory.Move(folder,folder+".incomplete-"+Guid.NewGuid().ToString("N"));
    Directory.Move(stage,folder);tell("Đã cài VOICEVOX CPU 0.26.2.");
   }catch{Check(e);throw;}finally{try{Directory.Delete(tmp,true);}catch{}}
  }
 }
 static readonly object gate=new object();
 static Process child;
 static int port,managedThreads;
 static IntPtr job;
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr CreateJobObject(IntPtr sa,string name);
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool SetInformationJobObject(IntPtr job,int info,IntPtr data,uint size);
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool AssignProcessToJobObject(IntPtr job,IntPtr process);
 [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
 static VoicevoxHost(){AppDomain.CurrentDomain.ProcessExit+=(s,e)=>Stop();}
 public static int ManagedPid{get{lock(gate){return child!=null&&!child.HasExited?child.Id:0;}}}
 public static void Stop(){lock(gate){StopInternal();}}
 static void StopInternal(){
  if(job!=IntPtr.Zero){CloseHandle(job);job=IntPtr.Zero;}
  if(port!=0)Narration419.InvalidateSpeakers(port);
  var p=child;child=null;port=0;managedThreads=0;
  if(p!=null){try{if(!p.WaitForExit(1200))p.Kill();}catch{}p.Dispose();}
 }
 static void Launch(int threads){
  managedThreads=threads;
  var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();try{port=((IPEndPoint)listener.LocalEndpoint).Port;}finally{listener.Stop();}
  // Windows x64 JOBOBJECT_EXTENDED_LIMIT_INFORMATION, KillOnJobClose.
  job=CreateJobObject(IntPtr.Zero,null);
  var ptr=Marshal.AllocHGlobal(144);
  try{
   Marshal.Copy(new byte[144],0,ptr,144);Marshal.WriteInt32(ptr,16,0x2000);
   if(job==IntPtr.Zero||!SetInformationJobObject(job,9,ptr,144))throw new System.ComponentModel.Win32Exception();
  }finally{Marshal.FreeHGlobal(ptr);}
  child=Process.Start(new ProcessStartInfo(Executable,"--host 127.0.0.1 --port "+port+" --cpu_num_threads "+threads){WorkingDirectory=folder,UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true});
  if(!AssignProcessToJobObject(job,child.Handle))throw new System.ComponentModel.Win32Exception();
  child.BeginErrorReadLine();child.BeginOutputReadLine();
 }
 public static int Ensure(KokoroEngine e){
  lock(gate){
   Check(e);
   int threads=Math.Max(1,Math.Min(Environment.ProcessorCount,Math.Min(8,e.Threads)));
   if(child!=null&&!child.HasExited&&managedThreads==threads&&Narration419.Ready(e,port))return port;
   StopInternal();
   if(Narration419.Ready(e,50021))return 50021;
   if(!Installed)throw new IOException("Vào Thiết lập → Giọng và mẫu → Cài VOICEVOX CPU để dùng giọng Nhật này.");
   e.ReportActivity("Đang khởi động VOICEVOX trên máy…");
   try{
    Launch(threads);var clock=Stopwatch.StartNew();
    while(clock.Elapsed.TotalSeconds<120){
     Check(e);if(child.HasExited)throw new IOException("VOICEVOX đã thoát khi khởi động. Mã "+child.ExitCode);
     if(Narration419.Ready(e,port))return port;
     Thread.Sleep(100);
    }
    throw new TimeoutException("VOICEVOX chưa sẵn sàng sau 120 giây.");
   }catch{StopInternal();throw;}
  }
 }
}
public partial class MainForm {
 void VoicevoxPanel(FlowLayoutPanel packs){
  AddLabel(packs,"NHẬT · VOICEVOX CPU",true);
  AddLabel(packs,"Tự chạy khi dùng Aoyama, Wakamatsu hoặc Kurono. Tải 1,99 GB · cần trống 4,6 GB. Ghi nguồn VOICEVOX và tên nhân vật khi đăng video.",false);
  var line=new Label{AutoSize=true,MaximumSize=new System.Drawing.Size(325,0),Text=VoicevoxHost.Installed?"Đã cài CPU 0.26.2 · tự chạy":"Chưa cài trong BÉO"};
  packs.Controls.Add(line);
  var install=Btn(VoicevoxHost.Installed?"Kiểm tra VOICEVOX":"Cài VOICEVOX CPU",async(s,e)=>{
   if(busy)return;var button=(Button)s;var owner=new KokoroEngine{Root=root,Kind=EngineKind.Japanese,Speaker=900,Threads=CpuThreads()};active=owner;SetBusy(true);
   IProgress<string> progress=new Progress<string>(msg=>{if(active==owner)line.Text=status.Text=msg;});
   try{
    await Task.Run(()=>{VoicevoxHost.Install(owner,progress.Report);progress.Report("Đang kiểm tra bộ đọc…");return VoicevoxHost.Ensure(owner);});
    status.Text=line.Text="VOICEVOX đã sẵn sàng · "+(VoicevoxHost.ManagedPid==0?"dùng phiên đang mở":"BÉO quản lý");
   }catch(OperationCanceledException){status.Text=line.Text="Đã dừng tác vụ VOICEVOX.";}
   catch(Exception err){status.Text=line.Text="VOICEVOX · "+err.Message;}
   finally{button.Text=VoicevoxHost.Installed?"Kiểm tra VOICEVOX":"Cài VOICEVOX CPU";active=null;owner.Dispose();SetBusy(false);}
  },true);install.Name="installVoicevox";packs.Controls.Add(install);extraControls.Add(install);
  var stop=Btn("Dừng VOICEVOX của BÉO",(s,e)=>{if(busy)return;StopBackgroundWarm();VoicevoxHost.Stop();line.Text="Đã dừng phiên của BÉO. Tự chạy lại khi cần.";});
  stop.Name="stopVoicevox";extraControls.Add(stop);packs.Controls.Add(stop);
  packs.Controls.Add(Btn("Điều khoản VOICEVOX",(s,e)=>Process.Start("https://voicevox.hiroshiba.jp/term/")));
 }
}
}
