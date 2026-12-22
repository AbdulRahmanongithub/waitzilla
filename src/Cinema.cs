using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

// The film side of the fight: scenes of one glowing hero against an army of shadows, the camera, and how figures and weapons are drawn.
public static partial class Fight
{
    // A shadow fighter. At beat Dies it is thrown with speed (Vx, Vy) and then breaks up into dust.
    public class Foe { public Key[] Keys; public double Face, Dies = 99, Vx, Vy, Size = 1, Spins; public string Weapon = ""; }

    // Runs in and is struck at beat hit while raising a weapon.
    static Foe Rusher(double from, double to, double hit, double vx, double vy = 1.1, double spins = 0, string weapon = "sword")
    {
        double face = to >= from ? 1 : -1, there = hit - 0.4, start = Math.Max(0, there - Math.Abs(to - from) / 1.5); var keys = new List<Key> { K(0, from, "guard") };
        if (start > 0.05) keys.Add(K(start, from, "guard"));
        int steps = Math.Max(1, (int)Math.Round((there - start) / 0.28)); double each = (there - start) / steps;
        for (int i = 1; i <= steps; i++) keys.Add(new Key { At = start + i * each, X = from + (to - from) * i / steps, Pose = i % 2 == 0 ? "run" : "run2", Take = each, Even = true });
        keys.Add(K(hit - 0.05, to, "raise", 0.3)); keys.Add(K(hit + 9, to, "raise"));
        return new Foe { Keys = keys.ToArray(), Face = face, Dies = hit, Vx = vx, Vy = vy, Spins = spins, Weapon = weapon };
    }

    static readonly Foe[] Ring =
    {
        Rusher(-1.7, -0.95, 4, -0.9, 1.2, 1), Rusher(-2.5, -0.4, 4, -0.5, 1.7, 1), Rusher(1.5, 0.15, 4, 0.4, 2, 1), Rusher(2.2, 0.7, 4, 0.7, 1.5, 1), Rusher(3, 1.25, 4, 1, 1.1, 1),
    };
    static readonly Foe[] Dancers =
    {
        Rusher(2.6, 0.62, 1, 1.3), Rusher(-2.4, -0.62, 1.5, -1.1, 1.5, 1), Rusher(2.8, 0.7, 2, 1.4, 0.9), Rusher(-2.8, -0.55, 2.5, -1.6, 0.8), Rusher(3, 1.05, 3, 1.5, 1), Rusher(-3, -0.75, 3.5, -1.5, 1.1, 1),
        Rusher(3, 0.5, 4.5, 1, 1.6, 1), Rusher(-3, -0.6, 4.5, -1, 1.6, 1), Rusher(3.4, 0.62, 5.75, 1.6, 1.3, 1), Rusher(-3.4, -0.62, 5.75, -1.6, 1.3, 1), Rusher(3.8, 0.95, 5.8, 1.7, 1, 1), Rusher(-3.8, -0.95, 5.8, -1.7, 1, 1),
    };
    static readonly Foe[] Targets =
    {
        Rusher(2.6, 1.5, 1, 1, 0.7), Rusher(-2.6, -1.5, 1.5, -1, 0.7), Rusher(2.8, 1.3, 2, 1, 0.8), Rusher(-2.8, -1.3, 2, -1, 0.8), Rusher(3, 1.1, 2.75, 1.1, 0.9), Rusher(3.4, 1.7, 3, 1.1, 0.9), Rusher(-3, -1, 3.5, -1.3, 1, 1),
        Rusher(3.2, 1.4, 4.75, 1.1, 1), Rusher(-3.2, -1.4, 5, -1.1, 1), Rusher(3.6, 1.15, 5.25, 1.1, 1), Rusher(-3.6, -1.15, 5.5, -1.1, 1), Rusher(3.4, 1.3, 6.5, 1.6, 1.4, 1),
    };
    static readonly Foe[] Reaped =
    {
        Rusher(2.4, 0.75, 1.5, 1.5, 1.2, 1), Rusher(2.9, 1.1, 1.55, 1.5, 0.9), Rusher(-2.4, -0.7, 2.5, -1.5, 1.2, 1), Rusher(-2.9, -1.05, 2.55, -1.5, 0.9), Rusher(3.4, 0.95, 3.75, 1.2, 1.6, 1), Rusher(3.6, 1.2, 4, 1.3, 1.5, 1),
        Rusher(3.8, 1.45, 4.25, 1.3, 1.6, 1), Rusher(4, 1.7, 4.5, 1.4, 1.5, 1), Rusher(4.2, 2.1, 6, 1.6, 1.8, 2), Rusher(4.6, 2.5, 6, 1.6, 1.4, 1), Rusher(-1.2, 0.95, 6.05, -1.4, 1.5, 1),
    };
    static readonly Foe[] Crushed =
    {
        Rusher(-2.4, -1.2, 3, -1.2, 1.7, 1), Rusher(-1.7, -0.6, 3, -0.8, 2.2, 1), Rusher(-0.9, -0.2, 3, -0.5, 2.5, 2), Rusher(1.2, 0.5, 3, 0.6, 2.4, 1), Rusher(2, 0.95, 3, 0.9, 2, 1), Rusher(2.7, 1.45, 3, 1.3, 1.5, 1),
        Rusher(3.8, 0.95, 5, 1.7, 1.1, 1), Rusher(4.2, 1.2, 5, 1.8, 0.9), Rusher(-3.6, -0.6, 6, -1.8, 1.2, 1), Rusher(-4, -0.9, 6, -1.8, 0.9),
    };
    static readonly Foe[] Giant =
    {
        new Foe { Face = -1, Size = 2.05, Weapon = "great", Dies = 6.5, Vx = 0.25, Vy = 0.35,
            Keys = new[] { K(0, 0.95, "ready"), K(1.4, 0.95, "heft", 0.7), K(2, 0.75, "cleave", 0.2), K(3, 0.75, "cleave"), K(3.7, 0.8, "ready", 0.5), K(4.05, 0.85, "hit", 0.12), K(4.3, 0.85, "gut", 0.12), K(4.55, 0.85, "hit", 0.12), K(4.8, 0.85, "gut", 0.12), K(5.05, 0.9, "hit", 0.14), K(5.9, 0.9, "gut", 0.6), K(20, 0.9, "gut") } },
    };

    static Fx[] Struck(Foe[] foes, string kind, params Fx[] more) { return foes.Select(f => F(kind, f.Dies, f.Keys.Last().X, 0.66, 0.7)).Concat(more).OrderBy(f => f.At).ToArray(); }
    static readonly Key[] Nobody = { K(0, 9, "guard"), K(8, 9, "guard") };

    static readonly Scene[] Films =
    {
        new Scene { Id = "iai", Name = "One against all: one slash", Weapon = "sword", Out = 0, Away = 9, Foes = Ring, Red = Nobody,
            Blue = new[] { K(0, -1.75, "sheath"), K(2, -1.75, "sheath"), K(2.18, 1.9, "through", 0.2), K(3.4, 1.9, "through"), K(3.9, 1.9, "sheath", 0.4), K(6, 1.9, "sheath"), K(6.8, 1.9, "calm", 0.7), K(8, 1.9, "calm") },
            Camera = new[] { new[] { 0, -1.2, 1.25 }, new[] { 1.7, -1.3, 1.75 }, new[] { 2.25, 0.5, 0.95 }, new[] { 3.6, 1.2, 1.2 }, new[] { 3.95, 0.7, 0.92 }, new[] { 5.6, 0.9, 1 }, new[] { 7.4, 1.6, 1.6 } },
            Effects = Struck(Ring, "cut", F("draw", 1.3), F("dash", 2, -1.75, 0.55, 1, 1.9), F("slash", 2.05, 0, 0.6, 0.6), F("draw", 3.7), F("big", 4, 0.2, 0.7, 2), F("fall", 5.1, -0.6), F("fall", 5.3, 1)) },
        new Scene { Id = "bladedance", Name = "One against all: blade storm", Weapon = "sword", Out = 0, Away = 9, Foes = Dancers, Red = Nobody,
            Blue = new[] { K(0, 0, "ready"), K(0.75, 0, "heft", 0.35), K(1, 0.12, "cleave", 0.2), K(1.5, -0.08, "upcut", 0.25).To(-1), K(2, 0.16, "cleave", 0.25).To(1), K(2.5, -0.02, "high", 0.28).To(-1), K(2.75, 0.1, "windback", 0.25).To(1), K(3, 0.45, "level", 0.2).To(1),
                K(3.5, -0.15, "flying", 0.35, 0.34).To(-1), K(4.1, -0.05, "heft", 0.45, 0.85).To(1), K(4.5, 0, "cleave", 0.24), K(4.9, 0, "low", 0.3), K(5.25, 0, "level", 0.3).To(1), K(5.45, 0, "level", 0.24).To(-1), K(5.65, 0, "level", 0.24).To(1), K(5.85, 0, "level", 0.24).To(-1), K(6.05, 0, "level", 0.24).To(1), K(6.5, 0, "through", 0.3), K(7.3, 0, "calm", 0.6), K(8, 0, "calm") },
            Camera = new[] { new[] { 0, 0, 1.7 }, new[] { 0.9, 0.1, 1.25 }, new[] { 3, 0.2, 1.25 }, new[] { 3.8, 0, 1 }, new[] { 4.5, 0, 1.15 }, new[] { 5.3, 0, 1.05 }, new[] { 6.4, 0, 0.95 }, new[] { 7.6, 0, 1.6 } },
            Effects = Struck(Dancers, "cut", F("swing", 1), F("swing", 2), F("swing", 3), F("big", 4.5, 0, 0.3, 1.3), F("slam", 4.5, 0, 0, 0.5), F("swing", 5.4), F("big", 5.78, 0, 0.7, 1.7)) },
        new Scene { Id = "twinguns", Name = "One against all: twin guns", Weapon = "guns", Out = 0, Away = 9, Foes = Targets, Red = Nobody,
            Blue = new[] { K(0, 0, "calm"), K(0.8, 0, "twin", 0.4), K(1.5, 0, "twin", 0.3).To(-1), K(1.9, 0, "split", 0.25).To(1), K(2.3, 0, "split"), K(2.65, 0.05, "twin", 0.25), K(3.1, 0.05, "twin"), K(3.5, 0, "kneel", 0.3).To(-1), K(3.9, 0, "duck", 0.3).To(-1), K(4.3, 0, "tuck", 0.35, 0.7, 180).To(-1), K(4.7, 0, "split", 0.35, 0.1, 360).To(1), K(4.71, 0, "split", 0.01).To(1),
                K(5, 0, "split", 0.2).To(-1), K(5.25, 0, "split", 0.2).To(1), K(5.5, 0, "split", 0.2).To(-1), K(6.1, 0, "duck", 0.4).To(1), K(6.45, 0, "twin", 0.25).To(1), K(7, 0, "twin"), K(7.6, 0, "calm", 0.5), K(8, 0, "calm") },
            Camera = new[] { new[] { 0, 0, 1.8 }, new[] { 0.9, 0.3, 1.15 }, new[] { 1.5, -0.3, 1.15 }, new[] { 2, 0, 0.98 }, new[] { 3, 0.35, 1.15 }, new[] { 3.5, -0.25, 1.2 }, new[] { 4.4, 0, 0.98 }, new[] { 5.6, 0, 0.95 }, new[] { 6.4, 0.45, 1.35 }, new[] { 7.6, 0, 1.6 } },
            Effects = Struck(Targets, "puff", F("draw", 0.6), F("fire", 1, 0, 0, 1, 1.5), F("fire", 1.5, 0, 0, 1, -1.5), F("fire", 2, 0, 0, 1, 1.3), F("fire", 2, 0, 1, 1, -1.3), F("fire", 2.75, 0, 0, 1, 1.1), F("fire", 3, 0, 1, 1, 1.7), F("fire", 3.5, 0, 0, 1, -1), F("swing", 4.3),
                F("fire", 4.75, 0, 0, 1, 1.4), F("fire", 5, 0, 0, 1, -1.4), F("fire", 5.25, 0, 0, 1, 1.15), F("fire", 5.5, 0, 0, 1, -1.15), F("fire", 6.5, 0, 0, 1.2, 1.3), F("fire", 6.5, 0, 1, 1.2, 1.3), F("big", 6.52, 1.3, 0.75, 1.7)) },
        new Scene { Id = "reaper", Name = "One against all: the scythe", Weapon = "scythe", Out = 0, Away = 9, Foes = Reaped, Red = Nobody,
            Blue = new[] { K(0, 0, "ready"), K(1.15, 0, "heft", 0.5), K(1.5, 0.15, "cleave", 0.26), K(2.1, 0.05, "coil", 0.4).To(1), K(2.5, -0.1, "upcut", 0.28).To(-1), K(3.2, 0.1, "level", 0.4).To(1), K(4.7, 1.05, "level", 1.5).Whirl(-1080).Steady(), K(5.4, 1.45, "heft", 0.5, 0.75).Whirl(-1080), K(5.72, 1.5, "heft", 0.3, 0.7).Whirl(-1080), K(6, 1.6, "cleave", 0.24).Whirl(-1080), K(7, 1.6, "cleave").Whirl(-1080), K(7.6, 1.6, "ready", 0.5).Whirl(-1080), K(8, 1.6, "ready").Whirl(-1080) },
            Camera = new[] { new[] { 0, 0, 1.6 }, new[] { 1.4, 0.3, 1.15 }, new[] { 2.5, -0.2, 1.15 }, new[] { 3.4, 0.5, 1.05 }, new[] { 4.7, 1.3, 1.05 }, new[] { 5.6, 1.6, 0.9 }, new[] { 6.05, 1.7, 1.1 }, new[] { 7.6, 1.6, 1.4 } },
            Effects = Struck(Reaped, "cut", F("swing", 1.5), F("big", 1.5, 0.8, 0.65, 1.2), F("swing", 2.5), F("big", 2.5, -0.8, 0.7, 1.2), F("swing", 3.5), F("swing", 4), F("swing", 4.5), F("big", 6, 1.9, 0.4, 1.8), F("slam", 6, 1.95, 0, 0.8)) },
        new Scene { Id = "meteor", Name = "One against all: meteor drop", Weapon = "great", Out = 0, Away = 9, Foes = Crushed, Red = Nobody,
            Blue = new[] { K(0, 0.1, "ready"), K(0.9, 0.1, "low", 0.4), K(1.8, 0.1, "heft", 0.8, 1.5), K(2.72, 0.1, "heft", 0.9, 1.62), K(3, 0.1, "cleave", 0.2), K(4, 0.1, "cleave"), K(4.6, 0.05, "windback", 0.5), K(5, 0.3, "level", 0.24), K(5.6, 0.2, "coil", 0.4).To(1), K(6, -0.1, "upcut", 0.28).To(-1), K(6.8, -0.1, "upcut").To(-1), K(7.5, 0, "ready", 0.6).To(1), K(8, 0, "ready") },
            Camera = new[] { new[] { 0, 0.1, 1.5 }, new[] { 0.9, 0.1, 1.5 }, new[] { 1.9, 0.1, 0.84 }, new[] { 2.7, 0.1, 0.92 }, new[] { 3.05, 0.1, 1.1 }, new[] { 4.2, 0.1, 0.95 }, new[] { 5, 0.4, 1.2 }, new[] { 6, -0.3, 1.2 }, new[] { 7.6, 0, 1.6 } },
            Effects = Struck(Crushed, "puff", F("swing", 1.1), F("charge", 1.7, 0, 0, 1, 1), F("boom", 3, 0.3, 0.1, 1.8), F("slam", 3, 0.35, 0, 1.6), F("swing", 5), F("big", 5, 0.95, 0.7, 1.3), F("swing", 6), F("big", 6, -0.7, 0.7, 1.3), F("fall", 4.6, -0.8), F("fall", 4.7, 1)) },
        new Scene { Id = "giant", Name = "The giant", Weapon = "sword", Out = 0, Away = 9, Foes = Giant, Red = Nobody,
            Blue = new[] { K(0, -1.5, "ready"), K(1.5, -1.1, "ready", 1), K(1.95, -0.75, "tuck", 0.35, 0.55, 180), K(2.35, -1.35, "low", 0.4, 0, 360), K(2.36, -1.35, "low", 0.01), K(2.9, -1.35, "low"), K(3.15, -1, "run", 0.25), K(3.4, -0.6, "run2", 0.25), K(3.7, -0.15, "heft", 0.35, 0.9), K(4, 0.35, "cleave", 0.2, 1.15), K(4.25, 1.2, "upcut", 0.2, 0.9).To(1), K(4.5, 0.4, "cleave", 0.2, 0.75).To(-1), K(4.75, 1.25, "upcut", 0.2, 0.5).To(1), K(5, 0.3, "level", 0.2, 1.1).To(-1), K(5.3, 0.6, "heft", 0.24, 1.7).To(1), K(5.6, 1.9, "through", 0.2), K(6.1, 1.9, "through"), K(6.45, 1.9, "sheath", 0.35), K(7.2, 1.9, "sheath"), K(7.7, 1.9, "calm", 0.5), K(8, 1.9, "calm") },
            Camera = new[] { new[] { 0, -0.2, 0.8 }, new[] { 1.6, -0.2, 0.82 }, new[] { 2.05, -0.3, 0.88 }, new[] { 3, -0.7, 0.95 }, new[] { 3.7, 0.2, 0.8 }, new[] { 5, 0.7, 0.82 }, new[] { 5.6, 1.3, 0.84 }, new[] { 6.4, 1.2, 0.84 }, new[] { 7.6, 1.6, 1.3 } },
            Effects = new[] { F("swing", 2), F("boom", 2, -0.8, 0.05, 1.2), F("slam", 2, -0.8, 0, 1.3), F("cut", 4, 0.8, 1.3), F("clash", 4, 0.8, 1.3, 1), F("cut", 4.25, 0.9, 1.1), F("cut", 4.5, 0.8, 0.9), F("cut", 4.75, 0.9, 0.8), F("cut", 5, 0.75, 1.3), F("dash", 5.4, 0.6, 1.4, 1, 1.9), F("slash", 5.5, 0.9, 1, 1.5), F("draw", 6.25), F("cut", 6.5, 0.9, 1.1, 1.4), F("big", 6.5, 0.9, 1, 2.2) } },
    };

    // Where a foe's joints are: following its keys until it is struck, then thrown.
    static Point[] FoeBody(Foe f, double at, out double left)
    {
        left = 1; Point[] j; double x;
        if (at < f.Dies) { j = Body(f.Keys, at, f.Face); x = At(f.Keys, at); }
        else
        {
            double t = at - f.Dies, land = f.Vy / 1.7, u = Math.Min(1, t / land), slide = t > land ? 0.22 * (1 - Math.Exp(-(t - land) * 3)) : 0, side = f.Vx * f.Face < 0 ? -1 : 1;
            x = At(f.Keys, f.Dies) + f.Vx * (Math.Min(t, land) + slide); double hop = Math.Max(0, f.Vy * t - 1.7 * t * t), turn = side * (90 + 360 * f.Spins) * u;
            string from = t < 0.12 ? "hit" : u < 0.7 ? "launched" : "lying";
            var one = new Key { At = 0, X = x, Hop = hop, Turn = turn, Pose = from }; j = Body(new[] { one, new Key { At = 1, X = x, Hop = hop, Turn = turn, Pose = from, Take = 0.5 } }, 0, f.Face);
            left = 1 - Ease((t - land - 0.25) / 0.8);
        }
        if (f.Size != 1) for (int i = 0; i < j.Length; i++) j[i] = new Point(x + (j[i].X - x) * f.Size, j[i].Y * f.Size);
        return j;
    }
    static double At(Key[] keys, double beat)
    {
        int n = 1; while (n < keys.Length - 1 && keys[n].At < beat) n++;
        return keys[n - 1].X + (keys[n].X - keys[n - 1].X) * Along(keys[n - 1], keys[n], beat);
    }

    // ---- the picture: only the fighters, so whatever is behind them on the screen stays visible ----

    static readonly Color White = Color.FromRgb(246, 252, 255), Shade = Color.FromRgb(9, 10, 14);
    static Color Cyan, Crimson;                                                                       // the hero's glow and the enemies'; set for every frame
    public static readonly string[][] Glows = { new[] { "Blue", "#46C8FF" }, new[] { "Red", "#FF3442" }, new[] { "Gold", "#FFC233" }, new[] { "Green", "#3DE68A" }, new[] { "Purple", "#B06BFF" }, new[] { "Pink", "#FF6BC1" }, new[] { "White", "#E8F0FF" } };
    static Color Glow(string name, string usual) { return (Color)ColorConverter.ConvertFromString((Glows.FirstOrDefault(g => g[0] == name) ?? Glows.First(g => g[0] == usual))[1]); }
    static double Lerp(double a, double b, double u) { return a + (b - a) * u; }

    // One continuous outline, so see-through strokes don't build up where limbs meet.
    static Geometry Bones(Point[] j, double tall)
    {
        var g = new StreamGeometry(); Point s = Mix(j[0], j[1], 0.9);
        using (var o = g.Open()) foreach (var line in new[] { new[] { j[0], j[10], j[11], j[12] }, new[] { s, j[5], j[6] }, new[] { j[0], j[1], j[2] }, new[] { j[0], j[7], j[8], j[9] }, new[] { s, j[3], j[4] } })
        { o.BeginFigure(At(line[0], tall), false, false); for (int i = 1; i < line.Length; i++) o.LineTo(At(line[i], tall), true, true); }
        return g;
    }
    static void Figure(DrawingContext dc, Point[] j, double tall, Color body, Color glow, double bright, double alpha = 1, double size = 1)
    {
        if (alpha <= 0.01) return; Geometry bones = Bones(j, tall); Point head = At(j[2], tall); double w = tall * 0.056 * size, r = tall * 0.083 * size; dc.PushOpacity(alpha);
        for (int i = 3; i >= 1 && bright > 0; i--) { Pen halo = Line(Pale(glow, (byte)(bright * (i == 1 ? 120 : i == 2 ? 58 : 30)), 0), w + tall * 0.035 * i * i * 0.62); dc.DrawGeometry(null, halo, bones); dc.DrawEllipse(null, halo, head, r * 0.8, r * 0.8); }
        Pen rim = Line(body == White ? Color.FromRgb(16, 42, 66) : Pale(glow, 255, 0.72), w + tall * 0.022); dc.DrawGeometry(null, rim, bones); dc.DrawEllipse(rim.Brush, null, head, r + tall * 0.011, r + tall * 0.011);   // shows up on light and dark windows
        Pen pen = Line(body, w); dc.DrawGeometry(null, pen, bones); dc.DrawEllipse(pen.Brush, null, head, r, r); dc.Pop();
    }

    // Ribbon behind the neck that follows where the hero has just been.
    static void Scarf(DrawingContext dc, Key[] keys, double at, double tall, Color c)
    {
        var now = Body(keys, at, 1); double way = now[13].X >= now[4].X ? 1 : -1; int n = 9; var line = new Point[n];
        for (int i = 0; i < n; i++)
        {
            Point p = Mix(Body(keys, Math.Max(0, at - i * 0.05), 1)[1], now[1], i == 0 ? 1 : 0.25), q = p + new Vector(-way * i * 0.036, i * i * 0.0022 + 0.012 * i * Math.Sin(at * 7 - i * 0.8));
            if (i > 0 && (q - line[i - 1]).Length > 0.13) { Vector v = q - line[i - 1]; v.Normalize(); q = line[i - 1] + v * 0.13; } line[i] = new Point(q.X, Math.Min(-0.02, q.Y));
        }
        for (int i = 1; i < n; i++) dc.DrawLine(Line(c, tall * (0.05 - 0.0035 * i)), At(line[i - 1], tall), At(line[i], tall));
    }

    static double Reach(string weapon) { return weapon == "scythe" ? 0.62 : weapon == "great" ? 0.86 : 0.56; }

    // For a big weapon the back hand holds the handle as well.
    static void Hold(Point[] j, double size)
    {
        Vector d = j[13] - j[4]; if (d.Length < 0.01) return; Point s = Mix(j[0], j[1], 0.9), to = j[4] - d * 0.15; Vector v = to - s; double arm = 0.16 * size, len = Math.Min(v.Length, arm * 1.98); v.Normalize();
        to = s + v * len; double up = Math.Sqrt(Math.Max(0, arm * arm - len * len / 4)); j[6] = to; j[5] = s + v * len / 2 + new Vector(-v.Y, v.X) * (v.X > 0 ? up : -up);
    }

    static StreamGeometry Shape(double tall, params Point[] p) { var g = new StreamGeometry(); using (var o = g.Open()) { o.BeginFigure(At(p[0], tall), true, true); for (int i = 1; i < p.Length; i++) o.LineTo(At(p[i], tall), true, true); } return g; }

    static void Arm(DrawingContext dc, string weapon, Point[] j, double tall, Color metal, Color glow, double size)
    {
        if (weapon == "") return;
        for (int hand = 0; hand < (weapon == "guns" ? 2 : 1); hand++)
        {
            Point h = j[hand == 0 ? 4 : 6]; Vector d = (j[hand == 0 ? 13 : 15] - h) * size, n = (j[hand == 0 ? 14 : 16] - h) * size; if (size != 1) { d /= size; n /= size; } double w = tall * size; Pen shine = Line(Pale(glow, 70, 0), w * 0.075), dark = Line(Color.FromRgb(38, 42, 54), w * 0.03);
            if (weapon == "guns" || weapon == "gun")
            {
                Point top = h + n * 0.035; Pen m = Line(metal == Shade ? Shade : Color.FromRgb(196, 212, 224), w * 0.04);
                dc.DrawLine(shine, At(top, tall), At(top + d * 0.15, tall)); dc.DrawLine(m, At(top - d * 0.01, tall), At(top + d * 0.15, tall)); dc.DrawLine(m, At(top + d * 0.01, tall), At(h - n * 0.035, tall)); continue;
            }
            double reach = Reach(weapon);
            if (weapon == "scythe")
            {
                Point end = h + d * reach; dc.DrawLine(Line(Pale(glow, 150, 0.3), w * 0.036), At(h - d * 0.34, tall), At(end, tall)); dc.DrawLine(dark, At(h - d * 0.34, tall), At(end, tall));
                var g = new StreamGeometry(); using (var o = g.Open()) { o.BeginFigure(At(end + d * 0.05, tall), true, true); o.QuadraticBezierTo(At(end + d * 0.1 - n * 0.3, tall), At(end - d * 0.2 - n * 0.5, tall), true, true); o.QuadraticBezierTo(At(end - d * 0.05 - n * 0.25, tall), At(end - d * 0.07, tall), true, true); }
                dc.DrawGeometry(new SolidColorBrush(metal), Line(Pale(glow, 150, 0), w * 0.03), g); continue;
            }
            double wide = weapon == "great" ? 0.055 : 0.02; Point root = h + d * 0.05;
            var blade = Shape(tall, root + n * wide, h + d * (reach - 0.1) + n * wide, h + d * reach, h + d * (reach - 0.04) - n * wide, root - n * wide);
            dc.DrawGeometry(null, Line(Pale(glow, 80, 0), w * 0.07), blade); dc.DrawGeometry(new SolidColorBrush(metal), Line(metal, w * 0.012), blade);
            dc.DrawLine(dark, At(h - d * (weapon == "great" ? 0.2 : 0.07), tall), At(root, tall)); dc.DrawLine(Line(glow, w * 0.028), At(root + n * (wide + 0.035), tall), At(root - n * (wide + 0.035), tall));
        }
    }

    // Everything the weapon, fists and feet passed through a moment ago, as one bright smear.
    static void Smear(DrawingContext dc, Func<double, Point[]> body, double at, double tall, string weapon, Color c, double size, double power)
    {
        const int N = 12; const double Step = 0.016; var past = new Point[N + 1][]; for (int i = 0; i <= N; i++) past[i] = body(Math.Max(0, at - i * Step)); bool blade = weapon != "" && weapon != "gun" && weapon != "guns"; double reach = Reach(weapon) + (weapon == "scythe" ? 0.06 : 0);
        for (int i = N; i >= 1; i--)
        {
            Point[] a = past[i], b = past[i - 1]; double fade = (1 - (i - 1.0) / N) * power;
            if (blade)
            {
                Vector d = a[13] - a[4], e = b[13] - b[4]; Point p = a[4] + d * reach, q = b[4] + e * reach; double thin = 0.3 + 0.55 * (1 - fade);
                if ((p - q).Length > 0.035 && (a[4] - b[4]).Length < 0.3) dc.DrawGeometry(new SolidColorBrush(Pale(c, (byte)(215 * fade), 0.75 * fade)), null, Shape(tall, p, q, b[4] + e * reach * thin, a[4] + d * reach * thin));
            }
            foreach (int k in new[] { 4, 6, 8, 11 })
            {
                double go = (a[k] - b[k]).Length; if (go < 0.022 || go > 0.5) continue; int root = k - 1;
                dc.DrawGeometry(new SolidColorBrush(Pale(c, (byte)(110 * fade), 0.3)), null, Shape(tall, a[k], b[k], Mix(b[root], b[k], 0.35), Mix(a[root], a[k], 0.35)));
            }
        }
    }

    static void Person(DrawingContext dc, Func<double, Point[]> body, double at, double tall, string weapon, bool hero, double left, double size, bool flash, Key[] keys)
    {
        var j = body(at); Color glow = hero ? Cyan : Crimson, ink = flash ? Shade : hero ? White : Shade; double low = j.Take(13).Max(p => p.Y), up = Math.Max(0, 1 + low * 0.9);
        dc.DrawEllipse(new SolidColorBrush(Pale(hero ? Cyan : Colors.Black, (byte)(90 * up * left), 0)), null, new Point(j[0].X * tall, tall * 0.012), tall * 0.3 * up * size, tall * 0.028 * up);
        if (!flash && left >= 1)
        {
            for (int i = 4; i >= 1; i--) { var g = body(Math.Max(0, at - i * 0.055)); if ((g[0] - j[0]).Length > 0.05 * i) Figure(dc, g, tall, Pale(glow, 255, hero ? 0.45 : 0), glow, 0, (hero ? 0.42 : 0.16) / i, size); }
            Smear(dc, body, at, tall, weapon, hero ? Cyan : Crimson, size, hero || size > 1 ? 1 : 0.32);
        }
        if (weapon == "great" || weapon == "scythe") Hold(j, size);
        if (hero && keys != null) Scarf(dc, keys, at, tall, flash ? Shade : Color.FromRgb(255, 62, 74));
        Figure(dc, j, tall, ink, glow, flash ? 0 : hero ? 1 : 0.42, left, size);
        if (left > 0.9) Arm(dc, weapon, j, tall, flash ? Shade : hero ? Color.FromRgb(226, 246, 255) : Color.FromRgb(96, 32, 42), flash ? Shade : glow, size);
        if (!hero && !flash)                                                                          // glowing eyes
        {
            Vector n = j[2] - j[1]; n.Normalize(); Vector ahead = new Vector(-n.Y, n.X); if (ahead.X * (j[13].X - j[4].X) < 0) ahead = -ahead; Point eye = j[2] + ahead * 0.035 * size + n * 0.012 * size; dc.PushOpacity(left);
            dc.DrawLine(Line(Pale(Crimson, 110, 0), tall * 0.05 * size), At(eye, tall), At(eye + ahead * 0.03 * size, tall)); dc.DrawLine(Line(Color.FromRgb(255, 150, 140), tall * 0.02 * size), At(eye, tall), At(eye + ahead * 0.03 * size, tall)); dc.Pop();
        }
        if (left < 1 && left > 0) for (int i = 0; i < 14; i++)                                           // breaking up into dust
        {
            Point p = j[(i * 5) % 13]; double go = 1 - left; dc.DrawEllipse(new SolidColorBrush(Pale(i % 3 == 0 ? Crimson : Shade, (byte)(220 * left), 0)), null, new Point((p.X + (Odd(i) - 0.5) * 0.4 * go) * tall, (p.Y - (0.1 + 0.5 * Odd(i + 5)) * go) * tall), tall * 0.03 * left * size, tall * 0.03 * left * size);
        }
    }

    // ---- effects only the films use ----

    static void Cut(DrawingContext dc, double life, double x, double y, double tall, double size, int seed)
    {
        if (life < 0 || life >= 1) return;
        double a = (Odd(seed) * 100 - 50) * Math.PI / 180, open = Ease(life * 5), r = 0.75 * size * open; Vector d = new Vector(Math.Cos(a), Math.Sin(a)), n = new Vector(-d.Y, d.X) * 0.035 * size * (1 - life); var c = new Point(x, y); dc.PushOpacity(1 - life * life);
        dc.DrawGeometry(new SolidColorBrush(Pale(Cyan, 130, 0)), null, Shape(tall, c - d * r, c + n * 2.4, c + d * r, c - n * 2.4)); dc.DrawGeometry(Brushes.White, null, Shape(tall, c - d * r, c + n, c + d * r, c - n)); dc.Pop();
        for (int i = 0; i < 9; i++) { double b = Odd(seed + i * 1.7) * 6.28, far = size * 0.55 * Math.Sqrt(life) * (0.4 + Odd(i + seed)), drop = 0.35 * life * life; Point p = c + new Vector(Math.Cos(b), Math.Sin(b)) * far + new Vector(0, drop), q = c + new Vector(Math.Cos(b), Math.Sin(b)) * far * 0.8 + new Vector(0, drop * 0.8); dc.DrawLine(Line(Pale(i % 2 == 0 ? Crimson : White, (byte)(255 * (1 - life)), 0.1), tall * 0.018), At(p, tall), At(q, tall)); }
    }
    static void Dash(DrawingContext dc, double t, Fx f, double tall)
    {
        if (t < 0 || t > 1.2) return; double front = Ease(t / 0.18), back = Ease((t - 0.12) / 0.9), y = -f.Y, fade = 1 - t / 1.2;
        for (int i = 0; i < 7; i++) { double off = (Odd(i + 3) - 0.5) * 0.7 * (i == 0 ? 0 : 1), a = Lerp(f.X, f.To, Math.Max(0, back - 0.1 * Odd(i))), b = Lerp(f.X, f.To, front); double w = (i == 0 ? 0.035 : 0.01) * fade; if (b - a < 0.01) continue; dc.DrawGeometry(new SolidColorBrush(Pale(Cyan, (byte)(255 * fade), i == 0 ? 0.9 : 0.4)), null, Shape(tall, new Point(a, y + off), new Point((a + b) / 2, y + off - w), new Point(b, y + off), new Point((a + b) / 2, y + off + w))); }
    }
    // Cracks, a ring and flying stones where something heavy lands.
    static void Slam(DrawingContext dc, double life, double x, double tall, double size)
    {
        if (life < 0 || life >= 1) return; double r = size * (0.3 + 1.1 * Math.Sqrt(life)), left = 1 - life;
        dc.DrawEllipse(null, Line(Pale(White, (byte)(230 * left), 0), tall * 0.05 * left), new Point(x * tall, 0), r * tall, r * tall * 0.16);
        for (int i = 0; i < 18; i++)
        {
            double k = Odd(i + 2) * 2 - 1, vy = 1.1 + 1.6 * Odd(i + 7), t = life * 1.6, px = x + k * size * (0.25 + 0.8 * t), py = -Math.Max(0, vy * t - 1.7 * t * t) * size * 0.8, s = tall * (0.015 + 0.03 * Odd(i + 11)) * Math.Min(1.3, size);
            dc.PushTransform(new RotateTransform(life * 500 * k, px * tall, py * tall)); dc.DrawRectangle(new SolidColorBrush(Pale(Color.FromRgb(16, 17, 22), (byte)(255 * Math.Min(1, left * 2)), 0)), null, new Rect(px * tall - s, py * tall - s, s * 2, s * 1.5)); dc.Pop();
        }
        for (int i = 0; i < 9; i++) { double k = (i - 4) / 4.0, s = tall * size * (0.08 + 0.16 * life); dc.DrawEllipse(new SolidColorBrush(Color.FromArgb((byte)(80 * left), 200, 205, 215)), null, new Point((x + k * r) * tall, -s * 0.5), s, s * 0.7); }
    }
    static void Fire(DrawingContext dc, Scene scene, Fx f, double t, double tall)
    {
        if (t < 0 || t > 0.5) return; var j = Body(scene.Blue, f.At, 1); int hand = f.Y > 0.5 ? 6 : 4; Vector d = j[hand == 4 ? 13 : 15] - j[hand]; Point m = j[hand] + new Vector(d.X * 0.18, -0.035), to = new Point(f.To, -0.72); double fade = Math.Max(0, 1 - t / 0.28); Vector n = new Vector(0, 0.02 * fade);
        if (fade > 0) { dc.DrawGeometry(new SolidColorBrush(Pale(Color.FromRgb(255, 170, 50), (byte)(170 * fade), 0)), null, Shape(tall, m - n * 1.8, to, m + n * 1.8)); dc.DrawGeometry(new SolidColorBrush(Pale(Color.FromRgb(255, 240, 180), (byte)(255 * fade), 0.4)), null, Shape(tall, m - n * 0.7, to, m + n * 0.7)); }
        if (t < 0.2) { double s = (1 - t / 0.2) * f.Size, way = d.X > 0 ? 1 : -1; dc.DrawEllipse(new RadialGradientBrush(Color.FromArgb(230, 255, 220, 130), Color.FromArgb(0, 255, 130, 30)), null, At(m, tall), tall * 0.34 * s, tall * 0.34 * s); dc.DrawGeometry(Brushes.White, null, Shape(tall, m, m + new Vector(0.08 * way, -0.07 * s), m + new Vector(0.28 * way * s, 0), m + new Vector(0.08 * way, 0.07 * s))); }
        double fall = t / 0.5; Point shell = j[hand] + new Vector(-Math.Sign(d.X) * 0.25 * fall, -0.25 * fall + 0.7 * fall * fall); dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(255, 205, 90)), null, At(shell, tall), tall * 0.014, tall * 0.014);
    }

    // ---- one frame ----

    public static void Draw(DrawingContext dc, Rect r, double beat, string[] order, Tweak edit = null)
    {
        edit = edit ?? new Tweak(); Cyan = Glow(edit.hero, "Blue"); Crimson = Glow(edit.foe, "Red");
        double all = order.Length * Length, at = beat % all; if (at < 0) at += all;
        var scene = Find(order[Math.Min(order.Length - 1, (int)(at / Length))]); at %= Length; bool film = scene.Foes != null;
        double shake = 0, punch = 0, now = at, tilt = 0; Fx flashed = null; var heavy = scene.Effects.Where(Heavy).ToArray();
        for (int i = 0; i < heavy.Length; i++)                                                         // a heavy blow freezes for an instant, then time catches up
        {
            double t = at - heavy[i].At, hold = Math.Min(0.24 + 0.12 * heavy[i].Size, i + 1 < heavy.Length ? Math.Max(0.02, (heavy[i + 1].At - heavy[i].At) * 0.8) : 9); if (t < 0) continue;
            if (t < hold) now = heavy[i].At + hold * Math.Pow(t / hold, 3);
            if (t < 0.6) { punch = 0.09 * heavy[i].Size * Math.Pow(1 - t / 0.6, 2); tilt = (i % 2 == 0 ? 1.3 : -1.3) * heavy[i].Size * Math.Pow(1 - t / 0.6, 3); }
            if (heavy[i].Size >= 1.6 && t < 0.11) flashed = heavy[i];                                    // everyone turns to ink for an instant at the hardest blows
        }
        foreach (var f in scene.Effects)
        {
            double t = at - f.At; if (t >= 0 && t < 0.5 && (Heavy(f) || f.Kind == "slam" || f.Kind == "fall" || f.Kind == "shot" || f.Kind == "fire")) shake += (f.Kind == "slam" ? 1.6 : f.Kind == "fire" ? 0.5 : 1) * f.Size * 0.02 * Math.Pow(1 - t / 0.5, 2) * Math.Sin(t * 75);
            if ((f.Kind == "beam" || f.Kind == "rush") && t >= 0 && t < f.To) shake += 0.009 * Math.Sin(t * 70);
        }
        double tall = r.Height * 0.44, camX, zoom, level = r.Top + r.Height * 0.84;
        if (scene.Camera != null)
        {
            var c = scene.Camera; int n = 1; while (n < c.Length - 1 && c[n][0] < now) n++; double u = Ease((now - c[n - 1][0]) / (c[n][0] - c[n - 1][0])); camX = Lerp(c[n - 1][1], c[n][1], u); zoom = Lerp(c[n - 1][2], c[n][2], u);
        }
        else
        {
            double a = 0, b = 0; for (int i = 0; i < 6; i++) { a += At(scene.Blue, Math.Max(0, now - i * 0.08)) / 6; b += At(scene.Red, Math.Max(0, now - i * 0.08)) / 6; } camX = (a + b) / 2; zoom = Math.Max(1.1, Math.Min(1.55, 2.5 / (Math.Abs(a - b) + 0.95)));
        }
        double head = scene.Effects.Any(f => f.Kind == "vanish") ? 0 : -Body(scene.Blue, now, 1)[2].Y + 0.12; if (head > 0) zoom = Math.Min(zoom, r.Height * 0.8 / (head * tall));   // everyone stays in the picture during high jumps
        zoom *= 1 + punch; double unit = tall * zoom; bool flash = flashed != null; double mid = r.Left + r.Width / 2;
        double dark = Math.Max(Ease(1 - at / 0.3), Ease((at - Length + 0.2) / 0.2)); dc.PushOpacity(1 - dark);   // fades from one scene to the next
        dc.PushClip(new RectangleGeometry(r)); dc.PushTransform(new TranslateTransform(shake * unit, shake * unit * 0.6));
        dc.PushTransform(new RotateTransform(tilt, mid, level));
        Func<double, double> near = x => Math.Max(0, Math.Min(1, (r.Width / 2 - Math.Abs(x - camX) * unit) / (unit * 0.4)));   // fades people in and out at the sides
        dc.PushTransform(new TranslateTransform(mid - camX * unit, level)); dc.PushTransform(new ScaleTransform(zoom, zoom));
        foreach (var f in scene.Effects)
        {
            double t = at - f.At; if (Heavy(f)) SpeedLines(dc, t / 0.45, f.X * tall, -f.Y * tall, tall * 1.25, (int)(f.At * 10));
            if (f.Kind == "charge" && t >= 0 && t < f.To) { Aura(dc, scene.Blue, at, t / f.To, tall, Cyan); if (!film) Aura(dc, scene.Red, at, t / f.To, tall, Crimson); }
            if (f.Kind == "dash") Dash(dc, t, f, tall);
        }
        bool gone = scene.Effects.Any(f => f.Kind == "vanish" && at >= f.At && at < f.At + f.To);
        if (gone) Vanished(dc, scene, at, tall);
        else
        {
            if (film) foreach (var foe in scene.Foes.OrderByDescending(f => f.Dies))
            {
                Foe one = foe; double left, ignore, seen = near(FoeBody(one, now, out left)[0].X); if (left <= 0 || seen <= 0) continue; dc.PushOpacity(seen);
                Person(dc, b => FoeBody(one, b, out ignore), now, tall, now < one.Dies ? one.Weapon : "", false, left, one.Size, flash, null); dc.Pop();
            }
            else Person(dc, b => Body(scene.Red, b, -1), now, tall, now >= scene.RedOut && now < scene.Away ? scene.Weapon : "", false, 1, 1, flash, null);
            Person(dc, b => Body(scene.Blue, b, 1), now, tall, now >= scene.Out && now < scene.Away ? scene.Weapon : "", true, 1, 1, flash, scene.Blue);
        }
        int seed = 0;
        foreach (var f in scene.Effects)
        {
            double t = at - f.At, x = f.X * tall, y = -f.Y * tall, size = f.Size * tall * 0.13; seed++;
            if (f.Kind == "hit" || f.Kind == "big" || f.Kind == "puff") Impact(dc, t / (f.Kind == "big" ? 0.55 : 0.36), x, y, size * (film ? 1.1 : 1.3), seed); else if (f.Kind == "fall") Dust(dc, t / 0.9, x, tall);
            else if (f.Kind == "clash") { Impact(dc, t / 0.3, x, y, size, seed); Sparks(dc, t / 0.5, x, y, size); } else if (f.Kind == "slash") Slash(dc, t / 0.6, x, y, tall * (film ? 1.6 * f.Size : 1.3)); else if (f.Kind == "cut") Cut(dc, t / 0.5, f.X, -f.Y, tall, f.Size, seed);
            else if (f.Kind == "shot") Shot(dc, scene, f, t, tall); else if (f.Kind == "fire") Fire(dc, scene, f, t, tall); else if (f.Kind == "slam") Slam(dc, t / 1.6, f.X, tall, f.Size);
            else if (f.Kind == "beam") Beams(dc, scene, at, t, f.To, tall, Cyan, Crimson); else if (f.Kind == "rush" && t >= 0 && t < f.To) Rush(dc, scene, at, tall); else if (f.Kind == "boom") Boom(dc, t / 1.3, x, y, tall * (film ? 0.8 : 1));
        }
        dc.Pop(); dc.Pop(); dc.Pop(); dc.Pop(); dc.Pop(); dc.Pop();
    }

    // A sharp white star with streaks thrown outwards.
    static void Impact(DrawingContext dc, double life, double x, double y, double size, int seed)
    {
        if (life < 0 || life >= 1) return; double left = 1 - life, r = size * (1 + 1.2 * Math.Sqrt(life)); dc.PushOpacity(1 - life * life);
        dc.DrawEllipse(new RadialGradientBrush(Color.FromArgb((byte)(200 * left), 255, 240, 210), Color.FromArgb(0, 255, 150, 70)), null, new Point(x, y), r * 1.7, r * 1.7);
        for (int i = 0; i < 11; i++)
        {
            double a = (i + 0.7 * Odd(seed * 3 + i)) * Math.PI * 2 / 11, far = r * (0.9 + 1.3 * Odd(seed + i * 2.3)), near = far * life * 0.8; Vector d = new Vector(Math.Cos(a), Math.Sin(a)), n = new Vector(-d.Y, d.X) * size * 0.13 * left; var c = new Point(x, y);
            dc.DrawGeometry(Brushes.White, Line(Color.FromRgb(255, 150, 40), size * 0.05), Shape(1, c + d * near + n, c + d * far, c + d * near - n));
        }
        if (life < 0.35) dc.DrawEllipse(Brushes.White, null, new Point(x, y), size * 0.7 * (1 - life * 2.5), size * 0.7 * (1 - life * 2.5)); dc.Pop();
    }
}
