using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

// The dancers on the desktop: transparent, always on top, and clicks pass through.
// Open while a fresh marker file exists; re-reads the settings whenever they change.
public class Overlay : Window
{
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);

    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);

    readonly Stage stage = new Stage();
    readonly MediaPlayer player = new MediaPlayer(); readonly PartLoop part;
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly string[] shown = new string[Dance.MaxPeople];
    Config cfg; string song; DateTime read; double songLead; bool working = true, welcome = true, paused; double nextCheck;

    public Overlay()
    {
        Title = "Waitzilla overlay"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        Topmost = true; ShowInTaskbar = false; ShowActivated = false; ResizeMode = ResizeMode.NoResize; IsHitTestVisible = false; Opacity = 0;
        Content = stage;
        part = new PartLoop(player);
        player.MediaOpened += delegate { part.Restart(); if (!paused) player.Play(); };
        player.MediaEnded += delegate { part.Restart(); player.Play(); };
        Apply();
        SourceInitialized += delegate
        {
            IntPtr h = new WindowInteropHelper(this).Handle;   // click-through, no Alt+Tab entry, never takes focus
            SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x20 | 0x80 | 0x08000000);
        };
        var timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(30) };
        timer.Tick += delegate
        {
            double t = clock.Elapsed.TotalSeconds;
            if (t >= nextCheck) { working = Working(); welcome = Welcome(); if (File.GetLastWriteTimeUtc(Config.FilePath) != read) Apply(); nextCheck = t + 0.3; }
            Opacity = Math.Max(0.0, Math.Min(1.0, Opacity + (working && welcome ? 0.08 : -0.08)));
            player.Volume = cfg.mute ? 0 : Opacity * cfg.volume;
            if (!working && Opacity <= 0) { timer.Stop(); player.Close(); Close(); return; }
            if (paused != Opacity <= 0 && song != null) { paused = !paused; if (paused) player.Pause(); else player.Play(); }   // silent while hidden
            if (song != null && !paused && part.Over) part.Restart();
            if (Opacity > 0) stage.Tick(t + Lead(t), cfg.bpm);
        };
        timer.Start();
    }

    // Our own songs start exactly on a beat, so follow the player and land every move on it. Added songs may start anywhere.
    double Lead(double t)
    {
        if (song == null || paused || !(Path.GetFileName(song).StartsWith("zz-") || Path.GetFileName(song) == stage.Dance.Song) || player.Position <= TimeSpan.Zero) return songLead;
        double off = player.Position.TotalSeconds - t - songLead;
        return songLead += Math.Abs(off) > 0.2 ? off : off * 0.05;       // small steps, because the player reports its position unevenly
    }

    void Apply()
    {
        read = File.GetLastWriteTimeUtc(Config.FilePath); cfg = Config.Load(); FightSong.Refresh(cfg);
        stage.Dance = Dance.Get(cfg);
        for (int i = 0; i < stage.Dance.Roles.Length; i++)
        {
            string key = cfg.Dancer(i) + "|" + cfg.Cut(i) + "|" + Character.For(cfg, i).Id;   // the stand-in depends on the dance
            if (shown[i] != key) { stage.Cast(i, Media.ForRole(cfg, i)); shown[i] = key; }
        }
        Rect a = SystemParameters.WorkArea; double tall = 190 * cfg.size;
        double w = stage.Dance.Wide * tall, h = tall * 1.28 + 14, fit = Math.Min(1.0, (a.Width - 20) / w);
        Width = w * fit; Height = h * fit;
        Left = a.Left + 10 + (a.Width - 20 - Width) * cfg.posX; Top = a.Top + (a.Height - Height) * cfg.posY;
        string next = cfg.SongPath(); var now = cfg.Part(Path.GetFileName(next)); bool moved = now.start != part.Part.start || now.end != part.Part.end; part.Part = now;
        if (next != song) { song = next; player.Close(); if (song != null) { paused = false; player.Open(new Uri(song)); } }   // plays once it is open
        else if (moved && song != null) part.Restart();
    }

    // Is a chosen program in front? Waitzilla itself counts, so changes can be seen while editing.
    bool Welcome()
    {
        if (cfg.apps.Count == 0) return true;
        int pid; GetWindowThreadProcessId(GetForegroundWindow(), out pid);
        try
        {
            using (var p = Process.GetProcessById(pid))
                return cfg.apps.Contains(p.ProcessName, StringComparer.OrdinalIgnoreCase) || p.ProcessName.StartsWith("Waitzilla", StringComparison.OrdinalIgnoreCase);
        }
        catch (ArgumentException) { return welcome; }                       // the window closed just now
    }

    bool Working()
    {
        try { return Directory.GetFiles(Config.State, "*.on").Any(f => File.GetLastWriteTime(f) > DateTime.Now.AddMinutes(-cfg.maxMinutes)); }
        catch (IOException) { return false; }
    }
}

public static class Launcher
{
    public const string MutexName = "Local\\ClaudeDanceOverlay";

    public static bool Dancing { get { Mutex m; if (!Mutex.TryOpenExisting(MutexName, out m)) return false; m.Dispose(); return true; } }

    public static void Stop()
    {
        if (Directory.Exists(Config.State)) foreach (string f in Directory.GetFiles(Config.State, "*.on")) File.Delete(f);
    }

    // If the dancers are already out, the marker keeps them there; otherwise this opens them.
    public static void Start()
    {
        Directory.CreateDirectory(Config.State);
        File.WriteAllText(Path.Combine(Config.State, "manual.on"), "");
        Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "--overlay"));
    }
}
