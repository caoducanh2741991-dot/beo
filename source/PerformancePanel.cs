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
 readonly CheckBox autoWarm4112=new CheckBox{Text="Tự nạp trước Kokoro / VOICEVOX",AutoSize=true,Name="autoWarm4112",MaximumSize=new Size(330,0)};
 readonly Label warmHint=new Label{Name="warmStatus4112",AutoSize=true,MaximumSize=new Size(325,0),Text=""};
 readonly System.Windows.Forms.Timer warmTimer=new System.Windows.Forms.Timer{Interval=500};
 KokoroEngine backgroundWarm;
 string warmObserved="",warmAttempt="";
 DateTime warmDue;
 bool warmClosing,warmHasInput;
 [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
 struct MemoryStatus4112{public uint length,load;public ulong physical,available,page,availablePage,virtualTotal,virtualAvailable,extended;}
 [System.Runtime.InteropServices.DllImport("kernel32.dll",SetLastError=true)]
 static extern bool GlobalMemoryStatusEx(ref MemoryStatus4112 state);
 static bool WarmMemory(){
  try{var m=new MemoryStatus4112();m.length=(uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(MemoryStatus4112));return GlobalMemoryStatusEx(ref m)&&m.physical>=6L*1024*1024*1024&&m.available>=3L*1024*1024*1024;}catch{return false;}
 }
 readonly CheckBox gpuPersistent413=new CheckBox{Text="Giữ model Kokoro trên CUDA (thử nghiệm)",Name="gpuPersistent413",AutoSize=true,MaximumSize=new Size(325,0)};
 readonly CheckBox freshSrt413=new CheckBox{Text="Tạo SRT Kokoro mới · không dùng cache WAV",Name="freshSrt413",AutoSize=true,MaximumSize=new Size(325,0)};
 readonly CheckBox freshQueue414=new CheckBox{Text="Tạo mới · không cache WAV",Name="freshQueue414",AutoSize=true,MaximumSize=new Size(250,0),Margin=new Padding(0,6,0,4)};
 readonly Label queueFreshHint414=new Label{Tag="muted",AutoSize=true,MaximumSize=new Size(246,0),Text="",Font=new Font("Segoe UI",9)};
 readonly Label queueWarmHint414=new Label{Tag="muted",AutoSize=true,MaximumSize=new Size(246,0),Text="",Font=new Font("Segoe UI",9)};
 void RefreshFresh414(){
  if(freshSrt413.Checked!=freshQueue414.Checked)freshQueue414.Checked=freshSrt413.Checked;
  freshSrt413.Enabled=freshQueue414.Enabled=!busy&&!Program.SafeMode;
  if(beoBatchReady){skipFinished.Enabled=!busy&&!freshSrt413.Checked;queueFreshHint414.Text=freshSrt413.Checked?"Chạy lại tất cả file đã chọn, kể cả đã xong. Chỉ một giọng Kokoro, SRT khóa timeline. Cache cũ giữ nguyên.":"Dùng lại âm thanh hợp lệ; tùy chọn không cache chỉ có hiệu lực trong phiên này.";RefreshBeoSummary();}
 }
 readonly Label adaptiveHint413=new Label{Name="adaptiveHint413",AutoSize=true,MaximumSize=new Size(325,0)};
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
   new System.Xml.Linq.XAttribute("fast",fastKokoro.Checked?1:0),new System.Xml.Linq.XAttribute("warm",autoWarm4112.Checked?1:0),
   new System.Xml.Linq.XAttribute("gpu413",gpuPersistent413.Checked?1:0),new System.Xml.Linq.XAttribute("adaptiveCpu413",KokoroSession.AdaptiveCpuThreads)));
  }catch(Exception x){status.Text="Chưa lưu thiết lập hiệu năng: "+x.Message;}
 }
 void SyncPower(){
  StopBackgroundWarm();warmObserved=warmAttempt="";
  profile=cpuChoice.SelectedIndex;KokoroSession.Enabled=fastKokoro.Checked;KokoroSession.AdaptiveCpuThreads=0;adaptiveHint413.Text="Auto: ưu tiên GPU như trước.";KokoroSession.IdleSeconds=profile==0?45:profile==2?180:90;
  KokoroSession.Reset();SavePower();RefreshPower();
 }
 void RefreshPower(){
  if(liveEngine.IsDisposed||!liveEngine.Visible)return;
  string text="Kokoro / Piper  ·  "+CpuThreads()+" luồng\r\n"+(fastKokoro.Checked?KokoroSession.Status:"Chế độ tương thích");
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
  AddLabel(a,"KOKORO · CPU / CUDA",true);
  a.Controls.Add(gpuPersistent413);
  AddLabel(a,"Thử nghiệm: CUDA 12.8 / ONNX Runtime 1.28.2. Nếu lỗi, quay về bộ CUDA cũ; Auto vẫn có CPU dự phòng.",false);
  a.Controls.Add(Btn("Đo CPU / GPU & chọn Auto",async(s,e)=>await Benchmark413()));
  a.Controls.Add(adaptiveHint413);
  a.Controls.Add(Btn("Xóa lựa chọn Auto đã đo",(s,e)=>{KokoroSession.AdaptiveCpuThreads=0;adaptiveHint413.Text="Auto: ưu tiên GPU như trước.";StopBackgroundWarm();warmObserved=warmAttempt="";SavePower();}));
  a.Controls.Add(freshSrt413);extraControls.Add(freshSrt413);freshSrt413.CheckedChanged+=(s,e)=>RefreshFresh414();freshQueue414.CheckedChanged+=(s,e)=>{if(freshSrt413.Checked!=freshQueue414.Checked)freshSrt413.Checked=freshQueue414.Checked;};warmHint.TextChanged+=(s,e)=>queueWarmHint414.Text=warmHint.Text;
  AddLabel(a,"Áp dụng Tạo voice và Hàng đợi: SRT khóa timeline, một giọng Kokoro. Hàng đợi chạy lại cả file đã xong nếu được chọn. Không đọc/ghi cache WAV hoặc checkpoint; không xóa dữ liệu cũ.",false);
  AddLabel(b,"XỬ LÝ TRÊN CPU",true);
  var xml=StateFiles.Read(Path.Combine(stateDir,"performance416.xml"));
  int choice=1;
  if(xml!=null){measuredThreads=Math.Max(0,Math.Min(8,StateFiles.I(xml,"measured")));choice=Math.Max(0,Math.Min(3,StateFiles.I(xml,"profile")));}
  cpuChoice.Items.AddRange(new object[]{"Tiết kiệm · tối đa 2 luồng","Cân bằng · tối đa 4 luồng","Hiệu suất cao · tối đa 8 luồng"});
  if(measuredThreads>0)cpuChoice.Items.Add("Đã đo · "+measuredThreads+" luồng");
  profile=cpuChoice.SelectedIndex=choice<cpuChoice.Items.Count?choice:1;
  b.Controls.Add(cpuChoice);fastKokoro.Checked=!Program.SafeMode&&(xml==null||StateFiles.I(xml,"fast")!=0);
  fastKokoro.Enabled=!Program.SafeMode;KokoroSession.Enabled=fastKokoro.Checked;KokoroSession.IdleSeconds=profile==0?45:profile==2?180:90;b.Controls.Add(fastKokoro);
  autoWarm4112.Checked=!Program.SafeMode&&(xml==null||xml.Attribute("warm")==null||StateFiles.I(xml,"warm")!=0);
  autoWarm4112.Enabled=!Program.SafeMode;b.Controls.Add(autoWarm4112);
  gpuPersistent413.Checked=!Program.SafeMode&&xml!=null&&StateFiles.I(xml,"gpu413")==1;
  gpuPersistent413.Enabled=!Program.SafeMode;KokoroSession.GpuEnabled=gpuPersistent413.Checked;
  KokoroSession.AdaptiveCpuThreads=Program.SafeMode?0:Math.Max(0,Math.Min(8,xml==null?0:StateFiles.I(xml,"adaptiveCpu413")));
  if(KokoroSession.AdaptiveCpuThreads!=CpuThreads())KokoroSession.AdaptiveCpuThreads=0;
  adaptiveHint413.Text=KokoroSession.AdaptiveCpuThreads>0?"Auto: CPU theo phép đo ("+CpuThreads()+" luồng).":"Auto: ưu tiên GPU như trước.";
  gpuPersistent413.CheckedChanged+=(s,e)=>{StopBackgroundWarm();warmObserved=warmAttempt="";KokoroSession.GpuEnabled=gpuPersistent413.Checked;KokoroSession.AdaptiveCpuThreads=0;adaptiveHint413.Text="Auto: ưu tiên GPU như trước.";KokoroSession.Reset();SavePower();};
  freshSrt413.Enabled=!Program.SafeMode;
  AddLabel(b,"Nạp nền sau khi chọn giọng và mở kịch bản. Chỉ khi còn ≥ 3 GB RAM trống trên máy có ít nhất 6 GB RAM khả dụng cho hệ thống; không dùng ở chế độ Tiết kiệm.",false);
  autoWarm4112.CheckedChanged+=(s,e)=>{StopBackgroundWarm();warmObserved=warmAttempt="";SavePower();};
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
  mem.Controls.Add(Btn("Giải phóng model và mẫu nghe",(s,e)=>{StopBackgroundWarm();KokoroSession.Reset();measuredSpeech.Clear();ReadMemory();}));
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
  help.Controls.Add(Btn("Xem lỗi khởi động gần nhất",(s,e)=>{var path=Path.Combine(Path.GetTempPath(),"BEO_Startup_416.txt");if(File.Exists(path))Process.Start("notepad.exe",KokoroEngine.Q(path));else status.Text="Không có nhật ký lỗi khởi động 4.1.14.";}));
  pages.SelectedIndexChanged+=(s,e)=>{if(pages.SelectedIndex==2)ReadMemory();RefreshPower();};
 }
 // All warmups load models only: no script text, checkpoints, preview WAV or queue changes.
 static bool PrepareModel4112(KokoroEngine engine){
  if(Narration419.Vv(engine))return Narration419.Prepare(engine);
  if(!(engine.Kind==EngineKind.Kokoro||engine.International))return false;
  engine.CheckFiles();
  int mapped=engine.Speaker;
  string bank=Narration419.Mls(engine)?"":engine.International&&engine.Speaker>=20000?Narration419.Resolve(engine.Root,engine.Speaker,out mapped):engine.Kind==EngineKind.Kokoro?Mix417.Resolve(engine.Root,engine.Speaker,out mapped):engine.Kind==EngineKind.French?Intl418.French(engine.Root):"voices.bin";
  if(engine.International&&!Narration419.Mls(engine)&&engine.DeviceMode=="auto")engine.DeviceMode="cpu";KokoroSession.ApplyAuto(engine);
  return KokoroSession.Prepare(engine,bank);
 }
 void WarmInputChanged(bool available){warmHasInput=available;StopBackgroundWarm();warmObserved=warmAttempt="";}
 void StopBackgroundWarm(){
  if(backgroundWarm!=null)backgroundWarm.Cancel();
  if(!warmHint.IsDisposed)warmHint.Text="";
 }
 void WireWarmup4112(){
  warmTimer.Tick+=(s,e)=>WarmTick4112();
  voices.SelectedIndexChanged+=(s,e)=>{StopBackgroundWarm();warmObserved=warmAttempt="";};
  devicePicker.SelectedIndexChanged+=(s,e)=>{StopBackgroundWarm();warmObserved=warmAttempt="";};
  Shown+=(s,e)=>{if(!Program.SafeMode)warmTimer.Start();};
  FormClosing+=(s,e)=>{if(!busy){warmClosing=true;warmTimer.Stop();StopBackgroundWarm();}};
  Disposed+=(s,e)=>{warmClosing=true;warmTimer.Stop();warmTimer.Dispose();StopBackgroundWarm();};
 }
 void WarmTick4112(){
  if(warmClosing||IsDisposed||busy||Program.SafeMode)return;
  bool queue=tabs.SelectedTab==batchPage&&queueView50&&Key().StartsWith("K:",StringComparison.Ordinal)&&jobs.Any(j=>j.Selected&&j.State!=JobState.ImportFailed&&(freshSrt413.Checked||!skipFinished.Checked||j.State!=JobState.Done));
  bool studio=tabs.SelectedIndex==0&&!queueView50&&warmHasInput&&cues.Count>0;
  if(!autoWarm4112.Checked||profile==0||(!studio&&!queue)||voices.SelectedItem==null||TwoSpeakers){if(backgroundWarm!=null)StopBackgroundWarm();return;}
  // The queue signature does not depend on a specific file or its row selection.
  string signature=Key()+"|"+SelectedDevice()+"|"+CpuThreads()+"|"+(queue?"QUEUE":sourcePath);
  if(warmObserved!=signature){
   StopBackgroundWarm();warmObserved=signature;warmAttempt="";warmDue=DateTime.UtcNow.AddMilliseconds(1000);
  }
  if(warmAttempt==signature&&warmHint.Text=="Đã nạp trước bộ đọc"&&!Key().StartsWith("VV:")&&KokoroSession.Status=="Đã giải phóng RAM")warmHint.Text="";
  if(backgroundWarm!=null||warmAttempt==signature||DateTime.UtcNow<warmDue)return;
  warmAttempt=signature;
  if(!WarmMemory())return;
  KokoroEngine engine=null;
  try{
   engine=EngineFor(catalog.Get(Key()),true);bool vv=Narration419.Vv(engine);
   if(vv){if(!VoicevoxHost.Installed){engine.Dispose();return;}}
   else{
    // GPU preload is opt-in, with CUDA/VRAM verification inside the child.
    KokoroSession.ApplyAuto(engine);
    bool gpu=KokoroSession.WantsGpu(engine);
    if(!fastKokoro.Checked||!(engine.Kind==EngineKind.Kokoro||engine.International)||Narration419.Mls(engine)||(engine.Speaker>=10000&&engine.Kind!=EngineKind.Kokoro)||
      (!gpu&&(engine.DeviceMode=="gpu"||(engine.DeviceMode=="auto"&&engine.Kind==EngineKind.Kokoro&&NativeGpu.Installed(root)&&!engine.NativeForcedCpu)))||!File.Exists(engine.ModelFile)||new FileInfo(engine.ModelFile).Length<1048576){engine.Dispose();return;}
   }
   engine.DeviceChanged=null;engine.ActivityChanged=null;
   backgroundWarm=engine;warmHint.Text="Đang nạp trước bộ đọc…";
   RunBackgroundWarm4112(engine,signature);
  }catch{if(engine!=null)engine.Dispose();backgroundWarm=null;warmHint.Text="";}
 }
 async void RunBackgroundWarm4112(KokoroEngine engine,string signature){
  bool ok=false;try{ok=await Task.Run(()=>PrepareModel4112(engine));}catch{}
  finally{
   bool show=!warmClosing&&!IsDisposed&&!warmHint.IsDisposed&&warmObserved==signature&&!engine.Cancelled;
   engine.Dispose();if(backgroundWarm==engine)backgroundWarm=null;
   if(show)warmHint.Text=ok?"Đã nạp trước bộ đọc":"";
  }
 }
 async Task PrepareSelectedVoice(){
  if(busy)return;
  StopBackgroundWarm();
  try{
   using(var engine=NewEngine()){
    active=engine;SetBusy(true);status.Text="Đang nạp model giọng đã chọn…";
    bool ok=await Task.Run(()=>PrepareModel4112(engine));
    status.Text=ok?"Đã nạp model. Tạo voice ngay để tận dụng phiên đang giữ model.":"Giọng hoặc thiết bị này sẽ nạp theo chế độ hiện tại khi tạo voice.";
   }
  }catch(OperationCanceledException){status.Text="Đã dừng nạp model.";}catch(Exception ex){status.Text="Chưa nạp: "+ex.Message;}finally{active=null;SetBusy(false);RefreshPower();}
 }
 void ReadMemory(){
  using(var process=Process.GetCurrentProcess()){
   ramLabel.Text="Ứng dụng   "+process.WorkingSet64/1048576+" MB\r\nTiến trình bộ đọc (RAM)   "+KokoroSession.MemoryMb()+" MB";
  }
 }
 async Task Benchmark413(){
  if(busy||Program.SafeMode)return;
  if(!fastKokoro.Checked){adaptiveHint413.Text="Bật giữ model CPU trước khi đo.";return;}
  if(!NativeGpu.Installed(root)){adaptiveHint413.Text="Chưa cài gói ONNX CUDA để so sánh.";return;}
  var sample=new[]{"Everyone told Marcus the old pickup was worth nothing, but he refused to sell it.",
   "For nearly thirty years, the truck had been parked behind his father's small repair shop.",
   "The paint had faded, the tires were flat, and the engine had not started in years.",
   "But inside the glove box, Marcus found a photograph that made him reconsider everything.",
   "It showed his father standing beside that very truck, smiling on his first day in business.",
   "Marcus remembered how his father worked late every evening to keep the little shop open."};
  string temp=Path.Combine(Path.GetTempPath(),"beo-bench413-"+Guid.NewGuid().ToString("N")+".wav");
  int prior=KokoroSession.AdaptiveCpuThreads;
  try{
   using(var selected=NewEngine()){if(selected.Kind!=EngineKind.Kokoro){adaptiveHint413.Text="Chọn một giọng Kokoro trước khi đo.";return;}}
   StopBackgroundWarm();SetBusy(true);KokoroSession.AdaptiveCpuThreads=0;
   var totals=new Dictionary<string,double>();var first=new Dictionary<string,double>();string gpuStatus="",gpuError="";
   for(int round=0;round<2;round++){
    foreach(string mode in round==0?new[]{"cpu","gpu"}:new[]{"gpu","cpu"}){
     if(mode=="gpu"&&gpuError.Length>0)continue;
     using(var eng=NewEngine()){
      eng.DeviceMode=mode;eng.BypassAudioCache=true;eng.PreviewCache=null;eng.Archive=null;active=eng;
      status.Text="Đang đo "+eng.VoiceName+" · "+mode+" · lượt "+(round+1)+"/2 · không cache WAV";
      try{
       var result=await Task.Run(()=>{
        KokoroSession.Reset();eng.CheckFiles();var clock=Stopwatch.StartNew();double cold=0;
        for(int i=0;i<sample.Length;i++){var w=eng.Generate(sample[i],1,temp);if(w.Samples.Length==0)throw new IOException("Âm thanh trống.");if(i==0)cold=clock.Elapsed.TotalSeconds;}
        return new double[]{cold,clock.Elapsed.TotalSeconds};
       });
       if(eng.Cancelled)throw new OperationCanceledException();
       if(mode=="gpu"){gpuStatus=eng.DeviceInfo;if(!gpuStatus.StartsWith("NVIDIA CUDA"))throw new IOException("GPU không được xác nhận.");}
       double t;totals.TryGetValue(mode,out t);totals[mode]=t+result[1]/2;
       first.TryGetValue(mode,out t);first[mode]=t+result[0]/2;
      }catch(OperationCanceledException){throw;}catch(Exception error){if(mode=="cpu")throw;gpuError=error.Message;}
     }
    }
   }
   bool cpu=gpuError.Length>0||!totals.ContainsKey("gpu")||totals["cpu"]<=totals["gpu"]*1.05;
   KokoroSession.AdaptiveCpuThreads=cpu?CpuThreads():0;
   adaptiveHint413.Text="CPU "+totals["cpu"].ToString("F2")+"s (câu đầu "+first["cpu"].ToString("F2")+"s)"+(gpuError.Length>0?"\r\nCUDA không đo được": "\r\nGPU "+totals["gpu"].ToString("F2")+"s (câu đầu "+first["gpu"].ToString("F2")+"s)"+(gpuStatus.Contains("phiên giữ model")?" · giữ model":" · đường cũ"))+"\r\nAuto: "+(cpu?"CPU":"GPU")+" · 6 câu mới, trung bình 2 lượt nguội.";
   if(gpuError.Length>0)adaptiveHint413.Text+="\r\n"+gpuError.Substring(0,Math.Min(180,gpuError.Length));
   SavePower();status.Text="Đã đo TTS mới (không căn timeline, không cache) và lưu lựa chọn Auto.";
  }catch(OperationCanceledException){KokoroSession.AdaptiveCpuThreads=prior;status.Text="Đã dừng đo CPU / GPU.";}
  catch(Exception ex){KokoroSession.AdaptiveCpuThreads=prior;status.Text="Chưa đo được: "+ex.Message;}
  finally{active=null;KokoroSession.Reset();SetBusy(false);warmObserved=warmAttempt="";try{File.Delete(temp);}catch{}}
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
