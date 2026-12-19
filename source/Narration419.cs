using System;
using System.IO;using System.Reflection;
using System.Linq;
using System.Text;
using System.Net;
using System.Threading;
using System.Globalization;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Windows.Forms;using System.Xml.Linq;
namespace V15Voice {
public static class Narration419 {
 static readonly string[] titles={"Siwis","Luc","Marc","Claire","Alpha","Gongitsune","Nezumi","Tebukuro","Kumo"};
 static readonly int[] ids={30,31,32,33,37,38,39,40,41};
 static int Encode(int a,int b,int w){
  if(a==b||a<0||b<0||a>=9||b>=9||(a<4)!=(b<4)||w<1||w>99)throw new ArgumentException("Chọn hai giọng khác nhau cùng ngôn ngữ.");
  return a>b?Encode(b,a,100-w):20000+a*1000+b*100+w;
 }
 static VoiceProfile Profile(int id,string name){
  int a=id/1000%10,b=id/100%10,w=id%100;
  if(Encode(a,b,w)!=id)throw new ArgumentException();
  bool fr=a<4;string formula=titles[a]+" "+w+"% + "+titles[b]+" "+(100-w)+"%";
  return new VoiceProfile{Key="IM:"+id,Kind=fr?EngineKind.French:EngineKind.Japanese,Speaker=id,Name=(fr?"FR":"JP")+" · "+name+" · Mix",Gender=(fr?(a==1||a==2)&&(b==1||b==2||w>=60):b==8&&w<=40)?"Nam":"Pha",Description=formula,Source="Kokoro · "+formula,Styles="Kể chuyện|Tài liệu / Thuyết minh|Bí ẩn / Dark curiosity"};
 }
 static readonly object gate=new object();static string path;static int previous;
 public static string Resolve(string root,int id,out int mapped){
  lock(gate){
   mapped=49;
   if(previous==id&&File.Exists(path))return Path.GetFileName(path);
   Profile(id,"Mix");
   string dir=Path.Combine(root,"model");byte[] bytes=File.ReadAllBytes(Path.Combine(dir,Intl418.French(root)));
   const int length=130560;float[] arr=new float[54*length];Buffer.BlockCopy(bytes,0,arr,0,bytes.Length);
   int a=ids[id/1000%10]*length,b=ids[id/100%10]*length;float w=id%100/100f;
   for(int j=0;j<length;j++)arr[49*length+j]=arr[a+j]*w+arr[b+j]*(1-w);
   Buffer.BlockCopy(arr,49*length*4,bytes,49*length*4,length*4);
   string dest=Path.Combine(dir,"mix419-"+Guid.NewGuid().ToString("N")+".bin");
   File.WriteAllBytes(dest,bytes);previous=id;
   if(path==null)AppDomain.CurrentDomain.ProcessExit+=(s,e)=>{try{File.Delete(path);}catch{}};
   else try{File.Delete(path);}catch{}
   path=dest;return Path.GetFileName(dest);
  }
 }
 public static void Load(VoiceCatalog c,string dir){
  var xml=StateFiles.Read(Path.Combine(dir,"intl419.xml"));if(xml==null)return;
  foreach(var row in xml.Elements("mix"))try{
   var p=Profile((int)row.Attribute("id"),(string)row.Attribute("name"));if(!c.All.Any(x=>x.Key==p.Key))c.Add(p);
  }catch{}
 }
 public static VoiceProfile Choose(Form owner,VoiceCatalog catalog,string dir,bool japan){
  using(var f=new Form{Text="Pha giọng Kokoro · FR / JP",Font=owner.Font,Width=490,Height=410,StartPosition=FormStartPosition.CenterParent}){
   var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(14),AutoScroll=true};f.Controls.Add(panel);
   Func<ComboBox> box=()=>{var x=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=370};panel.Controls.Add(x);return x;};
   var lang=box();lang.Items.AddRange(new[]{"Français","日本語"});var a=box();var b=box();
   var label=new Label{AutoSize=true};var slider=new TrackBar{Width=370,Minimum=1,Maximum=99,Value=72,TickFrequency=10};
   panel.Controls.Add(label);panel.Controls.Add(slider);
   Action sync=()=>label.Text=a.Text+" "+slider.Value+"%   /   "+b.Text+" "+(100-slider.Value)+"%";
   lang.SelectedIndexChanged+=(s,e)=>{foreach(var menu in new[]{a,b}){menu.Items.Clear();menu.Items.AddRange(lang.SelectedIndex==0?titles.Take(4).ToArray():titles.Skip(4).ToArray());}a.SelectedIndex=lang.SelectedIndex==0?1:4;b.SelectedIndex=lang.SelectedIndex==0?2:0;sync();};
   lang.SelectedIndex=japan?1:0;a.SelectedIndexChanged+=(s,e)=>sync();b.SelectedIndexChanged+=(s,e)=>sync();slider.ValueChanged+=(s,e)=>sync();
   panel.Controls.Add(new Label{Text="Tên giọng · nghe thử sau khi lưu",AutoSize=true});
   var name=new TextBox{Width=370,MaxLength=32};panel.Controls.Add(name);
   var save=new Button{Text="Lưu và dùng",Width=180,Height=40};panel.Controls.Add(save);VoiceProfile chosen=null;
   save.Click+=(s,e)=>{try{
    int offset=lang.SelectedIndex*4;var p=Profile(Encode(offset+a.SelectedIndex,offset+b.SelectedIndex,slider.Value),name.Text.Trim());
    if(String.IsNullOrWhiteSpace(name.Text))throw new Exception("Nhập tên giọng.");
    var existing=catalog.All.FirstOrDefault(x=>x.Key==p.Key);if(existing!=null){chosen=existing;f.Close();return;}
    if(catalog.All.Any(x=>x.Name==p.Name))throw new Exception("Tên đã dùng.");
    string file=Path.Combine(dir,"intl419.xml");var xml=StateFiles.Read(file)??new XElement("mixes");
    xml.Add(new XElement("mix",new XAttribute("id",p.Speaker),new XAttribute("name",name.Text.Trim())));StateFiles.Write(file,xml);catalog.Add(p);chosen=p;f.Close();
   }catch(Exception err){MessageBox.Show(f,err.Message);}};
   f.ShowDialog(owner);return chosen;
  }
 }
 static readonly string[] jp={"青山龍星","雀松朱司","玄野武宏"};
 static readonly string[] labels={"Aoyama Ryusei","Wakamatsu Akashi","Kurono Takehiro"};
 public static void Add(VoiceCatalog c,string root){
  c.Add(Profile(Encode(8,4,82),"Ren"));c.Add(Profile(Encode(8,5,75),"Haru"));c.Add(Profile(Encode(8,7,85),"Sora"));
  for(int i=0;i<3;i++)c.Add(new VoiceProfile{Key="VV:"+i,Speaker=900+i,Kind=EngineKind.Japanese,Name="JP · "+labels[i]+" · VOICEVOX:"+jp[i],Gender="Nam",Source="VOICEVOX:"+jp[i],Styles="Kể chuyện|Tài liệu / Thuyết minh|Bí ẩn / Dark curiosity",Description="Cài trong Thiết lập → Giọng và mẫu. BÉO tự khởi động. Ghi nguồn VOICEVOX:"+jp[i]+" và kiểm tra điều khoản nhân vật."});
  if(File.Exists(Path.Combine(root,"source","tom419","model.onnx")))c.Add(new VoiceProfile{Key="TOM:0",Speaker=650,Kind=EngineKind.French,Name="FR · Tom · Piper",Gender="Nam",Description="Français · Tom medium",Styles="Kể chuyện|Tài liệu / Thuyết minh",Source="Piper Tom · Tjiho"});
  foreach(int id in new[]{0,5,6,10,13,16,27,28,33,35,38,40}){
   c.Add(new VoiceProfile{Key="MLS:"+id,Speaker=500+id,Kind=EngineKind.French,Name="FR · MLS "+id.ToString("000")+" · Piper",Gender="Nam",Styles="Kể chuyện|Tài liệu / Thuyết minh|Bí ẩn / Dark curiosity",Source="Piper · MLS French, OpenSLR 94",Description="Giọng FR trầm · sàng lọc bằng cao độ. Cần gói MLS."});
  }
 }
 public static void InstallTom(string root){
  const string url="https://github.com/k2-fsa/sherpa-onnx/releases/download/tts-models/vits-piper-fr_FR-tom-medium.tar.bz2";
  string target=Path.Combine(root,"source","tom419");
  if(File.Exists(Path.Combine(target,"model.onnx")))return;
  string tmp=Path.Combine(root,"source","tom-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(tmp);
  try{
   ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
   using(var client=new WebClient())client.DownloadFile(url,Path.Combine(tmp,"tom.tar.bz2"));
   Console.WriteLine("Tom archive downloaded");
   if(!String.Equals(StateFiles.Hash(Path.Combine(tmp,"tom.tar.bz2")),"3d8258ef8466b5d5f2cc46c06e1415d3d01c9cbaeed8b6d5b3d152073672472c",StringComparison.OrdinalIgnoreCase))throw new IOException("Sai SHA-256 gói Tom.");
   var lib=Assembly.LoadFrom(Path.Combine(root,"source","archive419","ICSharpCode.SharpZipLib.dll"));
   string folder=Path.Combine(tmp,"tom");Directory.CreateDirectory(folder);
   using(var input=File.OpenRead(Path.Combine(tmp,"tom.tar.bz2")))
   using(var decoder=(Stream)Activator.CreateInstance(lib.GetType("ICSharpCode.SharpZipLib.BZip2.BZip2InputStream",true),new object[]{input}))
   using(var r=new BinaryReader(decoder)){
    for(int entries=0;entries<5000;entries++){
     byte[] header=r.ReadBytes(512);
     if(header.Length!=512||header[0]==0)break;
     string file=Path.GetFileName(Encoding.UTF8.GetString(header,0,100).TrimEnd('\0'));
     int size=Convert.ToInt32(Encoding.ASCII.GetString(header,124,12).Trim(' ','\0'),8);
     if(size<0||size>100000000)throw new IOException("Lỗi kích thước gói Tom.");
     string name=file.EndsWith(".onnx")?"model.onnx":file=="tokens.txt"?"tokens.txt":null;
     using(var dest=name==null?Stream.Null:(Stream)File.Create(Path.Combine(folder,name))){
      int left=size;
      while(left>0){byte[] block=r.ReadBytes(Math.Min(left,65536));if(block.Length==0)throw new EndOfStreamException();dest.Write(block,0,block.Length);left-=block.Length;}
     }
     r.ReadBytes((512-size%512)%512);
    }
   }
   if(!File.Exists(Path.Combine(folder,"model.onnx")))throw new IOException("Thiếu model Tom.");
   if(!File.Exists(Path.Combine(folder,"tokens.txt")))throw new Exception("Thiếu tokens Tom.");

   Directory.Move(folder,target);
  }finally{try{Directory.Delete(tmp,true);}catch{}}
 }
 public static bool Vv(KokoroEngine e){return e.Kind==EngineKind.Japanese&&e.Speaker>=900&&e.Speaker<903;}
 public static bool Mls(KokoroEngine e){return e.Kind==EngineKind.French&&((e.Speaker>=500&&e.Speaker<625)||e.Speaker==650);}
 [DataContract]class Speaker{[DataMember]public string name;[DataMember]public Style[] styles;}
 [DataContract]class Style{[DataMember]public string name;[DataMember]public int id;}
 static byte[] Request(KokoroEngine e,int port,string path,byte[] post){
  var r=(HttpWebRequest)WebRequest.Create("http://127.0.0.1:"+port+"/"+path);r.Proxy=null;r.AllowAutoRedirect=false;r.ServicePoint.Expect100Continue=false;r.ServicePoint.UseNagleAlgorithm=false;r.Timeout=path=="speakers"?3000:90000;r.ReadWriteTimeout=r.Timeout;
  try{
   using(var timer=new System.Threading.Timer(s=>{if(e.Cancelled)r.Abort();},null,50,100)){
    if(post!=null){r.Method="POST";r.ContentType="application/json";r.ContentLength=post.Length;if(post.Length>0)using(var stream=r.GetRequestStream())stream.Write(post,0,post.Length);}
    using(var response=r.GetResponse())using(var input=response.GetResponseStream())using(var data=new MemoryStream()){
     if(input==null)return new byte[0];var b=new byte[32768];int n;
     while((n=input.Read(b,0,b.Length))>0){if(e.Cancelled)throw new OperationCanceledException();if(data.Length+n>67108864)throw new IOException("VOICEVOX trả về dữ liệu quá lớn.");data.Write(b,0,n);}
     return data.ToArray();
    }
   }
  }catch(WebException ex){InvalidateSpeakers(port);if(e.Cancelled)throw new OperationCanceledException();throw new IOException("Không kết nối được VOICEVOX. Kiểm tra trong Thiết lập → Giọng và mẫu. "+ex.Message);}
 }
 // Only local engine metadata is cached; audio and query remain per utterance.
 static readonly object speakerGate=new object();
 static readonly System.Collections.Generic.Dictionary<int,Tuple<DateTime,Speaker[]>> speakers=new System.Collections.Generic.Dictionary<int,Tuple<DateTime,Speaker[]>>();
 public static int SpeakerFetches;
 public static void InvalidateSpeakers(int port){lock(speakerGate){speakers.Remove(port);}}
 static Speaker[] GetSpeakers(KokoroEngine e,int port){
  lock(speakerGate){
   Tuple<DateTime,Speaker[]> cached;
   if(speakers.TryGetValue(port,out cached)&&(DateTime.UtcNow-cached.Item1).TotalSeconds<60)return cached.Item2;
   var list=(Speaker[])new DataContractJsonSerializer(typeof(Speaker[])).ReadObject(new MemoryStream(Request(e,port,"speakers",null)));
   speakers[port]=Tuple.Create(DateTime.UtcNow,list);SpeakerFetches++;return list;
  }
 }
 public static bool Ready(KokoroEngine e,int port){
  try{return GetSpeakers(e,port).Any(x=>x.name==jp[e.Speaker-900]&&x.styles!=null&&x.styles.Length>0);}
  catch{return false;}
 }
 static int StyleId(KokoroEngine e,int port){
  var list=GetSpeakers(e,port);string name=jp[e.Speaker-900];
  var voice=list.FirstOrDefault(x=>x.name==name);
  if(voice==null||voice.styles==null||voice.styles.Length==0)throw new Exception("VOICEVOX chưa có "+name);
  return (voice.styles.FirstOrDefault(x=>x.name=="ノーマル")??voice.styles[0]).id;
 }
 static readonly object synthesisGate=new object();
 // Official VOICEVOX 0.26.2 API: load just the chosen style, without synthesizing text.
 public static bool Prepare(KokoroEngine e){lock(synthesisGate){
  if(e.Cancelled)throw new OperationCanceledException();
  int port=VoicevoxHost.Ensure(e),id=StyleId(e,port);
  Request(e,port,"initialize_speaker?speaker="+id+"&skip_reinit=true",new byte[0]);
  return true;
 }}
 public static bool Initialized(KokoroEngine e){lock(synthesisGate){
  if(e.Cancelled)throw new OperationCanceledException();
  int port=VoicevoxHost.Ensure(e),id=StyleId(e,port);
  return Encoding.UTF8.GetString(Request(e,port,"is_initialized_speaker?speaker="+id,null)).Trim()=="true";
 }}
 public static Wave Japanese(KokoroEngine e,string text,double speed,string output){lock(synthesisGate){
  if(e.Cancelled)throw new OperationCanceledException();
  int port=VoicevoxHost.Ensure(e),id=StyleId(e,port);
  string name=jp[e.Speaker-900];
  string query=Encoding.UTF8.GetString(Request(e,port,"audio_query?speaker="+id+"&text="+Uri.EscapeDataString(text),new byte[0]));
  query=System.Text.RegularExpressions.Regex.Replace(query,"(\"speedScale\"\\s*:\\s*)[0-9.]+",m=>m.Groups[1].Value+speed.ToString("0.000",CultureInfo.InvariantCulture));
  byte[] wav=Request(e,port,"synthesis?speaker="+id,Encoding.UTF8.GetBytes(query));
  var w=Wave.Read(wav).Resample(24000);if(!String.IsNullOrEmpty(output))w.Write(output);e.ReportDevice("VOICEVOX:"+name+" · localhost");return w.TrimEdges();
 }}
}
}
