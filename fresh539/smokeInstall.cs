using System;
using System.Linq;
using System.IO;
using V15Voice;
class SmokeInstall {
 [STAThread]static int Main(string[] a){
  try{
   var root=AppDomain.CurrentDomain.BaseDirectory;
   BeoStorage.Cache537.Configure();
   var data=BeoStorage.Cache537.Home;
   if(!BeoStorage.Cache537.ValidHome(data)||!data.StartsWith(a[0],StringComparison.OrdinalIgnoreCase))throw new Exception("data "+data);
   var c=new VoiceCatalog(Path.Combine(root,"voice_profiles.tsv"),Path.Combine(data,"notes"));
   Mix417.Load(c,root,data);Intl418.Add(c,root);Narration419.Add(c,root);
   var logan=c.All.First(x=>x.Name.Contains("Logan"));
   Console.WriteLine("PASS catalog "+c.All.Count()+" Logan "+logan.Speaker+" "+data);
   using(var f=new MainForm()){
    var t=(System.Windows.Forms.TabControl)typeof(MainForm).GetField("tabs",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(f);
    if(!t.TabPages.ContainsKey("auto536")||!t.TabPages.ContainsKey("dubbing53"))throw new Exception("tabs");
   }
   Console.WriteLine("PASS main form");
   foreach(var k in new[]{EngineKind.Kokoro,EngineKind.LibriTTS,EngineKind.Kitten,EngineKind.Piper}){
    var p=k==EngineKind.Kokoro?logan:c.All.First(x=>x.Kind==k);
    using(var e=new KokoroEngine{Root=root,Speaker=p.Speaker,Kind=p.Kind,ModelFolder=p.ModelFolder,VoiceName=p.Name,Threads=2,DeviceMode="cpu"}){
     e.CheckFiles();var w=e.Generate("The new installation can read its first sentence offline.",1,Path.Combine(data,"test_"+k+".wav"));
     if(w.Duration<.7||!w.Samples.Any(x=>Math.Abs((int)x)>100))throw new Exception("no audio");
     Console.WriteLine("PASS speech "+p.Name+" "+w.Duration);
    }
   }
   return 0;
  }catch(Exception e){Console.Error.WriteLine(e);return 1;}
 }
}
