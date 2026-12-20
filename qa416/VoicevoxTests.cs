using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using V15Voice;
class VoicevoxTests {
 static void Check(bool ok,string why){if(!ok)throw new Exception(why);Console.WriteLine("PASS VV "+why);}
 static KokoroEngine Engine(){return new KokoroEngine{Kind=EngineKind.Japanese,Root=AppDomain.CurrentDomain.BaseDirectory,Speaker=900};}
 static void Speak(KokoroEngine e){
  var w=e.Generate("その朝、男は父の家で古い手紙を見つけました。",1,Path.Combine(Path.GetTempPath(),"beovvtest.wav"));
  Check(w.Rate==24000&&w.Duration>1.5&&w.Samples.Any(x=>Math.Abs((int)x)>300),"speech");
 }
 [STAThread]static int Main(string[] args){
  try{
   var engine=Engine();
   if(args.Length>0){
    Check(VoicevoxHost.Installed&&VoicevoxHost.ManagedPid==0,"restart without starting engine");
    VoicevoxHost.Install(engine,Console.WriteLine);
    if(args[0]=="external"){
     Speak(engine);Check(VoicevoxHost.ManagedPid==0,"external adopted");VoicevoxHost.Stop();Speak(engine);return 0;
    }
    Check(Narration419.Prepare(engine)&&Narration419.Initialized(engine),"preload exact style");Speak(engine);int pid=VoicevoxHost.ManagedPid;Check(pid>0,"lazy start");int fetches=Narration419.SpeakerFetches;Speak(engine);Check(pid==VoicevoxHost.ManagedPid,"process reused");Check(Narration419.SpeakerFetches==fetches,"speaker metadata reused");
    Process.GetProcessById(pid).Kill();System.Threading.Thread.Sleep(800);Speak(engine);
    Check(VoicevoxHost.ManagedPid!=pid,"crash recovery");
    File.WriteAllText("vvpid",VoicevoxHost.ManagedPid.ToString());return 0;
   }
   bool missing=false;try{VoicevoxHost.Ensure(engine);}catch(IOException ex){missing=ex.Message.Contains("VOICEVOX");}
   Check(missing,"not installed prompt");
   engine.Cancel();try{VoicevoxHost.Install(engine,Console.WriteLine);throw new Exception("Cancel ignored");}catch(OperationCanceledException){Check(!VoicevoxHost.Installed,"cancel");}
   Application.EnableVisualStyles();int code=1;
   using(var f=new MainForm()){
    f.Shown+=async(s,e)=>{
     try{
      var tabs=(TabControl)typeof(MainForm).GetField("tabs",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(f);
      tabs.SelectedIndex=2;var prefs=(TabControl)f.Controls.Find("preferences416",true).Single();prefs.SelectedIndex=1;
      await Task.Delay(300);
      var install=(Button)f.Controls.Find("installVoicevox",true).Single();
      Check(install.Enabled&&install.Visible,"install button visible");
      install.PerformClick();await Task.Delay(200);
      int n=0;while(!install.Enabled&&n++<1500){await Task.Delay(500);if(n%30==0)Console.WriteLine("VV progress "+((Label)typeof(MainForm).GetField("status",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(f)).Text);}
      Console.WriteLine("VV status "+((Label)typeof(MainForm).GetField("status",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(f)).Text);
      Check(install.Enabled&&VoicevoxHost.Installed&&VoicevoxHost.ManagedPid>0,"UI install + automatic startup");
      var process=Process.GetProcessById(VoicevoxHost.ManagedPid);
      ((Button)f.Controls.Find("stopVoicevox",true).Single()).PerformClick();
      Check(process.WaitForExit(5000)&&VoicevoxHost.ManagedPid==0,"manual stop");
      code=0;
     }catch(Exception ex){Console.WriteLine(ex);}finally{if(code!=0)Environment.Exit(1);f.Close();}
    };
    Application.Run(f);
   }
   return code;
  }catch(Exception ex){Console.WriteLine(ex);return 1;}
 }
}

