using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

// The part of a song that plays, in seconds. An end of 0 means the end of the song.
public class SongPart
{
    public double start, end;
    public const double Shortest = 3;
    public bool Whole { get { return start <= 0 && end <= 0; } }

    public static string Clock(double s) { int n = (int)Math.Round(s * 10); return n / 600 + ":" + (n % 600 / 10).ToString("00") + (n % 10 == 0 ? "" : "." + n % 10); }
    // Reads 1:05, 1:05.5 or 65. Returns -1 when it isn't a time.
    public static double Read(string text)
    {
        var p = text.Trim().Replace(',', '.').Split(':'); double all = 0; if (p.Length > 3) return -1;
        foreach (string x in p) { double v; if (!double.TryParse(x, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out v)) return -1; all = all * 60 + v; }
        return all;
    }
}

// Keeps a player inside the chosen part.
public class PartLoop
{
    readonly MediaPlayer player; readonly Stopwatch since = Stopwatch.StartNew(); public SongPart Part = new SongPart();
    public PartLoop(MediaPlayer p) { player = p; }
    public void Restart() { player.Position = TimeSpan.FromSeconds(Part.start); since.Restart(); }
    // The player still reports its old place for a moment after a jump, so don't look again straight away.
    public bool Over { get { return Part.end > 0 && since.ElapsedMilliseconds > 400 && player.Position.TotalSeconds >= Part.end; } }
}

// The whole song as a sound wave, with the chosen part lit up. Drag either end, or the middle to slide the part along.
public class PartBar : FrameworkElement
{
    public double Length, From, To, Head = -1; public double[] Wave;
    public event Action Moved, FromSet, ToSet;
    int drag; double grab;                     // 1: the start, 2: the end, 3: the whole part
    static readonly Brush Lit = Solid(0x2F, 0x5B, 0xD8), Dim = Solid(0xC3, 0xCE, 0xE4), Tint = Solid(0xE4, 0xEC, 0xFF), Now = Solid(0xFF, 0xB8, 0x00);
    static Brush Solid(byte r, byte g, byte b) { var x = new SolidColorBrush(Color.FromRgb(r, g, b)); x.Freeze(); return x; }

    public PartBar() { Height = 64; Cursor = Cursors.SizeWE; }
    double X(double s) { return Length <= 0 ? 0 : 6 + (ActualWidth - 12) * s / Length; }
    double Seconds(double x) { return Length <= 0 ? 0 : Math.Max(0.0, Math.Min(Length, (x - 6) / (ActualWidth - 12) * Length)); }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight; if (w < 20) return;
        dc.DrawRoundedRectangle(Brushes.White, new Pen(Dim, 1), new Rect(0.5, 0.5, w - 1, h - 1), 10, 10); if (Length <= 0) return;
        double a = X(From), b = X(To); dc.DrawRectangle(Tint, null, new Rect(a, 1, Math.Max(0.0, b - a), h - 2));
        int bars = (int)((w - 12) / 4);
        for (int i = 0; i < bars; i++)
        {
            double x = 6 + i * 4, v = Wave == null || Wave.Length == 0 ? 0.12 : Wave[Math.Min(Wave.Length - 1, i * Wave.Length / bars)], tall = Math.Max(2.0, v * (h - 18));
            dc.DrawRectangle(x + 1 >= a && x + 1 <= b ? Lit : Dim, null, new Rect(x, (h - tall) / 2, 2.4, tall));
        }
        foreach (double x in new[] { a, b }) { dc.DrawRectangle(Lit, null, new Rect(x - 1.5, 0, 3, h)); dc.DrawRoundedRectangle(Lit, new Pen(Brushes.White, 1.5), new Rect(x - 5, h / 2 - 12, 10, 24), 5, 5); }
        if (Head >= 0) dc.DrawRectangle(Now, null, new Rect(X(Head) - 1, 1, 2, h - 2));
    }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (Length <= SongPart.Shortest) return; double x = e.GetPosition(this).X, a = Math.Abs(x - X(From)), b = Math.Abs(x - X(To));
        bool whole = From <= 0 && To >= Length;
        drag = Math.Min(a, b) > 12 && x > X(From) && x < X(To) && !whole ? 3 : a < b ? 1 : 2; grab = Seconds(x) - From; CaptureMouse(); if (drag != 3) To1(x);
    }
    protected override void OnMouseMove(MouseEventArgs e) { if (drag != 0) To1(e.GetPosition(this).X); }
    void To1(double x)
    {
        double s = Math.Round(Seconds(x), 1), size = To - From;
        if (drag == 1) From = Math.Max(0.0, Math.Min(s, To - SongPart.Shortest)); else if (drag == 2) To = Math.Min(Length, Math.Max(s, From + SongPart.Shortest));
        else { From = Math.Max(0.0, Math.Min(Length - size, Math.Round(Seconds(x) - grab, 1))); To = From + size; }
        InvalidateVisual(); if (Moved != null) Moved();
    }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { int d = drag; if (d == 0) return; drag = 0; ReleaseMouseCapture(); var then = d == 2 ? ToSet : FromSet; if (then != null) then(); }
    protected override void OnLostMouseCapture(MouseEventArgs e) { if (drag != 0) { drag = 0; if (FromSet != null) FromSet(); } }
}
