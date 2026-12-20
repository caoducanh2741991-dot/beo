using System;
using System.Linq;
using System.Windows.Forms;
using V15Voice;
public static class CloneQualityUi52 {
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);Console.WriteLine("PASS "+message);}
 [STAThread]public static void Main(){
  Application.EnableVisualStyles();var f=new MainForm();Exception failure=null;
  f.Shown+=(s,e)=>{try{
   var mode=(ComboBox)BeoTheme.Walk(f).Single(c=>c.Name=="cloneMode52");
   var transcript=(TextBox)BeoTheme.Walk(f).Single(c=>c.Name=="cloneTranscript52");
   var compare=(Button)BeoTheme.Walk(f).Single(c=>c.Name=="cloneCompare52");
   Check(mode.SelectedIndex==0&&mode.Items.Count==2,"Qwen defaults to explicit reference plus transcript conditioning");
   Check(transcript.MaxLength==1000&&compare.Text.Contains("SO SÁNH"),"Native clone UI has bounded transcript and comparison");
   mode.SelectedIndex=1;Check(!transcript.Enabled,"Audio-only mode does not silently use stale transcript");
   mode.SelectedIndex=0;Check(transcript.Enabled,"Exact reference text is restored when returning to fidelity mode");
   var backend=mode.Parent.Controls.OfType<ComboBox>().First(c=>c.Items.Cast<object>().Any(i=>i.ToString().Contains("Chatterbox")));
   backend.SelectedIndex=2;Check(!mode.Enabled&&!transcript.Enabled,"VieNeu path is unaffected");
   backend.SelectedIndex=1;Check(!mode.Enabled&&!transcript.Enabled,"Chatterbox does not accept ignored Qwen options");
   backend.SelectedIndex=0;Check(mode.Enabled&&transcript.Enabled,"Switch back to Qwen restores selected mode");
  }catch(Exception ex){failure=ex;}finally{f.Close();}};
  Application.Run(f);if(failure!=null)throw failure;
 }
}
