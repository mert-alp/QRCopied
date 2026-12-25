$fw="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$meta="$env:windir\System32\WinMetadata"
$refs=@("/r:$fw\System.Runtime.WindowsRuntime.dll","/r:$fw\System.Runtime.dll","/r:$fw\System.Runtime.InteropServices.WindowsRuntime.dll")
foreach($name in 'Foundation','Graphics','Media','Globalization','Storage'){
 $refs+="/r:$meta\Windows.$name.winmd"
}
function Build-QRCopied([string]$entry){
 $options=@('/target:winexe','/out:QRCopied.exe')
 if($entry){$options=@("/main:$entry","/out:$entry.exe","$entry.cs")}
 if($entry -eq "Smoke"){
  & "$fw\csc.exe" /nologo @options
  if($LASTEXITCODE){throw "Smoke build failed"}
  return
 }
 & "$fw\csc.exe" /nologo /optimize /win32icon:qr.ico /r:zxing.dll /resource:zxing.dll /resource:logo.jpg /resource:LICENSE /resource:THIRD-PARTY.txt /resource:Apache-2.0.txt @refs @options App.cs TextScan.cs Ui.cs History.cs Version.cs
 if($LASTEXITCODE){throw "Build failed"}
}
