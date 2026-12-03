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
    public const string Folder = "res://art/anim/";
    public sealed record Clip(string Name, float Seconds, float Hit, float GlintStart, bool Loop, string State);
    public static readonly Dictionary<string, Clip> Clips = new();
    /// <summary>Our enemy ids to the art families (no beast clips yet: it keeps its proxy).</summary>
    public static readonly Dictionary<string, string> Families = new()
    {
        ["cultist"] = "cultist", ["handler"] = "handler", ["skirler"] = "skirler", ["binder"] = "binder",
        ["thrall"] = "thrall", ["thrall_warden"] = "warden", ["thrall_pack"] = "hunter", ["thrall_hulk"] = "hulk", ["adept"] = "adept",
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
                    if (k == "hit" && hit < 0f) hit = t;   // the first hit (twin thrust and jab x3 have more)
                    if (k == "glint_start") glint = t;
                }
            string name = c.GetProperty("clip").GetString();
            Clips[name] = new Clip(name, (float)c.GetProperty("seconds").GetDouble(), hit, glint,
                c.TryGetProperty("loop", out var l) && l.ValueKind == JsonValueKind.True, c.TryGetProperty("state", out var st) ? st.GetString() : "");
        }
        foreach (var c in doc.RootElement.GetProperty("player").GetProperty("clips").EnumerateArray()) Add(c);
        foreach (var f in doc.RootElement.GetProperty("foes").EnumerateObject())
            foreach (var c in f.Value.GetProperty("clips").EnumerateArray()) Add(c);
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

    /// <summary>Speed that puts the clip's hit on our hit time.</summary>
    public static float SpeedFor(Clip c, float ourHit) => c == null || c.Hit <= 0f || ourHit <= 0.01f ? 1f : c.Hit / ourHit;

    /// <summary>Loads a model with its clips at runtime (no editor import needed).</summary>
    public static Node3D LoadModel(string file)
    {
        // the imported scene when the editor has imported it; else straight from the file
        if (ResourceLoader.Exists(Folder + file) && ResourceLoader.Load<PackedScene>(Folder + file) is { } ps && ps.Instantiate() is Node3D n) return n;
        var doc = new GltfDocument(); var state = new GltfState();
        var path = ProjectSettings.GlobalizePath(Folder + file);
        var err = doc.AppendFromFile(path, state);
        if (err != Error.Ok) { GD.PushWarning($"anim: {file} did not load ({err})"); return null; }
        return doc.GenerateScene(state) as Node3D;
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
        e.AddChild(model);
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
        d._steps = p.Combat.SwingsStarted; d._parries = p.Parries;
        return d;
    }

    void Play(string clip, float speed)
    {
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
            Play(c?.Name, CombatAnim.SpeedFor(c, _foe.WindupLen));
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
            if (Playing != want && !(Anim?.IsPlaying() == true && Playing.StartsWith("PL_") && Playing != "PL_block" && !Playing.StartsWith("PL_ready"))) Play(want, 1f);
        }
    }
}
