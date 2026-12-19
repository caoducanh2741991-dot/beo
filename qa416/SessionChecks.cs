using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using V15Voice;
public class SessionChecks {
 static readonly string root=AppDomain.CurrentDomain.BaseDirectory;
 static readonly string file=Path.Combine(root,"test-output.wav");
 static void Verify(bool pass,string what){if(!pass)throw new Exception(what);Console.WriteLine("PASS "+what);}
 static KokoroEngine Adam(){return new KokoroEngine{Root=root,Kind=EngineKind.Kokoro,Speaker=11,DeviceMode="cpu",Threads=2};}
 static void Speech(KokoroEngine e,string text){
  var w=e.Generate(text,1,file);
  Verify(w.Samples.Any(x=>Math.Abs((int)x)>200)&&w.Duration>.3,"Non-empty speech");
 }
 public static void Main(){
  using(var e=Adam()){
   KokoroSession.Enabled=false;Speech(e,"Using the original path.");
   Verify(KokoroSession.Starts==0,"Compatibility switch retains the old path");
   KokoroSession.Enabled=true;Verify(KokoroSession.Prepare(e,"voices.bin")&&KokoroSession.Starts==1&&KokoroSession.Requests==0,"Preload without generating audio");Speech(e,"The living room was dark.");
   Verify(KokoroSession.Requests==1&&KokoroSession.MemoryMb()>0,"Warm inference process is active");
   e.Speaker=4;Speech(e,"The front door was open.");
   Verify(KokoroSession.Starts==1&&KokoroSession.Requests==2,"Changing speaker reuses the loaded model");
   e.Threads=1;Speech(e,"There was a note by the window.");
   Verify(KokoroSession.Starts==2,"Rebuild after a CPU configuration change");
   KokoroSession.Reset();
   Verify(KokoroSession.MemoryMb()==0,"Manual release");
   var run=Task.Run(()=>{try{e.Generate(String.Join(" ",Enumerable.Repeat("Please stop this sentence.",12)),1,file);return false;}catch(OperationCanceledException){return true;}});
   for(int i=0;i<80&&KokoroSession.Starts<3;i++)Thread.Sleep(50);
   e.Cancel();
   Verify(run.Wait(7000)&&run.Result,"Stop during generation interrupts the child");
  }
  using(var e=Adam()){
   Speech(e,"Ready to start again.");
   Verify(KokoroSession.Requests==4,"Worker recovered after cancellation");
   var timeout=Stopwatch.StartNew();
   while(KokoroSession.MemoryMb()>0&&timeout.Elapsed.TotalSeconds<105)Thread.Sleep(1000);
   Verify(timeout.Elapsed.TotalSeconds>=88&&KokoroSession.MemoryMb()==0,"Automatic release after idle timeout");
  }
 }
}
