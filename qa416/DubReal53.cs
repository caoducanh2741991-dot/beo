using System;
using System.IO;
using System.Linq;
using V15Voice;
public static class DubReal53{
 static void Check(bool b,string m){if(!b)throw new Exception(m);}
 public static void Main(string[] args){
  if(args[0]=="bootstrap"){Dubbing53.Bootstrap(args[1],()=>false,(p,m)=>Console.WriteLine(m));return;}
  string root=args[1],work=args[2],file=args[3];var d=Dubbing53.LoadPrepared(work);
  var cues=Dubbing53.ReadSrt(File.ReadAllText(Path.Combine(work,"translated.srt")),d.info.duration);
  using(var e=new KokoroEngine{Root=root,Speaker=15,DeviceMode="cpu",Threads=2,BypassAudioCache=true}){
   Dubbing53.Render(cues,d.info.duration,e,file,Path.Combine(work,"cue-cache"),args.Length<5||args[4]!="cache",(p,m)=>Console.WriteLine(m));
  }
  var w=Wave.Read(file);Check(w.Rate==24000&&Math.Abs(w.Duration-d.info.duration)<1.0/24000,"full video duration");
  foreach(var c in cues){int a=(int)Math.Round(c.Start*24000),b=(int)Math.Round(c.End*24000);Check(w.Samples.Skip(a).Take(b-a).Any(x=>Math.Abs((int)x)>100),"spoken cue "+c.Id);}
  Console.WriteLine("PASS real Kokoro CPU locked full duration");
 }
}
