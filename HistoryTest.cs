using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
class HistoryTest
{
    static void Click(Form f, string name)
    {
        f.Controls.OfType<Tile>().First(c => c.Visible && c.AccessibleName == name).PerformClick();
        Application.DoEvents();
    }
    static void Assert(bool ok)
    {
        if (!ok)
            throw new Exception("History check");
    }
    static void Snap(Form f, string name)
    {
        using (var b = new Bitmap(f.Width, f.Height))
        {
            f.DrawToBitmap(b, new Rectangle(Point.Empty, f.Size));
            b.Save(System.IO.Path.Combine(System.IO.Path.GetTempPath(), name + ".png"));
        }
    }
    [STAThread]
    static int Main()
    {
        try
        {
            Application.EnableVisualStyles();
            var list = new RecentCopies();
            for (int i = 0; i < 12; i++)
                list.Add("Metin", i.ToString());
            Assert(list.Count == 10 && list[9].Value == "2");
            list.Add("Metin", "5");
            Assert(list.Count == 10 && list[0].Value == "5");
            list.Remove(0);
            Assert(list.Count == 9);
            list.Clear();
            Assert(list.Count == 0);
            using (var f = new PanelForm(delegate {}, delegate {}, delegate {}))
            {
                f.ShowInTaskbar = false;
                f.StartPosition = FormStartPosition.Manual;
                f.Location = new Point(-8000, -8000);
                string result = null;
                f.copyHistory = v => result = v;
                f.UpdateKey("Ctrl + Shift + Q");
                f.Show();
                for (int i = 0; i < 12; i++)
                    f.Remember("Metin", "Kayıt " + i);
                f.Remember("QR kodu", "https://github.com/mert-alp/QRCopied");
                f.Remember("Barkod", "5901234123457");
                f.Remember("Metin", "İstanbul ve İzmir\r\nTürkçe karakterler");
                Snap(f, "qrhome");
                Click(f, "Son kopyalananlar");
                Snap(f, "qrrecent");
                Click(f, "Kopyala");
                Assert(result == "İstanbul ve İzmir\r\nTürkçe karakterler");
                Click(f, "Sonraki");
                Click(f, "Sonraki");
                Click(f, "Kopyala");
                Assert(result == "Kayıt 6");
                Click(f, "Kaydı sil");
                Click(f, "Tümünü temizle");
                Click(f, "Tümünü temizle");
                Assert(!f.Controls.OfType<Tile>().Any(c => c.Visible && c.AccessibleName == "Kopyala"));
                Click(f, "Geri");
                Assert(f.Controls.OfType<Tile>().Any(c => c.Visible && c.AccessibleName == "Alan seç"));
            }
            Console.WriteLine("10 cap, duplicate, paging, recopy, remove, clear, back OK");
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
            return 1;
        }
    }
}
