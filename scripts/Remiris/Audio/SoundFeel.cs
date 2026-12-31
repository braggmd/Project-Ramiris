using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Godot;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Audio;

/// <summary>Sound feel pass (12/16, Claude DRAFT): the rules that make the placeholder set sound like one game.
///  * Variety: a repeated sound (hit, swing, block, bark, menu tick) never plays the same way twice in a row; its pitch
///    and level walk a short fixed pattern, so a string of hits is a string and not one sample stamped five times.
///  * Voices: the same sound again inside two frames is one sound; at most three copies of one sound ring at once (the
///    next takes the oldest copy's player), and a new sound takes a free player before it cuts a ringing one off.
///  * The score dips under a stinger and under an open talk card, and comes back on a slope (no step).
///  * The pack's unhooked files get their ids and hooks: struck material over a hit (plate, wood, stone, ice, crystal,
///    thrall hide, a ward), the cross-reaction accents, buy, sell, the smith's hammer, a new Field Note, a forage bite.
/// Levels PROTOTYPE; numbers in Constants (Sound* block).</summary>
public static class SoundFeel
{
    [ModuleInitializer]
    internal static void Register()
    {
        var t = AudioCatalog.Tones;
        void Add(string id, ToneSpec s) => t.TryAdd(id, s);
        // struck material: a short layer over hit_<family>, a little under it
        foreach (var m in Materials)
            Add("mat_" + m, new(Wave.Square, 900, 500, 0.2f, -17f, 0.001f, 16f, NoiseMix: 0.5f, Positional: true, Note: "struck material: " + m));
        // cross-reaction accents: over both casts when the pair resolves
        foreach (var r in Reactions)
            Add("rx_" + r, new(Wave.Sine, 330, 660, 0.8f, -13f, 0.01f, 4f, NoiseMix: 0.35f, Positional: true, Note: "reaction: " + r.Replace('_', ' ')));
        // 12/31: these five were played by the story fights but had no entry, so they were silent
        Add("bell_toll", new(Wave.Sine, 196, 194, 3f, -9f, 0.001f, 1.2f, Positional: true, Note: "a big bell struck once"));
        Add("door_knock", new(Wave.Noise, 0, 0, 0.6f, -13f, 0.001f, 14f, Positional: true, Note: "knocking on a house door"));
        Add("knock_wood", new(Wave.Noise, 0, 0, 0.2f, -15f, 0.001f, 20f, Positional: true, Note: "a load bumps a wooden wall"));
        Add("hit_light", new(Wave.Sine, 200, 90, 0.18f, -14f, 0.001f, 14f, NoiseMix: 0.4f, Positional: true, Note: "townsfolk trade blows"));
        Add("fire_burst", new(Wave.Noise, 0, 0, 0.9f, -11f, 0.02f, 4f, Positional: true, Note: "a basket of pitch catches at once"));
        // 12/31: the beasts' warnings (BeastTribes.TellSound) had no entry either: a tell nobody could hear
        Add("hollowhorn_hoof_drag", new(Wave.Noise, 0, 0, 0.5f, -10f, 0.05f, 4f, Positional: true, Note: "a hoof drags over stone before the charge"));
        Add("stiltwing_beak_clack", new(Wave.Noise, 0, 0, 0.35f, -10f, 0.001f, 14f, Positional: true, Note: "a beak clacks twice before the strike down"));
        Add("rimeback_antler_rattle", new(Wave.Noise, 0, 0, 0.7f, -10f, 0.001f, 8f, Positional: true, Note: "antlers rattle before the spines"));
        Add("brinejaw_jaw_hiss", new(Wave.Noise, 0, 0, 0.6f, -12f, 0.12f, 3f, Positional: true, Note: "a hiss as the jaw comes loose"));
        Add("reef_warden_rear", new(Wave.Noise, 0, 0, 0.7f, -10f, 0.1f, 4f, Positional: true, Note: "a reef warden rears before the slam"));
        Add("azure_drake_shriek", new(Wave.Saw, 1500, 900, 0.7f, -12f, 0.03f, 3f, NoiseMix: 0.3f, Positional: true, Note: "a drake shrieks before it dives"));
        Add("siren_song_start", new(Wave.Sine, 520, 780, 1.1f, -12f, 0.2f, 1.5f, Positional: true, Note: "a siren draws breath and starts to sing"));
        Add("behemoth_gape", new(Wave.Sine, 90, 55, 0.8f, -9f, 0.1f, 3f, NoiseMix: 0.35f, Positional: true, Note: "a behemoth opens its mouth"));
        Add("veil_phantom_spread", new(Wave.Noise, 0, 0, 0.6f, -12f, 0.2f, 3f, Positional: true, Note: "a phantom spreads its veil"));
        Add("barnacle_claw_open", new(Wave.Square, 240, 180, 0.3f, -13f, 0.001f, 10f, NoiseMix: 0.5f, Positional: true, Note: "a claw opens"));
        Add("ui_buy", new(Wave.Sine, 1200, 1500, 0.2f, -19f, 0.0f, 12f, NoiseMix: 0.1f, Note: "shop: bought (coins)", Bus: "Interface"));
        Add("ui_sell", new(Wave.Sine, 1400, 1100, 0.2f, -19f, 0.0f, 12f, NoiseMix: 0.1f, Note: "shop: sold", Bus: "Interface"));
        Add("ui_codex_new", new(Wave.Sine, 700, 1050, 0.3f, -20f, 0.01f, 8f, Note: "a new Field Note", Bus: "Interface"));
        Add("smith_hammer", new(Wave.Square, 500, 300, 0.9f, -14f, 0.0f, 5f, NoiseMix: 0.5f, Note: "the smith takes the work: three hammer strikes"));
        Add("forage_eat", new(Wave.Noise, 0, 0, 0.3f, -20f, 0.01f, 10f, Note: "a forage bite"));
    }

    public static readonly string[] Materials = { "metal", "wood", "stone", "ice", "crystal", "sludge", "ward" };
    public static readonly string[] Reactions =
    {
        "frozen_chain", "glitter_mist", "hail_well", "shatter_blast", "plasma_burst", "solar_flare", "firestorm", "flame_wave", "storm_well",
        "thunderclap", "lightstep_pull", "radiant_step", "steam_veil", "black_ice", "conductive_surge", "prism_mist", "maelstrom", "breaker_wave",
    };

    // ------------------------------------------------------------------ level trims
    /// <summary>dB on top of a sound's catalog level, from the 12/16 audit (tools/audio/audit_sfx.py: each file's loudest
    /// 50 ms plus its catalog level). Before: a sword's hit sat 2.6 dB over its own swing and a thrust's hit 1 dB UNDER
    /// its swing, while a blunt hit was 11 dB over both; the heavy layer was the second loudest sound in the game, over
    /// the finisher's crush and the perilous horn; the seven casts spread 16 dB (Draw 14 dB over Pyre); a step on stone,
    /// the city's ground, was 7 dB under a step on grass. After: every hit is 7 to 12 dB over its swing, the heavy layer
    /// sits under the crush, the casts sit inside 4 dB with Draw and Thrum the heaviest. PROTOTYPE [GUESS] placeholder mix.</summary>
    public static readonly Dictionary<string, float> TrimDb = new()
    {
        ["hit_slash"] = 6f, ["hit_pierce"] = 9f, ["hit_jab"] = 7f, ["hit_unarmed"] = 2f, ["hit_blunt"] = -2f, ["hit_heavy"] = -5f,
        ["cast_thermal"] = 6f, ["cast_electrostatic"] = 8f, ["cast_luminous"] = 5f, ["cast_aqua"] = 3f, ["cast_kinetic"] = 2f, ["cast_gravitational"] = -5f,
        ["break_creak"] = -4f, ["step_stone"] = 5f,
    };
    public static float Trim(string id) => TrimDb.TryGetValue(id, out var d) ? d : 0f;

    // ------------------------------------------------------------------ variety
    // a fixed walk: neighbours always differ, the pattern is long enough not to read as a loop
    static readonly float[] PitchWalk = { 0f, 0.62f, -0.48f, 0.27f, -0.9f, 0.85f, -0.2f, 0.45f, -0.66f, 1f, -1f };
    static readonly float[] DbWalk = { 0f, -0.7f, -0.25f, -1f, -0.45f, -0.1f, -0.85f };
    static readonly Dictionary<string, int> _turn = new();

    /// <summary>A sound that repeats in play and should not stamp: 1 = full spread, a menu tick a share of it, 0 = play as is
    /// (stingers, tells, one-off events keep their pitch: a warning must sound the same every time).</summary>
    public static float Spread(string id)
    {
        if (string.IsNullOrEmpty(id)) return 0f;
        if (id.StartsWith("hit_") || id.StartsWith("swing") || id.StartsWith("mat_") || id.StartsWith("break_")) return 1f;
        if (id is "block" or "parry" or "guard_clash" or "deflect" or "posture_hit" or "player_hurt" or "child_hit" or "pickup" or "dodge" or "rock_throw") return 1f;
        if (id.StartsWith("ai_sfx_") && (id.EndsWith("_hurt") || id.EndsWith("_death") || id.EndsWith("_alert"))) return 1f;
        if (id.StartsWith("st_")) return 0.6f;
        if (id is "ui_move" or "toggle" or "coop_wheel_tick") return Constants.SoundJitterUi;
        return 0f;
    }

    /// <summary>This play's pitch factor and dB offset for a repeated sound; (1, 0) for a sound that does not vary.</summary>
    public static (float pitch, float db) Vary(string id)
    {
        float k = Spread(id);
        if (k <= 0f) return (1f, 0f);
        int n = _turn.TryGetValue(id, out var had) ? had + 1 : Math.Abs(id.GetHashCode() % PitchWalk.Length);
        _turn[id] = n;
        return (1f + PitchWalk[n % PitchWalk.Length] * Constants.SoundJitterPitch * k, DbWalk[n % DbWalk.Length] * Constants.SoundJitterDb * k);
    }

    // ------------------------------------------------------------------ voices
    /// <summary>One player of a pool: what it last played and when (the pool's play counter and the frame).</summary>
    public struct Voice { public string Id; public long Seq; public ulong Frame; public bool Ringing; }

    /// <summary>Which player a new sound takes: -1 = none (the same sound started inside the gap: it is already ringing).
    /// Else the oldest copy of the same sound when it is at its cap, else a free player, else the oldest one.</summary>
    public static int PickVoice(IReadOnlyList<Voice> pool, string id, ulong frame)
    {
        int same = 0, oldestSame = -1, free = -1, oldest = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            var v = pool[i];
            if (v.Ringing && v.Id == id)
            {
                if (frame - v.Frame < (ulong)Constants.SoundSameIdGapFrames) return -1;
                same++;
                if (oldestSame < 0 || v.Seq < pool[oldestSame].Seq) oldestSame = i;
            }
            if (!v.Ringing && (free < 0 || v.Seq < pool[free].Seq)) free = i;
            if (v.Seq < pool[oldest].Seq) oldest = i;
        }
        if (same >= Constants.SoundMaxVoicesPerId) return oldestSame;
        return free >= 0 ? free : oldest;
    }

    public static int Dropped { get; private set; }
    public static int Stolen { get; private set; }
    internal static void CountDrop() => Dropped++;
    internal static void CountSteal() => Stolen++;

    // ------------------------------------------------------------------ the score under a stinger
    static float _stingT;
    /// <summary>dB the layered score sits under a stinger right now (0 when none rings). Eased both ways.</summary>
    public static float StingDip { get; private set; }
    public static void StingStarted() => _stingT = Constants.SoundStingHold;
    public static void Tick(float d)
    {
        if (d <= 0f) return;
        _stingT = Mathf.Max(0f, _stingT - d);
        float want = _stingT > 0f ? Constants.SoundStingDipDb : 0f;
        StingDip = Mathf.MoveToward(StingDip, want, (want < StingDip ? Constants.SoundStingDipIn : Constants.SoundStingDipOut) * d);
    }

    /// <summary>A talk or story card is up (text only: the score and the bed make room to read).</summary>
    public static Func<bool> TalkOpen = () => Remiris.Story.StoryUi.AnyOpen;

    // ------------------------------------------------------------------ hooks
    /// <summary>What a struck thing is made of, or null (flesh: the hit's own sound carries it).</summary>
    public static string MaterialOf(Node target)
    {
        if (target == null || !GodotObject.IsInstanceValid(target)) return null;
        var foe = target as Remiris.AI.EnemyAI ?? target.GetParentOrNull<Remiris.AI.EnemyAI>();
        if (foe != null)
        {
            if (foe.Host != null && GodotObject.IsInstanceValid(foe.Host) && foe.Host.Has(StatusIds.Frozen)) return "mat_ice";
            return foe.Kind switch
            {
                Remiris.AI.EnemyAI.ThrallKind.Warden => "mat_metal",
                Remiris.AI.EnemyAI.ThrallKind.Hulk => "mat_metal",
                Remiris.AI.EnemyAI.ThrallKind.Basic or Remiris.AI.EnemyAI.ThrallKind.PackHunter => "mat_sludge",
                _ => null,
            };
        }
        if (target is Remiris.World.TrainingDummy) return "mat_wood";
        foreach (var c in target.GetChildren())
            if (c is Remiris.World.Breakable b)
                return b.Mat switch
                {
                    Remiris.World.StructMat.Timber or Remiris.World.StructMat.Rope => "mat_wood",
                    Remiris.World.StructMat.Stone or Remiris.World.StructMat.Ancient => "mat_stone",
                    Remiris.World.StructMat.Metal => "mat_metal",
                    Remiris.World.StructMat.Ice or Remiris.World.StructMat.Glass => "mat_ice",
                    Remiris.World.StructMat.Crystal => "mat_crystal",
                    _ => null,
                };
        return null;
    }

    public static string LastMaterial { get; private set; } = "";
    /// <summary>A blow landed: the struck material rings over the hit (plate, wood, hide...). Flesh adds nothing.</summary>
    public static void Struck(Node target, Vector3 at)
    {
        if (MaterialOf(target) is not string id) { LastMaterial = ""; return; }
        LastMaterial = id;
        AudioHooks.Play(id, at);
    }

    /// <summary>"Steam veil" to "rx_steam_veil" when that accent exists, else null.</summary>
    public static string ReactionId(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        string id = "rx_" + name.Trim().ToLowerInvariant().Replace(' ', '_').Replace('-', '_');
        return AudioCatalog.Tones.ContainsKey(id) ? id : null;
    }

    /// <summary>A pair of powers resolved into a reaction: its accent over both casts.</summary>
    public static void Reaction(string name, Vector3 at)
    {
        if (ReactionId(name) is string id) AudioHooks.Play(id, at);
    }

    /// <summary>A shop row: coins for a buy, a softer drop for a sell, the refusal tone when it did not go through.</summary>
    public static void Shop(string kind, bool ok)
    {
        if (!ok) { AudioHooks.Play("ui_denied"); return; }
        AudioHooks.Play(kind switch { "buy" => "ui_buy", "sell" => "ui_sell", "smith" => "smith_hammer", "note" => "ui_codex_new", "eat" => "forage_eat", _ => "ui_confirm" });
    }

    static double _menuAt = -9;
    public static int MenuTicks { get; private set; }
    /// <summary>Tests: the clock the menu tick reads (seconds).</summary>
    public static Func<double> Clock = () => Time.GetTicksMsec() / 1000.0;
    /// <summary>The menu highlight moved (MenuNav's focus tracker, every page): one tick. Opening a page focuses its
    /// first row a moment after the last move: that is not a move. A page that plays its own tick on the same focus
    /// change keeps it: this one waits for the end of the frame and stays silent when the tick already sounded.</summary>
    public static void MenuFocus(Control c, bool menuUp)
    {
        if (c == null || !menuUp || c is LineEdit or TextEdit) return;
        double now = Clock();
        bool soon = now - _menuAt < Constants.SoundMenuFocusGap;
        _menuAt = now;
        if (soon) return;
        ulong frame = Engine.GetProcessFrames();
        Callable.From(() => MenuTickNow(frame)).CallDeferred();
    }

    /// <summary>The deferred half of <see cref="MenuFocus"/> (tests call it with the frame the focus moved on).</summary>
    public static void MenuTickNow(ulong frame)
    {
        if (AudioHooks.LastFrameOf("ui_move") >= frame && AudioHooks.Count("ui_move") > 0) return;
        MenuTicks++;
        AudioHooks.Play("ui_move");
    }

    public static void ResetForTests() { _turn.Clear(); _menuAt = -9; _stingT = 0f; StingDip = 0f; Dropped = 0; Stolen = 0; }
}
