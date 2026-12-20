using System;using System.IO;using System.Linq;using System.Drawing;using System.Windows.Forms;using System.Collections.Generic;using System.Diagnostics;using System.Globalization;using System.Runtime.InteropServices;using System.Threading.Tasks;
namespace V15Voice {
 public sealed class ResourceReading50 {
  public double? Cpu;public long? Ram;public double? Gpu,UsedMiB,TotalMiB,Temperature;public string GpuName="";
 }
 // Sampling is serialized by the caller, not on the renderer or the WinForms message loop.
 public sealed class ResourceSampler50 {
  [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
  struct ProcessEntry {public uint Size,Usage,Pid;public IntPtr Heap;public uint Module,Threads,Parent;public int Priority;public uint Flags;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]public string Exe;}
  [DllImport("kernel32.dll",SetLastError=true)]static extern IntPtr CreateToolhelp32Snapshot(uint flags,uint pid);
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool Process32FirstW(IntPtr handle,ref ProcessEntry p);
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool Process32NextW(IntPtr handle,ref ProcessEntry p);
  [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
  readonly Dictionary<int,Tuple<long,long>> previous=new Dictionary<int,Tuple<long,long>>();long previousAt;
  DateTime nextGpu=DateTime.MinValue;bool smiSearched;string smi;
  ResourceReading50 lastGpu=new ResourceReading50();
  static HashSet<int> Tree(int own){
   var result=new HashSet<int>{own};var pairs=new List<KeyValuePair<int,int>>();
   if(Environment.OSVersion.Platform!=PlatformID.Win32NT)return result;
   IntPtr h=CreateToolhelp32Snapshot(2,0);if(h==new IntPtr(-1))throw new IOException("Không đọc được cây tiến trình Windows.");
   try{var e=new ProcessEntry{Size=(uint)Marshal.SizeOf(typeof(ProcessEntry))};if(!Process32FirstW(h,ref e))throw new IOException("Không đọc được danh sách tiến trình.");do{pairs.Add(new KeyValuePair<int,int>((int)e.Pid,(int)e.Parent));}while(Process32NextW(h,ref e));}finally{CloseHandle(h);}
   bool changed;do{changed=false;foreach(var p in pairs)if(result.Contains(p.Value)&&result.Add(p.Key))changed=true;}while(changed);
   return result;
  }
  public ResourceReading50 Read(bool busy){
   var r=new ResourceReading50();long now=Stopwatch.GetTimestamp();var current=new Dictionary<int,Tuple<long,long>>();
   try{
    long bytes=0,delta=0;bool complete=true;int own;using(var self=Process.GetCurrentProcess())own=self.Id;
    foreach(int id in Tree(own))try{using(var proc=Process.GetProcessById(id)){long start=proc.StartTime.ToUniversalTime().Ticks,ticks=proc.TotalProcessorTime.Ticks;bytes+=proc.WorkingSet64;current.Add(id,Tuple.Create(start,ticks));Tuple<long,long> old;if(previous.TryGetValue(id,out old)&&old.Item1==start&&ticks>=old.Item2)delta+=ticks-old.Item2;else if(previousAt>0)complete=false;}}catch(ArgumentException){complete=false;}catch(System.ComponentModel.Win32Exception){complete=false;}catch(InvalidOperationException){complete=false;}
    if(current.ContainsKey(own)){r.Ram=bytes;if(previousAt>0&&now>previousAt&&complete&&previous.Keys.All(current.ContainsKey))r.Cpu=Math.Max(0,Math.Min(100,100.0*delta/TimeSpan.TicksPerSecond/((now-previousAt)/(double)Stopwatch.Frequency)/Math.Max(1,Environment.ProcessorCount)));}
   }catch{}
   previous.Clear();foreach(var p in current)previous[p.Key]=p.Value;previousAt=now;
   if(DateTime.UtcNow>=nextGpu){nextGpu=DateTime.UtcNow.AddSeconds(busy?2:8);lastGpu=ReadGpu();}
   r.Gpu=lastGpu.Gpu;r.UsedMiB=lastGpu.UsedMiB;r.TotalMiB=lastGpu.TotalMiB;r.Temperature=lastGpu.Temperature;r.GpuName=lastGpu.GpuName;return r;
  }
  static double? Number(string s){double n;if(Double.TryParse(s.Trim(),NumberStyles.Float,CultureInfo.InvariantCulture,out n)&&!Double.IsNaN(n)&&!Double.IsInfinity(n)&&n>=0)return n;return null;}
  public static ResourceReading50 ParseGpu(string text){
   // On multi-GPU systems display the busiest reported NVIDIA card, consistently.
   ResourceReading50 best=null;foreach(var line in (text??"").Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)){
    var a=line.Split(',');if(a.Length!=5)continue;var gpu=Number(a[1]);var used=Number(a[2]);var total=Number(a[3]);
    if(!gpu.HasValue||gpu.Value>100||!used.HasValue||!total.HasValue||total.Value<=0||used.Value>total.Value)continue;
    if(best==null||gpu.Value>best.Gpu.Value)best=new ResourceReading50{GpuName=a[0].Trim(),Gpu=gpu,UsedMiB=used,TotalMiB=total,Temperature=Number(a[4])};
   }return best??new ResourceReading50();
  }
  ResourceReading50 ReadGpu(){
   try{
    if(!smiSearched){smiSearched=true;var candidates=new[]{Path.Combine(Environment.SystemDirectory,"nvidia-smi.exe"),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"NVIDIA Corporation","NVSMI","nvidia-smi.exe")};smi=candidates.FirstOrDefault(File.Exists);}
    if(String.IsNullOrEmpty(smi))return new ResourceReading50();
    using(var p=new Process{StartInfo=new ProcessStartInfo(smi,"--query-gpu=name,utilization.gpu,memory.used,memory.total,temperature.gpu --format=csv,noheader,nounits"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true}}){
     if(!p.Start())return new ResourceReading50();var stdout=p.StandardOutput.ReadToEndAsync();var stderr=p.StandardError.ReadToEndAsync();if(!p.WaitForExit(1200)){try{p.Kill();}catch{}return new ResourceReading50();}if(p.ExitCode!=0||!Task.WaitAll(new Task[]{stdout,stderr},200))return new ResourceReading50();return ParseGpu(stdout.Result);
    }
   }catch{return new ResourceReading50();}
  }
 }
 public partial class MainForm {
  void BuildResourceBar50(){
   metricBar50=new TableLayoutPanel{Name="resourceBar50",Dock=DockStyle.Fill,ColumnCount=4,RowCount=1,Margin=new Padding(2,0,0,0)};
   metrics50=new Label[4];string[] labels={"CPU BÉO","RAM BÉO","GPU NVIDIA","VRAM NVIDIA"};
   for(int i=0;i<4;i++){metricBar50.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,25));metrics50[i]=new Label{Name="metric50_"+i,Text=labels[i]+"  —",TextAlign=ContentAlignment.MiddleCenter,AutoEllipsis=true,Dock=DockStyle.Fill,Font=new Font("Segoe UI",9),Tag="muted",Margin=new Padding(2)};metricBar50.Controls.Add(metrics50[i],i,0);}
   tips50.SetToolTip(metrics50[0],"CPU của BÉO và tiến trình con, theo % toàn bộ luồng CPU. — nếu chưa đo được.");
   tips50.SetToolTip(metrics50[1],"RAM working set của BÉO và tiến trình con; có thể gồm bộ nhớ chia sẻ.");
   tips50.SetToolTip(metrics50[2],"Mức sử dụng toàn card NVIDIA, không phải riêng BÉO. — nếu không đo được.");
   tips50.SetToolTip(metrics50[3],"VRAM toàn card NVIDIA, không phải riêng BÉO.");
  }
  void StartMetrics50(){
   metricTimer50=new Timer{Interval=2000};metricTimer50.Tick+=async(s,e)=>await SampleMetrics50();Shown+=(s,e)=>{metricTimer50.Start();};
   FormClosed+=(s,e)=>{metricTimer50.Stop();metricTimer50.Dispose();tips50.Dispose();};
  }
  async Task SampleMetrics50(){
   if(sampling50||IsDisposed||beoClosing||tabs.SelectedTab!=batchPage)return;
   sampling50=true;try{bool running=busy;var r=await Task.Run(()=>sampler50.Read(running));if(IsDisposed||beoClosing)return;
    metrics50[0].Text="CPU BÉO  "+(r.Cpu.HasValue?r.Cpu.Value.ToString("0")+"%":"—");
    metrics50[1].Text="RAM BÉO  "+(r.Ram.HasValue?(r.Ram.Value/1073741824.0).ToString("0.0")+" GB":"—");
    metrics50[2].Text="GPU NVIDIA  "+(r.Gpu.HasValue?r.Gpu.Value.ToString("0")+"%":"—");
    metrics50[3].Text="VRAM NVIDIA  "+(r.TotalMiB.HasValue?(r.UsedMiB.Value/1024).ToString("0.0")+"/"+(r.TotalMiB.Value/1024).ToString("0.0")+" GB":"—");
    if(r.Gpu.HasValue)tips50.SetToolTip(metrics50[2],r.GpuName+(r.Temperature.HasValue?" · "+r.Temperature.Value.ToString("0")+"°C":"")+" · toàn card, không riêng BÉO");
    else tips50.SetToolTip(metrics50[2],"Không có số liệu NVIDIA; không suy đoán GPU đang dùng CPU hay 0%.");
   }catch{}finally{sampling50=false;}
  }
 }
}
