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
   string mode=args[0],label=args[0];bool warm=mode.StartsWith("warm");if(warm)mode=mode.Substring(4);int n=Int32.Parse(args[1]);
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
   bool vv=mode.StartsWith("vv"),mls=mode.StartsWith("mls"),tom=mode.StartsWith("tom");bool jp=mode.StartsWith("jp")||vv,fr=mode.StartsWith("fr")||mls||tom;int primary=vv?900:mls?516:tom?650:jp?41:fr?30:(mode=="logansrt"||mode=="logannormsrt")?123535:mode=="liamsrt"?15:mode=="mix"||mode=="mixsrt"?123670:11;bool txt=!mode.EndsWith("srt"),pair=mode=="pair";int files=mode=="batch"?10:1;
   double elapsed=0,audio=0,prepareSeconds=0;int cues=0,words=0;
   for(int f=0;f<files;f++){
    var lines=new StringBuilder();
    for(int i=0;i<n;i++){
     if(!txt){int slot=(mls||tom||vv)&&n>1?12:6;lines.AppendLine((i+1).ToString()).AppendLine(TimeSpan.FromSeconds(i*slot).ToString(@"hh\:mm\:ss")+",000 --> "+TimeSpan.FromSeconds(i*slot+slot-1).ToString(@"hh\:mm\:ss")+",500");}
     lines.AppendLine((pair?(i%2==0?"[A] ":"[B] "):"")+(jp?(new[]{"今日は東京でコーヒーを飲みました。","明日は友達と京都に行きます。","彼は古い手紙を見つけました。","駅の近くに店があります。","山の上から海が見えます。","昨日は雨が降りました。","犬と公園を散歩します。","彼女は本を読みました。","朝早く家を出ました。","電車で町に行きました。","窓から星が見えました。","新しい靴を買いました。"}[i%12]):fr?(new[]{"Bonjour, je suis arrivé à Paris ce matin.","Nous allons visiter le musée cet après-midi.","Le garçon a trouvé une vieille lettre.","Elle travaille près de la gare.","Nous avons vu les montagnes.","Le vent souffle dans les arbres.","Il a acheté un livre ancien.","La maison était au bord de la mer.","Le train traverse la rivière.","Il a laissé la porte ouverte.","Les enfants jouent dans le jardin.","Une lumière brillait dans la nuit."}[i%12]):Sentence(i+n*f))).AppendLine();
    }
    string path=Path.Combine(dir,"input"+f+(txt?".txt":".srt"));if(mode=="logansrt"||mode=="liamsrt"||mode=="logannormsrt")File.Copy(args[2],path);else File.WriteAllText(path,lines.ToString(),new UTF8Encoding(false));
    var job=BatchJob.Load(path);words+=job.Cues.Sum(c=>c.Words);var opt=new RenderOptions{Prose=txt,Locked=!txt,WorkflowMode=1,Breathing=BreathMode.None,Punctuation=PunctuationMode.Auto,NormalizeLoudness=mode=="liamsrt"||mode=="logannormsrt",TwoVoices=pair,VoiceAKey=(jp?"JP:":fr?"FR:":"K:")+primary,VoiceBKey="K:4",ReportContext=new VoiceReportContext{SourcePath=path},CheckpointRoot=Path.Combine(dir,"scratch"+f)};
    using(var e=pair?(KokoroEngine)new TwoVoiceEngine(Voice(11),Voice(4),"K:11","K:4",job.Cues):Voice(primary)){
     if(jp||fr){e.Kind=jp?(EngineKind)9:(EngineKind)8;e.VoiceName=jp?"Kumo":"Siwis";}
     if(warm){
      var prep=Stopwatch.StartNew();
      if(vv){
       var meth=typeof(Narration419).GetMethod("Prepare");
       Check(meth!=null&&(bool)meth.Invoke(null,new object[]{e}),"voicevox preload");
       var init=typeof(Narration419).GetMethod("Initialized");
       Check(init!=null&&(bool)init.Invoke(null,new object[]{e}),"voicevox style initialized");
      }else Check(KokoroSession.Prepare(e,"voices.bin")&&Counter("Requests")==0,"Kokoro preload");
      prepareSeconds+=prep.Elapsed.TotalSeconds;
     }
     var sw=Stopwatch.StartNew();
     var r=WorkflowRunner.Run(job.Cues,e,opt,Path.Combine(dir,"out"+f+".wav"),1,null,(p,m)=>{});
     sw.Stop();elapsed+=sw.Elapsed.TotalSeconds;
     if(r.Error!=null)throw r.Error;
     Check(r.Rendered&&r.Status=="FINAL_VERIFIED"&&r.Bundle.Reports.Length==1,"render "+r.Status);
     var outCues=Scripts.ParseSrt(File.ReadAllText(r.Bundle.Srt));
     Check(outCues.Select(x=>x.Text).SequenceEqual(job.Cues.Select(x=>x.Text)),"changed words");
     if(!txt)Check(outCues.Zip(job.Cues,(a,b)=>a.Start==b.Start&&a.End==b.End).All(x=>x),"timecodes");
     if(mode=="liamsrt"||mode=="logannormsrt")Console.WriteLine(opt.Performance.Describe());
     var wav=Wave.Read(r.Bundle.Wave);audio+=wav.Duration;cues+=job.Cues.Count;
     Check(wav.Samples.Any(v=>Math.Abs((int)v)>100),"silent audio");
    }
   }
   Console.WriteLine("BENCH "+version+" "+label+" "+n+" files="+files+" cues="+cues+" words="+words+" sec="+elapsed.ToString("F3")+" audio="+audio.ToString("F2")+" loads="+Counter("Starts")+" pcm="+Counter("Requests")+" prep="+prepareSeconds.ToString("F3"));
   if(!vv)Check(Counter("Starts")==1&&Counter("Requests")>=n*files,"persistent session not used");
   return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
 }
}

