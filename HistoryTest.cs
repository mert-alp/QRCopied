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
                list.Add("QR code", i.ToString());
            Assert(list.Count == 10 && list[9].Value == "2");
            list.Add("QR code", "5");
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
                    f.Remember("QR code", "Scan " + i);
                f.Remember("QR code", "https://github.com/mert-alp/QRCopied");
                f.Remember("Barcode", "5901234123457");
                f.Remember("2D code", "Sample product\r\nBatch 2026");
                Snap(f, "qrhome");
                Click(f, "Recent scans");
                Snap(f, "qrrecent");
                Click(f, "Copy");
                Assert(result == "Sample product\r\nBatch 2026");
                Click(f, "Next");
                Click(f, "Next");
                Click(f, "Copy");
                Assert(result == "Scan 6");
                Click(f, "Remove scan");
                Click(f, "Clear history");
                Click(f, "Clear history");
                Assert(!f.Controls.OfType<Tile>().Any(c => c.Visible && c.AccessibleName == "Copy"));
                Click(f, "Back");
                Assert(f.Controls.OfType<Tile>().Any(c => c.Visible && c.AccessibleName == "Scan code"));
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
