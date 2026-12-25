using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Media.Ocr;
using Windows.Graphics.Imaging;
using Windows.Globalization;

static class TextScan
{
    public static string Read(Bitmap image)
    {
        int longest = Math.Max(image.Width, image.Height);
        double scale = Math.Min(longest < 1350 ? 2.0 : 1.0, (double)OcrEngine.MaxImageDimension / longest);
        int width = Math.Max(1, (int)(image.Width * scale)), height = Math.Max(1, (int)(image.Height * scale));
        byte[] pixels = new byte[width * height * 4];
        using (var sized = new Bitmap(width, height, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(sized))
            {
                g.Clear(Color.White);
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(image, 0, 0, width, height);
            }
            var data =
                sized.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
            }
            finally
            {
                sized.UnlockBits(data);
            }
        }
        Windows.Storage.Streams.IBuffer buffer;
        using (var writer = new Windows.Storage.Streams.DataWriter())
        {
            writer.WriteBytes(pixels);
            buffer = writer.DetachBuffer();
        }
        using (var input = SoftwareBitmap.CreateCopyFromBuffer(buffer, BitmapPixelFormat.Bgra8, width, height,
                                                               BitmapAlphaMode.Ignore))
        {
            bool available = false;
            foreach (string lang in new[] { "tr", "en-US" })
            {
                var engine = OcrEngine.TryCreateFromLanguage(new Language(lang));
                if (engine == null)
                    continue;
                available = true;
                var operation = engine.RecognizeAsync(input);
                var done = new System.Threading.Tasks.TaskCompletionSource<bool>();
                operation.Completed = delegate
                {
                    done.TrySetResult(true);
                };
                if (!done.Task.Wait(TimeSpan.FromSeconds(15)))
                {
                    operation.Cancel();
                    throw new TimeoutException();
                }
                var result = operation.GetResults();
                var text = String.Join(Environment.NewLine, result.Lines.Select(line => line.Text)).Trim();
                if (text.Length > 0)
                    return text;
            }
            if (!available)
                throw new InvalidOperationException("OCR");
            return null;
        }
    }
}
