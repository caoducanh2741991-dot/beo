using System;
using System.IO;
using System.Linq;
using V15Voice;
public static class Fit531 {
 static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
 public static void Main(string[] args){
  string root=args[0],cache=Path.Combine(root,"cue-test"),wav=Path.Combine(root,"adaptive.wav");
  var cues=Dubbing53.ReadSrt("1\n00:00:01,000 --> 00:00:03,600\nThe coffee was\n\n2\n00:00:03,600 --> 00:00:04,240\nhot.\n\n3\n00:00:06,000 --> 00:00:06,850\nHe went home.\n",9);
  var plan=Dubbing53.Plan(cues,true);
  Check(plan.Count==2&&plan[0].Text=="The coffee was hot."&&cues.Count==3&&cues[0].Text=="The coffee was","merge");
  Check(Dubbing53.Plan(cues,false).Count==3,"strict");
  using(var e=new KokoroEngine{Root=root,Speaker=Mix417.Code(15,11,65),DeviceMode="cpu",Threads=2,BypassAudioCache=true}){
   Dubbing53.Render(plan,9,e,wav,cache,false,(p,m)=>Console.WriteLine(m),true,true);
   Check(plan[1].End<=7.401,"gap cap");
   var w=Wave.Read(wav);
   Check(w.Rate==24000&&w.Samples.Length==9*24000,"duration");
   foreach(var c in plan)Check(w.Samples.Skip((int)(c.Start*24000)).Take((int)(c.Duration*24000)).Any(x=>Math.Abs((int)x)>100),"missing cue");
   Check(w.Samples.Skip(5*24000).Take(24000).All(x=>x==0),"gap");
   Console.WriteLine(File.ReadAllText(Path.Combine(root,"voice-timing.txt")));
   var too=Dubbing53.ReadSrt("1\n00:00:00,000 --> 00:00:00,200\nThis sentence must never be cut off when the available time is too short.\n",2);
   string bad=wav+".bad";
   try{Dubbing53.Render(too,2,e,bad,cache,false,(p,m)=>{},true,false);throw new Exception("truncated");}
   catch(IOException ex){Check(ex.Message.Contains("không vừa")&&!File.Exists(bad),"expected controlled stop");}
   Console.WriteLine("PASS Logan adaptive merge, gap, silence, no truncation");
  }
 }
}
