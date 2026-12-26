namespace V15Voice {
 using System.Xml.Linq;
 using System.Text.RegularExpressions;
 public sealed class Cleanup539 {
  public sealed class Item {public string FilePath; public long Ticks,Size;}
  public sealed class Plan {
   public int Mode,Skipped,Deleted; public long Bytes,Freed; public bool Protected;
   public List<Item> Items=new List<Item>();
   public string Summary(bool done){
    return (done?"Đã dọn "+Deleted+" tệp · "+SizeText(Freed):"Có thể dọn "+Items.Count+" tệp · "+SizeText(Bytes))+
      (Protected?"\r\nGiữ cache TXT do có khóa giọng hoặc chưa xác minh được dự án.":"")+
      (Skipped==0?"":"\r\nBỏ qua "+Skipped+" mục đang dùng, thay đổi hoặc không đọc được.");
   }
   static string SizeText(long n){return n>=1073741824?(n/1073741824d).ToString("0.00")+" GB":(n/1048576d).ToString("0.00")+" MB";}
  }
  public static readonly string[] Modes={"Tất cả cache có thể tạo lại","Cũ hơn 7 ngày","Cũ hơn 1 tháng"};
  static string Home {get{return BeoStorage.Cache537.Home;}}
  static string Root {get{return BeoStorage.Cache537.Root;}}
  static string Settings {get{return Path.Combine(Home,"cache539.xml");}}
  static string Log {get{return Path.Combine(Home,"cleanup539.txt");}}
  const string Hash=@"[a-f0-9]{64}",Id=@"[a-f0-9]{32}";
  static bool Match(string s,string r){return Regex.IsMatch(s,@"\A(?:"+r+@")\z",RegexOptions.CultureInvariant|RegexOptions.IgnoreCase);}
  static bool Plain(string path){
   return (File.GetAttributes(path)&FileAttributes.ReparsePoint)==0;
  }
  static bool SafePath(string p,string root){
   string limit=Path.GetFullPath(root).TrimEnd('\\');
   string cur=Path.GetFullPath(p);
   if(!cur.StartsWith(limit+"\\",StringComparison.OrdinalIgnoreCase))return false;
   while(cur!=null){
    if(!Plain(cur))return false;
    if(cur.Equals(limit,StringComparison.OrdinalIgnoreCase))return true;
    cur=Path.GetDirectoryName(cur);
   }
   return false;
  }
  public static bool Locks(string home){
   try{
    foreach(string name in new[]{"queue.xml","prose_project.xml","queue.xml.bak","prose_project.xml.bak"}){
     var path=Path.Combine(home,name);
     if(!File.Exists(path))continue;
     if(!Plain(path)||new FileInfo(path).Length>67108864)return true;
     var opts=new System.Xml.XmlReaderSettings{DtdProcessing=System.Xml.DtdProcessing.Prohibit,XmlResolver=null};
     using(var read=System.Xml.XmlReader.Create(path,opts))
      while(read.Read())if(read.NodeType==System.Xml.XmlNodeType.Element&&!String.IsNullOrWhiteSpace(read.GetAttribute("voiceLock")))return true;
    }
    return false;
   }catch{return true;}
  }
  static bool Multiple(){
   try{using(var self=Process.GetCurrentProcess()){
    bool other=false;foreach(var p in Process.GetProcessesByName(self.ProcessName))using(p){if(p.Id!=self.Id&&p.MainWindowHandle!=IntPtr.Zero)other=true;}return other;
   }}catch{return true;}
  }
  static DateTime Cut(int mode,DateTime now){
   if(mode==0)return now;
   if(mode==1)return now.AddDays(-7);
   if(mode==2)return now.AddMonths(-1);
   throw new ArgumentOutOfRangeException("mode");
  }
  static bool Allowed(string rel,bool ai,bool protect){
   var p=rel.Split('\\');string n=p[p.Length-1];
   if(ai){
    if(p.Length>=2&&p[0]=="pyc")return Match(n,@"[^\\]+\.cpython-[0-9]+(?:\.opt-[12])?\.pyc");
    if(p.Length>=3&&p[0]=="pip"&&p[1]=="http-v2")return Match(n,@"[0-9a-f]{56}(?:\.body)?");
    if(p.Length==2&&p[0]=="temp")return Match(n,@"(?:beomix|beo_mls_|beo_|beo_speed_|beo-bench413-|\.v15_norm_)"+Id+@"\.wav|\.v15_(?:anchor_)?"+Id+@"\.tmp");
    return false;
   }
   if(p.Length==2&&p[0]=="text_audio")return !protect&&Match(n,Hash+@"\.wav");
   if(p.Length==2&&p[0]=="translation-cache")return Match(n,Hash+@"\.(?:xml(?:\.bak)?|attempt[0-9]+\.txt|verification(?:-fixed)?[0-9]+\.json|validated-response\.json)");
   if(p[0]=="stage-checkpoints"&&((p.Length==3&&Match(p[1],Hash))||(p.Length==4&&p[1]=="locked-cues"&&Match(p[2],Hash))))
    return Match(n,Id+@"(?:-natural)?\.wav|"+(p.Length==3?"stage":"cue")+@"\.xml(?:\.bak)?");
   if(p.Length==5&&p[0]=="dubbing"&&p[1]=="jobs535"&&Match(p[2],Id)&&p[3]=="cue-cache")return Match(n,Hash+@"\.wav");
   if(p.Length==4&&p[0]=="dubbing"&&p[1]=="jobs535"&&Match(p[2],Id))
    return Match(n,@"strip536\.jpg|pv"+Id+@"\.(?:xml|(?:jpg|gif)(?:\.txt)?)");
   return false;
  }
  static bool Eligible(FileInfo info,string root,Plan plan,DateTime cutoff,bool ai){
   var name=info.FullName;
   if(!info.Exists||!SafePath(name,root)||!Allowed(name.Substring(root.Length+1),ai,plan.Protected))return false;
   if((info.Attributes&(FileAttributes.ReadOnly|FileAttributes.System))!=0||info.LastWriteTimeUtc>=cutoff)return false;
   if(!ai&&File.Exists(name+".previous"))return false;
   return true;
  }
  static void ScanFolder(string root,string sub,Plan plan,DateTime cutoff,bool ai,int depth){
   string dir=Path.Combine(root,sub);
   try{
    if(!Directory.Exists(dir)||!SafePath(dir,root))return;
    var here=new DirectoryInfo(dir);
    bool group=sub.StartsWith("stage-checkpoints\\")&&Match(here.Name,Hash);
    var list=new List<Item>();
    foreach(var f in here.EnumerateFiles()){
     if(Eligible(f,root,plan,cutoff,ai))list.Add(new Item{FilePath=f.FullName,Size=f.Length,Ticks=f.LastWriteTimeUtc.Ticks});
     else if(group)return;
    }
    plan.Items.AddRange(list);plan.Bytes+=list.Sum(i=>i.Size);
    if(depth<=0||group)return;
    foreach(var child in here.EnumerateDirectories()){
     if(sub=="stage-checkpoints"&&child.Name!="locked-cues"&&!Match(child.Name,Hash))continue;
     if(sub=="stage-checkpoints\\locked-cues"&&!Match(child.Name,Hash))continue;
     if(sub=="dubbing\\jobs535"&&!Match(child.Name,Id))continue;
     if(sub.StartsWith("dubbing\\jobs535\\")&&child.Name!="cue-cache")continue;
     ScanFolder(root,Path.Combine(sub,child.Name),plan,cutoff,ai,depth-1);
    }
   }catch{plan.Skipped++;}
  }
  public static Plan Scan(int mode,bool locked){
   if(Multiple())throw new IOException("Đóng cửa sổ BÉO thứ hai trước khi dọn.");
   var p=new Plan{Mode=mode,Protected=locked||Locks(Home)};
   var cutoff=Cut(mode,DateTime.UtcNow);
   if(!p.Protected)ScanFolder(Home,"text_audio",p,cutoff,false,0);
   ScanFolder(Home,"stage-checkpoints",p,cutoff,false,2);
   ScanFolder(Home,"translation-cache",p,cutoff,false,0);
   ScanFolder(Home,@"dubbing\jobs535",p,cutoff,false,2);
   ScanFolder(Root,"pyc",p,cutoff,true,24);
   ScanFolder(Root,@"pip\http-v2",p,cutoff,true,6);
   ScanFolder(Root,"temp",p,cutoff,true,0);
   return p;
  }
  public static void Clean(Plan plan,bool locked){
   if(Multiple())throw new IOException("Đang mở nhiều cửa sổ BÉO.");
   plan.Protected|=locked||Locks(Home);
   DateTime cutoff=Cut(plan.Mode,DateTime.UtcNow);
   var folders=new HashSet<string>();
   foreach(var i in plan.Items){
    try{
     bool ai=i.FilePath.StartsWith(Root+"\\",StringComparison.OrdinalIgnoreCase);
     string root=ai?Root:Home;
     var f=new FileInfo(i.FilePath);
     if(!Eligible(f,root,plan,cutoff,ai)||f.Length!=i.Size||f.LastWriteTimeUtc.Ticks!=i.Ticks){plan.Skipped++;continue;}
     using(var test=File.Open(f.FullName,FileMode.Open,FileAccess.Read,FileShare.None)){}
     File.Delete(f.FullName);plan.Freed+=i.Size;plan.Deleted++;
     if(f.FullName.StartsWith(Path.Combine(Home,"stage-checkpoints")+"\\",StringComparison.OrdinalIgnoreCase)&&Match(f.Directory.Name,Hash))folders.Add(f.DirectoryName);
    }catch{plan.Skipped++;}
   }
   foreach(var dir in folders)try{if(SafePath(dir,Home)&&!Directory.EnumerateFileSystemEntries(dir).Any())Directory.Delete(dir,false);}catch{}
   try{if(!File.Exists(Log)||Plain(Log))File.WriteAllText(Log,DateTime.Now.ToString("dd/MM/yyyy HH:mm")+" · "+Modes[plan.Mode]+"\r\n"+plan.Summary(true));}catch{}
  }
  static int AutoMode(){
   var x=StateFiles.Read(Settings);
   return x==null?-1:StateFiles.I(x,"auto",-1);
  }
  public static void Startup(){
   try{
    int mode=AutoMode();if(mode<0||mode>2||Multiple())return;
    var x=StateFiles.Read(Settings);
    if(x==null||(string)x.Attribute("last")==DateTime.Today.ToString("yyyyMMdd"))return;
    var p=Scan(mode,false);Clean(p,false);x.SetAttributeValue("last",DateTime.Today.ToString("yyyyMMdd"));StateFiles.Write(Settings,x);
   }catch{}
  }
  public static void Dialog(Form owner,bool locked){
   using(var f=new Form{Text="BÉO · Dọn cache trên ổ D",Font=new Font("Segoe UI",10),ClientSize=new Size(590,450),StartPosition=FormStartPosition.CenterParent,MaximizeBox=false,MinimizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog,AutoScroll=true}){
    var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(16)};
    f.Controls.Add(panel);
    Action<string> title=t=>panel.Controls.Add(new Label{Text=t,AutoSize=true,MaximumSize=new Size(535,0),Margin=new Padding(4,7,4,4)});
    title("DỌN THỦ CÔNG  ·  Tính theo lần ghi cuối của tệp");
    var choice=new ComboBox{Width=520,DropDownStyle=ComboBoxStyle.DropDownList};choice.Items.AddRange(Modes);choice.SelectedIndex=2;panel.Controls.Add(choice);
    var buttons=new FlowLayoutPanel{Width=540,Height=43};
    var scan=new Button{Text="Quét dung lượng",Width=174,Height=34};
    var clean=new Button{Text="Dọn ngay",Width=135,Height=34,Enabled=false};
    buttons.Controls.Add(scan);buttons.Controls.Add(clean);panel.Controls.Add(buttons);
    var result=new Label{AutoSize=true,MaximumSize=new Size(535,0),Text="Quét để xem số tệp và dung lượng trước khi xóa."};panel.Controls.Add(result);
    title("TỰ ĐỘNG  ·  Lần mở BÉO đầu tiên mỗi ngày");
    var automatic=new ComboBox{Width=520,DropDownStyle=ComboBoxStyle.DropDownList};
    automatic.Items.Add("Tắt");automatic.Items.AddRange(Modes);
    int mode=AutoMode();automatic.SelectedIndex=mode<0||mode>2?0:mode+1;panel.Controls.Add(automatic);
    var save=new Button{Text="Lưu chế độ tự động",Height=35,Width=210};panel.Controls.Add(save);
    title("Giữ model AI, giọng riêng, bản có thể khôi phục, dự án, phụ đề, báo cáo và thành phẩm. Cache đã xóa sẽ được tạo lại khi cần. Lần chạy sau có thể lâu hơn.");
    try{if(File.Exists(Log)&&Plain(Log)&&new FileInfo(Log).Length<2048)title("Lần gần nhất · "+File.ReadAllText(Log));}catch{}
    bool running=false;Plan current=null;
    f.FormClosing+=(s,e)=>{if(running)e.Cancel=true;};
    choice.SelectedIndexChanged+=(s,e)=>{current=null;clean.Enabled=false;result.Text="Vui lòng quét lại.";};
    scan.Click+=async(s,e)=>{
     int n=choice.SelectedIndex;running=true;panel.Enabled=false;result.Text="Đang quét…";current=null;
     try{current=await Task.Run(()=>Scan(n,locked));result.Text=current.Summary(false);}
     catch(Exception ex){result.Text=ex.Message;}
     finally{running=false;panel.Enabled=true;clean.Enabled=current!=null&&current.Items.Count>0;}
    };
    clean.Click+=async(s,e)=>{
     if(current==null||MessageBox.Show(f,current.Summary(false)+"\r\nXóa vĩnh viễn các tệp cache này?","Dọn cache",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
     running=true;panel.Enabled=false;result.Text="Đang dọn…";
     try{await Task.Run(()=>Clean(current,locked));result.Text=current.Summary(true);}
     catch(Exception ex){result.Text=ex.Message;}
     finally{running=false;panel.Enabled=true;clean.Enabled=false;current=null;}
    };
    save.Click+=(s,e)=>{
     int n=automatic.SelectedIndex-1;
     if(n==0&&MessageBox.Show(f,"Tự động xóa cả cache mới ở lần mở đầu mỗi ngày? Tạo voice có thể chậm hơn.","Xác nhận",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
     try{var x=StateFiles.Read(Settings)??new XElement("cleanup");x.SetAttributeValue("auto",n);StateFiles.Write(Settings,x);result.Text="Đã lưu · "+automatic.Text;}
     catch(Exception ex){result.Text=ex.Message;}
    };
    f.ShowDialog(owner);
   }
  }
 }
 public partial class MainForm {
  void ShowCleanup539(){
   if(busy||working536||view536!=null){MessageBox.Show(this,"Chờ tác vụ hoặc xem trước hoàn tất.");return;}
   StopBackgroundWarm();bool locked=cues.Any(c=>!String.IsNullOrEmpty(c.VoiceLock))||jobs.Any(j=>j.Cues!=null&&j.Cues.Any(c=>!String.IsNullOrEmpty(c.VoiceLock)));
   Cleanup539.Dialog(this,locked);
  }
 }
}
