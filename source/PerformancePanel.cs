using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Threading.Tasks;
namespace V15Voice {
public partial class MainForm {
 readonly ComboBox cpuChoice=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=300,Name="cpuProfile"};
 readonly Label liveEngine=new Label{AutoSize=true,MaximumSize=new Size(350,0),Name="engineStatus"};
 readonly Label tuneResult=new Label{AutoSize=true,MaximumSize=new Size(340,0)};
 readonly Label ramLabel=new Label{AutoSize=true,MaximumSize=new Size(340,0)};
 readonly CheckBox fastKokoro=new CheckBox{Text="Giữ Kokoro / Piper Pháp trong RAM",AutoSize=true,Name="keepKokoro",MaximumSize=new Size(330,0)};
 readonly System.Diagnostics.Stopwatch runTime=new System.Diagnostics.Stopwatch();
 int measuredThreads,profile;
 volatile bool pauseQueue;
 Button pauseButton;
 int CpuThreads(){
  int cores=Environment.ProcessorCount;
  int cap=profile==0?2:profile==1?4:profile==2?8:measuredThreads;
  return Math.Max(1,Math.Min(cores,cap>0?cap:4));
 }
 void SavePower(){
  if(Program.SafeMode)return;
  try{StateFiles.Write(Path.Combine(stateDir,"performance416.xml"),new System.Xml.Linq.XElement("performance",
   new System.Xml.Linq.XAttribute("profile",profile),new System.Xml.Linq.XAttribute("measured",measuredThreads),
   new System.Xml.Linq.XAttribute("fast",fastKokoro.Checked?1:0)));
  }catch(Exception x){status.Text="Chưa lưu thiết lập hiệu năng: "+x.Message;}
 }
 void SyncPower(){
  profile=cpuChoice.SelectedIndex;KokoroSession.Enabled=fastKokoro.Checked;KokoroSession.IdleSeconds=profile==0?45:profile==2?180:90;
  KokoroSession.Reset();SavePower();RefreshPower();
 }
 void RefreshPower(){
  if(liveEngine.IsDisposed||!liveEngine.Visible)return;
  string text="Kokoro / Piper CPU  ·  "+CpuThreads()+" luồng\r\n"+(fastKokoro.Checked?KokoroSession.Status:"Chế độ tương thích");
  if(liveEngine.Text!=text)liveEngine.Text=text;
 }
 static FlowLayoutPanel SettingsColumn(TableLayoutPanel host,int i){
  var flow=new FlowLayoutPanel{FlowDirection=FlowDirection.TopDown,WrapContents=false,Dock=DockStyle.Fill,AutoScroll=true,Padding=new Padding(14,6,6,12),Margin=new Padding(0)};
  host.Controls.Add(flow,i,0);return flow;
 }
 TableLayoutPanel Sheet(TabControl pages,string title){
  var page=new TabPage(title);pages.TabPages.Add(page);
  var host=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=1,ColumnCount=2,Padding=new Padding(6)};
  host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));page.Controls.Add(host);
  return host;
 }
 void BuildPreferences(TabPage page,out FlowLayoutPanel right){
  page.Padding=new Padding(10,6,10,10);
  var shell=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=2,ColumnCount=1,Margin=Padding.Empty};
  shell.RowStyles.Add(new RowStyle(SizeType.Absolute,54));shell.RowStyles.Add(new RowStyle(SizeType.Percent,100));page.Controls.Add(shell);
  var bar=new TableLayoutPanel{ColumnCount=2,RowCount=1,Dock=DockStyle.Fill};
  bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,224));
  bar.Controls.Add(new Label{Text="Thiết lập   /   BÉO Voice Studio Lite "+BEO.BeoBrand.Version,Font=new Font("Segoe UI",13,FontStyle.Bold),TextAlign=ContentAlignment.MiddleLeft,Dock=DockStyle.Fill},0,0);
  var update=Btn("Cập nhật từ ZIP",(s,e)=>ChooseUpdate(),true);update.Name="updateFromZip";update.Anchor=AnchorStyles.Right;bar.Controls.Add(update,1,0);extraControls.Add(update);shell.Controls.Add(bar,0,0);
  var pages=new TabControl{Name="preferences416",Dock=DockStyle.Fill,Padding=new Point(14,7)};
  shell.Controls.Add(pages,0,1);extraControls.Add(pages);
  var perf=Sheet(pages,"Hiệu năng");var a=SettingsColumn(perf,0);var b=SettingsColumn(perf,1);
  BuildDeviceAndUpdates(a);
  AddLabel(a,"Trạng thái bộ đọc",true);a.Controls.Add(liveEngine);
  AddLabel(b,"XỬ LÝ TRÊN CPU",true);
  var xml=StateFiles.Read(Path.Combine(stateDir,"performance416.xml"));
  int choice=1;
  if(xml!=null){measuredThreads=Math.Max(0,Math.Min(8,StateFiles.I(xml,"measured")));choice=Math.Max(0,Math.Min(3,StateFiles.I(xml,"profile")));}
  cpuChoice.Items.AddRange(new object[]{"Tiết kiệm · tối đa 2 luồng","Cân bằng · tối đa 4 luồng","Hiệu suất cao · tối đa 8 luồng"});
  if(measuredThreads>0)cpuChoice.Items.Add("Đã đo · "+measuredThreads+" luồng");
  profile=cpuChoice.SelectedIndex=choice<cpuChoice.Items.Count?choice:1;
  b.Controls.Add(cpuChoice);fastKokoro.Checked=!Program.SafeMode&&(xml==null||StateFiles.I(xml,"fast")!=0);
  fastKokoro.Enabled=!Program.SafeMode;KokoroSession.Enabled=fastKokoro.Checked;KokoroSession.IdleSeconds=profile==0?45:profile==2?180:90;b.Controls.Add(fastKokoro);
  cpuChoice.SelectedIndexChanged+=(s,e)=>SyncPower();fastKokoro.CheckedChanged+=(s,e)=>SyncPower();
  AddLabel(b,"Tự giải phóng sau 45 / 90 / 180 giây nghỉ theo cấu hình CPU. Nếu bộ đọc không tương thích, ứng dụng tự dùng cách chạy cũ.",false);
  b.Controls.Add(Btn("Nạp trước giọng đang chọn",async(s,e)=>await PrepareSelectedVoice()));
  b.Controls.Add(Btn("Đo tốc độ Kokoro trên CPU",async(s,e)=>await TuneCpu()));
  b.Controls.Add(tuneResult);
  AddLabel(b,"Phép đo dùng giọng Adam, không thay đổi tốc độ đọc. Nhiều luồng hơn có thể chạy chậm hơn.",false);
  var voice=Sheet(pages,"Giọng và mẫu");var packs=SettingsColumn(voice,0);right=SettingsColumn(voice,1);
  VoicevoxPanel(packs);
  packs.Controls.Add(Btn("Cài Tom · Pháp (67 MB)",async(s,e)=>{if(busy)return;try{SetBusy(true);status.Text="Đang tải Tom từ kho sherpa-onnx…";await System.Threading.Tasks.Task.Run(()=>Narration419.InstallTom(root));System.Windows.Forms.MessageBox.Show("Đã cài Tom. Mở lại ứng dụng để chọn giọng.");}catch(Exception ex){System.Windows.Forms.MessageBox.Show(ex.Message);}finally{SetBusy(false);}}));
  BuildVietnameseTools(packs);packs.Controls.Add(Btn("Giọng cộng đồng",(s,e)=>ShowCommunityVoices()));AddLabel(right,"CÔNG CỤ VÀ CẤU HÌNH",true);
  var memory=Sheet(pages,"Bộ nhớ");var mem=SettingsColumn(memory,0);var folder=SettingsColumn(memory,1);
  AddLabel(mem,"BỘ NHỚ ĐANG DÙNG",true);mem.Controls.Add(ramLabel);
  mem.Controls.Add(Btn("Giải phóng model và mẫu nghe",(s,e)=>{KokoroSession.Reset();measuredSpeech.Clear();ReadMemory();}));
  AddLabel(mem,"Giữ nguyên giọng, bản ghi trên đĩa và tiến độ đã lưu.",false);
  AddLabel(folder,"DỮ LIỆU TRÊN MÁY",true);folder.Controls.Add(Btn("Mở thư mục dữ liệu",(s,e)=>Process.Start("explorer.exe",KokoroEngine.Q(stateDir))));
  folder.Controls.Add(Btn("Kiểm tra dung lượng cache",async(s,e)=>{try{var dir=Path.Combine(stateDir,"text_audio");long bytes=await Task.Run(()=>Directory.Exists(dir)?new DirectoryInfo(dir).EnumerateFiles("*.wav").Sum(f=>f.Length):0L);status.Text="Cache TXT: "+(bytes/1048576.0).ToString("F1")+" MB";}catch(Exception err){status.Text=err.Message;}}));
  var view=Sheet(pages,"Giao diện");var theme=SettingsColumn(view,0);var fonts=SettingsColumn(view,1);
  AddLabel(theme,"MÀU GIAO DIỆN",true);AddLabel(fonts,"CỠ CHỮ",true);
  for(int i=0;i<beoThemePick.Items.Count;i++){int index=i;theme.Controls.Add(Btn(beoThemePick.Items[i].ToString(),(s,e)=>beoThemePick.SelectedIndex=index));}
  for(int i=0;i<beoFontPick.Items.Count;i++){int index=i;fonts.Controls.Add(Btn(beoFontPick.Items[i].ToString(),(s,e)=>beoFontPick.SelectedIndex=index));}
  var system=Sheet(pages,"Hệ thống");var main=SettingsColumn(system,0);var help=SettingsColumn(system,1);
  BuildAiTools(main);AddLabel(main,"CẬP NHẬT",true);AddLabel(main,"Chọn gói ZIP nguyên bản ở góc trên. Hãy lưu công việc trước khi cập nhật.",false);
  AddLabel(help,"KHÔI PHỤC",true);AddLabel(help,"Nếu ứng dụng không mở, chạy V15VoiceStudio.exe --safe-mode từ thư mục cài đặt. Phiên tạm không thay thế phiên đã lưu.",false);
  help.Controls.Add(Btn("Mở thư mục ứng dụng",(s,e)=>Process.Start("explorer.exe",KokoroEngine.Q(root))));
  help.Controls.Add(Btn("Xem lỗi khởi động gần nhất",(s,e)=>{var path=Path.Combine(Path.GetTempPath(),"BEO_Startup_416.txt");if(File.Exists(path))Process.Start("notepad.exe",KokoroEngine.Q(path));else status.Text="Không có nhật ký lỗi khởi động 4.1.11.";}));
  pages.SelectedIndexChanged+=(s,e)=>{if(pages.SelectedIndex==2)ReadMemory();RefreshPower();};
 }
 async Task PrepareSelectedVoice(){
  if(busy)return;
  try{
   using(var engine=NewEngine()){
    active=engine;SetBusy(true);status.Text="Đang nạp model giọng đã chọn…";
    bool ok=await Task.Run(()=>{
     if(Narration419.Vv(engine)){VoicevoxHost.Ensure(engine);return true;}
     if(!(engine.Kind==EngineKind.Kokoro||engine.International))return false;
     engine.CheckFiles();
     int mapped=engine.Speaker;
     string bank=Narration419.Mls(engine)?"":engine.International&&engine.Speaker>=20000?Narration419.Resolve(root,engine.Speaker,out mapped):engine.Kind==EngineKind.Kokoro?Mix417.Resolve(root,engine.Speaker,out mapped):engine.Kind==EngineKind.French?Intl418.French(root):"voices.bin";
     if(engine.International&&!Narration419.Mls(engine)&&engine.DeviceMode=="auto")engine.DeviceMode="cpu";
     return KokoroSession.Prepare(engine,bank);
    });
    status.Text=ok?"Đã nạp model. Tạo voice ngay để tận dụng model trong RAM.":"Giọng hoặc thiết bị này sẽ nạp theo chế độ hiện tại khi tạo voice.";
   }
  }catch(OperationCanceledException){status.Text="Đã dừng nạp model.";}catch(Exception ex){status.Text="Chưa nạp: "+ex.Message;}finally{active=null;SetBusy(false);RefreshPower();}
 }
 void ReadMemory(){
  using(var process=Process.GetCurrentProcess()){
   ramLabel.Text="Ứng dụng   "+process.WorkingSet64/1048576+" MB\r\nBộ đọc CPU   "+KokoroSession.MemoryMb()+" MB";
  }
 }
 async Task TuneCpu(){
  if(busy)return;
  string path=Path.Combine(Path.GetTempPath(),"beo_speed_"+Guid.NewGuid().ToString("N")+".wav");
  try{
   SetBusy(true);
   var times=new Dictionary<int,double>();
   foreach(int n in new[]{1,2,4,6,8}.Where(i=>i<=Environment.ProcessorCount)){
    status.Text="Đang đo Adam · "+n+" luồng";
    var eng=new KokoroEngine{Root=root,Kind=EngineKind.Kokoro,Speaker=11,Threads=n,DeviceMode="cpu"};active=eng;
    using(eng){
     eng.CheckFiles();times[n]=await Task.Run(()=>{
      var clock=Stopwatch.StartNew();
      eng.Generate("We left the house early this morning.",1,path);
      eng.Generate("The river was quiet and the sun was rising.",1,path);
      return clock.Elapsed.TotalSeconds;
     });
     if(eng.Cancelled)throw new OperationCanceledException();
    }
   }
   measuredThreads=times.OrderBy(k=>k.Value).First().Key;
   string label="Đã đo · "+measuredThreads+" luồng";
   if(cpuChoice.Items.Count==4)cpuChoice.Items[3]=label;else cpuChoice.Items.Add(label);
   cpuChoice.SelectedIndex=3;SyncPower();
   tuneResult.Text=String.Join("   ",times.Select(k=>k.Key+" luồng: "+k.Value.ToString("F2")+"s"));
   status.Text="Đã chọn "+measuredThreads+" luồng theo phép thử Adam.";
  }catch(OperationCanceledException){status.Text="Đã dừng đo.";}catch(Exception ex){status.Text=ex.Message;}
  finally{active=null;SetBusy(false);try{File.Delete(path);}catch{}}
 }
}
}
