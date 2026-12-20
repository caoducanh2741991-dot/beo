using System;
using System.IO;
using System.Linq;
using V15Voice;
public static class CloneQualityTests52 {
 static int n;
 static void Check(bool yes,string name){if(!yes)throw new Exception(name);Console.WriteLine("PASS "+name);n++;}
 static Wave Signal(int leading,int active,int trailing,int level){var a=new short[(leading+active+trailing)*24000];for(int i=leading*24000;i<(leading+active)*24000;i++)a[i]=(short)(level*Math.Sin(i*.04));return new Wave{Rate=24000,Samples=a};}
 public static void Main(string[] args){
  var clean=Signal(0,12,0,8000);var original=(short[])clean.Samples.Clone();var a=CloneQuality52.Review(clean);
  Check(a.Duration==12&&a.ActiveSeconds==12&&a.Warnings.Count==0,"Stable loud signal; no unsupported speaker similarity claim");
  Check(clean.Samples.SequenceEqual(original),"Review does not modify reference samples");
  a=CloneQuality52.Review(Signal(2,3,7,8000));Check(a.ActiveSeconds==3&&a.LeadingSilence==2&&a.TrailingSilence==7&&a.Warnings.Count>=3,"Long gaps and too little useful signal flagged");
  Check(CloneQuality52.Review(Signal(0,8,0,5)).Warnings.Count>0,"Near silence flagged");
  Check(CloneQuality52.Review(clean,false,0.2).Warnings.Any(x=>x.Contains("clipping")),"Pre-gain clipping risk flagged, not asserted");
  Check(CloneQuality52.Review(Signal(0,3,0,5000),true).Warnings.Count==0,"Short Vietnamese sample remains supported");
  Check(CloneQuality52.ReferenceText(EngineKind.Qwen,true,"  Exact words.  ")=="Exact words.","Full prompt uses exact text");
  Check(CloneQuality52.ReferenceText(EngineKind.Qwen,false,"Ignored.")==""&&CloneQuality52.ReferenceText(EngineKind.VieNeu,true,"Ignored.")==""&&CloneQuality52.ReferenceText(EngineKind.Chatterbox,true,"Ignored.")=="","Explicit audio-only and unaffected engines");
  bool reject=false;try{CloneQuality52.ReferenceText(EngineKind.Qwen,true,"  ");}catch(ArgumentException){reject=true;}Check(reject,"Full prompt does not silently downgrade");
  reject=false;try{CloneQuality52.ReferenceText(EngineKind.Qwen,true,new string('a',1001));}catch(ArgumentException){reject=true;}Check(reject,"Bound reference transcript");
  string tmp=Path.Combine(Path.GetTempPath(),"clone52_tests_"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(tmp);
  try{
   string state=Path.Combine(tmp,"state"),folder=Path.Combine(state,"user_voices");Directory.CreateDirectory(folder);
   string id=Guid.NewGuid().ToString("N"),path=Path.Combine(folder,id+".wav");clean.Write(path);
   var old=new VoiceProfile{Key="U:"+id,Name="Original voice",Kind=EngineKind.Qwen,Gender="Nam",ReferenceText="",Styles="Kể chuyện",Description="Old sample"};
   UserVoices.Save(state,old);
   var revised=new VoiceProfile{Key="U:"+Guid.NewGuid().ToString("N"),Name="Improved test",Kind=EngineKind.Qwen,Gender="Nam",ReferenceText="Exact reference transcript.",Styles="Kể chuyện",Description="New sample"};
   UserVoices.Save(state,revised);var entries=UserVoices.Load(state);
   Check(entries.Count==2&&entries.Single(x=>x.Key==old.Key).ReferenceText==""&&entries.Single(x=>x.Key==revised.Key).ReferenceText==revised.ReferenceText&&File.Exists(path),"New profile preserves old identity and audio-only behavior");
   if(args.Length>0){double peak=Double.NaN;string imported=Path.Combine(tmp,"imported.wav");var result=UserVoices.Import(args[0],path,imported,0,12,()=>false,false,v=>peak=v);
    Check(result.Duration>=11.9&&result.Rate==24000&&!Double.IsNaN(peak)&&File.Exists(imported),"Actual FFmpeg import reports pre-gain peak without changing old profile");
    Check(Wave.Read(path).Samples.SequenceEqual(original),"Original reference remains untouched");
   }
  }finally{Directory.Delete(tmp,true);}
  Console.WriteLine("TOTAL "+n+" clone-quality checks");
 }
}
