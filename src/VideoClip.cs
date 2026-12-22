using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// A video the user added. Its pictures are in clips\<id>, its sound (if any) is a song in the music folder.
public class VideoClip
{
    public string id = "", name = "", song = "";
    public static readonly string[] Types = { ".mp4", ".mov", ".mkv", ".webm", ".avi", ".wmv", ".m4v" };
    public const int Fps = 15, Longest = 30, Tall = 320;
    const double Near = 34;                                                   // how different from the background a pixel may be and still count as background

    static readonly Dictionary<string, string[]> files = new Dictionary<string, string[]>();
    static string Dir(string id) { return Path.Combine(Config.Data, "clips", id); }
    public static string[] Files(string id)
    {
        string[] f; if (files.TryGetValue(id, out f)) return f;
        return files[id] = Directory.Exists(Dir(id)) ? Directory.GetFiles(Dir(id), "f*.png").OrderBy(x => x, StringComparer.Ordinal).ToArray() : new string[0];
    }
    public static BitmapSource Read(string file)
    {
        using (var s = File.OpenRead(file)) { var b = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad); b.Freeze(); return b; }
    }

    static string Ffmpeg(string args)
    {
        try
        {
            using (var p = Process.Start(new ProcessStartInfo("ffmpeg", "-hide_banner -loglevel error -nostdin -y " + args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true })) { string said = p.StandardError.ReadToEnd(); p.WaitForExit(); return p.ExitCode == 0 ? null : said; }
        }
        catch (System.ComponentModel.Win32Exception) { throw new Exception("Adding videos needs the free program FFmpeg. Install it with \"winget install ffmpeg\", then open Waitzilla again."); }
    }

    // Turns the first seconds of a video into pictures without their background. plain says whether the background could be removed.
    public static VideoClip Import(string source, Action<string> tell, out bool plain)
    {
        if (!Types.Contains(Path.GetExtension(source).ToLower())) throw new Exception("Use an MP4, MOV, MKV, WebM, AVI or WMV video.");
        var clip = new VideoClip { id = "clip-" + Guid.NewGuid().ToString("N").Substring(0, 8), name = Path.GetFileNameWithoutExtension(source) }; if (clip.name.Length > 30) clip.name = clip.name.Substring(0, 30).Trim();
        string dir = Dir(clip.id), sound = Path.Combine(Config.Music, clip.id + ".m4a"); Directory.CreateDirectory(dir);
        try
        {
            tell("Reading the video...");
            Ffmpeg("-t " + Longest + " -i \"" + source + "\" -an -vf \"fps=" + Fps + ",scale=-2:'min(" + Tall + ",ih)'\" -pix_fmt rgba \"" + Path.Combine(dir, "f%04d.png") + "\"");
            string[] all = Directory.GetFiles(dir, "f*.png").OrderBy(x => x, StringComparer.Ordinal).ToArray(); if (all.Length == 0) throw new Exception("That video could not be read.");
            Directory.CreateDirectory(Config.Music); Ffmpeg("-t " + Longest + " -i \"" + source + "\" -vn -c:a aac -b:a 160k \"" + sound + "\"");                 // fails when there is no sound, which is fine
            if (File.Exists(sound) && new FileInfo(sound).Length > 2000) clip.song = Path.GetFileName(sound); else File.Delete(sound);

            int w, h; Pixels(all[0], out w, out h); double[][] back = Background(all, w, h, out plain);
            if (plain) Cut(all, w, h, back, tell);
            files.Remove(clip.id); return clip;
        }
        catch (Exception) { Directory.Delete(dir, true); if (File.Exists(sound)) File.Delete(sound); throw; }
    }

    public void Delete()
    {
        files.Remove(id); if (Directory.Exists(Dir(id))) Directory.Delete(Dir(id), true);
        try { if (song != "") File.Delete(Path.Combine(Config.Music, song)); } catch (IOException) { }                                   // still playing
    }

    static byte[] Pixels(string file, out int w, out int h)
    {
        var b = new FormatConvertedBitmap(Read(file), PixelFormats.Bgra32, null, 0); w = b.PixelWidth; h = b.PixelHeight; var d = new byte[w * h * 4]; b.CopyPixels(d, w * 4, 0); return d;
    }
    static void Write(string file, BitmapSource b) { var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using (var s = File.Create(file)) e.Save(s); }

    // The usual colour of each corner through the video, and whether the edges of the picture mostly have those colours.
    static double[][] Background(string[] all, int w, int h, out bool plain)
    {
        int n = Math.Min(15, all.Length), ww, hh; var some = Enumerable.Range(0, n).Select(i => Pixels(all[i * all.Length / n], out ww, out hh)).ToArray();
        if (some.All(d => d[3] < 40 && d[(w - 1) * 4 + 3] < 40)) { plain = false; return null; }                                          // already see-through
        int[] corner = { 0, w - 4, (h - 4) * w, h * w - 4 };
        var back = corner.Select(c => Enumerable.Range(0, 3).Select(k => { var v = some.Select(d => { double sum = 0; for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++) sum += d[(c + y * w + x < w * h ? c + y * w + x : c) * 4 + k]; return sum / 16; }).OrderBy(x => x).ToArray(); return v[v.Length / 2]; }).ToArray()).ToArray();
        long same = 0, seen = 0;
        foreach (var d in some) for (int i = 0; i < w * h; i++) { int x = i % w, y = i / w; if (x > 1 && x < w - 2 && y > 1 && y < h - 2) { i += w - 5; continue; } seen++; if (Far(d, i, back) < Near * 1.3) same++; }
        plain = same > seen * 0.7; return back;
    }
    static double Far(byte[] d, int i, double[][] back)
    {
        double best = 1e9; foreach (var c in back) { double b = d[i * 4] - c[0], g = d[i * 4 + 1] - c[1], r = d[i * 4 + 2] - c[2]; best = Math.Min(best, b * b + g * g + r * r); } return Math.Sqrt(best);
    }

    static void Cut(string[] all, int w, int h, double[][] back, Action<string> tell)
    {
        int x0 = w, y0 = h, x1 = -1, y1 = -1, done = 0; var gate = new object(); var few = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) };
        bool key = back.All(c => c.Max() - c.Min() > 70), green = key && back.All(c => c[1] > c[0] + 40 && c[1] > c[2] + 40);               // a coloured screen: clear it between arms and legs too
        Parallel.ForEach(all, few, file =>
        {
            int ww, hh; var d = Pixels(file, out ww, out hh); var seen = new bool[w * h]; var stack = new Stack<int>(); double soft = Near * 1.9;
            Action<int> visit = i => { if (seen[i]) return; seen[i] = true; double q = Far(d, i, back); if (q < Near) stack.Push(i); else if (q < soft) d[i * 4 + 3] = (byte)(255 * (q - Near) / (soft - Near)); };
            var gone = new List<int>();
            for (int x = 0; x < w; x++) { visit(x); visit((h - 1) * w + x); } for (int y = 0; y < h; y++) { visit(y * w); visit(y * w + w - 1); }
            if (key) for (int i = 0; i < w * h; i++) if (!seen[i] && Far(d, i, back) < Near) visit(i);
            while (stack.Count > 0) { int i = stack.Pop(), x = i % w, y = i / w; gone.Add(i); if (x > 0) visit(i - 1); if (x < w - 1) visit(i + 1); if (y > 0) visit(i - w); if (y < h - 1) visit(i + w); }
            foreach (int i in gone) d[i * 4 + 3] = 0;
            if (green) for (int i = 0; i < w * h; i++) d[i * 4 + 1] = Math.Min(d[i * 4 + 1], Math.Max(d[i * 4], d[i * 4 + 2]));             // no green edges
            Media.DropSpecks(d, w, h); int a0 = w, b0 = h, a1 = -1, b1 = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (d[(y * w + x) * 4 + 3] > 40) { if (x < a0) a0 = x; if (x > a1) a1 = x; if (y < b0) b0 = y; if (y > b1) b1 = y; }
            Write(file, BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, d, w * 4));
            lock (gate) { x0 = Math.Min(x0, a0); y0 = Math.Min(y0, b0); x1 = Math.Max(x1, a1); y1 = Math.Max(y1, b1); if (++done % 15 == 0) tell("Removing the background: " + done * 100 / all.Length + "%"); }
        });
        if (x1 < 0) throw new Exception("Nothing was left after removing the background. Try a video where the person stands out from it.");
        var box = new Int32Rect(x0, y0, x1 - x0 + 1, y1 - y0 + 1); tell("Almost done...");
        Parallel.ForEach(all, few, file => { var b = new CroppedBitmap(Read(file), box); b.Freeze(); Write(file, b); });                     // trim them all to one shared box
    }
}
