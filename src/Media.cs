using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

public static class Media
{
    public static readonly string[] SongTypes = { ".mp3", ".m4a", ".wav", ".wma", ".aac" };
    public static readonly string[] PictureTypes = { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".webp" };
    const int MaxHeight = 420, GifFps = 15;

    static Process Ffmpeg(string args)
    {
        var p = new ProcessStartInfo("ffmpeg", "-hide_banner -loglevel error -nostdin " + args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
        return Process.Start(p);
    }

    static string Number(double v) { return v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture); }

    // How loud the song is along its length, 0 to 1 in equal steps. Null without FFmpeg.
    public static double[] Wave(string song, int steps)
    {
        try
        {
            var p = Ffmpeg("-i \"" + song + "\" -t 3600 -vn -ac 1 -ar 4000 -f s16le -"); var ms = new MemoryStream(); p.StandardOutput.BaseStream.CopyTo(ms); p.WaitForExit();
            byte[] raw = ms.ToArray(); int n = raw.Length / 2; if (n < steps) return null; var w = new double[steps];
            for (int i = 0; i < steps; i++)
            {
                int a = (int)((long)i * n / steps), b = (int)((long)(i + 1) * n / steps); double e = 0;
                for (int j = a; j < b; j++) { double v = BitConverter.ToInt16(raw, j * 2) / 32768.0; e += v * v; }
                w[i] = Math.Sqrt(e / Math.Max(1, b - a));
            }
            double top = w.Max(); if (top > 0) for (int i = 0; i < steps; i++) w[i] /= top; return w;
        }
        catch (System.ComponentModel.Win32Exception) { return null; }
    }

    // Copies a picture into characters\<name>\ as one or more PNG frames. Returns the folder name.
    public static string ImportPicture(string source)
    {
        string ext = Path.GetExtension(source).ToLower();
        if (!PictureTypes.Contains(ext)) throw new Exception("Use a PNG, JPG, GIF, WebP or BMP picture.");
        string name = Path.GetFileNameWithoutExtension(source) + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
        string dir = Path.Combine(Config.Characters, name);
        Directory.CreateDirectory(dir);
        try
        {
            if (ext == ".gif") SaveGif(source, dir);
            else
            {
                try { SavePng(ReadStill(source), Path.Combine(dir, "f001.png")); }
                catch (NotSupportedException) { throw new Exception("Windows can't read that picture. Save it as PNG or JPG and try again."); }
            }
            return name;
        }
        catch (Exception) { Directory.Delete(dir, true); throw; }
    }

    // Draws each GIF frame over the last, as the file asks, and saves them at a steady rate.
    static void SaveGif(string source, string dir)
    {
        BitmapDecoder gif;
        try { using (var s = File.OpenRead(source)) gif = BitmapDecoder.Create(s, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad); }
        catch (FileFormatException) { throw new Exception("That file could not be read as a GIF."); }
        int w = Number(gif.Metadata, "/logscrdesc/Width", gif.Frames[0].PixelWidth), h = Number(gif.Metadata, "/logscrdesc/Height", gif.Frames[0].PixelHeight);
        double k = Math.Min(1.0, MaxHeight / (double)h), due = 0; int saved = 0;
        BitmapSource canvas = null;
        foreach (var f in gif.Frames)
        {
            var at = new Rect(Number(f.Metadata, "/imgdesc/Left", 0), Number(f.Metadata, "/imgdesc/Top", 0), f.PixelWidth, f.PixelHeight);
            int disposal = Number(f.Metadata, "/grctlext/Disposal", 0), delay = Number(f.Metadata, "/grctlext/Delay", 10);
            var before = canvas; canvas = Layer(w, h, before, null, f, at);
            due += (delay < 2 ? 10 : delay) / 100.0 * GifFps;
            for (; saved < Math.Round(due) && saved < 90; saved++) SavePng(new TransformedBitmap(canvas, new ScaleTransform(k, k)), Path.Combine(dir, "f" + (saved + 1).ToString("000") + ".png"));
            if (disposal == 2) canvas = Layer(w, h, canvas, at, null, at); else if (disposal == 3) canvas = before;
            if (saved >= 90) break;
        }
        if (saved == 0) SavePng(canvas ?? gif.Frames[0], Path.Combine(dir, "f001.png"));
    }
    static BitmapSource Layer(int w, int h, BitmapSource below, Rect? hole, BitmapSource top, Rect at)
    {
        var v = new DrawingVisual();
        using (var dc = v.RenderOpen())
        {
            var all = new Rect(0, 0, w, h);
            if (hole != null) dc.PushClip(new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(all), new RectangleGeometry(hole.Value)));
            if (below != null) dc.DrawImage(below, all);
            if (hole != null) dc.Pop();
            if (top != null) dc.DrawImage(top, at);
        }
        var b = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); b.Render(v); return b;
    }
    static int Number(ImageMetadata m, string query, int fallback)
    {
        try { object o = m == null ? null : ((BitmapMetadata)m).GetQuery(query); return o == null ? fallback : Convert.ToInt32(o); }
        catch (Exception) { return fallback; }
    }

    static BitmapSource ReadStill(string source)
    {
        BitmapFrame f;
        using (var s = File.OpenRead(source)) f = BitmapFrame.Create(s, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        double angle = 0;
        try
        {
            object o = ((BitmapMetadata)f.Metadata).GetQuery("/app1/ifd/{ushort=274}");   // phone photo rotation
            int v = o == null ? 1 : Convert.ToInt32(o);
            angle = v == 3 ? 180 : v == 6 ? 90 : v == 8 ? 270 : 0;
        }
        catch (Exception) { }
        double h = angle == 90 || angle == 270 ? f.PixelWidth : f.PixelHeight, k = Math.Min(1.0, MaxHeight / h);
        var t = new TransformGroup();
        t.Children.Add(new ScaleTransform(k, k));
        t.Children.Add(new RotateTransform(angle));
        return new TransformedBitmap(f, t);
    }
    static void SavePng(BitmapSource b, string path)
    {
        var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b));
        using (var s = File.Create(path)) e.Save(s);
    }

    // The uploaded picture for a role, or a character that comes with the app when there is none.
    public static List<BitmapSource> ForRole(Config c, int i)
    {
        var f = Uploaded(c, i) ? LoadFrames(c.Dancer(i), c.Cut(i)) : new List<BitmapSource>();
        return f.Count > 0 ? f : Character.For(c, i).Frames();
    }
    public static bool Uploaded(Config c, int i) { return !string.IsNullOrEmpty(c.Dancer(i)) && Directory.Exists(Path.Combine(Config.Characters, c.Dancer(i))); }

    // Loads frames, optionally removing a plain background, and trims all of them to one shared box.
    public static List<BitmapSource> LoadFrames(string name, bool cut)
    {
        var result = new List<BitmapSource>();
        string dir = Path.Combine(Config.Characters, name ?? "");
        if (!Directory.Exists(dir)) return result;
        var px = new List<byte[]>(); int w = 0, h = 0, x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1;
        string[] files = Directory.GetFiles(dir, "*.png").OrderBy(f => f).ToArray();
        foreach (string file in files)
        {
            BitmapSource b;
            using (var s = File.OpenRead(file)) b = new FormatConvertedBitmap(BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad), PixelFormats.Bgra32, null, 0);
            w = b.PixelWidth; h = b.PixelHeight;
            var d = new byte[w * h * 4]; b.CopyPixels(d, w * 4, 0);
            if (cut) d = CutOut(d, w, h, files.Length > 1);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (d[(y * w + x) * 4 + 3] > 24)
            { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            px.Add(d);
        }
        if (x1 < 0) return result;
        foreach (var d in px)
        {
            var b = new CroppedBitmap(BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, d, w * 4), new Int32Rect(x0, y0, x1 - x0 + 1, y1 - y0 + 1));
            b.Freeze(); result.Add(b);
        }
        return result;
    }

    // Flood fill from the border through pixels close to a corner colour. Leaves already-transparent pictures alone.
    static byte[] CutOut(byte[] src, int w, int h, bool grainy)
    {
        int[] corners = { 0, w - 1, (h - 1) * w, h * w - 1 };
        if (corners.Any(c => src[c * 4 + 3] < 250)) return src;
        var d = (byte[])src.Clone(); double Tol = grainy ? 26 : 20;
        byte[] look = grainy ? Smooth(src, w, h) : src;   // GIF dithering would otherwise block the fill
        Func<int, double> dist = i => corners.Min(c =>
        {
            double b = look[i * 4] - look[c * 4], g = look[i * 4 + 1] - look[c * 4 + 1], r = look[i * 4 + 2] - look[c * 4 + 2];
            return Math.Sqrt(b * b + g * g + r * r);
        });
        double Soft = Tol * 2.2;
        var seen = new bool[w * h]; var stack = new Stack<int>(); int removed = 0;
        Action<int> visit = i =>
        {
            if (seen[i]) return; seen[i] = true;
            double q = dist(i);
            if (q < Tol) { d[i * 4 + 3] = 0; removed++; stack.Push(i); }
            else if (q < Soft) d[i * 4 + 3] = (byte)(255 * (q - Tol) / (Soft - Tol));   // soften the edge
        };
        for (int x = 0; x < w; x++) { visit(x); visit((h - 1) * w + x); }
        for (int y = 0; y < h; y++) { visit(y * w); visit(y * w + w - 1); }
        while (stack.Count > 0)
        {
            int i = stack.Pop(), x = i % w, y = i / w;
            if (x > 0) visit(i - 1); if (x < w - 1) visit(i + 1); if (y > 0) visit(i - w); if (y < h - 1) visit(i + w);
        }
        double part = removed / (double)(w * h);
        if (part < 0.03 || part > 0.98) return src;
        DropSpecks(d, w, h);
        return d;
    }

    static byte[] Smooth(byte[] s, int w, int h)
    {
        var o = new byte[s.Length];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) for (int k = 0; k < 3; k++)
        {
            int sum = 0, n = 0;
            for (int yy = Math.Max(0, y - 2); yy <= Math.Min(h - 1, y + 2); yy++) for (int xx = Math.Max(0, x - 2); xx <= Math.Min(w - 1, x + 2); xx++) { sum += s[(yy * w + xx) * 4 + k]; n++; }
            o[(y * w + x) * 4 + k] = (byte)(sum / n);
        }
        return o;
    }

    // Clears leftover islands too small to be part of the character.
    public static void DropSpecks(byte[] d, int w, int h)
    {
        var seen = new bool[w * h]; var stack = new Stack<int>(); int least = w * h / 1500;
        for (int start = 0; start < w * h; start++)
        {
            if (seen[start] || d[start * 4 + 3] == 0) continue;
            var island = new List<int>(); seen[start] = true; stack.Push(start);
            while (stack.Count > 0)
            {
                int i = stack.Pop(), x = i % w, y = i / w; island.Add(i);
                for (int k = 0; k < 4; k++)
                {
                    int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0), j = ny * w + nx;
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h || seen[j] || d[j * 4 + 3] == 0) continue;
                    seen[j] = true; stack.Push(j);
                }
            }
            if (island.Count < least) foreach (int i in island) d[i * 4 + 3] = 0;
        }
    }

    public static string ImportSong(string source)
    {
        if (!SongTypes.Contains(Path.GetExtension(source).ToLower())) throw new Exception("Use an MP3, M4A, WAV, WMA or AAC song.");
        Directory.CreateDirectory(Config.Music);
        string name = Path.GetFileName(source), dest = Path.Combine(Config.Music, name);
        if (!string.Equals(Path.GetFullPath(source), Path.GetFullPath(dest), StringComparison.OrdinalIgnoreCase)) File.Copy(source, dest, true);
        return name;
    }

    // Estimates the tempo from the rhythm of loudness jumps. Returns 0 when it cannot tell.
    public static double DetectBpm(string song) { return DetectBpm(song, new SongPart()); }
    public static double DetectBpm(string song, SongPart part)
    {
        try
        {
            var p = Ffmpeg("-ss " + Number(part.start) + " -i \"" + song + "\" -t " + Number(part.end > 0 ? Math.Min(60, part.end - part.start) : 60) + " -ac 1 -ar 11025 -f s16le -");
            var ms = new MemoryStream(); p.StandardOutput.BaseStream.CopyTo(ms); p.WaitForExit();
            byte[] raw = ms.ToArray(); const int Hop = 128; int n = raw.Length / 2 / Hop;
            if (n < 600) return 0;
            var on = new double[n]; double prev = 0;
            for (int i = 0; i < n; i++)
            {
                double e = 0; for (int j = 0; j < Hop; j++) { double v = BitConverter.ToInt16(raw, (i * Hop + j) * 2) / 32768.0; e += v * v; }
                double l = Math.Log(1e-4 + e / Hop); on[i] = i == 0 ? 0 : Math.Max(0.0, l - prev); prev = l;
            }
            double mean = on.Average(); for (int i = 0; i < n; i++) on[i] -= mean;
            double fps = 11025.0 / Hop, best = 0, bestScore = 0; var ac = new Dictionary<int, double>();
            for (double bpm = 75; bpm <= 165; bpm += 0.5)
            {
                double score = 0;
                for (int k = 1; k <= 8; k++)
                {
                    int lag = (int)Math.Round(k * 60 / bpm * fps); double a;
                    if (!ac.TryGetValue(lag, out a)) { for (int i = lag; i < n; i++) a += on[i] * on[i - lag]; a /= n - lag; ac[lag] = a; }
                    score += a;
                }
                double z = Math.Log(bpm / 118) / 0.5; score *= Math.Exp(-0.5 * z * z);
                if (score > bestScore) { bestScore = score; best = bpm; }
            }
            return best;
        }
        catch (Exception) { return 0; }
    }
}
