using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using ZXing;

// Retry a failed QR scan using only the selected pixels. A quiet zone is
// added after polarity correction, so even a tightly cropped inverse QR works.
static class QrRetry
{
    static int Threshold(int[] bins, int count)
    {
        long total = 0, below = 0;
        for (int i = 0; i < 256; i++)
            total += (long)i * bins[i];
        double best = 0;
        int split = -1, left = 0;
        for (int i = 0; i < 255; i++)
        {
            left += bins[i];
            below += (long)i * bins[i];
            if (left == 0 || left == count)
                continue;
            double gap = (total - below) / (double)(count - left) - below / (double)left;
            double score = (double)left * (count - left) * gap * gap;
            if (score > best && gap >= 5)
            {
                best = score;
                split = i;
            }
        }
        return split;
    }
    public static string Decode(BarcodeReader reader, Bitmap padded, int width, int height, out string kind)
    {
        kind = null;
        int longest = Math.Max(width, height);
        double ratio = Math.Min(1.0, 1600.0 / longest);
        int w = Math.Max(1, (int)(width * ratio)), h = Math.Max(1, (int)(height * ratio));
        if (Math.Min(w, h) < 18)
            return null;
        byte[] gray = new byte[w * h];
        int[] bins = new int[256];
        using (var input = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(input))
            {
                g.DrawImage(padded, new Rectangle(0, 0, w, h), new Rectangle(20, 20, width, height),
                            GraphicsUnit.Pixel);
            }
            var data = input.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                var row = new byte[4 * w];
                for (int y = 0; y < h; y++)
                {
                    Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), row, 0, row.Length);
                    for (int x = 0; x < w; x++)
                    {
                        int i = x * 4;
                        byte v = (byte)((row[i] * 29 + row[i + 1] * 150 + row[i + 2] * 77) >> 8);
                        gray[y * w + x] = v;
                        bins[v]++;
                    }
                }
            }
            finally
            {
                input.UnlockBits(data);
            }
        }
        int split = Threshold(bins, gray.Length);
        if (split < 0)
            return null;
        int scale = Math.Min(8, Math.Max(1, 320 / Math.Max(w, h)));
        int pad = Math.Max(20, Math.Min(w, h) * scale / 6);
        int stride = w * scale + 2 * pad, rows = h * scale + 2 * pad;
        byte[] mono = new byte[stride * rows];
        reader.Options.TryInverted = false;
        foreach (bool invert in new[] { false, true })
        {
            for (int i = 0; i < mono.Length; i++)
                mono[i] = 255;
            for (int y = 0; y < h; y++)
            {
                int offset = (pad + y * scale) * stride + pad;
                for (int x = 0; x < w; x++)
                {
                    if ((gray[y * w + x] <= split) == invert)
                        continue;
                    for (int j = 0; j < scale; j++)
                        mono[offset + x * scale + j] = 0;
                }
                for (int j = 1; j < scale; j++)
                    Buffer.BlockCopy(mono, offset, mono, offset + j * stride, w * scale);
            }
            var result = reader.Decode(mono, stride, rows, RGBLuminanceSource.BitmapFormat.Gray8);
            if (result != null && result.BarcodeFormat == BarcodeFormat.QR_CODE)
            {
                kind = "QR code";
                return result.Text;
            }
        }
        string dot = DotCode.Read(gray, w, h, split);
        if (dot != null)
            kind = "DotCode";
        return dot ?? Regions(gray, w, h, split, out kind);
    }
    // A table border near a barcode can break the quiet zone. Isolate each
    // dense horizontal band, ignoring isolated vertical rules at its edges.
    public static string Bars(Bitmap image, out string kind)
    {
        kind = null;
        int w = image.Width, h = image.Height;
        if (w < 100 || h < 60 || (long)w * h > 8000000) return null;
        int[] pixels = new int[w * h], rows = new int[h];
        var data = image.LockBits(new Rectangle(Point.Empty, image.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try { Marshal.Copy(data.Scan0, pixels, 0, pixels.Length); }
        finally { image.UnlockBits(data); }
        for (int y = 0; y < h; y++)
            for (int x = 1; x < w; x++)
                if ((pixels[y*w+x] & 255) < 128 && (pixels[y*w+x-1] & 255) >= 128) rows[y]++;
        for (int i = 0; i < h; i++) if (rows[i] < 14) rows[i] = 0;
        int attempts = 0;
        foreach (var band in Runs(rows))
        {
            if (++attempts > 5) break;
            if (band.X < 1 || band.Y >= h) continue;
            int mid = (band.X + band.Y) / 2, left = w, right = 0;
            for (int x = 0; x < w; x++)
            {
                if ((pixels[mid*w+x] & 255) >= 128) continue;
                if ((pixels[(band.X-1)*w+x] & 255) < 128 && (pixels[band.Y*w+x] & 255) < 128) continue;
                left = Math.Min(left, x);
                right = x;
            }
            if (right-left < 55) continue;
            using (var crop = new Bitmap(right-left+161,band.Y-band.X+40))
            using (var g = Graphics.FromImage(crop))
            {
                g.Clear(Color.White);
                g.DrawImage(image,80,20,new Rectangle(left,band.X,right-left+1,band.Y-band.X),GraphicsUnit.Pixel);
                var result = Matrix.Read(crop, out kind, true);
                if (result != null) return result;
            }
        }
        return null;
    }
    // Split along whitespace, discarding thin rules and small text runs.
    static System.Collections.Generic.IEnumerable<Point> Runs(int[] projection)
    {
        int start = -1, last = -1;
        for (int i = 0; i <= projection.Length; i++)
        {
            if (i < projection.Length && projection[i] >= 4)
            {
                if (start < 0)
                    start = i;
                last = i;
            }
            else if (start >= 0 && (i == projection.Length || i - last >= 5))
            {
                if (last - start >= 20)
                    yield return new Point(start, last + 1);
                start = -1;
            }
        }
    }
    static string Regions(byte[] gray, int width, int height, int split, out string kind)
    {
        kind = null;
        int[] rows = new int[height];
        for (int i = 0; i < gray.Length; i++)
            if (gray[i] <= split)
                rows[i / width]++;
        int attempts = 0;
        foreach (var band in Runs(rows))
        {
            var cols = new int[width];
            for (int y = band.X; y < band.Y; y++)
                for (int x = 0; x < width; x++)
                    if (gray[y * width + x] <= split)
                        cols[x]++;
            foreach (var section in Runs(cols))
            {
                int w = section.Y - section.X, h = band.Y - band.X;
                if (w * 2 < h || h * 2 < w || w * h > width * height * 0.94)
                    continue;
                if (++attempts > 8)
                    return null;
                using (var image = new Bitmap(w + 40, h + 40, PixelFormat.Format32bppArgb))
                {
                    int stride = image.Width;
                    var pixels = new int[stride * image.Height];
                    for (int i = 0; i < pixels.Length; i++)
                        pixels[i] = -1;
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                            if (gray[(y + band.X) * width + section.X + x] <= split)
                                pixels[(y + 20) * stride + x + 20] = unchecked((int)0xff000000);
                    var buf = image.LockBits(new Rectangle(Point.Empty, image.Size), ImageLockMode.WriteOnly,
                                             PixelFormat.Format32bppArgb);
                    try
                    {
                        Marshal.Copy(pixels, 0, buf.Scan0, pixels.Length);
                    }
                    finally
                    {
                        image.UnlockBits(buf);
                    }
                    var value = Matrix.Read(image, out kind);
                    if (value != null)
                        return value;
                }
            }
        }
        return null;
    }
}
