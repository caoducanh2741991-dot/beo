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
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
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
    $w=[Windows.Automation.AutomationElement]::FromHandle($u.MainWindowHandle)
    $cond=New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty,[Windows.Automation.ControlType]::Button)
    $buttons=$w.FindAll([Windows.Automation.TreeScope]::Descendants,$cond)
    if($i -eq 3){foreach($b in $buttons){Write-Host Button $b.Current.Name}}
    foreach($b in $buttons){if($b.Current.Name -clike 'C?P NH?T'){$button=$b;break}}
    if($button){break}
 }
 if(!$button){Get-Process BEO* | Format-Table Name,MainWindowTitle;throw 'Missing standalone updater'}
 Write-Host 'Invoking' $button.Current.Name
 $button.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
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
