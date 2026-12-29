using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
namespace V15Voice {
public partial class MainForm {
 class Caption540 {
  public string src,folder,stage="Chờ",draft="",result="",signature="";
  public XElement settings;
  public override string ToString(){return stage+" · "+Path.GetFileName(src);}
 }
 readonly ListBox queue540=new ListBox{Dock=DockStyle.Fill,HorizontalScrollbar=true};
 readonly PictureBox frame540=new PictureBox{Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.FromArgb(22,27,36)};
 readonly TextBox script540=new TextBox{Multiline=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,AcceptsReturn=true};
 readonly TrackBar pos540=new TrackBar{Dock=DockStyle.Fill,Maximum=1000,TickStyle=TickStyle.None};
 readonly Label note540=new Label{Dock=DockStyle.Fill,AutoEllipsis=true};
 readonly Dictionary<string,Control> opts540=new Dictionary<string,Control>();
 readonly CheckBox all540=new CheckBox{Text="Áp dụng mẫu cho hàng đợi",AutoSize=true,Checked=true};
 readonly TextBox output540=new TextBox{Width=204};
 Caption540 item540;
 TabPage page540;
 bool lock540;
 string cache540{get{return Path.Combine(BeoStorage.Cache537.Root,"temp","cc540");}}
 FlowLayoutPanel Line540(bool col=false){return new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,WrapContents=false,FlowDirection=col?FlowDirection.TopDown:FlowDirection.LeftToRight,Margin=Padding.Empty};}
 void Label540(Control p,string t){p.Controls.Add(new Label{Text=t,AutoSize=true,Margin=new Padding(5,9,2,2)});}
 ComboBox Pick540(Control p,string key,string values,int n=0,int w=214){
  var c=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=w};c.Items.AddRange(values.Split('|'));c.SelectedIndex=n;p.Controls.Add(c);opts540.Add(key,c);return c;
 }
 void Num540(Control p,string key,string title,int n,int lo,int hi){
  var row=Line540();row.Dock=DockStyle.None;row.Size=new Size(214,34);p.Controls.Add(row);
  var t=new NumericUpDown{Minimum=lo,Maximum=hi,Value=n,Width=66};row.Controls.Add(t);Label540(row,title);opts540.Add(key,t);
 }
 void Color540(Control p,string key,string title,Color value){
  var b=new Button{Text=title,Width=210,Height=29,Tag=value,UseVisualStyleBackColor=false};
  b.Paint+=(s,e)=>{using(var br=new SolidBrush((Color)b.Tag))e.Graphics.FillRectangle(br,8,6,18,16);e.Graphics.DrawRectangle(Pens.Gray,8,6,18,16);};
  b.Click+=(s,e)=>{using(var d=new ColorDialog{Color=(Color)b.Tag,FullOpen=true})if(d.ShowDialog(this)==DialogResult.OK){b.Tag=d.Color;b.Invalidate();}};
  p.Controls.Add(b);opts540.Add(key,b);
 }
 XElement Read540(){
  var x=new XElement("caption");
  foreach(var pair in opts540){
   var c=pair.Value;var cb=c as ComboBox;var nu=c as NumericUpDown;
   x.SetAttributeValue(pair.Key,cb!=null?cb.SelectedIndex.ToString():nu!=null?((int)nu.Value).ToString():((Color)c.Tag).ToArgb().ToString("X8").Substring(2));
  }
  return x;
 }
 void Load540(XElement x){
  if(x==null)return;lock540=true;
  try{foreach(var pair in opts540){
   var v=(string)x.Attribute(pair.Key);if(v==null)continue;
   var c=pair.Value;int n;
   if(c is Button){if(System.Text.RegularExpressions.Regex.IsMatch(v,"^[A-Fa-f0-9]{6}$")){c.Tag=ColorTranslator.FromHtml("#"+v);c.Invalidate();}continue;}
   if(!int.TryParse(v,out n))continue;
   if(c is ComboBox){var b=(ComboBox)c;if(n>=0&&n<b.Items.Count)b.SelectedIndex=n;}
   else {var u=(NumericUpDown)c;u.Value=Math.Max(u.Minimum,Math.Min(u.Maximum,n));}
  }}finally{lock540=false;}
 }
 void Save540(){if(item540!=null){item540.settings=Read540();item540.draft=script540.Text;}}
 void PickItem540(){
  if(lock540)return;Save540();item540=queue540.SelectedItem as Caption540;
  if(item540!=null)Load540(item540.settings);
  script540.Text=item540==null?"":item540.draft;pos540.Value=0;Replace536(frame540,null);
 }
 void Add540(string[] files){
  if(busy)return;
  foreach(var f in files)if(File.Exists(f)&&new[]{".mp4",".mov",".mkv",".avi",".webm",".m4v"}.Contains(Path.GetExtension(f).ToLowerInvariant())&&!queue540.Items.Cast<Caption540>().Any(j=>String.Equals(j.src,f,StringComparison.OrdinalIgnoreCase)))
   queue540.Items.Add(new Caption540{src=f,folder=Path.Combine(cache540,Guid.NewGuid().ToString("N")),settings=Read540()});
  if(queue540.SelectedIndex<0&&queue540.Items.Count>0)queue540.SelectedIndex=0;
 }
 string Python540(){
  foreach(var k in new[]{"subtitles","dubbing"}){
   string p=Path.Combine(stateDir,k,"runtime","python.exe");
   if(File.Exists(p))return p;
  }throw new IOException("Chưa tìm thấy Python của MP4 → SRT hoặc Lồng tiếng.");
 }
 async Task Run540(string op){
  if(busy)return;Save540();
  if(op=="draft"&&item540!=null&&!String.IsNullOrWhiteSpace(item540.draft)&&MessageBox.Show(this,"Tạo lại bản nháp sẽ thay phần đã sửa. Tiếp tục?","Phụ đề",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
  if(item540==null&&op!="check"){note540.Text="Thêm video trước.";return;}
  if(op=="batch"&&all540.Checked)foreach(Caption540 row in queue540.Items)row.settings=Read540();
  var picked=item540;var preset=Read540();int ok=0,failed=0;
  var list=op=="batch"?queue540.Items.Cast<Caption540>().ToArray():new[]{picked??new Caption540{folder=cache540,settings=preset}};
  page540.Enabled=false;SetBusy(true);StopBackgroundWarm();dubCancel53=false;
  try{
   foreach(var j in list){
    if(dubCancel53)break;
    try{
     var x=new XElement(op=="batch"&&all540.Checked?preset:j.settings);
     j.settings=new XElement(x);
     Directory.CreateDirectory(j.folder);
     string mode=op=="batch"?"export":op;
     string sig=String.Join("/",new[]{"lang","target","quality","style","align","device","isolate"}.Select(k=>(string)x.Attribute(k)));
     string draft=Path.Combine(j.folder,"manual.srt");
     bool manual=mode!="draft"&&!String.IsNullOrWhiteSpace(j.draft)&&j.signature==sig;
     if(mode=="export"&&!String.IsNullOrWhiteSpace(j.draft)&&!manual&&File.Exists(Path.Combine(j.folder,"draft.srt"))&&File.ReadAllText(Path.Combine(j.folder,"draft.srt")).Replace("\r","").Trim()!=j.draft.Replace("\r","").Trim())throw new IOException("Đã đổi thiết lập nhận diện. Hãy sao lưu phần đã sửa trước khi nhận diện lại.");
     if(manual)File.WriteAllText(draft,j.draft);
     x.SetAttributeValue("manual",manual?"1":"0");x.SetAttributeValue("op",mode);x.SetAttributeValue("src",j.src);
     x.SetAttributeValue("data",stateDir);x.SetAttributeValue("output",output540.Text.Trim());x.SetAttributeValue("pos",pos540.Value);
     string cfg=Path.Combine(j.folder,"job.xml");x.Save(cfg);
     note540.Text="Đang xử lý "+Path.GetFileName(j.src);
     string py=Python540(),worker=Path.Combine(root,"source","dub","cc540.py");
     using(var w=new SubtitleProcess()){
      subtitleProcess=w;
      try{await Task.Run(()=>w.Run(py,worker,KokoroEngine.Q(cfg),DubNotify53));}finally{subtitleProcess=null;}
     }
     string info=File.ReadAllText(Path.Combine(j.folder,"info.txt"));note540.Text=info;
     if(mode=="check"){MessageBox.Show(this,info,"Tài nguyên phụ đề");return;}
     if(mode=="frame"){
      using(var pic=Image.FromFile(Path.Combine(j.folder,"frame.png")))Replace536(frame540,new Bitmap(pic));
     }else if(mode=="play")Process.Start(Path.Combine(j.folder,"preview.mp4"));
     else{
      j.draft=File.ReadAllText(Path.Combine(j.folder,"draft.srt")).Replace("\r","").Replace("\n","\r\n");j.signature=sig;
      if(j==picked)script540.Text=j.draft;
      if(mode=="export")j.result=File.ReadAllText(Path.Combine(j.folder,"result.txt"));
      j.stage=mode=="export"?"Xong":"Đã nhận diện";
     }
     ok++;
    }catch(OperationCanceledException){j.stage="Đã dừng";break;}
    catch(Exception e){j.stage="Lỗi";failed++;note540.Text=e.Message;try{File.WriteAllText(Path.Combine(j.folder,"error.txt"),e.ToString());}catch{}if(op!="batch")MessageBox.Show(this,e.Message,"Phụ đề");}
    finally{lock540=true;try{int i=queue540.Items.IndexOf(j);if(i>=0)queue540.Items[i]=j;}finally{lock540=false;}}
   }
   if(op=="batch")note540.Text="Hàng đợi · "+ok+" xong · "+failed+" lỗi. Chọn dòng lỗi và mở báo cáo.";
  }finally{SetBusy(false);page540.Enabled=true;}
 }
 void Open540(){
  if(item540==null)return;
  var j=item540;string f=Path.Combine(j.folder,j.stage=="Lỗi"?"error.txt":"review.txt");
  if(File.Exists(f))Process.Start("notepad.exe",KokoroEngine.Q(f));else note540.Text="Chưa có báo cáo.";
 }
 void Build540(){
  page540=new TabPage("Tạo phụ đề tự động"){Name="cc540",Padding=new Padding(6),AllowDrop=true};tabs.TabPages.Add(page540);
  page540.DragEnter+=(s,e)=>{if(e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};
  page540.DragDrop+=(s,e)=>Add540((string[])e.Data.GetData(DataFormats.FileDrop));
  var g=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3,RowCount=2};
  foreach(var w in new[]{255,0,247})g.ColumnStyles.Add(new ColumnStyle(w==0?SizeType.Percent:SizeType.Absolute,w==0?100:w));
  g.RowStyles.Add(new RowStyle(SizeType.Percent,100));g.RowStyles.Add(new RowStyle(SizeType.Absolute,60));page540.Controls.Add(g);
  var l=Line540(true);var r=Line540(true);var bottom=Line540();g.Controls.Add(l,0,0);g.Controls.Add(r,2,0);g.Controls.Add(bottom,0,1);g.SetColumnSpan(bottom,3);
  var buttons=Line540();buttons.Dock=DockStyle.None;buttons.Size=new Size(230,55);l.Controls.Add(buttons);
  buttons.Controls.Add(Btn("+ Thêm video",(s,e)=>{using(var d=new OpenFileDialog{Multiselect=true,Filter="Video|*.mp4;*.mkv;*.mov;*.webm;*.avi;*.m4v"})if(d.ShowDialog(this)==DialogResult.OK)Add540(d.FileNames);}));
  buttons.Controls.Add(Btn("Bỏ file",(s,e)=>{if(item540!=null){int idx=queue540.SelectedIndex;queue540.Items.RemoveAt(idx);}if(queue540.SelectedIndex<0&&queue540.Items.Count>0)queue540.SelectedIndex=0;}));
  queue540.Dock=DockStyle.None;queue540.Size=new Size(219,124);queue540.SelectedIndexChanged+=(s,e)=>PickItem540();l.Controls.Add(queue540);
  Label540(l,"Nhận diện & dịch");
  Pick540(l,"lang","Tự nhận diện|Trung|Anh|Việt|Nhật|Hàn|Pháp|Tây Ban Nha|Đức");
  Pick540(l,"target","Giữ ngôn ngữ gốc|Dịch sang Anh Mỹ",1);
  Pick540(l,"style","Sát nguyên bản|Tự nhiên Anh Mỹ");
  Pick540(l,"quality","Nhanh|Cân bằng|Chính xác",1);
  Pick540(l,"device","Tự động · ưu tiên GPU|CPU");
  Pick540(l,"isolate","Âm thanh gốc · nhanh|Tách thoại AI · Demucs");
  Pick540(l,"align","Tự căn từ · tiếng Anh|Chỉ dùng Whisper");
  l.Controls.Add(Btn("Kiểm tra tài nguyên",async(s,e)=>await Run540("check")));
  l.Controls.Add(Btn("Báo cáo", (s,e)=>Open540()));
  var mid=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=6};g.Controls.Add(mid,1,0);
  foreach(var n in new[]{-64,32,55,26,-36,40})mid.RowStyles.Add(new RowStyle(n<0?SizeType.Percent:SizeType.Absolute,Math.Abs(n)));
  mid.Controls.Add(frame540,0,0);mid.Controls.Add(pos540,0,1);
  var bar=Line540();mid.Controls.Add(bar,0,2);bar.Controls.Add(Btn("Xem khung",async(s,e)=>await Run540("frame")));bar.Controls.Add(Btn("Phát 5 giây",async(s,e)=>await Run540("play")));bar.Controls.Add(Btn("Nhận diện",async(s,e)=>await Run540("draft")));
  mid.Controls.Add(new Label{Text="Chỉnh sửa SRT · Nhận diện để tạo lại bản nháp",Dock=DockStyle.Fill},0,3);mid.Controls.Add(script540,0,4);mid.Controls.Add(note540,0,5);
  output540.Text="";
  note540.Text="Kéo video vào tab. Chọn Xem khung để đặt chữ bằng chuột.";
  pos540.MouseUp+=async(s,e)=>await Run540("frame");
  frame540.MouseMove+=(s,e)=>{if(e.Button!=MouseButtons.Left||frame540.Image==null)return;var im=frame540.Image;double sc=Math.Min((double)frame540.Width/im.Width,(double)frame540.Height/im.Height);
   foreach(string key in new[]{"x","y"}){double a=key=="x"?e.X-frame540.Width*.5:e.Y-frame540.Height*.5;((NumericUpDown)opts540[key]).Value=Math.Min(98,Math.Max(2,(int)Math.Round(50+100*a/(sc*(key=="x"?im.Width:im.Height)))));}
  };
  frame540.MouseUp+=async(s,e)=>{if(frame540.Image!=null)await Run540("frame");};
  Label540(r,"Kiểu phụ đề");
  var kind=Pick540(r,"kind","Classic|TikTok|Karaoke|Pop-up|Documentary|Tùy chỉnh",2);
  var tiles=new TableLayoutPanel{ColumnCount=3,RowCount=2,Width=215,Height=98,Margin=new Padding(2)};
  for(int k=0;k<3;k++)tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,33.333f));for(int k=0;k<2;k++)tiles.RowStyles.Add(new RowStyle(SizeType.Percent,50));r.Controls.Add(tiles);
  for(int k=0;k<6;k++){
   int index=k;string label=kind.Items[index].ToString();
   var tile=new Button{Text=label,AutoSize=false,Dock=DockStyle.Fill,FlatStyle=FlatStyle.Flat,Margin=new Padding(2)};
   tile.Click+=(s,e)=>kind.SelectedIndex=index;
   tile.Paint+=(s,e)=>{
    var a=e.Graphics;var bounds=tile.ClientRectangle;bool on=kind.SelectedIndex==index;
    a.Clear(on?Color.FromArgb(42,80,187):Color.FromArgb(35,43,57));
    using(var font=new Font("Segoe UI",12,index==4?FontStyle.Regular:FontStyle.Bold))
    using(var small=new Font("Segoe UI",7)){
     TextRenderer.DrawText(a,"Aa",font,new Rectangle(0,0,bounds.Width,24),new[]{Color.White,Color.Cyan,Color.Gold,Color.Plum,Color.White,Color.Turquoise}[index],TextFormatFlags.HorizontalCenter);
     TextRenderer.DrawText(a,index==4?"Tài liệu":label,small,new Rectangle(0,24,bounds.Width,17),Color.White,TextFormatFlags.HorizontalCenter);
    }
   };tiles.Controls.Add(tile,k%3,k/3);
  }
  kind.SelectedIndexChanged+=(s,e)=>tiles.Invalidate(true);
  Pick540(r,"font","Arial|Segoe UI|Tahoma|Verdana|Impact|Times New Roman|Microsoft YaHei");
  Num540(r,"size","Cỡ chữ",58,14,180);Num540(r,"edge","Viền",3,0,16);Num540(r,"shadow","Bóng",1,0,15);Num540(r,"box","Nền chữ %",0,0,100);
  Num540(r,"words","Từ mỗi dòng",4,1,18);Num540(r,"x","Ngang %",50,2,98);Num540(r,"y","Dọc %",76,2,98);
  Color540(r,"fg","Màu chữ",Color.White);Color540(r,"hi","Từ đang đọc",Color.Gold);Color540(r,"outline","Màu viền",Color.Black);
  kind.SelectedIndexChanged+=(s,e)=>{if(lock540||kind.SelectedIndex==5)return;int i=kind.SelectedIndex;((NumericUpDown)opts540["words"]).Value=new[]{8,3,4,3,9}[i];((NumericUpDown)opts540["size"]).Value=new[]{48,68,58,64,43}[i];((NumericUpDown)opts540["box"]).Value=i==4?55:0;};
  r.Controls.Add(all540);
  r.Controls.Add(Btn("Lưu mẫu",(s,e)=>{using(var d=new SaveFileDialog{Filter="BÉO|*.xml"})if(d.ShowDialog(this)==DialogResult.OK)Read540().Save(d.FileName);}));
  r.Controls.Add(Btn("Mở mẫu",(s,e)=>{using(var d=new OpenFileDialog{Filter="BÉO|*.xml"})if(d.ShowDialog(this)==DialogResult.OK)try{if(new FileInfo(d.FileName).Length>32768)throw new IOException("Mẫu quá lớn");Load540(XElement.Load(d.FileName));}catch(Exception ex){note540.Text=ex.Message;}}));
  Pick540(bottom,"format","MP4 + SRT|MP4|SRT|ASS",0,123);bottom.Controls.Add(output540);
  bottom.Controls.Add(Btn("Thư mục",(s,e)=>{using(var d=new FolderBrowserDialog())if(d.ShowDialog(this)==DialogResult.OK)output540.Text=d.SelectedPath;}));
  bottom.Controls.Add(Btn("TẠO PHỤ ĐỀ",async(s,e)=>await Run540("export"),true));
  bottom.Controls.Add(Btn("Chạy hàng đợi",async(s,e)=>await Run540("batch")));
  bottom.Controls.Add(Btn("Mở kết quả",(s,e)=>{if(item540!=null&&File.Exists(item540.result))Process.Start("explorer.exe","/select,"+KokoroEngine.Q(item540.result));}));
 }
}
}
