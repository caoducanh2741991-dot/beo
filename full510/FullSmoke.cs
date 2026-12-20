using System;
using System.Linq;
using System.IO;
using V15Voice;
class FullSmoke {
 static void Check(bool b,string s){if(!b)throw new Exception(s);Console.WriteLine("PASS "+s);}
 static int Main(string[] args){
  try{
   string root=AppDomain.CurrentDomain.BaseDirectory,proof=args[0];
   Directory.CreateDirectory(proof);
   Check(typeof(KokoroEngine).Assembly.GetName().Version.ToString()=="5.1.0.0","exact 5.1 assembly");
   var c=new VoiceCatalog(Path.Combine(root,"voice_profiles.tsv"),Path.Combine(proof,"notes"));
   Mix417.Load(c,root,proof);Intl418.Add(c,root);Narration419.Add(c,root);
   Check(c.All.Count(x=>x.Kind==EngineKind.Kokoro)==54,"54 Kokoro selections");
   Check(c.All.Count(x=>x.Kind==EngineKind.LibriTTS)==20,"20 LibriTTS");
   Check(c.All.Count(x=>x.Kind==EngineKind.Kitten)==8,"8 Kitten");
   Check(c.All.Count(x=>x.Kind==EngineKind.Piper)==2,"John and Kristin");
   Check(VoicevoxHost.Installed,"offline VOICEVOX recognized");
   Check(KokoroSession.GpuAvailable(root),"complete GPU ONNX pack recognized");
   foreach(var k in new[]{EngineKind.LibriTTS,EngineKind.Kitten,EngineKind.Piper}){
    int count=0;
    foreach(var p in c.All.Where(p=>p.Kind==k).Take(k==EngineKind.LibriTTS?2:k==EngineKind.Kitten?2:2)){
     using(var e=new KokoroEngine{Root=root,Speaker=p.Speaker,Kind=p.Kind,ModelFolder=p.ModelFolder,VoiceName=p.Name,Threads=2,DeviceMode="cpu"}){
      e.CheckFiles();
      var w=e.Generate("At sunrise, the village was still quiet.",1,Path.Combine(proof,k+"_"+count+".wav"));
      // Piper VITS (John/Kristin and LibriTTS-R) emits its native 22050 Hz;
      // Kitten Mini emits 24000 Hz. The renderer subsequently normalizes to 24 kHz.
      int expectedRate=k==EngineKind.Kitten?24000:22050;
      Console.WriteLine("VOICE "+p.Name+" rate="+w.Rate+" duration="+w.Duration);
      Check(w.Rate==expectedRate&&w.Duration>.7&&w.Duration<15&&w.Samples.Any(x=>Math.Abs((int)x)>100),"actual CPU "+p.Name);
      var normalized=w.Resample(24000);
      Check(normalized.Rate==24000&&Math.Abs(normalized.Duration-w.Duration)<.001,"native rate resamples without timing drift");
      count++;
     }
    }
    Check(count==2,"two "+k+" voices");
   }
   using(var e=new KokoroEngine{Root=root,Speaker=15,Threads=2,DeviceMode="auto"}){
    var w=e.Generate("The new installation can read its first sentence offline.",1,Path.Combine(proof,"auto.wav"));
    Check(w.Duration>.5&&e.DeviceInfo.StartsWith("CPU"),"Auto on CPU-only runner");
   }
   return 0;
  }catch(Exception e){Console.Error.WriteLine(e);return 1;}
 }
}
