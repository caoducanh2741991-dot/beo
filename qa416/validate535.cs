using System;
using System.IO;
using V15Voice;
class Tests535{
 static void Need(bool x){if(!x)throw new Exception("Test failed");}
 static void Main(){
  string root=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
  string old=Path.Combine(root,"old");
  Directory.CreateDirectory(old);
  var j=new DubJob53{Input=Path.Combine(root,"test.mp4"),Folder=old};
  File.Copy("test.mp4",j.Input);
  string sub="1\n00:00:00,000 --> 00:00:01,000\nTest line.";
  File.WriteAllText(Path.Combine(old,"draft.srt"),sub);
  File.WriteAllText(Path.Combine(old,"background.wav"),"old");
  Results535.Migrate(j,root);
  Need(j.Folder!=old&&File.ReadAllText(Path.Combine(j.Folder,"draft.srt"))==sub);
  string prev="";
  foreach(string state in new[]{"OK","OK","FAILED","CANCELLED"}){
   var r=new Results535(j);
   r.Start();r.Prepared=true;
   Need(r.Folder!=prev);prev=r.Folder;
   File.WriteAllText(Path.Combine(j.Folder,"background.wav"),"temporary");
   File.WriteAllText(Path.Combine(j.Folder,"source.srt"),sub);
   File.WriteAllText(Path.Combine(j.Folder,"translated.srt"),sub);
   File.WriteAllText(Path.Combine(j.Folder,"voice-timing.txt"),state=="OK"?"1\tOK\t0\t1\t0.91\t1.021":"1 TOO_LONG 0.123 test");
   if(state=="OK"){
    Directory.CreateDirectory(r.Folder);
    File.Copy(j.Input,r.Output);
    File.WriteAllText(r.Voice,"pcm");
    File.WriteAllText(Path.ChangeExtension(r.Voice,".srt"),sub);
    File.WriteAllText(Path.ChangeExtension(r.Voice,".captions.json"),"{}");
   }
   r.Save(state,state=="OK"?"":"Error");r.Clean();
   string log=File.ReadAllText(r.Report);
   Need(log.Contains("status="+state)&&log.Contains("Test line.")&&log.Contains(state=="OK"?"timing_ok=1":"flagged_too_long=1"));
   Need(Directory.GetFileSystemEntries(r.Folder).Length==(state=="OK"?2:1));
   Need(File.Exists(j.Input)&&File.Exists(Path.Combine(old,"background.wav"))&&!File.Exists(r.Voice)&&!File.Exists(Path.Combine(j.Folder,"background.wav")));
   Console.WriteLine("PASS export "+state+" entries="+Directory.GetFileSystemEntries(r.Folder).Length);
  }
 }
}
