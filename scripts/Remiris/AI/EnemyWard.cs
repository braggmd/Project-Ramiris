using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Field;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.AI;

/// <summary>v9 trial, from Oriid's Hogwarts Legacy research (vault Claude/systems/Power_ideas_from_Hogwarts_Legacy_v1_OPTION.md):
/// a Cult caster wears a ward of one power. While it stands the foe takes a fraction of all damage. Two of the other
/// powers answer each ward; landing either one's mark on the foe breaks it. So does a clean parry close by, and the
/// blade wears any ward down slowly, so no fight can lock. Off by default; --wards turns the trial on.
/// The answer table is [DRAFT - Claude]. PROTOTYPE [GUESS] numbers in Constants.</summary>
public partial class EnemyWard : Node
{
    public static bool Enabled;
    public static readonly List<EnemyWard> All = new();

    /// <summary>Which powers break which ward.</summary>
    public static readonly Dictionary<Polarity, Polarity[]> Answers = new()
    {
        [Polarity.Thermal] = new[] { Polarity.Aqua, Polarity.Kinetic },
        [Polarity.Kinetic] = new[] { Polarity.Thermal, Polarity.Resonant },
        [Polarity.Electrostatic] = new[] { Polarity.Aqua, Polarity.Gravitational },
        [Polarity.Aqua] = new[] { Polarity.Kinetic, Polarity.Electrostatic },
        [Polarity.Resonant] = new[] { Polarity.Gravitational, Polarity.Luminous },
        [Polarity.Gravitational] = new[] { Polarity.Resonant, Polarity.Electrostatic },
        [Polarity.Luminous] = new[] { Polarity.Gravitational, Polarity.Thermal },
    };

    /// <summary>The mark each power leaves on a foe (Draw has no mark: its grip is checked each frame).</summary>
    static Polarity? PowerOfMark(string status) => status switch
    {
        StatusIds.Burn or StatusIds.Heated or StatusIds.Smolder => Polarity.Thermal,
        StatusIds.Chilled or StatusIds.Frozen => Polarity.Kinetic,
        StatusIds.Charged => Polarity.Electrostatic,
        StatusIds.Wet => Polarity.Aqua,
        StatusIds.Detuned => Polarity.Resonant,
        StatusIds.Dazzled or StatusIds.Revealed => Polarity.Luminous,
        _ => null,
    };

    /// <summary>Oriid's tiers (12/02): 1 base foes carry no ward; 2 mid to upper foes carry one fixed ward; 3 the few
    /// (priests, labyrinth beasts) carry a ward that comes back changed to counter how the player fights.</summary>
    public int Tier { get; private set; } = 2;
    public bool Adaptive => Tier >= 3;
    public int Reforms { get; private set; }
    public float ReformT { get; private set; }
    public Polarity? LastBreaker { get; private set; }
    // per-boss rules (data/bosses): the defaults are the global constants
    public int ReformMax = Constants.WardAdaptMax;
    public float ReformSeconds = Constants.WardReformSeconds, BreakStun = Constants.WardBreakStun;
    /// <summary>An early Keeper may raise a ward none of the player's powers answer; only the blade or a clean parry breaks it.</summary>
    public bool BladeOnlyAllowed;
    /// <summary>The ward standing now takes no answer from any power.</summary>
    public bool BladeOnlyNow { get; private set; }
    /// <summary>Overrides the last re-form. Celestial: only Dawnlight answers it.</summary>
    public Polarity? FinalWard;
    public bool FinalCelestial;
    public bool CelestialNow { get; private set; }
    public bool Answered(Polarity by) => !BladeOnlyNow && (CelestialNow ? by == Polarity.Luminous : Answers[Power].Contains(by));
    /// <summary>Arena pieces feed a standing ward.</summary>
    public void Feed(float amount) { if (Up) Integrity = Mathf.Clamp(Integrity + amount, 0.05f, 1f); }
    /// <summary>What the player holds and leans on; the campaign points these at the labyrinths and affinity.</summary>
    public static System.Func<Polarity, bool> Holds = _ => true;
    public static System.Func<Polarity?> Favoured = () => null;

    /// <summary>The ward a tier 3 foe raises next: one the last breaker cannot answer, and if the player holds another
    /// answer, one their favoured power cannot answer either. Always something the player can still break.</summary>
    public static Polarity Adapt(Polarity current, Polarity? lastBreaker, Polarity? favoured, System.Func<Polarity, bool> holds)
    {
        var open = Answers.Keys.Where(w => w != current && Answers[w].Any(holds)).ToList();
        bool Shuts(Polarity w, Polarity? p) => p == null || !Answers[w].Contains(p.Value);
        var best = open.Where(w => Shuts(w, lastBreaker) && Shuts(w, favoured)).ToList();
        if (best.Count == 0) best = open.Where(w => Shuts(w, lastBreaker)).ToList();
        if (best.Count == 0) best = open;
        if (best.Count == 0) return current;
        // of the wards left, raise the one the favoured power itself would be, so its own casts feed nothing
        return favoured != null && best.Contains(favoured.Value) ? favoured.Value : best[0];
    }

    public Polarity Power { get; private set; }
    public bool Up { get; private set; } = true;
    public float Integrity { get; private set; } = 1f;
    public string BrokenBy { get; private set; } = "";
    public static int BrokenTotal { get; private set; }
    public static string PowerName(Polarity p) => Remiris.Story.Affinity.Name(p);

    EnemyAI _e;
    MeshInstance3D _shell;
    Label3D _label;

    public static EnemyWard Of(EnemyAI e) => e?.GetNodeOrNull<EnemyWard>("EnemyWard");

    /// <summary>A ward the player can answer with a power they hold, preferring the wanted one. Null: none can be answered yet.</summary>
    public static Polarity? Answerable(Polarity wanted, System.Func<Polarity, bool> holds)
    {
        if (Answers[wanted].Any(holds)) return wanted;
        foreach (var kv in Answers) if (kv.Value.Any(holds)) return kv.Key;
        return null;
    }

    public static EnemyWard Attach(EnemyAI e, Polarity power, int tier = 2)
    {
        var have = Of(e);
        if (have != null) return have;
        var w = new EnemyWard { Name = "EnemyWard", Power = power, Tier = tier, _e = e };
        e.AddChild(w);
        return w;
    }

    public override void _EnterTree() { All.Add(this); ElementWorld.Cast += OnWorldCast; }
    public override void _ExitTree() { All.Remove(this); ElementWorld.Cast -= OnWorldCast; }

    static Shader _shellShader;
    static Shader ShellShader => _shellShader ??= new Shader { Code = @"shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_back;
uniform vec4 tint : source_color;
uniform float face_alpha = 0.12;
uniform float rim_alpha = 0.75;
uniform float glow = 0.35;
void fragment() {
    float rim = pow(1.0 - clamp(dot(normalize(NORMAL), normalize(VIEW)), 0.0, 1.0), 3.0);
    ALBEDO = tint.rgb * (1.0 + glow * rim);
    ALPHA = clamp(face_alpha + rim_alpha * rim, 0.0, 1.0);
}" };

    void Raise()
    {
        var col = PolarityVisuals.Color(Power);
        // playtest r5 (art): a rim-lit shell, nearly clear through the middle, so the body inside keeps its own look
        var mat = new ShaderMaterial { Shader = ShellShader };
        mat.SetShaderParameter("tint", col);
        mat.SetShaderParameter("face_alpha", Constants.WardShellAlpha);
        mat.SetShaderParameter("rim_alpha", Constants.WardShellRim);
        mat.SetShaderParameter("glow", Constants.WardShellGlow);
        float h = _e.Def.Height;
        _shell = new MeshInstance3D { Name = "WardShell", Mesh = new SphereMesh { Radius = h * 0.62f, Height = h * 1.3f }, MaterialOverride = mat, Position = new Vector3(0, h * 0.55f, 0) };
        _e.AddChild(_shell);
        _label = new Label3D { Name = "WardLabel", Text = $"{(CelestialNow ? "Celestial" : PowerName(Power))} ward\nbreak with {(BladeOnlyNow ? "the blade or a clean parry" : CelestialNow ? PowerName(Polarity.Luminous) : string.Join(" or ", Answers[Power].Select(PowerName)))}", Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 40, PixelSize = Constants.WardLabelPixel, FixedSize = true, OutlineSize = 12, Position = new Vector3(0, h + 1.5f, 0), Modulate = col.Lerp(Colors.White, 0.45f), OutlineModulate = new Color(0.08f, 0.06f, 0.05f, 0.95f), NoDepthTest = true };   // playtest r4: lighter text on a dark outline (blue on grey read poorly)
        _label.AddToGroup("ward_label");   // playtest r3: a fixed screen size (was ~6 px tall at fight distance)
        _e.AddChild(_label);
        Up = true; Integrity = 1f;
    }

    public override void _Ready()
    {
        Raise();
        var prev = _e.Health.IncomingMultiplier;
        _e.Health.IncomingMultiplier = () => (prev?.Invoke() ?? 1f) * (Up ? Constants.WardDamageMult : 1f);
        _e.Health.OnDamaged += (amt, src) =>
        {   // whatever gets through still wears it (smith ward_wear: the wielder's blade wears it faster)
            if (!Up || amt <= 0f) return;
            float wear = src is Remiris.Player.PlayerController pc ? 1f + Remiris.Combat.SmithHooks.Of(pc.Combat?.Weapon, "ward_wear") : 1f;
            Integrity -= amt * wear / Constants.WardWearDamage;
            if (Integrity <= 0f) Break("worn down");
        };
        _e.Host.OnStatusChanged += (_, id, added) =>
        {
            if (!added || !Up) return;
            var p = PowerOfMark(id);
            if (p != null && Answered(p.Value) && !_own.Contains(p.Value)) Break(PowerName(p.Value), p);
        };
    }

    /// <summary>12/31: elements this body threw last itself. The Rime Bride chilled on her own ice and the Cinder Warden warmed at its own fire, and
    /// that broke their own wards. Such a mark counts again once anybody else throws the element close to them.</summary>
    readonly HashSet<Polarity> _own = new();
    void OnWorldCast(Vector3 at, Polarity el, Node source)
    {
        if (_e == null || !IsInstanceValid(_e)) return;
        if (source == _e) { _own.Add(el); return; }
        if (_own.Count == 0 || at.DistanceTo(_e.GlobalPosition) > Constants.WardOwnClear || !_own.Remove(el) || !Up || !Answered(el)) return;
        if (_e.Host.Active.Keys.Any(s => PowerOfMark(s) == el)) Break(PowerName(el), el);   // the mark was on them already
    }

    /// <summary>Playtest r4: a floating word near a warded body dims the ward label for a moment instead of drawing over it.</summary>
    public static void DuckNear(Node any, Vector3 pos, float seconds = 1.3f)
    {
        if (any == null || !any.IsInsideTree()) return;
        foreach (var n in any.GetTree().GetNodesInGroup("ward_label"))
            if (n is Label3D l && l.GetParent() is Node3D b && IsInstanceValid(b) && (b.GlobalPosition with { Y = 0f }).DistanceTo(pos with { Y = 0f }) < 1.6f
                && b.GetNodeOrNull<EnemyWard>("EnemyWard") is { } w) w._duckT = Mathf.Max(w._duckT, seconds);
    }
    float _duckT;
    public bool Ducked => _duckT > 0f;

    public override void _Process(double delta) { long fc = Remiris.Playtest.FrameCost.Begin(); Timed_Process(delta); Remiris.Playtest.FrameCost.End(Remiris.Playtest.FrameCost.Ai, fc); }   // v9 perf pass: per-system meter
    void Timed_Process(double delta)
    {
        if (_e == null || !IsInstanceValid(_e) || _e.Health.IsDead) return;
        if (_label != null && IsInstanceValid(_label))
        {
            if (_duckT > 0f) _duckT -= (float)delta;
            var m = _label.Modulate; float want = _duckT > 0f ? 0.18f : 1f;
            m.A = Mathf.MoveToward(m.A, want, (float)delta * 6f); _label.Modulate = m;
        }
        if (!Up)
        {
            if (!Adaptive || Reforms >= ReformMax) return;
            ReformT -= (float)delta;
            if (ReformT > 0f) return;
            Reforms++;
            BladeOnlyNow = false; CelestialNow = false;
            bool last = Reforms == ReformMax;
            if (last && FinalCelestial) { Power = Polarity.Luminous; CelestialNow = true; }
            else if (last && FinalWard != null) Power = FinalWard.Value;
            else if (BladeOnlyAllowed && LastBreaker is Polarity lb && !Answers.Keys.Any(w => w != Power && !Answers[w].Contains(lb) && Answers[w].Any(Holds)))
            {   // nothing the player holds would work except what they just used: the Keeper drinks that power instead
                Power = lb; BladeOnlyNow = true;
            }
            else Power = Adapt(Power, LastBreaker, Favoured(), Holds);
            Raise();
            if (_e.IsInsideTree())
                Remiris.Feedback.DamageNumber.SpawnText(_e.GetTree().CurrentScene ?? _e.GetParent(), _e.GlobalPosition + Vector3.Up * (_e.Def.Height + 0.7f), $"WARD TURNS: {PowerName(Power).ToUpperInvariant()}", PolarityVisuals.Color(Power));
            return;
        }
        if (Answered(Polarity.Gravitational) && PowerSync.Gripped(_e.Host)) Break(PowerName(Polarity.Gravitational), Polarity.Gravitational);
    }

    /// <summary>Tests: the wait before a tier 3 ward comes back is over.</summary>
    public void DebugReformNow() => ReformT = 0f;

    public void Break(string by, Polarity? breaker = null)
    {
        if (!Up) return;
        Up = false; Integrity = 0f; BrokenBy = by; BrokenTotal++; LastBreaker = breaker; ReformT = ReformSeconds;
        Remiris.Systems.Achievements.WardBroken(by, breaker is Polarity b && Answered(b) || by == "a clean parry");   // systems 12/02: achievement hook
        if (_shell != null && IsInstanceValid(_shell)) { _shell.Name = "WardShellGone"; _shell.QueueFree(); }
        if (_label != null && IsInstanceValid(_label)) { _label.Name = "WardLabelGone"; _label.QueueFree(); }
        if (_e.IsInsideTree() && _e.State != AiState.Dead)
        {
            Remiris.Feedback.DamageNumber.SpawnText(_e.GetTree().CurrentScene ?? _e.GetParent(), _e.GlobalPosition + Vector3.Up * (_e.Def.Height + 0.7f), "WARD BROKEN", PolarityVisuals.Color(Power));
            _e.StunFor(BreakStun);
        }
    }

    /// <summary>A clean parry breaks every ward close to the player.</summary>
    public static int BreakNear(Vector3 at, float radius)
    {
        int n = 0;
        foreach (var w in All.ToArray())
        {
            if (!w.Up || w._e == null || !IsInstanceValid(w._e)) continue;
            var to = w._e.GlobalPosition - at; to.Y = 0f;
            if (to.Length() <= radius) { w.Break("a clean parry"); n++; }
        }
        return n;
    }

    // ---- parry feeds a cast: after a clean parry the next cast inside a short window is free
    static ulong _freeCastUntil;
    public static int FreeCasts { get; private set; }
    public static bool FreeCastReady => Enabled && Time.GetTicksMsec() < _freeCastUntil;
    public static void NoteParry(Vector3 at)
    {
        if (!Enabled) return;
        _freeCastUntil = Time.GetTicksMsec() + (ulong)(Constants.ParryCastWindow * 1000f);
        BreakNear(at, Constants.ParryWardBreakRadius);
    }
    /// <summary>True once: the cast that asks is the free one.</summary>
    public static bool TakeFreeCast()
    {
        if (!FreeCastReady) return false;
        _freeCastUntil = 0; FreeCasts++;
        return true;
    }
    public static void ResetTrial() { _freeCastUntil = 0; FreeCasts = 0; BrokenTotal = 0; }
}
