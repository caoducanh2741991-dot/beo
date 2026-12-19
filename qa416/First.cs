using System;using System.IO;using System.Text;using System.Linq;using System.Diagnostics;using V15Voice;
public static class First {
 static string Root=AppDomain.CurrentDomain.BaseDirectory;
 static string version=typeof(KokoroEngine).Assembly.GetName().Version.ToString();
 static int Counter(string name){var t=typeof(KokoroEngine).Assembly.GetType("V15Voice.KokoroSession");return t==null?0:(int)t.GetField(name).GetValue(null);}
 static KokoroEngine Voice(int id){return new KokoroEngine{Root=Root,Kind=EngineKind.Kokoro,Speaker=id,VoiceName=id==11?"Adam":"Jessica",Threads=2,DeviceMode="cpu"};}
 static void Check(bool ok,string what){if(!ok)throw new Exception(what);}
 static string Sentence(int i){
  string[] names={"Emma","Lucas","Grace","Jack","Henry","Anna","Michael","James","Daniel","David","Ella","Julia","Thomas","Hannah","Ryan","Lily","Oliver","Robert","Lucy","Mary"};
  string[] verbs={"found","packed","saw","moved","bought","kept","sold","brought","carried","left","noticed","collected","saved","hid","returned"};
  return names[i%20]+" "+verbs[(i/20)%15]+" the old paper maps near the river today.";
 }
 public static int Main(string[] args){
  try{
   string mode=args[0];int n=Int32.Parse(args[1]);
   string dir=Path.Combine(Root,"runs",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
   if(mode=="soak"){
    var clock=Stopwatch.StartNew();int k=0;
    using(var e=Voice(11))while(clock.Elapsed.TotalSeconds<n){
     var wave=e.Generate(Sentence(k)+" Test "+k+".",1,Path.Combine(dir,"tmp.wav"));
     Check(wave.Duration>.5&&wave.Samples.Any(v=>Math.Abs((int)v)>100),"silent");k++;
     if(k%100==0)Console.WriteLine("SOAK "+k+" "+clock.Elapsed+" starts="+Counter("Starts"));
    }
    Check(Counter("Starts")==1&&Counter("Requests")==k,"worker drift");
    Console.WriteLine("RESULT soak "+clock.Elapsed+" requests="+k);return 0;
   }
   bool jp=mode.StartsWith("jp"),fr=mode.StartsWith("fr");int primary=jp?41:fr?30:mode=="mix"||mode=="mixsrt"?123670:11;bool txt=!mode.EndsWith("srt"),pair=mode=="pair";int files=mode=="batch"?10:1;
   double elapsed=0,audio=0;int cues=0,words=0;
   for(int f=0;f<files;f++){
    var lines=new StringBuilder();
    for(int i=0;i<n;i++){
     if(!txt)lines.AppendLine((i+1).ToString()).AppendLine(TimeSpan.FromSeconds(i*6).ToString(@"hh\:mm\:ss")+",000 --> "+TimeSpan.FromSeconds(i*6+5).ToString(@"hh\:mm\:ss")+",500");
     lines.AppendLine((pair?(i%2==0?"[A] ":"[B] "):"")+(jp?(i==0?"今日は東京でコーヒーを飲みました。":"明日は友達と京都に行きます。"):fr?(i==0?"Bonjour, je suis arrivé à Paris ce matin.":"Nous allons visiter le musée cet après-midi."):Sentence(i+n*f))).AppendLine();
    }
    string path=Path.Combine(dir,"input"+f+(txt?".txt":".srt"));File.WriteAllText(path,lines.ToString(),new UTF8Encoding(false));
    var job=BatchJob.Load(path);words+=job.Cues.Sum(c=>c.Words);var opt=new RenderOptions{Prose=txt,Locked=!txt,WorkflowMode=1,Breathing=BreathMode.None,Punctuation=PunctuationMode.Auto,TwoVoices=pair,VoiceAKey=(jp?"JP:":fr?"FR:":"K:")+primary,VoiceBKey="K:4",ReportContext=new VoiceReportContext{SourcePath=path},CheckpointRoot=Path.Combine(dir,"scratch"+f)};
    var sw=Stopwatch.StartNew();
    using(var e=pair?(KokoroEngine)new TwoVoiceEngine(Voice(11),Voice(4),"K:11","K:4",job.Cues):Voice(primary)){
     if(jp||fr){e.Kind=jp?EngineKind.Japanese:EngineKind.French;e.VoiceName=jp?"Kumo":"Siwis";}
     var r=WorkflowRunner.Run(job.Cues,e,opt,Path.Combine(dir,"out"+f+".wav"),1,null,(p,m)=>{});
     sw.Stop();elapsed+=sw.Elapsed.TotalSeconds;
     if(r.Error!=null)throw r.Error;
     Check(r.Rendered&&r.Status=="FINAL_VERIFIED"&&r.Bundle.Reports.Length==1,"render "+r.Status);
     var outCues=Scripts.ParseSrt(File.ReadAllText(r.Bundle.Srt));
     Check(outCues.Select(x=>x.Text).SequenceEqual(job.Cues.Select(x=>x.Text)),"changed words");
     if(!txt)Check(outCues.Zip(job.Cues,(a,b)=>a.Start==b.Start&&a.End==b.End).All(x=>x),"timecodes");
     var wav=Wave.Read(r.Bundle.Wave);audio+=wav.Duration;cues+=job.Cues.Count;
     Check(wav.Samples.Any(v=>Math.Abs((int)v)>100),"silent audio");
    }
   }
   Console.WriteLine("BENCH "+version+" "+mode+" "+n+" files="+files+" cues="+cues+" words="+words+" sec="+elapsed.ToString("F3")+" audio="+audio.ToString("F2")+" loads="+Counter("Starts")+" pcm="+Counter("Requests"));
   if(version.StartsWith("4.1.7")||version.StartsWith("4.1.8"))Check(Counter("Starts")==1&&Counter("Requests")>=n*files,"persistent session not used");
   return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
 }
}
