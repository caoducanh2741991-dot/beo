using System;using System.Diagnostics;using System.IO;using System.Linq;using V15Voice;
class Probe4112{
 static void Main(){
  string root=AppDomain.CurrentDomain.BaseDirectory;
  using(var e=new KokoroEngine{Root=root,Kind=EngineKind.Kokoro,Speaker=11,DeviceMode="cpu",Threads=2}){
   var times=new double[4];double[] durations=new double[4];int i=0;
   foreach(string sentence in new[]{"Emma found the old paper maps near the river today.","Lucas packed the old paper maps near the river today.","Grace saw the old paper maps near the river today.","Jack moved the old paper maps near the river today."}){
    var sw=Stopwatch.StartNew();var w=e.Generate(sentence,1,Path.Combine(root,"probe"+i+".wav"));
    times[i]=sw.Elapsed.TotalSeconds;durations[i]=w.Duration;
    if(w.Rate!=24000||w.Duration<.5||!w.Samples.Any(v=>Math.Abs((int)v)>100))throw new Exception("invalid wave");
    i++;
   }
   if(KokoroSession.Starts!=1||KokoroSession.Requests!=4)throw new Exception("fallback");
   Console.WriteLine("PROBE "+(Environment.GetEnvironmentVariable("BEO_TEST_GRAPH4112")??"default")+" "+String.Join(",",times.Select(t=>t.ToString("F3")))+" dur="+String.Join(",",durations.Select(t=>t.ToString("F3"))));
  }
 }
}
