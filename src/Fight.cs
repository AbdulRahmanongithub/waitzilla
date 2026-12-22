using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

// Two stickmen fighting: short scenes, played one after another. Blue is on the left, red on the right.
// Distances are in fighter heights. Angles are in degrees from straight down; positive is towards the opponent.
public static partial class Fight
{
    //                                      lean, front arm+elbow, back arm+elbow, front leg+knee, back leg+knee
    static readonly Dictionary<string, double[]> Poses = new Dictionary<string, double[]>
    {
        { "guard",   new double[] { 10,  48,  92,  25, 115,  28, 24, -22, 18 } },
        { "run",     new double[] { 26, -35,  80,  60,  80,  55, 50, -40, 45 } },
        { "jab",     new double[] { 16,  92,   0,  20, 120,  36, 34, -30,  6 } },
        { "windup",  new double[] { -8,  45, 100, -45, 110,  22, 28, -28, 22 } },
        { "punch",   new double[] { 26,  25, 125,  96,   0,  44, 42, -38,  4 } },
        { "block",   new double[] { -6,  75,  95,  60, 105,  26, 30, -26, 22 } },
        { "chamber", new double[] {-10,  40,  95, -10, 100,  80, 110, -6, 12 } },
        { "kick",    new double[] {-28,  30,  80, -35,  60,  92,  0,  -6,  8 } },
        { "high",    new double[] {-42,  20,  60, -45,  40, 122,  0,  -8,  6 } },
        { "duck",    new double[] { 38,  60,  95,  35, 110,  82, 118, 14, 112 } },
        { "upper",   new double[] { -6, -10,  60, 168,   4,  16,  4, -14,  8 } },
        { "flying",  new double[] {-14,  35,  70, -50,  50,  88,  0,  50, 115 } },
        { "hit",     new double[] {-30,  70,  15,  45,  20,  30, 12, -14, 34 } },
        { "gut",     new double[] { 48,  80,  15,  70,  15,  24, 22, -14, 12 } },
        { "launched",new double[] {-18, 120,  10, 100,  15,  45, 20,  20, 30 } },
        { "lying",   new double[] {  0,  35,  10, -20,  10,   4,  6,  12, 30 } },
        { "tuck",    new double[] { 24,  70,  60,  60,  60, 112, 128, 96, 128 } },
        { "bend",    new double[] {-84, -70,  20, -95,  10,  58, 84, 20, 74 } },
        { "charge",  new double[] {  2,  18,  84, -34, 104,  42, 52, -36, 26 } },
        { "blast",   new double[] { 14,  92,   0,  84,   6,  46, 48, -40,  6 } },
        { "airpunch",new double[] { 22,  94,   0, -24,  96,  66, 96, -18, 62 } },
        { "airblock",new double[] { -6,  78,  96,  62, 104,  52, 88,  10, 70 } },
        { "low",     new double[] { 62,  40,  80,  10,  90,  96, 122, -28, 74 } },
        { "draw",    new double[] {  4, -22,  60,  30,  80,  24, 22, -22, 16 } },
        { "aim",     new double[] { -2,  91,   0,  62,  52,  28, 24, -26, 12 } },
        { "recoil",  new double[] {-10, 112,  14,  72,  62,  26, 24, -28, 12 } },
        { "raise",   new double[] { -8, 158,  28, 135,  50,  26, 26, -28, 16 } },
        { "cut",     new double[] { 24,  82,   4,  60,  38,  46, 46, -38,  4 } },
        { "low cut", new double[] { 14,  12,  20,  20,  60,  34, 34, -30, 14 } },
        { "level",   new double[] { 14,  98,   2,  40,  80,  40, 38, -34,  6 } },
        { "windback",new double[] {-14, 128,  60, 100,  70,  22, 24, -30, 24 } },
        { "ready",   new double[] {  8,  42,  58,  50,  62,  30, 28, -26, 18 } },
        { "run2",    new double[] { 26,  60,  80, -35,  80, -40, 45,  55, 50 } },
        { "sheath",  new double[] { 40, -28,  40,  40,  70,  72, 84, -46, 30 } },
        { "through", new double[] { 46, 100, -14, -60,  20,  84, 88, -58, 10 } },
        { "calm",    new double[] {  2,  16,   8, -12,  14,   9,  4, -12,  4 } },
        { "heft",    new double[] {-16, 200,  22, 185,  34,  34, 44, -40, 26 } },
        { "cleave",  new double[] { 40,  38,  -6,  60,   4,  70, 66, -50,  6 } },
        { "coil",    new double[] { 22, -48,  -8, -20,  20,  44, 50, -34, 22 } },
        { "upcut",   new double[] { -8, 172,   6, 120,  30,  44, 34, -42,  4 } },
        { "twin",    new double[] {  4,  90,   0,  80,  12,  38, 34, -40,  8 } },
        { "split",   new double[] {  0,  90,   0, -90,   0,  48, 40, -48, 10 } },
        { "kneel",   new double[] {  6,  90,   0,  50,  60,  84, 86, -20, 84 } },
        { "win",     new double[] { -4, 160,  10, 150,  15,  16,  0, -16,  0 } },
    };

    // Reaches Pose at beat At, moving during the Take beats before it and holding still until then.
    public class Key
    {
        public double At, X, Hop, Turn, Take, Way = 1, Spin; public string Pose; public bool Even;     // Way: -1 when turned round; Spin: extra turn of the weapon; Even: steady speed
        public Key To(double way) { Way = way; return this; }
        public Key Whirl(double deg) { Spin = deg; return this; }
        public Key Steady() { Even = true; return this; }
    }
    static Key K(double at, double x, string pose, double take = 0.35, double hop = 0, double turn = 0) { return new Key { At = at, X = x, Pose = pose, Take = take <= 0.01 ? take : take * 0.8, Hop = hop, Turn = turn }; }

    // Something that lands at beat At. Kinds: hit, big, clash (swords), slash, shot, fall, charge (lasting To beats), beam, rush and vanish (the same), boom; swing and draw are only heard.
    public class Fx { public double At, X, Y, Size, To; public string Kind; }
    static Fx F(string kind, double at, double x = 0, double y = 0, double size = 1, double to = 0) { return new Fx { Kind = kind, At = at, X = x, Y = y, Size = size, To = to }; }

    // Eight beats that start and end with both on guard, so scenes fit together in any order.
    public class Scene { public string Id, Name; public Key[] Blue, Red; public Fx[] Effects; public string Weapon = ""; public double Out, Away, RedOut; public Foe[] Foes; public double[][] Camera; }   // Out..Away: when the weapon is in hand
    const double Home = 0.6; public const int Length = 8, MaxScenes = 12;

    static readonly Scene[] Duels =
    {
        new Scene { Id = "punches", Name = "Punch combo",
            Blue = new[] { K(0, -Home, "guard"), K(1, -0.34, "guard", 0.7), K(2, -0.3, "jab", 0.25), K(2.5, -0.34, "windup"), K(3, -0.24, "punch", 0.22), K(4, -0.34, "guard", 0.5), K(5.05, -0.44, "hit", 0.14), K(6, -0.42, "guard", 0.5), K(8, -Home, "guard", 1.2) },
            Red = new[] { K(0, Home, "guard"), K(1, 0.4, "guard", 0.7), K(2, 0.4, "block", 0.25), K(3.05, 0.5, "hit", 0.14), K(4, 0.42, "guard", 0.5), K(4.5, 0.4, "windup"), K(5, 0.26, "punch", 0.22), K(6, 0.4, "guard", 0.5), K(8, Home, "guard", 1.2) },
            Effects = new[] { F("hit", 2, 0.06, 0.72, 0.6), F("swing", 3), F("big", 3, 0.2, 0.8), F("swing", 5), F("big", 5, -0.16, 0.8) } },
        new Scene { Id = "kicks", Name = "Kicks",
            Blue = new[] { K(0, -Home, "guard"), K(1, -0.36, "guard", 0.7), K(1.6, -0.42, "chamber"), K(2, -0.34, "high", 0.25), K(2.7, -0.36, "guard", 0.4), K(4.02, -0.5, "gut", 0.15), K(5, -0.44, "guard", 0.5), K(5.7, -0.36, "chamber"), K(6, -0.42, "kick", 0.2), K(6.8, -0.66, "guard", 0.6), K(8, -Home, "guard", 0.5) },
            Red = new[] { K(0, Home, "guard"), K(1, 0.38, "guard", 0.7), K(1.9, 0.34, "duck", 0.3), K(2.8, 0.38, "guard", 0.5), K(3.5, 0.4, "chamber"), K(3.95, 0.3, "kick", 0.25), K(4.8, 0.38, "guard", 0.5), K(5.7, 0.36, "chamber"), K(6, 0.42, "kick", 0.2), K(6.8, 0.66, "guard", 0.6), K(8, Home, "guard", 0.5) },
            Effects = new[] { F("swing", 2), F("swing", 4), F("big", 4, -0.24, 0.55), F("swing", 6), F("big", 6, 0, 0.55, 1.3) } },
        new Scene { Id = "knockout", Name = "Red knockout",
            Blue = new[] { K(0, -Home, "guard"), K(1, -0.36, "guard", 0.7), K(1.5, -0.4, "windup"), K(2, -0.28, "punch", 0.22), K(2.7, -0.34, "guard", 0.4), K(3.1, -0.4, "hit", 0.12), K(3.6, -0.62, "launched", 0.5, 0.42, -50), K(4.2, -0.85, "lying", 0.6, 0, -90), K(5.7, -0.85, "lying", 0.3, 0, -90), K(6.8, -0.75, "duck", 0.9), K(7.5, -0.64, "guard", 0.6), K(8, -Home, "guard") },
            Red = new[] { K(0, Home, "guard"), K(1, 0.38, "guard", 0.7), K(1.9, 0.34, "duck", 0.3), K(2.7, 0.24, "duck"), K(3, 0.16, "upper", 0.2, 0.14), K(3.8, 0.24, "guard", 0.5), K(4.7, 0.35, "win", 0.5), K(6, 0.35, "win"), K(7, 0.5, "guard", 0.7), K(8, Home, "guard", 0.6) },
            Effects = new[] { F("swing", 2), F("swing", 3), F("big", 3, -0.2, 0.92, 1.4), F("fall", 4.2, -1.05) } },
        new Scene { Id = "fast", Name = "Fast hands",
            Blue = new[] { K(0, -Home, "guard"), K(1.4, -0.36, "guard", 0.8), K(2, -0.3, "jab", 0.2), K(2.5, -0.34, "block", 0.2), K(3, -0.28, "punch", 0.22), K(3.5, -0.34, "block", 0.22), K(4, -0.3, "jab", 0.2), K(4.5, -0.34, "block", 0.2), K(5, -0.36, "chamber", 0.3), K(5.3, -0.42, "kick", 0.2), K(6.1, -0.68, "guard", 0.6), K(8, -Home, "guard", 0.6) },
            Red = new[] { K(0, Home, "guard"), K(1.4, 0.38, "guard", 0.8), K(2, 0.38, "block", 0.2), K(2.5, 0.32, "jab", 0.2), K(3, 0.38, "block", 0.2), K(3.5, 0.3, "punch", 0.22), K(4, 0.38, "block", 0.2), K(4.5, 0.32, "jab", 0.2), K(5, 0.36, "chamber", 0.3), K(5.3, 0.42, "kick", 0.2), K(6.1, 0.68, "guard", 0.6), K(8, Home, "guard", 0.6) },
            Effects = new[] { F("hit", 2, 0.06, 0.72, 0.6), F("hit", 2.5, -0.04, 0.72, 0.6), F("hit", 3, 0.08, 0.74, 0.7), F("hit", 3.5, -0.06, 0.74, 0.7), F("hit", 4, 0.06, 0.72, 0.6), F("hit", 4.5, -0.04, 0.72, 0.6), F("swing", 5.3), F("big", 5.3, 0, 0.55, 1.3) } },
        new Scene { Id = "flying", Name = "Blue knockout",
            Blue = new[] { K(0, -Home, "guard"), K(1.7, -0.5, "duck", 0.4), K(2.6, -0.42, "duck"), K(3.4, -0.3, "guard", 0.5), K(3.8, -0.26, "duck", 0.25), K(4, -0.18, "upper", 0.18, 0.16), K(4.8, -0.22, "guard", 0.5), K(5.6, -0.3, "win", 0.5), K(6.6, -0.3, "win"), K(7.4, -0.5, "guard", 0.6), K(8, -Home, "guard") },
            Red = new[] { K(0, Home, "guard"), K(1.1, 0.72, "duck", 0.5), K(1.9, 0.4, "flying", 0.5, 0.52), K(2.4, 0.2, "flying", 0.5, 0.5), K(2.9, 0.3, "duck", 0.4), K(3.5, 0.3, "guard", 0.4), K(4.1, 0.34, "hit", 0.12), K(4.6, 0.62, "launched", 0.5, 0.55, -50), K(5.3, 0.85, "lying", 0.7, 0, -90), K(6.1, 0.85, "lying", 0.3, 0, -90), K(7, 0.75, "duck", 0.8), K(7.6, 0.64, "guard", 0.5), K(8, Home, "guard") },
            Effects = new[] { F("swing", 2.1), F("swing", 4), F("big", 4, 0.14, 0.95, 1.6), F("fall", 5.3, 1.05) } },
        new Scene { Id = "guns", Name = "Gun fight", Weapon = "gun", Out = 1.1, Away = 7.3, RedOut = 5.8,
            Blue = new[] { K(0, -Home, "guard"), K(1, -0.8, "draw", 0.6), K(1.7, -0.82, "aim", 0.4), K(2.5, -0.82, "aim"), K(2.62, -0.84, "recoil", 0.1), K(3, -0.82, "aim", 0.3), K(3.5, -0.82, "aim"), K(3.62, -0.84, "recoil", 0.1), K(4, -0.82, "aim", 0.3), K(4.5, -0.82, "aim"), K(4.62, -0.84, "recoil", 0.1), K(5.1, -0.82, "aim", 0.35), K(6.5, -0.82, "aim"), K(6.62, -0.85, "recoil", 0.1), K(7.2, -0.8, "draw", 0.5), K(8, -Home, "guard", 0.6) },
            Red = new[] { K(0, Home, "guard"), K(1.4, 0.8, "guard", 0.6), K(2.6, 0.8, "bend", 0.4), K(2.95, 0.8, "bend"), K(3.3, 0.8, "guard", 0.3), K(3.6, 0.78, "low", 0.2), K(4.2, 0.78, "duck", 0.3), K(4.8, 0.78, "duck"), K(5.15, 0.84, "tuck", 0.35, 0.55, -180), K(5.5, 0.9, "duck", 0.35, 0, -360), K(5.51, 0.9, "duck", 0.01), K(5.85, 0.84, "draw", 0.3), K(6.2, 0.82, "aim", 0.3), K(6.5, 0.82, "aim"), K(6.62, 0.85, "recoil", 0.1), K(7.2, 0.8, "draw", 0.5), K(8, Home, "guard", 0.6) },
            Effects = new[] { F("draw", 1.2), F("shot", 2.5, -0.36, 0, 1, 1.6), F("shot", 3.5, -0.36, 0, 1, 1.6), F("shot", 4.5, -0.36, 0, 1, 1.6), F("draw", 5.85), F("swing", 5.15), F("shot", 6.5, -0.36, 0, 1, 0), F("shot", 6.5, 0.36, 0, 1, 0), F("clash", 6.58, 0, 0.78, 1.5) } },
        new Scene { Id = "swords", Name = "Sword fight", Weapon = "sword", Out = 0.7, Away = 7.5, RedOut = 0.7,
            Blue = new[] { K(0, -Home, "guard"), K(0.8, -0.62, "draw", 0.5), K(1.6, -0.66, "raise", 0.5), K(2, -0.62, "cut", 0.2), K(2.5, -0.62, "low cut"), K(3, -0.6, "level", 0.2), K(3.6, -0.64, "raise"), K(4, -0.6, "cut", 0.2), K(4.7, -0.6, "ready", 0.4), K(5, -0.6, "low", 0.2), K(5.6, -0.52, "raise", 0.4), K(6, -0.34, "cut", 0.18), K(6.9, -0.5, "ready", 0.5), K(7.5, -0.55, "draw", 0.4), K(8, -Home, "guard", 0.4) },
            Red = new[] { K(0, Home, "guard"), K(0.8, 0.62, "draw", 0.5), K(1.6, 0.66, "raise", 0.5), K(2, 0.62, "cut", 0.2), K(2.5, 0.62, "low cut"), K(3, 0.6, "level", 0.2), K(3.6, 0.64, "raise"), K(4, 0.6, "cut", 0.2), K(4.6, 0.56, "windback", 0.4), K(5, 0.36, "level", 0.22), K(5.6, 0.46, "ready", 0.4), K(6.08, 0.5, "gut", 0.14), K(6.8, 0.6, "duck", 0.4), K(7.5, 0.62, "draw", 0.5), K(8, Home, "guard", 0.4) },
            Effects = new[] { F("draw", 0.8), F("swing", 2), F("clash", 2, 0, 0.72), F("swing", 3), F("clash", 3, 0, 0.78), F("swing", 4), F("clash", 4, 0, 0.72, 1.3), F("swing", 5), F("slash", 6, 0.36, 0.66, 1) } },
        new Scene { Id = "air", Name = "Air combo",
            Blue = new[] { K(0, -Home, "guard"), K(1, -0.46, "duck", 0.5), K(1.5, -0.34, "airpunch", 0.35, 0.3), K(1.8, -0.36, "airblock", 0.2, 0.4), K(2.1, -0.32, "airpunch", 0.2, 0.44), K(2.5, -0.36, "airblock", 0.2, 0.46), K(3, -0.3, "flying", 0.3, 0.42), K(3.3, -0.3, "flying", 0.2, 0.36), K(3.9, -0.36, "duck", 0.5), K(4.7, -0.4, "guard", 0.5), K(5.3, -0.4, "win", 0.4), K(6.3, -0.4, "win"), K(8, -Home, "guard", 0.8) },
            Red = new[] { K(0, Home, "guard"), K(1, 0.46, "duck", 0.5), K(1.5, 0.38, "airblock", 0.35, 0.3), K(1.8, 0.34, "airpunch", 0.2, 0.4), K(2.1, 0.38, "airblock", 0.2, 0.44), K(2.5, 0.34, "airpunch", 0.2, 0.46), K(3.06, 0.4, "hit", 0.14, 0.44), K(3.4, 0.66, "launched", 0.3, 0.3, -60), K(3.8, 0.85, "lying", 0.4, 0, -90), K(5.6, 0.85, "lying", 0.3, 0, -90), K(6.7, 0.75, "duck", 0.9), K(7.5, 0.64, "guard", 0.6), K(8, Home, "guard") },
            Effects = new[] { F("hit", 1.5, 0.06, 1, 0.8), F("hit", 1.8, -0.04, 1.1, 0.8), F("hit", 2.1, 0.06, 1.14, 0.8), F("hit", 2.5, -0.04, 1.16, 0.8), F("swing", 3), F("big", 3, 0.24, 0.98, 1.5), F("fall", 3.8, 1.05, 0, 1.3) } },
        new Scene { Id = "energy", Name = "Energy clash",
            Blue = new[] { K(0, -Home, "guard"), K(0.9, -0.84, "charge", 0.6), K(2.8, -0.84, "charge"), K(3, -0.8, "blast", 0.18), K(5.1, -0.86, "blast", 2), K(5.3, -0.98, "hit", 0.15, 0.12), K(6, -1, "duck", 0.5), K(7, -0.85, "guard", 0.6), K(8, -Home, "guard", 0.6) },
            Red = new[] { K(0, Home, "guard"), K(0.9, 0.84, "charge", 0.6), K(2.8, 0.84, "charge"), K(3, 0.8, "blast", 0.18), K(5.1, 0.86, "blast", 2), K(5.3, 0.98, "hit", 0.15, 0.12), K(6, 1, "duck", 0.5), K(7, 0.85, "guard", 0.6), K(8, Home, "guard", 0.6) },
            Effects = new[] { F("charge", 0.9, 0, 0, 1, 2.1), F("beam", 3, 0, 0.8, 1, 2.2), F("boom", 5.2, 0, 0.8, 2) } },
        new Scene { Id = "rush", Name = "Lightning rush",
            Blue = new[] { K(0, -Home, "guard"), K(0.7, -0.66, "duck", 0.4), K(1, -0.47, "punch", 0.2), K(4, -0.47, "punch"), K(4.4, -0.56, "windup", 0.3), K(4.8, -0.28, "punch", 0.14), K(5.6, -0.34, "guard", 0.4), K(8, -Home, "guard", 0.8) },
            Red = new[] { K(0, Home, "guard"), K(0.7, 0.66, "duck", 0.4), K(1, 0.47, "punch", 0.2), K(4, 0.47, "punch"), K(4.4, 0.4, "block", 0.3), K(4.85, 0.6, "gut", 0.12), K(5.4, 0.95, "duck", 0.5), K(6.4, 0.9, "duck"), K(7.2, 0.75, "guard", 0.5), K(8, Home, "guard", 0.5) },
            Effects = new[] { F("swing", 1), F("rush", 1, 0, 0.7, 1, 3), F("swing", 4.8), F("big", 4.8, 0.24, 0.68, 1.6) } },
        new Scene { Id = "vanish", Name = "Vanish and clash", Camera = new[] { new[] { 0, 0, 1.5 }, new[] { 1, 0, 1.5 }, new[] { 1.4, 0, 0.98 }, new[] { 4.2, 0, 1.02 }, new[] { 5.6, 0, 1.2 }, new[] { 8, 0, 1.3 } },
            Blue = new[] { K(0, -Home, "guard"), K(0.9, -0.62, "duck", 0.5), K(1.2, -0.3, "run", 0.2), K(4.6, -0.75, "low cut", 0.2), K(5.6, -0.75, "low cut"), K(6.4, -0.7, "guard", 0.6), K(8, -Home, "guard") },
            Red = new[] { K(0, Home, "guard"), K(0.9, 0.62, "duck", 0.5), K(1.2, 0.3, "run", 0.2), K(4.6, 0.75, "low cut", 0.2), K(5.6, 0.75, "low cut"), K(6.4, 0.8, "duck", 0.5), K(7.4, 0.68, "guard", 0.6), K(8, Home, "guard") },
            Effects = new[] { F("swing", 1.2), F("vanish", 1.2, 0, 0, 1, 3.4), F("hit", 1.5, 0, 0.7), F("hit", 1.75, -0.6, 1), F("hit", 2, 0.5, 1.15), F("hit", 2.25, 0.75, 0.5), F("hit", 2.5, -0.3, 1.2), F("hit", 2.75, -0.8, 0.55),
                F("hit", 3, 0.2, 0.9), F("hit", 3.25, 0.7, 1.1), F("hit", 3.5, -0.5, 0.8), F("hit", 3.75, 0.4, 0.5), F("big", 4, 0, 1, 2), F("swing", 4.6) } },
        new Scene { Id = "cheer", Name = "Victory",
            Blue = new[] { K(0, -Home, "guard"), K(1, -0.55, "duck", 0.4), K(1.5, -0.55, "win", 0.35, 0.22), K(2, -0.55, "duck", 0.35), K(2.5, -0.55, "win", 0.35, 0.22), K(3, -0.5, "duck", 0.35), K(3.6, -0.4, "tuck", 0.45, 0.55, 180), K(4.1, -0.3, "duck", 0.4, 0, 360), K(4.11, -0.3, "duck", 0.01), K(5, -0.41, "jab", 0.4), K(5.7, -0.4, "win", 0.4), K(6.6, -0.4, "win"), K(8, -Home, "guard", 1) },
            Red = new[] { K(0, Home, "guard"), K(1, 0.55, "win", 0.4), K(1.5, 0.55, "duck", 0.35), K(2, 0.55, "win", 0.35, 0.22), K(2.5, 0.55, "duck", 0.35), K(3, 0.5, "win", 0.35, 0.22), K(3.5, 0.4, "duck", 0.4), K(5, 0.41, "jab", 0.5), K(5.7, 0.4, "win", 0.4), K(6.6, 0.3, "win"), K(8, Home, "guard", 1) },
            Effects = new[] { F("swing", 3.6), F("hit", 5, 0, 0.72, 0.8) } },
    };
    public static readonly Scene[] Scenes = Films.Concat(Duels).ToArray();
    static readonly string[] Usual = { "iai", "bladedance", "rush", "twinguns", "reaper", "vanish", "meteor", "giant" };
    public static string[] Order(Config c)
    {
        var made = c.fights.FirstOrDefault(f => f.id == c.dance); var own = ((made == null ? c.fight : made.scenes) ?? new List<string>()).Where(id => Scenes.Any(s => s.Id == id)).Take(MaxScenes).ToArray(); return own.Length > 0 ? own : Usual;
    }
    public static Scene Find(string id) { return Scenes.First(s => s.Id == id); }

    static double Ease(double x) { x = Math.Max(0.0, Math.Min(1.0, x)); return x * x * (3 - 2 * x); }

    // How far from key a to key b. Fast moves snap and go slightly past before settling.
    static double Along(Key a, Key b, double beat)
    {
        double take = Math.Max(0.001, Math.Min(b.Take, b.At - a.At)), x = Math.Max(0, Math.Min(1, (beat - b.At + take) / take)); if (b.Take <= 0.01) return 1;   // a cut, such as a finished flip counting as upright
        return b.Even ? x : take < 0.22 ? 1 - Math.Pow(1 - x, 2.6) : Ease(x);
    }

    static Point Step(Point p, double deg, double len) { double a = deg * Math.PI / 180; return new Point(p.X + len * Math.Sin(a), p.Y + len * Math.Cos(a)); }

    const double Lean = 14;   // a weapon points a little above the forearm

    // Joints at a beat, y down, with the lowest one on the floor (y = 0) unless jumping.
    // Order: hip, neck, head, elbow, hand, elbow, hand, knee, foot, toe, knee, foot, toe; then a point one unit along and one above the weapon in each hand
    static Point[] Body(Key[] keys, double beat, double face)
    {
        int n = 1; while (n < keys.Length - 1 && keys[n].At < beat) n++;
        Key a = keys[n - 1], b = keys[n]; double u = Along(a, b, beat); face *= a.Way + (b.Way - a.Way) * u;
        double[] p = Poses[a.Pose], q = Poses[b.Pose], v = new double[9]; for (int i = 0; i < 9; i++) v[i] = p[i] + (q[i] - p[i]) * u;
        double x = a.X + (b.X - a.X) * u, hop = a.Hop + (b.Hop - a.Hop) * u, turn = a.Turn + (b.Turn - a.Turn) * u;
        double upright = 1 - Math.Min(1, Math.Abs(turn % 360) / 40), bounce = (0.5 - 0.5 * Math.Cos(beat * 2 * Math.PI)) * 9 * upright;   // knees dip between beats
        v[5] += bounce * 0.5; v[6] += bounce; v[7] += bounce * 0.5; v[8] += bounce; v[1] += bounce * 0.4;

        var j = new Point[17]; j[0] = new Point(0, 0); double back = 180 - v[0];
        j[1] = Step(j[0], back, 0.3); j[2] = Step(j[1], back - v[0] * 0.2, 0.115); Point s = Step(j[0], back, 0.27);
        for (int k = 0; k < 2; k++)
        {
            double arm = v[1 + 2 * k], leg = v[5 + 2 * k], shin = leg - v[6 + 2 * k];
            j[3 + 2 * k] = Step(s, arm, 0.16); j[4 + 2 * k] = Step(j[3 + 2 * k], arm + v[2 + 2 * k], 0.16);
            j[7 + 3 * k] = Step(j[0], leg, 0.25); j[8 + 3 * k] = Step(j[7 + 3 * k], shin, 0.25); j[9 + 3 * k] = Step(j[8 + 3 * k], shin + 85, 0.06);
        }
        double spin = a.Spin + (b.Spin - a.Spin) * u;
        for (int k = 0; k < 2; k++) { double hold = v[1 + 2 * k] + v[2 + 2 * k] + (k == 0 ? spin + Lean : 0); j[13 + 2 * k] = Step(j[4 + 2 * k], hold, 1); j[14 + 2 * k] = Step(j[4 + 2 * k], hold + 90, 1); }
        double r = turn * Math.PI / 180, c = Math.Cos(r), z = Math.Sin(r), low = -9;
        for (int i = 0; i < 17; i++) { j[i] = new Point(j[i].X * c - j[i].Y * z, j[i].X * z + j[i].Y * c); if (i < 13) low = Math.Max(low, j[i].Y + (i == 2 ? 0.07 : 0.02)); }
        for (int i = 0; i < 17; i++) j[i] = new Point(x + face * j[i].X, j[i].Y - low - hop);
        return j;
    }

    static Pen Line(Color c, double w) { return new Pen(new SolidColorBrush(c), w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; }
    static readonly Color Ink = Color.FromRgb(24, 24, 32);

    static bool Heavy(Fx f) { return f.Kind == "big" || f.Kind == "slash" || f.Kind == "boom" || f.Kind == "clash" && f.Size > 1; }

    // Lines rushing in towards a heavy blow, as in anime.
    static void SpeedLines(DrawingContext dc, double life, double x, double y, double tall, int seed)
    {
        if (life < 0 || life >= 1) return;
        dc.PushOpacity(0.85 * (1 - life));
        for (int i = 0; i < 26; i++)
        {
            double a = (i + 0.35 * Math.Sin(i * 7.3 + seed)) * Math.PI / 13, near = tall * (0.36 + 0.12 * Math.Abs(Math.Sin(i * 3.1 + seed)) + 0.25 * life), far = near + tall * (0.22 + 0.3 * Math.Abs(Math.Sin(i * 5.7 + seed)));
            Point tip = new Point(x + near * Math.Cos(a), y + near * Math.Sin(a)), end = new Point(x + far * Math.Cos(a), y + far * Math.Sin(a)); if (tip.Y > 0) continue;
            Vector n = new Vector(-Math.Sin(a), Math.Cos(a)) * tall * 0.012; if (end.Y > 0) end = tip + (end - tip) * (tip.Y / (tip.Y - end.Y));
            var g = new StreamGeometry(); using (var o = g.Open()) { o.BeginFigure(tip, true, true); o.LineTo(end + n, true, false); o.LineTo(end - n, true, false); }
            dc.DrawGeometry(i % 3 == 0 ? new SolidColorBrush(Ink) : (Brush)Brushes.White, null, g);
        }
        dc.Pop();
    }

    static Color Pale(Color c, byte alpha, double white) { return Color.FromArgb(alpha, (byte)(c.R + (255 - c.R) * white), (byte)(c.G + (255 - c.G) * white), (byte)(c.B + (255 - c.B) * white)); }

    // Energy rising round a fighter while they charge up.
    static void Aura(DrawingContext dc, Key[] keys, double at, double u, double tall, Color c)
    {
        double grow = Ease(u * 3), x = Body(keys, at, 1)[0].X * tall;
        var glow = new RadialGradientBrush(Pale(c, (byte)(170 * grow), 0.35), Pale(c, 0, 0)); double throb = 1 + 0.08 * Math.Sin(at * 26);
        dc.DrawEllipse(glow, null, new Point(x, -tall * 0.48), tall * 0.46 * throb * grow, tall * 0.72 * throb * grow);
        for (int i = 0; i < 16; i++)
        {
            double life = (at * (1.3 + 0.2 * (i % 4)) + i * 0.618) % 1, side = ((i * 0.381) % 1 - 0.5) * 2, y = -tall * (0.02 + 1.05 * life), len = tall * 0.17 * Math.Sin(Math.PI * life) * grow, px = x + side * tall * 0.36 * (1 - 0.45 * life);
            dc.DrawLine(Line(Pale(c, (byte)(230 * Math.Sin(Math.PI * life)), i % 2 == 0 ? 0.75 : 0.2), tall * 0.022), new Point(px, y), new Point(px, y - len));
        }
    }

    static void Beams(DrawingContext dc, Scene scene, double at, double t, double lasts, double tall, Color blue, Color red)
    {
        if (t < 0 || t >= lasts) return;
        double reach = Ease(t / 0.35), push = 0.1 * Math.Sin(t * 5) * Ease(t - 0.35), y = -Body(scene.Blue, at, 1)[4].Y; y = -y * tall;
        foreach (int face in new[] { -1, 1 })
        {
            Color c = face > 0 ? blue : red; double from = (Body(face > 0 ? scene.Blue : scene.Red, at, face)[4].X + face * 0.05) * tall, to = from + (push * tall - from) * reach, w = tall * (0.15 + 0.02 * Math.Sin(at * 40 + face));
            Point a = new Point(from, y), b = new Point(to, y);
            dc.DrawLine(Line(Pale(c, 90, 0), w * 1.5), a, b); dc.DrawLine(Line(Pale(c, 230, 0.15), w), a, b); dc.DrawLine(Line(Pale(c, 255, 0.65), w * 0.62), a, b); dc.DrawLine(Line(Colors.White, w * 0.32), a, b);
            dc.DrawEllipse(new SolidColorBrush(Pale(c, 220, 0.4)), null, a, w * 0.8, w * 0.8); dc.DrawEllipse(Brushes.White, null, a, w * 0.45, w * 0.45);
        }
        if (reach < 1) return;
        double grow = 0.12 + 0.13 * (t - 0.35) / (lasts - 0.35), throb = 1 + 0.12 * Math.Sin(at * 45); var ball = new Point(push * tall, y);
        dc.DrawEllipse(new RadialGradientBrush(Color.FromArgb(255, 255, 255, 255), Color.FromArgb(0, 255, 214, 90)), null, ball, tall * grow * 2.1 * throb, tall * grow * 2.1 * throb);
        dc.DrawEllipse(Brushes.White, null, ball, tall * grow * throb, tall * grow * throb);
        Sparks(dc, at * 2.3 % 1, ball.X, y, tall * grow * 1.3); Sparks(dc, (at * 2.3 + 0.5) % 1, ball.X, y, tall * grow * 1.1);
    }

    static double Odd(double n) { double v = Math.Sin(n * 127.1 + 3.7) * 43758.5; return v - Math.Floor(v); }   // looks random, but the same every time

    // Blows too fast to follow: a blur of arms from both sides, with a new meeting point 16 times a beat.
    static void Rush(DrawingContext dc, Scene scene, double at, double tall)
    {
        int tick = (int)Math.Floor(at * 16); double u = at * 16 - tick;
        foreach (int face in new[] { -1, 1 })
        {
            var j = Body(face > 0 ? scene.Blue : scene.Red, at, face); Point from = Mix(j[0], j[1], 0.9); Color c = face > 0 ? Cyan : Crimson;
            for (int i = 7; i >= 0; i--)
            {
                double n = (tick - i) * 2 + face; var fist = new Point(-face * 0.03 + (Odd(n) - 0.5) * 0.12, -(0.42 + 0.56 * Odd(n + 0.5))); var elbow = Mix(from, fist, 0.5) + new Vector(0, (Odd(n + 0.2) - 0.3) * 0.12);
                Limb(dc, Line(i == 0 ? c : Pale(c, (byte)(210 - i * 24), 0.35), tall * (i == 0 ? 0.074 : 0.05)), tall, from, elbow, fist); if (i == 0) Limb(dc, Line(face > 0 ? White : Shade, tall * 0.048), tall, from, elbow, fist);
                var g = new StreamGeometry(); using (var o = g.Open()) { o.BeginFigure(At(fist, tall), true, true); o.LineTo(At(from + new Vector(0, 0.02), tall), true, false); o.LineTo(At(from - new Vector(0, 0.02), tall), true, false); }
                dc.DrawGeometry(new SolidColorBrush(Pale(c, 60, 0.7)), null, g);
            }
        }
        for (int i = 0; i < 4; i++) { double n = tick - i; Impact(dc, (i + u) / 4, (Odd(n * 3.1) - 0.5) * 0.24 * tall, -(0.45 + 0.52 * Odd(n * 1.7 + 0.4)) * tall, tall * 0.08, tick - i); }
    }

    // Both move too fast to see: only streaks between the places where they clash, and a shape for an instant at each.
    static void Vanished(DrawingContext dc, Scene scene, double at, double tall)
    {
        var stops = scene.Effects.Where(f => f.Kind == "hit" || f.Kind == "big").ToArray();
        for (int i = 0; i < stops.Length; i++)
        {
            double t = at - stops[i].At; var here = new Point(stops[i].X, -stops[i].Y);
            foreach (int face in new[] { -1, 1 })
            {
                Color c = face > 0 ? Cyan : Crimson; var before = i == 0 ? new Point(-face * 0.4, -0.5) : new Point(stops[i - 1].X, -stops[i - 1].Y); double arch = 0.22 * face * (i % 2 == 0 ? 1 : -1);
                if (t > -0.16 && t < 0.3)                                                                  // the dash there: a tapering arc that fades
                {
                    double front = Ease((t + 0.16) / 0.16), back = Ease((t + 0.02) / 0.3); Vector across = here - before; across = new Vector(-across.Y, across.X);
                    Func<double, Point> on = q => before + (here - before) * q + across * arch * 4 * q * (1 - q);
                    for (int k = 0; k < 10; k++) { double q = back + (front - back) * k / 10, z = back + (front - back) * (k + 1) / 10; dc.DrawLine(Line(Pale(c, (byte)(230 * (k + 1) / 10 * Math.Min(1, 1.3 - 3 * Math.Max(0, t))), 0.25), tall * 0.012 * (k + 2) / 2), At(on(q), tall), At(on(z), tall)); }
                }
                if (t < 0 || t > 0.14) continue;
                string pose = new[] { "airpunch", "flying", "airblock", "kick" }[(i + (face > 0 ? 0 : 2)) % 4];
                var one = new[] { K(0, 0, pose), K(1, 0, pose) }; var j = Body(one, 0, face); double dx = here.X - face * 0.34, dy = here.Y + 0.74; dy = Math.Min(0, dy); for (int k = 0; k < 13; k++) j[k] = new Point(j[k].X + dx, j[k].Y + dy);
                Figure(dc, j, tall, face > 0 ? White : Shade, c, 1, 1 - t / 0.14);
            }
        }
    }

    static void Boom(DrawingContext dc, double life, double x, double y, double tall)
    {
        if (life < 0 || life >= 1) return;
        double r = tall * (0.25 + 0.5 * Math.Sqrt(life)), left = 1 - life; var at = new Point(x, y);
        dc.DrawEllipse(new RadialGradientBrush(Color.FromArgb((byte)(255 * left), 255, 255, 255), Color.FromArgb(0, 255, 150, 40)) { GradientStops = new GradientStopCollection { new GradientStop(Color.FromArgb((byte)(255 * left), 255, 255, 255), 0), new GradientStop(Color.FromArgb((byte)(240 * left), 255, 224, 110), 0.45), new GradientStop(Color.FromArgb((byte)(200 * left), 255, 120, 40), 0.75), new GradientStop(Color.FromArgb(0, 255, 90, 30), 1) } }, null, at, r, r);
        dc.DrawEllipse(null, Line(Color.FromArgb((byte)(255 * left), 255, 255, 255), tall * 0.05 * left), at, r * 1.25, r * 0.8);
        Sparks(dc, life, x, y, tall * 0.34); Dust(dc, life, x, tall);
    }

    static void Shot(DrawingContext dc, Scene scene, Fx f, double t, double tall)
    {
        if (t < 0 || t > 0.6) return;
        double face = f.X < 0 ? 1 : -1; var j = Body(face > 0 ? scene.Blue : scene.Red, f.At, face); Point h = j[4]; Vector d = new Vector(face, 0);
        Point muzzle = h + new Vector(d.Y, -d.X) * face * 0.035 + d * 0.16; double gone = t * 5, far = Math.Abs(f.To - muzzle.X);
        if (gone < far)
        {
            Point tip = muzzle + new Vector(face, 0) * gone, tail = muzzle + new Vector(face, 0) * Math.Max(0, gone - 0.3);
            dc.DrawLine(Line(Color.FromArgb(150, 255, 170, 40), tall * 0.03), At(tail, tall), At(tip, tall)); dc.DrawLine(Line(Color.FromRgb(255, 236, 130), tall * 0.035), At(tip - new Vector(face, 0) * 0.06, tall), At(tip, tall));
        }
        if (t < 0.18) Impact(dc, t / 0.18, (muzzle.X + face * 0.04) * tall, muzzle.Y * tall, tall * 0.08, 5);
        double puff = t / 0.6; dc.DrawEllipse(new SolidColorBrush(Color.FromArgb((byte)(120 * (1 - puff)), 225, 225, 230)), null, new Point(muzzle.X * tall, (muzzle.Y - 0.1 * puff) * tall), tall * (0.03 + 0.05 * puff), tall * (0.03 + 0.05 * puff));
    }

    static void Sparks(DrawingContext dc, double life, double x, double y, double size)
    {
        if (life < 0 || life >= 1) return;
        dc.PushOpacity(1 - life * life);
        for (int i = 0; i < 12; i++)
        {
            double a = i * 2.4, far = size * (0.7 + 0.5 * (i % 3)) * (0.4 + 1.5 * Math.Sqrt(life)), near = far * (0.35 + 0.5 * life), drop = size * life * life;
            dc.DrawLine(Line(i % 2 == 0 ? Color.FromRgb(255, 214, 80) : Colors.White, size * 0.13), new Point(x + near * Math.Cos(a), y + near * Math.Sin(a) + drop), new Point(x + far * Math.Cos(a), y + far * Math.Sin(a) + drop));
        }
        if (life < 0.4) dc.DrawEllipse(Brushes.White, null, new Point(x, y), size * 0.5 * (1 - life * 2), size * 0.5 * (1 - life * 2)); dc.Pop();
    }

    static void Slash(DrawingContext dc, double life, double x, double y, double tall)
    {
        if (life < 0 || life >= 1) return;
        double r = tall * 0.34 * Math.Min(1, 0.5 + life * 2), w = tall * 0.05 * (1 - life); dc.PushOpacity(1 - life * life); dc.PushTransform(new RotateTransform(52, x, y));
        var g = new StreamGeometry(); using (var o = g.Open()) { o.BeginFigure(new Point(x - r, y), true, true); o.LineTo(new Point(x, y - w), true, true); o.LineTo(new Point(x + r, y), true, true); o.LineTo(new Point(x, y + w), true, true); }
        dc.DrawGeometry(Brushes.White, Line(Color.FromRgb(90, 190, 255), tall * 0.012), g); dc.Pop(); dc.Pop();
    }
    static Point At(Point p, double tall) { return new Point(p.X * tall, p.Y * tall); }
    static Point Mix(Point a, Point b, double u) { return a + (b - a) * u; }
    static void Limb(DrawingContext dc, Pen pen, double tall, params Point[] p)
    {
        var g = new StreamGeometry(); using (var o = g.Open()) { o.BeginFigure(At(p[0], tall), false, false); for (int i = 1; i < p.Length; i++) o.LineTo(At(p[i], tall), true, true); }
        dc.DrawGeometry(null, pen, g);
    }

    static void Dust(DrawingContext dc, double life, double x, double tall)
    {
        if (life < 0 || life >= 1) return;
        for (int i = 0; i < 7; i++)
        {
            double k = (i - 3) / 3.0, r = tall * (0.035 + 0.05 * life) * (1 - 0.35 * Math.Abs(k));
            dc.DrawEllipse(new SolidColorBrush(Color.FromArgb((byte)(170 * (1 - life)), 214, 208, 198)), null, new Point(x + k * tall * (0.2 + 0.25 * life), -r - tall * 0.08 * life * (1 - Math.Abs(k) * 0.5)), r * 1.3, r);
        }
    }
}
