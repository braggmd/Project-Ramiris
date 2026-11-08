using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.World;

namespace Remiris.Field;

public partial class PolarityCaster
{
    public float LastImpactDamage { get; private set; }
    public int LastBurned { get; private set; }
    public float LastPullRadius { get; private set; }
    public int LastDrawPulled { get; private set; }
    public int LastDrawBlasted { get; private set; }
    public RigidBody3D DrawHeld => _hold != null && GodotObject.IsInstanceValid(_hold) ? _hold : null;

    DrawTug _tug;
    DrawSingularity _field;
    RigidBody3D _hold;
    float _holdLeft, _holdGravity;
    Vector3 _holdAt;

    internal void NoteDrawField(int pulled, int blasted, float blastRadius)
    {
        LastDrawPulled = pulled;
        LastDrawBlasted = blasted;
        LastComboRadius = blastRadius;
    }

    /// <summary>Drop a lift and stop a pull or blast that is still running.</summary>
    public void ReleaseDrawPull()
    {
        DropDrawHold();
        if (_tug != null && GodotObject.IsInstanceValid(_tug)) _tug.QueueFree();
        if (_field != null && GodotObject.IsInstanceValid(_field)) _field.QueueFree();
        _tug = null;
        _field = null;
    }

    void TickDrawHold(float d)
    {
        if (_tug != null && !GodotObject.IsInstanceValid(_tug)) _tug = null;
        if (_field != null && !GodotObject.IsInstanceValid(_field)) _field = null;
        if (_hold == null) return;
        if (!GodotObject.IsInstanceValid(_hold)) { _hold = null; return; }
        _holdLeft -= d;
        bool dead = _owner != null && HealthComponent.FindOn(_owner) is { IsDead: true };
        if (_holdLeft <= 0f || dead) { DropDrawHold(); return; }
        PinHold();
    }

    void DropDrawHold()
    {
        if (_hold != null && GodotObject.IsInstanceValid(_hold))
        {
            _hold.GravityScale = _holdGravity;
            _hold.Sleeping = false;
        }
        _hold = null;
        _holdLeft = 0f;
    }

    void PinHold()
    {
        _hold.GravityScale = 0f;
        _hold.Sleeping = false;
        _hold.LinearVelocity = Vector3.Zero;
        _hold.AngularVelocity = Vector3.Zero;
        _hold.GlobalPosition = _holdAt;
    }

    float PyreImpactAmount(float charge)
    {
        float a = LiveTuning.Get("pyre.impact_min", Constants.PyreImpactMin);
        float b = LiveTuning.Get("pyre.impact_max", Constants.PyreImpactMax);
        return Mathf.Lerp(a, b, Mathf.Clamp(charge, 0f, 1f));
    }

    /// <summary>Immediate hit damage. Burn damage stays on the burn tick and is not added here.</summary>
    float ApplyPyreImpact(Ctx c)
    {
        LastImpactDamage = 0f;
        if (c.Collider is not Node n || n == _owner) return 0f;
        var host = c.Host;
        if (host != null && host.IsAlly) return 0f;
        var hp = host != null ? HealthComponent.FindOn(host.Body) : HealthComponent.FindOn(n);
        if (hp == null || hp.IsDead) return 0f;
        float dmg = PyreImpactAmount(c.Charge);
        hp.Damage(dmg, _owner);
        LastImpactDamage = dmg;
        return dmg;
    }

    void OwnDual(CastMap.Effect effect, Ctx c, HandState held)
    {
        if (effect == CastMap.Effect.PyreBurst) { PyreBurst(c); return; }
        if (effect == CastMap.Effect.PyreMassive) { PyreMassive(c); return; }
        if (effect == CastMap.Effect.DrawField) { StartDrawField(c); return; }
        if (effect == CastMap.Effect.DrawHeavyLift) { BeginLift(c, strong: true); return; }
        if (effect == CastMap.Effect.AquaHeal) { ApplyAquaHeal(c.Charge); return; }
        if (effect == CastMap.Effect.AquaWall) { PlaceAquaWall(c); return; }
        held.Effect = false;
        LastCastNote = "unhandled dual";
    }

    void PyreBurst(Ctx c)
    {
        float radius = LiveTuning.Get("pyre.burst_radius", Constants.PyreBurstRadius);
        LastComboRadius = radius;
        LastBurned = 0;
        float hit = ApplyPyreImpact(c);
        var at = c.End;
        foreach (var host in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(host) || !host.IsInsideTree() || host.Body == null || host.Body == _owner) continue;
            if (!host.Profile.Flammable || host.Has(StatusIds.Charred)) continue;
            if (host.Body.GlobalPosition.DistanceTo(at) > radius + 0.6f) continue;
            for (int i = 0; i < 6 && !host.Has(StatusIds.Burn); i++) host.Apply(StatusIds.HeatWrite);
            if (host.Has(StatusIds.Burn)) LastBurned++;
        }
        if (c.Hit) DryMud(at, radius);
        var col = PolarityVisuals.Color(Polarity.Thermal);
        PolarityFx.Burst(World, at, Polarity.Thermal, false, 1.4f);
        var ring = PolarityFx.Ring(World, at, col, radius, 0.55f);
        ring.RotationDegrees = new Vector3(90, 0, 0);
        Say($"PYRE FIREBALL r {radius:0.0} m: hit {hit:0}, {LastBurned} burned (cost {c.Cost:0.0})");
    }

    void PyreMassive(Ctx c)
    {
        float radius = LiveTuning.Get("pyre.massive_radius", Constants.PyreMassiveRadius);
        LastComboRadius = radius;
        LastBurned = 0;
        float hit = ApplyPyreImpact(c);
        var at = c.End;
        foreach (var host in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(host) || !host.IsInsideTree() || host.Body == null || host.Body == _owner) continue;
            if (!host.Profile.Flammable || host.Has(StatusIds.Charred)) continue;
            if (host.Body.GlobalPosition.DistanceTo(at) > radius + 0.6f) continue;
            for (int i = 0; i < 6 && !host.Has(StatusIds.Burn); i++) host.Apply(StatusIds.HeatWrite);
            if (host.Has(StatusIds.Burn)) LastBurned++;
        }
        float dmg = Mathf.Lerp(LiveTuning.ExplosionDamageMin, LiveTuning.ExplosionDamageMax, Mathf.Clamp(c.Charge, 0f, 1f));
        float push = Mathf.Lerp(LiveTuning.ExplosionPushMin, LiveTuning.ExplosionPushMax, Mathf.Clamp(c.Charge, 0f, 1f));
        Blast(at, radius, push, dmg, heat: false);
        if (c.Hit) DryMud(at, radius);
        PolarityFx.Burst(World, at, Polarity.Thermal, false, 2.4f);
        var ring = PolarityFx.Ring(World, at, PolarityVisuals.Color(Polarity.Thermal), radius, 0.7f);
        ring.RotationDegrees = new Vector3(90, 0, 0);
        Say($"PYRE MASSIVE FIREBALL r {radius:0.0} m: hit {hit:0}, {LastBurned} burned (cost {c.Cost:0.0})");
    }

    void AquaCloseHeal(HandState h, float charge)
    {
        var c = Aim(charge, LiveTuning.Get("aqua.heal_reach", Constants.AquaHealReach));
        if (!Spend(Polarity.Aqua, charge)) return;
        c.Cost = LastCost;
        CastsFired++;
        CastsByPolarity[Polarity.Aqua]++;
        LastCost = c.Cost;
        LastHand = h.Hand;
        LastTarget = c.Collider as Node3D;
        ApplyAquaHeal(charge);
    }

    void ApplyAquaHeal(float charge)
    {
        float amt = Mathf.Lerp(LiveTuning.Get("aqua.heal_min", Constants.AquaHealMin), LiveTuning.Get("aqua.heal_max", Constants.AquaHealMax), Mathf.Clamp(charge, 0f, 1f));
        float reach = LiveTuning.Get("aqua.heal_reach", Constants.AquaHealReach);
        LastHealAmount = HealthComponent.FindOn(_owner)?.Heal(amt) ?? 0f;
        LastHealed.Clear();
        Node3D best = null;
        float bestD = reach;
        foreach (var n in _owner.GetTree().GetNodesInGroup("ally"))
        {
            if (n == _owner || n is not Node3D a || !a.IsInsideTree()) continue;
            float d = new Vector3(a.GlobalPosition.X - _owner.GlobalPosition.X, 0f, a.GlobalPosition.Z - _owner.GlobalPosition.Z).Length();
            if (d > bestD) continue;
            var hp = HealthComponent.FindOn(a);
            if (hp == null || hp.IsDead) continue;
            best = a;
            bestD = d;
        }
        if (best != null)
        {
            float got = HealthComponent.FindOn(best).Heal(amt);
            LastHealed[best] = got;
        }
        Say($"CLOSE HEAL {amt:0} within {reach:0.0} m: you +{LastHealAmount:0}" + (best != null ? $", {best.Name} +{LastHealed[best]:0}" : ", no one close") + $" (cost {LastCost:0.0})");
    }

    void PlaceAquaWall(Ctx c)
    {
        var dir = new Vector3(c.Dir.X, 0f, c.Dir.Z);
        if (dir.LengthSquared() < 0.0001f) dir = -_owner.GlobalBasis.Z;
        var wall = AquaWall.Place((Node3D)World, _owner, dir);
        LastComboRadius = wall.GlobalPosition.DistanceTo(_owner.GlobalPosition);
        Say($"WATER WALL {wall.Width:0.0} m wide, {LiveTuning.Get("aqua.wall_distance", Constants.AquaWallDistance):0.0} m ahead, for {wall.Life:0.0}s (cost {c.Cost:0.0})");
    }

    void DrawPull(HandState h, float charge)
    {
        var c = Aim(charge, RangeOf(Polarity.Gravitational));
        if (!Spend(Polarity.Gravitational, charge)) return;
        c.Cost = LastCost;
        CastsFired++;
        CastsByPolarity[Polarity.Gravitational]++;
        LastCost = c.Cost;
        LastHand = h.Hand;
        LastTarget = c.Collider as Node3D;
        LastHitPoint = c.End;
        LastZone = null;
        ReleaseDrawPull();
        if (c.Collider is Conduit cd)
        {
            cd.Weld();
            PolarityFx.Burst(World, c.End, Polarity.Gravitational, false, 0.7f);
            Say($"Gravity on the conduit: welded - bound, quiet (cost {c.Cost:0.0})");
            return;
        }
        float reach = LiveTuning.GravRadius * Potency(charge);
        float life = LiveTuning.GravDuration * Potency(charge);
        LastPullRadius = reach;
        if (_tug != null && GodotObject.IsInstanceValid(_tug)) _tug.QueueFree();
        _tug = new DrawTug
        {
            PullRadius = reach,
            Life = life,
            Charge = charge,
            OwnerBody = _owner,
            TopLevel = true,
        };
        _tug.Position = c.End + c.Normal * 0.4f;
        World.AddChild(_tug);
        TakeNearbyRock(c.End);
        Say($"DRAW LIGHT PULL r {reach:0.0} m for {life:0.0}s: light objects and actors (cost {c.Cost:0.0})");
    }

    void DrawLift(HandState h, bool strong, float charge)
    {
        var c = Aim(charge, RangeOf(Polarity.Gravitational));
        if (!Spend(Polarity.Gravitational, charge)) return;
        c.Cost = LastCost;
        CastsFired++;
        CastsByPolarity[Polarity.Gravitational]++;
        LastCost = c.Cost;
        LastHand = h.Hand;
        LastTarget = c.Collider as Node3D;
        LastHitPoint = c.End;
        BeginLift(c, strong);
    }

    void BeginLift(Ctx c, bool strong)
    {
        DropDrawHold();
        if (c.Collider is not RigidBody3D rb)
        {
            Say(strong ? $"DRAW HEAVY LIFT finds nothing it can hold at {c.Name}" : $"DRAW LIFT finds nothing it can hold at {c.Name}");
            return;
        }
        bool ok = strong ? DrawRules.CanLiftStrong(rb, _owner) : DrawRules.CanLiftLight(rb, _owner);
        if (!ok)
        {
            Say(DrawRules.IsActor(rb)
                ? $"DRAW LIFT refuses {rb.Name}: actors are not a light lift (cost {c.Cost:0.0})"
                : $"DRAW LIFT refuses {rb.Name}: not a lightweight object (cost {c.Cost:0.0})");
            return;
        }
        _holdGravity = rb.GravityScale;
        _hold = rb;
        _holdLeft = LiveTuning.Get("draw.hold_seconds", Constants.GravDuration);
        _holdAt = c.End + Vector3.Up * 1.1f;
        PinHold();
        Say(strong
            ? $"DRAW HEAVY LIFT holds {rb.Name} ({rb.Mass:0} kg) for {_holdLeft:0.0}s (cost {c.Cost:0.0})"
            : $"DRAW LIFT holds {rb.Name} ({rb.Mass:0} kg) for {_holdLeft:0.0}s (cost {c.Cost:0.0})");
    }

    void StartDrawField(Ctx c)
    {
        ReleaseDrawPull();
        float pull = DrawRules.PullRadius;
        float blast = DrawRules.BlastRadius;
        float time = LiveTuning.Get("draw.pull_time", Constants.CollapsePhaseMax);
        float push = Mathf.Lerp(LiveTuning.BlastPushMin, LiveTuning.BlastPushMax, Mathf.Clamp(c.Charge, 0f, 1f));
        float dmg = Mathf.Lerp(LiveTuning.BlastDamageMin, LiveTuning.BlastDamageMax, Mathf.Clamp(c.Charge, 0f, 1f));
        LastDrawPulled = 0;
        LastDrawBlasted = 0;
        LastComboRadius = blast;
        _field = new DrawSingularity
        {
            PullRadius = pull,
            BlastRadius = blast,
            PullTime = time,
            Push = push,
            Damage = dmg,
            OwnerBody = _owner,
            Caster = this,
            TopLevel = true,
        };
        _field.Position = c.End + Vector3.Up * 0.4f;
        World.AddChild(_field);
        Say($"DRAW FIELD pull {pull:0.0} m then blast {blast:0.0} m (cost {c.Cost:0.0})");
    }

    void TakeNearbyRock(Vector3 at)
    {
        if (_owner is not PlayerController pc) return;
        var rock = RockPickup.Nearest(pc.GlobalPosition, StealthTuning.RockPickupRadius)
                   ?? RockPickup.Nearest(at, StealthTuning.RockPickupRadius);
        if (rock != null) pc.TryTakeRock(rock);
    }
}
