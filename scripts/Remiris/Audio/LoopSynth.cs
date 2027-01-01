using System;
using System.Collections.Generic;
using Godot;
using Remiris.Core;

namespace Remiris.Audio;

/// <summary>v9 audio runtime (12/04): procedural placeholder loops, made in code the first time an id is asked
/// for and cached. Ambience beds (amb_&lt;region&gt;_day|night, amb_labyrinth), weather beds (wx_*), thunder, and music
/// stems in a theme's key. Every loop is seamless (its tail is cross-faded into its head) and the same every run (seeded
/// by its id). A real file wins: res://audio/amb/&lt;id&gt;.wav or .ogg for beds, res://audio/music/&lt;theme&gt;_&lt;stem&gt;.wav
/// or .ogg for stems. No samples, no third-party audio: placeholders only, PROTOTYPE.</summary>
public static class LoopSynth
{
    public const int Rate = 22050;
    public const float BedSeconds = 12f;
    public const string AmbFolder = "res://audio/amb/", MusicFolder = "res://audio/music/";
    static readonly Dictionary<string, AudioStream> _cache = new();
    public static int Made { get; private set; }
    public static void ClearCache() => _cache.Clear();

    // ------------------------------------------------------------------ the bed recipes
    /// <summary>What goes into a bed, each 0..1: wind, water lapping, surf, birds, crickets, owls, frogs, insects, bells,
    /// a town murmur, creaks, drips, a low drone, rain, rumble.</summary>
    public sealed class Recipe
    {
        public float Wind, WindPitch = 1f, Lap, Surf, Birds, BirdPitch = 1f, Crickets, Owls, Frogs, Insects, Bells, Murmur, Creaks, Drips, Drone, Rain, Rumble, Hush;
        /// <summary>Sound pass 12/10: a fire's crackle and low roar; far screams; a hearth (small fire, indoors).</summary>
        public float Fire, Screams, Hearth;
    }

    public static readonly string[] Regions =
    {
        "city", "east_farms", "verdant_crowns", "ice_range", "whispering_groves", "twin_mirrors", "endless_reach",
        "verdant_veil", "azure_expanse", "frostshatter_peaks", "rotting_edge", "kings_tomb", "old_castle",
    };
    public static readonly string[] WeatherBeds =
        { "wx_rain", "wx_storm", "wx_wind", "wx_blizzard", "wx_snow", "wx_heat", "wx_fog", "wx_low_tide", "wx_war_currents", "wx_edge_storm" };

    /// <summary>The recipe for a bed id, or null when the id is not a bed. Day and night content follows the story
    /// thread's audio direction v2, section 2 (placeholder reading of it).</summary>
    public static Recipe RecipeFor(string id)
    {
        bool night = id.EndsWith("_night");
        string r = id.StartsWith("amb_") ? id[4..].Replace("_night", "").Replace("_day", "") : "";
        Recipe x = id switch
        {
            "amb_labyrinth" => new() { Drips = 0.4f, Drone = 0.35f, Wind = 0.1f, WindPitch = 0.6f },
            // sound pass 12/10: the first two hours' scenes (SceneSound)
            "amb_title" => new() { Wind = 0.25f, WindPitch = 0.8f, Bells = 0.15f, Crickets = 0.2f, Murmur = 0.08f },
            "amb_festival" => new() { Murmur = 0.9f, Bells = 0.45f, Wind = 0.1f, Birds = 0.1f },
            "amb_festival_attack" => new() { Fire = 0.8f, Screams = 0.7f, Wind = 0.35f, WindPitch = 0.7f, Murmur = 0.25f, Rumble = 0.15f },
            "amb_lockdown_day" => new() { Wind = 0.3f, WindPitch = 0.8f, Creaks = 0.25f, Birds = 0.1f, BirdPitch = 0.6f, Murmur = 0.08f },
            "amb_lockdown_night" => new() { Wind = 0.3f, WindPitch = 0.7f, Crickets = 0.25f, Creaks = 0.2f, Owls = 0.1f },
            "amb_shelter" => new() { Hearth = 0.6f, Hush = 0.25f, Creaks = 0.2f, Murmur = 0.12f, Drips = 0.1f },
            "amb_lab_pyre" => new() { Fire = 0.45f, Drone = 0.4f, Rumble = 0.25f, Drips = 0.1f },
            "amb_lab_hoarfrost" => new() { Wind = 0.6f, WindPitch = 1.5f, Creaks = 0.35f, Drips = 0.3f, Drone = 0.2f, Hush = 0.3f },
            "wx_rain" => new() { Rain = 0.8f, Drips = 0.3f },
            "wx_storm" => new() { Rain = 1f, Rumble = 0.6f, Wind = 0.5f },
            "wx_wind" => new() { Wind = 1f },
            "wx_blizzard" => new() { Wind = 1f, WindPitch = 1.6f, Hush = 0.6f },
            "wx_snow" => new() { Hush = 0.5f, Wind = 0.2f, WindPitch = 0.7f },
            "wx_heat" => new() { Insects = 1f },
            "wx_fog" => new() { Hush = 0.3f, Drips = 0.2f, Drone = 0.1f },
            "wx_low_tide" => new() { Drips = 0.6f, Creaks = 0.5f, Lap = 0.2f },
            "wx_war_currents" => new() { Rumble = 0.9f, Surf = 0.3f },
            "wx_edge_storm" => new() { Wind = 1f, WindPitch = 0.7f, Rumble = 0.9f, Hush = 0.4f },
            _ => null,
        };
        if (x != null) return x;
        if (r.Length == 0) return null;
        return (r, night) switch
        {
            ("city", false) => new() { Murmur = 0.5f, Bells = 0.3f, Birds = 0.2f, Wind = 0.1f },
            ("city", true) => new() { Crickets = 0.3f, Wind = 0.15f, Bells = 0.1f, Murmur = 0.1f },
            ("east_farms", false) => new() { Birds = 0.5f, Wind = 0.3f, Insects = 0.1f },
            ("east_farms", true) => new() { Crickets = 0.6f, Wind = 0.2f },
            ("verdant_crowns", false) => new() { Wind = 0.5f, Birds = 0.3f },
            ("verdant_crowns", true) => new() { Wind = 0.5f, Owls = 0.3f },
            ("ice_range", false) => new() { Wind = 0.9f, WindPitch = 1.4f, Creaks = 0.1f },
            ("ice_range", true) => new() { Wind = 1f, WindPitch = 1.3f, Creaks = 0.15f },
            ("whispering_groves", false) => new() { Birds = 0.4f, Hush = 0.3f, Wind = 0.2f },
            ("whispering_groves", true) => new() { Owls = 0.4f, Crickets = 0.2f, Hush = 0.2f },
            ("twin_mirrors", false) => new() { Lap = 0.5f, Birds = 0.3f },
            ("twin_mirrors", true) => new() { Lap = 0.4f, Frogs = 0.5f },
            ("endless_reach", false) => new() { Wind = 0.7f, Insects = 0.3f },
            ("endless_reach", true) => new() { Crickets = 0.5f, Wind = 0.5f },
            ("verdant_veil", false) => new() { Birds = 0.6f, Insects = 0.5f, Drips = 0.2f },
            ("verdant_veil", true) => new() { Insects = 0.6f, Frogs = 0.4f },
            ("azure_expanse", false) => new() { Surf = 0.8f, Birds = 0.4f, BirdPitch = 0.6f },
            ("azure_expanse", true) => new() { Surf = 0.7f, Wind = 0.2f },
            ("frostshatter_peaks", _) => new() { Wind = 1f, WindPitch = 0.8f },
            ("rotting_edge", _) => new() { Wind = 0.6f, WindPitch = 0.6f, Creaks = 0.3f, Drone = 0.3f },
            ("kings_tomb", _) => new() { Wind = 0.3f, Drips = 0.3f, Drone = 0.3f },
            ("old_castle", false) => new() { Wind = 0.3f, Creaks = 0.3f, Birds = 0.2f, BirdPitch = 0.5f },
            ("old_castle", true) => new() { Wind = 0.3f, Creaks = 0.2f, Owls = 0.4f },
            _ => null,
        };
    }

    // ------------------------------------------------------------------ beds
    public static AudioStream Bed(string id)
    {
        if (_cache.TryGetValue(id, out var s)) return s;
        s = LoadFile(AmbFolder + id);
        if (s is AudioStreamOggVorbis rec) rec.Loop = true;   // a recorded bed (rain): the import leaves looping off
        if (s == null)
        {
            var rc = RecipeFor(id) ?? new Recipe { Hush = 0.2f };
            s = Loop(Render(rc, BedSeconds, Seed(id)), BedSeconds);
            Made++;
        }
        _cache[id] = s;
        return s;
    }

    static AudioStream LoadFile(string stem)
    {
        foreach (var ext in new[] { ".wav", ".ogg" })
            if (ResourceLoader.Exists(stem + ext)) return EngineCalls.Load<AudioStream>(stem + ext);
        return null;
    }

    static int Seed(string id) { unchecked { int h = 17; foreach (char c in id) h = h * 31 + c; return h; } }

    /// <summary>Render a recipe to samples (length seconds plus a cross-fade tail).</summary>
    public static float[] Render(Recipe r, float seconds, int seed)
    {
        int n = (int)((seconds + 1f) * Rate);
        var o = new float[n];
        var rng = new Random(seed);
        float lpA = 0f, lpB = 0f, lpC = 0f, brown = 0f, pink0 = 0f, pink1 = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float white = (float)(rng.NextDouble() * 2 - 1);
            brown = Mathf.Clamp(brown + white * 0.02f, -1f, 1f) * 0.998f;
            pink0 = 0.99f * pink0 + white * 0.1f; pink1 = 0.96f * pink1 + white * 0.3f;
            float pink = (pink0 + pink1) * 0.5f;
            float v = 0f;
            if (r.Wind > 0f)
            {   // gusting wind: low-passed noise whose cut-off and level breathe
                float gust = 0.55f + 0.45f * Mathf.Sin(t * 0.37f * Mathf.Tau + seed % 7) * Mathf.Sin(t * 0.13f * Mathf.Tau);
                float k = Mathf.Clamp(0.02f * r.WindPitch * (0.6f + gust), 0.005f, 0.3f);
                lpA += k * (white - lpA);
                v += lpA * 2.2f * r.Wind * gust;
            }
            if (r.Hush > 0f) { lpB += 0.15f * (pink - lpB); v += lpB * 0.6f * r.Hush; }
            if (r.Lap > 0f) v += brown * 0.5f * r.Lap * (0.5f + 0.5f * Mathf.Sin(t * 0.28f * Mathf.Tau)) * (0.6f + 0.4f * Mathf.Sin(t * 1.7f * Mathf.Tau));
            if (r.Surf > 0f)
            {
                float wave = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * Mathf.Tau / 6f)), 3f);
                lpC += 0.1f * (white - lpC);
                v += (lpC * 1.6f * wave + brown * 0.4f) * r.Surf;
            }
            if (r.Rain > 0f) v += (white - lpB) * 0.18f * r.Rain;
            if (r.Rumble > 0f) v += brown * 0.9f * r.Rumble * (0.6f + 0.4f * Mathf.Sin(t * 0.21f * Mathf.Tau));
            if (r.Drone > 0f) v += (Mathf.Sin(t * 55f * Mathf.Tau) * 0.5f + Mathf.Sin(t * 82.5f * Mathf.Tau) * 0.3f) * 0.25f * r.Drone;
            if (r.Murmur > 0f) { lpB += 0.08f * (white - lpB); v += lpB * 1.2f * r.Murmur * (0.7f + 0.3f * Mathf.Sin(t * 0.9f * Mathf.Tau)); }
            if (r.Fire > 0f) v += brown * 0.8f * r.Fire * (0.75f + 0.25f * Mathf.Sin(t * 0.6f * Mathf.Tau) * Mathf.Sin(t * 1.9f * Mathf.Tau));   // the low roar
            if (r.Hearth > 0f) v += brown * 0.25f * r.Hearth;
            o[i] = v;
        }
        // sparse events
        void Events(float rate, float amount, Action<int> one) { if (amount <= 0f) return; int count = (int)(seconds * rate * amount) + 1; for (int e = 0; e < count; e++) one((int)(rng.NextDouble() * seconds * Rate)); }
        Events(1.2f, r.Birds, at => Chirp(o, at, (2200f + (float)rng.NextDouble() * 1800f) * r.BirdPitch, 0.09f, 0.25f * Mathf.Max(0.4f, r.Birds), rng.Next(2, 5)));
        Events(0.15f, r.Owls, at => { Tone(o, at, 420f, 380f, 0.35f, 0.2f * r.Owls); Tone(o, at + Rate / 2, 400f, 360f, 0.5f, 0.2f * r.Owls); });
        Events(0.6f, r.Frogs, at => { for (int k = 0; k < 4; k++) Tone(o, at + k * Rate / 9, 180f, 140f, 0.07f, 0.25f * r.Frogs, square: true); });
        Events(2.5f, r.Crickets, at => { for (int k = 0; k < 6; k++) Tone(o, at + k * Rate / 40, 4600f, 4500f, 0.015f, 0.12f * r.Crickets); });
        Events(1.2f, r.Insects, at => Tone(o, at, 3800f + (float)rng.NextDouble() * 900f, 3900f, 1.2f, 0.06f * r.Insects, buzz: true));
        Events(0.2f, r.Bells, at => Bell(o, at, 523.25f * (rng.Next(3) switch { 0 => 1f, 1 => 1.5f, _ => 1.335f }), 0.2f * r.Bells));
        Events(0.25f, r.Creaks, at => Tone(o, at, 95f + (float)rng.NextDouble() * 60f, 70f, 0.6f, 0.25f * r.Creaks, saw: true));
        Events(1.5f, r.Drips, at => Tone(o, at, 1400f + (float)rng.NextDouble() * 900f, 900f, 0.06f, 0.2f * r.Drips));
        Events(40f, r.Fire + r.Hearth * 0.4f, at => Crackle(o, at, 0.25f * Mathf.Max(r.Fire, r.Hearth), rng));
        Events(0.25f, r.Screams, at => Tone(o, at, 900f + (float)rng.NextDouble() * 400f, 600f, 0.8f, 0.07f * r.Screams, saw: true));
        Events(18f, r.Rain, at => Tone(o, at, 2500f + (float)rng.NextDouble() * 2500f, 1500f, 0.012f, 0.05f * r.Rain));
        // level: keep peaks under 0.7
        float peak = 0.0001f; foreach (var f in o) peak = Mathf.Max(peak, Mathf.Abs(f));
        float g = 0.7f / peak;
        for (int i = 0; i < o.Length; i++) o[i] *= g;
        return o;
    }

    static void Tone(float[] o, int at, float f0, float f1, float dur, float amp, bool square = false, bool saw = false, bool buzz = false)
    {
        int n = (int)(dur * Rate); double ph = 0;
        for (int i = 0; i < n && at + i < o.Length; i++)
        {
            float k = i / (float)n, f = Mathf.Lerp(f0, f1, k);
            ph += f / Rate; float p = (float)(ph - Math.Floor(ph));
            float w = square ? (p < 0.5f ? 1f : -1f) : saw ? p * 2f - 1f : Mathf.Sin(p * Mathf.Tau);
            if (buzz) w *= 0.5f + 0.5f * Mathf.Sin(i / (float)Rate * 45f * Mathf.Tau);
            float env = Mathf.Min(1f, i / (Rate * 0.004f)) * (1f - k) * (1f - k);
            o[at + i] += w * env * amp;
        }
    }

    /// <summary>One fire crackle: a burst of a few sharp ticks.</summary>
    static void Crackle(float[] o, int at, float amp, Random rng)
    {
        int ticks = rng.Next(1, 4);
        for (int k = 0; k < ticks; k++)
        {
            int start = at + k * rng.Next(Rate / 200, Rate / 60), n = rng.Next(Rate / 900, Rate / 300);
            float a = amp * (0.4f + (float)rng.NextDouble() * 0.6f);
            for (int i = 0; i < n && start + i < o.Length; i++) o[start + i] += (float)(rng.NextDouble() * 2 - 1) * a * (1f - i / (float)n);
        }
    }

    static void Chirp(float[] o, int at, float f, float dur, float amp, int count)
    {
        for (int c = 0; c < count; c++) Tone(o, at + c * (int)(dur * 1.4f * Rate), f * 1.15f, f, dur, amp);
    }

    static void Bell(float[] o, int at, float f, float amp)
    {
        int n = Rate * 3;
        for (int i = 0; i < n && at + i < o.Length; i++)
        {
            float t = i / (float)Rate, env = Mathf.Exp(-t * 1.6f);
            o[at + i] += (Mathf.Sin(t * f * Mathf.Tau) + 0.5f * Mathf.Sin(t * f * 2.76f * Mathf.Tau) + 0.25f * Mathf.Sin(t * f * 5.4f * Mathf.Tau)) * env * amp * 0.6f;
        }
    }

    /// <summary>Cross-fade the extra tail into the head and wrap as a forward-looping 16-bit WAV.</summary>
    public static AudioStreamWav Loop(float[] s, float seconds)
    {
        int len = (int)(seconds * Rate), x = Mathf.Min(Rate / 2, s.Length - len);
        var o = new float[len];
        Array.Copy(s, o, len);
        for (int i = 0; i < x; i++) { float k = i / (float)x; o[i] = s[i] * k + s[len + i] * (1f - k); }
        var wav = Wav(o);
        wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
        wav.LoopBegin = 0; wav.LoopEnd = len;
        return wav;
    }

    public static AudioStreamWav Wav(float[] o)
    {
        var data = new byte[o.Length * 2];
        for (int i = 0; i < o.Length; i++)
        {
            short v = (short)Mathf.Clamp(o[i] * short.MaxValue, short.MinValue, short.MaxValue);
            data[i * 2] = (byte)(v & 0xFF); data[i * 2 + 1] = (byte)((v >> 8) & 0xFF);
        }
        return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Stereo = false, Data = data };
    }

    /// <summary>Thunder: a crack and a long rolling rumble (near), or only the rumble, lower and softer (far).</summary>
    public static AudioStreamWav Thunder(bool near)
    {
        string key = near ? "thunder_near" : "thunder_far";
        if (_cache.TryGetValue(key, out var c) && c is AudioStreamWav w0) return w0;
        if (LoadFile(AmbFolder + key) is AudioStreamWav file) { _cache[key] = file; return file; }
        float dur = near ? 4f : 5f; int n = (int)(dur * Rate);
        var o = new float[n]; var rng = new Random(near ? 11 : 12); float lp = 0f, brown = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate, white = (float)(rng.NextDouble() * 2 - 1);
            brown = Mathf.Clamp(brown + white * 0.03f, -1f, 1f) * 0.997f;
            lp += (near ? 0.08f : 0.03f) * (white - lp);
            float roll = Mathf.Exp(-t * (near ? 0.9f : 0.7f)) * (0.6f + 0.4f * Mathf.Sin(t * 2.3f * Mathf.Tau) * Mathf.Sin(t * 0.7f * Mathf.Tau));
            float crack = near ? white * Mathf.Exp(-t * 14f) * 0.9f : 0f;
            float attack = Mathf.Min(1f, t / (near ? 0.01f : 0.4f));
            o[i] = (brown * 1.2f + lp * 0.8f) * roll * attack + crack;
        }
        float peak = 0.0001f; foreach (var f in o) peak = Mathf.Max(peak, Mathf.Abs(f));
        for (int i = 0; i < n; i++) o[i] *= (near ? 0.8f : 0.5f) / peak;
        var wav = Wav(o); _cache[key] = wav; Made++;
        return wav;
    }

    // ------------------------------------------------------------------ music stems
    public static readonly string[] Stems =
    {
        "drone", "bells", "line", "orchestra_soft", "strings_thin", "pulse", "percussion", "combat_drums", "strings_drive",
        "brass", "choir", "motif", "pressure", "open", "danger", "heartbeat", "last",
    };

    /// <summary>The theme's root note (MIDI), from its id, so each region has its own key.</summary>
    public static int Root(string theme) => 45 + (int)((uint)Seed(theme ?? "lucendra") % 12u);
    static float Hz(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);
    static readonly int[] Pent = { 0, 3, 5, 7, 10, 12, 15 };

    /// <summary>Sound pass 12/10: a theme's colour: its scale, its four-bar chord roots, its triad and its root note.
    /// Every theme not named here keeps the old minor pentatonic over i - VI - III - VII.</summary>
    public sealed record Style(int[] Scale, int[] Prog, int[] Triad, int Root);
    public static Style StyleOf(string theme) => theme switch
    {   // the Festival and the title: bright, major, dance-like; the fall of the Festival: the same key gone minor
        "festival" => new(new[] { 0, 2, 4, 7, 9, 12, 14 }, new[] { 0, 5, 7, 5 }, new[] { 0, 4, 7 }, 55),
        "title" => new(new[] { 0, 2, 4, 7, 9, 12, 14 }, new[] { 0, 9, 5, 7 }, new[] { 0, 4, 7 }, 50),
        "festival_fall" => new(new[] { 0, 1, 3, 7, 8, 12, 13 }, new[] { 0, 1, 8, 7 }, new[] { 0, 3, 7 }, 55),
        "lockdown" => new(new[] { 0, 2, 3, 7, 8, 12, 14 }, new[] { 0, 8, 5, 7 }, new[] { 0, 3, 7 }, 52),
        "shelter" => new(new[] { 0, 2, 4, 7, 9, 12, 14 }, new[] { 0, 5, 9, 7 }, new[] { 0, 4, 7 }, 48),
        // the Pyre labyrinth's own motif: phrygian, low and hot; Hoarfrost: high and cold, dorian
        "motif_pyre" => new(new[] { 0, 1, 5, 7, 8, 12, 13 }, new[] { 0, 1, 0, 10 }, new[] { 0, 3, 7 }, 45),
        "motif_hoarfrost" => new(new[] { 0, 2, 3, 7, 9, 12, 14 }, new[] { 0, 10, 8, 10 }, new[] { 0, 3, 7 }, 57),
        _ => new(Pent, new[] { 0, 8, 3, 10 }, new[] { 0, 3, 7 }, -1),
    };

    /// <summary>One stem of a theme, four bars long, looping on the bar grid.</summary>
    public static AudioStream Stem(string theme, string stem, float beat, int beatsPerBar)
    {
        string key = theme + "_" + stem;
        if (_cache.TryGetValue(key, out var s)) return s;
        s = LoadFile(MusicFolder + key);
        if (s == null)
        {
            float bar = beat * beatsPerBar, seconds = bar * 4f;
            var o = new float[(int)((seconds + 1f) * Rate)];
            var style = StyleOf(theme);
            RenderStem(o, stem, style.Root >= 0 ? style.Root : Root(theme), beat, beatsPerBar, seconds, Seed(key), style);
            // stems are written to loop exactly: no cross-fade (the tail past the loop point is dropped)
            var trimmed = new float[(int)(seconds * Rate)];
            Array.Copy(o, trimmed, trimmed.Length);
            for (int i = 0; i < Mathf.Min(Rate / 20, o.Length - trimmed.Length); i++) trimmed[i] += o[trimmed.Length + i];   // ring-over wraps to the head
            var wav = Wav(trimmed);
            wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward; wav.LoopEnd = trimmed.Length;
            s = wav; Made++;
        }
        _cache[key] = s;
        return s;
    }

    static void RenderStem(float[] o, string stem, int root, float beat, int bpb, float seconds, int seed, Style style)
    {
        var Pent = style.Scale;
        var rng = new Random(seed);
        int beats = (int)Math.Round(seconds / beat);
        int B(float b) => (int)(b * beat * Rate);
        int[] prog = style.Prog;   // i - VI - III - VII over four bars (natural minor) unless the theme's style says otherwise
        float barS = beat * bpb;
        switch (stem)
        {
            case "drone":
                for (int i = 0; i < o.Length; i++) { float t = i / (float)Rate; o[i] += (Mathf.Sin(t * Hz(root - 12) * Mathf.Tau) * 0.5f + Mathf.Sin(t * Hz(root - 5) * Mathf.Tau) * 0.25f) * (0.8f + 0.2f * Mathf.Sin(t * Mathf.Tau / seconds)) * 0.35f; }
                break;
            case "bells":
                for (int b = 0; b < beats; b += 2) if (rng.NextDouble() < 0.55) Bell(o, B(b), Hz(root + 24 + Pent[rng.Next(Pent.Length)]), 0.18f);
                break;
            case "line":
            case "motif":
            case "last":
            {
                float step = stem == "line" ? 0.5f : stem == "motif" ? 1f : 2f;
                int[] pattern = { 0, 2, 3, 1, 4, 3, 2, 0 };
                int k = 0;
                for (float b = 0; b < beats; b += step, k++)
                {
                    if (stem == "line" && rng.NextDouble() < 0.3) continue;
                    int note = root + 12 + Pent[(pattern[k % pattern.Length] + (seed & 3)) % Pent.Length];
                    Pluck(o, B(b), Hz(note), step * beat * 0.95f, stem == "line" ? 0.14f : 0.18f, tri: true);
                }
                break;
            }
            case "orchestra_soft":
            case "choir":
                for (int bar = 0; bar < 4; bar++)
                {
                    int r = root + prog[bar];
                    foreach (int iv in style.Triad) Pad(o, (int)(bar * barS * Rate), Hz(r + iv + (stem == "choir" ? 12 : 0)), barS, stem == "choir" ? 0.09f : 0.08f, vibrato: stem == "choir");
                }
                break;
            case "strings_thin":
            case "danger":
                for (int bar = 0; bar < 4; bar++)
                {
                    int r = root + 24 + (stem == "danger" ? 1 : prog[bar]);
                    Pad(o, (int)(bar * barS * Rate), Hz(r), barS, 0.07f, tremolo: true, saw: true);
                    if (stem == "danger") Pad(o, (int)(bar * barS * Rate), Hz(r - 1), barS, 0.07f, tremolo: true, saw: true);
                }
                break;
            case "pulse":
                for (float b = 0; b < beats; b += 0.5f) Pluck(o, B(b), Hz(root - 12), beat * 0.4f, 0.22f);
                break;
            case "percussion":
                for (float b = 0.5f; b < beats; b += 1f) Hit(o, B(b), 0.05f, 0.15f, 0.6f, rng);
                for (float b = 0; b < beats; b += 0.25f) Hit(o, B(b), 0.02f, 0.05f, 0.9f, rng);
                break;
            case "combat_drums":
                for (int b = 0; b < beats; b++)
                {
                    if (b % 2 == 0 || b % 4 == 1 && rng.NextDouble() < 0.5) Kick(o, B(b));
                    if (b % 2 == 1) Hit(o, B(b), 0.12f, 0.35f, 0.25f, rng);
                }
                break;
            case "strings_drive":
            case "pressure":
                for (float b = 0; b < beats; b += 0.25f)
                {
                    int bar = (int)(b / bpb) % 4, r = root + prog[bar] + (stem == "pressure" ? 12 : 0);
                    Pluck(o, B(b), Hz(r + ((int)(b * 4) % 4 == 3 ? 7 : 0)), beat * 0.22f, 0.1f, saw: true);
                }
                break;
            case "brass":
            case "open":
                for (int bar = 0; bar < 4; bar++)
                    foreach (int iv in new[] { 0, 7, 12 }) Pluck(o, (int)(bar * barS * Rate), Hz(root - 12 + prog[bar] + iv), stem == "open" ? barS : beat * 1.5f, 0.09f, square: true, swell: stem == "open");
                break;
            case "heartbeat":
                for (int b = 0; b < beats; b++) { Kick(o, B(b), 0.5f, 70f); Kick(o, B(b + 0.3f), 0.35f, 60f); }
                break;
        }
    }

    /// <summary>Sound pass 12/10: a music.json stinger (motif_&lt;power&gt;, sting_parry, sting_calcify, sting_labyrinth_door,
    /// ...) as a short phrase, about two seconds. A file wins: res://audio/music/&lt;cue&gt;.wav|ogg.</summary>
    public static AudioStream Sting(string cue)
    {
        string key = "sting:" + cue;
        if (_cache.TryGetValue(key, out var s)) return s;
        s = LoadFile(MusicFolder + cue);
        if (s == null)
        {
            var o = new float[(int)(2.6f * Rate)];
            int seed = Seed(cue);
            var st = StyleOf(cue.StartsWith("motif_") ? cue : "");
            int root = st.Root >= 0 ? st.Root : Root(cue);
            float b = 0.25f;   // a quick phrase
            int B(float x) => (int)(x * b * Rate);
            switch (cue)
            {
                case "sting_parry":   // a bright ring up a fifth
                    Pluck(o, 0, Hz(root + 24), 0.5f, 0.25f, tri: true); Pluck(o, B(1), Hz(root + 31), 1.2f, 0.25f, tri: true);
                    break;
                case "sting_calcify":   // falling to stone: low steps down and a cold bell
                    for (int k = 0; k < 3; k++) Pluck(o, B(k * 1.5f), Hz(root - k * 3), 0.9f, 0.3f, saw: true);
                    Bell(o, B(4.5f), Hz(root + 24), 0.2f);
                    break;
                case "sting_labyrinth_door":   // a swelling chord over the drone
                    foreach (int iv in new[] { 0, 7, 15 }) Pad(o, 0, Hz(root - 12 + iv), 2.4f, 0.12f, vibrato: true);
                    break;
                default:   // a power's motif (and any other cue): four rising notes of its scale, then the root an octave up
                {
                    int[] walk = { 0, 2, 3, 5 };
                    for (int k = 0; k < 4; k++) Pluck(o, B(k), Hz(root + 12 + st.Scale[(walk[k] + (seed & 1)) % st.Scale.Length]), 0.4f, 0.2f, tri: true);
                    Pad(o, B(4), Hz(root + 24), 1.4f, 0.14f, vibrato: true);
                    Bell(o, B(4), Hz(root + 36), 0.08f);
                    break;
                }
            }
            float peak = 0.0001f; foreach (var f in o) peak = Mathf.Max(peak, Mathf.Abs(f));
            for (int i = 0; i < o.Length; i++) o[i] *= 0.7f / peak;
            s = Wav(o); Made++;
        }
        _cache[key] = s;
        return s;
    }

    static void Pluck(float[] o, int at, float f, float dur, float amp, bool tri = false, bool saw = false, bool square = false, bool swell = false)
    {
        int n = (int)(dur * Rate); double ph = 0;
        for (int i = 0; i < n && at + i < o.Length; i++)
        {
            ph += f / Rate; float p = (float)(ph - Math.Floor(ph)), k = i / (float)n;
            float w = tri ? 1f - 4f * Mathf.Abs(p - 0.5f) : saw ? p * 2f - 1f : square ? (p < 0.5f ? 0.7f : -0.7f) : Mathf.Sin(p * Mathf.Tau);
            float env = swell ? Mathf.Sin(k * Mathf.Pi) : Mathf.Min(1f, i / (Rate * 0.005f)) * Mathf.Exp(-k * 3f);
            o[at + i] += w * env * amp;
        }
    }

    static void Pad(float[] o, int at, float f, float dur, float amp, bool vibrato = false, bool tremolo = false, bool saw = false)
    {
        int n = (int)(dur * Rate); double ph = 0;
        for (int i = 0; i < n && at + i < o.Length; i++)
        {
            float t = i / (float)Rate, k = i / (float)n;
            float ff = vibrato ? f * (1f + 0.006f * Mathf.Sin(t * 5.5f * Mathf.Tau)) : f;
            ph += ff / Rate; float p = (float)(ph - Math.Floor(ph));
            float w = saw ? (p * 2f - 1f) * 0.6f : Mathf.Sin(p * Mathf.Tau);
            float env = Mathf.Min(1f, k * 8f) * Mathf.Min(1f, (1f - k) * 8f) * (tremolo ? 0.6f + 0.4f * Mathf.Sin(t * 7f * Mathf.Tau) : 1f);
            o[at + i] += w * env * amp;
        }
    }

    static void Kick(float[] o, int at, float amp = 0.6f, float f0 = 120f)
    {
        int n = (int)(0.25f * Rate); double ph = 0;
        for (int i = 0; i < n && at + i < o.Length; i++)
        {
            float k = i / (float)n, f = Mathf.Lerp(f0, 40f, Mathf.Sqrt(k));
            ph += f / Rate;
            o[at + i] += Mathf.Sin((float)(ph - Math.Floor(ph)) * Mathf.Tau) * Mathf.Exp(-k * 6f) * amp;
        }
    }

    static void Hit(float[] o, int at, float dur, float amp, float bright, Random rng)
    {
        int n = (int)(dur * Rate); float lp = 0f;
        for (int i = 0; i < n && at + i < o.Length; i++)
        {
            float w = (float)(rng.NextDouble() * 2 - 1);
            lp += (0.1f + 0.8f * bright) * (w - lp);
            o[at + i] += lp * Mathf.Exp(-i / (float)n * 5f) * amp;
        }
    }
}
