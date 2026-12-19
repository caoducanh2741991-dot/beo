using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Automation;
using System.Diagnostics;
using System.Collections.Generic;
using V15Voice;
public static class UpgradeUI {
 const string Sentence="Keep every word from this older Windows project.";
 static object Field(Form f,string k){return f.GetType().GetField(k,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(f);}
 static IEnumerable<Control> Walk(Control c){yield return c; foreach(Control child in c.Controls)foreach(var x in Walk(child))yield return x;}
 static void Pick(string path){
  for(int i=0;i<80;i++){
   Thread.Sleep(250);
   var dialog=AutomationElement.RootElement.FindFirst(TreeScope.Children,new AndCondition(
      new PropertyCondition(AutomationElement.ProcessIdProperty,Process.GetCurrentProcess().Id),
      new PropertyCondition(AutomationElement.ClassNameProperty,"#32770")));
   if(dialog==null || !dialog.Current.Name.Contains("ZIP"))continue;
   var edit=dialog.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.AutomationIdProperty,"1148"));
   if(edit==null)continue;
   object value;
   if(!edit.TryGetCurrentPattern(ValuePattern.Pattern,out value)){
    edit=edit.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit));
    if(edit==null)continue;
    value=edit.GetCurrentPattern(ValuePattern.Pattern);
   }
   ((ValuePattern)value).SetValue(path);
   var ok=dialog.FindFirst(TreeScope.Descendants,new AndCondition(new PropertyCondition(AutomationElement.AutomationIdProperty,"1"),new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button)));
   if(ok==null)continue;
   Console.WriteLine("PASS Selected ZIP inside native file dialog");
   ((InvokePattern)ok.GetCurrentPattern(InvokePattern.Pattern)).Invoke();return;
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
     var tabs=(TabControl)Field(f,"tabs");tabs.SelectedIndex=3;Application.DoEvents();
     var b=Walk(tabs.SelectedTab).OfType<Button>().First(x=>x.Text.Contains("Cập nhật từ ZIP"));
     if(!b.Enabled||!b.Visible)throw new Exception("Update button unavailable");
     Task.Run(()=>{try{Pick(args[0]);}catch(Exception ex){Console.WriteLine(ex);Environment.Exit(2);}});
     b.PerformClick();
     if(!f.Visible)result=0;
    }else{
     var cues=(List<Cue>)Field(f,"cues");
     if(!f.Text.Contains("4.1.4")||cues.Count!=1||cues[0].Text!=Sentence)throw new Exception("Restored text mismatch");
     Console.WriteLine("PASS Original 4.1.2 TXT restored by 4.1.4");
     var font=(ComboBox)Field(f,"beoFontPick");
     var label=(Label)Field(f,"voiceInfo");
     foreach(var size in new[]{new Size(1440,960),new Size(1100,740)}){
      f.Size=size;
      for(int i=0;i<3;i++){
       font.SelectedIndex=i;Application.DoEvents();
       Console.WriteLine("LAYOUT "+f.Size+" "+font.Text+" voice label="+label.Height+" viewport="+label.Parent.ClientSize.Height+" scroll="+((Panel)label.Parent).VerticalScroll.Visible);
      }
     }
     result=0;
    }
   }catch(Exception ex){Console.WriteLine(ex);}
   if(!f.IsDisposed)f.Close();
  }));
  Application.Run(f);return result;
 }
}
