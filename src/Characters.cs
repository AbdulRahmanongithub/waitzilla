using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Media.Imaging;

// A character that comes with the app, in builtin\<Id>. Settings store it as "kit:<Id>".
public class Character
{
    const string Prefix = "kit:";
    public string Id, Name;
    public string Key { get { return Prefix + Id; } }

    // The first six stand in for people without a photo, in this order. They are Kenney's Toon Characters (CC0); the last three are our own.
    public static readonly Character[] All =
    {
        new Character { Id = "ravi", Name = "Ravi" }, new Character { Id = "nila", Name = "Nila" }, new Character { Id = "robot", Name = "Robot" }, new Character { Id = "zombie", Name = "Zombie" },
        new Character { Id = "leo", Name = "Leo" }, new Character { Id = "maya", Name = "Maya" }, new Character { Id = "1", Name = "Davara" }, new Character { Id = "2", Name = "Minmini" },
        new Character { Id = "cat", Name = "Vibe Cat" },
    };
    public static Character For(Config c, int role) { return All.FirstOrDefault(k => k.Key == c.Dancer(role)) ?? (c.dance == Dance.CatVibe ? All.First(k => k.Id == "cat") : All[role % 6]); }

    static readonly Dictionary<string, List<BitmapSource>> loaded = new Dictionary<string, List<BitmapSource>>();
    public List<BitmapSource> Frames()
    {
        List<BitmapSource> f; if (loaded.TryGetValue(Id, out f)) return f;
        string dir = Path.Combine(Config.Root, "builtin", Id);
        return loaded[Id] = File.Exists(Path.Combine(dir, "idle.png")) ? new Performer(dir) : File.Exists(Path.Combine(dir, "bob00.png")) ? new Bopper(dir) : Media.LoadFrames(dir, false);
    }
}

// A character drawn as one smooth move that lasts two beats, kept in time with the song.
public class Bopper : List<BitmapSource>
{
    public Bopper(string dir)
    {
        foreach (string file in Directory.GetFiles(dir, "bob*.png").OrderBy(f => f))
            using (var s = File.OpenRead(file)) { var b = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad); b.Freeze(); Add(b); }
    }
    public BitmapSource At(double beat) { int i = (int)Math.Floor(beat / 2 * Count) % Count; return this[i < 0 ? i + Count : i]; }
}

// A character drawn in many poses, so arms and legs really move. As a list it holds just the standing pose.
public class Performer : List<BitmapSource>
{
    readonly Dictionary<string, BitmapSource> poses = new Dictionary<string, BitmapSource>();

    // Two poses a beat over four beats: even ones land on the beat, odd ones between. "-" means mirrored.
    static readonly Dictionary<string, string[]> Routines = new Dictionary<string, string[]>
    {
        { "sway", new[] { "wide", "switch0", "wide", "-switch0", "idle", "cheer0", "idle", "cheer0" } },
        { "wave", new[] { "show", "cheer0", "show", "cheer1", "show", "cheer0", "wide", "cheer1" } },
        { "jump", new[] { "wide", "cheer1", "wide", "jump", "wide", "cheer1", "wide", "-jump" } },
        { "hips", new[] { "behindBack", "switch1", "behindBack", "-switch1", "hold", "switch1", "hold", "-switch1" } },
        { "kick", new[] { "wide", "kick", "wide", "-kick", "show", "kick", "show", "-kick" } },
        { "spin", new[] { "wide", "cheer0", "show", "cheer0", "wide", "cheer1", "show", "cheer1" } },
        { "sit", new[] { "show", "cheer0", "show", "cheer1", "hold", "interact", "hold", "-interact" } },
    };

    public Performer(string dir)
    {
        foreach (string file in Directory.GetFiles(dir, "*.png"))
            using (var s = File.OpenRead(file)) { var b = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad); b.Freeze(); poses[Path.GetFileNameWithoutExtension(file)] = b; }
        Add(poses["idle"]);
    }

    public BitmapSource At(Pose p, double beat, out bool mirrored)
    {
        string name;
        if (p.Flip < 0) name = "back";                                         // half-way round a spin
        else if (p.Act == "walk") name = (p.Dir < 0 ? "-" : "") + "walk" + ((int)Math.Floor(beat * 4) & 7);
        else { string[] r; name = Routines.TryGetValue(p.Act, out r) ? r[(int)Math.Floor(beat * 2 + 0.5) & 7] : "idle"; }
        mirrored = name[0] == '-';
        BitmapSource b; return poses.TryGetValue(name.TrimStart('-'), out b) ? b : this[0];
    }
}
