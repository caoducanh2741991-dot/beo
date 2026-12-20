using System;using System.IO;using System.Linq;using System.Drawing;using System.Windows.Forms;using System.Threading.Tasks;using System.Collections.Generic;
namespace V15Voice {public partial class MainForm {
 ComboBox workflowStudio,workflowBatch;Label workflowStudioHint,workflowBatchHint;bool workflowSync;
 void RefreshWorkflowStop(){if(globalCancel==null)return;bool primary=tabs.SelectedIndex==0||tabs.SelectedTab==batchPage;globalCancel.Visible=!primary;var foot=globalCancel.Parent as TableLayoutPanel;if(foot!=null)foot.ColumnStyles[1].Width=primary?0:125;}
 int WorkflowChoice{get{return 1;}}
 Control WorkflowSelector(bool queued){
  if(queued)return BeoWorkflowSelector();
  workflowStudio=new ComboBox{Name="workflowStudio",Visible=false};workflowStudio.Items.Add("Theo file");workflowStudio.SelectedIndex=0;
  workflowStudioHint=new Label{Name="liteSourceMode",Dock=DockStyle.Fill,ForeColor=muted,Text="Giữ nguyên lời · Mỗi file một báo cáo",Font=new Font("Segoe UI",11,FontStyle.Bold),Padding=new Padding(0,5,0,0)};
  return workflowStudioHint;
 }
 void BuildWorkflowStudio(){
  var left=(TableLayoutPanel)grid.Parent;left.Controls.Remove(info);left.RowStyles[1].Height=54;
  var host=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Margin=Padding.Empty};host.RowStyles.Add(new RowStyle(SizeType.Percent,100));host.RowStyles.Add(new RowStyle(SizeType.Absolute,24));
  host.Controls.Add(WorkflowSelector(false),0,0);info.Font=new Font("Segoe UI",9);host.Controls.Add(info,0,1);left.Controls.Add(host,0,1);
  foreach(string col in new[]{"text","start","end"})grid.Columns[col].ReadOnly=true;
  grid.Columns["text"].HeaderText="Lời kịch bản";grid.SizeChanged+=(s,e)=>ResizeWorkflowGrid();mode.SelectedIndexChanged+=(s,e)=>ResizeWorkflowGrid();voiceMode.SelectedIndexChanged+=(s,e)=>ResizeWorkflowGrid();ResizeWorkflowGrid();
 }
 void ResizeWorkflowGrid(){bool small=grid.ClientSize.Width<740;grid.Columns["words"].Visible=!small&&!AnchoredMode;grid.Columns["id"].Visible=grid.ClientSize.Width>=600;grid.Columns["start"].Width=grid.Columns["end"].Width=small?90:100;grid.Columns["qa"].Width=small?110:150;grid.Columns["text"].MinimumWidth=small?120:160;grid.Columns["anchor"].Width=small?65:90;if(grid.Columns.Contains("speaker"))grid.Columns["speaker"].Width=small?52:70;}
 void ApplyWorkflowChoice(int selected){
  if(workflowSync)return;workflowSync=true;try{selected=1;int index=0;if(workflowStudio!=null)workflowStudio.SelectedIndex=index;if(workflowBatch!=null)workflowBatch.SelectedIndex=index;if(aiMode.Items.Count>=3)aiMode.SelectedIndex=index==1?2:0;aiFixShort.Checked=true;pauseBatchReview.Checked=false;RefreshWorkflowHints();RefreshBeoModes();}finally{workflowSync=false;}
  if(stateLoaded&&!restoring){if(selected==1&&!busy&&!String.IsNullOrEmpty(sourcePath))try{cues=WorkflowRunner.SourceWords(sourcePath,cues);Populate();}catch(Exception ex){status.Text=ex.Message;}UpdateShared();SaveSession();}
 }
 void RefreshWorkflowHints(){
  string text=WorkflowChoice==1?"Giữ nguyên lời · Mỗi file một báo cáo":"Tự đo, sửa và chạy tiếp. Mỗi file: 2 báo cáo — trước/sau và câu đã sửa Anh–Việt.";
  if(workflowStudioHint!=null)workflowStudioHint.Text=text;if(workflowBatchHint!=null)workflowBatchHint.Text=text;
 }
 void BuildWorkflowTools(FlowLayoutPanel parent){
  aiMode.Items.AddRange(new object[]{"Tắt","Duyệt cũ","Tự động"});aiMode.SelectedIndex=0;aiFixShort.Checked=false;
  AddLabel(parent,"BÉO VOICE STUDIO LITE",true);
  AddLabel(parent,"Đọc nguyên lời TXT/SRT. Lỗi thời lượng được ghi trong báo cáo. Không tải model sửa lời hoặc tự dịch.",false);
  if(!beoBatchReady){if(batchMode.Parent!=null)batchMode.Parent.Controls.Remove(batchMode);AddLabel(parent,"TIMELINE HÀNG ĐỢI",true);parent.Controls.Add(batchMode);extraControls.Add(batchMode);}
 }
 void SetWorkflowJob(BatchJob job,WorkflowResult result,RenderOptions options){
  if(result.SourceHash.Length>0)job.SourceHash=result.SourceHash;job.Cues=VoiceRenderReport.Snapshot(result.Cues);job.OutputPath=result.Bundle.Wave;job.ReportPath=result.Bundle.Primary;job.ShortReportPath=result.Bundle.Changes;job.WorkflowMode=options.WorkflowMode;
  job.AudioOrigins=options.RunReport==null?"":options.RunReport.AudioOriginSummary();job.RepairSession=options.AiRepair;job.AiReport=options.AiRepair==null?"":options.AiRepair.Report;job.AiSnapshot=options.AiRepair==null?"":AiRepairSession.SnapshotHash(result.Cues);job.RepairMode=options.Anchored?2:options.Locked?0:-1;
  job.FailureCode=result.Status=="FINAL_VERIFIED"?"":result.Status;job.StackTrace=result.Error==null?"":result.Error.ToString();job.Error=result.Rendered?"":result.Error==null?result.Status:result.Error.Message;job.Warning=result.Status=="TRANSLATION_INCOMPLETE"?"Bản Việt của câu đã sửa chưa đủ; xem báo cáo ngắn.":"";
  job.State=result.Status=="FINAL_VERIFIED"?JobState.Done:result.Status=="TRANSLATION_INCOMPLETE"?JobState.TranslationIncomplete:result.Status=="NEEDS_REVIEW"?JobState.NeedsReview:result.Status=="CANCELLED"?JobState.Cancelled:JobState.Failed;
  if(result.Rendered){job.AudioDuration=FinalAudio.PcmFrames(result.Bundle.Wave)/24000.0;job.DurationFinal=true;}else{job.AudioDuration=0;job.DurationFinal=false;}
 }
 WorkflowResult WorkflowPreflightFailure(string requested,List<Cue> input,Exception error,BatchJob job=null){
  var o=ReportSettings();o.WorkflowMode=WorkflowChoice;o.ReportContext=ReportContext(job==null?sourcePath:job.InputPath,input,job);var engine=active??new KokoroEngine{Root=root};bool owned=active==null;
  try{var r=WorkflowRunner.Run(input,engine,o,requested,WorkflowChoice,null,(n,m)=>{},error);if(job!=null)SetWorkflowJob(job,r,o);lastVoiceReport=r.Bundle.Primary;return r;}finally{if(owned)engine.Dispose();}
 }
 async Task RunWorkflowStudio(){
  RenderOptions o=null;string requested=String.IsNullOrEmpty(sourcePath)?"":OutputFiles.Beside(sourcePath);
  try{
   ReadGrid();if(requested.Length==0)using(var d=new SaveFileDialog{Filter="WAV|*.wav",FileName="kich_ban.wav",Title="Nơi lưu kết quả",OverwritePrompt=false}){if(d.ShowDialog()!=DialogResult.OK)return;requested=d.FileName;}
   o=Options();o.WorkflowMode=WorkflowChoice;o.ReportContext=ReportContext(sourcePath,cues,editingJob);var settings=CaptureSettings();var prepare=WorkflowChoice==2?AutoAiPreparation(settings):null;o.Translator=WorkflowChoice==2?new LocalAi(root,settings.Device):null;
   bool fresh=freshSrt413.Checked;
   if(fresh){
    if(!o.Locked||o.Anchored||o.Prose||TwoSpeakers||WorkflowChoice!=1){status.Text="Đo không cache chỉ dành cho SRT khóa timeline, một giọng.";return;}
    if(!Key().StartsWith("K:",StringComparison.Ordinal)){status.Text="Đo SRT không cache 5.1 chỉ dành cho Kokoro.";return;}
    o.ReuseLockedAudio=false;
   }
   active=fresh?NewFreshEngine414():RunEngine(cues);var owner=active;
   SetBusy(true);if(player!=null)player.Stop();progress.Value=0;
   fastUi.Clear();beoStudioProgress.Begin();var result=await Task.Run(()=>WorkflowRunner.Run(cues,owner,o,requested,o.WorkflowMode,prepare,(n,m)=>{beoStudioProgress.Update(n,m);PublishRenderUi(n,m);}));
   FlushRenderUi();beoStudioProgress.Finish(result.Status=="FINAL_VERIFIED");cues=result.Cues;lastVoiceReport=result.Bundle.Primary;lastOutput=result.Bundle.Wave;pendingAi=o.AiRepair;pendingAiSnapshot=AiRepairSession.SnapshotHash(cues);
   if(editingJob!=null)SetWorkflowJob(editingJob,result,o);openOutput.Enabled=File.Exists(result.Bundle.Primary);
   if(result.Rendered)waveform=new FileInfo(lastOutput).Length<=32*1024*1024?Wave.Read(lastOutput):null;
   else waveform=null;RefreshWavePanel();status.Text=(result.Rendered&&waveform!=null?String.Format("Đã tạo {0:0.0}s trong {1:0.0}s  ·  {2:0.00}×  ·  ",waveform.Duration,runTime.Elapsed.TotalSeconds,waveform.Duration/Math.Max(.001,runTime.Elapsed.TotalSeconds)):(result.Status=="FINAL_VERIFIED"?"Hoàn tất":"Cần xem báo cáo")+" · ")+result.Bundle.Reports.Length+" báo cáo";
  }catch(Exception error){try{if(requested.Length>0){var r=WorkflowPreflightFailure(requested,cues,error,editingJob);status.Text="Lỗi · Xem báo cáo";}else{lastUiError50=error.ToString();status.Text="Lỗi · Xem báo cáo";}}catch(Exception writeError){lastUiError50=error.ToString()+"\r\n"+writeError.ToString();status.Text="Lỗi · Xem báo cáo";}}
  finally{fastUi.Clear();if(active!=null)active.Dispose();active=null;SetBusy(false);CaptureTargetResult(o);Populate();RefreshJobs();SaveSession();}
 }
 async Task RunWorkflowBatch(){
  try{
   var selectedJobs=jobs.Where(j=>j.Selected).ToList();if(selectedJobs.Count==0){status.Text="Thêm/chọn file SRT/TXT trước khi chạy.";return;}beoActiveJobs=selectedJobs;
   foreach(var old in selectedJobs.Where(j=>j.State==JobState.Done&&j.WorkflowMode!=WorkflowChoice)){old.State=JobState.Queued;old.Progress.Restore(0,0,false);}
   bool fresh=freshSrt413.Checked;int chosenTimeline=batchMode.SelectedIndex,selectedTimeline=mode.SelectedIndex;
   bool lockQueue=chosenTimeline==1||chosenTimeline==0&&selectedTimeline!=2;
   if(fresh&&(!lockQueue||TwoSpeakers||!Key().StartsWith("K:",StringComparison.Ordinal)||selectedJobs.Any(j=>!j.Timed||j.State==JobState.ImportFailed))){status.Text="Tạo mới không cache: chọn toàn SRT hợp lệ, một giọng Kokoro và Khóa timeline tất cả.";return;}
   var o=OptionsForRun(false);o.WorkflowMode=WorkflowChoice;o.KeepModelWarmInBatch=true;var settings=CaptureSettings();string batchKey=BatchRunKey(settings);batchUtilityCancelled=false;fastUi.Clear();SetBusy(true);await Task.Run(()=>{foreach(var j in selectedJobs){if(batchUtilityCancelled)throw new OperationCanceledException();BatchValidity.Refresh(j,BatchValidity.Key(batchKey,j));}});var prepare=WorkflowChoice==2?AutoAiPreparation(settings):null;o.Translator=WorkflowChoice==2?new LocalAi(root,settings.Device):null;
   if(fresh&&selectedJobs.Any(j=>!j.Timed||j.State==JobState.ImportFailed)){status.Text="Nguồn thay đổi hoặc không phải SRT hợp lệ; chưa bắt đầu phép đo không cache.";return;}
   active=fresh?NewFreshEngine414():RunEngine(selectedJobs.Where(j=>j.State!=JobState.ImportFailed).SelectMany(j=>j.Cues).ToList());var owner=active;
   if(fresh){if(owner.Kind!=EngineKind.Kokoro){status.Text="Tạo mới không cache chỉ hỗ trợ Kokoro.";return;}owner.BypassAudioCache=true;o.ReuseLockedAudio=false;}
   bool skip=skipFinished.Checked&&!fresh;
   var contexts=jobs.ToDictionary(j=>j,j=>ReportContext(j.InputPath,j.Cues,j));SetBusy(true);if(player!=null)player.Stop();
   // Invalid inputs also receive exactly the selected report set.
   foreach(var bad in selectedJobs.Where(j=>j.State==JobState.ImportFailed).ToList()){WorkflowPreflightFailure(OutputFiles.Beside(bad.InputPath),bad.Cues,new IOException("INPUT_ERROR: "+bad.Error),bad);bad.State=JobState.ImportFailed;}
   pauseButton.Enabled=true;pauseQueue=false;
   lastOutput=await Task.Run(()=>BatchRunner.Run(selectedJobs,skip,()=>{
    while(pauseQueue&&!owner.Cancelled)System.Threading.Thread.Sleep(100);
    return owner.Cancelled;
   },(job,path,notify)=>{
    if(job.FailureCode=="INPUT_ERROR"&&job.Cues.Count==0){job.State=JobState.Failed;return "";}
    AnchoredVoice.ConfigureBatch(o,job.Timed,chosenTimeline,selectedTimeline);o.TargetSeconds=job.Timed?0:job.TargetSeconds;o.TargetRaw=o.TargetSeconds>0?Scripts.Stamp(o.TargetSeconds):"";o.ReportContext=contexts[job];o.ReadingChanged=r=>{job.AudioDuration=r.AudioSeconds;job.DurationFinal=r.Final;};
    WorkflowResult result;using(KokoroSession.KeepGpuDuringFile(owner))result=WorkflowRunner.Run(job.Cues,owner,o,path,o.WorkflowMode,prepare,notify);SetWorkflowJob(job,result,o);if(job.State==JobState.Done)job.RunSettingsKey=BatchValidity.Key(batchKey,job);if(result.Status=="CANCELLED"){job.CheckpointCues=VoiceRenderReport.Snapshot(result.Cues);throw new OperationCanceledException();}return result.Bundle.Wave;
   },(n,m)=>{PublishRenderUi(n,m);},false));
   FlushRenderUi();openOutput.Enabled=!String.IsNullOrEmpty(lastOutput)||jobs.Any(j=>File.Exists(j.ReportPath));status.Text=(owner.Cancelled?"Đã dừng":"Đã kết thúc tự động")+" · "+jobs.Count(j=>j.State==JobState.Done)+" đạt · "+jobs.Count(j=>j.State==JobState.NeedsReview||j.State==JobState.TranslationIncomplete)+" cần kiểm tra · "+jobs.Count(j=>j.State==JobState.Failed||j.State==JobState.ImportFailed)+" lỗi.";
  }catch(Exception error){foreach(var job in jobs.Where(j=>j.Selected&&!(skipFinished.Checked&&j.State==JobState.Done)))try{WorkflowPreflightFailure(OutputFiles.Beside(job.InputPath),job.Cues,error,job);}catch{}lastUiError50=error.ToString();status.Text="Lỗi hàng đợi · Xem báo cáo";}
  finally{pauseQueue=false;pauseButton.Enabled=false;pauseButton.Text="Tạm dừng";fastUi.Clear();if(active!=null)active.Dispose();active=null;SetBusy(false);if(editingJob!=null)cues=editingJob.Cues;Populate();RefreshJobs();SaveSession();}
 }
}}
