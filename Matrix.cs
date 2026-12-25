using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

// ZXing-C++ C ABI, pinned to the x64 native binary in ZXingCpp 0.5.6.
static class Matrix
{
    const string Dll = "QRCopiedZXing056.dll";
    const string Hash = "57237BF335C8630224D509DDE2F921BC2CA383CDF53172CC4D9348D0A6845933";
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr LoadLibraryEx(string file, IntPtr unused, uint flags);
    static readonly Lazy<bool> ready = new Lazy<bool>(Load);
    static bool Load()
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QRCopied",
                               "native", Hash);
        Directory.CreateDirectory(dir);
        string file = Path.Combine(dir, Dll);
        if (!File.Exists(file))
        {
            string tmp = Path.Combine(dir, Path.GetRandomFileName());
            try
            {
                using (var output = File.Open(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None)) using (
                    var input = typeof(Matrix).Assembly.GetManifestResourceStream("MatrixNative.dll"))
                    input.CopyTo(output);
                File.Move(tmp, file);
            }
            finally
            {
                if (File.Exists(tmp))
                    File.Delete(tmp);
            }
        }
        using (var stream = File.OpenRead(file)) using (var sha = SHA256.Create())
        {
            if (BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "") != Hash)
                throw new InvalidDataException();
            if (LoadLibraryEx(file, IntPtr.Zero, 0x900) == IntPtr.Zero)
                throw new DllNotFoundException();
        }
        return true;
    }
    [DllImport(Dll)]
    static extern IntPtr ZXing_ImageView_new(IntPtr data, int width, int height, int format, int stride, int step);
    [DllImport(Dll)]
    static extern void ZXing_ImageView_delete(IntPtr image);
    [DllImport(Dll)]
    static extern IntPtr ZXing_ReaderOptions_new();
    [DllImport(Dll)]
    static extern void ZXing_ReaderOptions_delete(IntPtr options);
    [DllImport(Dll)]
    static extern void ZXing_ReaderOptions_setFormats(IntPtr options, int[] formats, int n);
    [DllImport(Dll)]
    static extern void ZXing_ReaderOptions_setTextMode(IntPtr options, int mode);
    [DllImport(Dll)]
    static extern void ZXing_ReaderOptions_setTryInvert(IntPtr options, byte on);
    [DllImport(Dll)]
    static extern void ZXing_ReaderOptions_setTryHarder(IntPtr options, byte on);
    [DllImport(Dll)]
    static extern int ZXing_BarcodeFormatFromString(string name);
    [DllImport(Dll)]
    static extern IntPtr ZXing_ReadBarcodes(IntPtr image, IntPtr options);
    [DllImport(Dll)]
    static extern int ZXing_Barcodes_size(IntPtr results);
    [DllImport(Dll)]
    static extern IntPtr ZXing_Barcodes_at(IntPtr results, int index);
    [DllImport(Dll)]
    static extern void ZXing_Barcodes_delete(IntPtr results);
    [DllImport(Dll)]
    static extern IntPtr ZXing_Barcode_text(IntPtr code);
    [DllImport(Dll)]
    static extern int ZXing_Barcode_format(IntPtr code);
    [DllImport(Dll)]
    static extern int ZXing_Barcode_symbology(IntPtr code);
    [DllImport(Dll)]
    static extern byte ZXing_Barcode_isValid(IntPtr code);
    [DllImport(Dll)]
    static extern IntPtr ZXing_BarcodeFormatToString(int format);
    [DllImport(Dll)]
    static extern void ZXing_free(IntPtr value);
    static string Take(IntPtr p)
    {
        if (p == IntPtr.Zero)
            return null;
        try
        {
            int length = 0;
            while (Marshal.ReadByte(p, length) != 0)
                length++;
            byte[] data = new byte[length];
            Marshal.Copy(p, data, 0, data.Length);
            return Encoding.UTF8.GetString(data);
        }
        finally
        {
            ZXing_free(p);
        }
    }
    public static string Read(Bitmap frame, out string kind, bool linear = false)
    {
        kind = null;
        if (!ready.Value)
            return null;
        var data =
            frame.LockBits(new Rectangle(Point.Empty, frame.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        IntPtr view = IntPtr.Zero, opts = IntPtr.Zero, results = IntPtr.Zero;
        try
        {
            view = ZXing_ImageView_new(data.Scan0, frame.Width, frame.Height, 0x04020100, data.Stride, 4);
            opts = ZXing_ReaderOptions_new();
            if (view == IntPtr.Zero || opts == IntPtr.Zero)
                return null;
            int[] allowed = Array.ConvertAll(new[] { "QRCode", "DataMatrix", "Aztec", "PDF417", "MaxiCode" },
                                             ZXing_BarcodeFormatFromString);
            ZXing_ReaderOptions_setFormats(opts, new[] { ZXing_BarcodeFormatFromString(linear ? "AllLinear" : "AllMatrix") }, 1);
            ZXing_ReaderOptions_setTextMode(opts, 0);
            ZXing_ReaderOptions_setTryInvert(opts, 1);
            ZXing_ReaderOptions_setTryHarder(opts, 1);
            results = ZXing_ReadBarcodes(view, opts);
            if (results == IntPtr.Zero)
                return null;
            for (int i = 0; i < ZXing_Barcodes_size(results); i++)
            {
                var code = ZXing_Barcodes_at(results, i);
                if (code == IntPtr.Zero || ZXing_Barcode_isValid(code) == 0 ||
                    !linear && Array.IndexOf(allowed, ZXing_Barcode_symbology(code)) < 0)
                    continue;
                string value = Take(ZXing_Barcode_text(code));
                if (String.IsNullOrEmpty(value))
                    continue;
                if (linear) { kind = "Barcode"; return value; }
                kind = Take(ZXing_BarcodeFormatToString(ZXing_Barcode_format(code)));
                if (kind == "QR Code" || kind == "QR Code Model 2")
                    kind = "QR code";
                return value;
            }
            return null;
        }
        finally
        {
            if (results != IntPtr.Zero)
                ZXing_Barcodes_delete(results);
            if (opts != IntPtr.Zero)
                ZXing_ReaderOptions_delete(opts);
            if (view != IntPtr.Zero)
                ZXing_ImageView_delete(view);
            frame.UnlockBits(data);
        }
    }
}
