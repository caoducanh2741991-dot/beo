using System;using System.Diagnostics;using System.IO;using System.Linq;using V15Voice;
class Probe4112{
 static void Main(string[] a){
  string root=AppDomain.CurrentDomain.BaseDirectory;
  int threads=Math.Min(Environment.ProcessorCount,Int32.Parse(a[0])),sid=Int32.Parse(a[1]);
  Console.WriteLine("HARDWARE cpus="+Environment.ProcessorCount+" model="+new FileInfo(Path.Combine(root,"model","model.onnx")).Length);
  using(var e=new KokoroEngine{Root=root,Kind=EngineKind.Kokoro,Speaker=sid,DeviceMode="cpu",Threads=threads}){
   var times=new double[3];double[] durations=new double[3];int i=0;
   foreach(string sentence in new[]{"Emma found the old paper maps near the river today.","Lucas packed the old paper maps near the river today.","Grace saw the old paper maps near the river today."}){
    var sw=Stopwatch.StartNew();var w=e.Generate(sentence,1,Path.Combine(root,"probe"+i+".wav"));
    times[i]=sw.Elapsed.TotalSeconds;durations[i]=w.Duration;
    if(w.Rate!=24000||w.Duration<.5||!w.Samples.Any(v=>Math.Abs((int)v)>100))throw new Exception("invalid wave");
    i++;
   }
   if(KokoroSession.Starts!=1||KokoroSession.Requests!=3)throw new Exception("fallback");
   Console.WriteLine("KOKORO_PROBE prepackOff="+Environment.GetEnvironmentVariable("BEO_TEST_PREPACK4112")+" threads="+threads+" sid="+sid+" sec="+String.Join(",",times.Select(t=>t.ToString("F3")))+" dur="+String.Join(",",durations.Select(t=>t.ToString("F3"))));
  }
 }
}
