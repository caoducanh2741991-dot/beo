using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Reflection;using System.Threading.Tasks;using System.Diagnostics;using System.Windows.Forms;using V15Voice;
static class Queue414{
 static object F(object f,string name){return f.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(f);}
 static object Call(object f,string name,params object[] args){return f.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(f,args);}
 static void Check(bool ok,string text){if(!ok)throw new Exception(text);Console.WriteLine("PASS "+text);}
 static Dictionary<string,string> CacheHashes(string state){var result=new Dictionary<string,string>();foreach(string kind in new[]{"text_audio","stage-checkpoints"}){string path=Path.Combine(state,kind);if(Directory.Exists(path))foreach(string p in Directory.GetFiles(path,"*",SearchOption.AllDirectories))result[p]=StateFiles.Hash(p);}return result;}
 static void Verify(BatchJob job,string text){
  Check(job.State==JobState.Done&&File.Exists(job.OutputPath)&&File.Exists(job.ReportPath),text+" final verified "+job.State+" "+job.Error);
  Check(FinalAudio.PcmFrames(job.OutputPath)==8*24000,text+" exact PCM timeline");
  var a=Scripts.ParseSrt(File.ReadAllText(job.InputPath));var b=Scripts.ParseSrt(File.ReadAllText(Path.Combine(Path.GetDirectoryName(job.OutputPath),Path.GetFileNameWithoutExtension(job.OutputPath)+".final.srt")));
  Check(a.Zip(b,(x,y)=>x.Start==y.Start&&x.End==y.End&&x.Text==y.Text).All(x=>x)&&a.Count==b.Count,text+" exact original words and timecodes");
  Check(Wave.Read(job.OutputPath).Samples.Any(x=>Math.Abs((int)x)>100),text+" audible PCM");
 }
 static string Report(BatchJob job){return File.ReadAllText(job.ReportPath);}
 [STAThread]static int Main(){
  Application.EnableVisualStyles();int code=1;using(var f=new MainForm()){
   f.Shown+=async(s,e)=>{try{
    var queue=(TabPage)F(f,"batchPage");((TabControl)F(f,"tabs")).SelectedTab=queue;
    var auto=(CheckBox)F(f,"autoWarm4112");auto.Checked=false;((ComboBox)F(f,"cpuChoice")).SelectedIndex=1;((ComboBox)F(f,"devicePicker")).SelectedIndex=2;
    ((ComboBox)F(f,"voiceMode")).SelectedIndex=0;((ComboBox)F(f,"batchMode")).SelectedIndex=1;((CheckBox)F(f,"normalizeLoudness")).Checked=true;((ComboBox)F(f,"breathMode")).SelectedIndex=0;
    Call(f,"SelectVoice","K:15");var fresh=(CheckBox)F(f,"freshSrt413");var toggle=(CheckBox)F(f,"freshQueue414");var skip=(CheckBox)F(f,"skipFinished");skip.Checked=true;
    Check(toggle.Visible&&!toggle.Checked&&!fresh.Checked,"queue has visible opt-in fresh control, default off");
    string dir=Path.Combine(Path.GetTempPath(),"beo414q"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
    string[] paths=Enumerable.Range(0,3).Select(i=>Path.Combine(dir,"test"+i+".srt")).ToArray();
    string[] starts={"A quiet garden welcomed the visitors.","A vintage truck carried family memories.","A little shop served the neighbors."};
    for(int i=0;i<3;i++)File.WriteAllText(paths[i],"1\r\n00:00:00,000 --> 00:00:04,000\r\n"+starts[i]+"\r\n\r\n2\r\n00:00:04,000 --> 00:00:08,000\r\nWe recorded a different story about "+new[]{"spring","winter","summer"}[i]+".\r\n");
    Call(f,"AddFiles",(object)paths);var jobs=(List<BatchJob>)F(f,"jobs");Check(jobs.Count==3,"three real SRT imported");
    jobs[2].Selected=false;Call(f,"RefreshJobs");KokoroSession.Reset();
    if((bool)typeof(MainForm).GetMethod("WarmMemory",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null)){
     auto.Checked=true;var timer=Stopwatch.StartNew();
     while(KokoroSession.Starts==0&&timer.Elapsed.TotalSeconds<45)await Task.Delay(250);
     var hint=(Label)F(f,"queueWarmHint414");timer.Restart();while(hint.Text!="Đã nạp trước bộ đọc"&&timer.Elapsed.TotalSeconds<45)await Task.Delay(250);
     Check(hint.Text=="Đã nạp trước bộ đọc"&&KokoroSession.Starts==1&&KokoroSession.Requests==0,"queue auto preloads without audio");
     auto.Checked=false;
    }else Console.WriteLine("SKIP preloading due to runner free RAM");
    int startsBefore=KokoroSession.Starts,req=KokoroSession.Requests;
    Check(((Button)F(f,"runBatch")).Enabled,"unified Tạo voice action is enabled for selected SRTs");await (Task)Call(f,"RunUnified50");
    Console.WriteLine("QUEUE DEBUG status="+((Label)F(f,"status")).Text+" starts="+(KokoroSession.Starts-startsBefore)+" requests="+(KokoroSession.Requests-req)+" key="+Call(f,"Key"));foreach(var q in jobs)Console.WriteLine(q.Name+" "+q.Selected+" "+q.State+" "+q.Error+" "+q.StackTrace);
    Check(KokoroSession.Requests-req==4&&KokoroSession.Starts-startsBefore<=1,"normal queue shares one persistent CPU model across two files");
    var selected=jobs.Take(2).ToArray();foreach(var j in selected){Verify(j,"normal");Check(Report(j).Contains("LOUDNESS_MEASURE:")&&Report(j).Contains("LOUDNESS_APPLY:"),"instrumentation retains actual two-pass normalization");Check(Report(j).Contains("BREATH_AUTO_NO_SAMPLES:")&&Report(j).Contains("Auto hơi thở không tìm thấy mẫu WAV"),"missing optional breath pack explicitly reported without aborting");}
    var oldOutputs=selected.Select(j=>j.OutputPath).ToArray();var oldHashes=oldOutputs.Select(StateFiles.Hash).ToArray();
    var before=CacheHashes((string)F(f,"stateDir"));Check(before.Count>0,"real checkpoint/cache fixture populated");
    Check(jobs[2].State==JobState.Queued&&String.IsNullOrEmpty(jobs[2].OutputPath),"unselected source untouched");
    // Done jobs must still skip with fresh off.
    req=KokoroSession.Requests;await (Task)Call(f,"RunWorkflowBatch");Check(req==KokoroSession.Requests&&selected.Select(j=>j.OutputPath).SequenceEqual(oldOutputs),"ordinary skip-done preserved");
    toggle.Checked=true;Check(fresh.Checked&&!skip.Enabled&&skip.Checked,"queue checkbox mirrors settings and explicitly overrides skip done");
    using(var e2=(KokoroEngine)Call(f,"NewFreshEngine414"))Check(e2.BypassAudioCache&&e2.Archive==null&&e2.PreviewCache==null,"fresh engine does not construct or prune old caches");
    ((ComboBox)F(f,"batchMode")).SelectedIndex=3;
    await (Task)Call(f,"RunWorkflowBatch");Check(req==KokoroSession.Requests&&selected.Select(j=>j.OutputPath).SequenceEqual(oldOutputs),"invalid fresh timeline rejected before touching completed outputs");
    ((ComboBox)F(f,"batchMode")).SelectedIndex=1;
    // Actual native UI handler, no fake TTS. Cold model reset only once.
    KokoroSession.Reset();startsBefore=KokoroSession.Starts;req=KokoroSession.Requests;
    await (Task)Call(f,"RunWorkflowBatch");
    Check(KokoroSession.Starts-startsBefore==1&&KokoroSession.Requests-req==4,"fresh queue two files uses one model and four real TTS requests");
    foreach(var j in selected){
     Verify(j,"fresh");string report=Report(j);
     Check(report.Contains("TTS_REQUEST: 2")&&!report.Contains("LOCKED_CHECKPOINT:")&&!report.Contains("TTS_NATURAL_CACHE:")&&!report.Contains("TTS_PREVIEW_CACHE:"),"fresh queue bypasses both audio and fitted checkpoint");
     Check(j.AudioOrigins.Contains("Tạo mới 2 · cache 0")&&report.Contains("TẠO MỚI · bỏ qua")&&report.Contains("Tạo mới 2 · cache 0"),"honest measured fresh/cache summary");
    }
    Check(before.Count==CacheHashes((string)F(f,"stateDir")).Count&&before.All(k=>File.Exists(k.Key)&&StateFiles.Hash(k.Key)==k.Value),"fresh queue does not write, prune or change any prior audio/cache bytes");
    Check(oldOutputs.Zip(oldHashes,(p,h)=>File.Exists(p)&&StateFiles.Hash(p)==h).All(x=>x),"old published WAVs preserved");
    Check(selected.Select(j=>j.OutputPath).Intersect(oldOutputs).Count()==0,"fresh reruns generate new output names");
    fresh.Checked=false;Check(!toggle.Checked&&skip.Checked&&skip.Enabled,"restores prior skip-done choice");
    skip.Checked=false;req=KokoroSession.Requests;
    await (Task)Call(f,"RunWorkflowBatch");
    Check(req==KokoroSession.Requests&&selected.All(j=>Report(j).Contains("LOCKED_CHECKPOINT: 2")&&j.AudioOrigins.Contains("Tạo mới 0 · cache 2")),"ordinary locked reuse and cache origin summaries preserved");
    Check(jobs[2].State==JobState.Queued,"unselected remains queued");
    code=0;
   }catch(Exception ex){Console.WriteLine(ex);}finally{KokoroSession.Reset();f.Close();}};
   Application.Run(f);
  }return code;
 }
}
