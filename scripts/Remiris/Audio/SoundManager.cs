using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Shared;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Audio;

/// <summary>v9 audio runtime (12/04, weather thread): the world's sound bed.
///  * Region ambience: amb_&lt;region&gt;_day|night for the region the listener stands in (story thread's ids, audio
///    direction v2 section 2), cross-faded over <see cref="BedFade"/> seconds when the region or day part changes.
///  * Weather beds on top: wx_rain, wx_storm, wx_wind, wx_blizzard, wx_snow, wx_heat, wx_fog, and the coast's
///    wx_low_tide / wx_war_currents, the Rotting Edge's wx_edge_storm. Levels follow the weather's intensity.
///  * Thunder: every Weather.Lightning strike is heard distance / 343 s later, near (a crack) inside 300 m, far after.
///  * Weather muffles the Ambience bus (music.json "weather" low-pass, eased by intensity).
///  * Ducking: what is sounding now (tells, danger, voice lines, hits, music) pulls the lower buses down by
///    MusicRules.Mix, through one Amplify effect per bus, so the player's sliders are never touched.
/// Sounds are LoopSynth placeholders until real files land in res://audio/amb/. PROTOTYPE levels.</summary>
public partial class SoundManager : Node
{
    /// <summary>Off in the test runners; the open world and the campaign attach it.</summary>
    public static bool AutoOn = true;
    public static SoundManager Current { get; private set; }
    public const float BedFade = 4f, WeatherFade = 3f, SpeedOfSound = 343f, NearThunder = 300f, ClassHold = 1.2f;

    public Node3D Listener;
    /// <summary>The labyrinth levels set this (their own bed, no weather; music silent until a Trial or boss).</summary>
    public static Func<bool> InLabyrinth = () => false;
    public string Region { get; private set; } = "";
    public string Bed { get; private set; } = "";
    public readonly Dictionary<string, float> WeatherLevel = new();
    public float Lowpass { get; private set; } = 20000f;
    public int ThunderHeard { get; private set; }
    public string LastThunder { get; private set; } = "";
    public Dictionary<string, float> Ducks { get; private set; } = new();

    readonly AudioStreamPlayer[] _bed = new AudioStreamPlayer[2];
    readonly float[] _bedLevel = new float[2];
    int _front;
    readonly Dictionary<string, AudioStreamPlayer> _wx = new();
    readonly List<(float at, bool near, float db)> _thunder = new();
    AudioStreamPlayer _thunderPlayer;
    float _clock;
    static readonly Dictionary<string, float> _classUntil = new();
    static float _now;

    /// <summary>The world and the campaign call this: the sound bed and the layered score, when <see cref="AutoOn"/>.</summary>
    public static void AttachWorld(Node root, Remiris.Player.PlayerController p, Func<bool> fighting = null, Func<bool> held = null)
    {
        if (!AutoOn || root == null) return;
        Attach(root, p);
        MusicLayers.Attach(root, p, fighting, held);
    }

    public static SoundManager Attach(Node root, Node3D listener)
    {
        if (Current != null && IsInstanceValid(Current)) { Current.Listener = listener; return Current; }
        var m = new SoundManager { Name = "SoundManager", Listener = listener, ProcessMode = ProcessModeEnum.Always };
        root.AddChild(m);
        return m;
    }

    public override void _EnterTree()
    {
        Current = this;
        Weather.Lightning += OnLightning;
        AudioHooks.Played += OnPlayed;
    }

    public override void _ExitTree()
    {
        if (Current == this) Current = null;
        Weather.Lightning -= OnLightning;
        AudioHooks.Played -= OnPlayed;
        SetBusLowpass("Ambience", 20000f);
        foreach (var bus in MusicRules.BusDefault.Keys) SetDuck(bus, 0f);
    }

    public override void _Ready()
    {
        Remiris.Core.GameOptions.EnsureBuses();
        for (int i = 0; i < 2; i++) { _bed[i] = new AudioStreamPlayer { Name = "Bed" + i, Bus = Bus("Ambience"), VolumeDb = -80f }; AddChild(_bed[i]); }
        _thunderPlayer = new AudioStreamPlayer { Name = "Thunder", Bus = Bus("Ambience") };
        AddChild(_thunderPlayer);
    }

    static string Bus(string b) => AudioServer.GetBusIndex(b) >= 0 ? b : "Master";

    // ------------------------------------------------------------------ pure rules

    static Dictionary<string, (Vector2 at, float r)> _areas;
    /// <summary>Region circles from world_blockout.json life.regions (the same areas the region kit spawns by).</summary>
    public static Dictionary<string, (Vector2 at, float r)> Areas
    {
        get
        {
            if (_areas != null) return _areas;
            _areas = new();
            const string path = "res://data/levels/world_blockout.json";
            if (!Godot.FileAccess.FileExists(path)) return _areas;
            try
            {
                using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path));
                if (Find(doc.RootElement, "life") is JsonElement life && life.TryGetProperty("regions", out var rs))
                    foreach (var r in rs.EnumerateObject()) _areas[r.Name] = (new Vector2(r.Value[0].GetSingle(), r.Value[1].GetSingle()), r.Value[2].GetSingle());
            }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException) { GD.PushWarning("[sound] regions: " + ex.Message); }
            return _areas;
        }
    }

    static JsonElement? Find(JsonElement e, string key)
    {
        if (e.ValueKind == JsonValueKind.Object)
            foreach (var p in e.EnumerateObject())
            {
                if (p.Name == key) return p.Value;
                if (Find(p.Value, key) is JsonElement f) return f;
            }
        return null;
    }

    /// <summary>The sound region at a map point (x east, z south): the city inside 600 m, the old castle town, the
    /// nearest region circle that holds the point, the Rotting Edge past the map's rim, else the farms.</summary>
    public static string RegionOnMap(float x, float z)
    {
        var p = new Vector2(x, z);
        if (p.Length() <= Constants.SoundCityRadius) return "city";
        if (p.DistanceTo(new Vector2(-640f, -190f)) <= Constants.SoundOldCastleRadius) return "old_castle";
        if (Mathf.Abs(x) > Constants.SoundEdgeX || Mathf.Abs(z) > Constants.SoundEdgeZ) return "rotting_edge";
        var hit = Areas.Where(r => p.DistanceTo(r.Value.at) <= r.Value.r).OrderBy(r => p.DistanceTo(r.Value.at) / r.Value.r).Select(r => r.Key).FirstOrDefault();
        if (hit != null) return hit;
        return Climate.ZoneOnMap(x, z) switch
        {
            ClimateZone.IceRange => "ice_range", ClimateZone.Crowns => "verdant_crowns", ClimateZone.NorthLakes => "twin_mirrors",
            ClimateZone.Reach => "endless_reach", ClimateZone.Canopy => "verdant_veil", ClimateZone.AzureCoast => "azure_expanse",
            ClimateZone.Frostshatter => "frostshatter_peaks", _ => "east_farms",
        };
    }

    /// <summary>The region for a world position; off the map (the city scene, tests) it is the city.</summary>
    public static string RegionAt(Vector3 world) => Climate.ToMap(world) is Vector2 m ? RegionOnMap(m.X, m.Y) : "city";

    public static string BedFor(string region, bool night) =>
        SceneSound.Known(region) ? SceneSound.BedFor(region, night)
        : region is "labyrinth" ? "amb_labyrinth" : "amb_" + region + (night ? "_night" : "_day");

    /// <summary>Weather bed levels (0..1) for a weather state in a region. Indoors there is none.</summary>
    public static Dictionary<string, float> WeatherBeds(in WeatherState s, string region, bool surge = false, Dictionary<string, float> into = null)
    {
        var o = into ?? new Dictionary<string, float>();
        o.Clear();
        if (region == "rotting_edge") o["wx_edge_storm"] = 1f;
        if (s.Indoors || region == "labyrinth" || SceneSound.Known(region)) return o;   // the scenes carry their own air
        // the variants play their family's bed, softer (mist a thin fog, flurry a light snow, heavy snow a calm blizzard,
        // sleet an icy rain with some wind); a gale is all wind
        float i = Mathf.Clamp(s.Intensity * Climate.Weight(s.Kind), 0f, 1f);
        bool dryStorm = Climate.DryStorm(s.Kind, s.Zone);
        if (s.Kind == WeatherKind.Gale) o["wx_wind"] = Mathf.Clamp(s.Intensity, 0f, 1f);
        if (s.Kind == WeatherKind.Sleet) o["wx_wind"] = i * 0.4f;
        switch (Climate.Base(s.Kind))
        {
            case WeatherKind.Rain: o["wx_rain"] = i; break;
            case WeatherKind.Storm:
                if (dryStorm) o["wx_wind"] = i;
                else { o["wx_storm"] = i; o["wx_rain"] = i * 0.5f; }
                break;
            case WeatherKind.Snow: o["wx_snow"] = i; break;
            case WeatherKind.Blizzard: o["wx_blizzard"] = i; o["wx_wind"] = Mathf.Max(o.GetValueOrDefault("wx_wind"), i * (s.Kind == WeatherKind.HeavySnow ? 0.2f : 0.5f)); break;
            case WeatherKind.Heat: o["wx_heat"] = i; break;
            case WeatherKind.Fog: o["wx_fog"] = i; break;
        }
        // the high places always have some wind
        if (region is "ice_range" or "frostshatter_peaks" or "verdant_crowns") o["wx_wind"] = Mathf.Max(o.GetValueOrDefault("wx_wind"), 0.3f);
        if (region == "azure_expanse")
        {
            if (surge || s.Kind is WeatherKind.Storm or WeatherKind.Gale) o["wx_war_currents"] = Mathf.Max(0.5f, i);
            // low tide: the calm hours either side of noon, when the wrecks drip
            else if (s.Kind is WeatherKind.Clear or WeatherKind.Fog or WeatherKind.Mist && s.Hour >= 10f && s.Hour < 16f) o["wx_low_tide"] = 0.8f;
        }
        return o;
    }

    /// <summary>The Ambience bus low-pass for a weather (music.json; snow, blizzard and heat added 12/04), eased by intensity.</summary>
    public static float LowpassFor(in WeatherState s)
    {
        if (s.Indoors) return 20000f;
        float target = MusicRules.WeatherLowpass(Weather.Word(s.Kind));   // music.json has an entry per word, variants too
        return Mathf.Lerp(20000f, target, Mathf.Clamp(s.Intensity, 0f, 1f));
    }

    /// <summary>The mix class of a one-shot id (music.json mixPriority): tell, danger, line, hits, music, or "".</summary>
    public static string ClassOf(string id)
    {
        if (string.IsNullOrEmpty(id)) return "";
        if (id is "enemy_tell" or "perilous_horn" or "skill_warning" or "overload_critical") return "tell";
        if (id is "overload_warning" or "overload_exploding" or "lockdown_horn" or "break_creak" or "scream_near") return "danger";
        if (id.StartsWith("vo.") || id.StartsWith("bark.") || id.StartsWith("line.")) return "line";
        if (id.StartsWith("hit_") || id is "player_hurt" or "block" or "parry" or "guard_clash" or "posture_break" or "skill_hit") return "hits";
        if (id.StartsWith("sting_") || id.StartsWith("motif_") || id is "festival_tune") return "music";
        return "";
    }

    /// <summary>The classes sounding now (each one-shot holds its class <see cref="ClassHold"/> s; music holds while the layers play).</summary>
    public static IEnumerable<string> ActiveClasses()
    {
        foreach (var (c, until) in _classUntil) if (until > _now) yield return c;
        if (MusicLayers.Current != null && MusicLayers.Current.Step > 0) yield return "music";
    }

    readonly Dictionary<string, float> _beds = new();
    int _duckKey = -1;
    float _lpSet = -1f;
    static readonly string[] ClassOrder = { "tell", "danger", "line", "hits", "music", "ambience" };
    const int TalkBit = 1 << 8;
    readonly Dictionary<string, float> _duckNow = new();
    /// <summary>Where a bus's duck stands now, dB (it eases toward <see cref="Ducks"/>).</summary>
    public float DuckNow(string bus) => _duckNow.GetValueOrDefault(bus);
    /// <summary>A bit per mix class sounding now.</summary>
    static int ClassKey()
    {
        int k = 0;
        for (int i = 0; i < ClassOrder.Length; i++) if (_classUntil.TryGetValue(ClassOrder[i], out var u) && u > _now) k |= 1 << i;
        if (MusicLayers.Current != null && MusicLayers.Current.Step > 0) k |= 1 << 4;
        if (SoundFeel.TalkOpen?.Invoke() == true) k |= TalkBit;
        return k;
    }

    static void OnPlayed(string id)
    {
        string c = ClassOf(id);
        if (c.Length > 0) _classUntil[c] = _now + ClassHold;
    }

    // ------------------------------------------------------------------ runtime

    public override void _Process(double delta) { long fc = Remiris.Playtest.FrameCost.Begin(); Timed_Process(delta); Remiris.Playtest.FrameCost.End(Remiris.Playtest.FrameCost.Audio, fc); }   // v9 perf pass: per-system meter
    void Timed_Process(double delta) => Step((float)delta);

    public void Step(float d)
    {
        _clock += d; _now = _clock;
        var at = Listener != null && IsInstanceValid(Listener) && Listener.IsInsideTree() ? Listener.GlobalPosition : Vector3.Zero;
        var s = Weather.Active ? Weather.StateAt(at) : WeatherState.Inside(CityClock.Part, CityClock.Hour, CityClock.Day);
        string scene = SceneSound.Scene?.Invoke() ?? "";   // sound pass 12/10: the campaign's scene wins over the map
        Region = SceneSound.Known(scene) ? scene : InLabyrinth() ? "labyrinth" : RegionAt(at);
        string want = BedFor(Region, s.IsNight);

        // region bed: cross-fade A/B
        if (want != Bed)
        {
            Bed = want; _front ^= 1;
            _bed[_front].Stream = LoopSynth.Bed(want);
            _bed[_front].Play();
        }
        for (int i = 0; i < 2; i++)
        {
            float target = i == _front ? 1f : 0f;
            _bedLevel[i] = Mathf.MoveToward(_bedLevel[i], target, d / BedFade);
            Remiris.Core.EngineCalls.Volume(_bed[i], _bedLevel[i] <= 0.001f ? -80f : Mathf.LinearToDb(_bedLevel[i]));
            if (_bedLevel[i] <= 0.001f && i != _front && _bed[i].Playing) _bed[i].Stop();
        }

        // weather beds
        bool surge = WeatherEvents.InSurge(at);
        var beds = WeatherBeds(s, Region, surge, _beds);
        foreach (var id in LoopSynth.WeatherBeds)
        {
            float target = beds.GetValueOrDefault(id);
            float now = Mathf.MoveToward(WeatherLevel.GetValueOrDefault(id), target, d / WeatherFade);
            WeatherLevel[id] = now;
            if (now <= 0.001f) { if (_wx.TryGetValue(id, out var off) && off.Playing) off.Stop(); continue; }
            if (!_wx.TryGetValue(id, out var p))
            {
                p = new AudioStreamPlayer { Name = id, Bus = Bus("Ambience"), Stream = LoopSynth.Bed(id) };
                AddChild(p); _wx[id] = p;
            }
            if (!p.Playing) p.Play();
            Remiris.Core.EngineCalls.Volume(p, Mathf.LinearToDb(now) - 2f);
        }

        // thunder
        for (int i = _thunder.Count - 1; i >= 0; i--)
        {
            if (_thunder[i].at > _clock) continue;
            var t = _thunder[i]; _thunder.RemoveAt(i);
            _thunderPlayer.Stream = LoopSynth.Thunder(t.near); _thunderPlayer.VolumeDb = t.db; _thunderPlayer.Play();
            ThunderHeard++; LastThunder = t.near ? "thunder_near" : "thunder_far";
        }

        // muffling and ducking
        Lowpass = LowpassFor(s);
        // v9 perf pass: the mix only changes when the set of sounding classes does
        int key = ClassKey();
        if (key != _duckKey)
        {
            _duckKey = key; Ducks = MusicRules.Mix(ActiveClasses());
            if ((key & TalkBit) != 0)
            {   // sound feel 12/16: an open talk card (text only) pulls the score and the bed down a little
                if (Ducks.ContainsKey("Music")) Ducks["Music"] = Mathf.Max(MusicRules.DuckFloor, Ducks["Music"] + Constants.SoundTalkDuckMusicDb);
                if (Ducks.ContainsKey("Ambience")) Ducks["Ambience"] = Mathf.Max(MusicRules.DuckFloor, Ducks["Ambience"] + Constants.SoundTalkDuckAmbienceDb);
            }
        }
        // sound feel 12/16: the buses move on a slope: down in a few frames, back in under a second (no step, no pumping)
        foreach (var (bus, goal) in Ducks)
        {
            float cur = _duckNow.GetValueOrDefault(bus);
            if (Mathf.IsEqualApprox(cur, goal)) continue;
            cur = Mathf.MoveToward(cur, goal, (goal < cur ? Constants.SoundDuckAttackDb : Constants.SoundDuckReleaseDb) * d);
            _duckNow[bus] = cur; SetDuck(bus, cur);
        }
        SoundFeel.Tick(d);
        if (Mathf.Abs(Lowpass - _lpSet) > 1f) { _lpSet = Lowpass; SetBusLowpass("Ambience", Lowpass); }
    }

    /// <summary>A strike at a point: heard after the sound's travel time, near or far by distance.</summary>
    void OnLightning(Vector3 where)
    {
        var at = Listener != null && IsInstanceValid(Listener) && Listener.IsInsideTree() ? Listener.GlobalPosition : Vector3.Zero;
        var (delay, near, db) = ThunderFor(at.DistanceTo(where));
        _thunder.Add((_clock + delay, near, db));
    }

    public static (float delay, bool near, float db) ThunderFor(float dist)
    {
        bool near = dist < NearThunder;
        float db = near ? Mathf.Lerp(0f, -6f, dist / NearThunder) : Mathf.Lerp(-6f, -18f, Mathf.Clamp((dist - NearThunder) / 2000f, 0f, 1f));
        return (dist / SpeedOfSound, near, db);
    }

    public int ThunderQueued => _thunder.Count;

    // ------------------------------------------------------------------ bus effects

    static T BusEffect<T>(string bus) where T : AudioEffect, new()
    {
        int b = AudioServer.GetBusIndex(bus);
        if (b < 0) return null;
        for (int i = 0; i < AudioServer.GetBusEffectCount(b); i++) if (AudioServer.GetBusEffect(b, i) is T found) return found;
        var e = new T();
        AudioServer.AddBusEffect(b, e);
        return e;
    }

    public static void SetBusLowpass(string bus, float hz)
    {
        if (AudioServer.GetBusIndex(bus) < 0) return;
        var lp = BusEffect<AudioEffectLowPassFilter>(bus);
        if (lp != null) lp.CutoffHz = hz;
    }

    public static void SetDuck(string bus, float db)
    {
        if (AudioServer.GetBusIndex(bus) < 0) return;
        var amp = BusEffect<AudioEffectAmplify>(bus);
        if (amp != null) amp.VolumeDb = db;
    }

    public static float DuckOn(string bus)
    {
        int b = AudioServer.GetBusIndex(bus);
        if (b < 0) return 0f;
        for (int i = 0; i < AudioServer.GetBusEffectCount(b); i++) if (AudioServer.GetBusEffect(b, i) is AudioEffectAmplify a) return a.VolumeDb;
        return 0f;
    }

    public string OverlayText() =>
        $"sound: {Region} bed {Bed} | wx {string.Join(" ", WeatherLevel.Where(kv => kv.Value > 0.01f).Select(kv => $"{kv.Key[3..]} {kv.Value:0.0}"))} | lp {Lowpass:0} | thunder {ThunderHeard}";

    public static void ResetForTests() { _classUntil.Clear(); _now = 0f; }
}
