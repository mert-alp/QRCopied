using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using ZXing;
class QrCases
{
    static int failed;
    static void Case(string name, int px, int dark, int light, int rotation, int gap, string text)
    {
        var writer =
            new BarcodeWriter { Format = BarcodeFormat.QR_CODE,
                                Options = new ZXing.QrCode.QrCodeEncodingOptions { Width = 1, Height = 1, Margin = 0,
                                                                                   CharacterSet = "UTF-8" } };
        using (var qr = writer.Write(text)) using (var source = new Bitmap(qr.Width * px, qr.Height * px))
        {
            for (int y = 0; y < source.Height; y++)
                for (int x = 0; x < source.Width; x++)
                {
                    int v = qr.GetPixel(x / px, y / px).R == 0 ? dark : light;
                    source.SetPixel(x, y, Color.FromArgb(v, v, v));
                }
            int side = source.Width + gap * 2;
            using (var frame = new Bitmap(side, side))
            {
                using (var g = Graphics.FromImage(frame))
                {
                    g.Clear(Color.FromArgb(light, light, light));
                    g.TranslateTransform(side / 2f, side / 2f);
                    g.RotateTransform(rotation);
                    g.TranslateTransform(-side / 2f, -side / 2f);
                    g.DrawImageUnscaled(source, gap, gap);
                }
                string value = Reader.Read(frame, new Rectangle(0, 0, side, side));
                Console.WriteLine("{0} {1}px {2}", name, side, value == text ? "PASS" : "FAIL");
                if (value != text)
                    failed++;
            }
        }
    }
    static int Main()
    {
        Case("normal", 5, 0, 255, 0, 20, "İstanbul ğüşöçı");
        Case("tiny", 1, 0, 255, 0, 0, "123");
        Case("tiny inverse", 1, 255, 0, 0, 0, "123");
        Case("tight inverse", 4, 255, 0, 0, 0, "inverse");
        Case("low contrast", 4, 121, 133, 0, 0, "contrast");
        Case("tiny dim", 2, 50, 68, 0, 0, "https://example.com/QR");
        Case("rotation", 6, 0, 255, 29, 50, "rotated");
        Case("rotation dim", 5, 200, 185, 17, 38, "QR");
        Case("dense", 2, 0, 255, 0, 0, new string('x', 260));
        return failed;
    }
}
