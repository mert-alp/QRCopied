# QRCopied

Copy a barcode or QR code from your Windows screen. Press **Ctrl + Shift + Q**, drag around the code, then press **Ctrl + V** to paste its contents. Press **Esc** to cancel.

[Download QRCopied 1.4.0 for Windows x64](https://joynubi.com/qr/1.4.0/QRCopied.exe) · [GitHub releases](https://github.com/mert-alp/QRCopied/releases)

![Scan panel with shortcut and update controls](panel.png) ![Recent scans](history.png)

## Install or update

Run the downloaded EXE directly on Windows 10 or 11 with .NET Framework 4.8. The file is unsigned, so Windows may show a warning.

For a desktop shortcut, review [install.ps1](install.ps1), exit QRCopied from the system tray, then run this in PowerShell.

~~~powershell
irm https://joynubi.com/qr | iex
~~~

The installer checks the SHA-256 digest and saves the app in <code>%LOCALAPPDATA%\Programs\QRCopied</code>. It runs without administrator access.

QRCopied checks [the latest version](https://joynubi.com/qr/version.txt) at startup. You can also click **Check for updates** in the panel or tray menu. If a newer version exists, you decide whether to download it. Exit the app before replacing the EXE.

## Scan product labels

Select one symbol at a time. If a label contains both a 2D code and a linear barcode, the scanner tries the 2D code first. To copy the linear barcode, select just the bars and leave a little blank space on both sides.

| Label | Tested formats |
| --- | --- |
| Retail and shipping | EAN-8, EAN-13, UPC-A, UPC-E, ITF-14 |
| GS1 | GS1-128, DataBar (Omnidirectional / Limited / Expanded / Expanded Stacked), GS1 DataMatrix, GS1 QR, Digital Link QR |
| Healthcare | HIBC Data Matrix and Code 128, GS1 DataMatrix samples for the Turkish medical device (ÜTS) and medicine (İTS) tracking systems |
| Other linear codes | Code 39, Code 93, Code 128, Codabar |
| Other 2D codes | QR, Micro QR, rMQR, Data Matrix, Aztec, MaxiCode, PDF417, Compact PDF417, MicroPDF417, DotCode |

QRCopied copies the decoded text. GS1 group separators (ASCII 29) can be invisible when pasted. The receiving application must support them. QRCopied does not query ÜTS or İTS, verify products, or open scanned links. DotCode support is experimental. Use a sharp image with clearly separated dots.

![Successful scan](notice.png) ![Selection without a code](warning.png)

## Shortcuts and privacy

Click **Shortcut** to change the default keys. The window closes to the system tray. **Recent scans** keeps the last 10 distinct values in memory. Click an entry to copy it again. Exiting clears the list. Windows clipboard history and sync have separate settings.

Screen images stay on your computer. The version check sends no scan data. To uninstall, turn off **Start with Windows**, exit, then delete the EXE, its shortcut and the <code>%LOCALAPPDATA%\QRCopied</code> folder containing the shortcut preference and extracted scanner library. If you used the installer, also remove its empty <code>%LOCALAPPDATA%\Programs\QRCopied</code> folder.

## Build and test

Run the following command from the repository in 64-bit Windows PowerShell with an interactive desktop.

~~~powershell
.\build.ps1 -Test
~~~

The build checks the NuGet packages against pinned hashes before compiling. Tests cover synthetic labels, mixed selections and difficult QR images. The fixtures contain sample data.

## License

[MIT](LICENSE). See [third-party notices](THIRD-PARTY.txt), [Apache 2.0](Apache-2.0.txt) and the [Zint license](ZINT-LICENSE.txt).
