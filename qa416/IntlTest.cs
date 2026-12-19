using System;using System.IO;using System.Linq;using System.Windows.Forms;using System.Reflection;using V15Voice;
class IntlTest {
 [STAThread] static void Main(){
  string root=AppDomain.CurrentDomain.BaseDirectory;
  string jp="今日は東京でコーヒーを飲みました。",fr="Bonjour, je suis arrivé à Paris ce matin.";
  var c=new VoiceCatalog(Path.Combine(root,"voice_profiles.tsv"),Path.Combine(root,"notes"));Intl418.Add(c,root);
  int count=0;
  var dir=Environment.GetEnvironmentVariable("BEO_SHOTS");Directory.CreateDirectory(dir);
  foreach(var p in c.All.Where(x=>x.Speaker<100&&(x.Kind==EngineKind.French||x.Kind==EngineKind.Japanese))){
   using(var e=new KokoroEngine{Root=root,Kind=p.Kind,Speaker=p.Speaker,DeviceMode="cpu",Threads=2}){
    e.CheckFiles();
    var w=e.Generate(p.Kind==EngineKind.French?fr:jp,1,Path.Combine(dir,p.Name.Split(' ')[2]+".wav"));
    Console.WriteLine("VOICE "+p.Name+" "+w.Duration+" starts "+KokoroSession.Starts);
    if(w.Duration<1.2||w.Duration>12||!w.Samples.Any(x=>Math.Abs((int)x)>300))throw new Exception("bad audio");count++;
   }
  }
  if(count!=9||KokoroSession.Starts!=2||KokoroSession.Requests!=9)throw new Exception("incorrect worker count");
  using(var f=new MainForm()){
   f.Show();Application.DoEvents();
   foreach(int n in new[]{2,3,0}){
    var pick=(ComboBox)typeof(MainForm).GetField("languagePicker",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(f);
    pick.SelectedIndex=n;Application.DoEvents();
    var voice=(ComboBox)typeof(MainForm).GetField("voices",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(f);
    if(voice.Items.Count!=(n==2?16:n==3?11:54))throw new Exception("bad dropdown "+voice.Items.Count);
   }
   f.Close();
  }
  if(LongText.Parse("東京は晴れです。京都は雨です。").Count!=2)throw new Exception("Japanese segmentation");
  Console.WriteLine("PASS FR JP EN dropdown and fast synthesis");
 }
}
