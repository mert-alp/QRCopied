using System;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using System.Windows.Forms;

static class Updates
{
    static bool checking, manual;
    public static readonly Version Current = typeof(Updates).Assembly.GetName().Version;
    public const string Root = "https://joynubi.com/qr/";
    public static Version Latest()
    {
        var req = (HttpWebRequest)WebRequest.Create(Root + "version.txt");
        req.Timeout = req.ReadWriteTimeout = 8000;
        req.AllowAutoRedirect = false;
        req.UserAgent = "QRCopied/" + Current.ToString(3);
        using (var response = (HttpWebResponse)req.GetResponse())
        using (var reader = new StreamReader(response.GetResponseStream()))
        {
            if (response.StatusCode != HttpStatusCode.OK) throw new InvalidDataException();
            var chars = new char[64];
            int n = reader.ReadBlock(chars, 0, chars.Length);
            Version result;
            if (n == chars.Length || !Version.TryParse(new string(chars, 0, n).Trim(), out result)
                || result.Build < 0 || result.Revision >= 0) throw new InvalidDataException();
            return new Version(result.Major, result.Minor, result.Build, 0);
        }
    }
    public static async void Check(bool requested)
    {
        manual |= requested;
        if (checking) return;
        checking = true;
        try
        {
            var latest = await Task.Run(() => Latest());
            if (latest <= Current)
            {
                if (manual) MessageBox.Show("Version " + Current.ToString(3) + " is up to date.", "QRCopied");
                return;
            }
            if (MessageBox.Show("Version " + latest.ToString(3) + " is available. Download it from joynubi.com?\n\n" +
                "Exit QRCopied before replacing the current file.", "QRCopied", MessageBoxButtons.YesNo,
                MessageBoxIcon.Information) == DialogResult.Yes)
                System.Diagnostics.Process.Start(Root + latest.ToString(3) + "/QRCopied.exe");
        }
        catch (Exception)
        {
            if (manual) MessageBox.Show("Could not reach the update service. Try again later.", "QRCopied");
        }
        finally { checking = manual = false; }
    }
}
