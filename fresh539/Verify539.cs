using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using V15Voice;

class Verify539 {
 static MainForm f;
 static string folder;
 static bool passed;
 const BindingFlags flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
 static object Field(string key){var t=typeof(MainForm);var field=t.GetField(key,flags);return field!=null?field.GetValue(f):t.GetProperty(key,flags).GetValue(f,null);}
 static object Call(string key,params object[] p){return typeof(MainForm).GetMethod(key,flags).Invoke(f,p);}
 static void Log(string line){Console.WriteLine(line);File.AppendAllText(Path.Combine(folder,"Test539.txt"),DateTime.Now.ToString("s")+" "+line+Environment.NewLine);}
 static void Check(bool ok,string what){if(!ok)throw new Exception(what);}
 [STAThread]static int Main(string[] args){
   folder=Path.GetDirectoryName(Path.GetFullPath(args[0]));
   bool dry=args.Length==2&&args[1]=="--layout";
   Application.Idle+=delegate {
    if(f!=null)return;
    f=Application.OpenForms.OfType<MainForm>().FirstOrDefault();
    if(f==null)return;
    f.BeginInvoke((Action)(async delegate{
     try{
      Log("App "+Application.ProductVersion);
      Check(!(bool)Field("busy"),"Busy");
      var home=(string)Field("dubHome53");
      var tabs=(TabControl)Field("tabs");
      var queue=(System.Collections.IList)Field("dubQueue53");
      Check(queue.Count==0,"Expected a fresh empty queue");
      if(!dry&&!Dubbing53.Ready(home)){
       tabs.SelectedTab=tabs.TabPages["dubbing53"];
       Log("Installing speech dependencies on CPU");
       await (Task)Call("SetupDubbing53",true);
       Check(Dubbing53.Ready(home),((Label)Field("dubStatus53")).Text);
      }
      tabs.SelectedTab=tabs.TabPages["auto536"];
      var voice=(ComboBox)Field("av536");
      Check(voice.SelectedItem!=null&&voice.SelectedItem.ToString().Contains("Logan"),"Expected Logan");
      Call("AddDubFiles53",(object)new string[]{args[0]});
      Call("Queue536",0);
      Call("Template536","Smart Edit");
      var job=(DubJob53)Field("current536");
      Check(job!=null&&String.IsNullOrEmpty(job.Reference),"Expected video without SRT");
      Check((bool)Call("On536","dub")&&!(bool)Call("On536","rewrite")&&(int)Call("Num536","speed")==1&&(int)Call("Num536","sound")==0,"Smart Edit settings");
      Log("PASS settings "+voice.SelectedItem+" Smart Edit 1.05x, zh to en, AI separation");
      if(!dry){
       await (Task)Call("Export536",false);
       Log(job.State+" "+job.Output+" "+job.Report535+" "+job.Error);
       if(File.Exists(job.Report535))File.Copy(job.Report535,Path.Combine(folder,"Bao_cao_AI.txt"),true);
       Check(File.Exists(job.Output)&&new FileInfo(job.Output).Length>0&&File.Exists(job.Report535)&&File.ReadAllText(job.Report535).Contains("Logan"),"Missing MP4 or Logan report");
       Log("PASS export");
      }
      passed=true;
     }catch(Exception ex){Log("FAILED "+ex);}
     finally{f.Close();}
    }));
   };
   V15Voice.Program.Main(new string[0]);
   return passed?0:1;
 }
}
