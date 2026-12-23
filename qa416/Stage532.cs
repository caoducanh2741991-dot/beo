using System;
using System.IO;
using System.Linq;
using V15Voice;
public static class Stage532{
 public static void Main(string[] args){
  var root=args[0];var stage=args[1];var original=File.ReadAllText(args[2]);
  var cues=Dubbing53.Plan(Dubbing53.ReadSrt(original,60),true);
  using(var e=new KokoroEngine{Root=root,Speaker=Mix417.Code(15,11,65),DeviceMode="cpu",Threads=2,BypassAudioCache=true}){
   Dubbing53.Stage532(cues,e,stage,Path.Combine(root,"cache532"),true,(p,m)=>Console.WriteLine(m));
  }
  if(!File.Exists(Path.Combine(stage,"plan.srt"))||!File.Exists(Path.Combine(stage,"1.wav")))throw new IOException("Missing speech");
  Console.WriteLine("PASS Windows native Logan Mix US "+Mix417.Formula(Mix417.Code(15,11,65)));
 }
}
