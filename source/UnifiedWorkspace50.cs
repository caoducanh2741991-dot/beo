using System;using System.IO;using System.Linq;using System.Drawing;using System.Windows.Forms;using System.Collections.Generic;using System.Threading.Tasks;
namespace V15Voice {public partial class MainForm {
 bool layoutWorking50;bool unifiedReady50,queueView50,switching50,detailsOpen50=true,advancedOpen50;string lastUiError50="";Wave layoutWave50;
 TableLayoutPanel detailHost50,actionHost50,metricBar50;FlowLayoutPanel actions50,advanced50;Button detailToggle50,draftButton50,advancedToggle50,report50;Label detailTitle50;Control waveHost50;
 readonly ToolTip tips50=new ToolTip();readonly ResourceSampler50 sampler50=new ResourceSampler50();
 Timer metricTimer50;bool sampling50;Label[] metrics50;
 sealed class Draft50 {public List<Cue> Cues;public string Path,Hash,Target,Output,Report;public bool Prose,TargetEnabled,Warmed;public int Mode;public Wave Wave;}
 Draft50 draft50;
 void InitializeWorkspace50(bool restored){
  if(!restored&&jobs.Count>0)ActivateQueue50();
  else{queueView50=false;detailsOpen50=true;LayoutWorkspace50();RefreshBeoSummary();RefreshDetail50();}
 }
 void RememberDraft50(){
  draft50=new Draft50{Cues=cues,Path=sourcePath,Hash=proseFileHash,Target=textTargetValue.Text,TargetEnabled=textTargetEnabled.Checked,Prose=proseInput,Mode=mode.SelectedIndex,Output=lastOutput,Report=lastVoiceReport,Wave=waveform,Warmed=warmHasInput};
  SaveProseProject();
 }
 void ActivateDraft50(bool restore=true){
  if(!unifiedReady50||switching50)return;
  switching50=true;try{
   bool wasQueue=queueView50;queueView50=false;editingJob=null;detailsOpen50=true;
   if(wasQueue&&restore&&draft50!=null){var d=draft50;proseInput=d.Prose;cues=d.Cues;sourcePath=d.Path;proseFileHash=d.Hash;lastOutput=d.Output;lastVoiceReport=d.Report;waveform=d.Wave;readingLive=false;settingTarget=true;try{textTargetEnabled.Checked=d.TargetEnabled;textTargetValue.Text=d.Target;}finally{settingTarget=false;}mode.SelectedIndex=d.Mode;Populate();RefreshWavePanel();SelectStudioSettings(proseInput);WarmInputChanged(d.Warmed);}
   jobGrid.ClearSelection();jobGrid.CurrentCell=null;LayoutWorkspace50();RefreshBeoSummary();RefreshDetail50();
  }finally{switching50=false;}
 }
 void ActivateQueue50(){
  if(!unifiedReady50||switching50||busy||jobs.Count==0)return;
  switching50=true;try{
   if(!queueView50){RememberDraft50();detailsOpen50=beoBatchLayout.ClientSize.Height>=650*beoAppearance.Scale/100f;}queueView50=true;
   if(jobGrid.CurrentRow==null&&jobGrid.Rows.Count>0)jobGrid.CurrentCell=jobGrid.Rows[0].Cells[1];
   if(jobGrid.CurrentRow!=null&&jobGrid.CurrentRow.Index<jobs.Count){var j=jobs[jobGrid.CurrentRow.Index];if(!Object.ReferenceEquals(editingJob,j)){waveform=null;RefreshWavePanel();EditQueued();}}
   LayoutWorkspace50();RefreshBeoSummary();RefreshDetail50();RefreshVoiceAdvice(true);
  }finally{switching50=false;}
 }
 void SyncQueueSelection50(){
  if(!unifiedReady50||switching50||busy||!queueView50)return;
  if(jobs.Count==0){ActivateDraft50();return;}ActivateQueue50();
 }
 void RefreshDetail50(){
  if(!unifiedReady50)return;
  var j=queueView50?editingJob:null;
  detailTitle50.Text=j!=null?j.Name+" · "+j.Cues.Count+" đoạn":String.IsNullOrEmpty(sourcePath)?"Bản đang soạn · "+cues.Count+" đoạn":Path.GetFileName(sourcePath)+" · "+cues.Count+" đoạn";
  draftButton50.Text=queueView50?"Bản soạn":"Bản soạn ✓";
  detailToggle50.Text=detailsOpen50?"Thu gọn ▴":"Chi tiết ▾";
  report50.Enabled=!busy;beoSelectedFile.Text=j==null?"Bản đang soạn":j.InputPath;
 }
 async Task RunUnified50(){
  if(busy)return;
  lastUiError50="";
  if(queueView50){await ExportBatch();}else await Export();
  RefreshDetail50();
 }
 void ShowReport50(BatchJob job=null){
  string path=job==null?lastVoiceReport:job.ReportPath;
  string error=job==null?lastUiError50:job.Error+(String.IsNullOrEmpty(job.StackTrace)?"":"\r\n"+job.StackTrace);
  if(job==null&&!String.IsNullOrEmpty(lastUiError50)){TextReport(lastUiError50,"Báo cáo lỗi");return;}
  if(!String.IsNullOrEmpty(path)&&File.Exists(path)){try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path){UseShellExecute=true});return;}catch(Exception ex){error+="\r\n"+ex.Message;}}
  if(!String.IsNullOrWhiteSpace(error)){TextReport(error,"Báo cáo lỗi");return;}status.Text="Chưa có báo cáo cho file đang chọn.";
 }
 void OpenUnifiedResult50(){
  var job=queueView50?editingJob:null;
  string path=job==null?lastOutput:job.OutputPath;
  if(!String.IsNullOrEmpty(path)&&File.Exists(path))OpenResult(path);else ShowReport50(job);
 }
 void MergeWorkspace50(){
  // The original studio is retained as an owned, hidden layout for backward-compatible handlers.
  // Move the actual controls (not duplicated state) into the single visible workspace.
  var old=tabs.TabPages[0];var hidden=old.Controls[0];var left=(TableLayoutPanel)grid.Parent;
  waveHost50=wavePanel.Parent;left.Controls.Remove(waveHost50);left.Controls.Remove(grid);
  var oldInfo=info.Parent;oldInfo.Controls.Remove(info);
  var oldActions=runBatch.Parent as FlowLayoutPanel;actions50=oldActions;
  beoBatchLayout.Controls.Remove(oldActions);
  // Keep all existing batch utilities; move script import into the same toolbar.
  var inspect=batchTools.Controls.Cast<Control>().First(c=>c.Text=="Xem file");
  batchTools.Controls.Remove(inspect);inspect.Dispose();
  var paste=Btn("Dán kịch bản",(s,e)=>Paste());paste.Name="paste50";batchTools.Controls.Add(paste);batchTools.Controls.SetChildIndex(paste,1);
  draftButton50=Btn("Bản soạn",(s,e)=>ActivateDraft50());draftButton50.Name="draft50";batchTools.Controls.Add(draftButton50);batchTools.Controls.SetChildIndex(draftButton50,2);
  var import50=batchTools.Controls.Cast<Control>().First(c=>c.Text=="+ Thêm SRT / TXT");import50.Text="+ SRT/TXT";tips50.SetToolTip(import50,"Thêm một hoặc nhiều tệp SRT / TXT");
  var folder50=batchTools.Controls.Find("batchFolderImport",true).Single();folder50.Text="+ Thư mục";tips50.SetToolTip(folder50,"Thêm thư mục SRT");
  tips50.SetToolTip(draftButton50,"Bản đang soạn");batchTools.WrapContents=true;batchTools.AutoScroll=false;
  // Retain the source grid plus selected-script tools.
  var left50=new TableLayoutPanel{Name="unifiedLeft50",Dock=DockStyle.Fill,ColumnCount=1,RowCount=5,Margin=new Padding(0,0,12,0)};
  foreach(int h in new[]{42,25,300,38})left50.RowStyles.Add(new RowStyle(SizeType.Absolute,h));left50.RowStyles.Add(new RowStyle(SizeType.Percent,100));
  left50.Controls.Add(batchTools,0,0);left50.Controls.Add(batchInfo,0,1);left50.Controls.Add(jobGrid,0,2);
  var detailBar=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3,RowCount=1,Margin=Padding.Empty};detailBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));detailBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,150));detailBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,118));
  detailTitle50=new Label{Name="detailTitle50",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,Font=new Font("Segoe UI",10,FontStyle.Bold)};
  report50=Btn("Xem báo cáo",(s,e)=>ShowReport50(queueView50?editingJob:null));report50.Name="report50";report50.AutoSize=false;report50.MinimumSize=System.Drawing.Size.Empty;report50.Dock=DockStyle.Fill;report50.Margin=new Padding(2);
  detailToggle50=Btn("Thu gọn ▴",(s,e)=>{detailsOpen50=!detailsOpen50;LayoutWorkspace50();RefreshDetail50();});detailToggle50.AutoSize=false;detailToggle50.MinimumSize=System.Drawing.Size.Empty;detailToggle50.Dock=DockStyle.Fill;detailToggle50.Margin=new Padding(2);
  detailBar.Controls.Add(detailTitle50,0,0);detailBar.Controls.Add(report50,1,0);detailBar.Controls.Add(detailToggle50,2,0);left50.Controls.Add(detailBar,0,3);
  detailHost50=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=3,ColumnCount=1,Margin=Padding.Empty};
  detailHost50.RowStyles.Add(new RowStyle(SizeType.Absolute,24));detailHost50.RowStyles.Add(new RowStyle(SizeType.Percent,100));detailHost50.RowStyles.Add(new RowStyle(SizeType.Absolute,68));info.AutoEllipsis=true;info.Font=new Font("Segoe UI",9);detailHost50.Controls.Add(info,0,0);detailHost50.Controls.Add(grid,0,1);detailHost50.Controls.Add(waveHost50,0,2);left50.Controls.Add(detailHost50,0,4);
  updateWaveLayout=()=>{bool show=waveform!=null;bool newWave=show&&!Object.ReferenceEquals(layoutWave50,waveform);layoutWave50=waveform;wavePanel.Visible=show;detailHost50.RowStyles[2].Height=show?108:68;
   // A new preview or final waveform must be visible even when the queue was folded.
   // A subsequent manual collapse remains respected until a new waveform arrives.
   if(newWave)detailsOpen50=true;LayoutWorkspace50();};
  beoBatchLayout.Controls.Remove(beoBatchLeft);beoBatchLeft=left50;beoBatchLayout.Controls.Add(left50,0,0);
  // Keep native language/voice selection, sample, favorites, all advanced panels.
  var side=beoBatchSide;var oldSide=side.Controls.Cast<Control>().ToArray();
  var device=oldSide.OfType<TableLayoutPanel>().First(c=>c.Controls.OfType<Label>().Any(l=>l.Text=="Thiết bị"));
  var preset=oldSide.OfType<TableLayoutPanel>().First(c=>c.Controls.OfType<Label>().Any(l=>l.Text=="Bộ cấu hình đã lưu"));
  var advice=oldSide.First(c=>c.Name=="batchVoiceAdvice");
  var presetActions=oldSide.OfType<FlowLayoutPanel>().Last();
  var timelineLabel=oldSide.OfType<Label>().First(c=>c.Text=="Timeline của hàng đợi");
  side.Controls.Clear();side.Padding=new Padding(4,0,4,0);studioSidebar.Controls.Remove(studioSettings);studioSidebar.Dock=DockStyle.None;studioSidebar.Margin=Padding.Empty;studioSidebar.Width=350;side.Controls.Add(studioSidebar);
  side.Controls.Add(device);
  var speedBox=new TableLayoutPanel{ColumnCount=2,RowCount=1,Width=350,Height=34,Margin=new Padding(0,3,0,3)};speedBox.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,55));speedBox.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,45));speedBox.Controls.Add(new Label{Text="Tốc độ đọc",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft},0,0);
  var speedMirror=new NumericUpDown{Name="speed50",Minimum=speed.Minimum,Maximum=speed.Maximum,DecimalPlaces=speed.DecimalPlaces,Increment=speed.Increment,Value=speed.Value,Dock=DockStyle.Fill};speedMirror.ValueChanged+=(s,e)=>{if(!busy&&speed.Value!=speedMirror.Value)speed.Value=speedMirror.Value;};speed.ValueChanged+=(s,e)=>{if(speedMirror.Value!=speed.Value)speedMirror.Value=speed.Value;};speedBox.Controls.Add(speedMirror,1,0);side.Controls.Add(speedBox);extraControls.Add(speedMirror);
  var gpuMirror=new CheckBox{Name="cuda50",Text="Giữ Kokoro trên CUDA (thử nghiệm)",AutoSize=true,Checked=gpuPersistent413.Checked,MaximumSize=new Size(335,0)};
  gpuMirror.CheckedChanged+=(s,e)=>{if(!Program.SafeMode&&!busy&&gpuPersistent413.Checked!=gpuMirror.Checked)gpuPersistent413.Checked=gpuMirror.Checked;};gpuPersistent413.CheckedChanged+=(s,e)=>{if(gpuMirror.Checked!=gpuPersistent413.Checked)gpuMirror.Checked=gpuPersistent413.Checked;};gpuMirror.Enabled=!Program.SafeMode;if(!Program.SafeMode)extraControls.Add(gpuMirror);side.Controls.Add(gpuMirror);
  timelineLabel.Text="Timeline · file trong danh sách";side.Controls.Add(timelineLabel);side.Controls.Add(batchMode);side.Controls.Add(skipFinished);side.Controls.Add(freshQueue414);side.Controls.Add(queueFreshHint414);side.Controls.Add(queueWarmHint414);
  advancedToggle50=Btn("Thiết lập nâng cao ▾",(s,e)=>{advancedOpen50=!advancedOpen50;advanced50.Visible=advancedOpen50;advancedToggle50.Text=advancedOpen50?"Thu gọn thiết lập ▴":"Thiết lập nâng cao ▾";});advancedToggle50.Name="advanced50";side.Controls.Add(advancedToggle50);
  advanced50=new FlowLayoutPanel{Width=346,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,FlowDirection=FlowDirection.TopDown,WrapContents=false,Margin=Padding.Empty};
  studioSettings.Dock=DockStyle.None;studioSettings.Width=342;studioSettings.Height=390;advanced50.Controls.Add(studioSettings);advanced50.Controls.Add(advice);advanced50.Controls.Add(preset);advanced50.Controls.Add(presetActions);side.Controls.Add(advanced50);advanced50.Visible=false;
  // Native output action uses the currently active script, no path guessing.
  var resultIndex=actions50.Controls.IndexOf(beoBatchResults);actions50.Controls.Remove(beoBatchResults);beoBatchResults.Dispose();beoBatchResults=Btn("Mở kết quả",(s,e)=>OpenUnifiedResult50());actions50.Controls.Add(beoBatchResults);actions50.Controls.SetChildIndex(beoBatchResults,resultIndex);
  pauseButton.Text="Tạm dừng";actions50.Controls.SetChildIndex(pauseButton,1);actions50.Padding=Padding.Empty;actions50.AutoScroll=false;actions50.WrapContents=false;
  actionHost50=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=2,Margin=Padding.Empty};actionHost50.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,520));actionHost50.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));actionHost50.RowStyles.Add(new RowStyle(SizeType.Absolute,44));actionHost50.RowStyles.Add(new RowStyle(SizeType.Absolute,0));actionHost50.Controls.Add(actions50,0,0);BuildResourceBar50();actionHost50.Controls.Add(metricBar50,1,0);beoBatchLayout.Controls.Add(actionHost50,0,1);beoBatchLayout.SetColumnSpan(actionHost50,2);
  // Retain hidden control ownership, then remove the obsolete tab and its navigation.
  old.Controls.Remove(hidden);hidden.Visible=false;batchPage.Controls.Add(hidden);hidden.SendToBack();tabs.TabPages.Remove(old);old.Dispose();batchPage.Text="Tạo voice";
  jobGrid.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.None;jobGrid.DefaultCellStyle.WrapMode=DataGridViewTriState.False;jobGrid.AllowUserToResizeRows=false;jobGrid.Margin=Padding.Empty;jobGrid.Columns["duration50"].DisplayIndex=2;jobGrid.Columns["eta"].DisplayIndex=4;
  jobGrid.CellClick+=(s,e)=>{if(busy||e.RowIndex<0||e.ColumnIndex<0)return;ActivateQueue50();if(jobGrid.Columns[e.ColumnIndex].Name=="Kết quả / lỗi"){var j=jobs[e.RowIndex];if(j.State==JobState.Done)OpenUnifiedResult50();else ShowReport50(j);}};
  jobGrid.CurrentCellChanged+=(s,e)=>{if(unifiedReady50&&!refreshingJobs&&!switching50&&queueView50&&!busy)SyncQueueSelection50();};
  jobGrid.KeyDown+=(s,e)=>{if(busy||jobGrid.CurrentRow==null)return;if(e.KeyCode==Keys.Enter){ActivateQueue50();e.Handled=true;e.SuppressKeyPress=true;}};
  // Explicit reorder, independent of drop-to-import.
  var reorder=new ContextMenuStrip();reorder.Items.Add("Đưa file lên",null,(s,e)=>MoveQueue50(-1));reorder.Items.Add("Đưa file xuống",null,(s,e)=>MoveQueue50(1));reorder.Items.Add("Chỉ chọn file lỗi",null,(s,e)=>{if(busy)return;ActivateQueue50();foreach(var j in jobs)j.Selected=j.State==JobState.Failed||j.State==JobState.ImportFailed;RefreshBeoRows();SaveSession();});jobGrid.ContextMenuStrip=reorder;
  unifiedReady50=true;LayoutWorkspace50();RefreshDetail50();StartMetrics50();
  // A resize event on the actual panel also handles Windows work-area limits,
  // which can clamp the requested form size on small or scaled displays.
  beoBatchLayout.SizeChanged+=(s,e)=>LayoutWorkspace50();
 }
 void MoveQueue50(int delta){if(busy||jobGrid.CurrentRow==null)return;int i=jobGrid.CurrentRow.Index,n=i+delta;if(n<0||n>=jobs.Count)return;var job=jobs[i];switching50=true;try{jobs.RemoveAt(i);jobs.Insert(n,job);RefreshJobs();jobGrid.CurrentCell=jobGrid.Rows[n].Cells[1];}finally{switching50=false;}ActivateQueue50();SaveSession();}
 void LayoutWorkspace50(){
  if(!unifiedReady50||layoutWorking50)return;layoutWorking50=true;try{float k=beoAppearance.Scale/100f;
  int sideWidth=Math.Min((int)(430*k),Math.Max(345,(int)(beoBatchLayout.ClientSize.Width*.33)));
  beoBatchLayout.ColumnStyles[1].Width=sideWidth;
  int width=Math.Max(260,sideWidth-beoBatchSide.Padding.Horizontal-SystemInformation.VerticalScrollBarWidth-14);
  studioSidebar.Width=width;ResizeStudioSidebar();foreach(Control c in beoBatchSide.Controls){if(c is TableLayoutPanel||c is ComboBox||c is FlowLayoutPanel)c.Width=width;if(c is Label||c is CheckBox)c.MaximumSize=new Size(width,0);}
  if(advanced50!=null){advanced50.Width=width;foreach(Control c in advanced50.Controls)c.Width=Math.Max(240,width-8);}
  bool compact=beoBatchLayout.ClientSize.Width<1150||k>1.2f;
  actionHost50.ColumnStyles[0].Width=compact?Math.Max(400,beoBatchLayout.ClientSize.Width-6):Math.Max(520,(int)(520*k));
  actionHost50.RowStyles[0].Height=(int)(44*k);actionHost50.RowStyles[1].Height=compact?(int)(34*k):0;
  var pos=actionHost50.GetPositionFromControl(metricBar50);if(compact&&pos.Row!=1||!compact&&pos.Row!=0){actionHost50.Controls.Remove(metricBar50);actionHost50.Controls.Add(metricBar50,compact?0:1,compact?1:0);actionHost50.SetColumnSpan(metricBar50,compact?2:1);}
  if(actionHost50.GetColumnSpan(actions50)!=(compact?2:1))actionHost50.SetColumnSpan(actions50,compact?2:1);
  beoBatchLayout.RowStyles[1].Height=compact?(int)(82*k):(int)(50*k);
  foreach(Control c in actions50.Controls){c.Height=(int)(36*k);c.Margin=new Padding(0,2,6,2);}
  runBatch.MinimumSize=new Size((int)(150*k),(int)(36*k));
  int toolbarHeight=(int)(36*k);
  int leftWidth=Math.Max(1,beoBatchLayout.ClientSize.Width-sideWidth-beoBatchLeft.Margin.Horizontal);
  int usedWidth=0,toolRows=1;
  foreach(Control c in batchTools.Controls){
   // Use measured button widths and wrap when the available row is too narrow.
   // There is no scrollbar covering buttons or hiding the remaining actions.
   c.AutoSize=false;c.MinimumSize=System.Drawing.Size.Empty;c.Margin=new Padding(0,2,4,2);
   c.Height=Math.Max(toolbarHeight,c.Font.Height+12);c.Width=Math.Max((int)(60*k),TextRenderer.MeasureText(c==draftButton50?"Bản soạn ✓":c.Text,c.Font).Width+20);
   int buttonWidth=c.Width+c.Margin.Horizontal;if(usedWidth>0&&usedWidth+buttonWidth>leftWidth){toolRows++;usedWidth=0;}usedWidth+=buttonWidth;
   toolbarHeight=Math.Max(toolbarHeight,c.Height);
  }
  int toolHeight=(toolbarHeight+4)*toolRows+2;
  beoBatchLeft.RowStyles[0].Height=toolHeight;beoBatchLeft.RowStyles[1].Height=(int)(25*k);beoBatchLeft.RowStyles[3].Height=(int)(38*k);
  // Draft mode gives most space to the script; queue mode gives it to the files.
  // Reserve actual detail space (including the waveform) rather than just its title.
  int row=(int)((compact||beoBatchLayout.ClientSize.Height<650*k?32:36)*k),head=(int)(34*k);
  int detailReserve=detailsOpen50?(waveform!=null?250:200):0;
  int available=Math.Max(row+head,beoBatchLayout.ClientSize.Height-(int)beoBatchLayout.RowStyles[1].Height-toolHeight-(int)(63*k)-detailReserve);
  int count=Math.Min(8,Math.Max(1,(available-head-2)/row));
  if(!queueView50)count=Math.Min(count,Math.Min(2,Math.Max(1,jobs.Count)));
  int rowsHeight=head+row*count+2;
  beoBatchLeft.RowStyles[2].Height=rowsHeight;detailHost50.Visible=detailsOpen50;
  jobGrid.RowTemplate.MinimumHeight=row;jobGrid.RowTemplate.Height=row;jobGrid.ColumnHeadersHeight=head;jobGrid.DefaultCellStyle.Padding=new Padding(3);
  foreach(DataGridViewRow r in jobGrid.Rows){if(r.MinimumHeight!=row)r.MinimumHeight=row;if(r.Height!=row)r.Height=row;}
  ResizeQueue50();RefreshDetail50();
  }finally{layoutWorking50=false;}
 }
 void ResizeQueue50(){if(!unifiedReady50)return;float k=beoAppearance.Scale/100f;int w=jobGrid.ClientSize.Width;jobGrid.Columns["selected"].Width=(int)(44*k);jobGrid.Columns["duration50"].Width=(int)(83*k);jobGrid.Columns["completion"].Width=(int)(105*k);jobGrid.Columns["eta"].Width=(int)(105*k);jobGrid.Columns[4].Width=(int)(94*k);jobGrid.Columns[5].Width=(int)(105*k);jobGrid.Columns[1].AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill;jobGrid.Columns[5].AutoSizeMode=DataGridViewAutoSizeColumnMode.None;jobGrid.Columns[5].Visible=w>600*k;jobGrid.Columns["eta"].Visible=w>720*k;jobGrid.Columns["duration50"].Visible=w>480*k;}
 }}
