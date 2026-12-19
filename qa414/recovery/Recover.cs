using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
class Recover {
 const string app="V15VoiceStudio.exe";
 static string log=Path.Combine(Path.GetTempPath(),"BEO_Recovery.txt");
 static void Note(string s){Console.WriteLine(s);try{File.AppendAllText(log,s+Environment.NewLine);}catch{}}
 static string VersionOf(string path){return File.Exists(path)?FileVersionInfo.GetVersionInfo(path).FileVersion:"missing";}
 public static string Install(string folder,string src,string version){
  string dst=Path.Combine(folder,app);
  if(!Directory.Exists(Path.Combine(folder,"ai")) || !Directory.Exists(Path.Combine(folder,"ai","models")))throw new Exception("Hãy chọn thư mục cài đặt có ai\\models.");
  if(File.Exists(Path.Combine(folder,".v15-update-journal.xml")))throw new Exception("Có cập nhật dang dở. Giữ nguyên các tệp và gửi ảnh lỗi này.");
  string current=VersionOf(dst);
  if(current!="4.1.3.0"&&current!="4.1.4.0"&&current!="4.1.2.0"&&current!="missing")throw new Exception("Phiên bản hiện có không phù hợp: "+current);
  if(VersionOf(src)!=version)throw new Exception("Phiên bản tệp phục hồi không khớp.");
  string id=DateTime.Now.ToString("yyyyMMdd_HHmmss")+"_"+Guid.NewGuid().ToString("N").Substring(0,6);
  string backup=dst+"."+id+".bak",tmp=dst+"."+id+".new";
  using(var gate=File.Open(Path.Combine(folder,".v15-update.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
   try{
    File.Copy(src,tmp,false);
    if(VersionOf(tmp)!=version)throw new IOException("Không kiểm tra được tệp mới.");
    if(File.Exists(dst)){File.Replace(tmp,dst,backup);Note("Backup: "+backup);}else File.Move(tmp,dst);
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
  }
  Note("Version: "+VersionOf(dst));return dst;
 }
 [STAThread]public static int Main(string[] args){
 try{
  string v=args[0]=="412"?"4.1.2.0":"4.1.4.0";
  Note(DateTime.Now.ToString("s")+"  "+v+" Windows "+Environment.OSVersion+" .NET "+Environment.Version);
  string path=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Uninstall\V15VoiceStudio","InstallLocation","") as string;
  if(String.IsNullOrEmpty(path)||!File.Exists(Path.Combine(path,app))||MessageBox.Show("Dùng thư mục này?\n"+path+"\nChọn No để tìm thư mục khác.","BÉO Voice Studio",MessageBoxButtons.YesNo)!=DialogResult.Yes){
   using(var dlg=new FolderBrowserDialog{ShowNewFolderButton=false,Description="Chọn thư mục đã cài BÉO có V15VoiceStudio.exe và thư mục ai"}){
    if(dlg.ShowDialog()!=DialogResult.OK)return 0;path=dlg.SelectedPath;
   }
  }
  string dst=Path.Combine(path,app);
  Note("Current: "+VersionOf(dst)+" Folder: "+path);
  if(Process.GetProcessesByName("V15VoiceStudio").Length>0||Process.GetProcessesByName("V15Updater").Length>0)throw new Exception("Ứng dụng hoặc trình cập nhật còn chạy. Chờ hoàn tất và đóng trước khi thử lại.");
  if(MessageBox.Show("Cài bản "+v+" vào\n"+path+"\nSao lưu và thay riêng V15VoiceStudio.exe. Giữ nguyên bộ giọng và dữ liệu.","BÉO Voice Studio",MessageBoxButtons.OKCancel)!=DialogResult.OK)return 0;
  dst=Install(path,Path.GetFullPath(args[1]),v);
  using(var p=Process.Start(new ProcessStartInfo(dst){WorkingDirectory=path,UseShellExecute=false})){
   for(int i=0;i<60;i++){
    if(p.WaitForExit(250))throw new Exception("Ứng dụng đã thoát. Mã 0x"+p.ExitCode.ToString("X8"));
    p.Refresh();if(p.MainWindowHandle!=IntPtr.Zero&&p.MainWindowTitle.Contains("Voice Studio Lite")){Note("Window: "+p.MainWindowTitle);return 0;}
   }
   throw new Exception("Chưa thấy cửa sổ chính sau 15 giây. Kiểm tra cửa sổ thông báo và Task Manager.");
  }
 }catch(Exception e){Note(e.ToString());MessageBox.Show(e.Message+"\nNhật ký: "+log,"BÉO Voice Studio",MessageBoxButtons.OK,MessageBoxIcon.Warning);return 1;}
 }
}
