using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Field;
using Remiris.Player;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.AI;

/// <summary>v9 powers pass, step 3: a foe that casts one power at the player. Every cast is announced: the power's own
/// shape grows over the caster's head and a ring is drawn on the ground where it will land, filling up as the cast
/// winds up. Leave the ring, roll through it, or stop the cast: staggering, stunning or freezing the caster breaks it.
/// What a landed cast does to the player lives in Player/PlayerAfflictions.cs.
/// Where each power lands:
///   Pyre, Hoarfrost, Volt, Dawnlight  on the spot the player stood when the cast began
///   Thrum, Draw, Aqua                 around the caster (Aqua also heals the caster's allies in the ring)
/// PROTOTYPE [GUESS] numbers in Constants.</summary>
public partial class EnemyCaster : Node
{
    public Polarity Power = Polarity.Thermal;
    public float Strength = 1f;
    public bool Casting { get; private set; }
    public float WindupLeft { get; private set; }
    public float Windup { get; private set; }
    public Vector3 Mark { get; private set; }
    public float Radius { get; private set; }
    public int Casts { get; private set; }
    public int Fired { get; private set; }
    public int Interrupted { get; private set; }
    public int Landed { get; private set; }
    public int Healed { get; private set; }
    public float Cooldown;
    /// <summary>Tests: no casts start on their own.</summary>
    public bool Manual;
    /// <summary>Dev pictures: hold the windup at this share (0..1) and never fire.</summary>
    public float? DebugHoldAt;
    public static readonly List<EnemyCaster> All = new();

    EnemyAI _e; bool _rank;
    /// <summary>It stands still while it casts (rank-and-file casters only; a priest walks and casts).</summary>
    public bool Rooted => _rank && Casting;
    Node3D _ring, _fill, _orb;

    public static bool AroundCaster(Polarity p) => p is Polarity.Resonant or Polarity.Gravitational or Polarity.Aqua;

    public static float RadiusFor(Polarity p) => p switch
    {
        Polarity.Gravitational => Constants.FoeDrawRadius,
        Polarity.Resonant => Constants.FoeThrumRadius,
        Polarity.Aqua => Constants.FoeAquaRadius,
        Polarity.Luminous => Constants.FoeCastRadius * 1.3f,
        _ => Constants.FoeCastRadius,
    };

    public static EnemyCaster Attach(EnemyAI e, Polarity power, float strength = 1f)
    {
        var have = e.GetNodeOrNull<EnemyCaster>("EnemyCaster");
        if (have != null) { have.Power = power; have.Strength = strength; return have; }
        var c = new EnemyCaster { Name = "EnemyCaster", Power = power, Strength = strength, _e = e, Cooldown = Constants.FoeCastFirstDelay };
        e.AddChild(c);
        return c;
    }

    /// <summary>12/30: a rank-and-file caster from an encounter file ("casts"). The nth of its group waits a beat longer, so
    /// their rings come one after another.</summary>
    public static EnemyCaster AttachRank(EnemyAI e, string power, int nth)
    {
        if (power.Length == 0 || !Elements.TryParse(power, out var pol)) return null;
        var c = Attach(e, pol, Constants.FoeAdeptStrength);
        c._rank = true; e.StandOff = Constants.FoeRankCastStandOff;
        c.Cooldown = Constants.FoeRankCastFirst + nth * Constants.FoeRankCastGap;
        return c;
    }

    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree() { All.Remove(this); DropVisuals(); }

    PlayerController Player => Remiris.Coop.PlayableRoster.NearestPlayer(GetTree(), _e != null && GodotObject.IsInstanceValid(_e) ? _e.GlobalPosition : Vector3.Zero);   // C1: the nearer player

    bool Broken => _e.State is AiState.Staggered or AiState.Stunned or AiState.Dead || _e.Host.Has(StatusIds.Frozen) || _e.Host.IsStunned;

    public bool CanCast()
    {
        var p = Player;
        if (p == null || p.Health.IsDead || p.CutsceneLock || _e.Health.IsDead || Broken || _e.FleeingNow) return false;   // a withdrawing priest does not stop to cast
        if (_e.State is not (AiState.Chase or AiState.Circle or AiState.Approach or AiState.Recover)) return false;
        float dist = _e.GlobalPosition.DistanceTo(p.GlobalPosition);
        return AroundCaster(Power) ? dist <= RadiusFor(Power) * 1.5f : dist >= Constants.FoeCastMinRange && dist <= Constants.FoeCastMaxRange;
    }

    public override void _PhysicsProcess(double delta) { long fc = Remiris.Playtest.FrameCost.Begin(); Timed_PhysicsProcess(delta); Remiris.Playtest.FrameCost.End(Remiris.Playtest.FrameCost.Ai, fc); }   // v9 perf pass: per-system meter
    void Timed_PhysicsProcess(double delta)
    {
        if (_e == null || !IsInstanceValid(_e)) return;
        float d = (float)delta;
        if (_e.Health.IsDead) { if (Casting) Cancel(false); return; }
        if (!Casting)
        {
            if (Manual) return;
            Cooldown -= d;
            if (Cooldown <= 0f && CanCast()) Begin();
            return;
        }
        if (Broken) { Cancel(true); return; }
        WindupLeft -= d;
        if (DebugHoldAt is { } hold) WindupLeft = Windup * (1f - hold);
        float k = 1f - Mathf.Clamp(WindupLeft / Windup, 0f, 1f);
        if (_fill != null) _fill.Scale = new Vector3(k, 1f, k);
        if (_orb != null) { _orb.Scale = Vector3.One * Mathf.Lerp(1.2f, 3.6f, k); _orb.Rotation = new Vector3(0f, (float)Time.GetTicksMsec() * 0.004f, 0f); }
        if (AroundCaster(Power) && _ring != null) _ring.GlobalPosition = Ground(_e.GlobalPosition);
        if (WindupLeft <= 0f) Fire();
    }

    static Vector3 Ground(Vector3 p) => new(p.X, p.Y + 0.06f, p.Z);

    /// <summary>Start a cast now (also used by tests).</summary>
    public void Begin()
    {
        var p = Player;
        if (p == null || Casting) return;
        Casting = true; Casts++;
        Windup = WindupLeft = Constants.FoeCastWindup * (Strength < 1f ? 1.15f : 1f) * Remiris.Core.CombatAssists.LeadMult;
        Radius = RadiusFor(Power);
        Mark = AroundCaster(Power) ? _e.GlobalPosition : p.GlobalPosition;
        var world = GetTree().CurrentScene ?? _e.GetParent();
        var col = PolarityVisuals.Color(Power);
        _ring = new Node3D { TopLevel = true, Name = "FoeCastRing" };
        world.AddChild(_ring);
        _ring.GlobalPosition = Ground(Mark);
        _ring.AddChild(new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = Radius - 0.08f, OuterRadius = Radius, Rings = 48, RingSegments = 6 },
            MaterialOverride = PolarityFx.Glow(col, 2.2f, 0.95f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        _fill = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = Radius, BottomRadius = Radius, Height = 0.02f, RadialSegments = 40, Rings = 1 },
            MaterialOverride = PolarityFx.Glow(col, 1.2f, 0.28f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Scale = new Vector3(0.01f, 1f, 0.01f),
        };
        _ring.AddChild(_fill);
        _orb = PowerLook.Hand(Power);
        _e.AddChild(_orb);
        _orb.Position = new Vector3(0f, _e.Def.Height + 0.7f, 0f);
        Remiris.Feedback.DamageNumber.SpawnText(world, _e.GlobalPosition + Vector3.Up * (_e.Def.Height + 1.6f), Elements.Name(Power).ToUpperInvariant(), col);
    }

    /// <summary>Tests: jump to the end of the windup.</summary>
    public void DebugFinish() { if (Casting) { WindupLeft = 0f; Fire(); } }

    void Cancel(bool interrupted)
    {
        Casting = false;
        Cooldown = Constants.FoeCastCooldown * 0.6f;
        DropVisuals();
        if (!interrupted) return;
        Interrupted++;
        if (_e.IsInsideTree())
            Remiris.Feedback.DamageNumber.SpawnText(GetTree().CurrentScene ?? _e.GetParent(), _e.GlobalPosition + Vector3.Up * (_e.Def.Height + 1.6f), "CAST BROKEN", PolarityVisuals.SealGold);
    }

    void DropVisuals()
    {
        if (_ring != null && IsInstanceValid(_ring)) _ring.QueueFree();
        if (_orb != null && IsInstanceValid(_orb)) _orb.QueueFree();
        _ring = _fill = _orb = null;
    }

    void Fire()
    {
        Casting = false; Fired++;
        Cooldown = Constants.FoeCastCooldown / Mathf.Max(0.5f, _e.BossSpeed);
        var world = GetTree().CurrentScene ?? _e.GetParent();
        var at = AroundCaster(Power) ? _e.GlobalPosition : Mark;
        DropVisuals();
        PolarityFx.Burst(world, at + Vector3.Up * 0.1f, Power, false, Mathf.Clamp(Radius / 2f, 1f, 2.2f));
        PolarityFx.Ring(world, at + Vector3.Up * 0.1f, PolarityVisuals.Color(Power), Radius, 0.5f);
        var p = Player;
        if (p != null && !p.Health.IsDead)
        {
            var flat = p.GlobalPosition - at; float dy = Mathf.Abs(flat.Y); flat.Y = 0f;
            if (flat.Length() <= Radius && dy < 3f && p.Afflictions.Hit(Power, _e, Strength)) Landed++;
        }
        if (Power != Polarity.Aqua) return;
        foreach (var ally in GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>().Where(a => IsInstanceValid(a) && !a.Health.IsDead && a.GlobalPosition.DistanceTo(at) <= Radius).ToList())
        {
            ally.Health.Heal(ally.Health.MaxHealth * Constants.FoeAquaHealShare * Strength);
            ally.Host.Remove(StatusIds.Burn);
            Healed++;
        }
    }
}
