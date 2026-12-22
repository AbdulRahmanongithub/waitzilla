using System;
using System.IO;
using System.Threading;
using System.Windows;

// Waitzilla: fun on the desktop while an AI works. Pick an animation, edit it, choose a song.
//   Waitzilla.exe             the app window
//   Waitzilla.exe --overlay   the animation on the desktop
// For testing: --set-dancer <1-6> <picture>, --set-song <file>, --snapshot <png> <dance id> <beat> <tab 0-3>
public static class Program
{
    [STAThread]
    public static int Main(string[] a)
    {
        if (a.Length == 1 && a[0] == "--overlay")
        {
            bool first;
            using (var m = new Mutex(true, Launcher.MutexName, out first)) if (first) { new Application().Run(new Overlay()); m.ReleaseMutex(); }
            return 0;
        }
        if (a.Length == 1 && a[0] == "--disconnect") { foreach (var g in Agent.All()) g.Set(false, false); return 0; }   // the uninstaller runs this
        if (a.Length == 5 && a[0] == "--snapshot") { new MainWindow().Snapshot(a[1], a[2], double.Parse(a[3]), int.Parse(a[4])); return 0; }
        if (a.Length > 1)
        {
            var c = Config.Load();
            if (a[0] == "--set-dancer") c.SetDancer(int.Parse(a[1]) - 1, Media.ImportPicture(a[2]));
            if (a[0] == "--set-song") { c.song = Media.ImportSong(a[1]); double b = Media.DetectBpm(Path.Combine(Config.Music, c.song)); if (b > 0) c.bpm = b; }
            c.Save(); return 0;
        }
        var app = new Application();
        app.DispatcherUnhandledException += (s, e) => { e.Handled = true; MessageBox.Show("Something went wrong: " + e.Exception.Message, "Waitzilla"); };
        var w = new MainWindow(); w.ContentRendered += delegate { w.Welcome(); };
        app.Run(w);
        return 0;
    }
}
