using System;using System.IO;using System.Linq;using System.Reflection;using System.Threading.Tasks;using System.Windows.Forms;using V15Voice;
public class PowerTests{
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);Console.WriteLine("PASS "+message);}
 static object Field(object target,string field){return target.GetType().GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(target);}
 static object Call(object target,string method){return target.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(target,null);}
 [STAThread]public static void Main(){
  Application.EnableVisualStyles();var f=new MainForm();int code=1;
  f.Shown+=async(sender,args)=>{
   try{
    var tabs=(TabControl)Field(f,"tabs");tabs.SelectedIndex=2;Application.DoEvents();
    var speed=(ComboBox)Field(f,"cpuChoice");
    var fast=(CheckBox)Field(f,"fastKokoro");
    Check(fast.Enabled&&fast.Checked&&speed.Visible,"New profiles enable CPU reuse by default");
    fast.Checked=false;Check(!KokoroSession.Enabled,"Fast switch off");
    fast.Checked=true;Check(KokoroSession.Enabled,"Fast switch on");
    speed.SelectedIndex=0;Check((int)Call(f,"CpuThreads")<=2,"Power saving");
    speed.SelectedIndex=2;Check((int)Call(f,"CpuThreads")<=Math.Min(8,Environment.ProcessorCount),"High performance thread cap");
    await (Task)Call(f,"TuneCpu");
    Check(speed.SelectedIndex==3&&speed.Items.Count==4,"Automated CPU test applied measured settings");
    Check(File.Exists(Path.Combine((string)Field(f,"stateDir"),"performance416.xml")),"Profile persisted");
    var b=(Button)Field(f,"pauseButton");
    tabs.SelectedIndex=0;b.Enabled=true;b.PerformClick();Check((bool)Field(f,"pauseQueue"),"Pause queued at file boundary");
    b.PerformClick();Check(!(bool)Field(f,"pauseQueue"),"Resume queue");
    code=0;
   }catch(Exception error){Console.WriteLine(error);}finally{f.Close();}
  };
  Application.Run(f);Environment.Exit(code);
 }
}

