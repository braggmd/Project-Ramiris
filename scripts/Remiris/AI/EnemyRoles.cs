using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.AI;

/// <summary>v9 enemy variety: the two hybrid lines the Cult bible lists as candidates, built on the ordinary foe brain.
///   Skirler  small, fast, weak. Brave in a flock; when the flock is cut below its nerve the rest scatter for a moment.
///   Binder   slow and heavy. It goes for the vulnerable: it seizes the companion if one is near, else the player,
///            and squeezes. Hitting the Binder hard enough breaks the hold and leaves it reeling.
/// Names and behaviour are [DRAFT - Claude] from the vault's Cult enemy bible. PROTOTYPE [GUESS] numbers in Constants.</summary>
public partial class EnemyRole : Node
{
    public enum RoleKind { Skirler, Binder }
    public RoleKind Role;
    public static readonly List<EnemyRole> All = new();

    // Skirler
    public int Flock { get; private set; } = 1;
    public bool Brave => Flock >= Constants.SkirlerFlockNerve;
    public int Scatters { get; private set; }
    public float ScatterT { get; private set; }
    bool _wasBrave;

    // Binder
    public Node3D Holding { get; private set; }
    public float HoldT { get; private set; }
    public int Holds { get; private set; }
    public int Broken { get; private set; }
    public float HoldCooldown { get; private set; }
    float _squeezeT, _hurtInHold;

    EnemyAI _e;
    Node3D _wingL, _wingR;
    float _flap;

    public static EnemyRole Of(EnemyAI e) => e?.GetNodeOrNull<EnemyRole>("EnemyRole");

    /// <summary>Called for every foe as it is set up; only the hybrid lines get a role.</summary>
    public static EnemyRole AttachFor(EnemyAI e)
    {
        RoleKind? k = e.Def.Id switch { "skirler" => RoleKind.Skirler, "binder" => RoleKind.Binder, _ => null };
        if (k == null) return null;
        var r = new EnemyRole { Name = "EnemyRole", Role = k.Value, _e = e };
        e.AddChild(r);
        e.CorruptedOverride = true;   // sludge-made: they bleed black
        r.Dress();
        return r;
    }

    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree() { All.Remove(this); Release(false); }

    static Vector3 Flat(Vector3 v) => new(v.X, 0f, v.Z);
    bool Up => _e != null && IsInstanceValid(_e) && _e.Health != null && !_e.Health.IsDead && _e.State != AiState.Dead;

    void Dress()
    {
        var dark = new StandardMaterial3D { AlbedoColor = new Color("#15121B"), Roughness = 0.6f };
        if (Role == RoleKind.Skirler)
        {
            _wingL = Wing(-1f, dark); _wingR = Wing(1f, dark);
        }
        else
        {   // long arms that hang past the knee
            foreach (float sx in new[] { -1f, 1f })
                _e.AddChild(new MeshInstance3D { Name = sx < 0 ? "ArmL" : "ArmR", Mesh = new CapsuleMesh { Radius = 0.11f, Height = 1.5f }, MaterialOverride = dark, Position = new Vector3(0.55f * sx, 0.85f, -0.15f), Rotation = new Vector3(0.25f, 0f, 0.12f * sx) });
        }
    }

    Node3D Wing(float sx, Material m)
    {
        var pivot = new Node3D { Name = sx < 0 ? "WingL" : "WingR", Position = new Vector3(0.18f * sx, 0.85f, 0f) };
        pivot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.85f, 0.03f, 0.45f) }, MaterialOverride = m, Position = new Vector3(0.45f * sx, 0f, 0f) });
        _e.AddChild(pivot);
        return pivot;
    }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        if (!Up) { Release(false); return; }
        if (Role == RoleKind.Skirler) SkirlerTick(d); else BinderTick(d);
    }

    void SkirlerTick(float d)
    {
        _flap += d * (ScatterT > 0f ? 22f : 13f);
        float a = Mathf.Sin(_flap) * 0.6f;
        if (_wingL != null) { _wingL.Rotation = new Vector3(0, 0, -a); _wingR.Rotation = new Vector3(0, 0, a); }
        Flock = All.Count(o => o.Role == RoleKind.Skirler && o.Up && Flat(o._e.GlobalPosition - _e.GlobalPosition).Length() <= Constants.SkirlerFlockRadius);
        if (_wasBrave && !Brave)
        {   // the flock just lost its nerve
            Scatters++; ScatterT = Constants.SkirlerScatterSeconds;
        }
        _wasBrave = Brave;
        if (ScatterT > 0f)
        {
            ScatterT -= d;
            var m = Morale.Of(_e);
            m.Fleeing = true; m.BrokenLeft = Mathf.Max(m.BrokenLeft, 0.25f);
        }
    }

    /// <summary>Who a Binder goes for: the companion if she is close, else the player.</summary>
    public Node3D Prey()
    {
        var c = Companion.Instance;
        if (c != null && IsInstanceValid(c) && c.Alive && Flat(c.GlobalPosition - _e.GlobalPosition).Length() <= Constants.BinderPreyRange) return c;
        return _e.Target as Node3D;
    }

    void BinderTick(float d)
    {
        HoldCooldown -= d;
        if (Holding != null)
        {
            bool gone = !IsInstanceValid(Holding) || (Holding is Companion hc && !hc.Alive) || (Holding is PlayerController hp && hp.Health.IsDead);
            HoldT -= d;
            if (gone || HoldT <= 0f) { Release(false); return; }
            _e.Pin(0.2f);
            _squeezeT -= d;
            if (_squeezeT <= 0f)
            {
                _squeezeT = Constants.BinderSqueezeEvery;
                if (Holding is Companion c) c.TakeHit(Constants.BinderSqueeze, Vector3.Zero, _e);
                else if (Holding is PlayerController p) p.TakeHit(Constants.BinderSqueeze * Constants.BinderPlayerShare, Vector3.Zero, _e);
            }
            return;
        }
        if (HoldCooldown > 0f || _e.Target == null || _e.State is AiState.Stunned or AiState.Staggered || _e.FleeingNow) return;
        var prey = Prey();
        if (prey == null || !IsInstanceValid(prey)) return;
        if (prey is PlayerController pc && (pc.CutsceneLock || pc.Health.IsDead)) return;
        if (Flat(prey.GlobalPosition - _e.GlobalPosition).Length() <= Constants.BinderReach) Seize(prey);
    }

    void Seize(Node3D prey)
    {
        Holding = prey; HoldT = Constants.BinderHoldSeconds; _squeezeT = Constants.BinderSqueezeEvery; _hurtInHold = 0f; Holds++;
        if (prey is Companion c) c.Held = true;
        else if (prey is PlayerController p) p.HoldSpeedMult = Constants.BinderPlayerSpeedMult;
        Remiris.Feedback.DamageNumber.SpawnText(_e.GetParent(), prey.GlobalPosition + Vector3.Up * 2.3f, prey is Companion ? $"{Companion.DisplayName} is held! Strike the Binder" : "Held! Strike the Binder", new Color("#E8D9C0"));
    }

    /// <summary>Damage to a Binder while it holds someone counts toward breaking the hold.</summary>
    void OnHurt(float amount)
    {
        if (Holding == null || amount <= 0f) return;
        _hurtInHold += amount;
        if (_hurtInHold >= Constants.BinderBreakDamage) Release(true);
    }

    void Release(bool broken)
    {
        if (Holding == null) return;
        if (IsInstanceValid(Holding))
        {
            if (Holding is Companion c) c.Held = false;
            else if (Holding is PlayerController p) p.HoldSpeedMult = 1f;
        }
        Holding = null; HoldT = 0f; HoldCooldown = Constants.BinderHoldCooldown;
        if (broken && Up) { Broken++; _e.StunFor(Constants.BinderReelSeconds); }
    }

    public override void _Ready()
    {
        if (Role == RoleKind.Binder && _e?.Health != null) _e.Health.OnDamaged += (amt, _) => OnHurt(amt);
    }
}
