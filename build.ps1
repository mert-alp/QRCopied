param([switch]$Test)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $package = 'zxing.net.0.16.11.nupkg'
    $expected = '7D39234D668E558B3D374D18116ED57021D7C0DF482801F1E1DB4F1DB9314EC3'
    if (!(Test-Path $package)) {
        Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/zxing.net/0.16.11/$package" -UseBasicParsing -OutFile $package
    }
    if ((Get-FileHash $package -Algorithm SHA256).Hash -ne $expected) {
        throw 'ZXing.Net package checksum mismatch.'
    }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [System.IO.Compression.ZipFile]::OpenRead((Resolve-Path $package).Path)
    try {
        [System.IO.Compression.ZipFileExtensions]::ExtractToFile($zip.GetEntry('lib/net48/zxing.dll'), "$PWD\zxing.dll", $true)
    } finally {
        $zip.Dispose()
    }
    $native = 'zxingcpp.0.5.6.nupkg'
    if (!(Test-Path $native)) {
        Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/zxingcpp/0.5.6/$native" -UseBasicParsing -OutFile $native
    }
    if ((Get-FileHash $native).Hash -ne '3F4BD62386A6BAE649052BF8324E08DD03375B91B95F79B4F3EE537FFC777609') {
        throw 'ZXingCpp package checksum mismatch.'
    }
    $zip = [System.IO.Compression.ZipFile]::OpenRead((Resolve-Path $native).Path)
    try {
        [System.IO.Compression.ZipFileExtensions]::ExtractToFile($zip.GetEntry('runtimes/win-x64/native/ZXing.dll'), "$PWD\MatrixNative.dll", $true)
    } finally { $zip.Dispose() }
    . "$PSScriptRoot\compile.ps1"
    Build-QRCopied
    if ($Test) {
        foreach ($name in 'Verify','TestKeys','Smoke','HistoryTest','QrCases','NativeTest') {
            Build-QRCopied $name
            & ".\$name.exe"
            if ($LASTEXITCODE) { throw "$name failed" }
        }
    }
} finally {
    Pop-Location
}
