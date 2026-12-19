using System;using System.IO;using System.Linq;using V15Voice;
public class ComparePcm{
 public static void Main(){
  string root=AppDomain.CurrentDomain.BaseDirectory;
  using(var e=new KokoroEngine{Root=root,Kind=EngineKind.Kokoro,DeviceMode="cpu",Threads=2}){
   for(int i=0;i<3;i++){
    e.Speaker=new[]{11,4,3}[i];
    e.Generate(new[]{"The old house is still standing.","Did you hear that? Wait for me.","I found the keys, but the door was open."}[i],new[]{1.0,.95,1.08}[i],Path.Combine(root,"pcm"+i+".wav"));
   }
  }
 }
}
