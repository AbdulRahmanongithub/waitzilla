using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

// Connects Waitzilla to AI agents, by adding commands to the agent's own hook settings. Everything else in those files is kept.
public class Agent
{
    public string Name, Note = "";
    string folder, file, program;              // program: looked for on the PATH when the folder alone doesn't prove the agent is there
    bool flat, own;                            // flat: commands sit directly in the event's list. own: the file is only ours
    string key = "command", wait = "timeout"; int unit = 1;
    string[] starts, stops, quick = new string[0];   // quick: events that allow at most 3 seconds

    const string Script = "waitzilla.ps1";
    static string Home(string variable, string name)
    {
        string set = variable == null ? null : Environment.GetEnvironmentVariable(variable);
        return string.IsNullOrEmpty(set) ? Path.Combine(Environment.GetEnvironmentVariable("USERPROFILE") ?? "", name) : set;
    }

    public static Agent[] All()
    {
        return new[]
        {
            new Agent { Name = "Claude Code", folder = Home("CLAUDE_CONFIG_DIR", ".claude"), file = "settings.json", starts = new[] { "UserPromptSubmit" }, stops = new[] { "Stop", "SessionEnd" } },
            new Agent { Name = "Codex", folder = Home("CODEX_HOME", ".codex"), file = "hooks.json", starts = new[] { "UserPromptSubmit" }, stops = new[] { "Stop", "Interrupt", "SessionEnd" }, quick = new[] { "Interrupt", "SessionEnd" }, Note = "Codex asks you to trust it once: type /hooks in Codex." },
            new Agent { Name = "Gemini CLI", folder = Home(null, ".gemini"), file = "settings.json", program = "gemini", unit = 1000, starts = new[] { "BeforeAgent" }, stops = new[] { "AfterAgent", "SessionEnd" } },
            new Agent { Name = "Cursor", folder = Home(null, ".cursor"), file = "hooks.json", flat = true, starts = new[] { "beforeSubmitPrompt" }, stops = new[] { "stop", "sessionEnd" } },
            new Agent { Name = "GitHub Copilot CLI", folder = Home("COPILOT_HOME", ".copilot"), file = @"hooks\waitzilla.json", flat = true, own = true, key = "powershell", wait = "timeoutSec", starts = new[] { "UserPromptSubmit" }, stops = new[] { "Stop", "SessionEnd" } },
        };
    }

    public string FilePath { get { return Path.Combine(folder, file); } }
    public bool Found { get { return Directory.Exists(folder) && (program == null || File.Exists(FilePath) || OnPath(program)); } }
    static bool OnPath(string name)
    {
        foreach (string d in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'))
            try { if (d.Trim() != "" && new[] { ".cmd", ".exe" }.Any(x => File.Exists(Path.Combine(d.Trim().Trim('"'), name + x)))) return true; } catch (ArgumentException) { }
        return false;
    }

    // ---- which commands are ours
    static string Here(string name) { return Path.Combine(Config.Root, name).Replace('\\', '/'); }
    static bool Ours(object hook, bool anyCopy)
    {
        var h = hook as Dictionary<string, object>; if (h == null) return false;
        foreach (var v in h.Values)
        {
            string s = v as string; if (s == null) continue; s = s.Replace('\\', '/');
            if (Has(s, Here(Script)) || Has(s, Here("dance.ps1"))) return true;       // dance.ps1: what the script was called before
            if (anyCopy && (Has(s, "/" + Script) || Has(s, "dance-overlay/dance.ps1"))) return true;
        }
        return false;
    }
    static bool Has(string s, string part) { return s.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0; }
    static ArrayList List(object o) { var l = o as ArrayList; if (l != null) return l; var a = o as object[]; return a == null ? null : new ArrayList(a); }

    public bool On
    {
        get
        {
            try
            {
                var all = Read(); object hooks; if (!all.TryGetValue("hooks", out hooks) || !(hooks is Dictionary<string, object>)) return false;
                object l; if (!((Dictionary<string, object>)hooks).TryGetValue(starts[0], out l) || List(l) == null) return false;
                return List(l).Cast<object>().Any(g => flat ? Ours(g, false) : Inner(g) != null && Inner(g).Cast<object>().Any(h => Ours(h, false)));
            }
            catch (Exception) { return false; }                                    // unreadable: Set explains when the switch is used
        }
    }
    static ArrayList Inner(object group) { var g = group as Dictionary<string, object>; object l; return g != null && g.TryGetValue("hooks", out l) ? List(l) : null; }

    Dictionary<string, object> Read()
    {
        if (!File.Exists(FilePath)) return new Dictionary<string, object>();
        string s = File.ReadAllText(FilePath); if (s.Trim() == "") return new Dictionary<string, object>();
        var d = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(s) as Dictionary<string, object>;
        if (d == null) throw new FormatException(); return d;
    }

    // Returns null when it worked, or what to tell the user. Nothing is written unless the whole file could be read.
    public string Set(bool on) { return Set(on, true); }
    public string Set(bool on, bool anyCopy)
    {
        Dictionary<string, object> all;
        try { all = Read(); }
        catch (IOException) { return Name + "'s settings are in use. Try again in a moment."; }
        catch (UnauthorizedAccessException) { return "Windows didn't allow changing " + Name + "'s settings."; }
        catch (Exception) { return Name + "'s settings file has comments or an error in it, so it was left alone: " + FilePath; }
        object o; Dictionary<string, object> hooks;
        if (!all.TryGetValue("hooks", out o) || o == null) hooks = new Dictionary<string, object>();
        else { hooks = o as Dictionary<string, object>; if (hooks == null) return Name + "'s hooks are in a form Waitzilla doesn't know, so they were left alone."; }
        bool changed = false;
        foreach (string ev in hooks.Keys.ToArray())
        {
            var groups = List(hooks[ev]); if (groups == null) continue;
            var keep = new ArrayList(); bool here = false;
            foreach (object g in groups)
            {
                if (flat) { if (Ours(g, anyCopy)) here = true; else keep.Add(g); continue; }
                var inner = Inner(g); if (inner == null || !inner.Cast<object>().Any(h => Ours(h, anyCopy))) { keep.Add(g); continue; }
                here = true; var rest = new ArrayList(inner.Cast<object>().Where(h => !Ours(h, anyCopy)).ToArray());
                if (rest.Count > 0) { ((Dictionary<string, object>)g)["hooks"] = rest; keep.Add(g); }
            }
            if (!here) continue; changed = true;
            if (keep.Count > 0) hooks[ev] = keep; else hooks.Remove(ev);
        }
        if (on)
        {
            foreach (string ev in starts) Add(hooks, ev, "start"); foreach (string ev in stops) Add(hooks, ev, "stop");
            if (flat && !all.ContainsKey("version")) all["version"] = 1;
        }
        else if (!changed) return null;
        if (hooks.Count > 0) all["hooks"] = hooks; else all.Remove("hooks");
        try
        {
            string backup = FilePath + ".before-waitzilla";
            if (!on && all.Keys.All(k => k == "version") && (own || !File.Exists(backup))) { File.Delete(FilePath); return null; }   // no backup: Waitzilla made this file
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            string text = Write(all, 0) + "\n"; new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(text);
            if (on && !changed && !own && File.Exists(FilePath) && !File.Exists(backup)) File.Copy(FilePath, backup);
            File.WriteAllText(FilePath, text, new UTF8Encoding(false)); return null;
        }
        catch (IOException) { return Name + "'s settings are in use. Try again in a moment."; }
        catch (UnauthorizedAccessException) { return "Windows didn't allow changing " + Name + "'s settings."; }
    }
    void Add(Dictionary<string, object> hooks, string ev, string action)
    {
        var h = new Dictionary<string, object>(); h["type"] = "command";
        h[key] = "powershell -NoProfile -ExecutionPolicy Bypass -File \"" + Here(Script) + "\" " + action; h[wait] = (quick.Contains(ev) ? 3 : 10) * unit;
        object now; hooks.TryGetValue(ev, out now); var l = List(now) ?? new ArrayList();
        if (flat) l.Add(h); else { var g = new Dictionary<string, object>(); g["hooks"] = new ArrayList { h }; l.Add(g); }
        hooks[ev] = l;
    }

    // Readable JSON, two spaces deep, in the order it was read.
    static string Write(object v, int deep)
    {
        string pad = "\n" + new string(' ', deep * 2 + 2), end = "\n" + new string(' ', deep * 2);
        var d = v as Dictionary<string, object>;
        if (d != null) return d.Count == 0 ? "{}" : "{" + string.Join(",", d.Select(p => pad + Quote(p.Key) + ": " + Write(p.Value, deep + 1))) + end + "}";
        var l = List(v);
        if (l != null) return l.Count == 0 ? "[]" : "[" + string.Join(",", l.Cast<object>().Select(x => pad + Write(x, deep + 1))) + end + "]";
        if (v == null) return "null"; if (v is bool) return (bool)v ? "true" : "false";
        if (v is string) return Quote((string)v);
        if (v is double) return ((double)v).ToString("R", CultureInfo.InvariantCulture);
        return Convert.ToString(v, CultureInfo.InvariantCulture);
    }
    static string Quote(string s)
    {
        var b = new StringBuilder("\"");
        foreach (char c in s)
            if (c == '"' || c == '\\') b.Append('\\').Append(c); else if (c == '\n') b.Append("\\n"); else if (c == '\r') b.Append("\\r"); else if (c == '\t') b.Append("\\t");
            else if (c < 32 || char.IsSurrogate(c)) b.Append("\\u").Append(((int)c).ToString("x4")); else b.Append(c);
        return b.Append('"').ToString();
    }
}
