using System;using System.Diagnostics;using System.IO;using System.Linq;using V15Voice;
public class Bench {
 public static void Main(){
  string root=AppDomain.CurrentDomain.BaseDirectory;
  var ar=new SpeechArchive(Path.Combine(root,"benchmark"));
  using(var e=new KokoroEngine{Root=root,Speaker=11,Kind=EngineKind.Kokoro,VoiceName="Adam",DeviceMode="cpu"}){
   var original=new Wave{Rate=24000,Samples=Enumerable.Range(0,96000).Select(i=>(short)(i%2000)).ToArray()};
   for(int i=0;i<4;i++)ar.Put(e,"Cue "+i,1,original);
   var times=new long[5];
   for(int j=0;j<5;j++){
    var watch=Stopwatch.StartNew();
    for(int i=0;i<400;i++){
     var w=ar.Get(e,"Cue "+(i%4),1);
     if(w==null||w.Samples.Length!=96000||w.Samples[9]!=9)throw new Exception("cache isolation");
     w.Samples[9]=99;
    }
    times[j]=watch.ElapsedMilliseconds;
   }
   Console.WriteLine("BENCH "+typeof(KokoroEngine).Assembly.GetName().Version+" ms "+String.Join(",",times)+" median="+times.OrderBy(t=>t).ElementAt(2));
   original.Samples[9]=83;ar.Put(e,"Cue 0",1,original);
   if(ar.Get(e,"Cue 0",1).Samples[9]!=83||ar.Get(e,"Cue 0",1.1)!=null)throw new Exception("stale");
   ar.Refresh=true;if(ar.Get(e,"Cue 0",1)!=null)throw new Exception("refresh");
   Console.WriteLine("PASS cache invalidation, isolation, refresh");
  }
 }
}
