using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

[assembly: AssemblyTitle("Waitzilla Setup")]
[assembly: AssemblyProduct("Waitzilla")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

// Installs Waitzilla for the current user, without administrator rights. A copy of this program is the uninstaller.
//   /quiet        no window     /dir=<folder>  install somewhere else     /uninstall  remove the app
public static class Setup
{
    const string App = "Waitzilla", Exe = "Waitzilla.exe", Remover = "Uninstall.exe", Key = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Waitzilla";
    static string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", App);
    static string Self { get { return Assembly.GetExecutingAssembly().Location; } }
    static string Menu { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), App + ".lnk"); } }
    static string Desk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), App + ".lnk"); } }

    [STAThread]
    public static int Main(string[] a)
    {
        bool quiet = a.Contains("/quiet"), remove = a.Contains("/uninstall") || Path.GetFileName(Self).Equals(Remover, StringComparison.OrdinalIgnoreCase);
        string at = a.FirstOrDefault(x => x.StartsWith("/dir=")); if (at != null) dir = Path.GetFullPath(at.Substring(5));
        if (remove) dir = Path.GetDirectoryName(Self);
        try
        {
            if (remove) return Uninstall(quiet);
            if (quiet) { Install(false); return 0; }
            new Application().Run(Window()); return 0;
        }
        catch (Exception x) { if (!quiet) MessageBox.Show(x.Message, App + " Setup"); return 1; }
    }

    static ZipArchive Payload() { return new ZipArchive(Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"), ZipArchiveMode.Read); }

    static void Install(bool desktop)
    {
        CloseApp(); Directory.CreateDirectory(dir);
        long size = 0;
        using (var zip = Payload()) foreach (var e in zip.Entries.Where(e => e.Name != ""))
        {
            string to = Path.Combine(dir, e.FullName.Replace('/', '\\')); Directory.CreateDirectory(Path.GetDirectoryName(to));
            e.ExtractToFile(to, true); size += e.Length;
        }
        File.Copy(Self, Path.Combine(dir, Remover), true);
        Shortcut(Menu); if (desktop) Shortcut(Desk);
        using (var k = Registry.CurrentUser.CreateSubKey(Key))
        {
            k.SetValue("DisplayName", App); k.SetValue("DisplayVersion", "1.1.0"); k.SetValue("DisplayIcon", Path.Combine(dir, Exe)); k.SetValue("InstallLocation", dir);
            k.SetValue("UninstallString", "\"" + Path.Combine(dir, Remover) + "\""); k.SetValue("QuietUninstallString", "\"" + Path.Combine(dir, Remover) + "\" /quiet");
            k.SetValue("EstimatedSize", (int)(size / 1024)); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1);
        }
    }

    static int Uninstall(bool quiet)
    {
        if (!quiet && MessageBox.Show("Remove Waitzilla from this computer?\n\nYour photos, songs, videos and fights are kept.", App, MessageBoxButton.OKCancel) != MessageBoxResult.OK) return 0;
        CloseApp();
        string app = Path.Combine(dir, Exe);                                                     // take Waitzilla out of the AI agents' settings
        if (File.Exists(app)) using (var p = Process.Start(new ProcessStartInfo(app, "--disconnect") { UseShellExecute = false })) p.WaitForExit(15000);
        var folders = new HashSet<string>();
        using (var zip = Payload()) foreach (var e in zip.Entries.Where(e => e.Name != ""))      // only files this installer put there
        {
            string f = Path.Combine(dir, e.FullName.Replace('/', '\\')); if (File.Exists(f)) File.Delete(f);
            for (string d = Path.GetDirectoryName(f); d.Length > dir.Length; d = Path.GetDirectoryName(d)) folders.Add(d);
        }
        foreach (string d in folders.OrderByDescending(d => d.Length)) if (Directory.Exists(d) && !Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d);
        foreach (string s in new[] { Menu, Desk }) if (File.Exists(s) && string.Equals(Target(s), Path.Combine(dir, Exe), StringComparison.OrdinalIgnoreCase)) File.Delete(s);
        Registry.CurrentUser.DeleteSubKeyTree(Key, false);
        if (!quiet) MessageBox.Show("Waitzilla has been removed.", App);
        // a running program can't delete itself, so a hidden prompt does it a moment later; rmdir only removes an empty folder
        Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 3 127.0.0.1 >nul & del \"" + Self + "\" & rmdir \"" + dir + "\"") { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath() });
        return 0;
    }

    // Closes only the copy in the install folder: its window, and dancers on the desktop.
    static void CloseApp()
    {
        string exe = Path.Combine(dir, Exe);
        foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Exe)))
        {
            try
            {
                if (!string.Equals(p.MainModule.FileName, exe, StringComparison.OrdinalIgnoreCase)) continue;
                if (!p.CloseMainWindow() || !p.WaitForExit(3000)) { p.Kill(); p.WaitForExit(3000); }
            }
            catch (System.ComponentModel.Win32Exception) { }
            catch (InvalidOperationException) { }                                                 // already closed
        }
    }

    static object Shell(out Type t) { t = Type.GetTypeFromProgID("WScript.Shell"); return Activator.CreateInstance(t); }
    static object Link(string path) { Type t; object s = Shell(out t); return t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, s, new object[] { path }); }
    static void Shortcut(string path)
    {
        object l = Link(path); Type t = l.GetType();
        t.InvokeMember("TargetPath", BindingFlags.SetProperty, null, l, new object[] { Path.Combine(dir, Exe) });
        t.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, l, new object[] { dir });
        t.InvokeMember("Save", BindingFlags.InvokeMethod, null, l, null);
    }
    static string Target(string path) { object l = Link(path); return (string)l.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, l, null); }

    static Window Window()
    {
        Func<string, Brush> c = s => (Brush)new BrushConverter().ConvertFromString(s);
        var w = new Window { Title = App + " Setup", Width = 460, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.CanMinimize, WindowStartupLocation = WindowStartupLocation.CenterScreen, Background = c("#F3F6FC"), Foreground = c("#14213D"), FontFamily = new FontFamily("Segoe UI"), FontSize = 14 };
        var p = new StackPanel { Margin = new Thickness(28, 24, 28, 28) };
        var head = new TextBlock { Text = "Install Waitzilla", FontSize = 24, FontWeight = FontWeights.Bold };
        var text = new TextBlock { Text = "Fun animations on your desktop while your AI works, so waiting is never boring.", TextWrapping = TextWrapping.Wrap, Foreground = c("#5A6785"), Margin = new Thickness(0, 6, 0, 20) };
        var desk = new CheckBox { Content = "Add a desktop shortcut", IsChecked = true, Foreground = w.Foreground, Margin = new Thickness(0, 0, 0, 20) };
        var go = new Button { Content = "Install", Height = 48, FontSize = 16, FontWeight = FontWeights.SemiBold, Background = c("#FFB800"), BorderBrush = c("#FFB800"), Foreground = w.Foreground, IsDefault = true };
        var round = new Style(typeof(Border)); round.Setters.Add(new Setter(Border.CornerRadiusProperty, new CornerRadius(10))); go.Resources.Add(typeof(Border), round);
        bool done = false;
        go.Click += delegate
        {
            if (done) { Process.Start(new ProcessStartInfo(Path.Combine(dir, Exe)) { WorkingDirectory = dir }); w.Close(); return; }
            bool shortcut = desk.IsChecked == true; go.IsEnabled = desk.IsEnabled = false; go.Content = "Installing...";
            var job = new Thread(() =>
            {
                string problem = null; try { Install(shortcut); } catch (Exception x) { problem = x.Message; }
                w.Dispatcher.BeginInvoke(new Action(delegate
                {
                    go.IsEnabled = true;
                    if (problem != null) { desk.IsEnabled = true; go.Content = "Try again"; text.Text = "Setup couldn't finish: " + problem; return; }
                    done = true; head.Text = "Waitzilla is ready"; text.Text = "You can open it any time from the Start menu."; desk.Visibility = Visibility.Collapsed; go.Content = "Open Waitzilla";
                }));
            });
            job.SetApartmentState(ApartmentState.STA); job.Start();
        };
        p.Children.Add(head); p.Children.Add(text); p.Children.Add(desk); p.Children.Add(go); w.Content = p; return w;
    }
}
