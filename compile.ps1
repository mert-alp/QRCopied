$fw="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
function Build-QRCopied([string]$entry){
 $options=@('/target:winexe','/out:QRCopied.exe')
 if($entry){$options=@("/main:$entry","/out:$entry.exe","$entry.cs")}
 if($entry -eq "Smoke"){
  & "$fw\csc.exe" /nologo @options
  if($LASTEXITCODE){throw "Smoke build failed"}
  return
 }
 & "$fw\csc.exe" /nologo /optimize /platform:x64 /resource:MatrixNative.dll /win32icon:qr.ico /r:zxing.dll /resource:zxing.dll /resource:logo.jpg /resource:LICENSE /resource:ZINT-LICENSE.txt /resource:THIRD-PARTY.txt /resource:Apache-2.0.txt @options App.cs Updates.cs Matrix.cs DotCode.cs QrRetry.cs Ui.cs History.cs Version.cs
 if($LASTEXITCODE){throw "Build failed"}
}
