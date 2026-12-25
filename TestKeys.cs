using System;
using System.IO;
using System.Windows.Forms;
class TestKeys
{
    static void Assert(bool ok)
    {
        if (!ok)
            throw new Exception("hotkey check");
    }
    [STAThread]
    static int Main()
    {
        try
        {
            var window = new NativeWindow();
            window.CreateHandle(new CreateParams());
            string file = Path.GetTempFileName();
            Keys a = Keys.Control | Keys.Shift | Keys.F8, b = Keys.Alt | Keys.Shift | Keys.F9;
            using (var k = new Binding(window.Handle, file))
            {
                Assert(k.Save(a) == null);
                using (var dialog = new ShortcutForm(k))
                {
                    Assert(dialog.Controls.Count == 6);
                }
                using (var other = new Binding(window.Handle, Path.Combine(file, "bad")))
                {
                    Assert(other.Save(a) != null);
                    Assert(other.Save(b) != null);
                }
                Assert(k.Save(b) == null && k.Current == b);
                Assert(k.Save(Keys.A) != null && k.Current == b);
            }
            using (var k = new Binding(window.Handle, file))
            {
                Assert(k.Id != 0 && k.Current == b);
            }
            File.Delete(file);
            window.DestroyHandle();
            Console.WriteLine("save / blocked / rollback / reload OK");
            return 0;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return 1;
        }
    }
}
