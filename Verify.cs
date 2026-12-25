using System;
using System.Drawing;
using System.Threading.Tasks;
using ZXing;
class Verify
{
    static int fails;
    static void Check(Bitmap b, string expected, string type)
    {
        var time = System.Diagnostics.Stopwatch.StartNew();
        string kind = null;
        string value =
            Task.Run(() => Reader.Recognize(b, new Rectangle(Point.Empty, b.Size), out kind)).GetAwaiter().GetResult();
        bool ok = value == expected && kind == type;
        Console.WriteLine("{0} {1} {2}ms {3}", ok ? "OK" : "FAIL", kind, time.ElapsedMilliseconds, value);
        if (!ok)
            fails++;
    }
    static void Code(BarcodeFormat f, string data)
    {
        Console.Write(f + " ");
        var writer = new BarcodeWriter { Format = f, Options = new ZXing.Common.EncodingOptions {
                                            Width = 500, Height = 210, Margin = 10, PureBarcode = true
                                        } };
        using (var b = writer.Write(data))
        {
            if (f == BarcodeFormat.DATA_MATRIX)
                Check(b, data, "Data Matrix");
            else if (f == BarcodeFormat.PDF_417)
                Check(b, data, "PDF417");
            else
                Check(b, data, "Barcode");
        }
    }
    static int Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        try
        {
            Code(BarcodeFormat.EAN_13, "5901234123457");
            Code(BarcodeFormat.EAN_8, "96385074");
            Code(BarcodeFormat.UPC_A, "012345678905");
            Code(BarcodeFormat.UPC_E, "04252614");
            Code(BarcodeFormat.CODE_39, "HELLO");
            Code(BarcodeFormat.CODE_128, "Hello123");
            Code(BarcodeFormat.DATA_MATRIX, "Matrix");
            Code(BarcodeFormat.PDF_417, "Hello PDF");
            using (var b = new Bitmap(820, 195)) using (var g = Graphics.FromImage(b)) using (
                var font = new Font("Segoe UI", 24))
            {
                g.Clear(Color.White);
                Check(b, null, null);
                foreach (string sample in new[] { "Batch 2026\r\nSample product",
                                                  "Hello world\r\nScreen reader" })
                {
                    g.Clear(Color.White);
                    g.DrawString(sample, font, Brushes.Black, 12, 12);
                    Check(b, null, null);
                }
                using (var qr = new BarcodeWriter {
                    Format = BarcodeFormat.QR_CODE,
                    Options = new ZXing.Common.EncodingOptions { Width = 180, Height = 180 }
                }.Write("QR first"))
                {
                    g.DrawImageUnscaled(qr, 550, 0);
                    Check(b, "QR first", "QR code");
                }
            }
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return 2;
        }
        return fails;
    }
}
