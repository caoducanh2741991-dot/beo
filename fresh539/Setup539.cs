using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Reflection;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;

[assembly: AssemblyVersion("5.3.9.1")]
[assembly: AssemblyFileVersion("5.3.9.1")]
[assembly: AssemblyProduct("BÉO Voice Studio Lite Setup")]
[assembly: AssemblyTitle("BÉO Voice Studio Lite 5.3.9 Setup")]

internal sealed class Record {
 public string Group,Name,Hash;
 public long Size;
}
internal sealed class SegmentStream : Stream {
 readonly List<FileStream> files=new List<FileStream>();
 readonly List<long> offsets=new List<long>();
 long length,pos;
 public SegmentStream(IEnumerable<Record> parts,string dir,Action<string> status) {
  try {
   foreach(var part in parts){
    var p=Path.Combine(dir,part.Name);
    if(!File.Exists(p))throw new IOException("Thiếu tệp: "+part.Name);
    var f=new FileStream(p,FileMode.Open,FileAccess.Read,FileShare.Read);
    files.Add(f);offsets.Add(length);
    status("Kiểm tra SHA-256: "+part.Name);
    if(f.Length!=part.Size||Setup.Hash(f)!=part.Hash)throw new IOException("Tệp lỗi hoặc tải thiếu: "+part.Name);
    f.Position=0;length=checked(length+f.Length);
   }
   if(files.Count==0)throw new IOException("Missing archive segments.");
  } catch {Dispose();throw;}
 }
 public override bool CanRead{get{return true;}}
 public override bool CanSeek{get{return true;}}
 public override bool CanWrite{get{return false;}}
 public override long Length{get{return length;}}
 public override long Position{get{return pos;}set{Seek(value,SeekOrigin.Begin);}}
 public override long Seek(long n,SeekOrigin origin){
  long next=origin==SeekOrigin.Begin?n:origin==SeekOrigin.Current?checked(pos+n):checked(length+n);
  if(next<0)throw new IOException("Negative position");pos=next;return pos;
 }
 public override int Read(byte[] buffer,int offset,int count){
  if(count==0||pos>=length)return 0;
  int total=0;
  while(count>0&&pos<length){
   int i=offsets.Count-1;while(offsets[i]>pos)i--;
   var f=files[i];long local=pos-offsets[i];
   f.Position=local;int n=f.Read(buffer,offset, (int)Math.Min(count,f.Length-local));
   if(n==0)throw new EndOfStreamException();
   total+=n;offset+=n;count-=n;pos+=n;
  }
  return total;
 }
 public override void Flush(){}
 public override void Write(byte[] b,int o,int n){throw new NotSupportedException();}
 public override void SetLength(long n){throw new NotSupportedException();}
 protected override void Dispose(bool disposing){if(disposing){foreach(var f in files)f.Dispose();files.Clear();}base.Dispose(disposing);}
}

internal static class Setup {
 const string VVHash="82B65585A733AFC8BC8FE48AF998F0145AF88936835FF6CE73DC7254CA74A5D2";
 static void Shortcut(string path,string target,string working){
  var shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
  var link=shell.GetType().InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[]{path});
  try {
   if(File.Exists(path)){
    string old=(string)link.GetType().InvokeMember("TargetPath",BindingFlags.GetProperty,null,link,null);
    if(!String.Equals(old,target,StringComparison.OrdinalIgnoreCase))return;
   }
   link.GetType().InvokeMember("TargetPath",BindingFlags.SetProperty,null,link,new object[]{target});
   link.GetType().InvokeMember("WorkingDirectory",BindingFlags.SetProperty,null,link,new object[]{working});
   link.GetType().InvokeMember("Save",BindingFlags.InvokeMethod,null,link,null);
  }finally{System.Runtime.InteropServices.Marshal.FinalReleaseComObject(link);System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell);}
 }
 const string Repo="https://github.com/caoducanh2741991-dot/beo/releases/download/v5.1.0-full-offline/";
 static string Hex(byte[] b){return BitConverter.ToString(b).Replace("-","").ToLowerInvariant();}
 public static string Hash(Stream st){using(var h=SHA256.Create())return Hex(h.ComputeHash(st));}
 static bool Verified(string path,string digest){if(!File.Exists(path))return false;using(var f=File.OpenRead(path))return Hash(f)==digest;}
 static void Download(string dir,string name,string hash,Action<string> show){
  string path=Path.Combine(dir,name);
  if(Verified(path,hash))return;
  for(int attempt=1;;attempt++){
   string tmp=path+"."+Guid.NewGuid().ToString("N");
   try{
    show("Đang kết nối · "+name+" · lần "+attempt);
    var request=(System.Net.HttpWebRequest)System.Net.WebRequest.Create(Repo+name);
    request.UserAgent="BEO-Setup/5.3.9";request.Timeout=90000;request.ReadWriteTimeout=90000;
    using(var res=request.GetResponse())using(var src=res.GetResponseStream())using(var dest=File.Open(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
     var buf=new byte[524288];int n;long total=0;int last=-1;
     while((n=src.Read(buf,0,buf.Length))>0){
      dest.Write(buf,0,n);total+=n;if(total>419430400)throw new IOException("Tệp quá lớn.");
      int mb=(int)(total/1048576);
      if(last!=mb){show(name+"  ·  "+mb+" MB"+(res.ContentLength>0?" / "+res.ContentLength/1048576+" MB":""));last=mb;}
     }
    }
    if(!Verified(tmp,hash))throw new IOException("Sai mã SHA-256: "+name);
    if(File.Exists(path))throw new IOException("Tệp tải trước bị lỗi. Hãy đổi tên "+path);
    File.Move(tmp,path);return;
   }catch(Exception ex){if(attempt>=3)throw new IOException(name+" · "+ex.Message,ex);Thread.Sleep(1200);}
   finally{try{File.Delete(tmp);}catch{}}
  }
 }
 static void Extract(Stream src,string dest,bool replace){
  using(var z=new ZipArchive(src,ZipArchiveMode.Read,true)){
   var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   foreach(var e in z.Entries){
    var p=Path.GetFullPath(Path.Combine(dest,e.FullName.Replace('/',Path.DirectorySeparatorChar)));
    if(!p.StartsWith(dest+"\\",StringComparison.OrdinalIgnoreCase)||e.FullName.Contains(":")||!seen.Add(p))throw new IOException("Đường dẫn gói không hợp lệ.");
    if(e.Name.Length==0){Directory.CreateDirectory(p);continue;}
    Directory.CreateDirectory(Path.GetDirectoryName(p));
    using(var input=e.Open())using(var f=File.Open(p,replace?FileMode.Create:FileMode.CreateNew,FileAccess.Write,FileShare.None)){
     input.CopyTo(f);if(f.Length!=e.Length)throw new IOException("Thiếu nội dung: "+e.Name);
    }
   }
  }
 }
 static MemoryStream Overlay(){
  using(var f=File.OpenRead(Assembly.GetExecutingAssembly().Location))using(var r=new BinaryReader(f)){
   f.Position=f.Length-44;int len=r.ReadInt32();string digest=Hex(r.ReadBytes(32));
   if(r.ReadInt64()!=53910017||len<1024||len>150000000||len>f.Length-44)throw new IOException("Gói BÉO thiếu dữ liệu.");
   f.Position=f.Length-len-44;var data=new MemoryStream(r.ReadBytes(len),false);
   if(Hash(data)!=digest)throw new IOException("Gói cài đặt không toàn vẹn. Hãy tải lại.");
   data.Position=0;return data;
  }
 }
 static void Group(string group,string downloads,string target,Action<string> show){
  var parts=new List<Record>();
  using(var file=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("parts.txt"))){
   while(!file.EndOfStream){
    string[] fields=file.ReadLine().Trim().Split(' ');if(!fields[0].StartsWith("BEO_5.1_"+group+"."))continue;
    Download(downloads,fields[0],fields[1],show);
    parts.Add(new Record{Name=fields[0],Hash=fields[1],Size=new FileInfo(Path.Combine(downloads,fields[0])).Length});
   }
  }
  using(var stream=new SegmentStream(parts,downloads,show)){show("Đang giải nén "+group+"…");Extract(stream,target,false);}
 }
 static string Parent(bool local){return local?Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData):@"D:\";}
 static string Install(bool local,bool gpu,bool vv,bool dub,bool qwen,bool test,Action<string> show){
  System.Net.ServicePointManager.SecurityProtocol|=System.Net.SecurityProtocolType.Tls12;
  var parent=Parent(local);
  string target=Path.Combine(parent,"BEO_Studio_539"),baseData=Path.Combine(parent,"BEO_DATA"),data=Path.Combine(baseData,"V15VoiceStudio");
  string downloads=Path.Combine(baseData,"Setup539"), stage=Path.Combine(parent,".beo-setup-"+Guid.NewGuid().ToString("N")),voice=Path.Combine(data,"voicevox","cpu-0.26.2"),vvstage=null;
  string app=Path.Combine(target,"V15VoiceStudio.exe");
  if(File.Exists(target)||Directory.Exists(target))throw new IOException("Đã có thư mục "+target+". Bản cài mới không ghi đè. Nếu đã cài, hãy mở V15VoiceStudio.exe.");
  int gb=3+(gpu?7:0)+(vv?5:0)+(dub?16:0)+(qwen?4:0);
  if(new DriveInfo(Path.GetPathRoot(parent)).AvailableFreeSpace<gb*1073741824L)throw new IOException("Cần trống ít nhất "+gb+" GB.");
  bool installed=false;
  try{
   using(var update=Overlay()){
    Directory.CreateDirectory(downloads);Directory.CreateDirectory(stage);
    Group("app",downloads,stage,show);
    if(gpu)Group("gpu",downloads,stage,show);
    show("Đang cài BÉO 5.3.9…");Extract(update,stage,true);
   }
   string exe=Path.Combine(stage,"V15VoiceStudio.exe");
   if(FileVersionInfo.GetVersionInfo(exe).FileVersion!="5.3.9.1")throw new IOException("Sai phiên bản.");
   foreach(var file in new[]{"model/model.onnx","model/voices.bin","model/tokens.txt","voice_profiles.tsv","source/media/ffmpeg.exe","engine/sherpa-onnx-offline-tts.exe","V15Updater.exe","source/dub/dubbing_worker.py","source/dub/edit536.py","source/dub/publish537.py","source/dub/setup_dub.py","source/dub/preview534.py","source/dub/captions533.py","source/dub/auto532.py"}){
    var info=new FileInfo(Path.Combine(stage,file));if(!info.Exists||info.Length==0)throw new IOException("Thiếu "+file);
   }
   File.WriteAllText(Path.Combine(stage,"fresh539.flag"),"5.3.9");
   if(local)File.WriteAllText(Path.Combine(stage,"local-storage.flag"),"1");
   if(vv&&!Directory.Exists(voice)){
    Directory.CreateDirectory(Path.GetDirectoryName(voice));
    vvstage=Path.Combine(Path.GetDirectoryName(voice),".vv-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(vvstage);
    Group("voicevox",downloads,vvstage,show);
    if(!File.Exists(Path.Combine(vvstage,"run.exe")))throw new IOException("Thiếu VOICEVOX.");
    File.WriteAllText(Path.Combine(vvstage,"ready.sha256"),VVHash);Directory.Move(vvstage,voice);
   }
   Directory.CreateDirectory(Path.Combine(data,"text_audio"));
   Directory.Move(stage,target);installed=true;
   show("Đang hoàn tất…");
   if(!test){
    try{foreach(var loc in new[]{Environment.SpecialFolder.DesktopDirectory,Environment.SpecialFolder.Programs}){
     string dir=Environment.GetFolderPath(loc);if(Directory.Exists(dir))Shortcut(Path.Combine(dir,"BÉO Voice Studio 5.3.9.lnk"),app,target);
    }}catch(Exception e){show("Không tạo được lối tắt · "+e.Message);}
    try{using(var reg=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\V15VoiceStudio")){reg.SetValue("DisplayName","BÉO Voice Studio Lite");reg.SetValue("InstallLocation",target);reg.SetValue("DisplayVersion","5.3.9.1");reg.SetValue("DisplayIcon",app);}}catch{}
   }
   return app;
  }finally{
   try{if(Directory.Exists(stage))Directory.Delete(stage,true);if(vvstage!=null&&Directory.Exists(vvstage))Directory.Delete(vvstage,true);}catch{}
   if(installed&&!test)try{foreach(var path in Directory.GetFiles(downloads,"BEO_5.1_*"))if(System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(path),@"^BEO_5\.1_(app|gpu|voicevox)\.00[1-5]$"))File.Delete(path);}catch{}
  }
 }
 [STAThread]static int Main(string[] args){
  if(args.Contains("--verify-install")){
   try{Console.WriteLine(Install(args.Contains("--local"),args.Contains("--gpu"),args.Contains("--vv"),false,false,true,Console.WriteLine));return 0;}
   catch(Exception e){Console.Error.WriteLine(e);return 1;}
  }
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  var f=new Form{Text="BÉO Voice Studio Lite  ·  5.3.9",StartPosition=FormStartPosition.CenterScreen,ClientSize=new Size(650,490),Font=new Font("Segoe UI",10),BackColor=Color.White,AutoScroll=true,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog,Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath)};
  var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(24,14,16,12)};
  f.Controls.Add(panel);
  var title=new Label{Text="Cài BÉO trên máy mới",Font=new Font("Segoe UI",18,FontStyle.Bold),AutoSize=true,ForeColor=Color.FromArgb(32,49,78)};panel.Controls.Add(title);
  panel.Controls.Add(new Label{Text="Cần Internet để tải bộ giọng, model và FFmpeg. Giữ nguyên bản cài cũ.",AutoSize=true,Margin=new Padding(4,6,0,12)});
  var drive=new ComboBox{Width=560,DropDownStyle=ComboBoxStyle.DropDownList};
  bool d=false;try{d=Directory.Exists(@"D:\")&&new DriveInfo("D").DriveType==DriveType.Fixed;}catch{}
  if(d)drive.Items.Add(@"Ổ D  ·  D:\BEO_Studio_539   /   D:\BEO_DATA");
  drive.Items.Add("Theo tài khoản Windows  ·  %LOCALAPPDATA%");drive.SelectedIndex=0;panel.Controls.Add(drive);
  Func<string,bool,CheckBox> add=(text,yes)=>{var box=new CheckBox{AutoSize=true,Text=text,Checked=yes,Margin=new Padding(4,8,2,3)};panel.Controls.Add(box);return box;};
  var dub=add("Lồng tiếng Trung → Mỹ và Auto Edit  ·  tải khi BÉO mở lần đầu",true);
  var qwen=add("Qwen 4B  ·  biên tập lời Mỹ, tải thêm khoảng 2,53 GB",false);
  var gpu=add("NVIDIA CUDA  ·  chỉ chọn nếu có card và driver tương thích",false);
  var vv=add("VOICEVOX CPU  ·  giọng Nhật bổ sung",false);
  var terms=new LinkLabel{Text="Điều khoản VOICEVOX",AutoSize=true};terms.LinkClicked+=(s,e)=>Process.Start("https://voicevox.hiroshiba.jp/term/");panel.Controls.Add(terms);
  var note=new Label{AutoSize=true,MaximumSize=new Size(575,0),Margin=new Padding(4,10,0,6)};panel.Controls.Add(note);
  var bar=new ProgressBar{Width=547,Height=9};panel.Controls.Add(bar);
  var go=new Button{Text="Cài đặt",Width=220,Height=42,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(52,78,183),ForeColor=Color.White,Margin=new Padding(4,12,0,0)};panel.Controls.Add(go);
  EventHandler change=(s,e)=>{qwen.Enabled=dub.Checked;if(!dub.Checked)qwen.Checked=false;note.Text="Cần trống ít nhất "+(3+(dub.Checked?16:0)+(qwen.Checked?4:0)+(gpu.Checked?7:0)+(vv.Checked?5:0))+" GB. "+(vv.Checked?"Chọn cài đặt nếu bạn đồng ý điều khoản VOICEVOX.":"Kokoro, Logan, Piper, Kitten và LibriTTS đi kèm.");};
  foreach(var box in new[]{dub,qwen,gpu,vv})box.CheckedChanged+=change;change(null,null);
  bool running=false;
  f.FormClosing+=(s,e)=>{if(running)e.Cancel=true;};
  go.Click+=async(s,e)=>{
   bool local=!d||drive.SelectedIndex!=0,ng=gpu.Checked,nv=vv.Checked,nd=dub.Checked,nq=qwen.Checked;
   running=true;panel.Enabled=false;bar.Style=ProgressBarStyle.Marquee;note.Text="Đang kiểm tra bộ cài…";
   try{
    string app=await Task.Run(()=>Install(local,ng,nv,nd,nq,false,t=>f.BeginInvoke((Action)(()=>note.Text=t))));
    running=false;
    Process.Start(new ProcessStartInfo(app,nd?"--fresh-dub"+(ng?" --fresh-cuda":"")+(nq?" --fresh-qwen":""):""){WorkingDirectory=Path.GetDirectoryName(app)});
    f.Close();
   }catch(Exception ex){running=false;panel.Enabled=true;bar.Style=ProgressBarStyle.Blocks;note.Text="Chưa hoàn tất. Kiểm tra kết nối và thử lại.";MessageBox.Show(f,ex.Message,"Cài BÉO");}
  };
  Application.Run(f);return 0;
 }
}
