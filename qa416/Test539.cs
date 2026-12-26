using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using V15Voice;
using BeoStorage;
class Test539 {
 static string H;
 static string F(string name,int days=0,string contents="abc"){
  string file=Path.Combine(H,name);Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllText(file,contents);
  File.SetLastWriteTimeUtc(file,DateTime.UtcNow.AddDays(-days));return file;
 }
 static void Ok(bool ok,string label){if(!ok)throw new Exception(label);Console.WriteLine("PASS "+label);}
 static void Main(){
  H=Cache537.Home=Path.Combine(@"D:\BEO_DATA","test539-"+Guid.NewGuid().ToString("N"));
  string hash=new string('a',64),id=new string('1',32);
  string old=F(@"text_audio\"+hash+".wav",45),week=F(@"text_audio\"+new string('b',64)+".wav",9),fresh=F(@"text_audio\"+new string('c',64)+".wav",1);
  string[] keep={F(@"text_audio\user.wav",60),F(@"text_audio\"+new string('e',64)+".wav",41),F(@"text_audio\"+new string('e',64)+".wav.previous",42),F(@"reports\log.txt",90),F(@"dubbing\models\model.bin",75),F(@"dubbing\jobs535\"+id+@"\draft.srt",42),F(@"dubbing\jobs535\"+id+@"\output.mp4",42),F(@"audio-repair\123.wav",60),F(@"voicevox\data.bin",77),F(@"queue.xml",99,"<jobs/>")};
  string stage=@"stage-checkpoints\locked-cues\"+hash+@"\";
  string c=F(stage+"cue.xml",44),w=F(stage+id+".wav",1);
  string ext=F(@"outside\"+id+".wav",54);
  var cmd=new ProcessStartInfo("cmd.exe","/c mklink /J "+Path.Combine(H,"stage-checkpoints",new string('b',64))+" "+Path.Combine(H,"outside")){UseShellExecute=false};
  using(var p=Process.Start(cmd)){p.WaitForExit();if(p.ExitCode!=0)throw new Exception("junction");}
  string q=F(@"dubbing\jobs535\"+id+@"\cue-cache\"+hash+".wav",42);
  var p1=Cleanup539.Scan(2,false);Ok(File.Exists(old)&&p1.Items.Any(i=>i.FilePath==old),"preview is read only");
  Cleanup539.Clean(p1,false);Ok(!File.Exists(old)&&!File.Exists(q)&&File.Exists(week)&&File.Exists(fresh)&&File.Exists(c)&&File.Exists(w),"calendar month + keep mixed-age checkpoint");
  var p2=Cleanup539.Scan(1,false);Cleanup539.Clean(p2,false);Ok(!File.Exists(week)&&File.Exists(fresh),"7 days");
  var p3=Cleanup539.Scan(0,false);F("prose_project.xml",0,"<prose><cue voiceLock='locked'/></prose>");Cleanup539.Clean(p3,false);
  Ok(File.Exists(fresh)&&!File.Exists(w)&&!File.Exists(c)&&File.Exists(ext),"recheck saved lock + clear checkpoints + skip junction");
  F("prose_project.xml",0,"<prose/>");
  var p4=Cleanup539.Scan(0,false);File.AppendAllText(fresh,"xxx");Cleanup539.Clean(p4,false);Ok(File.Exists(fresh),"changed file preserved");
  using(var l=File.Open(fresh,FileMode.Open,FileAccess.Read,FileShare.None)){Cleanup539.Clean(Cleanup539.Scan(0,false),false);Ok(File.Exists(fresh),"busy file preserved");}
  Cleanup539.Startup();Ok(File.Exists(fresh),"default automatic mode off");
  F("cache539.xml",0,"<cleanup auto='0'/>");Cleanup539.Startup();Ok(!File.Exists(fresh)&&keep.All(File.Exists),"auto cleanup keeps user data and models");
  F(@"text_audio\"+hash+".wav",40);Cleanup539.Startup();Ok(File.Exists(old),"one automatic run per day");
  F("queue.xml",0,"<broken");Ok(Cleanup539.Scan(0,false).Protected,"unreadable project protected");
 }
}
