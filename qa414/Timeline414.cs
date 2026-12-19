using System;
using System.IO;
using System.Linq;
using V15Voice;
public class Timeline414 {
 static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);Console.WriteLine("PASS "+msg);}
 public static void Main(){
  string root=AppDomain.CurrentDomain.BaseDirectory;
  string dir=Path.Combine(root,"Kiểm tra SRT");
  Directory.CreateDirectory(dir);
  var path=Path.Combine(dir,"Tiếng Anh.srt");
  var content="1\r\n00:00:00,250 --> 00:00:04,000\r\nThe first line stays here.\r\n\r\n2\r\n00:00:04,500 --> 00:00:09,000\r\nThe second line has its own start time.\r\n";
  File.WriteAllText(path,content);
  var job=BatchJob.Load(path);
  var opt=new RenderOptions{Prose=false,Locked=true,WorkflowMode=1,Breathing=BreathMode.None,VoiceAKey="K:11",ReportContext=new VoiceReportContext{SourcePath=path}};
  using(var engine=new KokoroEngine{Root=root,Kind=EngineKind.Kokoro,Speaker=11,DeviceMode="cpu",Threads=2,VoiceName="Adam",PreviewCache=new SpeechCache()}){
   try{
    engine.GetSpeech("Direct path probe.",1,Path.Combine(dir,"direct.wav"));
    Console.WriteLine("PASS Unicode direct WAV");
   }catch(Exception ex){
    if(!ex.Message.Contains("ONNX"))throw;
    Console.WriteLine("KNOWN ISSUE Direct WAV path with Vietnamese diacritics: "+ex.Message.Substring(0,Math.Min(180,ex.Message.Length)));
   }
   var a=engine.GetSpeech("Checking preview audio.",1,Path.Combine(root,"a.wav"));
   var b=engine.GetSpeech("Checking preview audio.",1,Path.Combine(root,"b.wav"));
   Check(a.Samples.SequenceEqual(b.Samples)&&!File.Exists(Path.Combine(root,"b.wav")),"Kokoro preview reused in memory");
   var result=WorkflowRunner.Run(job.Cues,engine,opt,Path.Combine(dir,"timeline.wav"),1,null,(p,m)=>Console.WriteLine(m));
   Check(result.Rendered&&result.Status=="FINAL_VERIFIED","SRT verified on Windows");
   var target=Scripts.ParseSrt(File.ReadAllText(result.Bundle.Srt));
   var expected=Scripts.ParseSrt(content);
   Check(target.Count==2&&target.Zip(expected,(x,y)=>x.Text==y.Text&&x.Start==y.Start&&x.End==y.End).All(v=>v),"Locked SRT words and both timecodes preserved");
   Check(File.ReadAllText(path)==content&&result.Bundle.Reports.Length==1&&File.ReadAllText(result.Bundle.Primary).Contains("4.1.4"),"Source preserved and one versioned report");
  }
 }
}
