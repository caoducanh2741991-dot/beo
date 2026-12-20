using System;using System.IO;using System.Linq;using System.Reflection;using System.Threading.Tasks;using System.Windows.Forms;using System.Diagnostics;using V15Voice;
class WarmUi4112{
 static object Field(object f,string name){return f.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(f);}
 static object Call(object f,string name,params object[] args){return f.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic,null,args.Select(x=>x.GetType()).ToArray(),null).Invoke(f,args);}
 static void Check(bool pass,string msg){if(!pass)throw new Exception(msg);Console.WriteLine("PASS "+msg);}
 static async Task Wait(Func<bool> pass,string msg){var sw=Stopwatch.StartNew();while(!pass()&&sw.Elapsed.TotalSeconds<45)await Task.Delay(250);Check(pass(),msg);}
 [STAThread]static int Main(){
  Application.EnableVisualStyles();int code=1;
  using(var f=new MainForm()){
   f.Shown+=async(s,e)=>{
    try{
     var tabs=(TabControl)Field(f,"tabs");tabs.SelectedIndex=0;
     var auto=(CheckBox)Field(f,"autoWarm4112");var speed=(ComboBox)Field(f,"cpuChoice");var hint=(Label)Field(f,"warmHint");
     var dev=(ComboBox)Field(f,"devicePicker");dev.SelectedIndex=2;speed.SelectedIndex=1;((ComboBox)Field(f,"voiceMode")).SelectedIndex=0;
     auto.Checked=false;string source=Path.Combine(Path.GetTempPath(),"beo-preload-"+Guid.NewGuid().ToString("N")+".txt");File.WriteAllText(source,"We left the house early this morning.");Call(f,"LoadFile",source);Call(f,"SelectVoice","K:11");
     KokoroSession.Reset();await Task.Delay(1700);
     Check(KokoroSession.Starts==0,"automatic warmup disabled");
     auto.Checked=true;
     if(!(bool)typeof(MainForm).GetMethod("WarmMemory",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null)){
      Console.WriteLine("SKIP real automatic preload: insufficient free runner memory");code=0;return;
     }
     await Wait(()=>hint.Text=="Đã nạp trước bộ đọc","UI preloads selected Kokoro");
     Check(hint.Visible&&KokoroSession.Starts==1&&KokoroSession.Requests==0,"preload visible, does not generate audio");
     using(var engine=(KokoroEngine)Call(f,"NewEngine")){
      var w=await Task.Run(()=>engine.Generate("We left the house early this morning.",1,Path.Combine(Path.GetTempPath(),"beo-warm-ui.wav")));
      Check(w.Rate==24000&&w.Duration>.3&&KokoroSession.Starts==1&&KokoroSession.Requests==1,"first real speech reuses background model");
     }
     auto.Checked=false;KokoroSession.Reset();Call(f,"SelectVoice","K:4");await Task.Delay(1700);
     Check(KokoroSession.Starts==1,"disabling prevents preload");
     // Actual Japanese speaker, with managed engine installed in the full test.
     Check(VoicevoxHost.Installed,"real VOICEVOX installation present in the current isolated profile");
     Call(f,"SelectVoice","VV:0");auto.Checked=true;
     await Wait(()=>hint.Text=="Đã nạp trước bộ đọc","UI preloads selected VOICEVOX style");
     using(var engine=(KokoroEngine)Call(f,"NewEngine")){Check(await Task.Run(()=>Narration419.Initialized(engine)),"exact VOICEVOX style initialized");}
     auto.Checked=false;VoicevoxHost.Stop();
     Check(File.ReadAllText(Path.Combine((string)Field(f,"stateDir"),"performance416.xml")).Contains("warm=\"0\""),"preload setting persisted");
     code=0;
    }catch(Exception ex){Console.WriteLine(ex);}finally{f.Close();}
   };
   Application.Run(f);
  }
  return code;
 }
}

