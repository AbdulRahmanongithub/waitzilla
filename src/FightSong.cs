using System;
using System.IO;
using System.Linq;

// Mixes the fight music with a sound for every blow, so sounds land exactly on the moves whatever the scene order.
// Parts are 44.1 kHz, 16-bit stereo WAV files in builtin\fight, made by make-fight-sounds.js.
public static class FightSong
{
    public const string Prefix = "zz-stick-fight-"; const int Rate = 44100, Beat = Rate / 2, Head = 44;

    static short[] Read(string name)
    {
        byte[] b = File.ReadAllBytes(Path.Combine(Config.Root, "builtin", "fight", name + ".wav")); var s = new short[(b.Length - Head) / 2]; Buffer.BlockCopy(b, Head, s, 0, s.Length * 2); return s;
    }

    // Remakes the song if the scenes have changed since it was made, for example after an update.
    public static Config Refresh(Config c)
    {
        if (!Dance.IsFight(c) || c.song != "" && (c.song == null || !c.song.StartsWith(Prefix))) return c;
        try { string now = Make(Fight.Order(c)); if (now != c.song) { c.song = now; c.Save(); } } catch (IOException) { }      // the other window is making it
        return c;
    }

    // A rush is heard as eight quick hits a beat, every other one louder.
    static System.Collections.Generic.IEnumerable<Fight.Fx> Heard(Fight.Fx f)
    {
        if (f.Kind == "fire" || f.Kind == "cut" || f.Kind == "slam" || f.Kind == "puff") { yield return new Fight.Fx { Kind = f.Kind == "fire" ? "shot" : f.Kind == "cut" ? "slash" : f.Kind == "slam" ? "boom" : "hit", At = f.At, Size = f.Kind == "cut" || f.Kind == "puff" ? -0.6 : f.Size * 0.6 }; yield break; }
        if (f.Kind != "rush") { yield return f; yield break; }
        for (int i = 0; i < f.To * 8; i++) yield return new Fight.Fx { Kind = "hit", At = f.At + i / 8.0, Size = i % 2 == 0 ? 0.9 : 0.1 };
    }

    // Makes the song for this order if it isn't there yet, and returns its file name.
    public static string Make(string[] order)
    {
        uint id = 17; foreach (string scene in order) foreach (var f in Fight.Find(scene).Effects) foreach (char ch in f.Kind + (int)(f.At * 100) + "," + (int)(f.Size * 100)) id = id * 31 + ch;
        string name = Prefix + id.ToString("x8") + ".wav", path = Path.Combine(Config.Music, name); if (File.Exists(path)) return name;
        int round = order.Length * Fight.Length, beats = round; while (beats < 32) beats += round;
        short[] music = Read("music"); var mix = new float[beats * Beat * 2];
        for (int i = 0; i < mix.Length; i++) mix[i] = music[i % music.Length] * 0.62f;
        foreach (var kind in new[] { "hit", "big", "clash", "slash", "shot", "fall", "swing", "draw", "charge", "beam", "boom" })
        {
            short[] sound = Read(kind);
            for (int r = 0; r < beats; r += round) for (int n = 0; n < order.Length; n++) foreach (var f in Fight.Find(order[n]).Effects.SelectMany(Heard).Where(f => f.Kind == kind))
            {
                double at = r + n * Fight.Length + f.At - (kind == "swing" ? 0.22 : 0); int from = (int)Math.Round(at * Beat) * 2; float loud = (float)Math.Min(1.15, 0.6 + 0.4 * f.Size);
                for (int i = 0; i < sound.Length; i++) mix[((from + i) % mix.Length + mix.Length) % mix.Length] += sound[i] * loud;
            }
        }
        foreach (string old in Directory.GetFiles(Config.Music, Prefix + "*.wav")) try { File.Delete(old); } catch (IOException) { } catch (UnauthorizedAccessException) { }   // one may still be playing
        using (var w = new BinaryWriter(File.Create(path)))
        {
            int size = mix.Length * 2; Action<string> tag = t => w.Write(System.Text.Encoding.ASCII.GetBytes(t));
            tag("RIFF"); w.Write(36 + size); tag("WAVEfmt "); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(Rate); w.Write(Rate * 4); w.Write((short)4); w.Write((short)16); tag("data"); w.Write(size);
            var data = new byte[size]; for (int i = 0; i < mix.Length; i++) { short v = (short)(Math.Tanh(mix[i] / 30000.0) * 30000); data[i * 2] = (byte)v; data[i * 2 + 1] = (byte)(v >> 8); }
            w.Write(data);
        }
        return name;
    }
}
