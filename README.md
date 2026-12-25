# QRCopied

Windows’ta ekrandan seçtiğin QR kodunu, barkodu veya yazıyı panoya kopyalar. **Ctrl + Shift + Q** tuşlarına bas, alanı sürükleyerek seç ve **Ctrl + V** ile yapıştır. İptal etmek için **Esc** tuşuna bas.

![QRCopied ana penceresi](panel.png) ![Son kopyalananlar](history.png)

## Kararlı sürüm

[QRCopied.exe indir](https://github.com/mert-alp/QRCopied/releases/latest/download/QRCopied.exe) ve doğrudan çalıştır. Tek dosyadır. EXE imzasız olduğu için Windows uyarı gösterebilir.

Masaüstü kısayolu da istiyorsan PowerShell’de şu komutu çalıştır. Güncellemeden önce saat yanındaki QRCopied menüsünden **Çıkış** seçeneğini kullan.

```powershell
irm https://joynubi.com/qr | iex
```

Bu komut Joynubi üzerinden [v1.1.0 kurulum betiğini](https://github.com/mert-alp/QRCopied/blob/v1.1.0/install.ps1) bilgisayarında çalıştırır. Önce betiği incele. Betik EXE dosyasını indirir, SHA-256 değerini kontrol eder ve uygulamayı `%LOCALAPPDATA%\Programs\QRCopied` klasörüne kurar. Yönetici izni gerekmez.

## Kullanım

- **Kısayol** satırına tıkla, yeni tuşlara bas ve **Kaydet** seçeneğini kullan.
- **Windows ile başlat** seçeneği oturum açtığında uygulamayı saat yanında çalıştırır. Taşınabilir EXE’yi taşırsan bu ayarı kapatıp yeniden aç.
- Pencereyi kapattığında uygulama saat yanında kalır. Tamamen kapatmak için **Çıkış** seçeneğini kullan.

![Başarılı tarama](notice.png) ![Boş seçim](warning.png)

### Neleri okuyabilir?

Önce QR kodu aranır. Ardından EAN-8, EAN-13, UPC-A, UPC-E, Code 39, Code 128, Data Matrix ve PDF417 denenir. Kod bulunmazsa Windows OCR seçilen alandaki yazıyı okur. Birden fazla kod varsa tek tek seç.

Windows 10 veya 11 ve .NET Framework 4.8 gerekir. Metin tanıma, yüklü Türkçe ve İngilizce OCR paketlerini kullanır. Önce Türkçe denenir. Okunan yazıda özellikle rakamları kontrol et.

### Gizlilik ve kaldırma

QRCopied görüntüyü bellekte işler. Son 10 farklı kopyayı uygulama belleğinde saklar. Son kopyalananlar bölümünde kayda tıklayarak tekrar kopyalayabilir, tek tek silebilir veya listeyi temizleyebilirsin. Küçültmek listeyi korur, uygulamadan çıkmak siler. Bağlantılar otomatik açılmaz. Kopyaladığın metin Windows panosuna gider. Windows pano geçmişi veya eşitleme açıksa kopyalar orada da kalabilir.

Kaldırmak için Windows ile başlat seçeneğini kapat, uygulamadan çık ve EXE ile masaüstü kısayolunu sil. Betikle kurduysan %LOCALAPPDATA%\Programs\QRCopied klasörünü de silebilirsin. Kısayol tercihi `%LOCALAPPDATA%\QRCopied\shortcut.txt` dosyasındadır. Tercihi sıfırlamak için bu dosyayı sil.

## Kaynaktan derleme

64 bit Windows PowerShell ile depo klasöründe çalıştır.

```powershell
.\build.ps1 -Test
```

Betik ZXing.Net 0.16.11 paketini NuGet’ten indirir, SHA-256 değerini doğrular ve Windows’un .NET Framework derleyicisiyle QRCopied.exe dosyasını oluşturur. OCR testleri için Türkçe ve İngilizce dil paketleri, pencere testleri için etkileşimli bir Windows oturumu gerekir.

## Lisans

QRCopied [MIT](LICENSE) lisanslıdır. Uygulamaya gömülü [ZXing.Net](THIRD-PARTY.txt) kendi [Apache 2.0](Apache-2.0.txt) lisansını korur. Logo Nano Banana ile üretildi.
