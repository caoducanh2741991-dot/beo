using System;using System.IO;using System.Linq;using System.Reflection;using System.Drawing;using System.Windows.Forms;using System.Collections.Generic;using System.Threading.Tasks;using V15Voice;
public static class Unified50Tests {
 static object F(object f,string n){return f.GetType().GetField(n,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(f);}
 static object Call(object f,string n,params object[] a){return f.GetType().GetMethod(n,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(f,a);}
 static void Check(bool b,string s){if(!b)throw new Exception(s);Console.WriteLine("PASS "+s);}
 [STAThread]static int Main(){
  Application.EnableVisualStyles();int result=1;using(var form=new MainForm()) {
   form.Shown+=async(s,e)=>{try{
    var tabs=(TabControl)F(form,"tabs");Check(tabs.TabCount==7&&tabs.TabPages[0]==F(form,"batchPage"),"one native voice workspace");tabs.SelectedIndex=0;
    var grid=(DataGridView)F(form,"jobGrid");var script=(DataGridView)F(form,"grid");var jobs=(List<BatchJob>)F(form,"jobs");
    var temp=Path.Combine(Path.GetTempPath(),"Beo50_"+Guid.NewGuid());Directory.CreateDirectory(temp);
    var draft=Path.Combine(temp,"draft.txt");File.WriteAllText(draft,"A distinct restored draft remains untouched.");Call(form,"LoadFile",draft);
    var paths=Enumerable.Range(0,10).Select(i=>Path.Combine(temp,"script"+i+".srt")).ToArray();
    for(int i=0;i<paths.Length;i++)File.WriteAllText(paths[i],"1\r\n00:00:00,000 --> 00:00:03,200\r\nOriginal story number "+i+".\r\n");
    Call(form,"AddFiles",(object)paths);
    Check(jobs.Count==10&&(bool)F(form,"queueView50")&&script.Rows.Count==1,"single and multiple files share same list and script preview");
    grid.CurrentCell=grid.Rows[4].Cells[1];Application.DoEvents();Check(((List<Cue>)F(form,"cues"))[0].Text=="Original story number 4.","selection shows corresponding unchanged script");
    Call(form,"MoveQueue50",1);Check(jobs[5].InputPath==paths[4]&&grid.CurrentRow.Index==5,"reorder keeps selected source");
    Call(form,"ActivateDraft50",true);Check(!(bool)F(form,"queueView50")&&((List<Cue>)F(form,"cues"))[0].Text=="A distinct restored draft remains untouched.","switching preserves prior TXT draft");
    Application.DoEvents();Check(script.Visible&&script.Height>script.ColumnHeadersHeight,"draft keeps the script visible on a compact Windows desktop");
    Call(form,"ActivateQueue50");Check((bool)F(form,"queueView50"),"switch back to queue without discarding draft");
    form.Size=new Size(1440,960);Application.DoEvents();Call(form,"LayoutWorkspace50");Application.DoEvents();
    Console.WriteLine("QUEUE LAYOUT form="+form.Size+" queue="+grid.Bounds+" header="+grid.ColumnHeadersHeight+" row="+grid.Rows[0].Height+" complete="+grid.DisplayedRowCount(false)+" details="+F(form,"detailsOpen50"));
    Check(grid.DisplayedRowCount(false)<=8&&grid.DisplayedRowCount(false)>=7,"seven to eight complete rows at reference size");
    string proof=Environment.GetEnvironmentVariable("BEO_SHOTS");
    if(!String.IsNullOrEmpty(proof))using(var bmp=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(bmp,new Rectangle(0,0,form.Width,form.Height));bmp.Save(Path.Combine(proof,"Queue.png"));}
    var tools=(FlowLayoutPanel)F(form,"batchTools");
    Console.WriteLine("TOOLBAR "+tools.ClientSize+" "+String.Join(" | ",tools.Controls.Cast<Control>().Select(c=>c.Text+" "+c.Bounds)));
    Check(!tools.HorizontalScroll.Visible&&!tools.VerticalScroll.Visible&&tools.Controls.Cast<Control>().All(c=>c.Visible&&tools.ClientRectangle.Contains(c.Bounds)),"all toolbar buttons fully visible, without horizontal or vertical scrolling");
    var toggle=(Button)F(form,"detailToggle50");if((bool)F(form,"detailsOpen50"))toggle.PerformClick();
    form.GetType().GetField("waveform",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(form,new Wave{Rate=24000,Samples=new short[100]});
    Call(form,"RefreshWavePanel");Application.DoEvents();
    var wave=(Panel)F(form,"wavePanel");Check(wave.Visible&&wave.Height>=20&&script.Visible,"new waveform automatically reveals folded queue details");
    toggle.PerformClick();Call(form,"RefreshWavePanel");Check(!wave.Visible,"manual collapse remains respected for the same waveform");
    form.GetType().GetField("waveform",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(form,null);Call(form,"RefreshWavePanel");
    var bad=jobs[0];bad.State=JobState.Failed;bad.Error="Detailed diagnostic should not fill the screen";bad.StackTrace="Native trace";
    Call(form,"RefreshBeoRows");Check(Convert.ToString(grid.Rows[0].Cells["Trạng thái"].Value)=="Lỗi"&&Convert.ToString(grid.Rows[0].Cells["Kết quả / lỗi"].Value)=="Xem báo cáo","error row is compact; diagnostic retained");
    Check(bad.Error.Contains("Detailed diagnostic")&&bad.StackTrace=="Native trace","diagnostic remains in data");
    var fresh=(CheckBox)F(form,"freshQueue414");fresh.Checked=true;Check(((CheckBox)F(form,"freshSrt413")).Checked&&!((CheckBox)F(form,"skipFinished")).Enabled,"no cache still overrides skip done");
    fresh.Checked=false;Check(!((CheckBox)F(form,"freshSrt413")).Checked,"fresh setting remains synced");
    var reading=ResourceSampler50.ParseGpu("NVIDIA GeForce RTX 2070, 34, 3072, 8192, 58\nOther card, 2, 900, 4096, 32");Check(reading.Gpu==34&&reading.UsedMiB==3072&&reading.TotalMiB==8192&&reading.Temperature==58,"verified parser distinguishes whole-device GPU utilization and VRAM");
    Check(!ResourceSampler50.ParseGpu("GPU, N/A, N/A, N/A, N/A").Gpu.HasValue,"unsupported GPU reports unknown");
    var sampler=new ResourceSampler50();var r=await Task.Run(()=>sampler.Read(false));await Task.Delay(500);r=await Task.Run(()=>sampler.Read(false));Check(r.Ram.HasValue&&r.Ram>0&&(!r.Cpu.HasValue||r.Cpu>=0&&r.Cpu<=100),"samples real Windows app process tree, valid units");
    await (Task)Call(form,"SampleMetrics50");var labels=(Label[])F(form,"metrics50");Check(labels.Length==4&&labels.Any(l=>l.Text.StartsWith("RAM BÉO")&&!l.Text.Contains("—")),"resource bar actually updates");
    Call(form,"SaveSession");var saved=QueueStore.Load(Path.Combine((string)F(form,"stateDir"),"queue.xml"));Check(saved.Count==10&&saved[5].InputPath==paths[4]&&saved[0].Error==bad.Error,"queue state, order and diagnostic persist");
    result=0;
   }catch(Exception ex){Console.WriteLine(ex);}finally{form.Close();}};
   Application.Run(form);
  }return result;
 }
}

