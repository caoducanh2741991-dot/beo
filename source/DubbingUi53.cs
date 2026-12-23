using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Xml.Linq;
using System.Collections.Generic;
using System.Globalization;
namespace V15Voice {public partial class MainForm {
 TabPage dubPage53;FlowLayoutPanel dubActions53,dubOptions53;
 DataGridView dubJobs53=new DataGridView();TextBox dubText53=new TextBox(),dubOriginal53=new TextBox();
 Label dubStatus53=new Label();ComboBox dubVoice53=new ComboBox(),dubLang53=new ComboBox(),dubMode53=new ComboBox(),dubBg53=new ComboBox();
 NumericUpDown dubVolume53=new NumericUpDown(),dubTrack53=new NumericUpDown();CheckBox dubFresh53=new CheckBox(),dubFit531=new CheckBox(),dubEditor532=new CheckBox();
 readonly List<DubJob53> dubQueue53=new List<DubJob53>();DubJob53 dubEditing53;
 volatile bool dubCancel53;bool dubLoading53;string dubHome53{get{return Path.Combine(stateDir,"dubbing");}}
 string DubScript53(string name){return Path.Combine(root,"source","dub",name);}
 void BuildDubbing53(){
  dubPage53=new TabPage("Lồng tiếng video"){Padding=new Padding(12),Name="dubbing53"};tabs.TabPages.Add(dubPage53);
  var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=5};
  layout.RowStyles.Add(new RowStyle(SizeType.Absolute,42));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,92));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,45));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,36));dubPage53.Controls.Add(layout);
  var title=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,WrapContents=false};
  title.Controls.Add(Btn("Thêm video",(s,e)=>{using(var d=new OpenFileDialog{Filter="Video|*.mp4;*.mkv;*.mov",Multiselect=true})if(d.ShowDialog()==DialogResult.OK)AddDubFiles53(d.FileNames);}));
  title.Controls.Add(Btn("Cài bộ lồng tiếng",async(s,e)=>await SetupDubbing53()));
  title.Controls.Add(Btn("Nhập SRT Anh",(s,e)=>ImportDubSrt53()));
  title.Controls.Add(Btn("Bỏ file",(s,e)=>RemoveDub53()));
  layout.Controls.Add(title,0,0);extraControls.Add(title);
  dubOptions53=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,WrapContents=true};
  voidDummy53(dubOptions53,"Nguồn",dubLang53,145,new[]{"Auto","Việt","Trung","Nhật","Anh","Pháp","Hàn","Tây Ban Nha","Đức"});
  dubLang53.SelectedIndex=2;
  voidDummy53(dubOptions53,"Chế độ",dubMode53,140,new[]{"Dịch → Anh Mỹ","Chỉ thay giọng"});
  voidDummy53(dubOptions53,"Âm nền",dubBg53,160,new[]{"Tách thoại (AI)","Tắt âm gốc","Track nền kế tiếp"});
  dubVoice53.Width=220;dubVoice53.DropDownStyle=ComboBoxStyle.DropDownList;
  foreach(var v in catalog.All.Where(x=>x.Kind==EngineKind.Kokoro&&(x.Speaker<20||x.Speaker>=28)))dubVoice53.Items.Add(v);
  var logan=dubVoice53.Items.Cast<VoiceProfile>().FirstOrDefault(v=>v.Name.Contains("Logan"))??dubVoice53.Items.Cast<VoiceProfile>().FirstOrDefault(v=>v.Speaker==15);
  if(logan!=null)dubVoice53.SelectedItem=logan;else if(dubVoice53.Items.Count>0)dubVoice53.SelectedIndex=0;
  dubOptions53.Controls.Add(new Label{Text="Giọng",AutoSize=true,Margin=new Padding(7,8,3,0)});dubOptions53.Controls.Add(dubVoice53);
  dubVolume53.Minimum=0;dubVolume53.Maximum=100;dubVolume53.Value=80;dubVolume53.Width=58;
  dubTrack53.Minimum=1;dubTrack53.Maximum=16;dubTrack53.Value=1;dubTrack53.Width=48;
  dubOptions53.Controls.Add(new Label{Text="Nền %",AutoSize=true,Margin=new Padding(7,8,3,0)});dubOptions53.Controls.Add(dubVolume53);
  dubOptions53.Controls.Add(new Label{Text="Track thoại",AutoSize=true,Margin=new Padding(7,8,3,0)});dubOptions53.Controls.Add(dubTrack53);
  dubEditor532.Text="Dịch Trung → US · Qwen 4B";dubEditor532.AutoSize=true;dubEditor532.Checked=true;dubOptions53.Controls.Add(dubEditor532);
  dubFit531.Text="Tự căn lời · cân thời gian cả đoạn";dubFit531.AutoSize=true;dubFit531.Checked=true;dubOptions53.Controls.Add(dubFit531);
  dubFresh53.Text="Tạo mới · không cache WAV";dubFresh53.AutoSize=true;dubOptions53.Controls.Add(dubFresh53);layout.Controls.Add(dubOptions53,0,1);
  var split=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=1,ColumnCount=2};split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,45));split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,55));
  dubJobs53.Dock=DockStyle.Fill;dubJobs53.ReadOnly=true;dubJobs53.AllowUserToAddRows=false;dubJobs53.AllowUserToDeleteRows=false;dubJobs53.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;dubJobs53.MultiSelect=false;dubJobs53.SelectionMode=DataGridViewSelectionMode.FullRowSelect;dubJobs53.RowHeadersVisible=false;dubJobs53.Columns.Add("file","Video");dubJobs53.Columns.Add("state","Trạng thái");dubJobs53.Columns[0].FillWeight=70;dubJobs53.Columns[1].FillWeight=30;
  dubJobs53.SelectionChanged+=(s,e)=>{if(!dubLoading53&&!busy)SelectDub53();};split.Controls.Add(dubJobs53,0,0);
  var editor=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4};
  editor.RowStyles.Add(new RowStyle(SizeType.Absolute,24));
  editor.RowStyles.Add(new RowStyle(SizeType.Percent,40));
  editor.RowStyles.Add(new RowStyle(SizeType.Absolute,24));
  editor.RowStyles.Add(new RowStyle(SizeType.Percent,60));
  editor.Controls.Add(new Label{Text="Lời gốc · đối chiếu theo mốc thời gian",Dock=DockStyle.Fill},0,0);
  dubOriginal53.Multiline=true;dubOriginal53.ReadOnly=true;dubOriginal53.ScrollBars=ScrollBars.Vertical;
  dubOriginal53.Dock=DockStyle.Fill;editor.Controls.Add(dubOriginal53,0,1);
  editor.Controls.Add(new Label{Text="SRT Anh Mỹ · có thể sửa trước khi xuất",Dock=DockStyle.Fill},0,2);
  dubText53.Multiline=true;dubText53.ScrollBars=ScrollBars.Both;dubText53.WordWrap=true;dubText53.Dock=DockStyle.Fill;editor.Controls.Add(dubText53,0,3);split.Controls.Add(editor,1,0);layout.Controls.Add(split,0,2);
  dubActions53=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,AutoScroll=true};
  dubActions53.Controls.Add(Btn("Dịch và duyệt",async(s,e)=>await RunDub53(false,false)));
  dubActions53.Controls.Add(Btn("LỒNG TIẾNG",async(s,e)=>await RunDub53(true,false),true));
  dubActions53.Controls.Add(Btn("Chạy hàng đợi",async(s,e)=>await RunDub53(true,true)));
  dubActions53.Controls.Add(Btn("Xóa cache / dịch lại",(s,e)=>{if(dubEditing53!=null){dubEditing53.PrepareKey="";dubEditing53.Reference="";dubEditing53.State="Chờ";try{File.Delete(Path.Combine(dubEditing53.Folder,"prepared.json"));File.Delete(Path.Combine(dubEditing53.Folder,"draft.srt"));var c=Path.Combine(dubEditing53.Folder,"cue-cache");if(Directory.Exists(c))Directory.Delete(c,true);}catch(Exception x){DubError53(x);return;}dubText53.Clear();RefreshDub53();SaveDub53();}}));
  dubActions53.Controls.Add(Btn("Mở kết quả",(s,e)=>{if(dubEditing53!=null)OpenResult(dubEditing53.Output);}));
  dubActions53.Controls.Add(Btn("Báo cáo",(s,e)=>{if(dubEditing53!=null){string f=Path.Combine(dubEditing53.Folder,"dub-error.txt");if(!File.Exists(f))f=Path.Combine(dubEditing53.Folder,"voice-timing.txt");if(!File.Exists(f))f=Path.Combine(dubHome53,"errors.log");OpenResult(f);}}));
  layout.Controls.Add(dubActions53,0,3);dubStatus53.Dock=DockStyle.Fill;dubStatus53.AutoEllipsis=true;dubStatus53.Text="Cài bộ lồng tiếng một lần. Sau đó offline; một giọng đọc, không lip sync.";layout.Controls.Add(dubStatus53,0,4);
  dubPage53.AllowDrop=true;dubPage53.DragEnter+=(s,e)=>{if(!busy&&e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};dubPage53.DragDrop+=(s,e)=>{if(!busy)AddDubFiles53((string[])e.Data.GetData(DataFormats.FileDrop));};
  RestoreDub53();FormClosing+=(s,e)=>{if(busy){dubCancel53=true;}else{SaveDubDraft53();SaveDub53();}};
  tabs.SelectedIndexChanged+=(s,e)=>{if(tabs.SelectedTab==dubPage53&&!busy){var choice=dubVoice53.SelectedItem as VoiceProfile;foreach(var v in catalog.All.Where(x=>x.Kind==EngineKind.Kokoro&&(x.Speaker<20||x.Speaker>=28)))if(!dubVoice53.Items.Cast<VoiceProfile>().Any(x=>x.Key==v.Key))dubVoice53.Items.Add(v);}};
 }
 void voidDummy53(FlowLayoutPanel flow,string label,ComboBox combo,int width,string[] names){flow.Controls.Add(new Label{Text=label,AutoSize=true,Margin=new Padding(7,8,3,0)});combo.Width=width;combo.DropDownStyle=ComboBoxStyle.DropDownList;combo.Items.AddRange(names);combo.SelectedIndex=0;flow.Controls.Add(combo);}
 void SetDubbingBusy53(bool value){if(dubActions53==null)return;dubOptions53.Enabled=dubActions53.Enabled=dubJobs53.Enabled=!value;dubText53.ReadOnly=value;}
 void AddDubFiles53(string[] inputs){if(busy)return;SaveDubDraft53();foreach(var f in inputs){try{if(dubQueue53.Count>=200)break;string input=Path.GetFullPath(f);if(!File.Exists(input)||!new[]{".mp4",".mov",".mkv"}.Contains(Path.GetExtension(input).ToLowerInvariant())||dubQueue53.Any(j=>String.Equals(j.Input,input,StringComparison.OrdinalIgnoreCase)))continue;var folder=Path.Combine(Path.GetDirectoryName(input),Path.GetFileNameWithoutExtension(input)+"_BEO_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+"_"+Guid.NewGuid().ToString("N").Substring(0,6));Directory.CreateDirectory(folder);dubQueue53.Add(new DubJob53{Input=input,Folder=folder});}catch(Exception e){DubError53(e);}}RefreshDub53();SaveDub53();}
 void ImportDubSrt53(){if(busy||dubEditing53==null)return;using(var d=new OpenFileDialog{Filter="SRT tiếng Anh|*.srt"})if(d.ShowDialog()==DialogResult.OK)try{string txt=File.ReadAllText(d.FileName);Scripts.ParseSrt(txt);string refFile=Path.Combine(dubEditing53.Folder,"provided.srt");File.WriteAllText(refFile,txt,new UTF8Encoding(false));dubEditing53.Reference=refFile;dubEditing53.PrepareKey="";dubEditing53.State="Chờ";File.Delete(Path.Combine(dubEditing53.Folder,"draft.srt"));dubOriginal53.Clear();dubText53.Text=txt;SaveDub53();RefreshDub53();}catch(Exception ex){DubError53(ex);}}
 void RemoveDub53(){if(busy||dubEditing53==null)return;dubQueue53.Remove(dubEditing53);dubEditing53=null;dubText53.Clear();RefreshDub53();SaveDub53();}
 void SaveDubDraft53(){if(dubEditing53==null||!Directory.Exists(dubEditing53.Folder))return;try{if(File.Exists(Path.Combine(dubEditing53.Folder,"prepared.json")))File.WriteAllText(Path.Combine(dubEditing53.Folder,"draft.srt"),dubText53.Text,new UTF8Encoding(false));}catch(Exception e){DubError53(e);}}
 static string DubLines53(string file){return File.ReadAllText(file).Replace("\r\n","\n").Replace("\n",Environment.NewLine);}
 void SelectDub53(bool save=true){if(save)SaveDubDraft53();int row=dubJobs53.CurrentRow==null?-1:dubJobs53.CurrentRow.Index;dubEditing53=row>=0&&row<dubQueue53.Count?dubQueue53[row]:null;dubText53.Clear();dubOriginal53.Clear();if(dubEditing53!=null)try{var f=new[]{"draft.srt","translated.srt","provided.srt"}.Select(n=>Path.Combine(dubEditing53.Folder,n)).FirstOrDefault(File.Exists);if(f!=null)dubText53.Text=DubLines53(f);
  string original=Path.Combine(dubEditing53.Folder,"source.srt");
  if(String.IsNullOrEmpty(dubEditing53.Reference)&&File.Exists(Path.Combine(dubEditing53.Folder,"prepared.json"))&&File.Exists(original))
   dubOriginal53.Text=DubLines53(original);
  dubStatus53.Text=dubEditing53.State+(dubEditing53.Error.Length>0?" · Xem báo cáo":"");}catch(Exception e){DubError53(e);}}
 void RefreshDub53(){dubLoading53=true;try{var selected=dubEditing53;dubJobs53.Rows.Clear();foreach(var j in dubQueue53)dubJobs53.Rows.Add(Path.GetFileName(j.Input),j.State);int n=dubQueue53.IndexOf(selected);if(dubQueue53.Count>0){if(n<0)n=0;dubJobs53.CurrentCell=dubJobs53.Rows[n].Cells[0];}}finally{dubLoading53=false;}if(!busy)SelectDub53(false);}
 void SaveDub53(){try{Directory.CreateDirectory(dubHome53);var x=new XElement("dubbing");foreach(var j in dubQueue53)x.Add(new XElement("job",new XAttribute("input",j.Input),new XAttribute("folder",j.Folder),new XAttribute("state",j.State),new XAttribute("output",j.Output),new XAttribute("error",j.Error),new XAttribute("ref",j.Reference),new XAttribute("key",j.PrepareKey)));StateFiles.Write(Path.Combine(dubHome53,"queue.xml"),x);}catch(Exception e){DubError53(e);}}
 void RestoreDub53(){try{var x=StateFiles.Read(Path.Combine(dubHome53,"queue.xml"));if(x!=null)foreach(var row in x.Elements("job").Take(200)){var j=new DubJob53{Input=StateFiles.S(row,"input"),Folder=StateFiles.S(row,"folder"),State=StateFiles.S(row,"state"),Output=StateFiles.S(row,"output"),Error=StateFiles.S(row,"error"),Reference=StateFiles.S(row,"ref"),PrepareKey=StateFiles.S(row,"key")};if(j.State=="Đang chạy")j.State="Chờ";if(Directory.Exists(j.Folder))dubQueue53.Add(j);}RefreshDub53();}catch(Exception e){DubError53(e);}}
 void DubNotify53(int percent,string message){if(IsDisposed||!IsHandleCreated)return;BeginInvoke((Action)(()=>{if(IsDisposed||!busy)return;progress.Value=Math.Max(0,Math.Min(100,percent));dubStatus53.Text=status.Text=message;}));}
 void DubError53(Exception e){if(dubStatus53!=null)dubStatus53.Text="Lỗi · "+e.Message.Split('\n')[0];status.Text="Lồng tiếng lỗi · Xem báo cáo";try{Directory.CreateDirectory(dubHome53);File.AppendAllText(Path.Combine(dubHome53,"errors.log"),DateTime.Now.ToString("s")+" "+e+"\r\n");}catch{}}
 async Task SetupDubbing53(){if(busy)return;dubCancel53=false;string home=dubHome53;
  try{SetBusy(true);StopBackgroundWarm();string install=SelectedDevice()=="cpu"?"cpu":"gpu";await Task.Run(()=>{KokoroSession.Reset();VoicevoxHost.Stop();Dubbing53.Bootstrap(home,()=>dubCancel53,DubNotify53);});
   if(dubCancel53)throw new OperationCanceledException();await DubWorker53("setup_dub.py","--home "+KokoroEngine.Q(home)+" --device "+install);dubStatus53.Text=status.Text="Đã cài bộ lồng tiếng.";
  }catch(OperationCanceledException){dubStatus53.Text=status.Text="Đã dừng cài.";}catch(Exception e){DubError53(e);MessageBox.Show(this,e.Message,"Cài bộ lồng tiếng",MessageBoxButtons.OK,MessageBoxIcon.Error);}finally{SetBusy(false);}
 }
 async Task DubWorker53(string script,string args){if(dubCancel53)throw new OperationCanceledException();using(var worker=new SubtitleProcess()){subtitleProcess=worker;try{await Task.Run(()=>worker.Run(Dubbing53.Python(dubHome53),DubScript53(script),args,DubNotify53));}finally{subtitleProcess=null;}}}
 async Task RunDub53(bool export,bool all){if(busy)return;SaveDubDraft53();if(dubEditing53==null){dubStatus53.Text="Thêm video trước.";return;}if(!Dubbing53.Ready(dubHome53)){dubStatus53.Text="Cài bộ lồng tiếng trước.";return;}
  var vp=dubVoice53.SelectedItem as VoiceProfile;if(vp==null){dubStatus53.Text="Chọn giọng Kokoro trước.";return;}
  var chosen=all?dubQueue53.Where(j=>j.State!="Xong").ToList():new List<DubJob53>{dubEditing53};if(chosen.Count==0){dubStatus53.Text="Hàng đợi đã xong.";return;}
  string lang=new[]{"auto","vi","zh","ja","en","fr","ko","es","de"}[dubLang53.SelectedIndex],bg=new[]{"separate","mute","track"}[dubBg53.SelectedIndex],m=dubMode53.SelectedIndex==0?"translate":"replace",dev=SelectedDevice();int track=(int)dubTrack53.Value-1;double volume=(double)dubVolume53.Value/100;bool fresh=dubFresh53.Checked,fit=dubFit531.Checked;
  bool editor=dubEditor532.Checked&&lang=="zh"&&m=="translate"&&chosen.Any(job=>String.IsNullOrEmpty(job.Reference));
  if(editor&&!File.Exists(Path.Combine(dubHome53,"mt532","installed.txt"))){
   if(MessageBox.Show(this,"Tải bộ dịch Qwen 4B và llama.cpp một lần (2,53 GB, cần trống 3 GB)? Dữ liệu video được xử lý trên máy. Bấm Không rồi bỏ chọn Qwen để dùng Whisper.","Dịch Trung → Anh Mỹ",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
   dubCancel53=false;
   try{SetBusy(true);StopBackgroundWarm();await DubWorker53("dubbing_worker.py","install-editor --home "+KokoroEngine.Q(dubHome53)+" --work "+KokoroEngine.Q(dubHome53));}
   catch(OperationCanceledException){dubStatus53.Text="Đã dừng tải.";return;}
   catch(Exception e){DubError53(e);MessageBox.Show(this,e.Message,"Cài Qwen",MessageBoxButtons.OK,MessageBoxIcon.Error);return;}
   finally{SetBusy(false);}
  }
  dubCancel53=false;SetBusy(true);StopBackgroundWarm();if(player!=null)player.Stop();
  try{foreach(var j in chosen){if(dubCancel53)break;j.State="Đang chạy";j.Error="";RefreshDub53();SaveDub53();
   try{
    await Task.Run(()=>{KokoroSession.Reset();VoicevoxHost.Stop();});
    if(dubCancel53)throw new OperationCanceledException();
    bool local=editor&&String.IsNullOrEmpty(j.Reference);
    string key=(local?"qwen532|":"")+lang+"|"+bg+"|"+m+"|"+dev+"|"+track+"|"+j.Reference;
    string common=" --home "+KokoroEngine.Q(dubHome53)+" --work "+KokoroEngine.Q(j.Folder)+" --input "+KokoroEngine.Q(j.Input);
    string prepare="prepare"+common+(local?" --editor":"")+" --language "+lang+" --mode "+m+" --background "+bg+" --track "+track+" --device "+dev+(String.IsNullOrEmpty(j.Reference)?"":" --reference "+KokoroEngine.Q(j.Reference));
    string manifest=Path.Combine(j.Folder,"prepared.json"),draft=Path.Combine(j.Folder,"draft.srt"),translated=Path.Combine(j.Folder,"translated.srt");
    string before=File.Exists(manifest)?File.ReadAllText(manifest):"";await DubWorker53("dubbing_worker.py",prepare);
    string after=File.ReadAllText(manifest);if(before!=after||j.PrepareKey!=key||!File.Exists(draft)){if(File.Exists(draft))File.Copy(draft,Path.Combine(j.Folder,"draft_backup_"+Guid.NewGuid().ToString("N")+".srt"));File.Copy(translated,draft,true);}
    j.PrepareKey=key;var info=Dubbing53.LoadPrepared(j.Folder);j.State="Đã dịch";SaveDub53();
    if(export){
     string edited=File.ReadAllText(draft);
     bool autoText=info.language=="zh"&&String.IsNullOrEmpty(j.Reference)&&edited.Replace("\r","")==File.ReadAllText(translated).Replace("\r","");
     var cues=Dubbing53.Plan(Dubbing53.ReadSrt(edited,info.info.duration),fit);
     string tag=DateTime.Now.ToString("yyyyMMdd_HHmmss")+"_"+Guid.NewGuid().ToString("N").Substring(0,6);
     string output=Path.Combine(j.Folder,"English_"+tag+".mp4"),voice=Path.ChangeExtension(output,".wav");
     string srt=Path.ChangeExtension(output,".srt");
     string stage=Path.Combine(j.Folder,".fit-"+tag);
     try{
      active=EngineFor(vp,true);var engine=active;
      try{
       if(fit)await Task.Run(()=>Dubbing53.Stage532(cues,engine,stage,Path.Combine(j.Folder,"cue-cache"),fresh,DubNotify53));
       else await Task.Run(()=>Dubbing53.Render(cues,info.info.duration,engine,voice,Path.Combine(j.Folder,"cue-cache"),fresh,DubNotify53,false,autoText));
      }finally{engine.Dispose();active=null;KokoroSession.Reset();}
      if(fit)await DubWorker53("dubbing_worker.py","fit"+common+" --voice "+KokoroEngine.Q(voice)+" --stage "+KokoroEngine.Q(stage));
      else File.WriteAllText(srt,Scripts.ToSrt(cues),new UTF8Encoding(false));
     }finally{try{if(Directory.Exists(stage))Directory.Delete(stage,true);}catch{}}
     if(dubCancel53)throw new OperationCanceledException();
     await DubWorker53("dubbing_worker.py","mux"+common+" --voice "+KokoroEngine.Q(voice)+" --output "+KokoroEngine.Q(output)+" --volume "+volume.ToString("F3",CultureInfo.InvariantCulture));
     if(!File.Exists(output))throw new IOException("Chưa có video sau khi ghép.");j.Output=output;j.State="Xong";File.Delete(Path.Combine(j.Folder,"dub-error.txt"));
    }
   }catch(OperationCanceledException){j.State="Đã dừng";break;}catch(Exception ex){j.State="Lỗi";j.Error=ex.Message.Split('\n')[0];try{File.WriteAllText(Path.Combine(j.Folder,"dub-error.txt"),ex.ToString(),new UTF8Encoding(false));}catch{}DubError53(ex);}
   finally{RefreshDub53();SaveDub53();}
  }}finally{SetBusy(false);dubLoading53=true;try{dubText53.Clear();}finally{dubLoading53=false;}RefreshDub53();SaveDub53();dubStatus53.Text="Lồng tiếng: "+dubQueue53.Count(j=>j.State=="Xong")+" xong · "+dubQueue53.Count(j=>j.State=="Lỗi")+" lỗi · "+dubQueue53.Count(j=>j.State=="Đã dịch")+" chờ duyệt";}
 }
}}
