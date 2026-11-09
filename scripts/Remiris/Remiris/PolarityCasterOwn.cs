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
        float dmg = ScalePower(PyreImpactAmount(c.Charge));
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
        if (effect == CastMap.Effect.AquaHeal) { ApplyAquaHeal(c); return; }
        if (effect == CastMap.Effect.AquaWall) { PlaceAquaWall(c); return; }
        if (effect == CastMap.Effect.FrostBurst) { StartColdWave(c); return; }
        if (effect == CastMap.Effect.DeepFreeze) { FrostMist.Spawn(World, c.End, LiveTuning.Get("hoarfrost.deep_radius", Constants.HoarfrostDeepRadius), _owner); Say($"FROST MIST r {LiveTuning.Get("hoarfrost.deep_radius", Constants.HoarfrostDeepRadius):0.0} m, aim {c.From.DistanceTo(c.End):0} m (cost {c.Cost:0.0})"); LastComboRadius = LiveTuning.Get("hoarfrost.deep_radius", Constants.HoarfrostDeepRadius); return; }
        if (effect == CastMap.Effect.VoltArc) { VoltArea(c, heavy: false); return; }
        if (effect == CastMap.Effect.VoltSurge) { VoltArea(c, heavy: true); return; }
        if (effect == CastMap.Effect.ThrumPulse) { ThrumArea(c, heavy: false); return; }
        if (effect == CastMap.Effect.ThrumShock) { ThrumArea(c, heavy: true); return; }
        held.Effect = false;
        LastCastNote = "unhandled dual";
    }

    void PyreBurst(Ctx c) => StartHeatWave(c);
    void PyreMassive(Ctx c) => StartMiniNuke(c);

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
        ApplyAquaHeal(c);
    }

    /// <summary>One recipient. The aimed ally inside reach, unless a wall crosses that line. Otherwise the caster.</summary>
    void ApplyAquaHeal(Ctx c)
    {
        float amt = Mathf.Lerp(LiveTuning.Get("aqua.heal_min", Constants.AquaHealMin), LiveTuning.Get("aqua.heal_max", Constants.AquaHealMax), Mathf.Clamp(c.Charge, 0f, 1f));
        float reach = LiveTuning.Get("aqua.heal_reach", Constants.AquaHealReach);
        LastHealed.Clear();
        LastHealAmount = 0f;
        Node3D ally = null;
        if (c.Host != null && c.Host.IsAlly && c.Host.Body != _owner)
        {
            float d = FlatDist(_owner.GlobalPosition, c.Host.Body.GlobalPosition);
            bool blocked = AquaWall.TryLine(_owner.GlobalPosition + Vector3.Up * 1.1f, c.Host.Body.GlobalPosition + Vector3.Up * 1.1f);
            if (d <= reach && !blocked) ally = c.Host.Body;
        }
        if (ally != null)
        {
            float got = HealthComponent.FindOn(ally)?.Heal(amt) ?? 0f;
            LastHealed[ally] = got;
            Say($"CLOSE HEAL {amt:0} on {ally.Name} ({reach:0.0} m aim, cost {LastCost:0.0})");
            return;
        }
        LastHealAmount = HealthComponent.FindOn(_owner)?.Heal(amt) ?? 0f;
        Say($"CLOSE HEAL {amt:0} on you (no aimed ally in {reach:0.0} m, cost {LastCost:0.0})");
    }

    static float FlatDist(Vector3 a, Vector3 b) => new Vector3(a.X - b.X, 0f, a.Z - b.Z).Length();

    void FrostArea(Ctx c, bool heavy)
    {
        float radius = LiveTuning.Get(heavy ? "hoarfrost.deep_radius" : "hoarfrost.burst_radius", heavy ? Constants.HoarfrostDeepRadius : Constants.HoarfrostBurstRadius);
        int steps = heavy ? 4 : 2;
        LastComboRadius = radius;
        int n = 0;
        foreach (var host in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(host) || host.Body == null || host.Body == _owner) continue;
            if (host.Body.GlobalPosition.DistanceTo(c.End) > radius + 0.5f) continue;
            if (!host.Organic) continue;
            host.Apply(StatusIds.StripWrite, steps);
            n++;
        }
        PolarityFx.Burst(World, c.End, Polarity.Kinetic, false, heavy ? 1.8f : 1.1f);
        var ring = PolarityFx.Ring(World, c.End, PolarityVisuals.Color(Polarity.Kinetic), radius, heavy ? 0.7f : 0.4f);
        ring.RotationDegrees = new Vector3(90, 0, 0);
        Say(heavy
            ? $"DEEP FREEZE r {radius:0.0} m on {n} (provisional, cost {c.Cost:0.0})"
            : $"FROST BURST r {radius:0.0} m on {n} (provisional, cost {c.Cost:0.0})");
    }

    void VoltArea(Ctx c, bool heavy)
    {
        float radius = LiveTuning.Get(heavy ? "volt.surge_radius" : "volt.arc_radius", heavy ? Constants.VoltSurgeRadius : Constants.VoltArcRadius);
        int cap = heavy ? 5 : 2;
        float dmg = ScalePower(LiveTuning.Get(heavy ? "volt.surge_damage" : "volt.arc_damage", heavy ? Constants.VoltSurgeDamage : Constants.VoltArcDamage));
        LastComboRadius = radius;
        LastStruck.Clear();
        var seed = c.Host;
        var list = new System.Collections.Generic.List<StatusHost>();
        if (seed != null && !seed.IsAlly && seed.Body != _owner) list.Add(seed);
        foreach (var host in StatusHost.All.ToArray())
        {
            if (list.Count >= cap) break;
            if (!GodotObject.IsInstanceValid(host) || host.Body == null || host.Body == _owner || host.IsAlly || list.Contains(host)) continue;
            if (host.Body.GlobalPosition.DistanceTo(c.End) > radius) continue;
            var hp = HealthComponent.FindOn(host.Body);
            if (hp == null || hp.IsDead) continue;
            list.Add(host);
        }
        foreach (var host in list)
        {
            HealthComponent.FindOn(host.Body)?.Damage(dmg, _owner);
            host.Apply(StatusIds.Stunned);
            LastStruck.Add(host.Body);
            PolarityFx.Arc(World, c.End, host.Body.GlobalPosition + Vector3.Up, PolarityVisuals.Color(Polarity.Electrostatic), heavy ? 0.55f : 0.32f);
        }
        PolarityFx.Burst(World, c.End, Polarity.Electrostatic, false, heavy ? 1.7f : 1.0f);
        Say(heavy
            ? $"VOLT SURGE {dmg:0} on {list.Count} (provisional, cost {c.Cost:0.0})"
            : $"VOLT ARC {dmg:0} on {list.Count} (provisional, cost {c.Cost:0.0})");
    }

    void ThrumArea(Ctx c, bool heavy)
    {
        float radius = LiveTuning.Get(heavy ? "thrum.shock_radius" : "thrum.pulse_radius", heavy ? Constants.ThrumShockRadius : Constants.ThrumPulseRadius);
        float push = LiveTuning.Get(heavy ? "thrum.shock_push" : "thrum.pulse_push", heavy ? Constants.ThrumShockPush : Constants.ThrumPulsePush);
        LastComboRadius = radius;
        int n = 0;
        foreach (var rb in DrawQuery.Bodies((Node3D)World, c.End, radius))
        {
            if (rb.Freeze) continue;
            var away = rb.GlobalPosition - c.End;
            if (away.LengthSquared() < 0.01f) away = Vector3.Up;
            rb.Sleeping = false;
            rb.ApplyCentralImpulse(away.Normalized() * push * rb.Mass * 0.15f);
            n++;
            if (!heavy) continue;
            var hp = HealthComponent.FindOn(rb);
            if (hp != null && !hp.IsDead && !(StatusHost.FindOn(rb)?.IsAlly ?? false)) hp.Damage(ScalePower(LiveTuning.Get("thrum.shock_damage", Constants.ThrumShockDamage)), _owner);
        }
        PolarityFx.Ripples(World, c.End, PolarityVisuals.Color(Polarity.Resonant), radius, heavy ? 5 : 3, 0.08f);
        Say(heavy
            ? $"THRUM SHOCKWAVE r {radius:0.0} m, {n} bodies (provisional, cost {c.Cost:0.0})"
            : $"THRUM PULSE r {radius:0.0} m, {n} bodies (provisional, cost {c.Cost:0.0})");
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
            Damage = ScalePower(dmg),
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

    public bool FlameActive => _flameOn;
    public bool FlameSpent => _flameSpent;
    public bool FlameCold => _flameCold;
    public float FlameTime => _flameT;
    public float PyreBallScale(Hand hand) => _pyreBall[(int)hand] != null && _pyreBall[(int)hand].Visible ? _pyreBall[(int)hand].Scale.X : 0f;
    public int LastSplashed { get; private set; }
    readonly MeshInstance3D[] _pyreBall = new MeshInstance3D[2];
    MeshInstance3D _flameBeam;
    bool _flameOn, _flameSpent, _flameCold;
    Hand _flameHand;
    float _flameT, _flameTick;

    void TickPyre(float d, bool leftHeld, bool rightHeld)
    {
        if (!leftHeld && !rightHeld) _flameSpent = false;
        ShowFireball(Hand.Left, leftHeld);
        ShowFireball(Hand.Right, rightHeld);
        if (_flameOn) TickFlame(d, _flameHand == Hand.Left ? leftHeld : rightHeld);
        else TryStartFlame(leftHeld, rightHeld);
    }

    void ShowFireball(Hand hand, bool held)
    {
        int i = (int)hand;
        var h = H(hand);
        var power = CastPower(hand);
        bool essence = power == Polarity.Thermal || power == Polarity.Kinetic;
        bool show = held && h.Charging && essence && h.Charge < 0.995f && !(_flameOn && _flameHand == hand);
        var ball = _pyreBall[i];
        if (!show) { if (ball != null) ball.Visible = false; return; }
        if (ball == null)
        {
            ball = new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = 0.45f, Height = 0.9f },
                MaterialOverride = PolarityFx.Glow(PolarityVisuals.Color(Polarity.Thermal), 2.2f, 0.85f),
                TopLevel = true,
            };
            AddChild(ball);
            _pyreBall[i] = ball;
        }
        ball.Visible = true;
        ball.MaterialOverride = PolarityFx.Glow(PolarityVisuals.Color(power), 2.2f, 0.85f);
        float s = Mathf.Lerp(0.18f, 0.95f, Mathf.Clamp(h.Charge, 0f, 1f));
        ball.Scale = Vector3.One * s;
        var fwd = -_owner.GlobalBasis.Z;
        ball.GlobalPosition = h.Seal.GlobalPosition + fwd * (0.28f + 0.35f * h.Charge);
    }

    void TryStartFlame(bool leftHeld, bool rightHeld)
    {
        void Arm(Hand hand, bool held)
        {
            if (_flameOn || _flameSpent || !held) return;
            var h = H(hand);
            var power = CastPower(hand);
            if (!h.Charging || (power != Polarity.Thermal && power != Polarity.Kinetic) || h.Charge < 0.995f) return;
            _flameOn = true;
            _flameCold = power == Polarity.Kinetic;
            _flameHand = hand;
            _flameT = 0f;
            _flameTick = 0f;
            LastComboName = _flameCold ? "Frost thrower" : "Flamethrower";
            Say(_flameCold ? "FROST THROWER" : "FLAMETHROWER");
        }
        Arm(Hand.Left, leftHeld);
        Arm(Hand.Right, rightHeld);
    }

    void TickFlame(float d, bool held)
    {
        string stem = _flameCold ? "hoarfrost" : "pyre";
        float limit = LiveTuning.Get(stem + ".flame_seconds", _flameCold ? Constants.HoarfrostFlameSeconds : Constants.PyreFlameSeconds);
        if (!held)
        {
            _flameSpent = false;
            StopFlame();
            return;
        }
        if (_flameT >= limit)
        {
            StopFlame(true);
            return;
        }
        float pct = LiveTuning.Get(stem + ".flame_pool_percent", _flameCold ? Constants.HoarfrostFlamePoolPercent : Constants.PyreFlamePoolPercent);
        if (!DebugSettings.UnlimitedPowers && !_energy.TrySpendEnergy(Constants.EnergyMax * (pct / 100f) * d))
        {
            StopFlame();
            Say(_flameCold ? "Frost thrower stops. Not enough Ramiris." : "Flamethrower stops. Not enough Ramiris.");
            return;
        }
        _flameT += d;
        _flameTick -= d;
        var from = HandPos(_flameHand);
        var dir = LookFromEye(1f, assistLock: false).Dir;
        float range = LiveTuning.Get(stem + ".flame_range", _flameCold ? Constants.HoarfrostFlameRange : Constants.PyreFlameRange);
        var to = from + dir * range;
        var space = _owner.GetWorld3D()?.DirectSpaceState;
        if (space != null)
        {
            var q = PhysicsRayQueryParameters3D.Create(from, to);
            if (_owner is CollisionObject3D body) q.Exclude = new Godot.Collections.Array<Rid> { body.GetRid() };
            var hit = space.IntersectRay(q);
            if (hit.Count > 0) to = (Vector3)hit["position"];
        }
        ShowFlameBeam(from, to);
        if (_flameTick > 0f) return;
        _flameTick = LiveTuning.Get(stem + ".flame_tick", _flameCold ? Constants.HoarfrostFlameTick : Constants.PyreFlameTick);
        float dmg = ScalePower(LiveTuning.Get(stem + ".flame_damage", _flameCold ? Constants.HoarfrostFlameDamage : Constants.PyreFlameDamage));
        foreach (var host in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(host) || host.Body == null || host.Body == _owner) continue;
            var p = host.Body.GlobalPosition + Vector3.Up * 0.4f;
            if (DistanceToSegment(p, from, to) > 0.8f) continue;
            if (!SegmentClear(from, p)) continue;
            HealthComponent.FindOn(host.Body)?.Damage(dmg, _owner);
            if (_flameCold) host.AbsorbCold(0.35f, 1f);
            else if (host.Profile.Flammable) host.Apply(StatusIds.HeatWrite);
            LastTarget = host.Body;
        }
    }

    void ShowFlameBeam(Vector3 from, Vector3 to)
    {
        if (_flameBeam == null)
        {
            _flameBeam = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = Vector3.One },
                MaterialOverride = PolarityFx.Glow(PolarityVisuals.Color(_flameCold ? Polarity.Kinetic : Polarity.Thermal), 1.6f, 1f),
                TopLevel = true,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            AddChild(_flameBeam);
        }
        _flameBeam.MaterialOverride = PolarityFx.Glow(PolarityVisuals.Color(_flameCold ? Polarity.Kinetic : Polarity.Thermal), 1.6f, 1f);
        var delta = to - from;
        float len = Mathf.Max(0.2f, delta.Length());
        _flameBeam.Visible = true;
        _flameBeam.GlobalPosition = from + delta * 0.5f;
        _flameBeam.Scale = new Vector3(0.42f, 0.42f, len);
        if (delta.LengthSquared() > 0.001f)
            _flameBeam.LookAt(_flameBeam.GlobalPosition + delta.Normalized(), Vector3.Up);
    }

    void StopFlame(bool finished = false)
    {
        _flameOn = false;
        _flameT = 0f;
        if (finished) _flameSpent = true;
        if (_flameBeam != null) _flameBeam.Visible = false;
        foreach (var ball in _pyreBall) if (ball != null) ball.Visible = false;
    }

    void LaunchEssence(HandState h, float potency, float bar, bool cold)
    {
        var power = cold ? Polarity.Kinetic : Polarity.Thermal;
        if (!Spend(power, potency)) return;
        CastsFired++;
        CastsByPolarity[power]++;
        var aim = Aim(potency, RangeOf(power));
        if (aim.Hit && IsInsideTree())
        {
            if (Remiris.AI.BreakableLamp.HitCollider(aim.Collider, GetTree(), "power")) LampBreaks++;
            else LampBreaks += Remiris.AI.BreakableLamp.HitInRadius(aim.End, Constants.PowerLampBreakRadius, GetTree(), "power");
        }
        var impact = new PyreShot { Charge = potency, Bar = bar, Cold = cold, Point = aim.End, OwnerBody = _owner, Source = this };
        DeliverFireball(impact, aim.Collider as Node, aim.Normal);
        OnCast?.Invoke(power, potency, aim.End, aim.Normal, aim.Hit);
        string speedKey = cold ? "hoarfrost.shard_speed" : "pyre.fireball_speed";
        float speed = LiveTuning.Get(speedKey, cold ? Constants.HoarfrostShardSpeed : Constants.PyreFireballSpeed);
        var visual = new PyreShot
        {
            Charge = bar,
            Bar = bar,
            Cold = cold,
            VisualOnly = true,
            OwnerBody = _owner,
            Velocity = aim.Dir * speed,
            Range = RangeOf(power),
            TopLevel = true,
        };
        World.AddChild(visual);
        visual.GlobalPosition = HandPos(h.Hand) + aim.Dir * 0.6f;
        LastComboName = cold ? "Ice shard" : "Pyre fireball";
        LastHand = h.Hand;
    }

    public void DeliverFireball(PyreShot shot, Node hit, Vector3 normal)
    {
        Vector3 at = shot.IsInsideTree() ? shot.GlobalPosition : shot.Point;
        LastHitPoint = at;
        LastTarget = hit as Node3D;
        var ctx = new Ctx { From = at - shot.Velocity.Normalized(), Dir = shot.Velocity.Normalized(), End = at, Normal = normal, Collider = hit, Hit = hit != null, Charge = shot.Charge };
        float impact = shot.Cold ? ApplyShardImpact(ctx) : ApplyPyreImpact(ctx);
        var host = StatusHost.FindOn(hit);
        if (host != null)
        {
            if (!shot.Cold) host.Apply(StatusIds.HeatWrite, Steps(shot.Charge));
        }
        if (!shot.Cold) DryMud(at, LiveTuning.AquaSprayRadius);
        LastSplashed = 0;
        string stem = shot.Cold ? "hoarfrost" : "pyre";
        float gate = LiveTuning.Get(stem + ".splash_charge", shot.Cold ? Constants.HoarfrostSplashCharge : Constants.PyreSplashCharge);
        float splashR = LiveTuning.Get(stem + ".splash_radius", shot.Cold ? Constants.HoarfrostSplashRadius : Constants.PyreSplashRadius);
        float splashCharge = shot.Bar > 0f ? shot.Bar : shot.Charge;
        LastComboRadius = splashCharge > gate ? splashR : 0f;
        if (splashCharge > gate)
        {
            float splash = ScalePower(LiveTuning.Get(stem + ".splash_damage", shot.Cold ? Constants.HoarfrostSplashDamage : Constants.PyreSplashDamage));
            foreach (var other in StatusHost.All.ToArray())
            {
                if (!GodotObject.IsInstanceValid(other) || other.Body == null || other.Body == _owner || other.Body == hit) continue;
                if (other.Body.GlobalPosition.DistanceTo(at) > splashR) continue;
                HealthComponent.FindOn(other.Body)?.Damage(splash, _owner);
                if (shot.Cold) other.AbsorbCold(0.35f, 1f);
                else if (other.Profile.Flammable) other.Apply(StatusIds.HeatWrite);
                LastSplashed++;
            }
        }
        PolarityFx.Burst(World, at, shot.Cold ? Polarity.Kinetic : Polarity.Thermal, false, 0.8f + shot.Charge);
        if (shot.Cold) Frost(ctx);
        else Say($"PYRE FIREBALL hit {impact:0} splash {LastSplashed}");
    }

    float ApplyShardImpact(Ctx c)
    {
        LastImpactDamage = 0f;
        if (c.Collider is not Node n || n == _owner) return 0f;
        var host = c.Host;
        if (host != null && host.IsAlly) return 0f;
        var hp = host != null ? HealthComponent.FindOn(host.Body) : HealthComponent.FindOn(n);
        if (hp == null || hp.IsDead) return 0f;
        float a = LiveTuning.Get("hoarfrost.impact_min", Constants.HoarfrostImpactMin);
        float b = LiveTuning.Get("hoarfrost.impact_max", Constants.HoarfrostImpactMax);
        float dmg = ScalePower(Mathf.Lerp(a, b, Mathf.Clamp(c.Charge, 0f, 1f)));
        hp.Damage(dmg, _owner);
        LastImpactDamage = dmg;
        return dmg;
    }

    static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
    {
        var ab = b - a;
        float denom = Mathf.Max(ab.LengthSquared(), 1e-4f);
        float t = Mathf.Clamp((p - a).Dot(ab) / denom, 0f, 1f);
        return p.DistanceTo(a + ab * t);
    }

    bool SegmentClear(Vector3 from, Vector3 to)
    {
        var space = _owner.GetWorld3D()?.DirectSpaceState;
        if (space == null) return true;
        var q = PhysicsRayQueryParameters3D.Create(from, to);
        if (_owner is CollisionObject3D body) q.Exclude = new Godot.Collections.Array<Rid> { body.GetRid() };
        var hit = space.IntersectRay(q);
        return hit.Count == 0 || (hit["collider"].AsGodotObject() as Node3D)?.GlobalPosition.DistanceTo(to) < 1.2f;
    }

    void StartHeatWave(Ctx c)
    {
        float radius = LiveTuning.Get("pyre.heat_radius", Constants.PyreHeatRadius);
        LastComboRadius = radius;
        HeatWave.Spawn(World, c.End, radius);
        Say($"RANGE HEAT r {radius:0.0} m (cost {c.Cost:0.0})");
    }

    void StartColdWave(Ctx c)
    {
        float radius = LiveTuning.Get("hoarfrost.cold_radius", Constants.HoarfrostColdRadius);
        LastComboRadius = radius;
        LastComboName = "Range cold";
        HeatWave.SpawnCold(World, c.End, radius);
        Say($"RANGE COLD r {radius:0.0} m (cost {c.Cost:0.0})");
    }

    void StartMiniNuke(Ctx c)
    {
        float radius = LiveTuning.Get("pyre.nuke_radius", Constants.PyreNukeRadius);
        LastComboRadius = radius;
        MiniNuke.Spawn(World, c.End, radius, _owner);
        Say($"MININUKE r {radius:0.0} m explode then implode (cost {c.Cost:0.0})");
    }
}
