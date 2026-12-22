using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

public class Dance
{
    public string Id, Name, About, Song; public string[] Roles; public double Wide;   // Wide: scene width in dancer heights
    public static readonly Dance[] All =
    {
        new Dance { Id = StickFight, Name = "Stickman fight", About = "A glowing hero against an army of shadows, with swords, guns and a scythe. Choose the scenes yourself.", Roles = new string[0], Wide = 2.7 },
        new Dance { Id = "wheelchair", Name = "Wheelchair duet", About = "One person rolls and pops wheelies in the chair while the other moves around them.", Roles = new[] { "In the wheelchair", "On foot" }, Wide = 2.7 },
        new Dance { Id = "party", Name = "Street party", About = "Both jump together with big, fast steps.", Roles = new[] { "Left", "Right" }, Wide = 2.3 },
        new Dance { Id = "mirror", Name = "Mirror duet", About = "Two people mirror each other and swap places.", Roles = new[] { "Left", "Right" }, Wide = 2.4 },
        new Dance { Id = "solo", Name = "Solo spotlight", About = "One person glides, spins and jumps in a spotlight.", Roles = new[] { "Star" }, Wide = 1.9 },
        new Dance { Id = "free", Name = "Freestyle", About = "Each person sways, waves, hops and spins on the spot.", Roles = new[] { "Left", "Right" }, Wide = 2.3 },
        new Dance { Id = CatVibe, Name = "Cat vibe", About = "A cat sits and bobs its head to the beat.", Roles = new[] { "Vibing" }, Wide = 1.35, Song = "zz-polka-cat.wav" },
    };
    public const string CatVibe = "catvibe", StickFight = "stickfight";   // no roles: the stickmen are drawn by Fight
    public const int MaxPeople = 6;
    public string[] Clip;    // set only for the user's own videos: the picture files
    public Tweak Edit = new Tweak();   // the user's changes
    public string[] Scenes;  // set only for stickman fights
    public static bool IsFight(Config c) { return c.dance == StickFight || c.fights.Any(f => f.id == c.dance); }
    public static Dance Get(Config c)
    {
        var clip = c.clips.FirstOrDefault(v => v.id == c.dance);
        if (clip != null)
        {
            string[] f = VideoClip.Files(clip.id); var first = f.Length == 0 ? null : VideoClip.Read(f[0]);
            return new Dance { Id = clip.id, Name = clip.name, About = "Your own video.", Song = clip.song == "" ? null : clip.song, Roles = new string[0], Clip = f, Wide = first == null ? 1 : Math.Max(0.6, 1.2 * first.PixelWidth / first.PixelHeight + 0.05), Edit = c.Edit(clip.id) };
        }
        var own = c.fights.FirstOrDefault(f => f.id == c.dance);
        if (own == null)
        {
            var d = All.FirstOrDefault(x => x.Id == c.dance) ?? All[0];
            return new Dance { Id = d.Id, Name = d.Name, About = d.About, Song = d.Song, Roles = d.Roles, Wide = d.Wide, Scenes = d.Id == StickFight ? Fight.Order(c) : null, Edit = c.Edit(d.Id) };
        }
        return new Dance { Id = own.id, Name = own.name, About = "Your own fight.", Roles = new string[0], Wide = 2.7, Scenes = Fight.Order(c), Edit = c.Edit(own.id) };
    }
}

// One performer's position and bend at a moment. Distances are in dancer heights.
// Act and Dir choose drawn poses, for characters that have them.
public class Pose { public double X, Hop, Flip = 1, Sway, Hip, Wave, Lean, Squash = 1, Dir = 1; public bool Mirror; public string Act = "sway"; }

// Draws the chosen dance. Pictures are drawn as thin horizontal strips that get bent, so a flat image moves.
public class Stage : FrameworkElement
{
    const int Strips = 28;
    readonly List<BitmapSource>[] cast = Enumerable.Range(0, Dance.MaxPeople).Select(i => new List<BitmapSource>()).ToArray();
    double time, beat, tall; BitmapSource frame; string frameFile;
    public Stage() { RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality); }
    public Dance Dance = Dance.All[0];
    public List<BitmapSource> People(int role) { return cast[role]; }
    public void Cast(int role, List<BitmapSource> frames) { cast[role] = frames; InvalidateVisual(); }
    public void Tick(double t, double bpm) { time = t; beat = t * bpm / 60 * (Dance.Scenes == null ? Dance.Edit.speed : 1); InvalidateVisual(); }

    static double Ease(double x) { x = Math.Max(0.0, Math.Min(1.0, x)); return x * x * (3 - 2 * x); }
    static double Spin(double at, double from, double to, int turns) { return at < from || at >= to ? 1 : Math.Cos(Ease((at - from) / (to - from)) * turns * 2 * Math.PI); }

    protected override void OnRender(DrawingContext dc)
    {
        if (!Dance.Edit.flip) { Show(dc); return; }
        dc.PushTransform(new ScaleTransform(-1, 1, ActualWidth / 2, 0)); Show(dc); dc.Pop();
    }
    void Show(DrawingContext dc)
    {
        tall = Math.Min(ActualWidth / Dance.Wide, (ActualHeight - 14) / 1.28);
        if (tall < 10) return;
        if (Dance.Clip != null)
        {
            if (Dance.Clip.Length == 0) return;
            double seconds = time * (Dance.Song == null ? Dance.Edit.speed : 1); int n = (int)Math.Floor(seconds * VideoClip.Fps) % Dance.Clip.Length; string file = Dance.Clip[n < 0 ? n + Dance.Clip.Length : n];
            if (file != frameFile) { try { frame = VideoClip.Read(file); frameFile = file; } catch (System.IO.IOException) { return; } }                                    // one picture in memory at a time; none left if just deleted
            double high = tall * 1.2, across = high * frame.PixelWidth / frame.PixelHeight; dc.DrawImage(frame, new Rect((ActualWidth - across) / 2, ActualHeight - 12 - high, across, high)); return;
        }
        double cx = ActualWidth / 2, floor = ActualHeight - 12;
        double s = Math.Sin(beat * Math.PI), b = Math.Abs(s), at = beat % 8, arc = Math.Pow(Math.Sin(at / 8 * Math.PI), 2);   // arc: out and back once per phrase
        int phrase = (int)Math.Floor(beat / 8) & 3;
        Pose p = new Pose { Squash = 0.93 + 0.07 * b }, q = new Pose { Squash = 0.93 + 0.07 * b };
        switch (Dance.Scenes != null ? "fight" : Dance.Id)
        {
            case "wheelchair":
                double roll = 0, tip = 0;
                p.X = -0.62; q.X = 0.62; p.Sway = 0.05; p.Hip = 0.02; q.Hip = 0.05; q.Sway = 0.05; q.Act = new[] { "wave", "jump", "walk", "spin" }[phrase]; q.Dir = at < 4 ? -1 : 1;
                if (phrase == 0) { roll = -0.28 * arc; q.X -= 0.5 * arc; q.Wave = 0.05; }                              // chair rolls away, dancer follows
                else if (phrase == 1) { tip = -17 * Math.Pow(Math.Abs(Math.Sin(beat * Math.PI / 2)), 1.5) * Ease(at) * Ease(8 - at); q.Hop = 0.08 * b; q.Sway = 0.1; }   // wheelies
                else if (phrase == 2) { q.X -= 1.25 * arc; roll = 0.45 * arc; q.Flip = Spin(at, 2.5, 5.5, 1); }         // they cross
                else { roll = 0.12 * Math.Sin(beat * Math.PI / 2) * Ease(at) * Ease(8 - at); q.Flip = Spin(at, 4, 7, 2); q.Hip = 0.08; }   // rocking, big spin
                Chair(dc, cast[0], cx + (p.X + roll) * tall, floor, roll, tip, p);
                Person(dc, cast[1], cx + q.X * tall, floor, tall * 0.98, q, 1);
                return;
            case "party":
                Confetti(dc);
                for (int i = 0; i < 2; i++)
                {
                    var o = i == 0 ? p : q; double side = i == 0 ? -1 : 1; o.X = 0.55 * side; o.Act = new[] { "jump", "hips", "jump", "kick" }[phrase];
                    if (phrase == 0) { o.Hop = 0.13 * b; o.Sway = 0.09; }
                    else if (phrase == 1) { o.X += 0.16 * s; o.Hip = 0.1; o.Lean = 0.08 * s; }
                    else if (phrase == 2) { o.Hop = 0.18 * Math.Pow(Math.Abs(Math.Sin(beat * Math.PI / 2)), 0.8); o.Wave = 0.05; }
                    else { o.Hop = 0.06 * b; o.Hip = 0.07; o.Flip = Spin(at, i == 0 ? 1 : 4, i == 0 ? 3.5 : 6.5, 1); }
                }
                break;
            case "mirror":
                p.X = -0.55; p.Sway = 0.09; p.Hip = 0.05; p.Act = new[] { "sway", "wave", "walk", "spin" }[phrase]; p.Dir = at < 4 ? 1 : -1;
                if (phrase == 1) { p.Lean = 0.14 * arc; p.Wave = 0.05; }
                if (phrase == 2) p.X = -0.55 + 1.1 * (Ease(at / 3) - Ease((at - 5) / 3));                             // swap and swap back
                if (phrase == 3) { p.Flip = Spin(at, 2, 5, 1); p.X = -0.55 - 0.08 * arc; }
                q = new Pose { X = -p.X, Sway = -p.Sway, Hip = -p.Hip, Wave = -p.Wave, Lean = -p.Lean, Flip = p.Flip, Mirror = true, Squash = p.Squash, Act = p.Act, Dir = p.Dir };
                break;
            case "solo":
                dc.DrawEllipse(new RadialGradientBrush(Color.FromArgb(150, 255, 225, 120), Color.FromArgb(0, 255, 225, 120)), null, new Point(cx, floor), tall * 0.8, 12);
                p.Act = new[] { "hips", "walk", "spin", "jump" }[phrase]; p.Dir = Math.Cos(at / 8 * 2 * Math.PI);
                if (phrase == 0) { p.Sway = 0.08; p.Hip = 0.06; }
                else if (phrase == 1) { p.X = 0.36 * Math.Sin(at / 8 * 2 * Math.PI); p.Lean = -0.1 * Math.Cos(at / 8 * 2 * Math.PI) * Ease(at) * Ease(8 - at); }
                else if (phrase == 2) { p.Flip = Spin(at, 1, 6, 3); p.Hip = 0.05; }
                else { p.Hop = 0.17 * b; p.Wave = 0.06; }
                Person(dc, cast[0], cx + p.X * tall, floor, tall, p, 1);
                return;
            case Dance.CatVibe:
                Person(dc, cast[0], cx, floor, tall, new Pose { Sway = 0.08, Hip = 0.03 }, 1);                          // the cat has its own move; anyone else sways
                return;
            case "fight":
                double wide = Math.Min(ActualWidth, tall * 2.7), high = Math.Min(ActualHeight, tall * 1.28 + 14); Fight.Draw(dc, new Rect(cx - wide / 2, ActualHeight - high, wide, high), beat, Dance.Scenes, Dance.Edit); return;
            default:
                for (int i = 0; i < 2; i++)
                {
                    var o = i == 0 ? p : q; o.X = i == 0 ? -0.55 : 0.55; int m = (phrase + i) & 3; o.Act = new[] { "sway", "wave", "jump", "spin" }[m];
                    if (m == 0) { o.Sway = 0.07; o.Hip = 0.05; } else if (m == 1) { o.Wave = 0.075; o.Hip = 0.03; }
                    else if (m == 2) { o.Sway = 0.11; o.Hop = 0.1 * b; } else { o.Hip = 0.07; o.Flip = Spin(at, 2, 6, 2); }
                }
                break;
        }
        Person(dc, cast[0], cx + p.X * tall, floor, tall, p, 1);
        Person(dc, cast[1], cx + q.X * tall, floor, tall, q, 1);
    }

    // show: how much of the picture to draw, from the head down.
    void Person(DrawingContext dc, List<BitmapSource> frames, double cx, double floor, double size, Pose p, double show)
    {
        if (frames.Count == 0) return;
        double big = Dance.Edit.move; if (big != 1) p = new Pose { X = p.X, Hop = p.Hop * big, Flip = p.Flip, Sway = p.Sway * big, Hip = p.Hip * big, Wave = p.Wave * big, Lean = p.Lean * big, Squash = 1 - (1 - p.Squash) * big, Dir = p.Dir, Mirror = p.Mirror, Act = p.Act };
        var drawn = frames as Performer; var bop = frames as Bopper; bool turned = p.Mirror;
        bool moving = frames.Count > 1 || drawn != null;                   // GIFs and drawn poses already dance, so bend them less
        BitmapSource img;
        if (drawn != null) { bool m; img = drawn.At(p, beat, out m); turned ^= m; } else if (bop != null) img = bop.At(beat); else img = frames[(int)(time * 15) % frames.Count];
        double h = size, w = h * img.PixelWidth / img.PixelHeight, most = tall * 1.05;
        if (w > most) { h *= most / w; w = most; }
        double s = Math.Sin(beat * Math.PI), k = bop != null ? 0 : moving ? 0.4 : 1, flip = Math.Abs(p.Flip) < 0.08 ? (p.Flip < 0 ? -0.08 : 0.08) : p.Flip;
        if (show >= 1)
        {
            double shade = 1 - p.Hop * 2.5;
            dc.DrawEllipse(new SolidColorBrush(Color.FromArgb((byte)(80 * shade), 0, 0, 0)), null, new Point(cx, floor), Math.Min(w, h * 0.7) * 0.42 * shade, 7 * shade);
        }
        Func<double, double> bend = u => k * h * (p.Sway * s * Math.Pow(u, 1.3) - p.Hip * s * Math.Sin(Math.PI * u) + p.Wave * u * Math.Sin(beat * Math.PI - u * 4) + p.Lean * u);
        double sx = (turned ? -flip : flip) * (2 - p.Squash), cut = 1 - show; var full = new Rect(-w / 2, -show * h, w, h);
        for (int i = 0; i < Strips; i++)
        {
            double u0 = show * i / Strips, u1 = show * (i + 1) / Strips, d0 = bend(u0), slope = (bend(u1) - d0) / (-(u1 - u0) * h);
            dc.PushTransform(new MatrixTransform(sx, 0, slope, p.Squash, cx + d0 + slope * u0 * h, floor - p.Hop * h));
            dc.PushClip(new RectangleGeometry(new Rect(-w / 2, -u1 * h - 0.5, w, (u1 - u0) * h + 2)));
            dc.DrawImage(img, full);
            dc.Pop(); dc.Pop();
        }
    }

    static Pen P(string c, double w) { return new Pen((Brush)new BrushConverter().ConvertFromString(c), w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; }

    // A side-on wheelchair facing right. The seated picture shows head to thighs; a lap blanket covers the rest.
    void Chair(DrawingContext dc, List<BitmapSource> who, double x, double floor, double roll, double tip, Pose p)
    {
        double z = tall / 100, r = 25; Func<double, double, Point> at = (a, c) => new Point(a, c);
        dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(80, 0, 0, 0)), null, at(x + 8 * z, floor), 42 * z, 7);
        dc.PushTransform(new TranslateTransform(x, floor)); dc.PushTransform(new ScaleTransform(z, z));
        dc.PushTransform(new RotateTransform(tip, -10, -r));                                           // tips back about the big axle
        Pen frame = P("#2F6F8F", 3.4), dark = P("#23303B", 2.6);
        dc.DrawEllipse(null, P("#8094A0", 2.4), at(-6, -r), r - 2, r - 2);                             // far wheel
        dc.DrawLine(frame, at(-20, -82), at(-15, -32)); dc.DrawLine(dark, at(-28, -83), at(-19, -82));  // back post and handle
        dc.DrawRoundedRectangle((Brush)new BrushConverter().ConvertFromString("#E08A3C"), null, new Rect(-19, -74, 7, 40), 3, 3);
        dc.DrawRoundedRectangle((Brush)new BrushConverter().ConvertFromString("#E08A3C"), null, new Rect(-17, -36, 40, 7), 3, 3);
        dc.DrawLine(frame, at(-15, -30), at(23, -30)); dc.DrawLine(frame, at(23, -30), at(33, -8)); dc.DrawLine(frame, at(33, -7), at(44, -7));
        dc.Pop(); dc.Pop(); dc.Pop();

        double rad = tip * Math.PI / 180;                                                              // keep the person on the tipped seat
        double px = 1 * z + 10 * z, py = -34 * z + r * z;
        double sx = x - 10 * z + px * Math.Cos(rad) - py * Math.Sin(rad), sy = floor - r * z + px * Math.Sin(rad) + py * Math.Cos(rad);
        dc.PushTransform(new RotateTransform(tip, sx, sy));
        p.Act = "sit";
        if (who is Performer) Person(dc, who, sx, sy, tall * 0.92, p, 0.85); else Person(dc, who, sx, sy, tall * 0.98, p, 0.62);
        dc.Pop();

        dc.PushTransform(new TranslateTransform(x, floor)); dc.PushTransform(new ScaleTransform(z, z)); dc.PushTransform(new RotateTransform(tip, -10, -r));
        double sway = 1.5 * Math.Sin(beat * Math.PI);
        dc.DrawGeometry((Brush)new BrushConverter().ConvertFromString("#3B2A20"), null, Geometry.Parse("M31,-13 L40,-13 Q47,-12 47,-7 L31,-7 Z"));   // shoe
        string rug = string.Format(System.Globalization.CultureInfo.InvariantCulture, "M-15,-42 Q4,-48 24,-43 Q34,-40 36,-30 L{0},-11 Q31,-8 {1},-11 L20,-28 Q2,-24 -14,-29 Z", 41 + sway, 25 + sway);
        dc.DrawGeometry((Brush)new BrushConverter().ConvertFromString("#7A4E9E"), null, Geometry.Parse(rug));
        dc.DrawGeometry(null, P("#F2C14E", 1.6), Geometry.Parse(string.Format(System.Globalization.CultureInfo.InvariantCulture, "M{0},-14 Q31,-11 {1},-14 M-13,-36 Q6,-41 25,-36", 39.5 + sway, 25 + sway)));
        dc.DrawLine(frame, at(-15, -47), at(12, -47)); dc.DrawLine(frame, at(12, -47), at(12, -40));    // armrest
        dc.DrawEllipse(Brushes.White, dark, at(31, -5), 4.4, 4.4);                                    // caster
        dc.DrawEllipse(null, P("#23303B", 3.4), at(-10, -r), r - 1.7, r - 1.7); dc.DrawEllipse(null, P("#B8C4CC", 1.2), at(-10, -r), r - 5.5, r - 5.5);
        double turn = roll * 100 / r;
        for (int i = 0; i < 8; i++) { double a = turn + i * Math.PI / 4; dc.DrawLine(P("#B8C4CC", 0.9), at(-10, -r), at(-10 + 19 * Math.Cos(a), -r + 19 * Math.Sin(a))); }
        dc.DrawEllipse((Brush)new BrushConverter().ConvertFromString("#E08A3C"), null, at(-10, -r), 3.6, 3.6);
        dc.Pop(); dc.Pop(); dc.Pop();
    }

    void Confetti(DrawingContext dc)
    {
        string[] c = { "#F2B705", "#E0567A", "#3E9C93", "#5B4FC7" };
        for (int i = 0; i < 18; i++)
        {
            double life = (time * (0.16 + 0.01 * (i % 5)) + i * 0.37) % 1, x = (i * 0.618 % 1) * ActualWidth + 10 * Math.Sin(time * 2 + i);
            dc.PushOpacity(Math.Sin(life * Math.PI)); dc.PushTransform(new RotateTransform(time * 90 + i * 40, x, life * ActualHeight));
            dc.DrawRectangle((Brush)new BrushConverter().ConvertFromString(c[i % 4]), null, new Rect(x - 4, life * ActualHeight - 2, 8, 4));
            dc.Pop(); dc.Pop();
        }
    }
}
