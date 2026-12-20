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

[assembly: AssemblyVersion("5.1.0.0")]
[assembly: AssemblyFileVersion("5.1.0.0")]
[assembly: AssemblyProduct("BÉO Voice Studio Lite Full Offline")]
[assembly: AssemblyTitle("BÉO Voice Studio Lite 5.1 Full Setup")]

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
 const string AppName="BÉO Voice Studio Lite 5.1";
 static readonly string Source=AppDomain.CurrentDomain.BaseDirectory;
 static readonly string VvTarget=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"V15VoiceStudio","voicevox","cpu-0.26.2");
 static readonly string[] Groups={"app","gpu","voicevox"};
 static readonly Dictionary<string,List<Record>> Parts=new Dictionary<string,List<Record>>();
 static readonly Dictionary<string,Dictionary<string,Record>> Files=new Dictionary<string,Dictionary<string,Record>>();
 static readonly Encoding Utf8=new UTF8Encoding(false,true);
 static string LogPath;
 internal static string Hash(Stream f){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(f)).Replace("-","").ToLowerInvariant();}
 static string Hex(byte[] hash){return BitConverter.ToString(hash).Replace("-","").ToLowerInvariant();}
 static void Log(string t){if(LogPath!=null)File.AppendAllText(LogPath,t+Environment.NewLine,Utf8);Console.WriteLine(t);}
 static void LoadManifest(){
  foreach(var group in Groups){Parts.Add(group,new List<Record>());Files.Add(group,new Dictionary<string,Record>(StringComparer.OrdinalIgnoreCase));}
  using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("BEO.FullManifest"),Utf8)){
   string line;
   while((line=reader.ReadLine())!=null){
    var c=line.Split('\t');long size;
    if(c.Length!=5||!Parts.ContainsKey(c[1])||!Int64.TryParse(c[3],out size)||size<0||c[4].Length!=64||c[4].Any(v=>!"0123456789abcdef".Contains(v)))throw new IOException("Invalid embedded manifest");
    var r=new Record{Group=c[1],Name=c[2],Size=size,Hash=c[4]};
    if(c[0]=="part"){
     if(r.Name!="BEO_5.1_"+r.Group+"."+(Parts[r.Group].Count+1).ToString("000")||size<=0)throw new IOException("Invalid part manifest");
     Parts[r.Group].Add(r);
    }else if(c[0]=="file"){Relative(r.Name);Files[r.Group].Add(r.Name,r);}
    else throw new IOException("Invalid manifest kind");
   }
  }
  foreach(var g in Groups)if(Parts[g].Count==0||Files[g].Count==0)throw new IOException("Incomplete manifest");
  if(Files["app"].Keys.Intersect(Files["gpu"].Keys,StringComparer.OrdinalIgnoreCase).Any())throw new IOException("Overlapping payload");
 }
 static string Relative(string name) {
  if(String.IsNullOrEmpty(name)||name.StartsWith("/")||name.Contains("\\")||name.Contains(":"))throw new IOException("Invalid archive path");
  var pieces=name.TrimEnd('/').Split('/');
  foreach(string part in pieces){
   if(part.Length==0||part=="."||part==".."||part.EndsWith(".")||part.EndsWith(" ")||part.IndexOfAny(Path.GetInvalidFileNameChars())>=0||System.Text.RegularExpressions.Regex.IsMatch(part,@"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(?:\.|$)",System.Text.RegularExpressions.RegexOptions.IgnoreCase))throw new IOException("Invalid archive path: "+name);
  }
  return String.Join(Path.DirectorySeparatorChar.ToString(),pieces);
 }
 static string Resolve(string root,string relative){
  string basePath=Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
  string result=Path.GetFullPath(Path.Combine(basePath,Relative(relative)));
  if(!result.StartsWith(basePath,StringComparison.OrdinalIgnoreCase))throw new IOException("Archive path traversal");
  return result;
 }
 static void ParentSafe(string path){
  for(var p=new DirectoryInfo(path);p!=null;p=p.Parent){
   if(p.Exists&&(p.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("Không cài vào đường dẫn liên kết: "+p.FullName);
  }
 }
 static bool ValidVoicevox(){
  return Directory.Exists(VvTarget)&&File.Exists(Path.Combine(VvTarget,"run.exe"))&&Directory.Exists(Path.Combine(VvTarget,"engine_internal"))&&File.Exists(Path.Combine(VvTarget,"ready.sha256"))&&File.ReadAllText(Path.Combine(VvTarget,"ready.sha256"))==VVHash;
 }
 static void Space(string app,bool vv){
  var needs=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
  string a=Path.GetPathRoot(app),b=Path.GetPathRoot(VvTarget);
  needs[a]=Files["app"].Values.Sum(x=>x.Size)+Files["gpu"].Values.Sum(x=>x.Size)+512L*1024*1024;
  if(vv){if(!needs.ContainsKey(b))needs[b]=512L*1024*1024;needs[b]+=Files["voicevox"].Values.Sum(x=>x.Size);}
  foreach(var x in needs)if(new DriveInfo(x.Key).AvailableFreeSpace<x.Value)throw new IOException("Ổ "+x.Key+" cần trống ít nhất "+Math.Ceiling(x.Value/1073741824.0)+" GB.");
 }
 static void Extract(string group,Stream archive,string root,Action<string> status){
  var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  byte[] block=new byte[1024*1024];long total=0,expected=Files[group].Values.Sum(x=>x.Size);int last=-1;
  using(var zip=new ZipArchive(archive,ZipArchiveMode.Read,true)){
   foreach(var e in zip.Entries){
    var path=Resolve(root,e.FullName);
    if(e.Name.Length==0){Directory.CreateDirectory(path);continue;}
    Record r;
    if(!Files[group].TryGetValue(e.FullName,out r)||!seen.Add(e.FullName)||r.Name!=e.FullName||e.Length!=r.Size)throw new IOException("Manifest không khớp: "+e.FullName);
    Directory.CreateDirectory(Path.GetDirectoryName(path));
    long written=0;
    using(var input=e.Open())using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))using(var h=SHA256.Create()){
     int n;while((n=input.Read(block,0,block.Length))>0){
      written+=n;if(written>r.Size)throw new IOException("Tệp vượt kích thước");
      output.Write(block,0,n);h.TransformBlock(block,0,n,block,0);total+=n;
      int percent=(int)(100*total/Math.Max(1,expected));
      if(percent!=last){last=percent;status("Đang cài "+group+" · "+percent+"%");}
     }
     h.TransformFinalBlock(new byte[0],0,0);
     if(written!=r.Size||Hex(h.Hash)!=r.Hash)throw new IOException("Sai SHA-256: "+e.FullName);
    }
   }
  }
  if(seen.Count!=Files[group].Count||total!=expected)throw new IOException("Thiếu nội dung: "+group);
 }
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
 static void Clean(string d){try{if(d!=null&&Directory.Exists(d))Directory.Delete(d,true);}catch{}}
 internal static void Install(string requested,Action<string> info){
  if(!Environment.Is64BitOperatingSystem)throw new IOException("Cần Windows 64-bit.");
  using(var key=Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full")){
   if(key==null||Convert.ToInt32(key.GetValue("Release",0))<378389)throw new IOException("Cần .NET Framework 4.5 trở lên (Windows 10/11).");
  }
  var target=Path.GetFullPath(requested.Trim()).TrimEnd(Path.DirectorySeparatorChar);
  if(target.Length<=3||Directory.Exists(target)||File.Exists(target))throw new IOException("Chọn thư mục mới chưa tồn tại. Dùng cập nhật ZIP cho BÉO đã cài.");
  var parent=Path.GetDirectoryName(target);
  ParentSafe(parent);ParentSafe(VvTarget);
  bool already=ValidVoicevox();
  if((Directory.Exists(VvTarget)||File.Exists(VvTarget))&&!already)throw new IOException("Đã có thư mục VOICEVOX chưa xác minh. Giữ nguyên dữ liệu tại: "+VvTarget+"; hãy đổi tên thư mục đó rồi thử lại.");
  Space(target,!already);
  string stage=null,vvStage=null;bool vvMoved=false,committed=false;
  var streams=new Dictionary<string,SegmentStream>();
  try{
   // All parts must be present and authenticated before any installation data is written.
   foreach(var g in Groups)streams.Add(g,new SegmentStream(Parts[g],Source,info));
   Directory.CreateDirectory(parent);
   stage=Path.Combine(parent,".beo-install-"+Guid.NewGuid().ToString("N"));
   Directory.CreateDirectory(stage);
   Extract("app",streams["app"],stage,info);Extract("gpu",streams["gpu"],stage,info);
   if(!already){
    var home=Path.GetDirectoryName(VvTarget);Directory.CreateDirectory(home);
    vvStage=Path.Combine(home,".beo-install-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(vvStage);
    Extract("voicevox",streams["voicevox"],vvStage,info);
    File.WriteAllText(Path.Combine(vvStage,"ready.sha256"),VVHash,new UTF8Encoding(false));
   }else info("Giữ nguyên bộ VOICEVOX đã cài.");
   // Commit by same-volume directory rename. Never replace any existing installation.
   if(Directory.Exists(target)||File.Exists(target))throw new IOException("Thư mục đích vừa được tạo; không ghi đè.");
   if(!already){if(Directory.Exists(VvTarget)||File.Exists(VvTarget))throw new IOException("VOICEVOX vừa được cài bởi tác vụ khác.");Directory.Move(vvStage,VvTarget);vvMoved=true;}
   Directory.Move(stage,target);committed=true;
   try{
    string desktop=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
    string programs=Environment.GetFolderPath(Environment.SpecialFolder.Programs);
    var app=Path.Combine(target,"V15VoiceStudio.exe");
    if(Directory.Exists(desktop))Shortcut(Path.Combine(desktop,AppName+".lnk"),app,target);
    if(Directory.Exists(programs))Shortcut(Path.Combine(programs,AppName+".lnk"),app,target);
   }catch(Exception e){info("Đã cài; không tạo được lối tắt: "+e.Message);}
   info("Cài thành công: "+target);
  }finally{
   foreach(var f in streams.Values)f.Dispose();
   Clean(stage);Clean(vvStage);
   if(vvMoved&&!committed){try{Directory.Move(VvTarget,vvStage);Clean(vvStage);}catch{info("Dữ liệu VOICEVOX đã xác minh được giữ tại "+VvTarget);}}
  }
 }
 [STAThread] static int Main(string[] args){
  try{
   if(args.Length==4&&args[0]=="--install"&&args[2]=="--accept-licenses")LogPath=Path.GetFullPath(args[3]);
   LoadManifest();
   using(var mutex=new Mutex(false,@"Local\BEO_Full_Setup_510")){
    bool acquired=false;try{try{acquired=mutex.WaitOne(0);}catch(AbandonedMutexException){acquired=true;}
     if(!acquired)throw new IOException("Một bộ cài BÉO khác đang hoạt động.");
     if(args.Length>0){
      if(args.Length!=4||args[0]!="--install"||args[2]!="--accept-licenses")throw new ArgumentException("Invalid setup arguments.");
      Install(args[1],Log);return 0;
     }
     Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
     using(var f=new SetupForm())Application.Run(f);
     return 0;
    }finally{if(acquired)mutex.ReleaseMutex();}
   }
  }catch(Exception e){if(args.Length==0)MessageBox.Show(e.Message,AppName,MessageBoxButtons.OK,MessageBoxIcon.Error);else Log(e.ToString());return 1;}
 }
 sealed class SetupForm:Form {
  readonly TextBox path=new TextBox();
  readonly Label progress=new Label();
  readonly Button install=new Button(),browse=new Button();
  readonly CheckBox consent=new CheckBox();
  bool running,done;
  public SetupForm(){
   Text="BÉO Voice Studio Lite · Full Offline 5.1";StartPosition=FormStartPosition.CenterScreen;ClientSize=new Size(640,330);MinimumSize=new Size(656,369);
   Font=new Font("Segoe UI",10);BackColor=Color.WhiteSmoke;
   var title=new Label{Text="Cài BÉO Voice Studio Lite 5.1",Font=new Font("Segoe UI",18,FontStyle.Bold),AutoSize=true,Location=new Point(20,16)};
   var copy=new Label{Text="Kokoro, LibriTTS, Kitten, Piper, VOICEVOX và CUDA ONNX.\r\nĐặt đủ các phần BEO_5.1_* cạnh EXE. Không cần Internet khi cài.",Location=new Point(22,58),Size=new Size(595,48)};
   path.Location=new Point(22,126);path.Width=470;path.Text=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BEO Voice Studio Lite 5.1");
   browse.Text="Chọn ổ / thư mục";browse.Location=new Point(500,124);browse.Size=new Size(118,29);
   browse.Click+=(s,e)=>{using(var d=new FolderBrowserDialog()){if(d.ShowDialog()==DialogResult.OK)path.Text=Path.Combine(d.SelectedPath,"BEO Voice Studio Lite 5.1");}};
   var label=new Label{Text="Thư mục cài mới (không ghi đè):",Location=new Point(22,103),AutoSize=true}; 
   consent.Text="Tôi đồng ý điều khoản riêng của các model, bao gồm VOICEVOX.";consent.Location=new Point(22,164);consent.Size=new Size(600,29);
   var terms=new LinkLabel{Text="Điều khoản VOICEVOX (mở trang chính thức)",AutoSize=true,Location=new Point(22,195)};
   terms.LinkClicked+=(s,e)=>{try{Process.Start("https://voicevox.hiroshiba.jp/term/");}catch{}};
   progress.Text="Sẵn sàng. Hãy chọn thư mục cài.";progress.Location=new Point(22,230);progress.Size=new Size(596,45);
   install.Text="CÀI ĐẶT";install.Location=new Point(465,280);install.Size=new Size(153,34);install.BackColor=Color.FromArgb(53,82,169);install.ForeColor=Color.White;install.FlatStyle=FlatStyle.Flat;install.Enabled=false;
   consent.CheckedChanged+=(s,e)=>{if(!running&&!done)install.Enabled=consent.Checked;};
   install.Click+=async(s,e)=>{
    if(done){try{Process.Start(new ProcessStartInfo(Path.Combine(path.Text,"V15VoiceStudio.exe")){WorkingDirectory=path.Text});Close();}catch(Exception err){MessageBox.Show(err.Message);}return;}
    running=true;install.Enabled=browse.Enabled=path.Enabled=consent.Enabled=false;var dest=path.Text;
    try{await Task.Run(()=>Setup.Install(dest,msg=>BeginInvoke(new Action(()=>progress.Text=msg))));done=true;install.Text="MỞ BÉO";}
    catch(Exception err){progress.Text="Chưa cài: "+err.Message;MessageBox.Show(err.Message,AppName,MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    finally{running=false;install.Enabled=consent.Checked;path.Enabled=browse.Enabled=consent.Enabled=!done;}
   };
   FormClosing+=(s,e)=>{if(running){e.Cancel=true;MessageBox.Show("Đang kiểm tra hoặc cài dữ liệu. Vui lòng chờ hoàn tất.");}};
   Controls.AddRange(new Control[]{title,copy,label,path,browse,consent,terms,progress,install});
  }
 }
}
