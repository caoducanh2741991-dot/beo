using System;using System.Linq;using System.IO;using V15Voice;
class NarrateTest {
 static int Main(string[] args){try{Test(args);return 0;}catch(Exception ex){Console.WriteLine(ex);return 1;}}
 static void Test(string[] args){bool tom=args.Contains("tom");bool vv=args.Contains("vv");
  string root=AppDomain.CurrentDomain.BaseDirectory;
  if(tom){Console.WriteLine("Installing Tom");Narration419.InstallTom(root);Console.WriteLine("Installed Tom");}var c=new VoiceCatalog(Path.Combine(root,"voice_profiles.tsv"),Path.Combine(root,"notes"));Narration419.Add(c,root);
  int count=0;
  foreach(var p in c.All.Where(p=>p.Key.StartsWith("VV:")==vv&&p.Key.StartsWith("TOM:")==tom&&(p.Kind==EngineKind.French||p.Kind==EngineKind.Japanese))){
   using(var e=new KokoroEngine{Root=root,Speaker=p.Speaker,Kind=p.Kind,VoiceName=p.Name,DeviceMode="cpu",Threads=2}){
    string file=Path.Combine(Environment.GetEnvironmentVariable("BEO_SHOTS"),p.Key.Replace(":","_")+".wav");
    Console.WriteLine("Testing "+p.Key);var w=e.Generate(p.Kind==EngineKind.French?"Ce matin, un homme a trouvé une vieille lettre dans la maison de son père.":"その朝、男は父の家で古い手紙を見つけました。",1,file);
    Console.WriteLine("NARRATOR "+p.Key+" "+w.Duration);
    if(w.Rate!=24000||w.Duration<1.6||w.Duration>15||!w.Samples.Any(x=>Math.Abs((int)x)>300))throw new Exception("Invalid audio");count++;
   }
  }
  if(count!=(tom?1:vv?3:15))throw new Exception("Wrong count "+count);
 }
}
