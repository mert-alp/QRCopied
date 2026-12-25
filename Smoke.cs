using System;
using System.Reflection;
using System.Drawing;
using System.Windows.Forms;
class Smoke
{
    [STAThread]
    static int Main()
    {
        try
        {
            var a = Assembly.LoadFrom("QRCopied.exe");
            a.GetType("Program").GetMethod("ResolveLibrary").Invoke(null, null);
            var read = a.GetType("Reader").GetMethod("Read");
            using (var b = new Bitmap(450, 100)) using (var g = Graphics.FromImage(b)) using (
                var f = new Font("Segoe UI", 22))
            {
                g.Clear(Color.White);
                g.DrawString("Merhaba dünya", f, Brushes.Black, 8, 8);
                string result = (string)read.Invoke(null, new object[] { b, new Rectangle(0, 0, 450, 100) });
                if (result != null)
                    throw new Exception(result);
                Console.WriteLine("Embedded reader ignored plain text");
            }
            foreach (var name in new[] { "DATAMATRIX", "DOTCODE", "MICROQR", "RMQR", "AZTEC", "PDF417", "MAXICODE" })
            using (var image = new Bitmap(System.IO.Path.Combine("fixtures", name + ".png")))
            {
                var actual = (string)read.Invoke(null, new object[] { image, new Rectangle(Point.Empty, image.Size) });
                if (actual != "12345678") throw new Exception("Embedded reader failed " + name);
            }
            Console.WriteLine("Embedded 2D readers OK");
            Action noop = delegate {};
            using (var p = (Form)Activator.CreateInstance(a.GetType("PanelForm"), new object[] { noop, noop, noop }))
            {
                p.ShowInTaskbar = false;
                p.StartPosition = FormStartPosition.Manual;
                p.Location = new Point(-8000, -8000);
                p.Show();
                Application.DoEvents();
                p.WindowState = FormWindowState.Minimized;
                Application.DoEvents();
                if (p.Visible)
                    throw new Exception("minimize");
                p.GetType().GetMethod("OpenPanel").Invoke(p, null);
                Application.DoEvents();
                if (!p.Visible || p.WindowState != FormWindowState.Normal)
                    throw new Exception("restore " + p.Visible + " " + p.WindowState);
                p.Close();
                Application.DoEvents();
                if (p.Visible || p.IsDisposed)
                    throw new Exception("close");
                Console.WriteLine("minimize, restore and close OK");
            }
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
            return 1;
        }
    }
}
