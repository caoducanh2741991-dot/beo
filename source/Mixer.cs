using System;
using System.Linq;
using System.IO;
using System.Xml.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
namespace V15Voice {
public static class Mix417 {
 const int Size=522240;
 static readonly string[] uk="Alice Emma Isabella Lily Daniel Fable George Lewis".Split(' ');
 static readonly string[] recipes={
 "Jackson 11 16 70 2","Hunter 11 14 60 3","Logan 15 11 65 2","Mason 16 17 60 7","Ethan 15 12 60 4","Cooper 11 17 50 3","Wyatt 14 16 60 7",
 "Dylan 13 15 55 5","Austin 16 12 65 1","Blake 17 14 60 3","Noah 15 16 55 2","Miles 12 13 60 5","Carter 11 13 75 7","Owen 18 15 55 6","Cole 14 12 65 3","Grant 19 16 35 7","Ryan 13 18 70 1","Theo 15 17 70 4","Reed 16 18 75 6","Luke 11 12 60 2",
 "Chloe 3 2 65 2","Emily 2 6 60 2","Grace 3 9 60 1","Hazel 7 3 55 5"};
 public static int Code(int a,int b,int w){
  if(a<0||b<0||a>=20||b>=20||a==b||w<1||w>99)throw new ArgumentException("Chọn hai giọng khác nhau và tỷ lệ 1–99%.");
  if(a>b)return Code(b,a,100-w);
  return 100000+a*2000+b*100+w;
 }
 static int A(int id){return (id-100000)/2000;}
 static int B(int id){return id/100%20;}
 static string Gender(int i){return i<11?"Nữ":"Nam";}
 public static string Formula(int id){return VoiceItem.Names[A(id)]+" "+id%100+"% + "+VoiceItem.Names[B(id)]+" "+(100-id%100)+"%";}
 static VoiceProfile Profile(int id,string name,string gender,string info,int style,string source){
  return new VoiceProfile{Key="K:"+id,Speaker=id,Kind=EngineKind.Kokoro,Name="Kokoro · "+name,Gender=gender,Styles=VoiceStyles.Names[style],Source=source,Description=info,StyleReason="Gợi ý để nghe thử trên kịch bản của bạn."};
 }
 static VoiceProfile Mix(int id,string name,int style){
  return Profile(id,name+" · Mix US",Gender(A(id))==Gender(B(id))?Gender(A(id)):"Nam + Nữ",Formula(id),style,"BÉO · Kokoro US");
 }
 static string Store(string dir){return Path.Combine(dir,"mix417.xml");}
 static readonly List<int> known=new List<int>();
 static void Add(VoiceCatalog c,VoiceProfile p){c.Add(p);lock(known)if(!known.Contains(p.Speaker))known.Add(p.Speaker);}
 public static void Load(VoiceCatalog c,string root,string dir){
  var f=new FileInfo(Path.Combine(root,"model","voices.bin"));
  if(!f.Exists||f.Length!=54L*Size||!File.Exists(Path.Combine(root,"source","nicole417.bin")))return;
  foreach(string line in recipes){
   var v=line.Split(' ');Add(c,Mix(Code(int.Parse(v[1]),int.Parse(v[2]),int.Parse(v[3])),v[0],int.Parse(v[4])));
  }
  for(int i=0;i<8;i++)c.Add(Profile(20+i,uk[i]+" · UK",i<4?"Nữ":"Nam","Giọng UK · bộ phát âm US",2,"Kokoro-82M"));
  for(int i=0;i<2;i++)c.Add(Profile(28+i,"Nicole "+(i==0?"HQ":"Fidelity")+" · US","Nữ","Biến thể Nicole",2,"dynafire / EvoVoice"));
  if(!File.Exists(Store(dir)))return;
  try{foreach(var x in XElement.Load(Store(dir)).Elements("mix")){
   int id;string name=(string)x.Attribute("name");
   if(!int.TryParse((string)x.Attribute("id"),out id)||id<100000||id>=140000||A(id)>=B(id)||id%100==0||String.IsNullOrWhiteSpace(name)||c.All.Any(p=>p.Key=="K:"+id))continue;
   Add(c,Mix(id,name,2));
  }}catch(Exception ex){System.Diagnostics.Trace.WriteLine(ex.Message);}
 }
 public static VoiceProfile Save(VoiceCatalog c,string dir,int id,string name){
  name=name.Trim();
  if(name.Length<1||name.Length>36||name.Any(Char.IsControl))throw new ArgumentException("Nhập tên từ 1 đến 36 ký tự.");
  if(id<100000||id>=140000||Code(A(id),B(id),id%100)!=id)throw new ArgumentException("Tỷ lệ không hợp lệ.");
  var p=Mix(id,name,2);
  var old=c.All.FirstOrDefault(x=>x.Key==p.Key||String.Equals(x.Name,p.Name,StringComparison.OrdinalIgnoreCase));
  if(old!=null)throw new ArgumentException("Đã có tên hoặc công thức này ở "+old.Name+".");
  var file=Store(dir);var xml=File.Exists(file)?XElement.Load(file):new XElement("voices");
  if(xml.Elements().Count()>=64)throw new Exception("Đã lưu đủ 64 giọng riêng.");
  xml.Add(new XElement("mix",new XAttribute("id",id),new XAttribute("name",name)));StateFiles.Write(file,xml);Add(c,p);return p;
 }
 static string bank,home;static long stamp;
 static Dictionary<int,int> map=new Dictionary<int,int>();
 static readonly string leaf="beo417-"+Guid.NewGuid().ToString("N")+".bin";
 static Mix417(){AppDomain.CurrentDomain.ProcessExit+=(s,e)=>{try{if(bank!=null)File.Delete(bank);}catch{}};}
 public static string Resolve(string root,int id,out int sid){
  sid=id;var src=Path.Combine(root,"model","voices.bin");
  lock(known){
   long time=File.GetLastWriteTimeUtc(src).Ticks;
   bool ready=home==root&&time==stamp&&File.Exists(bank);
   if(id<20&&!ready)return "voices.bin";
   if(ready&&(id<30||map.TryGetValue(id,out sid))){
    if(id>=100000){known.Remove(id);known.Insert(0,id);}
    return leaf;
   }
   if(id>=30&&(id<100000||id>=140000||Code(A(id),B(id),id%100)!=id))throw new Exception("Mã giọng không hợp lệ.");
   byte[] raw=File.ReadAllBytes(src),extras=File.ReadAllBytes(Path.Combine(root,"source","nicole417.bin"));
   if(raw.Length!=54*Size||extras.Length!=2*Size)throw new Exception("Gói giọng không tương thích.");
   var values=new float[Size/4*20];Buffer.BlockCopy(raw,0,values,0,Size*20);
   var next=new Dictionary<int,int>();string dest=Path.Combine(root,"model",leaf),tmp=dest+".tmp";
   try{
    using(var file=File.Create(tmp)){
     file.Write(raw,0,28*Size);file.Write(extras,0,extras.Length);
     float[] mix=new float[Size/4];byte[] buffer=new byte[Size];
     // Sherpa requires exactly 54 slots. Keep the current and most recently used mixes resident.
     var selected=new[]{id}.Concat(known.Where(k=>map.ContainsKey(k))).Concat(known).Where(x=>x>=100000).Distinct().Take(24);
     foreach(int k in selected){
      int a=A(k)*mix.Length,b=B(k)*mix.Length;float w=k%100/100f;
      for(int i=0;i<mix.Length;i++)mix[i]=values[a+i]*w+values[b+i]*(1-w);
      Buffer.BlockCopy(mix,0,buffer,0,Size);file.Write(buffer,0,Size);next[k]=30+next.Count;
     }
     file.SetLength(54L*Size);
    }
    if(File.Exists(dest))File.Replace(tmp,dest,null);else File.Move(tmp,dest);
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
   if(id>=100000){known.Remove(id);known.Insert(0,id);}
   bank=dest;map=next;home=root;stamp=time;sid=id<30?id:map[id];return leaf;
  }
 }
}
public partial class MainForm {
 void OpenMixer(){
  if(busy)return;
  if(!catalog.All.Any(p=>p.Key=="K:28")){MessageBox.Show("Cần gói Kokoro 54 giọng gốc và dữ liệu 4.1.7.");return;}
  using(var f=new Form{Text="BÉO · Pha giọng Mỹ",Font=Font,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(620,456),MinimumSize=new Size(590,460),BackColor=Color.White}){
   var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(20),FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true};
   f.Controls.Add(panel);
   Action<string> title=t=>panel.Controls.Add(new Label{Text=t,AutoSize=true,Padding=new Padding(0,6,0,4),ForeColor=navy});
   title("01    Chọn hai giọng Kokoro US");
   var pair=new FlowLayoutPanel{Width=535,Height=38};
   Func<string,int,ComboBox> picker=(name,index)=>{
    var box=new ComboBox{Name=name,Width=252,DropDownStyle=ComboBoxStyle.DropDownList};
    for(int i=0;i<20;i++)box.Items.Add(VoiceItem.Label(i));box.SelectedIndex=index;pair.Controls.Add(box);return box;};
   var a=picker("mixA",11);var b=picker("mixB",16);panel.Controls.Add(pair);
   var ratio=new Label{AutoSize=true,ForeColor=teal};panel.Controls.Add(ratio);
   var w=new TrackBar{Name="mixRatio",Minimum=1,Maximum=99,TickFrequency=10,Value=65,Width=516};
   panel.Controls.Add(w);
   Action update=()=>ratio.Text=VoiceItem.Names[a.SelectedIndex]+"   "+w.Value+"%      /      "+VoiceItem.Names[b.SelectedIndex]+"   "+(100-w.Value)+"%";
   a.SelectedIndexChanged+=(s,e)=>update();b.SelectedIndexChanged+=(s,e)=>update();w.ValueChanged+=(s,e)=>update();update();
   title("02    So sánh trên cùng một câu");
   var script=new TextBox{Width=514,Multiline=true,Height=54,MaxLength=260,Text="At sunrise, the fisherman found a small wooden box on the riverbank."};panel.Controls.Add(script);
   var listen=new FlowLayoutPanel{Width=540,Height=49};panel.Controls.Add(listen);
   string wav=Path.Combine(Path.GetTempPath(),"beomix"+Guid.NewGuid().ToString("N")+".wav");
   bool running=false;f.FormClosing+=(s,e)=>{if(running)e.Cancel=true;};
   Func<int> code=()=>Mix417.Code(a.SelectedIndex,b.SelectedIndex,w.Value);
   foreach(string label in new[]{"Nghe A","Nghe B","Nghe bản pha"}){
    string button=label;
    listen.Controls.Add(Btn(button,async(s,e)=>{
     try{
      string text=script.Text.Trim();if(text.Length==0)throw new Exception("Nhập câu nghe thử.");
      int id=button=="Nghe A"?a.SelectedIndex:button=="Nghe B"?b.SelectedIndex:code();
      running=true;panel.Enabled=false;f.Text="Đang tạo mẫu · "+button;
      if(player!=null)player.Stop();
      using(var engine=new KokoroEngine{Root=root,Speaker=id,DeviceMode="cpu",Threads=CpuThreads()})await Task.Run(()=>engine.Generate(text,1,wav));
      Play(wav);
     }catch(Exception error){MessageBox.Show(f,error.Message);}finally{running=false;panel.Enabled=true;f.Text="BÉO · Pha giọng Mỹ";}
    },button=="Nghe bản pha"));
   }
   title("03    Tên giọng riêng");
   var last=new FlowLayoutPanel{Width=540,Height=58};
   var nameBox=new TextBox{Name="mixName",Width=265,MaxLength=36};
   last.Controls.Add(nameBox);
   last.Controls.Add(Btn("Lưu và dùng",(s,e)=>{
    try{
     var p=Mix417.Save(catalog,stateDir,code(),nameBox.Text);
     family.Items[0]="Kokoro · "+catalog.All.Count(v=>v.Kind==EngineKind.Kokoro)+" giọng";
     FillSecondVoice();SelectVoice(p.Key);tabs.SelectedIndex=0;SaveSession();f.Close();
    }catch(Exception err){MessageBox.Show(f,err.Message);}
   },true));panel.Controls.Add(last);
   f.ShowDialog(this);try{File.Delete(wav);}catch{}
  }
 }
}
}
