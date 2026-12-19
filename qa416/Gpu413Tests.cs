using System;using System.IO;using V15Voice;using System.Linq;
class Gpu413Tests{
 static string root=AppDomain.CurrentDomain.BaseDirectory;
 static void Check(bool v,string m){if(!v)throw new Exception(m);Console.WriteLine("PASS "+m);}
 static KokoroEngine E(string mode){return new KokoroEngine{Root=root,DeviceMode=mode,Speaker=123535,Kind=EngineKind.Kokoro,VoiceName="Logan",Threads=2};}
 static void Main(){
  string path=Path.Combine(root,"gpu413-test.wav"),bank;int sid;
  bank=Mix417.Resolve(root,123535,out sid);
  KokoroSession.Reset();KokoroSession.GpuEnabled=true;
  using(var e=E("gpu")){
   Check(KokoroSession.GpuAvailable(root),"Fixture has GPU pack and private pinned C API");
   Check(!KokoroSession.Prepare(e,bank),"Invalid GPU pack cannot enter persistent session");
   var perf=new RenderPerformance();bool denied=false;
   try{using(perf.Activate())e.GetSpeech("This GPU request must not silently use CPU.",1,path);}catch(Exception ex){denied=ex.Message.Contains("GPU")||ex.Message.Contains("CUDA");}
   Check(denied&&!File.Exists(path),"Forced GPU rejects fallback and creates no WAV");
  }
  KokoroSession.Reset();
  using(var e=E("auto")){
   var p=new RenderPerformance();using(p.Activate()){
    Check(e.GetSpeech("Automatic mode may recover on the CPU.",1,path).Duration>.5&&!e.DeviceInfo.StartsWith("NVIDIA"),"Auto safely falls back to genuine CPU speech");
    Check(e.GetSpeech("The following sentence reuses the CPU model.",1,path).Duration>.5&&e.DeviceInfo.StartsWith("CPU"),"Auto remains on CPU after fallback");
   }
   Check(p.Describe().Contains("KOKORO_CUDA_FALLBACK: 1"),"GPU failure diagnosed exactly once");
  }
  KokoroSession.Reset();KokoroSession.AdaptiveCpuThreads=2;
  using(var e=E("auto")){
   var p=new RenderPerformance();using(p.Activate())e.GetSpeech("The measured preference uses the CPU directly.",1,path);
   Check(p.Describe().Contains("KOKORO_PCM_REQUESTS: 1")&&!p.Describe().Contains("ONNX_PROCESS_STARTED")&&e.DeviceInfo.StartsWith("CPU"),"Adaptive Auto routes Kokoro directly to CPU");
   e.Archive=new SpeechArchive(Path.Combine(root,"gpu-test-cache"));e.PreviewCache=new SpeechCache();
   string text="A cached sentence must not distort our benchmark.";
   e.GetSpeech(text,1,path);
   var cached=new RenderPerformance();using(cached.Activate())e.GetSpeech(text,1,path);
   Check(cached.Describe().Contains("TTS_NATURAL_CACHE: 1"),"Fixture verifies existing WAV cache");
   e.BypassAudioCache=true;
   var fresh=new RenderPerformance();using(fresh.Activate())e.GetSpeech(text,1,path);
   Check(fresh.Describe().Contains("TTS_REQUEST: 1")&&fresh.Describe().Contains("KOKORO_PCM_REQUESTS: 1")&&!fresh.Describe().Contains("TTS_NATURAL_CACHE"),"Fresh mode bypasses WAV and preview cache");
  }
  KokoroSession.AdaptiveCpuThreads=0;KokoroSession.GpuEnabled=false;KokoroSession.Reset();
 }
}
