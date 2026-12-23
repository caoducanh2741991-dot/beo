namespace V15Voice {
public partial class MainForm {
 readonly Dictionary<string,Control> ae536=new Dictionary<string,Control>();
 readonly ComboBox av536=new ComboBox{Width=224,DropDownStyle=ComboBoxStyle.DropDownList,DropDownWidth=350};
 readonly ListBox aq536=new ListBox{Dock=DockStyle.Fill,IntegralHeight=false,HorizontalScrollbar=true};
 readonly ListBox zones536=new ListBox{Width=282,Height=76,HorizontalScrollbar=true};
 readonly PictureBox frame536=new PictureBox{Dock=DockStyle.Fill,BackColor=Color.FromArgb(23,29,41),SizeMode=PictureBoxSizeMode.Zoom};
 readonly PictureBox strip536=new PictureBox{Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.StretchImage};
 readonly TrackBar seek536=new TrackBar{Dock=DockStyle.Fill,Maximum=1000,TickStyle=TickStyle.None};
 readonly Label msg536=new Label{Dock=DockStyle.Fill,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft};
 readonly List<XElement> masks536=new List<XElement>();
 readonly Stack<XElement> undo536=new Stack<XElement>();
 XElement defaults536; DubJob53 current536; bool loading536,working536; int serial536;
 string Path536(DubJob53 j){return Path.Combine(j.Folder,"edit536.xml");}
 int Num536(string k){var c=ae536[k];return c is NumericUpDown?(int)((NumericUpDown)c).Value:((ComboBox)c).SelectedIndex;}
 bool On536(string k){return ((CheckBox)ae536[k]).Checked;}
 static FlowLayoutPanel Bar536(bool vertical=false){return new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=vertical?FlowDirection.TopDown:FlowDirection.LeftToRight,WrapContents=false,AutoScroll=true,Margin=Padding.Empty};}
 static Label Lab536(string t){return new Label{Text=t,AutoSize=true,Margin=new Padding(6,8,4,6)};}
 void Opt536(Control parent,string k,string title,int val=0,int lo=0,int hi=100,string[] choices=null){
  Control c;
  if(choices!=null){var b=new ComboBox{Width=142,DropDownWidth=195,DropDownStyle=ComboBoxStyle.DropDownList};b.Items.AddRange(choices);b.SelectedIndex=val;c=b;}
  else if(hi==1){c=new CheckBox{Text=title,AutoSize=true,Checked=val==1,Margin=new Padding(6,6,4,4)};parent.Controls.Add(c);ae536[k]=c;return;}
  else c=new NumericUpDown{Minimum=lo,Maximum=hi,Value=val,Width=84};
  var r=new FlowLayoutPanel{AutoSize=true,WrapContents=false,Margin=Padding.Empty};var label=Lab536(title);label.AutoSize=false;label.Width=parent.Width==246?113:130;label.Height=22;r.Controls.Add(label);r.Controls.Add(c);parent.Controls.Add(r);ae536[k]=c;
 }
 XElement Snapshot536(){
  var x=new XElement("edit",new XAttribute("voice",av536.SelectedIndex));
  foreach(var a in ae536){var c=a.Value;x.SetAttributeValue(a.Key,c is TextBox?c.Text:c is CheckBox?(On536(a.Key)?"1":"0"):Num536(a.Key).ToString());}
  foreach(var z in masks536)x.Add(new XElement(z));return x;
 }
 void Load536(XElement x){
  if(x==null)x=defaults536;
  if(x.Name!="edit")throw new IOException("Mẫu Auto Edit không hợp lệ.");
  int v;if(Int32.TryParse((string)x.Attribute("voice"),out v)&&v>=0&&v<av536.Items.Count)av536.SelectedIndex=v;
  foreach(var a in ae536){var c=a.Value;string value=(string)x.Attribute(a.Key)??(string)defaults536.Attribute(a.Key);
   if(c is TextBox)c.Text=value;
   else if(Int32.TryParse(value,out v)){
    if(c is CheckBox)((CheckBox)c).Checked=v==1;
    else if(c is NumericUpDown){var n=(NumericUpDown)c;n.Value=Math.Min(n.Maximum,Math.Max(n.Minimum,v));}
    else {var b=(ComboBox)c;b.SelectedIndex=Math.Max(0,Math.Min(b.Items.Count-1,v));}
   }
  }
  masks536.Clear();foreach(var z in x.Elements("zone").Take(8))if(!Preview534.Decode((string)z.Attribute("rect")??"").IsEmpty)masks536.Add(new XElement(z));Zones536();
 }
 void Zones536(){
  int idx=zones536.SelectedIndex;zones536.Items.Clear();int i=0;
  foreach(var z in masks536){var r=Preview534.Decode((string)z.Attribute("rect"));int n;
   if(!Int32.TryParse((string)z.Attribute("style"),out n)||n<0||n>3)z.SetAttributeValue("style",n=0);
   zones536.Items.Add((++i)+((string)z.Attribute("off")=="1"?" · Ẩn":"")+((string)z.Attribute("lock")=="1"?" · Khóa":"")+" · "+new[]{"Mềm","Mờ","Khảm","Đen"}[n]+" · "+String.Format("{0:0.#}% {1:0.#}% · {2:0.#}×{3:0.#}%",100*r.X,100*r.Y,100*r.Width,100*r.Height));}
  if(i>0)zones536.SelectedIndex=idx<0?i-1:Math.Min(i-1,idx);
 }
 void Mask536(string what){
  try{
   if(what=="Hoàn tác"){if(undo536.Count>0){var old=undo536.Pop();masks536.Clear();masks536.AddRange(old.Elements("zone"));Zones536();}return;}
   int i=zones536.SelectedIndex;var z=i<0||what=="+ Vùng"?null:masks536[i];
   if(z==null&&what!="+ Vùng")return;
   if(z!=null&&(string)z.Attribute("lock")=="1"&&what!="Khóa"){msg536.Text="Bấm Khóa lần nữa để mở khóa.";return;}
   if((z==null||what=="Nhân đôi")&&masks536.Count>=8){msg536.Text="Tối đa 8 vùng.";return;}
   if(what=="+ Vùng"||what=="Sửa"){
    if(current536==null||!Dubbing53.Ready(dubHome53)){msg536.Text="Chọn video và cài bộ lồng tiếng trước.";return;}
    using(var f=new Preview534(Dubbing53.Python(dubHome53),DubScript53("preview534.py"),current536.Input,z==null?"":(string)z.Attribute("rect"),z==null?0:(int)z.Attribute("style"))){
     if(f.ShowDialog(this)!=DialogResult.OK)return;
     undo536.Push(Snapshot536());if(z==null){z=new XElement("zone");masks536.Add(z);}
     z.SetAttributeValue("rect",f.Value);z.SetAttributeValue("style",f.StyleIndex);
    }
   }else{undo536.Push(Snapshot536());if(what=="Xóa")masks536.Remove(z);else if(what=="Nhân đôi")masks536.Add(new XElement(z));else{string k=what=="Khóa"?"lock":"off";z.SetAttributeValue(k,(string)z.Attribute(k)=="1"?0:1);}}
   Zones536();if(what=="+ Vùng"||what=="Nhân đôi")zones536.SelectedIndex=masks536.Count-1;Save536();
  }catch(Exception ex){msg536.Text=ex.Message;}
 }
 void Save536(){if(current536!=null&&Directory.Exists(current536.Folder))StateFiles.Write(Path536(current536),Snapshot536());}
 void Template536(string op){
  try{
   if(op=="Lưu mẫu"){using(var f=new SaveFileDialog{Filter="BÉO Auto Edit|*.xml",FileName="AutoEdit.xml"})if(f.ShowDialog(this)==DialogResult.OK)Snapshot536().Save(f.FileName);}
   else if(op=="Mở mẫu"){using(var f=new OpenFileDialog{Filter="BÉO Auto Edit|*.xml"})if(f.ShowDialog(this)==DialogResult.OK){if(new FileInfo(f.FileName).Length>65536)throw new IOException("Mẫu quá lớn.");Load536(XElement.Load(f.FileName));undo536.Clear();}}
   else if(op=="Lô"){
    if(MessageBox.Show(this,"Thay thiết lập và toàn bộ vùng che cho "+dubQueue53.Count+" video? Vị trí tính theo % hình gốc. Chỉ áp dụng khi bố cục giống nhau.","Auto Edit",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
    var x=Snapshot536();foreach(var j in dubQueue53){Results535.Migrate(j,dubHome53);StateFiles.Write(Path536(j),x);}SaveDub53();msg536.Text="Đã áp dụng cho "+dubQueue53.Count+" video.";
   }else{
    var x=new XElement(defaults536);x.Add(masks536.Select(z=>new XElement(z)).ToArray());
    if(op!="Basic"){x.SetAttributeValue("focus",1);x.SetAttributeValue("contrast",105);x.SetAttributeValue("sat",106);x.SetAttributeValue("zoom",3);x.SetAttributeValue("speed",1);}
    if(op=="Creative Edit"){x.SetAttributeValue("ratio",1);x.SetAttributeValue("grain",12);x.SetAttributeValue("zoom",6);x.SetAttributeValue("fade",1);}
    Load536(x);msg536.Text=op+" · Đã giữ các vùng che.";
   }Save536();
  }catch(Exception ex){MessageBox.Show(this,ex.Message);}
 }
 void Queue536(int index){
  loading536=true;aq536.Items.Clear();foreach(var j in dubQueue53)aq536.Items.Add(j.State+"  ·  "+Path.GetFileName(j.Input));if(aq536.Items.Count>0)aq536.SelectedIndex=Math.Max(0,Math.Min(index,aq536.Items.Count-1));loading536=false;Select536();
 }
 void Select536(){
  if(loading536||working536)return;
  try{
   Save536();current536=aq536.SelectedIndex<0?null:dubQueue53[aq536.SelectedIndex];undo536.Clear();serial536++;seek536.Value=0;Replace536(frame536,null);Replace536(strip536,null);
   if(current536==null)return;
   Results535.Migrate(current536,dubHome53);SaveDub53();var x=StateFiles.Read(Path536(current536));if(x==null){x=new XElement(defaults536);if(!Preview534.Decode(current536.Region).IsEmpty)x.Add(new XElement("zone",new XAttribute("rect",current536.Region),new XAttribute("style",current536.MaskStyle)));}
   Load536(x);Preview536(false,false);
  }catch(Exception ex){msg536.Text=ex.Message;}
 }
 static void Replace536(PictureBox box,Image img){var old=box.Image;box.Image=img;if(old!=null)old.Dispose();}
 SubtitleProcess view536;
 async void Preview536(bool after,bool play){
  if(current536==null||busy)return;
  if(!Dubbing53.Ready(dubHome53)){msg536.Text="Cài bộ lồng tiếng để dùng Auto Edit.";return;}
  int id=++serial536;var j=current536;string prefix=Path.Combine(j.Folder,"pv"+Guid.NewGuid().ToString("N"));string photo=prefix+(play?".gif":".jpg"),timeline=Path.Combine(j.Folder,"strip536.jpg");
  try{
   if(view536!=null)view536.Cancel();var py=Dubbing53.Python(dubHome53);var script=DubScript53("edit536.py");
   (after?Snapshot536():new XElement("edit")).Save(prefix+".xml");
   string args="--input "+KokoroEngine.Q(j.Input)+" --config "+KokoroEngine.Q(prefix+".xml")+" --preview "+KokoroEngine.Q(photo)+" --position "+seek536.Value+" --strip "+KokoroEngine.Q(timeline);
   msg536.Text="Đang dựng xem trước…";
   using(var w=new SubtitleProcess()){view536=w;try{await Task.Run(()=>w.Run(py,script,args,(p,t)=>{}));}finally{if(view536==w)view536=null;}}
   if(id!=serial536||IsDisposed)return;
   Replace536(frame536,Image.FromStream(new MemoryStream(File.ReadAllBytes(photo))));
   if(File.Exists(timeline))Replace536(strip536,Image.FromStream(new MemoryStream(File.ReadAllBytes(timeline))));
   msg536.Text=(after?"Sau chỉnh sửa":"Gốc")+"  ·  "+File.ReadAllText(photo+".txt")+"  ·  Xem hình, chưa ghép tiếng và phụ đề.";
  }catch(Exception ex){if(id==serial536&&!IsDisposed)msg536.Text=ex.Message;}
  finally{foreach(var f in new[]{photo,photo+".txt",prefix+".xml"})try{File.Delete(f);}catch{}}
 }
 async Task Export536(bool all){
  if(busy||working536||current536==null)return;
  if(!Dubbing53.Ready(dubHome53)){MessageBox.Show(this,"Cài bộ lồng tiếng trước.");return;}
  int idx=aq536.SelectedIndex;working536=true;var original=current536;
  try{
   Save536();SaveDubDraft53();if(view536!=null)view536.Cancel();serial536++;
   var jobs=all?dubQueue53.ToList():new List<DubJob53>{original};int ok=0,failed=0;
   foreach(var j in jobs){
    Load536(StateFiles.Read(Path536(j)));Results535.Migrate(j,dubHome53);StateFiles.Write(Path536(j),Snapshot536());dubCancel53=false;
    msg536.Text="Đang xuất "+Path.GetFileName(j.Input);
    if(On536("dub")){
     if(On536("rewrite")&&String.IsNullOrEmpty(j.Reference)&&!File.Exists(Path.Combine(dubHome53,"mt532","installed.txt"))){MessageBox.Show(this,"Dùng Dịch và duyệt với Qwen trong tab Lồng tiếng để cài mô hình trước, hoặc bỏ chọn AI Rewrite.");break;}
     await RunDub53(true,false,j);
    }else{
     var scratch=new DubJob53{Input=j.Input,Folder=Path.Combine(j.Folder,"render536")};var r=new Results535(scratch);SetBusy(true);j.State="Đang chạy";j.Error="";
     try{
      r.Start();Directory.CreateDirectory(r.Folder);r.Step="Auto Edit";r.Options="Original audio";
      await DubWorker53("edit536.py","--input "+KokoroEngine.Q(j.Input)+" --config "+KokoroEngine.Q(Path536(j))+" --output "+KokoroEngine.Q(r.Output)+" --voice "+KokoroEngine.Q(r.Voice));
      r.Save("OK","");j.Output=r.Output;j.State="Xong";
     }catch(Exception ex){j.State=dubCancel53?"Đã dừng":"Lỗi";j.Error=ex.Message;r.Save(dubCancel53?"CANCELLED":"FAILED",ex.ToString());}
     finally{j.Report535=r.Report;r.Clean();SetBusy(false);RefreshDub53();SaveDub53();}
    }
    if(dubCancel53)break;if(j.State=="Xong")ok++;else failed++;
   }
   status.Text=(dubCancel53?"Đã dừng · ":"Auto Edit · ")+ok+" xong · "+failed+" lỗi";
  }catch(Exception e){MessageBox.Show(this,e.Message);}
  finally{working536=false;current536=null;Queue536(idx);}
 }
 void BuildAuto536(){
  var page=new TabPage("Auto Edit"){Name="auto536",Padding=new Padding(10)};tabs.TabPages.Add(page);
  var grid=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3,RowCount=4};
  grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,254));grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,322));
  foreach(int n in new[]{48,0,30,52})grid.RowStyles.Add(new RowStyle(n==0?SizeType.Percent:SizeType.Absolute,n==0?100:n));
  page.Controls.Add(grid);extraControls.Add(grid);
  page.AllowDrop=true;page.DragEnter+=(s,e)=>{if(!busy&&e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};page.DragDrop+=(s,e)=>{if(!busy){int n=dubQueue53.Count;AddDubFiles53((string[])e.Data.GetData(DataFormats.FileDrop));Queue536(n);}};
  var top=Bar536();grid.Controls.Add(top,0,0);grid.SetColumnSpan(top,3);
  top.Controls.Add(Btn("+ Thêm video",(s,e)=>{using(var f=new OpenFileDialog{Multiselect=true,Filter="Video|*.mp4;*.mov;*.mkv"})if(f.ShowDialog()==DialogResult.OK){int n=dubQueue53.Count;AddDubFiles53(f.FileNames);Queue536(n);}},true));
  foreach(string name in new[]{"Basic","Smart Edit","Creative Edit","Lưu mẫu","Mở mẫu"})top.Controls.Add(Btn(name,(s,e)=>Template536(name)));
  top.Controls.Add(Btn("Cài bộ lồng tiếng",async(s,e)=>await SetupDubbing53()));
  var left=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=3,ColumnCount=1};grid.Controls.Add(left,0,1);
  left.RowStyles.Add(new RowStyle(SizeType.Absolute,36));left.RowStyles.Add(new RowStyle(SizeType.Percent,100));left.RowStyles.Add(new RowStyle(SizeType.Absolute,210));
  left.Controls.Add(Lab536("HÀNG ĐỢI  ·  Video nguồn"),0,0);left.Controls.Add(aq536,0,1);aq536.SelectedIndexChanged+=(s,e)=>Select536();
  var audio=Bar536(true);audio.Width=246;left.Controls.Add(audio,0,2);Opt536(audio,"dub","Lồng tiếng Trung → Anh Mỹ",1,0,1);
  foreach(var v in dubVoice53.Items)av536.Items.Add(v);av536.SelectedIndex=dubVoice53.SelectedIndex;audio.Controls.Add(av536);
  Opt536(audio,"bg","Nền gốc %",30);Opt536(audio,"sound","Âm nền",0,0,100,new[]{"Tách AI","Tắt nền"});
  Opt536(audio,"rewrite","AI Rewrite · Qwen (Trung)",0,0,1);Opt536(audio,"burn","Phụ đề Anh khi lồng tiếng",0,0,1);
  var mid=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4};grid.Controls.Add(mid,1,1);
  foreach(int n in new[]{48,0,32,72})mid.RowStyles.Add(new RowStyle(n==0?SizeType.Percent:SizeType.Absolute,n==0?100:n));
  var transport=Bar536();mid.Controls.Add(transport,0,0);transport.Controls.Add(Btn("Gốc",(s,e)=>Preview536(false,false)));transport.Controls.Add(Btn("Sau chỉnh sửa",(s,e)=>Preview536(true,false),true));transport.Controls.Add(Btn("▶ 3 giây",(s,e)=>Preview536(true,true)));
  mid.Controls.Add(frame536,0,1);mid.Controls.Add(seek536,0,2);mid.Controls.Add(strip536,0,3);seek536.MouseUp+=(s,e)=>Preview536(true,false);
  strip536.MouseClick+=(s,e)=>{seek536.Value=Math.Min(1000,Math.Max(0,e.X*1000/Math.Max(1,strip536.Width)));Preview536(true,false);};
  var side=Bar536(true);grid.Controls.Add(side,2,1);side.Controls.Add(Lab536("TÙY CHỈNH AUTO EDIT"));
  Opt536(side,"ratio","Khung hình",0,0,100,new[]{"Gốc","9:16","16:9","1:1"});Opt536(side,"res","Cạnh ngắn",0,0,100,new[]{"Theo nguồn","720 px","1080 px"});
  Opt536(side,"quality","Chất lượng",1,0,100,new[]{"Cao","Cân bằng","Gọn nhẹ"});
  Opt536(side,"mirror","Lật gương ngang",0,0,1);Opt536(side,"grain","Hạt nhiễu %");Opt536(side,"speed","Tốc độ",0,0,100,new[]{"1.00×","1.05×","1.10×","1.15×","1.20×","1.25×","1.30×"});
  Opt536(side,"focus","Tự căn vùng nổi bật khi cắt khung",0,0,1);Opt536(side,"zoom","Zoom nhẹ %",0,0,15);
  Opt536(side,"bright","Độ sáng",0,-30,30);Opt536(side,"contrast","Tương phản %",100,50,150);Opt536(side,"sat","Bão hòa %",100,0,180);
  Opt536(side,"trim","Rút khoảng lặng dài",0,0,1);Opt536(side,"fade","Mờ dần đầu và cuối",0,0,1);
  side.Controls.Add(Lab536("VÙNG CHE  ·  Tọa độ trên video gốc"));side.Controls.Add(zones536);
  foreach(string[] row in new[]{new[]{"+ Vùng","Sửa","Xóa"},new[]{"Ẩn","Khóa","Nhân đôi"},new[]{"Hoàn tác"}}){
   var bar=new FlowLayoutPanel{AutoSize=true,WrapContents=false};foreach(string op in row)bar.Controls.Add(Btn(op,(s,e)=>Mask536(op)));side.Controls.Add(bar);}
  Opt536(side,"opacity","Độ phủ %",100);Opt536(side,"edge","Mềm viền %",40);Opt536(side,"autoMask","Tự tìm phụ đề nếu chưa vẽ vùng",0,0,1);
  side.Controls.Add(Lab536("TƯ LIỆU  ·  Xóa đường dẫn để bỏ"));
  foreach(string k in new[]{"roll","music","sfx"}){
   var b=new FlowLayoutPanel{AutoSize=true,WrapContents=false};var t=new TextBox{Width=153};ae536[k]=t;
   b.Controls.Add(Btn(k=="roll"?"B-roll":k=="music"?"Nhạc nền":"SFX",(s,e)=>{using(var d=new OpenFileDialog{Filter=k=="roll"?"Video|*.mp4;*.mov;*.mkv":"Audio|*.wav;*.mp3;*.aac;*.m4a;*.flac"})if(d.ShowDialog()==DialogResult.OK)t.Text=d.FileName;}));b.Controls.Add(t);side.Controls.Add(b);}
  Opt536(side,"start","B-roll, SFX (s)",0,0,1800);Opt536(side,"musicVol","Nhạc %",12);Opt536(side,"sfxVol","SFX %",35);Opt536(side,"gpu","Ưu tiên NVIDIA · dự phòng CPU",0,0,1);
  grid.Controls.Add(msg536,0,2);grid.SetColumnSpan(msg536,3);
  var bottom=Bar536();grid.Controls.Add(bottom,0,3);grid.SetColumnSpan(bottom,3);
  bottom.Controls.Add(Btn("Áp dụng cho cả hàng đợi",(s,e)=>Template536("Lô")));
  bottom.Controls.Add(Btn("Xuất video",async(s,e)=>await Export536(false),true));bottom.Controls.Add(Btn("Xuất cả lô",async(s,e)=>await Export536(true)));
  foreach(string cmd in new[]{"Mở kết quả","Báo cáo"})bottom.Controls.Add(Btn(cmd,(s,e)=>{try{if(current536==null)return;string p=cmd=="Báo cáo"?current536.Report535:current536.Output;if(File.Exists(p))System.Diagnostics.Process.Start(cmd=="Báo cáo"?p:Path.GetDirectoryName(p));else msg536.Text="Chưa có kết quả.";}catch(Exception ex){msg536.Text=ex.Message;}}));
  bottom.Controls.Add(Btn("Bỏ file",(s,e)=>{if(current536!=null){int n=aq536.SelectedIndex;SaveDubDraft53();dubQueue53.Remove(current536);RefreshDub53();SaveDub53();Queue536(n);}}));
  defaults536=Snapshot536();tabs.SelectedIndexChanged+=(s,e)=>{if(busy)return;if(tabs.SelectedTab==page){current536=null;Queue536(aq536.SelectedIndex);}else try{Save536();}catch(Exception ex){status.Text=ex.Message;}};
  FormClosing+=(s,e)=>{try{if(view536!=null)view536.Cancel();if(!working536)Save536();}catch{}};
 }
}}
