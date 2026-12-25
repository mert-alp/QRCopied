using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

static class Ink
{
    public static readonly Color Bg = Color.FromArgb(19, 23, 31), Card = Color.FromArgb(31, 37, 48),
                                 Line = Color.FromArgb(53, 61, 75), Text = Color.FromArgb(242, 246, 253),
                                 Muted = Color.FromArgb(166, 179, 200), Mint = Color.FromArgb(91, 233, 195),
                                 Dark = Color.FromArgb(9, 44, 43);
    public static GraphicsPath Path(int x, int y, int w, int h, int r)
    {
        var p = new GraphicsPath();
        int d = 2 * r;
        p.AddArc(x, y, d, d, 180, 90);
        p.AddArc(x + w - d, y, d, d, 270, 90);
        p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        p.AddArc(x, y + h - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
    public static void Box(Graphics g, Color c, int x, int y, int w, int h, int r)
    {
        using (var b = new SolidBrush(c)) using (var p = Path(x, y, w, h, r)) g.FillPath(b, p);
    }
    public static void Label(Graphics g, string s, int x, int y, int w, int h, float size, Color c, bool bold = false,
                             bool center = false)
    {
        using (var f = new Font(bold ? "Segoe UI Semibold" : "Segoe UI", size, FontStyle.Regular,
                                GraphicsUnit.Pixel)) using (var b = new SolidBrush(c)) using (var format =
                                                                                                  new StringFormat())
        {
            format.Alignment = center ? StringAlignment.Center : StringAlignment.Near;
            format.LineAlignment = StringAlignment.Center;
            format.Trimming = StringTrimming.EllipsisCharacter;
            format.FormatFlags = StringFormatFlags.NoWrap;
            g.DrawString(s, f, b, new RectangleF(x, y, w, h), format);
        }
    }
    public static void Scan(Graphics g, int x, int y, Color color)
    {
        using (var pen = new Pen(color, 2))
        {
            pen.StartCap = pen.EndCap = LineCap.Round;
            foreach (int a in new[] { -1, 1 })
                foreach (int b in new[] { -1, 1 })
                {
                    g.DrawLines(pen, new[] { new Point(x + 4 * a, y + 10 * b), new Point(x + 10 * a, y + 10 * b),
                                             new Point(x + 10 * a, y + 4 * b) });
                }
            g.DrawLine(pen, x - 7, y, x + 7, y);
        }
    }
    public static void Setup(Graphics g, float scale)
    {
        g.ScaleTransform(scale, scale);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    }
}
class Tile : Button
{
    readonly int width;
    readonly Action<Graphics, bool> paint;
    bool hover,keyboardFocus;
    protected override void OnGotFocus(EventArgs e)
    {
        keyboardFocus = (GetKeyState((int)Keys.Tab) & 0x8000) != 0;
        base.OnGotFocus(e);
        Invalidate();
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern short GetKeyState(int key);
    public Tile(string title, int x, int y, int w, int h, Action click, Action<Graphics, bool> draw)
    {
        width = w;
        paint = draw;
        AccessibleName = title;
        SetBounds(x, y, w, h);
        Cursor = Cursors.Hand;
        FlatStyle = FlatStyle.Flat;
        BackColor = Ink.Bg;
        DoubleBuffered = true;
        Click += delegate
        {
            click();
        };
    }
    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        hover = true;
        Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hover = false;
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        Ink.Setup(g, (float)Width / width);
        paint(g, hover);
        if (Focused && ShowFocusCues && keyboardFocus)
            using (var pen = new Pen(Color.White, 1)) using (
                var path = Ink.Path(2, 2, width - 5, (int)(Height * width / Width) - 5, 8)) g.DrawPath(pen, path);
    }
}
class SoftForm : Form
{
    readonly int logical;
    public SoftForm(int w, int h)
    {
        logical = w;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96, 96);
        FormBorderStyle = FormBorderStyle.None;
        BackColor = Ink.Bg;
        ForeColor = Ink.Text;
        DoubleBuffered = true;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(w, h);
    }
    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (logical == 0 || Width < 10 || Height < 10)
            return;
        using (var p = Ink.Path(0, 0, Width, Height, Math.Max(1, 16 * Width / logical))) Region = new Region(p);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Ink.Setup(e.Graphics, (float)Width / logical);
        using (var p = Ink.Path(0, 0, logical - 1, (int)Math.Round((double)Height * logical / Width) - 1, 16)) using (
            var pen = new Pen(Ink.Line, 1.5f)) e.Graphics.DrawPath(pen, p);
    }
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == 0x84 && m.Result.ToInt32() == 1 && !ShowWithoutActivation &&
            GetChildAtPoint(PointToClient(Cursor.Position)) == null)
            m.Result = new IntPtr(2);
    }
}
partial class PanelForm : SoftForm
{
    readonly string link =
        System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "QRCopied.lnk");
    readonly Tile shortcut, startup;
    bool enabled;
    string key = "";
    public PanelForm(Action select, Action edit, Action quit) : base(362, 364)
    {
        Text = "QRCopied";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        enabled = File.Exists(link);
        var capture = new Tile("Scan code", 20, 78, 322, 54,
                               delegate {
                                   Hide();
                                   select();
                               },
                               delegate(Graphics g, bool hot) {
                                   using (var path = Ink.Path(0, 0, 321, 53, 13)) using (
                                       var b = new LinearGradientBrush(new Point(0, 0), new Point(322, 54),
                                                                       hot ? Color.FromArgb(146, 255, 224) : Ink.Mint,
                                                                       hot ? Ink.Mint : Color.FromArgb(65, 209, 194)))
                                       g.FillPath(b, path);
                                   Ink.Scan(g, 109, 27, Ink.Dark);
                                   Ink.Label(g, "Scan code", 131, 0, 100, 52, 17, Ink.Dark, true);
                               });
        shortcut = new Tile("Change shortcut", 20, 148, 322, 51, edit, delegate(Graphics g, bool hot) {
            Ink.Box(g, hot ? Ink.Line : Ink.Card, 0, 0, 321, 70, 13);
            using (var pen = new Pen(Ink.Muted, 1.4f))
            {
                using (var path = Ink.Path(16, 19, 20, 14, 3)) g.DrawPath(pen, path);
                for (int i = 0; i < 4; i++)
                    g.DrawLine(pen, 20 + 4 * i, 23, 20 + 4 * i, 25);
                g.DrawLine(pen, 22, 29, 30, 29);
                g.DrawLines(pen, new[] { new Point(298, 21), new Point(303, 26), new Point(298, 31) });
            }
            Ink.Label(g, "Shortcut", 46, 0, 80, 51, 14, Ink.Text, true);
            int w = Math.Min(156, Math.Max(40, 20 + key.Length * 7));
            Ink.Box(g, Ink.Bg, 284 - w, 12, w, 28, 7);
            Ink.Label(g, key, 284 - w, 11, w, 28, 13, Ink.Mint, true, true);
        });
        startup = new Tile("Start with Windows", 20, 199, 322, 53, Toggle, delegate(Graphics g, bool hot) {
            Ink.Box(g, hot ? Ink.Line : Ink.Card, 0, -16, 321, 68, 13);
            using (var p = new Pen(Ink.Line)) g.DrawLine(p, 16, 0, 305, 0);
            using (var b = new SolidBrush(Ink.Muted)) for (int i = 0; i < 4; i++)
                g.FillRectangle(b, 17 + i % 2 * 10, 17 + i / 2 * 10, 8, 8);
            Ink.Label(g, "Start with Windows", 46, 0, 205, 51, 14, Ink.Text, true);
            Ink.Box(g, enabled ? Ink.Mint : Color.SlateGray, 265, 15, 40, 22, 11);
            Ink.Box(g, enabled ? Ink.Dark : Color.White, enabled ? 286 : 268, 18, 16, 16, 8);
        });
        var hide = new Tile("Minimize", 270, 17, 34, 34, Hide, delegate(Graphics g, bool hot) {
            if (hot)
                Ink.Box(g, Ink.Card, 0, 0, 33, 33, 9);
            using (var p = new Pen(Ink.Muted, 1.6f)) g.DrawLine(p, 11, 18, 23, 18);
        });
        var close = new Tile("Hide in system tray", 307, 17, 34, 34, Hide, delegate(Graphics g, bool hot) {
            if (hot)
                Ink.Box(g, Color.FromArgb(125, 52, 65), 0, 0, 33, 33, 9);
            using (var p = new Pen(hot ? Color.White : Ink.Muted, 1.6f))
            {
                g.DrawLine(p, 12, 12, 22, 22);
                g.DrawLine(p, 22, 12, 12, 22);
            }
        });
        var exit = new Tile("Exit", 268, 315, 74, 36, quit, delegate(Graphics g, bool hot) {
            Ink.Label(g, "Exit", 4, 0, 68, 36, 13, hot ? Color.Salmon : Ink.Muted, true, true);
            using (var pen = new Pen(hot ? Color.Salmon : Ink.Muted, 1.5f))
            {
                g.DrawArc(pen, 2, 12, 12, 12, -52, 284);
                g.DrawLine(pen, 8, 10, 8, 17);
            }
        });
        var update = new Tile("Check for updates", 20, 315, 226, 36, delegate { Updates.Check(true); },
            delegate(Graphics g, bool hot) {
                Ink.Label(g, "v" + Updates.Current.ToString(3) + "   Check for updates", 4, 0, 222, 36, 13, hot ? Ink.Mint : Ink.Muted);
            });
        Controls.AddRange(new Control[] { update, capture, shortcut, startup, hide, close, exit });
        InitHistory();
        Resize += delegate
        {
            if (WindowState == FormWindowState.Minimized)
                Hide();
        };
        FormClosing += delegate(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
            }
        };
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        if(historyOpen){DrawHistory(g);return;}
        using (var stream = typeof(PanelForm).Assembly.GetManifestResourceStream("logo.jpg"))
        using (var logo = Image.FromStream(stream))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(logo, 13, 11, 55, 55);
        }

        Ink.Label(g, "QRCopied", 72, 13, 182, 29, 20, Ink.Text, true);
        Ink.Label(g, "Barcode and QR scanner", 73, 40, 225, 22, 13, Ink.Muted);


    }
    void Toggle()
    {
        try
        {
            if (!File.Exists(link))
            {
                dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                dynamic item = shell.CreateShortcut(link);
                item.TargetPath = Application.ExecutablePath;
                item.Arguments = "--tray";
                item.WorkingDirectory = Application.StartupPath;
                item.Save();
            }
            else
                File.Delete(link);
        }
        catch (Exception)
        {
            MessageBox.Show(this, "Could not change startup settings.", Text);
        }
        RefreshToggle();
    }
    void RefreshToggle()
    {
        enabled = File.Exists(link);
        startup.AccessibleName = "Start with Windows " + (enabled ? "on" : "off");
        startup.Invalidate();
    }
    public void UpdateKey(string name)
    {
        key = name;
        shortcut.AccessibleName = "Change shortcut " + key;
        shortcut.Invalidate();
        Invalidate();
    }
    public void OpenPanel()
    {
        RefreshToggle();
        if(historyOpen)ShowHistory(false);
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
        BringToFront();
    }
}
class Notice : SoftForm
{
    readonly Timer tick = new Timer { Interval = 20 };
    readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();
    string message = "";
    bool good;
    int duration;
    public Notice() : base(326, 52)
    {
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        tick.Tick += delegate
        {
            int left = duration - (int)watch.ElapsedMilliseconds;
            if (left <= 0)
            {
                Clear();
                return;
            }
            Opacity = Math.Min(1, left / 180.0);
        };
    }
    protected override bool ShowWithoutActivation
    {
        get {
            return true;
        }
    }
    protected override CreateParams CreateParams
    {
        get {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x080800A0;
            return cp;
        }
    }
    public void Clear()
    {
        tick.Stop();
        Hide();
    }
    public void Present(string text, bool success, Rectangle box)
    {
        Clear();
        message = text;
        good = success;
        duration = success ? 1450 : 2400;
        var work = box.IsEmpty ? Screen.FromPoint(Cursor.Position).WorkingArea : Screen.FromRectangle(box).WorkingArea;
        if (box.IsEmpty)
            box = new Rectangle(work.Left + work.Width / 2, work.Top + 32, 0, 0);
        int x = box.Left + (box.Width - Width) / 2, y = box.Bottom + 14;
        if (y + Height + 8 > work.Bottom)
            y = box.Top - Height - 14;
        Location = new Point(Math.Max(work.Left + 8, Math.Min(work.Right - Width - 8, x)),
                             Math.Max(work.Top + 8, Math.Min(work.Bottom - Height - 8, y)));
        Opacity = 0.99;
        Invalidate();
        Show();
        watch.Restart();
        tick.Start();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        Ink.Box(g, good ? Ink.Mint : Color.FromArgb(255, 185, 105), 14, 13, 26, 26, 13);
        using (var pen = new Pen(Ink.Dark, 2.2f))
        {
            pen.StartCap = pen.EndCap = LineCap.Round;
            if (good)
                g.DrawLines(pen, new[] { new Point(21, 26), new Point(25, 30), new Point(33, 22) });
            else
            {
                g.DrawLine(pen, 27, 20, 27, 27);
                g.DrawLine(pen, 27, 31, 27, 32);
            }
        }
        bool paste = good && message.EndsWith("copied");
        Ink.Label(g, message, 49, 0, paste ? 207 : 267, 51, 14, Ink.Text, true);
        if (paste)
        {
            Ink.Box(g, Ink.Line, 258, 13, 54, 26, 7);
            Ink.Label(g, "Ctrl+V", 258, 12, 54, 26, 13, Ink.Text, true, true);
        }
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing)
            tick.Dispose();
        base.Dispose(disposing);
    }
}
