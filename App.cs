using System.IO;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

class Program
{
    [DllImport("user32.dll")]
    static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();
    [STAThread]
    static void Main(string[] args)
    {
        try
        {
            SetProcessDpiAwarenessContext(new IntPtr(-4));
        }
        catch (EntryPointNotFoundException)
        {
            SetProcessDPIAware();
        }
        ResolveLibrary();
        Run(args);
    }
    public static void ResolveLibrary()
    {
        AppDomain.CurrentDomain.AssemblyResolve += delegate(object sender, ResolveEventArgs e)
        {
            if (!e.Name.StartsWith("zxing,", StringComparison.OrdinalIgnoreCase))
                return null;
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("zxing.dll")) using (
                var m = new System.IO.MemoryStream())
            {
                s.CopyTo(m);
                return Assembly.Load(m.ToArray());
            }
        };
    }
    static void Run(string[] args)
    {
        Application.EnableVisualStyles();
        bool first;
        using (var signal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\QRCopied.select", out first))
        {
            using (var settings = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\QRCopied.settings"))
            {
                bool edit = Array.IndexOf(args, "--settings") >= 0;
                if (edit)
                    settings.Set();
                if (!first)
                {
                    if (args.Length == 0)
                        signal.Set();
                    return;
                }
                using (var host = new Host(signal, settings))
                {
                    if (args.Length == 0)
                        signal.Set();
                    Application.Run();
                }
            }
        }
    }
}
class Binding : IDisposable
{
    [DllImport("user32.dll")]
    static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint key);
    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr h, int id);
    public const Keys Default = Keys.Control | Keys.Shift | Keys.Q;
    public Keys Current = Default;
    public int Id;
    readonly IntPtr handle;
    readonly string path;
    public Binding(IntPtr h, string file)
    {
        handle = h;
        path = file;
        try
        {
            int n;
            if (int.TryParse(File.ReadAllText(file), out n) && Valid((Keys)n))
                Current = (Keys)n;
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        if (Register(Current, 1))
            Id = 1;
    }
    bool Register(Keys k, int id)
    {
        uint mods = 0x4000;
        if ((k & Keys.Alt) != 0)
            mods |= 1;
        if ((k & Keys.Control) != 0)
            mods |= 2;
        if ((k & Keys.Shift) != 0)
            mods |= 4;
        return RegisterHotKey(handle, id, mods, (uint)(k & Keys.KeyCode));
    }
    public static bool Valid(Keys k)
    {
        Keys c = k & Keys.KeyCode;
        if ((k & ~(Keys.KeyCode | Keys.Alt | Keys.Control | Keys.Shift)) != 0 || c == Keys.F12)
            return false;
        if (c >= Keys.F1 && c <= Keys.F24)
            return true;
        return (k & (Keys.Control | Keys.Alt)) != 0 &&
               ((c >= Keys.A && c <= Keys.Z) || (c >= Keys.D0 && c <= Keys.D9) ||
                (c >= Keys.NumPad0 && c <= Keys.Divide) || c == Keys.Space || c == Keys.PrintScreen ||
                c == Keys.Insert || c == Keys.Home || c == Keys.End);
    }
    public static string Label(Keys k)
    {
        return new KeysConverter().ConvertToString(k).Replace("+", " + ");
    }
    public string Save(Keys next)
    {
        if (!Valid(next))
            return "Invalid shortcut.";
        if (next == Current && Id != 0)
            return null;
        int id = Id == 1 ? 2 : 1;
        if (!Register(next, id))
            return "Shortcut unavailable. Try another one.";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, ((int)next).ToString());
            if (File.Exists(path))
                File.Replace(tmp, path, null);
            else
                File.Move(tmp, path);
        }
        catch (Exception)
        {
            UnregisterHotKey(handle, id);
            return "Could not save. Check folder permissions.";
        }
        if (Id != 0)
            UnregisterHotKey(handle, Id);
        Id = id;
        Current = next;
        return null;
    }
    public void Dispose()
    {
        if (Id != 0)
            UnregisterHotKey(handle, Id);
        Id = 0;
    }
}
class ShortcutForm : SoftForm
{
    readonly Binding binding;
    readonly Label field = new Label();
    readonly Label status = new Label();
    readonly Button save = new Button();
    Keys candidate;
    public ShortcutForm(Binding b) : base(362, 238)
    {
        binding = b;
        Text = "QRCopied  •  Shortcut";
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = MinimizeBox = false;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Font = new Font("Segoe UI", 10);
        var title =
            new Label { Text = "Press a new shortcut", ForeColor = Ink.Text, Font = new Font("Segoe UI Semibold", 14) };
        title.SetBounds(20, 13, 320, 32);
        StartPosition = FormStartPosition.CenterParent;
        field.BorderStyle = BorderStyle.None;
        field.BackColor = Ink.Card;
        field.ForeColor = Ink.Mint;
        field.TextAlign = ContentAlignment.MiddleCenter;
        field.Font = new Font("Segoe UI Semibold", 16);
        field.SetBounds(31, 59, 300, 36);
        status.SetBounds(22, 112, 318, 60);
        var reset = new Button { Text = "Default" };
        reset.SetBounds(22, 179, 108, 38);
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        cancel.SetBounds(153, 179, 84, 38);
        save.Text = "Save";
        save.SetBounds(246, 179, 94, 38);
        foreach (var btn in new[] { reset, cancel, save })
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.BackColor = btn == save ? Ink.Mint : Ink.Card;
            btn.ForeColor = btn == save ? Ink.Dark : Ink.Text;
            btn.Cursor = Cursors.Hand;
            btn.FlatAppearance.BorderSize = 0;
            using (var p = Ink.Path(0, 0, btn.Width, btn.Height, 9)) btn.Region = new Region(p);
        }
        Controls.AddRange(new Control[] { field, title, status, reset, cancel, save });
        CancelButton = cancel;
        AcceptButton = save;
        reset.Click += delegate
        {
            Choose(Binding.Default);
            ActiveControl = null;
        };
        save.Click += delegate
        {
            string error = binding.Save(candidate);
            if (error == null)
                DialogResult = DialogResult.OK;
            else
            {
                status.Text = error;
                status.ForeColor = Color.Salmon;
                ActiveControl = null;
            }
        };
        Choose(b.Current);
        if (b.Id == 0)
        {
            status.Text = "Shortcut in use. Choose another one.";
            status.ForeColor = Color.Salmon;
        }
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Ink.Box(e.Graphics, Ink.Card, 22, 51, 318, 52, 10);
    }
    [DllImport("user32.dll")]
    static extern short GetKeyState(int key);
    void Choose(Keys k)
    {
        Keys code = k & Keys.KeyCode;
        if (code == Keys.LWin || code == Keys.RWin) {
            status.Text = "Use Ctrl or Alt instead of the Windows key.";
            status.ForeColor = Color.Salmon;
            return;
        }
        candidate = k;
        field.Text = Binding.Label(k);
        save.Enabled = Binding.Valid(k);
        status.ForeColor = save.Enabled ? Ink.Muted : Color.Salmon;
        status.Text = "Use Ctrl or Alt with a letter or digit.\nF1 to F11 also work on their own.";
    }
    protected override bool ProcessCmdKey(ref Message msg, Keys k)
    {
        if (k == Keys.Escape || k == Keys.Enter || k == Keys.Tab || k == (Keys.Shift | Keys.Tab))
            return base.ProcessCmdKey(ref msg, k);
        Keys c = k & Keys.KeyCode;
        if ((GetKeyState(91) & 0x8000) != 0 || (GetKeyState(92) & 0x8000) != 0) { Choose(Keys.LWin); return true; }
        if (c != Keys.ControlKey && c != Keys.ShiftKey && c != Keys.Menu)
            Choose(k);
        return true;
    }
}
class Host : NativeWindow, IDisposable
{
    readonly Binding binding;
    readonly PanelForm panel;
    readonly ToolStripMenuItem scan = new ToolStripMenuItem("Scan code");
    void RefreshKey()
    {
        scan.ShortcutKeyDisplayString = binding.Id == 0 ? "" : Binding.Label(binding.Current);
        panel.UpdateKey(scan.ShortcutKeyDisplayString);
        tray.Text = binding.Id == 0 ? "QRCopied  •  Click to scan" : "QRCopied  •  " + scan.ShortcutKeyDisplayString;
    }
    void Edit()
    {
        busy = true;
        try
        {
            using (var form = new ShortcutForm(binding))
            {
                if ((panel.Visible ? form.ShowDialog(panel) : form.ShowDialog()) == DialogResult.OK)
                {
                    RefreshKey();
                    selection = Rectangle.Empty;
                    Info("Shortcut saved", true);
                }
            }
        }
        finally
        {
            busy = false;
        }
    }
    readonly NotifyIcon tray = new NotifyIcon();
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    bool busy, pending;
    readonly Notice notice = new Notice();
    Rectangle selection;
    void Info(string msg, bool success = false)
    {
        notice.Present(msg, success, selection);
    }
    public Host(EventWaitHandle signal, EventWaitHandle settings)
    {
        CreateHandle(new CreateParams());
        binding =
            new Binding(Handle, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                             "QRCopied", "shortcut.txt"));
        tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        panel = new PanelForm(delegate { pending = true; }, Edit, delegate { Application.ExitThread(); });
        menu.Items.Add("QRCopied", null, delegate { signal.Set(); });
        scan.Click += delegate
        {
            pending = true;
        };
        menu.Items.Add(scan);
        RefreshKey();
        menu.Items.Add("Change shortcut…", null, delegate { settings.Set(); });
        menu.Items.Add("Check for updates", null, delegate { Updates.Check(true); });
        menu.Items.Add("Exit", null, delegate {
            if (!busy)
                Application.ExitThread();
        });
        tray.ContextMenuStrip = menu;
        tray.MouseClick += delegate(object o, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
                signal.Set();
        };
        tray.Visible = true;
        timer.Interval = 150;
        timer.Tick += delegate
        {
            if (busy)
                return;
            if (pending)
            {
                pending = false;
                Scan();
            }
            else if (settings.WaitOne(0))
                Edit();
            else if (signal.WaitOne(0))
                panel.OpenPanel();
        };
        timer.Start();
        Updates.Check(false);
        if (binding.Id == 0)
            Info("Shortcut in use");
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x312)
        {
            if (!busy && m.WParam.ToInt32() == binding.Id)
                Scan();
            return;
        }
        base.WndProc(ref m);
    }
    async void Scan()
    {
        busy = true;
        try
        {
            selection = Rectangle.Empty;
            if (notice.Visible)
            {
                notice.Clear();
                pending = true;
                return;
            }
            if (panel.Visible)
            {
                panel.Hide();
                pending = true;
                return;
            }
            var area = SystemInformation.VirtualScreen;
            using (var shot = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppRgb))
            {
                using (var g = Graphics.FromImage(shot)) g.CopyFromScreen(area.Location, Point.Empty, area.Size);
                using (var pick = new Picker(shot, area))
                {
                    if (pick.ShowDialog() != DialogResult.OK)
                        return;
                    string kind = null;
                    var box = pick.Box;
                    selection = box;
                    selection.Offset(area.Location);
                    string value;
                    try
                    {
                        value = await System.Threading.Tasks.Task.Run(() => Reader.Recognize(shot, box, out kind));
                    }
                    catch (Exception)
                    {
                        Info("Could not read selection");
                        return;
                    }
                    if (String.IsNullOrEmpty(value))
                    {
                        Info("No code found");
                        return;
                    }
                    try
                    {
                        Reader.Copy(value);
                        if (kind == "Data Matrix") kind = "2D code";
                        panel.Remember(kind, value);
                        Info(kind + " copied", true);
                    }
                    catch (Exception)
                    {
                        Info("Could not copy to clipboard");
                    }
                }
            }
        }
        catch (Exception)
        {
            Info("Could not capture screen");
        }
        finally
        {
            busy = false;
        }
    }
    public void Dispose()
    {
        timer.Dispose();
        notice.Dispose();
        panel.Dispose();
        tray.Visible = false;
        tray.Dispose();
        menu.Dispose();
        binding.Dispose();
        DestroyHandle();
    }
}
class Reader
{
    public static void Copy(string value)
    {
        var data = new DataObject();
        data.SetText(value, TextDataFormat.UnicodeText);
        Clipboard.SetDataObject(data, true, 10, 50);
    }
    public static string Read(Bitmap shot, Rectangle box)
    {
        string kind;
        return Recognize(shot, box, out kind);
    }
    public static string Recognize(Bitmap shot, Rectangle box, out string kind)
    {
        kind = null;
        if (box.Width < 10 || box.Height < 10)
            return null;
        using (var cut = new Bitmap(box.Width + 40, box.Height + 40))
        {
            using (var g = Graphics.FromImage(cut))
            {
                g.Clear(Color.White);
                g.DrawImage(shot, new Rectangle(20, 20, box.Width, box.Height), box, GraphicsUnit.Pixel);
            }
            var reader = new ZXing.BarcodeReader();
            reader.Options.TryHarder = true;
            reader.Options.TryInverted = true;
            reader.Options.PossibleFormats = new[] { ZXing.BarcodeFormat.QR_CODE };
            var result = reader.Decode(cut);
            if(result!=null && result.BarcodeFormat==ZXing.BarcodeFormat.QR_CODE){
                kind="QR code";return result.Text;
            }
            var matrix=Matrix.Read(cut,out kind);
            if(!String.IsNullOrEmpty(matrix))return matrix;
            var retry = QrRetry.Decode(reader, cut, box.Width, box.Height, out kind);
            if (!String.IsNullOrEmpty(retry)) return retry;
            var barcode = Matrix.Read(cut, out kind, true);
            // A reduced pass gives wide bars more whitespace relative to nearby borders.
            if (barcode == null && Math.Max(cut.Width, cut.Height) > 600)
            {
                using (var small = new Bitmap(cut, Math.Max(1, cut.Width / 2), Math.Max(1, cut.Height / 2)))
                    barcode = Matrix.Read(small, out kind, true);
            }
            if (barcode == null) barcode = QrRetry.Bars(cut, out kind);
            // ZXing-C++ normalizes UPC to GTIN-13. Restore the printed UPC digits
            // only when the UPC decoder independently recognizes the symbol.
            if (barcode != null && barcode.Length == 13 && barcode[0] == '0')
            {
                reader.Options.PossibleFormats = new[] { ZXing.BarcodeFormat.UPC_E, ZXing.BarcodeFormat.UPC_A };
                reader.AutoRotate = true;
                var upc = reader.Decode(cut);
                if (upc != null && upc.BarcodeFormat == ZXing.BarcodeFormat.UPC_E &&
                    "0" + ZXing.OneD.UPCEReader.convertUPCEtoUPCA(upc.Text) == barcode) return upc.Text;
                if (upc != null && upc.BarcodeFormat == ZXing.BarcodeFormat.UPC_A &&
                    "0" + upc.Text == barcode) return upc.Text;
            }
            return barcode;
        }
    }
}
class Picker : Form
{
    readonly Bitmap shot;
    readonly Rectangle area;
    Point start;
    bool drag;
    public Rectangle Box;
    public Picker(Bitmap frame, Rectangle rect)
    {
        shot = frame;
        area = rect;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = rect;
        Cursor = Cursors.Cross;
    }
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Bounds = area;
        Activate();
    }
    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        if (Visible)
            DialogResult = DialogResult.Cancel;
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
            DialogResult = DialogResult.Cancel;
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right)
        {
            DialogResult = DialogResult.Cancel;
            return;
        }
        if (e.Button == MouseButtons.Left)
        {
            drag = true;
            Capture = true;
            start = e.Location;
            Invalidate();
        }
    }
    void UpdateBox(Point p)
    {
        Box = Rectangle.Intersect(ClientRectangle, Rectangle.FromLTRB(Math.Min(start.X, p.X), Math.Min(start.Y, p.Y),
                                                                      Math.Max(start.X, p.X), Math.Max(start.Y, p.Y)));
        Invalidate();
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (drag)
            UpdateBox(e.Location);
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (!drag || e.Button != MouseButtons.Left)
            return;
        UpdateBox(e.Location);
        Capture = false;
        drag = false;
        if (Box.Width >= 10 && Box.Height >= 10)
            DialogResult = DialogResult.OK;
        else
        {
            Box = Rectangle.Empty;
            Invalidate();
        }
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.DrawImageUnscaled(shot, 0, 0);
        using (var veil = new SolidBrush(Color.FromArgb(110, 9, 17, 31))) g.FillRectangle(veil, ClientRectangle);
        if (drag)
        {
            if (Box.Width < 1 || Box.Height < 1)
                return;
            g.DrawImage(shot, Box, Box, GraphicsUnit.Pixel);
            using (var pen = new Pen(Color.Turquoise, 2)) g.DrawRectangle(pen, Box);
        }
        else
        {
            var s = Screen.FromPoint(Cursor.Position).Bounds;
            var r = new Rectangle(s.Left - area.Left + s.Width / 2 - 190, s.Top - area.Top + 30, 380, 44);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            Ink.Box(g, Ink.Bg, r.X, r.Y, r.Width, r.Height, 14);
            using (var f = new Font("Segoe UI", 11, FontStyle.Bold))
                TextRenderer.DrawText(g, "Select a code    ·    Esc to cancel", f, r, Color.White,
                                      TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}
