$ErrorActionPreference='Stop'
$base=$pwd.Path
$dir=Join-Path $base 'Recovery 415'
$target=Join-Path $base 'V15 cai dat'
New-Item -ItemType Directory -Force -Path $dir,$target | Out-Null
$zip=Join-Path $dir 'BEO_415.zip'
Copy-Item saved/BEO_Voice_Studio_Lite_4.1.5_Update.zip $zip
if((Get-FileHash $zip).Hash -ne '0dd25259867e776fbe94b7210a6987caea2fb87cbdb72ee4555ceea204addc39'){throw 'wrong ZIP'}
Expand-Archive -LiteralPath $zip -DestinationPath expanded
Copy-Item expanded/payload/V15Updater.exe "$dir/BEO_Update_415.exe"
Copy-Item recovery415/CHAY_CAP_NHAT.cmd $dir
cmd /c old414\source\BUILD_APP_414.cmd
if($LASTEXITCODE){throw 'build'}
New-Item -ItemType Directory -Force -Path "$target/ai/runtime","$target/ai/models" | Out-Null
Set-Content "$target/ai/runtime/python.exe" 'legacy fixture'
Set-Content "$target/ai/models/keep.txt" 'preserve'
$key='HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\V15VoiceStudio'
New-Item $key -Force | Out-Null
Set-ItemProperty $key InstallLocation $target
Add-Type -TypeDefinition @'
using System;
using System.Text;
using System.Runtime.InteropServices;
public class WindowTest {
 delegate bool Callback(IntPtr h,IntPtr l);
 [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr h,Callback cb,IntPtr l);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,StringBuilder b);
 [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
 public static bool Click(IntPtr hwnd){
  bool success=false;
  EnumChildWindows(hwnd,(h,l)=>{
   var b=new StringBuilder(512);SendMessage(h,13,new IntPtr(512),b);
   string t=b.ToString();
   if(t.StartsWith("C")&&t.EndsWith("T")&&t.Length==8){
    Console.WriteLine("Invoking "+t);success=PostMessage(h,245,IntPtr.Zero,IntPtr.Zero);return false;
   }return true;
  },IntPtr.Zero);
  return success;
 }
}
'@
foreach($case in 'unusable','missing'){
 Copy-Item old414/build/V15VoiceStudio.exe $target -Force
 if($case -eq 'unusable'){Set-Content "$target/V15Updater.exe" 'not runnable'}else{Remove-Item "$target/V15Updater.exe"}
 & "$dir/CHAY_CAP_NHAT.cmd"
 $button=$null
 for($i=0;$i -lt 40;$i++){
    Start-Sleep -Milliseconds 500
    $u=Get-Process BEO_Update_415 -ErrorAction SilentlyContinue
    if(!$u -or !$u.MainWindowHandle){continue}
    if(!$u.MainWindowTitle.Contains('4.1.5')){throw $u.MainWindowTitle}
    if([WindowTest]::Click($u.MainWindowHandle)){$button=$true;break}
 }
 if(!$button){throw 'Could not locate update button'}
 if(!$u.WaitForExit(40000)){throw 'Updater stalled'}
 foreach($f in 'V15VoiceStudio.exe','V15Updater.exe'){
  if((Get-FileHash "$target/$f").Hash -ne (Get-FileHash "expanded/payload/$f").Hash){throw $f}
 }
 if((Get-Content "$target/ai/models/keep.txt") -ne 'preserve'){throw 'lost data'}
 Start-Sleep -Seconds 5
 $p=Get-Process V15VoiceStudio
 $handle=$p.Handle
 if(!$p.Responding -or !$p.MainWindowTitle.Contains('4.1.5')){throw 'restart'}
 if(!$p.CloseMainWindow() -or !$p.WaitForExit(12000)){throw 'close'}
 Write-Host PASS $case 'standalone upgrade, EXE hashes, data preservation and restart'
}
