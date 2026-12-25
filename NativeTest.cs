using System;
using System.Drawing;
using System.IO;
class NativeTest
{
    static int Main(string[] args)
    {
        int failed = 0;
        bool user = args.Length > 0;
        foreach (var path in user ? args : Directory.GetFiles("fixtures", "*.png"))
            using (var b = new Bitmap(path))
            {
                string kind;
                string value = Reader.Recognize(b, new Rectangle(Point.Empty, b.Size), out kind);
                string name = Path.GetFileNameWithoutExtension(path);
                var expected =
                    new[] { "Hello dotcode", "01234567891234", "ABC123456789", "http://example.org", "X", "ID2026" };

                string want = name == "its" ? "010950110153000321SN42\u001d1728123110LOT8"
                              : name == "uts" ? "01095011015300031728123110LOT8\u001d21SN42"
                              : name == "digital" ? "https://id.gs1.org/01/09501101530003/21/SN42"
                              : name == "dbar" || name == "dbarl" ? "0109501101530003"
                              : name == "codabar" ? "A12345678B"
                              : name == "gs128" || name == "gsqr" || name == "dbare" || name == "dbarstack" ? "010950110153000310LOT8\u001d21SN42"
                              : name == "itf" ? "09501101530003"
                              : name == "hibc" || name == "hibc128" ? "+A123BJC5D6E71G"
                              : user                     ? value
                              : name == "gs1"          ? "01095011015300031726010110ABC123"
                              : name.StartsWith("dot") ? expected[int.Parse(name.Substring(3))]
                               : name == "CODE128"      ? "12345678"
                                                       : "12345678";
                bool ok = (user ? kind == "Data Matrix" && value != null : true) && want == value;
                if (kind == "DotCode")
                {
                    using (var rotated = new Bitmap(b))
                    {
                        for (int spin = 0; spin < 3; spin++)
                        {
                            rotated.RotateFlip(RotateFlipType.Rotate90FlipNone);
                            if (Reader.Read(rotated, new Rectangle(Point.Empty, rotated.Size)) != want)
                            {
                                ok = false;
                                Console.WriteLine("Rotation failed " + spin);
                            }
                        }
                    }
                }
                using (var frame = new Bitmap(b.Width + 320, b.Height + 160)) using (var g = Graphics.FromImage(frame))
                {
                    g.Clear(Color.White);
                    g.DrawImageUnscaled(b, 40, 60);
                    g.DrawString("INVOICE 034721", SystemFonts.DefaultFont, Brushes.Black, 20, 10);
                    g.DrawLine(Pens.Black, 5, 36, frame.Width, 36);
                    g.DrawLine(Pens.Black, 20, 5, 20, frame.Height - 10);
                    if (kind != "Barcode")
                        using (var bar = new Bitmap("fixtures/CODE128.png")) g.DrawImage(bar, b.Width + 65, 60, 230, 100);
                    string mixedKind;
                    string mixed = Reader.Recognize(frame, new Rectangle(Point.Empty, frame.Size), out mixedKind);
                    Console.WriteLine("{0} {1} standalone={2} mixed={3}", name, kind, ok,
                                      mixed == want && kind == mixedKind);
                    if (!user && mixed != want) Console.WriteLine("mixed got [{0}] {1}", mixed,mixedKind); if (!ok || mixed != want || kind != mixedKind)
                        failed++;
                }
            }
        return failed;
    }
}
