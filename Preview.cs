using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
class Preview
{
    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    static void Snap(Form form, string name)
    {
        using (var b = new Bitmap(form.Width, form.Height))
        {
            form.DrawToBitmap(b, new Rectangle(Point.Empty, form.Size));
            b.Save(name + ".png");
        }
    }
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        using (var n = new Notice())
        {
            var focus = GetForegroundWindow();
            var work = Screen.PrimaryScreen.WorkingArea;
            n.Present("QR kodu kopyalandı", true, new Rectangle(work.Right - 30, work.Bottom - 30, 24, 24));
            Application.DoEvents();
            Console.WriteLine("focus preserved " + (focus == GetForegroundWindow()) + " in bounds " +
                              work.Contains(n.Bounds));
            Snap(n, "notice");
            var watch = System.Diagnostics.Stopwatch.StartNew();
            while (n.Visible && watch.ElapsedMilliseconds < 2200)
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(15);
            }
            Console.WriteLine("closed " + !n.Visible);
            n.Present("Kod veya metin bulunamadı", false, new Rectangle(work.Left, work.Top, 24, 24));
            Application.DoEvents();
            Snap(n, "warning");
            n.Clear();
        }
        using (var f = new PanelForm(delegate {}, delegate {}, delegate {}))
        {
            f.ShowInTaskbar = false;
            f.StartPosition = FormStartPosition.Manual;
            f.Location = new Point(-8000, -8000);
            f.UpdateKey("Ctrl + Shift + Q");
            f.Show();
            Snap(f, "panel");
        }
    }
}
