& {
    $ErrorActionPreference = 'Stop'
    if ($env:OS -ne 'Windows_NT') { throw 'QRCopied requires Windows.' }
    $url = 'https://github.com/mert-alp/QRCopied/releases/download/v1.0.0/QRCopied.exe'
    $expected = '6663F7BE633B01CDB6788A78889FB7B0A6E213AB653253F3D9CD7BAC2D5F99B0'
    $dir = Join-Path $env:LOCALAPPDATA 'Programs\QRCopied'
    $exe = Join-Path $dir 'QRCopied.exe'
    $tmp = Join-Path $dir ([IO.Path]::GetRandomFileName())
    $null = New-Item -ItemType Directory -Path $dir -Force
    if (!(Test-Path -LiteralPath $exe) -or (Get-FileHash -LiteralPath $exe).Hash -ne $expected) {
        if (Get-Process -Name QRCopied -ErrorAction SilentlyContinue) {
            throw 'Exit QRCopied from the tray, then run this command again.'
        }
        try {
            Invoke-WebRequest -Uri $url -UseBasicParsing -OutFile $tmp
            if ((Get-FileHash -LiteralPath $tmp -Algorithm SHA256).Hash -ne $expected) {
                throw 'SHA-256 mismatch. Installation stopped.'
            }
            Move-Item -LiteralPath $tmp -Destination $exe -Force
        } finally {
            if (Test-Path -LiteralPath $tmp) { Remove-Item -LiteralPath $tmp }
        }
    }
    $desktop = [Environment]::GetFolderPath('DesktopDirectory')
    $link = (New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path $desktop 'QRCopied.lnk'))
    $link.TargetPath = $exe
    $link.WorkingDirectory = $dir
    $link.Save()
    Start-Process -FilePath $exe -WindowStyle Normal
}
