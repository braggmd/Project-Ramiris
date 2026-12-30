using System.Collections.Generic;
using Godot;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.AI;

/// <summary>[DRAFT - Claude, PROTOTYPE numbers] The four Beast tribes' fight kits (coordinator 12/04; story thread's visual
/// brief and Foe Codex). They all fight on the "beast" body; the spawn tag "eco:beast_&lt;tribe&gt;" picks the tribe. Each has
/// its own tells, perils, a counter and an element weakness that fit its region:
///   Hollowhorn (plains): the drag-hoof charge is a perilous sweep. Sidestep it and its horns stick in the ground for a long
///     recovery. Weak to Hoarfrost: a chilled Hollowhorn trips over its own uneven legs when it charges.
///   Stiltwing (marsh): the down-strike from its height is a perilous thrust. Close in under the legs: inside its reach it
///     can only kick, and hits there land harder. Weak to Thrum: its folded neck and stilts buckle.
///   Rimeback (cold hills): slow to turn, frost-armoured in front, soft behind. Stay behind it, but the spine rattle sweeps
///     anyone who lingers there. Immune to cold. Weak to Pyre: fire melts the frost and its front goes soft.
///   Brinejaw (coast): the unhinged bite is a perilous grab. Quick while wet, slow and clumsy as it dries: draw it up the
///     beach and never wet it. Weak to Volt: it never dries inside, so a charge drops it.</summary>
public enum Tribe { None, Hollowhorn, Stiltwing, Rimeback, Brinejaw }

public static class BeastKits
{
    public static readonly Dictionary<Tribe, FoeMove[]> Table = new()
    {
        [Tribe.Hollowhorn] = new FoeMove[]
        {
            new("horn_hook",   "Horn hook",       0f,    0f,    0f,    0.0f, 1.0f, 1.5f, Peril.None,  0.3f, 0, 0f,   3f,   0f),
            new("two_throat",  "Two-throat butt", 0.45f, 0.15f, 0.70f, 0.2f, 0.8f, 1.8f, Peril.None,  0.4f, 1, 0f,   1.5f, 3.5f),
            new("drag_charge", "Drag-hoof charge",1.10f, 0.40f, 0.90f, 3.4f, 1.7f, 2.4f, Peril.Sweep, 5.2f, 0, 3.0f, 2.4f, 6f),
        },
        [Tribe.Stiltwing] = new FoeMove[]
        {
            new("beak_jab",    "Beak jab",        0.35f, 0.12f, 0.55f, 0.9f, 0.9f, 0.6f, Peril.None,   0.2f, 1, 1.4f, 3f,   0f),
            new("down_strike", "Down-strike",     0.75f, 0.18f, 0.90f, 1.6f, 1.6f, 1.4f, Peril.Thrust, 0.0f, 0, 1.8f, 2f,   4f),
            new("knee_kick",   "Knee kick",       0.30f, 0.12f, 0.70f, -0.6f,0.5f, 1.0f, Peril.None,   0.0f, 0, 0f,   0.6f, 1.5f),
        },
        [Tribe.Rimeback] = new FoeMove[]
        {
            new("swipe",        "Swipe",          0f,    0f,    0f,    0.0f, 1.1f, 1.3f, Peril.None,   0.2f, 1, 0f,   3f,   0f),
            new("rear_slam",    "Rear slam",      1.10f, 0.25f, 1.20f, 0.5f, 1.9f, 2.0f, Peril.Thrust, 0.3f, 0, 0f,   1.5f, 5f),
            new("spine_rattle", "Spine rattle",   0.90f, 0.30f, 1.00f, 1.0f, 1.2f, 2.2f, Peril.Sweep,  0.0f, 0, 0f,   0.4f, 6f),
        },
        [Tribe.Brinejaw] = new FoeMove[]
        {
            new("snap",        "Snap",            0f,    0f,    0f,    0.0f, 1.0f, 0.7f, Peril.None,  0.4f, 1, 0f,   3f,   0f),
            new("unhinge",     "Unhinged bite",   0.80f, 0.22f, 0.90f, 0.8f, 1.3f, -1.0f,Peril.Grab,  2.2f, 0, 1.2f, 1.8f, 5f),
            new("tail_lash",   "Tail lash",       0.60f, 0.18f, 0.80f, 0.6f, 1.1f, 1.8f, Peril.Sweep, 0.0f, 0, 0f,   1.2f, 4.5f),
        },
    };

    /// <summary>Health scale per tribe (on the "beast" body).</summary>
    public static float HealthScale(Tribe t) => t switch
    {
        Tribe.Hollowhorn => Constants.HollowhornHealth, Tribe.Stiltwing => Constants.StiltwingHealth,
        Tribe.Rimeback => Constants.RimebackHealth, Tribe.Brinejaw => Constants.BrinejawHealth, _ => 1f,
    };

    public static Tribe Of(string tag) => tag switch
    {
        "eco:beast_hollowhorn" or "beast_hollowhorn" => Tribe.Hollowhorn,
        "eco:beast_stiltwing" or "beast_stiltwing" => Tribe.Stiltwing,
        "eco:beast_rimeback" or "beast_rimeback" => Tribe.Rimeback,
        "eco:beast_brinejaw" or "beast_brinejaw" => Tribe.Brinejaw,
        _ => Tribe.None,
    };

    /// <summary>Each fighting foe's counter in one line, for the move list and tests: no two foes share one.</summary>
    public static readonly Dictionary<string, string> Counters = new()
    {
        ["cultist"] = "Parry the glint: a parried Cultist reels wide open.",
        ["skirler"] = "Fight under a roof: the flock can't rake or dive at you there.",
        ["binder"] = "Break the hold first; the sting binds and burns.",
        ["beast:hollowhorn"] = "Sidestep the charge: its horns stick fast. Hoarfrost trips it.",
        ["beast:stiltwing"] = "Close in under the legs. Thrum buckles it.",
        ["beast:rimeback"] = "Get behind it, but leave when the antlers rattle. Pyre melts its frost.",
        ["beast:brinejaw"] = "Draw it up the beach until it dries, and never wet it. Volt drops it.",
    };
}

/// <summary>A Beast tribe's fight rules on one foe (a child node, like EnemyRole).</summary>
public partial class BeastTribe : Node
{
    public Tribe Tribe { get; private set; }
    EnemyAI _e;
    public int Trips { get; private set; }
    public int Stuck { get; private set; }
    public int Buckles { get; private set; }
    public int Melts { get; private set; }
    public int Shocks { get; private set; }
    public int UnderHits { get; private set; }
    public int BackHits { get; private set; }
    public int FrontDeflects { get; private set; }
    public int Rattles { get; private set; }
    /// <summary>Brinejaw: seconds since it was last wet.</summary>
    public float DryT { get; private set; }
    /// <summary>Rimeback: seconds the target has stood behind it.</summary>
    public float BehindT { get; private set; }
    public float MeltedT { get; private set; }
    AiState _was;
    string _wasMove = "";
    bool _chargeHit;

    /// <summary>Tell sounds (the visual brief): the hoof drag, the beak clack, the antler rattle, the jaw hiss.</summary>
    public static readonly Dictionary<string, string> TellSounds = new()
    {
        ["drag_charge"] = "hollowhorn_hoof_drag", ["down_strike"] = "stiltwing_beak_clack",
        ["spine_rattle"] = "rimeback_antler_rattle", ["unhinge"] = "brinejaw_jaw_hiss",
    };

    public static BeastTribe Of(EnemyAI e) => e?.GetNodeOrNull<BeastTribe>("BeastTribe");

    public static BeastTribe AttachFor(EnemyAI e)
    {
        if (e?.Def == null || e.Def.Id != "beast") return null;
        var t = BeastKits.Of(e.Tag);
        if (t == Tribe.None) return null;
        var n = new BeastTribe { Name = "BeastTribe", Tribe = t, _e = e };
        e.AddChild(n);
        n.Hook();
        return n;
    }

    void Hook()
    {
        var kit = BeastKits.Table[Tribe];
        _e.KitOverride = () => kit;
        float hs = BeastKits.HealthScale(Tribe);
        if (hs != 1f) _e.Health.Rescale(_e.Health.MaxHealth * hs);
        var prevSrc = _e.Health.SourceMultiplier;
        _e.Health.SourceMultiplier = src => (prevSrc?.Invoke(src) ?? 1f) * SourceMult(src);
        var prevIn = _e.Health.IncomingMultiplier;
        _e.Health.IncomingMultiplier = () => (prevIn?.Invoke() ?? 1f) * WeakMult();
        _e.Host.OnStatusChanged += OnStatus;
        switch (Tribe)
        {
            case Tribe.Hollowhorn:
                _e.MoveRecoverScale = m => m?.Id == "drag_charge" && !_chargeHit ? Constants.HollowhornStuckRecover : 1f;
                break;
            case Tribe.Stiltwing:
                _e.MoveWeight = m => m.Id == "knee_kick" && Dist() > Constants.StiltwingUnderRange + 0.3f ? 0f : 1f;
                break;
            case Tribe.Rimeback:
                _e.TurnMult = Constants.RimebackTurnMult;
                _e.Health.SetResistance(Remiris.Characters.DamageKind.Cold, 0f);
                _e.MoveWeight = m => m.Id == "spine_rattle" ? (BehindT >= Constants.RimebackRattleAfter ? 12f : 0f) : 1f;
                break;
            case Tribe.Brinejaw:
                _e.Host.SetTimed(StatusIds.Wet, 1, 8f);   // fresh from the sea
                _e.MoveRecoverScale = _ => Mathf.Lerp(1f, Constants.BrinejawDryRecover, Dryness);
                break;
        }
    }

    float Dist()
    {
        if (_e.Target?.Body is not Node3D b || !IsInstanceValid(b)) return 99f;
        var v = b.GlobalPosition - _e.GlobalPosition; v.Y = 0f; return v.Length();
    }

    /// <summary>+1 in front, -1 behind, 0 to the side.</summary>
    int SideOf(Node src)
    {
        if (src is not Node3D n || !IsInstanceValid(n)) return 0;
        var to = n.GlobalPosition - _e.GlobalPosition; to.Y = 0f;
        if (to.LengthSquared() < 0.01f) return 0;
        float dot = _e.Forward.Dot(to.Normalized());
        return dot >= 0.45f ? 1 : dot <= -0.35f ? -1 : 0;
    }

    /// <summary>0 wet to 1 bone dry.</summary>
    public float Dryness => Tribe == Tribe.Brinejaw ? Mathf.Clamp(DryT / Constants.BrinejawDrySeconds, 0f, 1f) : 0f;

    float SourceMult(Node src)
    {
        switch (Tribe)
        {
            case Tribe.Stiltwing:
                if (src is Node3D n && IsInstanceValid(n))
                {
                    var v = n.GlobalPosition - _e.GlobalPosition; v.Y = 0f;
                    if (v.Length() <= Constants.StiltwingUnderRange) { UnderHits++; return Constants.StiltwingUnderMult; }
                }
                return 1f;
            case Tribe.Rimeback:
                int side = SideOf(src);
                if (side == -1) { BackHits++; return Constants.RimebackBackMult; }
                if (side == 1 && MeltedT <= 0f) { FrontDeflects++; return Constants.RimebackFrostFront; }
                return 1f;
            default: return 1f;
        }
    }

    /// <summary>12/30: a Rimeback's frosted front shrugs blows off: they hurt a little and never stop it. Its back, its
    /// flanks and a melted front stop it like any other foe.</summary>
    public bool FrostHolds(Node3D src)
    {
        if (Tribe != Tribe.Rimeback || MeltedT > 0f || SideOf(src) != 1) return false;
        if (_frostSaidT <= 0f) { _frostSaidT = 4f; Popup("FROST HOLDS", Polarity.Kinetic); }
        return true;
    }
    float _frostSaidT;

    float WeakMult() => Tribe switch
    {
        Tribe.Hollowhorn => _e.Host.Has(StatusIds.Chilled) || _e.Host.Has(StatusIds.Frozen) ? Constants.TribeWeakMult : 1f,
        Tribe.Stiltwing => _e.Host.Has(StatusIds.Detuned) ? Constants.TribeWeakMult : 1f,
        Tribe.Rimeback => MeltedT > 0f ? Constants.TribeWeakMult : 1f,
        Tribe.Brinejaw => _e.Host.Has(StatusIds.Charged) || _e.Host.Has(StatusIds.Stunned) ? Constants.TribeWeakMult : 1f,
        _ => 1f,
    };

    void OnStatus(StatusHost h, string id, bool added)
    {
        if (_e.State == AiState.Dead) return;
        if (Tribe == Tribe.Rimeback && added && (id == StatusIds.Chilled || id == StatusIds.Frozen)) { CallDeferred(MethodName.Strip, id); return; }   // the frost is its own
        if (!added) return;
        if (Tribe == Tribe.Stiltwing && id == StatusIds.Detuned)
        { Buckles++; Clip("buckle"); Popup("BUCKLES", Polarity.Resonant); _e.StunFor(Constants.StiltwingBuckleStun); }
        else if (Tribe == Tribe.Rimeback && (id == StatusIds.Heated || id == StatusIds.Burn || id == StatusIds.Smolder))
        { if (MeltedT <= 0f) { Melts++; Popup("FROST MELTS", Polarity.Thermal); } MeltedT = Constants.RimebackMeltSeconds; }
        else if (Tribe == Tribe.Brinejaw && id == StatusIds.Charged)
        { Shocks++; Popup("SHOCKED", Polarity.Electrostatic); _e.StunFor(Constants.BrinejawShockStun); }
        else if (Tribe == Tribe.Brinejaw && id == StatusIds.Wet) DryT = 0f;
    }

    void Strip(string id) { if (IsInstanceValid(_e) && _e.Host.Has(id)) _e.Host.Remove(id); }

    void Popup(string text, Polarity p)
    {
        if (!IsInsideTree()) return;
        var world = GetTree().CurrentScene ?? _e.GetParent();
        Remiris.Feedback.DamageNumber.SpawnText(world, _e.GlobalPosition + Vector3.Up * (_e.Def.Height + 1.2f), text, PolarityVisuals.Color(p));
    }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        if (_e == null || !IsInstanceValid(_e) || _e.State == AiState.Dead) return;
        if (_frostSaidT > 0f) _frostSaidT -= d;
        var s = _e.State; string mv = _e.CurMove?.Id ?? "";
        var look = Look;
        if (look != _initLook) { _initLook = look; if (look != null) Remiris.Art.BeastLook.Init(look); _shownMelt = false; _dryShown = false; }
        if (s == AiState.Windup && _was != AiState.Windup && mv is "knee_kick" or "spine_rattle" or "tail_lash")
            Clip(mv switch { "knee_kick" => "kick", "spine_rattle" => "rattle", _ => "tail_lash" });   // the body's own move over the generic windup
        if (s == AiState.Windup && _was != AiState.Windup && TellSounds.TryGetValue(mv, out var cue))
            Remiris.Audio.AudioHooks.Play(cue, _e.GlobalPosition);   // each tribe's own tell under the perilous horn
        switch (Tribe)
        {
            case Tribe.Hollowhorn:
                if (s == AiState.Strike && _was == AiState.Windup && mv == "drag_charge")
                {
                    _chargeHit = false;
                    if (_e.Host.Has(StatusIds.Chilled) || _e.Host.Has(StatusIds.Frozen)) { Trips++; Clip("trip"); Popup("TRIPS", Polarity.Kinetic); _e.StunFor(Constants.HollowhornTripStun); }
                }
                if (s == AiState.Recover && _was == AiState.Strike && _wasMove == "drag_charge" && !_chargeHit) { Stuck++; Clip("stuck"); Popup("HORNS STUCK", Polarity.Kinetic); }
                break;
            case Tribe.Rimeback:
                if (MeltedT > 0f) MeltedT -= d;
                if (look != null && (MeltedT > 0f) != _shownMelt) { _shownMelt = MeltedT > 0f; Remiris.Art.BeastLook.Melt(look, _shownMelt); }
                bool behind = _e.Target?.Body is Node3D tb && IsInstanceValid(tb) && SideOf(tb) == -1 && Dist() <= 4f;
                BehindT = behind ? BehindT + d : Mathf.Max(0f, BehindT - d * 2f);
                if (s == AiState.Windup && _was != AiState.Windup && mv == "spine_rattle") Rattles++;
                if (s == AiState.Recover && _was == AiState.Strike && _wasMove == "spine_rattle") BehindT = 0f;
                break;
            case Tribe.Brinejaw:
                if (_e.Host.Has(StatusIds.Wet)) DryT = 0f; else DryT += d;
                _e.TribeSpeed = Mathf.Lerp(Constants.BrinejawWetSpeed, Constants.BrinejawDrySpeed, Dryness);
                if (look != null) Remiris.Art.BeastLook.SetDry(look, Dryness);
                bool dry = Dryness >= Constants.BrinejawDryClipAt;
                if (dry && !_dryShown && s is AiState.Idle or AiState.Patrol or AiState.Circle or AiState.Search) Clip("dry");
                if (dry != _dryShown && (!dry || s is AiState.Idle or AiState.Patrol or AiState.Circle or AiState.Search)) _dryShown = dry;
                break;
        }
        _was = s; _wasMove = mv;
    }

    /// <summary>The body the visuals swap hangs under the foe (CombatAnim.Hook names it Look); null on the stand-in.</summary>
    public Node3D Look => _e.GetNodeOrNull<Node3D>("Look");
    Node3D _initLook; bool _shownMelt, _dryShown;
    /// <summary>Clips sent to the body (tests); the last one by name.</summary>
    public int ClipsSent { get; private set; }
    public string LastClip { get; private set; } = "";

    /// <summary>Plays one of the art thread's extra tribe clips (Art/BeastLook) after the generic driver has had its say this frame.</summary>
    void Clip(string move, float speed = 1f)
    {
        ClipsSent++; LastClip = move;
        var look = Look;
        if (look == null) return;
        string fam = "beast_" + Tribe.ToString().ToLowerInvariant();
        Callable.From(() => { if (IsInstanceValid(look)) Remiris.Art.BeastLook.Play(look, fam, move, speed); }).CallDeferred();
    }

    /// <summary>Tests: set how long the Brinejaw has been out of water.</summary>
    public void DebugDry(float seconds) => DryT = seconds;

    /// <summary>Hollowhorn: the charge connected (no stuck horns).</summary>
    public void ChargeLanded() => _chargeHit = true;

    public override void _Ready()
    {
        if (Tribe == Tribe.Hollowhorn)
            _e.OnMoveHit += (foe, m, target, hurt) => { if (m.Id == "drag_charge") ChargeLanded(); };
    }
}
