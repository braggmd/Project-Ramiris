using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.AI;
using Remiris.Shared;

namespace Remiris.Combat;

/// <summary>
/// v9 combat round 5: maps the art thread's animation clips (art/anim/*.glb, data/anim/clips.json: player PL_* strings,
/// dodge, parry, block, finisher, ready loops; foe EN_&lt;family&gt;_idle/windup/perilous/strike/broken/finisher) onto the
/// combat code's own timings. Combat numbers win: each clip is played at the speed that puts its "hit" event on the frame
/// the game lands the hit (a foe's windup end, the player's step windup), and a broken clip stretches to the reel time.
/// Opt-in: nothing plays until a model with an AnimationPlayer is attached (Attach). Root motion stays off: the combat
/// code moves the bodies (lunges, dodges).
/// </summary>
public static class CombatAnim
{
    public const string ClipsPath = "res://data/anim/clips.json";
    public const string CastClipsPath = "res://data/anim/clips_cast.json";
    /// <summary>The hookup file agreed with the art thread: which clip plays for which fight state (bosses, Keepers,
    /// companions, wildlife).</summary>
    public const string CastMapPath = "res://data/anim/cast_map.json";
    static JsonDocument _map;
    public static JsonElement Map { get { Ensure(); return _map?.RootElement ?? default; } }
    /// <summary>The set's model file for a cast set id (cassius, keeper_bellwright, wl_bear ...).</summary>
    public static string CastFile(string set) => $"{set}_anims.glb";
    public const string Folder = "res://art/anim/";
    public sealed record Clip(string Name, float Seconds, float Hit, float GlintStart, bool Loop, string State);
    public static readonly Dictionary<string, Clip> Clips = new();
    /// <summary>Our enemy ids to the art families (no beast clips yet: it keeps its proxy).</summary>
    public static readonly Dictionary<string, string> Families = new()
    {
        ["cultist"] = "cultist", ["handler"] = "handler", ["skirler"] = "skirler", ["binder"] = "binder",
        ["thrall"] = "thrall", ["thrall_warden"] = "warden", ["thrall_paviser"] = "warden", ["thrall_herald"] = "warden", ["thrall_pack"] = "hunter", ["thrall_hulk"] = "hulk", ["adept"] = "adept",
        ["thrall_hulk_claw"] = "hulk_claw", ["thrall_hulk_shield"] = "hulk_shield",   // Oriid 12/04 left-hand variants (art: cult_hulk_claw, cult_hulk_shield)
    };
    /// <summary>The model file of each family (the pack hunter's file keeps its long name).</summary>
    public static string FileOf(string family) => family == "hunter" ? "cult_pack_hunter_anims.glb" : $"cult_{family}_anims.glb";
    static readonly string[] StringNames = { "slash", "pierce", "jab", "blunt" };
    static bool _loaded;

    public static List<string> Load()
    {
        var errs = new List<string>();
        _loaded = true; Clips.Clear();
        if (!FileAccess.FileExists(ClipsPath)) { errs.Add("anim: no clips.json"); return errs; }
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(ClipsPath));
        void Add(JsonElement c)
        {
            float hit = -1f, glint = -1f;
            if (c.TryGetProperty("events", out var ev))
                foreach (var e in ev.EnumerateArray())
                {
                    var k = e[0].GetString(); float t = (float)e[1].GetDouble();
                    // the first hit (twin thrust and jab x3 have more); a catch, ring, release or pull lines up the same way
                    if (k is "hit" or "catch" or "ring" or "release" or "pull_start" or "grab" or "cast" or "call" or "eclipse_start" && hit < 0f) hit = t;
                    if (k == "glint_start") glint = t;
                }
            string name = c.GetProperty("clip").GetString();
            Clips[name] = new Clip(name, (float)c.GetProperty("seconds").GetDouble(), hit, glint,
                c.TryGetProperty("loop", out var l) && l.ValueKind == JsonValueKind.True, c.TryGetProperty("state", out var st) ? st.GetString() : "");
        }
        foreach (var c in doc.RootElement.GetProperty("player").GetProperty("clips").EnumerateArray()) Add(c);
        foreach (var f in doc.RootElement.GetProperty("foes").EnumerateObject())
            foreach (var c in f.Value.GetProperty("clips").EnumerateArray()) Add(c);
        if (FileAccess.FileExists(CastClipsPath))
        {
            using var cast = JsonDocument.Parse(FileAccess.GetFileAsString(CastClipsPath));
            foreach (var set in cast.RootElement.GetProperty("sets").EnumerateObject())
                foreach (var c in set.Value.GetProperty("clips").EnumerateArray()) Add(c);
        }
        else errs.Add("anim: no clips_cast.json");
        _map?.Dispose(); _map = null;
        if (FileAccess.FileExists(CastMapPath))
        {
            _map = JsonDocument.Parse(FileAccess.GetFileAsString(CastMapPath));
            void Walk(JsonElement e, string at)
            {
                if (e.ValueKind == JsonValueKind.String && e.GetString() is { Length: > 3 } s && s[..3] is "BS_" or "KP_" or "CP_" or "WL_" && !Clips.ContainsKey(s)) errs.Add($"anim: cast_map {at} names {s}, which has no clip");
                else if (e.ValueKind == JsonValueKind.Object) foreach (var p in e.EnumerateObject()) Walk(p.Value, at + "." + p.Name);
                else if (e.ValueKind == JsonValueKind.Array) foreach (var x in e.EnumerateArray()) Walk(x, at);
            }
            Walk(_map.RootElement, "");
        }
        else errs.Add("anim: no cast_map.json");
        foreach (var fam in Families.Values.Distinct())
            foreach (var st in new[] { "idle", "windup", "perilous", "strike", "broken", "finisher" })
                if (!Clips.ContainsKey($"EN_{fam}_{st}")) errs.Add($"anim: EN_{fam}_{st} missing");
        return errs;
    }
    static void Ensure() { if (!_loaded) foreach (var e in Load()) GD.PushWarning(e); }

    public static Clip Get(string name) { Ensure(); return name != null && Clips.TryGetValue(name, out var c) ? c : null; }

    /// <summary>The player's clip for a string step: PL_&lt;class&gt;_&lt;n&gt;_*. Jab's three quick jabs share one clip (jab x3).</summary>
    public static string PlayerStepClip(Remiris.Items.WeaponClass cls, int step)
    {
        Ensure();
        string s = cls.ToString().ToLowerInvariant();
        if (!StringNames.Contains(s)) return null;
        int n = s == "jab" ? (step < 3 ? 1 : 2) : step + 1;
        return Clips.Keys.FirstOrDefault(k => k.StartsWith($"PL_{s}_{n}_"));
    }

    /// <summary>v9 (Oriid 12/03 "animations for the left and right handed"): the hand's own version of a player clip,
    /// named &lt;clip&gt;_L or &lt;clip&gt;_R in clips.json; falls back to the clip itself until that hand's set lands.</summary>
    public static string Handed(string clip, bool left)
    {
        Ensure();
        if (clip == null) return null;
        string h = clip + (left ? "_L" : "_R");
        return Clips.ContainsKey(h) ? h : clip;
    }

    /// <summary>Speed that puts the clip's hit on our hit time.</summary>
    public static float SpeedFor(Clip c, float ourHit) => c == null || c.Hit <= 0f || ourHit <= 0.01f ? 1f : c.Hit / ourHit;

    /// <summary>Loads a model with its clips at runtime (no editor import needed).</summary>
    public static Node3D LoadModel(string file)
    {
        // crash hunt 12/11: a file that failed once is not tried again (each try was an engine error and a stall, once per
        // actor), and an exported game never reads raw .glb files (they are not in the pack): only the imported scene
        if (_failedModels.Contains(file)) return null;
        // the imported scene when the editor has imported it; else straight from the file
        if (_fromFile.TryGetValue(file, out var cached)) return cached.Instantiate() as Node3D;
        if (ResourceLoader.Exists(Folder + file) && ResourceLoader.Load<PackedScene>(Folder + file, "", ResourceLoader.CacheMode.Reuse) is { } ps && ps.Instantiate() is Node3D n) return n;
        var path = ProjectSettings.GlobalizePath(Folder + file);
        if (!OS.HasFeature("editor") || !System.IO.File.Exists(path)) { _failedModels.Add(file); GD.Print($"anim: {file} is not in this build"); return null; }
        var doc = new GltfDocument(); var state = new GltfState();
        var err = doc.AppendFromFile(path, state);
        if (err != Error.Ok) { _failedModels.Add(file); GD.PushWarning($"anim: {file} did not load ({err})"); return null; }
        var made = doc.GenerateScene(state) as Node3D;
        if (made == null) return null;
        var pack = new PackedScene();   // read once: later actors copy it (a .glb parse per actor was a stall)
        if (pack.Pack(made) == Error.Ok) { _fromFile[file] = pack; made.Free(); return pack.Instantiate() as Node3D; }
        return made;
    }
    static readonly HashSet<string> _failedModels = new();
    /// <summary>Tests: model files that could not be loaded (each is tried once).</summary>
    public static int FailedModels => _failedModels.Count;
    static readonly Dictionary<string, PackedScene> _fromFile = new();

    /// <summary>The one call the visuals swap makes after it puts a model (named Look) under a body: picks the right driver
    /// and clip set for the body. Returns null when nothing is mapped (the model still shows, it just doesn't animate).</summary>
    public static Node Hook(Node body, Node3D look)
    {
        Ensure();
        if (body == null || look == null) return null;
        if (body is Remiris.Player.PlayerController pc) return CombatAnimDriver.AttachPlayer(pc, look);
        if (body is EnemyAI e)
        {
            if (e.GetNodeOrNull<Remiris.Story.BossRunner>("BossRunner") is { } run && Section("bosses", run.Data.Id) is { } bs) return CastAnimDriver.AttachBoss(e, run.Moves, bs, look);
            if (e.Tag != null && e.Tag.StartsWith("eco:") && Section("wildlife", Remiris.AI.EnemyAI.WildArtKeyOf(e.Tag[4..])) is { } wl) return CastAnimDriver.AttachWild(e, wl, look);
            return CombatAnimDriver.AttachFoe(e, look);
        }
        if (body is Remiris.Story.Companion c && Section("companions", c.Who) is { } cs) return CastAnimDriver.AttachCompanion(c, cs, look);
        return null;
    }

    public static JsonElement? Section(string group, string id)
    {
        var m = Map;
        if (m.ValueKind != JsonValueKind.Object || !m.TryGetProperty(group, out var g) || !g.TryGetProperty(id ?? "", out var s)) return null;
        return s;
    }

    public static AnimationPlayer FindPlayer(Node root)
    {
        if (root is AnimationPlayer ap) return ap;
        foreach (var c in root.GetChildren()) if (FindPlayer(c) is { } f) return f;
        return null;
    }
}

/// <summary>Plays the mapped clips on one body. Foe: idle, windup or perilous (timed to its windup), broken (stretched to
/// the reel), finisher on a crushing blow. Player: the string step (timed to the step's windup), dodge, parry, block, ready.</summary>
public partial class CombatAnimDriver : Node
{
    public AnimationPlayer Anim { get; private set; }
    public string Playing { get; private set; } = "";
    public float Speed { get; private set; } = 1f;
    EnemyAI _foe; Remiris.Player.PlayerController _pl;
    string _family;
    AiState _lastState = AiState.Idle;
    bool _wasBroken; int _crushes, _steps, _parries; float _lastIframes;

    public static CombatAnimDriver AttachFoe(EnemyAI e, Node3D model, string family = null)
    {
        family ??= CombatAnim.Families.TryGetValue(e.Def.Id, out var f) ? f : null;
        if (family == null || model == null) return null;
        if (model.GetParent() == null) e.AddChild(model);   // the visuals swap may have parented it already
        var d = new CombatAnimDriver { Name = "CombatAnim", _foe = e, _family = family, Anim = CombatAnim.FindPlayer(model) };
        e.AddChild(d);
        d._crushes = e.Crushes;
        d.Play($"EN_{family}_idle", 1f);
        return d;
    }

    public static CombatAnimDriver AttachPlayer(Remiris.Player.PlayerController p, Node3D model)
    {
        if (model == null) return null;
        p.AddChild(model);
        var d = new CombatAnimDriver { Name = "CombatAnim", _pl = p, Anim = CombatAnim.FindPlayer(model) };
        p.AddChild(d);
        ClipMirror.CoverLeft(d.Anim, FindSkeleton(model));   // combat 12/04: a left-hand twin for every move
        d._steps = p.Combat.SwingsStarted; d._parries = p.Parries;
        return d;
    }

    static Skeleton3D FindSkeleton(Node n)
    {
        if (n is Skeleton3D s) return s;
        foreach (var c in n.GetChildren()) if (FindSkeleton(c) is { } f) return f;
        return null;
    }

    /// <summary>The hand the player's move uses: the swinging hand when dual wielding, else the weapon's hand.</summary>
    public bool PlayerLeft => _pl != null && (_pl.DualWielding ? _pl.LastSwingHand == Remiris.Field.Hand.Left
        : _pl.Inventory?.WeaponHand == Remiris.Inventory.EquipSlot.LeftHand);

    void Play(string clip, float speed)
    {
        if (_pl != null && clip != null && clip.StartsWith("PL_")) clip = CombatAnim.Handed(clip, PlayerLeft);
        if (Anim == null || clip == null || !Anim.HasAnimation(clip)) return;
        Playing = clip; Speed = speed;
        Anim.Play(clip, 0.05, speed);
    }

    public override void _Process(double delta)
    {
        if (_foe != null) FoeTick(); else if (_pl != null) PlayerTick();
    }

    void FoeTick()
    {
        if (!IsInstanceValid(_foe)) return;
        bool broken = _foe.PostureBroken;
        if (_foe.Crushes > _crushes) { _crushes = _foe.Crushes; Play($"EN_{_family}_finisher", 1f); _wasBroken = false; return; }
        if (broken && !_wasBroken)
        {
            var c = CombatAnim.Get($"EN_{_family}_broken");
            Play(c?.Name, c == null ? 1f : c.Seconds / Mathf.Max(0.1f, _foe.BrokenT));
        }
        _wasBroken = broken;
        if (broken) return;
        var s = _foe.State;
        if (s == AiState.Windup && _lastState != AiState.Windup)
        {
            bool peril = _foe.CurrentPeril != Peril.None;
            var c = CombatAnim.Get($"EN_{_family}_{(peril ? "perilous" : "windup")}");
            // 12/31: on the two-legged bodies the hand is still over the head at the marked hit and through 0.05 s later
            bool armed = c != null && c.Hit > 0f && !_family.StartsWith("beast_");
            Play(c?.Name, armed ? CombatAnim.SpeedFor(c with { Hit = c.Hit + Constants.FoeSwingThrough }, _foe.WindupLen) : CombatAnim.SpeedFor(c, _foe.WindupLen));
        }
        else if (s is AiState.Idle or AiState.Patrol or AiState.Chase or AiState.Circle or AiState.Approach or AiState.Search or AiState.Suspicious
                 && _lastState is AiState.Recover or AiState.Stunned or AiState.Staggered or AiState.Strike)
            Play($"EN_{_family}_idle", 1f);
        _lastState = s;
    }

    void PlayerTick()
    {
        if (!IsInstanceValid(_pl)) return;
        var cb = _pl.Combat;
        if (cb.SwingsStarted > _steps)
        {
            _steps = cb.SwingsStarted;
            if (cb.CurrentStep.Finisher && CombatAnim.PlayerStepClip(cb.Weapon?.Class ?? Remiris.Items.WeaponClass.None, cb.ComboStep) == null) { Play("PL_finisher", 1f); return; }
            var c = CombatAnim.Get(CombatAnim.PlayerStepClip(cb.Weapon?.Class ?? Remiris.Items.WeaponClass.Slash, cb.ComboStep));
            Play(c?.Name, CombatAnim.SpeedFor(c, cb.LastSwingDuration * StanceProfiles.WindupFraction));
            return;
        }
        if (_pl.Parries > _parries) { _parries = _pl.Parries; Play("PL_parry", 1f); return; }
        if (_pl.IFrameT > _lastIframes + 0.01f)
        {
            var c = CombatAnim.Get("PL_dodge_back");
            Play(c?.Name, c == null ? 1f : c.Seconds / Mathf.Max(0.1f, _pl.IFrameT));
        }
        _lastIframes = _pl.IFrameT;
        if (cb.Phase == CombatPhase.Idle && _pl.IFrameT <= 0f)
        {
            string want = _pl.IsBlocking ? "PL_block" : $"PL_ready_{(cb.Weapon?.Class ?? Remiris.Items.WeaponClass.Slash).ToString().ToLowerInvariant()}";
            string wantH = CombatAnim.Handed(want, PlayerLeft);   // left-hand set (art 12/04): compare the hand's own clip names
            if (Playing != wantH && !(Anim?.IsPlaying() == true && Playing.StartsWith("PL_") && !Playing.StartsWith("PL_block") && !Playing.StartsWith("PL_ready"))) Play(want, 1f);
        }
    }
}
