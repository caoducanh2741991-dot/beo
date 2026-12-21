using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Runtime.InteropServices;using System.Text;
using System.Diagnostics;
using System.Collections.Generic;
using V15Voice;
public static class UpgradeUI {
 static Control FieldFromName(Control c,string name){return c.Controls.Find(name,true).First();}
 const string Sentence="Keep every word from this older Windows project.";
 static object Field(Form f,string k){return f.GetType().GetField(k,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(f);}
 static IEnumerable<Control> Walk(Control c){yield return c; foreach(Control child in c.Controls)foreach(var x in Walk(child))yield return x;}
 delegate bool EnumProc(IntPtr hwnd,IntPtr l);
 [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc fn,IntPtr l);
 [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr h,EnumProc fn,IntPtr l);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder sb,int n);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,StringBuilder sb,int n);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,string l);
 [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
 static string NameOf(IntPtr h,bool title=false){
  var b=new StringBuilder(500);if(title)GetWindowText(h,b,500);else GetClassName(h,b,500);return b.ToString();
 }
 static void Pick(string path){
  int id=Process.GetCurrentProcess().Id;
  for(int i=0;i<80;i++){
   Thread.Sleep(250);
   IntPtr dialog=IntPtr.Zero,edit=IntPtr.Zero;
   EnumWindows((h,l)=>{
    int pid;GetWindowThreadProcessId(h,out pid);
    if(pid==id&&IsWindowVisible(h)){
     if(i==8)Console.WriteLine(NameOf(h)+" "+NameOf(h,true));
     if(NameOf(h)=="#32770"&&NameOf(h,true).Contains("ZIP"))dialog=h;
    }
    return true;
   },IntPtr.Zero);
   if(dialog==IntPtr.Zero)continue;
   EnumChildWindows(dialog,(h,l)=>{if(IsWindowVisible(h)&&NameOf(h)=="Edit")edit=h;return true;},IntPtr.Zero);
   if(edit==IntPtr.Zero)continue;
   SendMessage(edit,12,IntPtr.Zero,path);
   Thread.Sleep(400);
   Console.WriteLine("Selected ZIP in "+NameOf(dialog,true));
   PostMessage(dialog,273,new IntPtr(1),IntPtr.Zero);return;
  }
  throw new Exception("Could not select ZIP in Windows dialog");
 }
 [STAThread] public static int Main(string[] args){
  Application.EnableVisualStyles();var f=new MainForm();int result=1;
  f.Shown+=(s,e)=>f.BeginInvoke((Action)(()=>{
   try{
    Console.WriteLine("Opened "+f.Text);
    if(args.Length>0){
     string path=Path.Combine(Path.GetDirectoryName(args[0]),"original.txt");File.WriteAllText(path,Sentence);
     f.GetType().GetMethod("LoadFile",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(f,new object[]{path});
     var tabs=(TabControl)Field(f,"tabs");tabs.SelectedTab=tabs.TabPages.Cast<TabPage>().Single(page=>Walk(page).OfType<Button>().Any(button=>button.Text.Contains("Cập nhật từ ZIP")));Application.DoEvents();
     var b=Walk(tabs.SelectedTab).OfType<Button>().First(x=>x.Text.Contains("Cập nhật từ ZIP"));
     if(!b.Enabled||!b.Visible)throw new Exception("Update button unavailable");
     Task.Run(()=>{try{Pick(args[0]);}catch(Exception ex){Console.WriteLine(ex);Environment.Exit(2);}});
     b.PerformClick();
     if(!f.Visible)result=0;
    }else{
     var cues=(List<Cue>)Field(f,"cues");
     if(!f.Text.Contains("5.3")||cues.Count!=1||cues[0].Text!=Sentence)throw new Exception("Restored text mismatch");
     Console.WriteLine("PASS Original 4.1.13 TXT restored by 5.3");
     var pages=(TabControl)Field(f,"tabs");
     Console.WriteLine("Restored tab "+pages.SelectedIndex);
     pages.SelectedIndex=0;Application.DoEvents();
     var font=(ComboBox)Field(f,"beoFontPick");
     var label=(Label)Field(f,"voiceInfo");
     foreach(var size in new[]{new Size(1440,960),new Size(1100,740)}){
      f.Size=size;
      for(int i=0;i<4;i++){
       font.SelectedIndex=i;Application.DoEvents();
       Console.WriteLine("SUMMARY visible="+label.Visible+" bounds="+label.Bounds+" panel="+label.Parent.Bounds+" card="+label.Parent.Parent.Bounds+" line="+label.Font.Height);
       if(!label.Visible||label.ClientSize.Height<label.Font.Height||((Panel)label.Parent).VerticalScroll.Visible)throw new Exception("Voice summary clipped");
       Console.WriteLine("LAYOUT "+f.Size+" "+font.Text+" voice label="+label.Height+" viewport="+label.Parent.ClientSize.Height+" scroll="+((Panel)label.Parent).VerticalScroll.Visible);
      }
     }
     string proof=Environment.GetEnvironmentVariable("BEO_SHOTS");
     if(!String.IsNullOrEmpty(proof)){
      font.SelectedIndex=0;
      foreach(int tab in new[]{0,1,2}){
       pages.SelectedIndex=tab;Application.DoEvents();
       using(var bmp=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(bmp,new Rectangle(0,0,f.Width,f.Height));bmp.Save(Path.Combine(proof,"Page"+tab+".png"));}
      }
      var opts=(TabControl)FieldFromName(f,"preferences416");
      if(opts.TabCount!=5||!FieldFromName(f,"updateFromZip").Visible)throw new Exception("Settings navigation failed");
      foreach(TabPage page in opts.TabPages){opts.SelectedTab=page;Application.DoEvents();}
      pages.SelectedIndex=0;Application.DoEvents();
     }
     var wave=(Panel)Field(f,"wavePanel");
     if(wave.Visible)throw new Exception("Empty wave area");
     var flags=BindingFlags.Instance|BindingFlags.NonPublic;
     f.GetType().GetField("waveform",flags).SetValue(f,new Wave{Rate=24000,Samples=new short[100]});
     f.GetType().GetMethod("RefreshWavePanel",flags).Invoke(f,null);Application.DoEvents();
     if(!wave.Visible||wave.Height<20)throw new Exception("Wave not visible");
     Console.WriteLine("PASS collapsible waveform");
     pages.SelectedIndex=1;Application.DoEvents();
     var mixer=Walk(pages.SelectedTab).OfType<Button>().Single(btn=>btn.Text=="Pha giọng US");
     if(!mixer.Visible||!mixer.Enabled)throw new Exception("Mixer button hidden");
     var timer=new System.Windows.Forms.Timer{Interval=250};
     timer.Tick+=(sender2,args2)=>{
      timer.Stop();
      try{
       var form=Application.OpenForms.Cast<Form>().Single(window=>window.Text.Contains("Pha giọng Mỹ"));
       ((TrackBar)FieldFromName(form,"mixRatio")).Value=63;
       FieldFromName(form,"mixName").Text="River Test";
       if(!String.IsNullOrEmpty(proof))using(var bmp=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(bmp,new Rectangle(0,0,form.Width,form.Height));bmp.Save(Path.Combine(proof,"Mixer.png"));}
       Walk(form).OfType<Button>().Single(btn=>btn.Text=="Lưu và dùng").PerformClick();
      }catch(Exception err){Console.WriteLine(err);Environment.Exit(5);}
     };
     timer.Start();mixer.PerformClick();timer.Dispose();
     var chosen=(ComboBox)Field(f,"voices");
     if(pages.SelectedIndex!=0||!chosen.Text.Contains("River Test"))throw new Exception("Saved custom voice not selected: "+chosen.Text);
     Console.WriteLine("PASS mixer UI saved and selected 63% Adam");
     result=0;
    }
   }catch(Exception ex){Console.WriteLine(ex);}
   if(!f.IsDisposed)f.Close();
  }));
  Application.Run(f);return result;
 }
}


