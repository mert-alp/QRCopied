using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;

// DotCode, AIM ISS. Symbol patterns and corner order adapted from libzint
// backend/dotcode.c (Robin Stuart, BSD-3-Clause, see ZINT-LICENSE.txt).
static class DotCode
{
    static readonly int[] patterns = {
        0x155, 0x0ab, 0x0ad, 0x0b5, 0x0d5, 0x156, 0x15a, 0x16a, 0x1aa, 0x0ae, 0x0b6, 0x0ba, 0x0d6, 0x0da, 0x0ea,
        0x12b, 0x12d, 0x135, 0x14b, 0x14d, 0x153, 0x159, 0x165, 0x169, 0x195, 0x1a5, 0x1a9, 0x057, 0x05b, 0x05d,
        0x06b, 0x06d, 0x075, 0x097, 0x09b, 0x09d, 0x0a7, 0x0b3, 0x0b9, 0x0cb, 0x0cd, 0x0d3, 0x0d9, 0x0e5, 0x0e9,
        0x12e, 0x136, 0x13a, 0x14e, 0x15c, 0x166, 0x16c, 0x172, 0x174, 0x196, 0x19a, 0x1a6, 0x1ac, 0x1b2, 0x1b4,
        0x1ca, 0x1d2, 0x1d4, 0x05e, 0x06e, 0x076, 0x07a, 0x09e, 0x0bc, 0x0ce, 0x0dc, 0x0e6, 0x0ec, 0x0f2, 0x0f4,
        0x117, 0x11b, 0x11d, 0x127, 0x133, 0x139, 0x147, 0x163, 0x171, 0x18b, 0x18d, 0x193, 0x199, 0x1a3, 0x1b1,
        0x1c5, 0x1c9, 0x1d1, 0x02f, 0x037, 0x03b, 0x03d, 0x04f, 0x067, 0x073, 0x079, 0x08f, 0x0c7, 0x0e3, 0x0f1,
        0x11e, 0x13c, 0x178, 0x18e, 0x19c, 0x1b8, 0x1c6, 0x1cc
    };
    static readonly int[] weight = { 0, 3, 7, 17 };
    // Check all parity symbols in every interleaved block before accepting a scan.
    static bool Valid(int[] words, int data)
    {
        int stride = (words.Length + 111) / 112;
        for (int start = 0; start < stride; start++)
        {
            int checks = (words.Length - start + stride - 1) / stride - (data - start + stride - 1) / stride;
            int root = 1;
            for (int i = 0; i < checks; i++)
            {
                root = root * 3 % 113;
                int sum = 0;
                for (int j = start; j < words.Length; j += stride)
                    sum = (sum * root + words[j]) % 113;
                if (sum != 0)
                    return false;
            }
        }
        return true;
    }
    static string Character(int value, char mode)
    {
        if (mode == 'C')
            return value <= 99 ? value.ToString("D2", System.Globalization.CultureInfo.InvariantCulture) : null;
        if (mode == 'A')
            return value < 96 ? ((char)(value < 64 ? value + 32 : value - 64)).ToString() : null;
        if (value < 96)
            return ((char)(value + 32)).ToString();
        return value <= 100 ? new[] { "\r\n", "\t", "\u001c", "\u001d", "\u001e" }[value - 96] : null;
    }
    static string Text(int[] data)
    {
        var output = new StringBuilder();
        char mode = 'C';
        int eci = 3;
        for (int i = 0; i < data.Length; i++)
        {
            int n = data[i];
            if (mode == 'X')
            {
                if (n <= 102)
                {
                    long group = n;
                    int digits = 0;
                    while (digits < 5 && i + 1 < data.Length && data[i + 1] <= 102)
                    {
                        group = group * 103 + data[++i];
                        digits++;
                    }
                    if (digits == 0)
                        return null;
                    var bytes = new char[digits];
                    for (int j = digits - 1; j >= 0; j--)
                    {
                        if (group % 259 > 255)
                            return null;
                        bytes[j] = (char)(group % 259);
                        group /= 259;
                    }
                    if (group != 0)
                        return null;
                    output.Append(bytes);
                    continue;
                }
                if (n >= 109)
                {
                    if (n == 112)
                        return null;
                    mode = "ABC"[n - 109];
                    continue;
                }
            }
            string literal = mode == 'X' ? null : Character(n, mode);
            if (literal != null)
            {
                output.Append(literal);
                continue;
            }
            if (n == 107 && mode != 'X')
            {
                if (i > 0)
                    output.Append('\u001d');
                continue;
            }
            if (n == 108 && mode != 'X')
            {
                if (++i >= data.Length || data[i] >= 40)
                    return null;
                eci = data[i];
                continue;
            }
            if (n == 109 && i == 0)
                continue;
            if (n == 112)
            {
                mode = 'X';
                continue;
            }
            if (n == 110 || n == 111)
            {
                if (++i >= data.Length)
                    return null;
                var v = Character(data[i], n == 110 ? 'A' : 'B');
                if (v == null || v.Length != 1)
                    return null;
                output.Append((char)(128 + v[0]));
                continue;
            }
            if (mode == 'C' && n == 100)
            {
                if (i + 3 >= data.Length)
                    return null;
                output.Append("17");
                for (int j = 0; j < 3; j++)
                {
                    if (data[++i] > 99)
                        return null;
                    output.Append(Character(data[i], 'C'));
                }
                output.Append("10");
                continue;
            }
            if (mode == 'C' && n == 101)
            {
                mode = 'A';
                continue;
            }
            if (n == 106 && mode != 'X')
            {
                mode = mode == 'C' ? 'B' : 'C';
                continue;
            }
            if (n == 102 && mode != 'C')
            {
                mode = mode == 'A' ? 'B' : 'A';
                continue;
            }
            char temp;
            int count;
            if (mode == 'C' && n >= 102 && n <= 105)
            {
                temp = 'B';
                count = n - 101;
            }
            else if (mode == 'A' && n >= 96 && n <= 101)
            {
                temp = 'B';
                count = n - 95;
            }
            else if (mode == 'B' && n == 101)
            {
                temp = 'A';
                count = 1;
            }
            else if (n >= 103 && n <= (mode == 'X' ? 108 : 105))
            {
                temp = 'C';
                count = n - 101;
            }
            else
                return null;
            for (int j = 0; j < count; j++)
            {
                if (++i >= data.Length)
                    return null;
                var v = Character(data[i], temp);
                if (v == null)
                    return null;
                output.Append(v);
            }
        }
        string text = output.ToString();
        if (eci == 26)
        {
            try
            {
                text = new UTF8Encoding(false, true).GetString(Encoding.GetEncoding(28591).GetBytes(text));
            }
            catch (DecoderFallbackException)
            {
                return null;
            }
        }
        else if (eci != 3)
            return null;
        return text.Length == 0 || text.Contains("\0") ? null : text;
    }
    static string Unfold(bool[] grid, int w, int h)
    {
        int len = w * h;
        bool horizontal = (h & 1) != 0;
        int[] corners = horizontal ? new[] { w - 2, len - 2, 2 * w - 1, len - w - 1, 0, len - w }
                                   : new[] { len - w - 1, len - 2 * w, len - 2, len - w + 1, w - 1, 0 };
        var bits = new List<int>(len / 2);
        for (int k = 0; k < len; k++)
        {
            int x = horizontal ? k % w : k / h, y = horizontal ? h - 1 - k / w : k % h;
            int index = x + y * w;
            if ((x + y) % 2 == 0 && Array.IndexOf(corners, index) < 0)
                bits.Add(grid[index] ? 1 : 0);
        }
        foreach (int index in corners)
            bits.Add(grid[index] ? 1 : 0);
        int size = 0;
        while (2 + 9 * (size + 1 + 3 + (size + 1) / 2) <= bits.Count)
            size++;
        if (size == 0)
            return null;
        int mask = bits[0] * 2 + bits[1];
        int[] words = new int[1 + size + 3 + size / 2];
        words[0] = mask;
        // Some encoders force the six end dots on. Restore only a parity-valid assignment.
        int retries = corners.All(c => grid[c]) ? 64 : 1;
        for (int attempt = 0; attempt < retries; attempt++)
        {
            int pos = 2;
            bool good = true;
            for (int j = 1; j < words.Length; j++)
            {
                int pattern = 0;
                for (int b = 0; b < 9; b++, pos++)
                {
                    int bit = bits[pos];
                    if (pos >= bits.Count - 6)
                        bit ^= (attempt >> (bits.Count - pos - 1)) & 1;
                    pattern = (pattern << 1) | bit;
                }
                words[j] = Array.IndexOf(patterns, pattern);
                if (words[j] < 0)
                {
                    if (pos <= bits.Count - 6)
                        return null;
                    good = false;
                    break;
                }
            }
            if (!good || !Valid(words, size + 1))
                continue;
            int[] data = new int[size];
            for (int j = 0; j < size; j++)
                data[j] = (words[j + 1] + 113 - (weight[mask] * j) % 113) % 113;
            return Text(data);
        }
        return null;
    }
    static List<Rectangle> Components(byte[] gray, int w, int h, int threshold, bool inverse)
    {
        var dots = new List<Rectangle>();
        bool[] ink = new bool[gray.Length];
        for (int i = 0; i < ink.Length; i++)
            ink[i] = (gray[i] <= threshold) != inverse;
        var queue = new Queue<int>();
        for (int i = 0; i < ink.Length; i++)
        {
            if (!ink[i])
                continue;
            int lx = w, rx = 0, ty = h, by = 0, count = 0;
            ink[i] = false;
            queue.Enqueue(i);
            while (queue.Count != 0)
            {
                int p = queue.Dequeue(), x = p % w, y = p / w;
                lx = Math.Min(lx, x);
                rx = Math.Max(rx, x);
                ty = Math.Min(ty, y);
                by = Math.Max(by, y);
                count++;
                if (x > 0 && ink[p - 1])
                {
                    ink[p - 1] = false;
                    queue.Enqueue(p - 1);
                }
                if (x + 1 < w && ink[p + 1])
                {
                    ink[p + 1] = false;
                    queue.Enqueue(p + 1);
                }
                if (y > 0 && ink[p - w])
                {
                    ink[p - w] = false;
                    queue.Enqueue(p - w);
                }
                if (y + 1 < h && ink[p + w])
                {
                    ink[p + w] = false;
                    queue.Enqueue(p + w);
                }
            }
            int dx = rx - lx + 1, dy = by - ty + 1;
            if (dx >= 2 && dy >= 2 && Math.Abs(dx - dy) <= Math.Max(1, dx / 3) && count >= dx * dy * 0.41)
            {
                dots.Add(new Rectangle(lx, ty, dx, dy));
                if (dots.Count > 12000)
                    return new List<Rectangle>();
            }
        }
        return dots;
    }
    static double Pitch(IEnumerable<double> values, double diameter)
    {
        double prev = -1000;
        var gaps = new List<double>();
        foreach (double v in values.OrderBy(x => x))
        {
            if (v - prev < diameter * 0.56)
                continue;
            if (v - prev < diameter * 2.4)
                gaps.Add(v - prev);
            prev = v;
        }
        if (gaps.Count < 3)
            return 0;
        gaps.Sort();
        return gaps[gaps.Count / 2];
    }
    static string Lattice(List<PointF> dots, double diameter)
    {
        int n = dots.Count;
        if (n < 16)
            return null;
        double left = dots.Min(p => p.X), top = dots.Min(p => p.Y);
        double spanX = dots.Max(p => p.X) - left, spanY = dots.Max(p => p.Y) - top;
        double px = Pitch(dots.Select(p => (double)p.X), diameter), py = Pitch(dots.Select(p => (double)p.Y), diameter);
        if (px == 0 || py == 0 || spanX <= 0 || spanY <= 0)
            return null;
        int nx = (int)Math.Round(spanX / px) + 1, ny = (int)Math.Round(spanY / py) + 1;
        for (int w = Math.Max(5, nx - 2); w <= Math.Min(200, nx + 2); w++)
            for (int h = Math.Max(5, ny - 2); h <= Math.Min(200, ny + 2); h++)
            {
                if ((w + h) % 2 == 0 || n < w * h * 0.22 || n > w * h * 0.36)
                    continue;
                var grid = new bool[w * h];
                int parity = -1;
                bool valid = true;
                foreach (var point in dots)
                {
                    double u = (point.X - left) * (w - 1) / spanX, v = (point.Y - top) * (h - 1) / spanY;
                    int x = (int)Math.Round(u), y = (int)Math.Round(v);
                    if (parity < 0)
                        parity = (x + y) % 2;
                    if ((x + y) % 2 != parity || Math.Abs(u - x) > 0.42 || Math.Abs(v - y) > 0.42 || grid[y * w + x])
                    {
                        valid = false;
                        break;
                    }
                    grid[y * w + x] = true;
                }
                if (!valid)
                    continue;
                int a = w, b = h;
                for (int rotation = 0; rotation < 4; rotation++)
                {
                    if (parity == 0)
                    {
                        string text = Unfold(grid, a, b);
                        if (text != null)
                            return text;
                    }
                    var next = new bool[grid.Length];
                    for (int y = 0; y < b; y++)
                        for (int x = 0; x < a; x++)
                            next[x * b + b - 1 - y] = grid[y * a + x];
                    grid = next;
                    parity = (parity + b - 1) % 2;
                    int tmp = a;
                    a = b;
                    b = tmp;
                }
            }
        return null;
    }
    public static string Read(byte[] gray, int w, int h, int threshold)
    {
        foreach (bool invert in new[] { false, true })
        {
            var dots = Components(gray, w, h, threshold, invert);
            if (dots.Count < 16)
                continue;
            foreach (var group in dots.GroupBy(r => r.Width).OrderByDescending(g => g.Count()).Take(4))
            {
                int d = group.Key;
                var points = dots.Where(r => Math.Abs(r.Width - d) <= Math.Max(1, d / 4))
                                 .Select(r => new PointF(r.X + r.Width / 2f, r.Y + r.Height / 2f))
                                 .ToList();
                if (points.Count < 16)
                    continue;
                // Link nearby dots into islands to keep unrelated text and lines out of the grid.
                int cell = d * 4;
                var lookup = new Dictionary<int, List<PointF>>();
                foreach (var p in points)
                {
                    int id = (int)p.X / cell + 4096 * ((int)p.Y / cell);
                    if (!lookup.ContainsKey(id))
                        lookup[id] = new List<PointF>();
                    lookup[id].Add(p);
                }
                foreach (int first in lookup.Keys.ToArray())
                {
                    if (!lookup.ContainsKey(first))
                        continue;
                    var island = new List<PointF>();
                    var queue = new Queue<int>();
                    queue.Enqueue(first);
                    while (queue.Count != 0)
                    {
                        int key = queue.Dequeue();
                        List<PointF> part;
                        if (!lookup.TryGetValue(key, out part))
                            continue;
                        island.AddRange(part);
                        lookup.Remove(key);
                        for (int j = -1; j <= 1; j++)
                            for (int i = -1; i <= 1; i++)
                                queue.Enqueue(key + 4096 * j + i);
                    }
                    string result = Lattice(island, d);
                    if (result != null)
                        return result;
                }
            }
        }
        return null;
    }
}
