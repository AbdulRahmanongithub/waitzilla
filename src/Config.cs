using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

// A stickman fight the user made: its scenes in order.
public class CustomFight { public string id = "", name = ""; public List<string> scenes = new List<string>(); }

// From the dance maker the app used to have. Only kept so that saving doesn't throw away dances made with it.
public class CustomDance { public string id = "", name = ""; public List<string> moves = new List<string>(); }

// The user's changes to one animation. speed is 0.5, 1 or 2 so it stays on the beat; move is how big the movements are.
public class Tweak { public double speed = 1, move = 1; public bool flip; public string hero = "", foe = ""; }

public class Config
{
    public double bpm = 120, volume = 0.4, maxMinutes = 20, size = 1;
    public string side = "right", song = "", dancer1 = "", dancer2 = "", dance = "stickfight";
    public string dancer3 = "", dancer4 = "", dancer5 = "", dancer6 = "";
    public bool cut1 = true, cut2 = true, cut3 = true, cut4 = true, cut5 = true, cut6 = true, auto = true;
    public bool asked;            // the first-run question about connecting AI agents has been shown
    public List<string> apps = new List<string>();   // show the dancers only over these programs (process names); empty means everywhere
    public double posX = -1, posY = 1;               // place on the screen: 0 is left or top, 1 is right or bottom
    public bool mute;
    public string app = "";       // older settings files had one program and a side; Load moves them over
    public string trigger = "";   // start by itself only when the message has this word; empty means every message
    public List<CustomDance> dances = new List<CustomDance>();
    public List<CustomFight> fights = new List<CustomFight>();
    public List<VideoClip> clips = new List<VideoClip>();      // videos the user added
    public List<string> fight = new List<string>();   // the scenes of the stickman fight, in order; empty means the usual ones
    public Dictionary<string, Tweak> edits = new Dictionary<string, Tweak>();   // by animation id; only those the user changed
    public Dictionary<string, SongPart> parts = new Dictionary<string, SongPart>();   // by song file; only songs that don't play whole
    public SongPart Part(string file) { SongPart p; return file != null && parts.TryGetValue(file, out p) && p != null ? p : new SongPart(); }
    public Tweak Edit(string id) { Tweak t; return edits != null && edits.TryGetValue(id, out t) && t != null ? t : new Tweak(); }
    public string Dancer(int i) { return (string)typeof(Config).GetField("dancer" + (i + 1)).GetValue(this) ?? ""; }
    public void SetDancer(int i, string name) { typeof(Config).GetField("dancer" + (i + 1)).SetValue(this, name); }
    public bool Cut(int i) { return (bool)typeof(Config).GetField("cut" + (i + 1)).GetValue(this); }
    public void SetCut(int i, bool on) { typeof(Config).GetField("cut" + (i + 1)).SetValue(this, on); }

    public static readonly string Root = AppDomain.CurrentDomain.BaseDirectory;
    // Photos, songs and settings. Installed copies keep them in the user's own folder; a copy with config.json beside it is portable.
    public static readonly string Data = FindData();
    public static readonly string Music = Path.Combine(Data, "music");
    public static readonly string Characters = Path.Combine(Data, "characters");
    public static readonly string State = Path.Combine(Path.GetTempPath(), "claude-dance-overlay");
    public static readonly string FilePath = Path.Combine(Data, "config.json");

    // The app used to be called DanceApp: keep using that folder if it is the one with the user's things.
    static string Installed()
    {
        string all = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), now = Path.Combine(all, "Waitzilla"), old = Path.Combine(all, "DanceApp");
        return !Directory.Exists(now) && File.Exists(Path.Combine(old, "config.json")) ? old : now;
    }

    static string FindData()
    {
        string set = Environment.GetEnvironmentVariable("WAITZILLA_DATA");
        if (string.IsNullOrEmpty(set)) set = File.Exists(Path.Combine(Root, "config.json")) ? Root : Installed();
        Directory.CreateDirectory(set);
        string from = Path.Combine(Root, "music"), to = Path.Combine(set, "music");
        if (!Directory.Exists(to))                                          // first run: bring the sample beat
        {
            Directory.CreateDirectory(to);
            if (Directory.Exists(from)) foreach (string f in Directory.GetFiles(from)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)));
        }
        return set;
    }

    public static Config Load()
    {
        Config c;
        try { c = new JavaScriptSerializer().Deserialize<Config>(File.ReadAllText(FilePath)) ?? new Config(); }
        catch (Exception) { c = new Config(); }
        if (c.edits == null) c.edits = new Dictionary<string, Tweak>();
        if (c.parts == null) c.parts = new Dictionary<string, SongPart>();
        if (c.fights == null) c.fights = new List<CustomFight>();
        if (c.clips == null) c.clips = new List<VideoClip>();
        if (c.apps == null) c.apps = new List<string>();
        if (!string.IsNullOrEmpty(c.app)) { if (c.apps.Count == 0) c.apps.Add(c.app); c.app = ""; }
        if (c.posX < 0) c.posX = c.side == "left" ? 0 : 1;
        return c;
    }
    public void Save()
    {
        File.WriteAllText(FilePath, new JavaScriptSerializer().Serialize(this));
    }
    public string SongPath()
    {
        if (!string.IsNullOrEmpty(song) && File.Exists(Path.Combine(Music, song))) return Path.Combine(Music, song);
        return Songs().Select(s => Path.Combine(Music, s)).FirstOrDefault();
    }
    public static List<string> Songs()
    {
        if (!Directory.Exists(Music)) return new List<string>();
        return Directory.GetFiles(Music).Where(f => Media.SongTypes.Contains(Path.GetExtension(f).ToLower())).Select(Path.GetFileName).OrderBy(f => f).ToList();
    }
}
