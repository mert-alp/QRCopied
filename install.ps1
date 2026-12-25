& {
    $ErrorActionPreference = 'Stop'
    if ($env:OS -ne 'Windows_NT') { throw 'QRCopied requires Windows.' }
    $url = 'https://joynubi.com/qr/1.4.0/QRCopied.exe'
    $expected = '7D4FD50C94437818462C3B4CE3CD9CEE27C02113EF72AD6B93BF4E886C4A645D'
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
