using System.Collections.Generic;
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
        if (!FriendlyFire.Hurts(host)) return 0f;
        var hp = host != null ? HealthComponent.FindOn(host.Body) : HealthComponent.FindOn(n);
        if (hp == null || hp.IsDead) return 0f;
        float dmg = ScalePower(PyreImpactAmount(c.Charge)) * FriendlyFire.Scale(host) * Remiris.AI.EnemyAI.FodderPowerMult(n, _owner);   // audit 12/16: fodder bonus on powers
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
        if (effect == CastMap.Effect.DeepFreeze)
        {
            c = AtReticle(c, LiveTuning.Get("hoarfrost.heavy_range", Constants.HoarfrostHeavyRange));
            FrostMist.Spawn(World, c.End, LiveTuning.Get("hoarfrost.deep_radius", Constants.HoarfrostDeepRadius), _owner);
            Say($"FROST MIST r {LiveTuning.Get("hoarfrost.deep_radius", Constants.HoarfrostDeepRadius):0.0} m, aim {c.From.DistanceTo(c.End):0} m (cost {c.Cost:0.0})");
            LastComboRadius = LiveTuning.Get("hoarfrost.deep_radius", Constants.HoarfrostDeepRadius);
            ShowHandJet(held.Hand, c.End, PolarityVisuals.Color(Polarity.Kinetic));
            return;
        }
        if (effect == CastMap.Effect.MagneticControl) { EndMagnetic(); return; }
        if (effect == CastMap.Effect.RailGun) { FireRail(c); return; }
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

    public int LastSentShields { get; private set; }
    public bool ShieldSendBlocked { get; private set; }

    /// <summary>
    /// Early release only drops the held shield. A full light dual sends bubbles.
    /// Locked allies in range, then the nearest allies, then locked NPCs, then the nearest NPCs. Never the caster. Up to three.
    /// </summary>
    void ApplyAquaHeal(Ctx c)
    {
        LastComboName = "Water shield";
        // The next step past a full light dual is the dome, so "100%" is the top of the light pool.
        if (c.Charge < 0.96f)
        {
            LastSentShields = 0;
            ShieldSendBlocked = false;
            Say("WATER SHIELD ends");
            return;
        }
        int rank = AquaShieldRanks.Dpl;
        if (AquaDome.BlocksAllySend(_owner))
        {
            LastSentShields = 0;
            ShieldSendBlocked = true;
            LastComboName = "Ally shields blocked. The dome is up.";
            Say(LastComboName);
            return;
        }
        if (AquaWard.BlocksSend(_owner, rank))
        {
            LastSentShields = 0;
            ShieldSendBlocked = true;
            LastComboName = "Ally shields wait";
            Say("ALLY SHIELDS WAIT. A shield is still up.");
            return;
        }
        ShieldSendBlocked = false;
        float scale = ScalePower(1f);
        int max = Mathf.Max(1, Mathf.RoundToInt(LiveTuning.Get("aqua.ward_targets", Constants.AquaWardTargets)));
        int sent = 0;
        Node3D first = null;
        var named = new List<string>();
        foreach (var target in PickWardTargets())
        {
            if (sent >= max) break;
            var ward = AquaWard.Grant((Node)World, target, scale, rank, _owner, sent: true);
            if (ward == null) continue;
            sent++;
            named.Add(target.Name);
            first ??= target;
            LastComboRadius = ward.Shield;
        }
        LastSentShields = sent;
        LastTarget = first;
        Say(sent == 0 ? "WATER SHIELD finds nobody" : "WATER SHIELD on " + string.Join(", ", named));
    }

    List<Node3D> PickWardTargets()
    {
        float range = LiveTuning.Get("aqua.ward_send_range", Constants.AquaWardSendRange);
        var picked = new List<Node3D>();
        bool Near(Node3D body)
        {
            if (body == null || body == _owner || picked.Contains(body)) return false;
            if (FlatDist(_owner.GlobalPosition, body.GlobalPosition) > range) return false;
            return HealthComponent.FindOn(body) is { IsDead: false };
        }
        void Take(Node3D body)
        {
            if (!Near(body)) return;
            picked.Add(body);
        }
        if (_owner is PlayerController pc)
            foreach (var t in pc.Lock.Targets)
                if (StatusHost.FindOn(t)?.IsAlly == true) Take(t);
        foreach (var body in BodiesInRange(true, range)) Take(body);
        if (_owner is PlayerController pc2)
            foreach (var t in pc2.Lock.Targets)
                if (StatusHost.FindOn(t)?.IsAlly != true) Take(t);
        foreach (var body in BodiesInRange(false, range)) Take(body);
        return picked;
    }

    List<Node3D> BodiesInRange(bool ally, float range)
    {
        var found = new List<(Node3D body, float d)>();
        foreach (var host in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(host) || host.Body == null || host.Body == _owner) continue;
            if (host.IsAlly != ally) continue;
            if (HealthComponent.FindOn(host.Body) is not { IsDead: false }) continue;
            float d = FlatDist(_owner.GlobalPosition, host.Body.GlobalPosition);
            if (d <= range) found.Add((host.Body, d));
        }
        found.Sort((a, b) => a.d.CompareTo(b.d));
        var list = new List<Node3D>();
        foreach (var item in found) list.Add(item.body);
        return list;
    }

    Node3D NearestBody(bool ally, float range)
    {
        Node3D best = null;
        float bestD = range;
        foreach (var host in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(host) || host.Body == null || host.Body == _owner) continue;
            if (host.IsAlly != ally) continue;
            if (HealthComponent.FindOn(host.Body) is not { IsDead: false }) continue;
            float d = FlatDist(_owner.GlobalPosition, host.Body.GlobalPosition);
            if (d < bestD) { bestD = d; best = host.Body; }
        }
        return best;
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

    public bool LastRamWall { get; private set; }
    public bool WellActive => _wells.Count > 0;
    public float WellSeconds => _wells.Count == 0 ? 0f : _wells[0].Left;
    readonly System.Collections.Generic.List<(Vector3 At, float Left, float Radius)> _wells = new();

    void ThrumRam(Ctx c)
    {
        float reach = LiveTuning.Get("thrum.tc_ram", Constants.ThrumTcRam);
        var from = CircleCenter(PowerDualHand);
        var dir = c.Dir.LengthSquared() > 0.01f ? new Vector3(c.Dir.X, 0f, c.Dir.Z) : -_owner.GlobalBasis.Z;
        if (dir.LengthSquared() < 0.01f) dir = Vector3.Forward;
        dir = dir.Normalized();
        var to = from + dir * reach;
        LastRamWall = false;
        var space = _owner.GetWorld3D()?.DirectSpaceState;
        if (space != null)
        {
            using var q = PhysicsRayQueryParameters3D.Create(from + Vector3.Up, to + Vector3.Up);
            if (_owner is CollisionObject3D body) q.Exclude = new Godot.Collections.Array<Rid> { body.GetRid() };
            var hit = space.IntersectRay(q);
            if (hit.Count > 0 && hit["collider"].AsGodotObject() is StaticBody3D)
            {
                to = (Vector3)hit["position"];
                LastRamWall = true;
            }
        }
        int n = 0;
        foreach (var host in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(host) || host.Body == null || host.Body == _owner) continue;
            if (DistanceToSegment(host.Body.GlobalPosition, from, to) > 1.4f) continue;
            if (host.Body is CharacterBody3D actor) actor.Velocity += dir * 14f;
            var hp = HealthComponent.FindOn(host.Body);
            if (hp != null && !hp.IsDead && !host.IsAlly)
            {
                float dmg = ScalePower(18f);
                if (LastRamWall && host.Body.GlobalPosition.DistanceTo(to) < 1.6f) dmg *= 1.5f;
                hp.Damage(dmg, _owner, Remiris.Characters.DamageKind.Force);
            }
            n++;
        }
        LastComboName = "Thrum ram";
        LastComboRadius = reach;
        Say($"THRUM RAM {reach:0.0} m wall={LastRamWall} n={n}");
    }

    void DrawTwinPull(Ctx c)
    {
        float reach = LiveTuning.Get("draw.tc_pull", Constants.DrawTcPull);
        int n = 0;
        foreach (var host in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(host) || host.Body == null || host.Body == _owner) continue;
            var delta = c.End - host.Body.GlobalPosition;
            if (delta.Length() > reach) continue;
            if (host.Body is CharacterBody3D actor) actor.Velocity += delta.Normalized() * 6f;
            n++;
        }
        LastComboName = "Draw pull";
        LastComboRadius = reach;
        Say($"DRAW TWIN PULL {reach:0.0} m on {n}");
    }

    void DrawWell(Ctx c)
    {
        float life = LiveTuning.Get("draw.tc_well_seconds", Constants.DrawTcWellSeconds);
        _wells.Add((c.End, life, 6f));
        LastComboName = "Gravity well";
        LastComboRadius = 6f;
        Say($"GRAVITY WELL {life:0.0} s");
    }

    void TickWells(float d)
    {
        for (int i = _wells.Count - 1; i >= 0; i--)
        {
            var w = _wells[i];
            w.Left -= d;
            foreach (var host in StatusHost.All.ToArray())
            {
                if (!GodotObject.IsInstanceValid(host) || host.Body == null || host.Body == _owner) continue;
                var delta = w.At - host.Body.GlobalPosition;
                if (delta.Length() > w.Radius || delta.LengthSquared() < 0.04f) continue;
                if (host.Body is CharacterBody3D actor) actor.Velocity += delta.Normalized() * 7f;
            }
            if (w.Left <= 0f) _wells.RemoveAt(i);
            else _wells[i] = w;
        }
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
            PowerSync.Rattle(StatusHost.FindOn(rb));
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
        c = AtReticle(c, LiveTuning.Get("aqua.dome_radius", Constants.AquaDomeRadius) + 4f);
        float radius = LiveTuning.Get("aqua.dome_radius", Constants.AquaDomeRadius);
        LastComboRadius = radius;
        LastComboName = "Bubble dome";
        AquaDome.Spawn(World, c.End, radius, ScalePower(1f), _owner);
        ShowHandJet(LastHand, c.End, PolarityVisuals.Color(Polarity.Aqua));
        Say($"BUBBLE DOME r {radius:0.0} m, effects {LiveTuning.Get("aqua.dome_effects", Constants.AquaDomeEffects):0.0}s, fades {LiveTuning.Get("aqua.dome_active", Constants.AquaDomeActive):0.0}-{LiveTuning.Get("aqua.dome_gone", Constants.AquaDomeGone):0.0}s (cost {c.Cost:0.0})");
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
        Reach(Polarity.Gravitational, c);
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
        Reach(Polarity.Gravitational, c);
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
    /// <summary>World point the thrower jet is drawn toward. The reticle hit, not a side clip from the hand.</summary>
    public Vector3 FlameEnd { get; private set; }
    public bool FlameSpent => _flameSpent;
    public bool FlameCold => _flameCold;
    public bool FlameWater => _flameWater;
    public float FlameTime => _flameT;
    public float PyreBallScale(Hand hand) => _pyreBall[(int)hand] != null && _pyreBall[(int)hand].Visible ? _pyreBall[(int)hand].Scale.X : 0f;
    public int LastSplashed { get; private set; }
    readonly MeshInstance3D[] _pyreBall = new MeshInstance3D[2];
    MeshInstance3D _flameBeam;
    bool _flameOn, _flameSpent, _flameCold, _flameWater;
    float _lastAllyHeal = -100f;
    public Node3D LastHealTarget { get; private set; }
    public float AquaPull { get; private set; }
    public bool AquaGlowOn { get; private set; }
    public bool AquaHeldOn { get; private set; }
    bool _heldSpent;
    public float SecondsSinceAllyHeal => _clock - _lastAllyHeal;
    readonly MeshInstance3D[] _aquaGlow = new MeshInstance3D[2];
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
        bool essence = power == Polarity.Thermal || power == Polarity.Kinetic || power == Polarity.Electrostatic;
        bool dial = h.Seal != null && h.Seal.Visible && h.Seal.HandCircle;
        bool show = held && h.Charging && essence && h.Charge < 0.995f && !(_flameOn && _flameHand == hand) && !dial;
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
        var cam = _camera?.Invoke();
        var fwd = cam != null ? -cam.GlobalBasis.Z : -_owner.GlobalBasis.Z;
        if (fwd.LengthSquared() < 0.0001f) fwd = -_owner.GlobalBasis.Z;
        fwd = fwd.Normalized();
        var origin = h.Seal != null && GodotObject.IsInstanceValid(h.Seal) ? h.Seal.GlobalPosition : HandPos(hand);
        ball.GlobalPosition = origin + fwd * (0.28f + 0.35f * h.Charge);
    }

    void TryStartFlame(bool leftHeld, bool rightHeld)
    {
        // Both triggers, and the short window after one of them lifts, are the dual. Not the thrower.
        if (_dualFocus || _together > 0f || (leftHeld && rightHeld)) return;
        void Arm(Hand hand, bool held)
        {
            if (_flameOn || _flameSpent || !held) return;
            var h = H(hand);
            var power = CastPower(hand);
            if (!h.Charging || h.Charge < 0.995f) return;
            if (power == Polarity.Aqua)
            {
                if (leftHeld && rightHeld) return;
                float gate = LiveTuning.Get("aqua.hose_gate", Constants.AquaHoseGate);
                if (_clock - _lastAllyHeal < gate) return;
                _flameWater = true;
                _flameCold = false;
                _flameVolt = false;
            }
            else if (power == Polarity.Electrostatic)
            {
                if (leftHeld && rightHeld) return;
                _flameWater = false;
                _flameCold = false;
                _flameVolt = true;
            }
            else if (power == Polarity.Thermal || power == Polarity.Kinetic)
            {
                // A two-hand hold is the wave or the heavy cast, not the thrower.
                if (leftHeld && rightHeld) return;
                _flameWater = false;
                _flameCold = power == Polarity.Kinetic;
                _flameVolt = false;
            }
            else return;
            _flameOn = true;
            _flameHand = hand;
            _flameT = 0f;
            _flameTick = 0f;
            if (_flameVolt) LastChainJumps = 0;
            LastComboName = _flameVolt ? "Force lightning" : _flameWater ? "Water stream" : _flameCold ? "Frost thrower" : "Flamethrower";
            Say(LastComboName.ToUpperInvariant());
        }
        Arm(Hand.Left, leftHeld);
        Arm(Hand.Right, rightHeld);
    }

    void TickFlame(float d, bool held)
    {
        if (_flameVolt) { TickLightning(d, held); return; }
        string stem = _flameCold ? "hoarfrost" : "pyre";
        float limit = _flameWater
            ? LiveTuning.Get("aqua.hose_seconds", Constants.AquaHoseSeconds)
            : LiveTuning.Get(stem + ".flame_seconds", _flameCold ? Constants.HoarfrostFlameSeconds : Constants.PyreFlameSeconds);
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
        float pct = _flameWater
            ? LiveTuning.Get("aqua.hose_pool_percent", Constants.AquaHosePoolPercent)
            : LiveTuning.Get(stem + ".flame_pool_percent", _flameCold ? Constants.HoarfrostFlamePoolPercent : Constants.PyreFlamePoolPercent);
        if (!DebugSettings.UnlimitedPowers && !_energy.TrySpendEnergy(Constants.EnergyMax * (pct / 100f) * d, _flameWater ? Polarity.Aqua : _flameCold ? Polarity.Kinetic : Polarity.Thermal))
        {
            StopFlame();
            Say(_flameCold ? "Frost thrower stops. Not enough Ramiri." : "Flamethrower stops. Not enough Ramiri.");
            return;
        }
        _flameT += d;
        _flameTick -= d;
        float range = _flameWater
            ? LiveTuning.Get("aqua.hose_range", Constants.AquaHoseRange)
            : LiveTuning.Get(stem + ".flame_range", _flameCold ? Constants.HoarfrostFlameRange : Constants.PyreFlameRange);
        var line = BeamLine(_flameHand, range);
        var from = line.From;
        var to = line.To;
        FlameEnd = to;
        ShowFlameBeam(from, to);
        if (_flameWater)
            for (int s = 1; s <= 4; s++)
                LastMudMade = System.Math.Max(LastMudMade, DirtPatch.SoakAt(from.Lerp(to, s / 4f), 1.8f));
        if (_flameTick > 0f) return;
        _flameTick = _flameWater ? 0.2f : LiveTuning.Get(stem + ".flame_tick", _flameCold ? Constants.HoarfrostFlameTick : Constants.PyreFlameTick);
        OnReach?.Invoke(_flameWater ? Polarity.Aqua : _flameCold ? Polarity.Kinetic : Polarity.Thermal, 0f, to, Vector3.Up, true);
        float dmg = _flameWater ? 0f : ScalePower(LiveTuning.Get(stem + ".flame_damage", _flameCold ? Constants.HoarfrostFlameDamage : Constants.PyreFlameDamage));
        float push = ScalePower(LiveTuning.Get("aqua.hose_push", Constants.AquaHosePush));
        foreach (var host in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(host) || !GodotObject.IsInstanceValid(host.Body) || host.Body == _owner) continue;
            if (HealthComponent.FindOn(host.Body) is { IsDead: true }) continue;
            var p = host.Body.GlobalPosition + Vector3.Up * 0.4f;
            if (DistanceToSegment(p, from, to) > (_flameWater ? 1.35f : 0.8f)) continue;
            if (!SegmentClear(from, p, host.Body as Node3D)) continue;
            if (_flameWater)
            {
                AquaField.AquaWet(host);
                LastMudMade = System.Math.Max(LastMudMade, DirtPatch.SoakAt(p, 1.6f));
                if (!host.IsAlly)
                {
                    var away = host.Body.GlobalPosition - from;
                    if (away.LengthSquared() < 0.01f) away = to - from;
                    away = away.Normalized();
                    if (host.Body is RigidBody3D rb && !rb.Freeze) rb.ApplyCentralImpulse(away * push * rb.Mass * 0.15f);
                    else if (host.Body is CharacterBody3D actor) actor.Velocity += away * push;
                }
            }
            else
            {
                HealthComponent.FindOn(host.Body)?.Damage(dmg, _owner);
                if (_flameCold) host.AbsorbCold(0.35f, 1f);
                else if (host.Profile.Flammable) host.Apply(StatusIds.HeatWrite);
            }
            LastTarget = host.Body;
            if (FlavorActive && LastFlavor == Polarity.Kinetic) host.AbsorbCold(0.4f, 1f);
        }
    }

    void ShowFlameBeam(Vector3 from, Vector3 to)
    {
        if (_flameBeam == null)
        {
            _flameBeam = new MeshInstance3D
            {
                Name = "FlameBeam",
                Mesh = new BoxMesh { Size = Vector3.One },
                MaterialOverride = PolarityFx.Glow(PolarityVisuals.Color(_flameCold ? Polarity.Kinetic : Polarity.Thermal), 1.6f, 1f),
                TopLevel = true,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            AddChild(_flameBeam);
        }
        var jet = _flameVolt ? Polarity.Electrostatic : _flameWater ? Polarity.Aqua : _flameCold ? Polarity.Kinetic : Polarity.Thermal;
        _flameBeam.MaterialOverride = PolarityFx.Glow(PolarityVisuals.Color(jet), 1.6f, 1f);
        if (_flameBeam.GetParent() != World)
        {
            _flameBeam.GetParent()?.RemoveChild(_flameBeam);
            World.AddChild(_flameBeam);
        }
        OrientSegment(_flameBeam, from, to, 0.16f);
    }

    public void StopFlame(bool finished = false)
    {
        _flameOn = false;
        _flameT = 0f;
        if (finished) _flameSpent = true;
        _flameWater = false;
        _flameVolt = false;
        if (_flameBeam != null) _flameBeam.Visible = false;
        foreach (var ball in _pyreBall) if (ball != null) ball.Visible = false;
    }

    void LaunchEssence(HandState h, float potency, float bar, bool cold, bool volt = false)
    {
        var power = volt ? Polarity.Electrostatic : cold ? Polarity.Kinetic : Polarity.Thermal;
        if (!Spend(power, potency)) return;
        CastsFired++;
        CastsByPolarity[power]++;
        var aim = Aim(potency, RangeOf(power));
        FatShot(ref aim);
        if (aim.Hit && IsInsideTree())
        {
            if (Remiris.AI.BreakableLamp.HitCollider(aim.Collider, GetTree(), "power")) LampBreaks++;
            else LampBreaks += Remiris.AI.BreakableLamp.HitInRadius(aim.End, Constants.PowerLampBreakRadius, GetTree(), "power");
        }
        var impact = new PyreShot { Charge = potency, Bar = bar, Cold = cold && !volt, Volt = volt, Point = aim.End, OwnerBody = _owner, Source = this };
        if (!volt) DeliverFireball(impact, aim.Collider as Node, aim.Normal);
        OnCast?.Invoke(power, potency, aim.End, aim.Normal, aim.Hit);
        string speedKey = volt ? "volt.arc_speed" : cold ? "hoarfrost.shard_speed" : "pyre.fireball_speed";
        float speed = LiveTuning.Get(speedKey, volt ? Constants.VoltArcSpeed : cold ? Constants.HoarfrostShardSpeed : Constants.PyreFireballSpeed);
        var visual = new PyreShot
        {
            Charge = volt ? potency : bar,
            Bar = bar,
            Cold = cold && !volt,
            Volt = volt,
            VisualOnly = !volt,
            OwnerBody = _owner,
            Source = volt ? this : null,
            Velocity = aim.Dir * speed,
            Range = RangeOf(power),
            TopLevel = true,
            Point = aim.End,
        };
        World.AddChild(visual);
        var muzzle = CircleCenter(h.Hand);
        LastCastFrom = muzzle;
        var from = muzzle + aim.Dir * 0.35f;
        {
            // Playtest 12/10 (Oriid): the shot leaves the hand circle and flies to the crosshair point, not parallel to the view.
            var toTarget = aim.End - from;
            if (toTarget.LengthSquared() > 0.04f) visual.Velocity = toTarget.Normalized() * speed;
        }
        visual.GlobalPosition = from;
        LastComboName = volt ? "Arc flash" : cold ? "Ice shard" : "Pyre fireball";
        LastHand = h.Hand;
    }

    /// <summary>Shots that hit a body only because the shot has thickness (playtest 12/10 hit-box pass).</summary>
    public int FatShotHits { get; private set; }

    /// <summary>
    /// Playtest 12/10 (Oriid: ice "hits but doesn't hit"): a shot is a ball, not a thin ray. When the aim ray misses every body,
    /// the nearest living body whose chest is within <see cref="Constants.ShotHitRadius"/> of the ray (and in clear sight) takes it.
    /// </summary>
    /// <summary>Test hook: what a shot flying from <paramref name="from"/> to <paramref name="to"/> (missing every collider) would catch.</summary>
    public Node3D FatShotProbe(Vector3 from, Vector3 to)
    {
        var c = new Ctx { From = from, End = to, Dir = (to - from).Normalized() };
        FatShot(ref c);
        return c.Collider as Node3D;
    }

    void FatShot(ref Ctx aim)
    {
        if (aim.Host is StatusHost already && HealthComponent.FindOn(already.Body) is { IsDead: false }) return;
        float r = LiveTuning.Get("power.shot_radius", Constants.ShotHitRadius);
        var from = aim.From;
        var to = aim.End;
        float bestAlong = float.MaxValue;
        StatusHost best = null;
        Vector3 bestPoint = to;
        foreach (var h in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(h) || h.Body == null || h.Body == _owner || !h.IsInsideTree()) continue;
            if (HealthComponent.FindOn(h.Body) is not { IsDead: false }) continue;
            var p = LockOn.AimPoint(h.Body);
            if (DistanceToSegment(p, from, to) > r) continue;
            float along = (p - from).Dot((to - from).Normalized());
            if (along < 0.3f || along >= bestAlong) continue;
            if (!SegmentClear(from, p, h.Body as Node3D)) continue;
            bestAlong = along; best = h; bestPoint = p;
        }
        if (best == null) return;
        aim.Collider = best.Body;
        aim.End = bestPoint;
        aim.Hit = true;
        aim.Normal = (from - bestPoint).LengthSquared() > 0.01f ? (from - bestPoint).Normalized() : Vector3.Up;
        FatShotHits++;
    }

    /// <summary>What the heavy band added to the last fireball or shard ("", "pin", "burning ground").</summary>
    public string LastHeavyExtra { get; private set; } = "";
    public void DeliverFireball(PyreShot shot, Node hit, Vector3 normal)
    {
        if (shot.Volt) { DeliverArc(shot, hit, normal); return; }
        Vector3 at = shot.IsInsideTree() ? shot.GlobalPosition : shot.Point;
        LastHitPoint = at;
        LastTarget = hit as Node3D;
        var ctx = new Ctx { From = at - shot.Velocity.Normalized(), Dir = shot.Velocity.Normalized(), End = at, Normal = normal, Collider = hit, Hit = hit != null, Charge = shot.Charge };
        float impact = shot.Cold ? ApplyShardImpact(ctx) : ApplyPyreImpact(ctx);
        if (impact > 0f && hit != null) PartStatus.Land(hit, at, _owner.GlobalPosition, shot.Cold ? PartStatus.Kind.Frost : PartStatus.Kind.Burn, _owner);   // 12/10: the part it met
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
        // v9 depth pass: the heavy band does something the light cast cannot (numbers are guesses)
        LastHeavyExtra = "";
        if (splashCharge > gate)
        {
            if (shot.Cold)
            {
                if (hit is Remiris.AI.EnemyAI foe) { foe.Pin(Constants.HoarfrostPinSeconds); LastHeavyExtra = "pin"; }
            }
            else
            {   // burning ground: a small standing heat patch where the fireball landed
                var patch = HeatWave.Spawn(World, at, Constants.PyreGroundRadius);
                patch.Life = Constants.PyreGroundSeconds;
                LastHeavyExtra = "burning ground";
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
        if (!FriendlyFire.Hurts(host)) return 0f;
        var hp = host != null ? HealthComponent.FindOn(host.Body) : HealthComponent.FindOn(n);
        if (hp == null || hp.IsDead) return 0f;
        float a = LiveTuning.Get("hoarfrost.impact_min", Constants.HoarfrostImpactMin);
        float b = LiveTuning.Get("hoarfrost.impact_max", Constants.HoarfrostImpactMax);
        float dmg = ScalePower(Mathf.Lerp(a, b, Mathf.Clamp(c.Charge, 0f, 1f))) * FriendlyFire.Scale(host);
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

    bool SegmentClear(Vector3 from, Vector3 to, Node3D target = null)
    {
        var space = _owner.GetWorld3D()?.DirectSpaceState;
        if (space == null) return true;
        using var q = PhysicsRayQueryParameters3D.Create(from, to);
        if (_owner is CollisionObject3D body) q.Exclude = new Godot.Collections.Array<Rid> { body.GetRid() };
        var hit = space.IntersectRay(q);
        if (hit.Count == 0) return true;
        var met = hit["collider"].AsGodotObject() as Node3D;
        return met != null && (met == target || met.GlobalPosition.DistanceTo(to) < 1.2f);
    }

    /// <summary>Put the cast on the head-reticle point. A lock target must not pull a dual volume off the crosshair.</summary>
    Ctx AtReticle(Ctx c, float range)
    {
        var look = LookFromEye(Mathf.Max(4f, range), assistLock: false);
        var from = HandPos(LastHand);
        var dir = look.End - from;
        c.From = look.Eye;
        c.Dir = dir.LengthSquared() > 0.0001f ? dir.Normalized() : look.Dir;
        c.End = look.End;
        c.Normal = look.Normal;
        c.Hit = look.Hit;
        c.Collider = look.Collider;
        LastHitPoint = look.End;
        return c;
    }

    void ShowHandJet(Hand hand, Vector3 to, Color col)
    {
        var circle = CircleCenter(hand);
        LastCastFrom = circle;
        var dir = to - circle;
        if (dir.LengthSquared() < 0.0001f) dir = -_owner.GlobalBasis.Z;
        if (dir.LengthSquared() < 0.0001f) dir = Vector3.Forward;
        dir = dir.Normalized();
        ShowAimJet(circle + dir * 0.22f, to, col);
    }

    void ShowAimJet(Vector3 from, Vector3 to, Color col)
    {
        if (from.DistanceTo(to) < 0.25f || World == null) return;
        var jet = new MeshInstance3D
        {
            Name = "AimJet",
            Mesh = new BoxMesh { Size = Vector3.One },
            MaterialOverride = PolarityFx.Glow(col, 1.8f, 0.95f),
            TopLevel = true,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        World.AddChild(jet);
        jet.AddToGroup("remiris_cast");
        OrientSegment(jet, from, to, 0.16f);
        var kill = World.GetTree().CreateTimer(0.45);
        kill.Timeout += () => { if (GodotObject.IsInstanceValid(jet)) jet.QueueFree(); };
    }

    void StartHeatWave(Ctx c)
    {
        float radius = LiveTuning.Get("pyre.heat_radius", Constants.PyreHeatRadius);
        c = AtReticle(c, Mathf.Max(radius, RangeOf(Polarity.Thermal)));
        LastComboRadius = radius;
        var circle = CircleCenter(LastHand);
        LastCastFrom = circle;
        HeatWave.Spawn(World, c.End, radius, circle);
        ShowHandJet(LastHand, c.End, PolarityVisuals.Color(Polarity.Thermal));
        Say($"RANGE HEAT r {radius:0.0} m (cost {c.Cost:0.0})");
    }

    void StartColdWave(Ctx c)
    {
        float radius = LiveTuning.Get("hoarfrost.cold_radius", Constants.HoarfrostColdRadius);
        c = AtReticle(c, Mathf.Max(radius, RangeOf(Polarity.Kinetic)));
        LastComboRadius = radius;
        LastComboName = "Range cold";
        var circle = CircleCenter(LastHand);
        LastCastFrom = circle;
        HeatWave.SpawnCold(World, c.End, radius, circle);
        ShowHandJet(LastHand, c.End, PolarityVisuals.Color(Polarity.Kinetic));
        Say($"RANGE COLD r {radius:0.0} m (cost {c.Cost:0.0})");
    }

    void TickAqua(float d, bool leftHeld, bool rightHeld)
    {
        AquaGlowOn = false;
        GlowHand(Hand.Left, leftHeld);
        GlowHand(Hand.Right, rightHeld);
        PullAndHeal(Hand.Left, leftHeld, d);
        PullAndHeal(Hand.Right, rightHeld, d);
        bool cling = leftHeld && rightHeld
            && CastPower(Hand.Left) == Polarity.Aqua && CastPower(Hand.Right) == Polarity.Aqua
            && H(Hand.Left).Charging && H(Hand.Right).Charging;
        if (!leftHeld && !rightHeld) _heldSpent = false;
        HoldShield(cling);
    }

    void HoldShield(bool on)
    {
        var live = AquaWard.On(_owner);
        if (!on)
        {
            if (live != null && live.Held) live.Finish(false);
            AquaHeldOn = false;
            return;
        }
        if (_heldSpent) { AquaHeldOn = false; return; }
        if (live != null && live.Held) { AquaHeldOn = true; return; }
        var ward = AquaWard.Grant((Node)World, _owner, ScalePower(1f), AquaShieldRanks.Dpl, _owner, sent: false, held: true);
        AquaHeldOn = ward != null;
    }

    void GlowHand(Hand hand, bool held)
    {
        int i = (int)hand;
        bool on = held && H(hand).Charging && CastPower(hand) == Polarity.Aqua && H(hand).Charge < 0.995f && !_flameOn;
        if (on) AquaGlowOn = true;
        if (!on)
        {
            if (_aquaGlow[i] != null) _aquaGlow[i].Visible = false;
            return;
        }
        if (_aquaGlow[i] == null)
        {
            var warm = new Color(0.45f, 0.72f, 1f);
            _aquaGlow[i] = new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = 0.16f, Height = 0.32f },
                MaterialOverride = PolarityFx.Glow(warm, 2.8f, 0.9f, add: true),
                TopLevel = true,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            AddChild(_aquaGlow[i]);
        }
        _aquaGlow[i].Visible = true;
        var seal = H(hand).Seal;
        _aquaGlow[i].GlobalPosition = seal != null && GodotObject.IsInstanceValid(seal) ? seal.GlobalPosition : HandPos(hand);
    }

    void PullAndHeal(Hand hand, bool held, float d)
    {
        if (!held || !H(hand).Charging || CastPower(hand) != Polarity.Aqua || H(hand).Charge >= 0.995f || _flameOn) return;
        // Playtest 12/10 (Oriid): no magnet. Healing water never moves you or turns the camera. The heal itself picks the ally
        // in front of you (camera cone) inside reach; one behind you is not healed. Walk up to them and raise the hand.
        AquaPull = 0f;
        var ally = AquaAlly();
        if (ally == null) return;
        float dist = FlatDist(_owner.GlobalPosition, ally.GlobalPosition);
        float reach = LiveTuning.Get("aqua.heal_reach", Constants.AquaHealReach);
        if (dist <= reach)
        {
            float rate = ScalePower(LiveTuning.Get("aqua.heal_rate", Constants.AquaHealRate));
            HealthComponent.FindOn(ally)?.Heal(rate * d);
            _lastAllyHeal = _clock;
            LastHealTarget = ally;
            LastHealAmount = rate;
        }
    }

    Node3D AquaAlly()
    {
        float reach = LiveTuning.Get("aqua.heal_reach", Constants.AquaHealReach);
        if (_owner is PlayerController pc && pc.Lock.Locked && StatusHost.FindOn(pc.Lock.Target)?.IsAlly == true && InHealCone(pc.Lock.Target))
            return pc.Lock.Target;
        Node3D best = null;
        float bestD = reach;
        foreach (var host in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(host) || host.Body == null || host.Body == _owner || !host.IsAlly) continue;
            if (HealthComponent.FindOn(host.Body) is not { IsDead: false }) continue;
            float dd = FlatDist(_owner.GlobalPosition, host.Body.GlobalPosition);
            if (dd < bestD && InHealCone(host.Body)) { bestD = dd; best = host.Body; }
        }
        return best;
    }

    /// <summary>Inside the front cone of the view (or the body when there is no camera). Very close counts from any side.</summary>
    bool InHealCone(Node3D target)
    {
        var to = target.GlobalPosition - _owner.GlobalPosition; to.Y = 0f;
        if (to.Length() < 0.9f) return true;
        var cam = _camera?.Invoke();
        var fwd = cam != null ? -cam.GlobalBasis.Z : -_owner.GlobalBasis.Z; fwd.Y = 0f;
        if (fwd.LengthSquared() < 0.001f) return true;
        return fwd.AngleTo(to) <= Mathf.DegToRad(LiveTuning.Get("aqua.heal_cone", Constants.AquaHealConeDeg));
    }

    void StartMiniNuke(Ctx c)
    {
        float radius = LiveTuning.Get("pyre.nuke_radius", Constants.PyreNukeRadius);
        c = AtReticle(c, Mathf.Max(radius, RangeOf(Polarity.Thermal)));
        LastComboRadius = radius;
        var circle = CircleCenter(LastHand);
        LastCastFrom = circle;
        MiniNuke.Spawn(World, c.End, radius, _owner, circle);
        ShowHandJet(LastHand, c.End, PolarityVisuals.Color(Polarity.Thermal));
        Say($"MININUKE r {radius:0.0} m explode then implode (cost {c.Cost:0.0})");
    }
}
