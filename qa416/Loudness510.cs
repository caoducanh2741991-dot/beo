using System;using System.IO;using System.Diagnostics;using System.Globalization;using V15Voice;
public static class Loudness510 {
 static void Check(bool pass,string msg){if(!pass)throw new Exception(msg);}
 static string N(double x){return x.ToString("F3",CultureInfo.InvariantCulture);}
 public static int Main(string[] a){
  try{
   string root=AppDomain.CurrentDomain.BaseDirectory,input=a[0],output=a[1];
   var frames=FinalAudio.PcmFrames(input);
   double target=Double.Parse(a[2],CultureInfo.InvariantCulture);
   var perf=new RenderPerformance();var clock=Stopwatch.StartNew();
   using(perf.Activate())FinalAudio.Normalize(root,input,output,frames,target,()=>false,null);
   clock.Stop();
   Check(FinalAudio.PcmFrames(output)==frames,"PCM frame count");
   var s=FinalAudio.Measure(root,output,()=>false,120000,target);
   Console.WriteLine("LOUDNESS_RESULT "+N(clock.Elapsed.TotalSeconds)+" "+N(s.Integrated)+" "+N(s.TruePeak)+" "+N(s.Range));
   Console.WriteLine(perf.Describe());
   if(a.Length>3){
    string bad=output+".cancel.wav";
    bool stopped=false;try{FinalAudio.Normalize(root,input,bad,frames,target,()=>true,null);}catch(OperationCanceledException){stopped=true;}
    Check(stopped&&!File.Exists(bad),"cancel before probe");
    int polls=0;stopped=false;
    try{FinalAudio.Normalize(root,input,bad,frames,target,()=>++polls>4,null);}catch(OperationCanceledException){stopped=true;}
    Check(stopped&&!File.Exists(bad),"cancel during processing");
    byte[] marker={4,1,13};
    File.WriteAllBytes(bad,marker);
    bool refused=false;try{FinalAudio.Normalize(root,input,bad,frames,target,()=>false,null);}catch(IOException){refused=true;}
    Check(refused&&File.ReadAllBytes(bad)[2]==13,"existing file must survive");
    File.Delete(bad);
    Console.WriteLine("PASS cancellation and existing output");
   }
   return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
 }
}
