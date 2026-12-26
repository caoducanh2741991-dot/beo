namespace BeoStorage {
 using System;
 using System.IO;
 using System.Text;
 using System.Runtime.InteropServices;
 using Microsoft.Win32.SafeHandles;
 public static class Cache537 {
  public const string Root=@"D:\BEO_DATA\Cache537";
  public const string Data=@"D:\BEO_DATA\V15VoiceStudio";
  public static string State {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"V15VoiceStudio");}}
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
  static extern SafeFileHandle CreateFile(string name,int access,int share,IntPtr security,int mode,int flags,IntPtr template);
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
  static extern uint GetFinalPathNameByHandle(SafeFileHandle h,StringBuilder buf,uint size,uint flags);
  public static string Physical(string name){
   using(var h=CreateFile(name,0,7,IntPtr.Zero,3,0x02000000,IntPtr.Zero)){
    var b=new StringBuilder(4096);
    if(h.IsInvalid)throw new IOException("Không mở được "+name);
    uint n=GetFinalPathNameByHandle(h,b,4096,0);
    if(n==0||n>=4096)throw new IOException("Không xác định được ổ lưu "+name);
    return b.ToString().Substring(4).TrimEnd('\\');
   }
  }
  public static void CheckState(string source,string target){
   if(!Directory.Exists(target)||!Directory.Exists(source)||!String.Equals(Physical(source),Physical(target),StringComparison.OrdinalIgnoreCase)||!Physical(target).StartsWith(@"D:\",StringComparison.OrdinalIgnoreCase))
    throw new IOException("Kiểm tra ổ D và liên kết thư mục dữ liệu trước khi chạy BÉO.\r\n"+source+" → "+target+"\r\nKhông xóa bản dự phòng.");
  }
  static string Ensure(string dir){
   var p=Path.Combine(Root,dir);
   Directory.CreateDirectory(p);
   if(!Physical(p).StartsWith(@"D:\",StringComparison.OrdinalIgnoreCase))throw new IOException("Cache nằm ngoài ổ D: "+p);
   string probe=Path.Combine(p,Guid.NewGuid().ToString("N")+".test");
   using(var f=new FileStream(probe,FileMode.CreateNew,FileAccess.Write,FileShare.None,1,FileOptions.DeleteOnClose)){f.WriteByte(1);}
   return p;
  }
  static void Set(string names,string value){foreach(var key in names.Split(' '))Environment.SetEnvironmentVariable(key,value,EnvironmentVariableTarget.Process);}
  public static void Configure(){
   if(!Directory.Exists(@"D:\"))throw new IOException("Không tìm thấy ổ D. Hãy kết nối lại ổ dữ liệu BÉO.");
   Set("TEMP TMP TMPDIR",Ensure("temp"));
   Set("XDG_CACHE_HOME",Ensure("xdg"));
   Set("HF_HOME",Ensure("hf"));
   Set("HF_HUB_CACHE HUGGINGFACE_HUB_CACHE TRANSFORMERS_CACHE",Ensure(@"hf\hub"));
   Set("HF_ASSETS_CACHE",Ensure(@"hf\assets"));Set("HF_DATASETS_CACHE",Ensure(@"hf\datasets"));
   Set("HF_XET_CACHE",Ensure(@"hf\xet"));Set("HF_MODULES_CACHE",Ensure(@"hf\modules"));
   Set("TORCH_HOME",Ensure("torch"));Set("TORCH_EXTENSIONS_DIR",Ensure("extensions"));
   Set("TORCHINDUCTOR_CACHE_DIR",Ensure("inductor"));Set("TRITON_CACHE_DIR",Ensure("triton"));
   Set("CUDA_CACHE_PATH",Ensure("cuda"));Set("CUPY_CACHE_DIR",Ensure("cupy"));
   Set("PIP_CACHE_DIR",Ensure("pip"));Set("NUMBA_CACHE_DIR",Ensure("numba"));
   Set("PYTHONPYCACHEPREFIX",Ensure("pyc"));Set("MPLCONFIGDIR",Ensure("mpl"));
   Set("JOBLIB_TEMP_FOLDER",Ensure("joblib"));Set("KERAS_HOME",Ensure("keras"));
   Set("TTS_HOME",Ensure("tts"));Set("SENTENCE_TRANSFORMERS_HOME",Ensure("sentence"));
   Set("WHISPER_CACHE_DIR",Ensure("whisper"));Set("IMAGEIO_USERDIR",Ensure("imageio"));
   Set("OPENCV_OPENCL_CACHE_DIR",Ensure("opencv"));Set("BEO_CACHE537",Root);
   if(!Physical(Path.GetTempPath().TrimEnd('\\')).Equals(Physical(Path.Combine(Root,"temp")),StringComparison.OrdinalIgnoreCase))throw new IOException("TEMP chưa chuyển sang D.");
  }
  public static bool Start(bool state){
   try{if(state)CheckState(State,Data);Configure();return true;}
   catch(Exception e){System.Windows.Forms.MessageBox.Show(e.Message+"\r\nBÉO đã dừng để tránh ghi cache lên ổ C.","BÉO · Lưu trữ");Environment.ExitCode=2;return false;}
  }
  public static string Report(){
   CheckState(State,Data);
   var lines=new StringBuilder("BÉO 5.3.7 · Vị trí dữ liệu\r\n");
   lines.AppendLine("Dữ liệu và model: "+Physical(State));
   lines.AppendLine("File tạm: "+Path.GetTempPath());
   foreach(var k in new[]{"HF_HOME","TORCH_HOME","PIP_CACHE_DIR","CUDA_CACHE_PATH","PYTHONPYCACHEPREFIX"})lines.AppendLine(k+"  "+Environment.GetEnvironmentVariable(k));
   lines.AppendLine("Ổ D còn trống "+(new DriveInfo("D").AvailableFreeSpace/1073741824.0).ToString("F1")+" GB");
   return lines.ToString();
  }
 }
}
