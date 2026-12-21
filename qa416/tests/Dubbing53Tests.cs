using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Windows.Forms;
using V15Voice;
public static class Dubbing53Tests {
 class Fixture:KokoroEngine {
  public int Calls;
  public override void CheckFiles(){}
  public override Wave Generate(string text,double speed,string output){Calls++;int n=text=="long"?48000:12000;return new Wave{Rate=24000,Samples=Enumerable.Range(0,n).Select(i=>(short)(Math.Sin(i*.1)*1000)).ToArray()};}
 }
 static void Check(bool b,string m){if(!b)throw new Exception(m);}
 static object F(object o,string n){return o.GetType().GetField(n,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(o);}
 [STAThread] public static void Main(){
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  using(var form=new MainForm()){
   form.Show();Application.DoEvents();var tabs=(TabControl)F(form,"tabs");var page=(TabPage)F(form,"dubPage53");Check(tabs.TabCount==7&&tabs.TabPages.Contains(page),"dubbing added without moving previous pages");
   tabs.SelectedTab=page;Application.DoEvents();Check(((FlowLayoutPanel)F(form,"dubActions53")).Visible,"actions visible");
   var ui=Environment.GetEnvironmentVariable("BEO_SHOTS");if(!String.IsNullOrEmpty(ui)){using(var bmp=new System.Drawing.Bitmap(form.Width,form.Height)){form.DrawToBitmap(bmp,new System.Drawing.Rectangle(0,0,form.Width,form.Height));bmp.Save(Path.Combine(ui,"dubbing53.png"));}}
   form.Close();
  }
  string dir=Path.Combine(Path.GetTempPath(),"dub-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
  try{
   var cues=new List<Cue>{new Cue{Start=2,End=4,Text="short"},new Cue{Start=20,End=22,Text="another"}};
   using(var e=new Fixture{Root=dir}){
    Action<int,string> tell=(p,m)=>{};
    string cache=Path.Combine(dir,"cache"),out1=Path.Combine(dir,"a.wav"),out2=Path.Combine(dir,"b.wav"),out3=Path.Combine(dir,"c.wav");
    Dubbing53.Render(cues,25,e,out1,cache,false,tell);Check(e.Calls==2,"first render");
    var w=Wave.Read(out1);Check(w.Rate==24000&&w.Samples.Length==600000&&w.Samples.Take(48000).All(x=>x==0)&&w.Samples.Skip(96000).Take(384000).All(x=>x==0)&&w.Samples.Skip(528000).All(x=>x==0),"initial, middle and tail silence exact");
    Dubbing53.Render(cues,25,e,out2,cache,false,tell);Check(e.Calls==2,"unchanged cues reused");
    Dubbing53.Render(cues,25,e,out3,cache,true,tell);Check(e.Calls==4,"fresh bypasses cache");
    Check(Wave.Read(out2).Samples.SequenceEqual(w.Samples),"cache identical");
    e.Cancelled=true;try{Dubbing53.Render(cues,25,e,Path.Combine(dir,"cancel.wav"),cache,true,tell);throw new Exception("cancel did not stop");}catch(OperationCanceledException){}
    Check(!File.Exists(Path.Combine(dir,"cancel.wav")),"no canceled output");
    e.Cancelled=false;try{Dubbing53.ReadSrt("1\n00:00:00,000 --> 00:00:10,000\nHello",3);throw new Exception("out of timeline accepted");}catch(IOException){}
   }
  }finally{Directory.Delete(dir,true);}
  Console.WriteLine("PASS dubbing UI, exact gaps, full duration, cache bypass, cancel, SRT bounds");
 }
}
