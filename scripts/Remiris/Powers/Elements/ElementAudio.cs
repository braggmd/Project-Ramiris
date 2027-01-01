using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Audio;

namespace Remiris.World;

/// <summary>v9 world chemistry (12/03): the world's element events make sound (audio thread's SFX list v2,
/// /mnt/project-files/audio/manifest.json, files in res://audio/sfx/). Every ElementWorld event plays its el_* id at the
/// spot, at most one per 0.15 s per 4 m area; a structure that breaks plays break_&lt;material&gt;; sludge that catches
/// hisses (sludge_burn); a spark carried across rain-wet open ground skitters (el_rain_spark). Burning ground and live
/// water are two loops that sit on the nearest fire or live pool to the listener, louder the more cells are active.</summary>
public partial class ElementAudio : Node
{
    public static ElementAudio Instance { get; private set; }
    public const float AreaSeconds = 0.15f, AreaSize = 4f;
    readonly Dictionary<(string, int, int, int), double> _last = new();
    AudioStreamPlayer3D _fire, _live;
    float _t;
    public bool FireLoopOn => _fire != null && _fire.Playing;
    public bool LiveLoopOn => _live != null && _live.Playing;
    public float FireLoopDb => _fire?.VolumeDb ?? -80f;
    public int Suppressed { get; private set; }
    public int Played { get; private set; }

    public static readonly Dictionary<ElementEventKind, string> Ids = new()
    {
        [ElementEventKind.Ignite] = "el_ignite", [ElementEventKind.BurnOut] = "el_burnout", [ElementEventKind.Douse] = "el_douse",
        [ElementEventKind.Steam] = "el_steam", [ElementEventKind.Freeze] = "el_freeze", [ElementEventKind.Thaw] = "el_thaw",
        [ElementEventKind.Shatter] = "el_shatter", [ElementEventKind.Electrify] = "el_electrify", [ElementEventKind.Condense] = "el_condense",
        [ElementEventKind.Regrow] = "el_regrow", [ElementEventKind.Fan] = "el_fan", [ElementEventKind.StructureIgnite] = "el_struct_ignite",
        [ElementEventKind.StructureBreak] = "el_struct_break", [ElementEventKind.Detonate] = "el_detonate", [ElementEventKind.GlyphGlow] = "el_glyph_glow",
        [ElementEventKind.Brittle] = "el_brittle", [ElementEventKind.Overcharge] = "el_overcharge", [ElementEventKind.Cleanse] = "el_cleanse",
        // readability pass (12/04): no reaction is silent
        [ElementEventKind.Fizzle] = "el_fizzle", [ElementEventKind.Ember] = "el_ember", [ElementEventKind.Crush] = "el_crush", [ElementEventKind.Hum] = "el_hum",
    };

    /// <summary>Ids with only the generated tone so far (readability pass 12/04): the audio pack has no file for them yet.</summary>
    public static readonly HashSet<string> ToneOnly = new() { "el_fizzle", "el_ember", "el_crush", "el_hum" };

    /// <summary>Catalog entries for the element ids (the files in res://audio/sfx win; these tones are the fallback).</summary>
    public static void Register()
    {
        var t = AudioCatalog.Tones;
        void Add(string id, ToneSpec s) { if (!t.ContainsKey(id)) t[id] = s; }
        Add("el_ignite", new(Wave.Noise, 0, 0, 0.6f, -12f, 0.01f, 5f, Positional: true, Note: "dry fuel catches: whump"));
        Add("el_burnout", new(Wave.Noise, 0, 0, 0.6f, -20f, 0.05f, 4f, Positional: true));
        Add("el_douse", new(Wave.Noise, 0, 0, 0.7f, -14f, 0.01f, 4f, Positional: true, Note: "hiss"));
        Add("el_steam", new(Wave.Noise, 0, 0, 1.0f, -16f, 0.05f, 3f, Positional: true));
        Add("el_freeze", new(Wave.Square, 2400, 1600, 0.6f, -20f, 0.01f, 5f, NoiseMix: 0.6f, Positional: true));
        Add("el_thaw", new(Wave.Sine, 900, 700, 0.8f, -22f, 0.01f, 5f, NoiseMix: 0.3f, Positional: true));
        Add("el_shatter", new(Wave.Noise, 0, 0, 0.7f, -10f, 0f, 7f, Positional: true));
        Add("el_electrify", new(Wave.Square, 1800, 600, 0.5f, -14f, 0f, 6f, NoiseMix: 0.5f, Positional: true));
        Add("el_condense", new(Wave.Sine, 600, 400, 0.5f, -22f, 0.02f, 6f, NoiseMix: 0.4f, Positional: true));
        Add("el_regrow", new(Wave.Sine, 400, 800, 0.9f, -22f, 0.1f, 3f, Positional: true));
        Add("el_fan", new(Wave.Noise, 0, 0, 0.4f, -18f, 0.05f, 6f, Positional: true));
        Add("el_struct_ignite", new(Wave.Noise, 0, 0, 0.9f, -10f, 0.01f, 3f, Positional: true));
        Add("el_struct_break", new(Wave.Noise, 0, 0, 0.6f, -10f, 0f, 6f, Positional: true));
        Add("el_detonate", new(Wave.Sine, 90, 40, 1.0f, -6f, 0f, 3f, NoiseMix: 0.6f, Positional: true));
        Add("el_glyph_glow", new(Wave.Sine, 880, 1320, 1.0f, -20f, 0.1f, 3f, Positional: true));
        Add("el_brittle", new(Wave.Square, 3000, 2600, 0.25f, -22f, 0f, 14f, Positional: true));
        Add("el_overcharge", new(Wave.Saw, 400, 1600, 0.8f, -16f, 0.05f, 2f, Positional: true));
        Add("el_cleanse", new(Wave.Noise, 0, 0, 0.6f, -16f, 0.05f, 4f, Positional: true, Note: "a clean pour"));
        Add("el_fizzle", new(Wave.Noise, 0, 0, 0.25f, -24f, 0f, 12f, Positional: true, Note: "a dull pfft: the power did nothing here"));
        Add("el_ember", new(Wave.Noise, 0, 0, 0.3f, -18f, 0f, 9f, Positional: true, Note: "a crackle where a blown ember lands"));
        Add("el_crush", new(Wave.Sine, 70, 40, 0.5f, -8f, 0f, 6f, NoiseMix: 0.7f, Positional: true, Note: "a heavy thud"));
        Add("el_hum", new(Wave.Saw, 110, 140, 1.2f, -16f, 0.2f, 1.5f, NoiseMix: 0.2f, Positional: true, Note: "a rising electric hum before a strike"));
        Add("el_rain_spark", new(Wave.Square, 2200, 900, 0.6f, -18f, 0f, 6f, NoiseMix: 0.6f, Positional: true));
        Add("el_fire_loop", new(Wave.Noise, 0, 0, 2.0f, -18f, 0.1f, 0.2f, Positional: true, Bus: "Ambience"));
        Add("el_live_water_loop", new(Wave.Square, 120, 120, 2.0f, -20f, 0.1f, 0.2f, NoiseMix: 0.6f, Positional: true, Bus: "Ambience"));
        foreach (var m in new[] { "timber", "stone", "metal", "ice", "glass", "crystal", "rope", "cloth" })
            Add("break_" + m, new(Wave.Noise, 0, 0, 0.7f, -10f, 0f, 6f, Positional: true));
    }

    public override void _EnterTree() => Instance = this;
    public override void _ExitTree() { if (Instance == this) Instance = null; ElementWorld.Reacted -= OnReacted; }

    public override void _Ready()
    {
        Register();
        ElementWorld.Reacted += OnReacted;
        _fire = Loop("el_fire_loop");
        _live = Loop("el_live_water_loop");
    }

    AudioStreamPlayer3D Loop(string id)
    {
        var src = AudioHooks.Stream(id);
        var wav = (AudioStreamWav)src.Duplicate();
        wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
        wav.LoopBegin = 0;
        wav.LoopEnd = (int)(wav.GetLength() * wav.MixRate);   // in frames (the pack imports as QOA, so not bytes / 2)
        var p = new AudioStreamPlayer3D { Name = id, Stream = wav, UnitSize = 8f, MaxDistance = 50f, Bus = AudioHooks.BusFor(AudioCatalog.Tones[id]) };
        AddChild(p);
        return p;
    }

    void OnReacted(ElementEvent e)
    {
        if (!Ids.TryGetValue(e.Kind, out var id) || !ElementReadability.Shows(e)) return;
        if (e.Kind == ElementEventKind.StructureBreak && e.Subject is Breakable b) id = "break_" + b.Mat.ToString().ToLowerInvariant();
        else if (e.Kind == ElementEventKind.Ignite && e.Subject is ElementCell { Base: Surface.Sludge }) id = "sludge_burn";
        Sound(id, e.At);
        // a spark carried over rain-wet open ground skitters as well as buzzing
        if (e.Kind == ElementEventKind.Electrify && ElementWorld.Raining && e.Subject is ElementCell { Outdoors: true } c && c.Now is not (Surface.Water or Surface.Metal))
            Sound("el_rain_spark", e.At);
    }

    /// <summary>Play an element sound here unless the same sound played in this 4 m area within 0.15 s.</summary>
    public bool Sound(string id, Vector3 at)
    {
        var key = (id, Mathf.FloorToInt(at.X / AreaSize), Mathf.FloorToInt(at.Y / AreaSize), Mathf.FloorToInt(at.Z / AreaSize));
        double now = Time.GetTicksMsec() / 1000.0 + _t;
        if (_last.TryGetValue(key, out var was) && now - was < AreaSeconds) { Suppressed++; return false; }
        // at most MaxPerWindow element sounds start in any 0.1 s (a spreading grass fire lights dozens of cells at once)
        if (now - _windowAt >= 0.1) { _windowAt = now; _inWindow = 0; }
        if (_inWindow >= MaxPerWindow) { Suppressed++; return false; }
        _inWindow++;
        _last[key] = now;
        if (_last.Count > 512 && now - _pruneAt > 1.0)
        {
            _pruneAt = now;
            _prune.Clear();
            foreach (var kv in _last) if (now - kv.Value > 1.0) _prune.Add(kv.Key);
            foreach (var k in _prune) _last.Remove(k);
        }
        AudioHooks.Play(id, at);
        Played++;
        return true;
    }
    /// <summary>Element sounds that may start in one 0.1 s window (CPU pass 12/03). PROTOTYPE</summary>
    public const int MaxPerWindow = 6;
    double _windowAt = -1, _pruneAt;
    int _inWindow;
    readonly List<(string, int, int, int)> _prune = new();

    /// <summary>Tests: move the rate limit's clock on without waiting.</summary>
    public void Advance(float seconds) => _t += seconds;

    float _loopT;
    public override void _Process(double delta) { long fc = Remiris.Playtest.FrameCost.Begin(); Timed_Process(delta); Remiris.Playtest.FrameCost.End(Remiris.Playtest.FrameCost.Audio, fc); }   // v9 perf pass: per-system meter
    void Timed_Process(double delta) => Loops((float)delta);

    /// <summary>The two loops follow the nearest burning ground and live water to the listener (tests call it).</summary>
    public void Loops(float d, Vector3? listener = null)
    {
        if ((_loopT += d) < 0.25f) return;
        _loopT = 0f;
        var ear = listener ?? GetViewport()?.GetCamera3D()?.GlobalPosition ?? Vector3.Zero;
        ElementCell nearFire = null, nearLive = null;
        float df = float.MaxValue, dl = float.MaxValue;
        int burning = 0, live = 0;
        foreach (var c in ElementWorld.Grid.Active)
        {
            float dd = c.Center.DistanceSquaredTo(ear);
            if (c.Burning) { burning++; if (dd < df) { df = dd; nearFire = c; } }
            if (c.Charge > 0f && c.Now == Surface.Water) { live++; if (dd < dl) { dl = dd; nearLive = c; } }
        }
        Place(_fire, nearFire, burning, "el_fire_loop");
        Place(_live, nearLive, live, "el_live_water_loop");
    }

    /// <summary>The fire loop's pitch: 1.15 for a few cells (crackle), falling to 0.75 at 150+ (a roar).</summary>
    public static float FirePitch(int cells) => Mathf.Lerp(1.15f, 0.75f, Mathf.Clamp(Mathf.Log(Mathf.Max(1, cells)) / Mathf.Log(150f), 0f, 1f));

    void Place(AudioStreamPlayer3D p, ElementCell near, int cells, string id)
    {
        if (p == null) return;
        if (near == null) { if (p.Playing) p.Stop(); return; }
        if (!p.IsInsideTree()) return;
        p.GlobalPosition = near.Center + Vector3.Up * 0.5f;
        // one cell sits 12 dB under the catalog level; a big blaze (100+ cells) reaches it
        Remiris.Core.EngineCalls.Volume(p, AudioCatalog.Tones[id].VolumeDb - 12f + 6f * Mathf.Log(Mathf.Min(cells, 100)) / Mathf.Log(10f));
        // fire refinement: a big blaze roars lower than a crackling patch
        if (id == "el_fire_loop") p.PitchScale = FirePitch(cells);
        if (!p.Playing) p.Play();
    }
}
