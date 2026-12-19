using System;using System.IO;using System.Linq;using System.Windows.Forms;using System.Reflection;using V15Voice;
class MixTest {
 static void Check(bool ok,string why){if(!ok)throw new Exception(why);Console.WriteLine("PASS "+why);}
 static string root=AppDomain.CurrentDomain.BaseDirectory;
 static VoiceCatalog Read(string dir){
  var c=new VoiceCatalog(Path.Combine(root,"voice_profiles.tsv"),Path.Combine(dir,"notes"));Mix417.Load(c,root,dir);return c;
 }
 [STAThread] static void Main(){
  string dir=Path.Combine(root,"mixcheck");var c=Read(dir);
  var voices=c.All.Where(p=>p.Kind==EngineKind.Kokoro).ToList();
  Check(voices.Count==54,"54 Kokoro voices");
  Check(voices.Count(p=>p.Speaker>=100000&&p.Gender=="Nam")==20,"20 male mixes");
  int id=Mix417.Code(11,16,65);
  Check(id==Mix417.Code(16,11,35),"symmetric weights");
  var custom=Mix417.Save(c,dir,id,"Test 65");
  Check(Read(dir).Get(custom.Key).Speaker==id,"saved mix restored");
  bool denied=false;try{Mix417.Save(c,dir,id,"duplicate");}catch(ArgumentException){denied=true;}Check(denied,"duplicate refused");
  int sid;string path=Path.Combine(root,"model",Mix417.Resolve(root,id,out sid));
  var bin=File.ReadAllBytes(path);
  for(int i=0;i<522240;i+=4){
   var expected=BitConverter.ToSingle(bin,11*522240+i)*.65f+BitConverter.ToSingle(bin,16*522240+i)*.35f;
   if(Math.Abs(expected-BitConverter.ToSingle(bin,sid*522240+i))>0.00001)throw new Exception("weights");
  }
  Console.WriteLine("PASS all 130560 blend values");
  Check(bin.Length==54*522240,"54 slots with custom voice");
  var keys=new System.Collections.Generic.HashSet<string>();
  using(var e=new KokoroEngine{Root=root,Threads=2,DeviceMode="cpu"}){
   foreach(var p in new[]{custom}.Concat(voices.Where(x=>x.Speaker>=20))){
    e.Speaker=p.Speaker;var wave=e.Generate("The river was quiet today.",1,Path.Combine(dir,"sample.wav"));
    if(wave.Duration<.45||!wave.Samples.Any(v=>Math.Abs((int)v)>300))throw new Exception("empty "+p.Name);
    using(var hash=System.Security.Cryptography.SHA256.Create())if(!keys.Add(Convert.ToBase64String(hash.ComputeHash(File.ReadAllBytes(Path.Combine(dir,"sample.wav"))))))throw new Exception("identical");
   }
   Check(keys.Count==35&&KokoroSession.Starts==2,"35 new and custom WAV files, two banks");
   KokoroSession.Enabled=false;e.Speaker=id;
   Check(e.Generate("We walked home.",1,Path.Combine(dir,"cli.wav")).Duration>.4,"Custom mix CLI fallback");
  }
 }
}
