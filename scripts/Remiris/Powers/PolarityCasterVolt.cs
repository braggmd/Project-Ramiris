using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Characters;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.World;

namespace Remiris.Field;

public partial class PolarityCaster
{
    public bool FlameVolt => _flameVolt;
    public int CapturedCount => _captured.Count;
    public int Deflects { get; private set; }
    public int LastRailPieces { get; private set; }
    public int LastRailPierce { get; private set; }
    /// <summary>Bodies that received a conducted shock from the last Volt hit. Not the body that was struck.</summary>
    public int LastConducted { get; private set; }
    /// <summary>Metres along the aim where static geometry stops the shot. Equals the range when the lane is open.</summary>
    public float LastRailWall { get; private set; }
    public string LastRailBlock { get; private set; } = "";
    public Vector3 RailAim { get; set; }
    public bool UseRailAim { get; set; }
    public float LastRailDamage { get; private set; }
    public float DetectorStrength { get; private set; }
    public float RumbleWeak { get; private set; }
    public float RumbleStrong { get; private set; }
    public string DetectorText { get; private set; } = "";
    public bool MagneticHold { get; private set; }
    public string GazeName => _gaze != null && GodotObject.IsInstanceValid(_gaze) && _gaze.Subject != null ? _gaze.Subject.Name : "";
    public float GazeAge => _gazeTime;
    public void NoteDeflect() => Deflects++;

    readonly List<Magnetic> _captured = new();
    Magnetic _gaze;
    float _gazeTime;
    bool _flameVolt;

    void TickVolt(float d, bool leftHeld, bool rightHeld)
    {
        bool volt = (leftHeld && CastPower(Hand.Left) == Polarity.Electrostatic)
                    || (rightHeld && CastPower(Hand.Right) == Polarity.Electrostatic);
        MagneticHold = leftHeld && rightHeld && volt;
        if (MagneticHold) TickMagnet(d);
        else
        {
            _gaze = null;
            _gazeTime = 0f;
            DetectorStrength = 0f;
            DetectorText = CapturedCount > 0 ? $"SHOULDER x{CapturedCount}" : "";
            StopRumble();
        }
        TickCaptured(d);
    }

    void TickMagnet(float d)
    {
        var look = BestGaze();
        float pullAt = LiveTuning.Get("volt.gaze_pull", Constants.VoltGazePull);
        if (look != null && look != _gaze && _gazeTime < pullAt) { _gaze = look; _gazeTime = 0f; }
        else if (look != null && _gaze == null) _gaze = look;
        if (_gaze != null)
        {
            _gazeTime += d;
            float grabAt = LiveTuning.Get("volt.gaze_capture", Constants.VoltGazeCapture);
            if (_gazeTime >= pullAt && !_gaze.Captured) Nudge(_gaze, d);
            if (_gazeTime >= grabAt && NearHold(_gaze) && Capture(_gaze))
            {
                _gaze = null;
                _gazeTime = 0f;
            }
        }
        UpdateDetector();
    }

    Magnetic BestGaze()
    {
        var cam = _camera?.Invoke();
        var eye = cam != null ? cam.GlobalPosition : _owner.GlobalPosition + Vector3.Up * 1.6f;
        var fwd = cam != null ? -cam.GlobalBasis.Z : -_owner.GlobalBasis.Z;
        if (fwd.LengthSquared() < 0.0001f) return null;
        fwd = fwd.Normalized();
        float reach = LiveTuning.Get("volt.detector_range", Constants.VoltDetectorRange);
        float best = Mathf.DegToRad(26f);
        Magnetic pick = null;
        foreach (var mark in Magnetic.All)
        {
            if (!GodotObject.IsInstanceValid(mark) || mark.Captured || mark.Subject == null || !mark.Subject.IsInsideTree()) continue;
            var to = mark.Subject.GlobalPosition - eye;
            if (to.Length() > reach || to.LengthSquared() < 0.01f) continue;
            float ang = fwd.AngleTo(to);
            if (ang < best) { best = ang; pick = mark; }
        }
        return pick;
    }

    void Detach(Magnetic mark)
    {
        var sub = mark.Subject;
        if (sub == null || sub.GetParent() == World) return;
        if (sub.GetParent() is TrainingDummy dummy) mark.GearBody = dummy;
        var at = sub.GlobalPosition;
        sub.GetParent()?.RemoveChild(sub);
        World.AddChild(sub);
        sub.TopLevel = true;
        sub.GlobalPosition = at;
        if (sub is RigidBody3D rb)
        {
            rb.Freeze = true;
            rb.LinearVelocity = Vector3.Zero;
            rb.AngularVelocity = Vector3.Zero;
        }
    }

    void Nudge(Magnetic mark, float d)
    {
        Detach(mark);
        var body = mark.Subject;
        if (body == null) return;
        float piece = PieceRadius(body);
        var hold = HoldPoint(piece);
        var to = hold - body.GlobalPosition;
        if (to.LengthSquared() < 0.0004f) return;
        float speed = ScalePower(LiveTuning.Get("volt.pull_speed", Constants.VoltPullSpeed));
        float step = speed * d;
        var next = to.Length() <= step ? hold : body.GlobalPosition + to.Normalized() * step;
        next = OutsideCapsule(next, piece);
        next = StopShort(body, body.GlobalPosition, next, piece, mark.GearBody);
        next = OutsideCapsule(next, piece);
        if (body is RigidBody3D rb && !rb.Freeze)
        {
            rb.Sleeping = false;
            rb.LinearVelocity = (next - body.GlobalPosition) / Mathf.Max(d, 0.001f);
        }
        else body.GlobalPosition = next;
    }

    bool Capture(Magnetic mark)
    {
        int max = Mathf.RoundToInt(LiveTuning.Get("volt.capture_max", Constants.VoltCaptureMax));
        if (mark == null || mark.Captured || _captured.Count >= max) return false;
        var sub = mark.Subject;
        if (sub == null) return false;
        Detach(mark);
        var gear = mark.GearBody;
        if (gear != null && GodotObject.IsInstanceValid(gear))
        {
            if (mark.Armor) gear.StripGear(armor: true);
            if (mark.Weapon) gear.StripGear(armor: false);
        }
        if (sub is RigidBody3D rb)
        {
            rb.Freeze = true;
            rb.LinearVelocity = Vector3.Zero;
            rb.AngularVelocity = Vector3.Zero;
        }
        mark.Captured = true;
        mark.CapturedAge = 0f;
        Compress(mark);
        _captured.Add(mark);
        return true;
    }

    Vector3 HoldPoint(float pieceRadius)
    {
        float gap = LiveTuning.Get("volt.hold_gap", Constants.VoltHoldGap);
        float stand = Constants.CapsuleRadius + pieceRadius + gap;
        return _owner.GlobalPosition + Vector3.Up * 1.15f + _owner.GlobalBasis.X * stand;
    }

    static float PieceRadius(Node3D body)
    {
        float r = 0.2f;
        if (body == null) return r;
        foreach (var child in body.GetChildren())
            if (child is CollisionShape3D shape)
            {
                if (shape.Shape is SphereShape3D sphere) r = Mathf.Max(r, sphere.Radius);
                else if (shape.Shape is BoxShape3D box) r = Mathf.Max(r, box.Size.Length() * 0.5f);
            }
        return r;
    }

    bool NearHold(Magnetic mark)
    {
        var body = mark?.Subject;
        if (body == null) return false;
        return body.GlobalPosition.DistanceTo(HoldPoint(PieceRadius(body))) <= 0.45f;
    }

    Vector3 OutsideCapsule(Vector3 next, float pieceRadius)
    {
        float gap = LiveTuning.Get("volt.hold_gap", Constants.VoltHoldGap);
        float stand = Constants.CapsuleRadius + pieceRadius + gap;
        var flat = new Vector2(next.X - _owner.GlobalPosition.X, next.Z - _owner.GlobalPosition.Z);
        if (flat.Length() >= stand) return next;
        if (flat.LengthSquared() < 0.0001f) flat = new Vector2(_owner.GlobalBasis.X.X, _owner.GlobalBasis.X.Z);
        if (flat.LengthSquared() < 0.0001f) flat = Vector2.Right;
        flat = flat.Normalized() * stand;
        return new Vector3(_owner.GlobalPosition.X + flat.X, next.Y, _owner.GlobalPosition.Z + flat.Y);
    }

    Vector3 StopShort(Node3D body, Vector3 from, Vector3 to, float radius, Node3D ignore)
    {
        var space = _owner.GetWorld3D()?.DirectSpaceState;
        if (space == null || from.DistanceSquaredTo(to) < 0.00001f) return to;
        using var query = new PhysicsShapeQueryParameters3D
        {
            Shape = new SphereShape3D { Radius = Mathf.Max(0.05f, radius) },
            Transform = new Transform3D(Basis.Identity, from),
            Motion = to - from,
            CollisionMask = uint.MaxValue,
        };
        var exclude = new Godot.Collections.Array<Rid>();
        if (body is CollisionObject3D piece) exclude.Add(piece.GetRid());
        if (ignore is CollisionObject3D other) exclude.Add(other.GetRid());
        if (exclude.Count > 0) query.Exclude = exclude;
        float safe = space.CastMotion(query)[0];
        if (safe <= 0.05f || safe >= 0.98f) return to;
        return from + (to - from) * Mathf.Max(0f, safe - 0.08f);
    }

    void Compress(Magnetic mark)
    {
        var sub = mark.Subject;
        if (sub == null || sub.GetNodeOrNull("RailBall") != null) return;
        foreach (var child in sub.GetChildren())
            if (child is MeshInstance3D mesh) mesh.Visible = false;
        sub.AddChild(new MeshInstance3D
        {
            Name = "RailBall",
            Mesh = new SphereMesh { Radius = 0.11f, Height = 0.22f },
            MaterialOverride = PolarityFx.Glow(PolarityVisuals.Color(Polarity.Electrostatic), 1.6f, 0.9f),
        });
        if (sub is PhysicsBody3D co && _owner is PhysicsBody3D player)
        {
            co.AddCollisionExceptionWith(player);
            mark.SavedLayer = co.CollisionLayer;
            mark.SavedMask = co.CollisionMask;
            mark.SavedCollision = true;
            co.CollisionLayer = 0;
            co.CollisionMask = 0;
        }
    }

    void TickCaptured(float d)
    {
        float life = LiveTuning.Get("volt.capture_life", Constants.VoltCaptureLife);
        for (int i = _captured.Count - 1; i >= 0; i--)
        {
            var mark = _captured[i];
            if (mark == null || !GodotObject.IsInstanceValid(mark) || mark.Subject == null || !mark.Subject.IsInsideTree())
            {
                _captured.RemoveAt(i);
                continue;
            }
            mark.CapturedAge += d;
            if (mark.CapturedAge >= life)
            {
                Drop(mark);
                _captured.RemoveAt(i);
                continue;
            }
            var hold = HoldPoint(PieceRadius(mark.Subject)) + Vector3.Up * (i * 0.26f);
            mark.Subject.GlobalPosition = hold;
        }
    }

    /// <summary>Put stored metal back in the world. Reset uses this. The rail gun deletes the pieces instead.</summary>
    public void ReleaseShoulder()
    {
        foreach (var mark in _captured.ToArray())
            if (mark != null && GodotObject.IsInstanceValid(mark)) Drop(mark);
        _captured.Clear();
        StopRumble();
        DetectorText = "";
    }

    void Drop(Magnetic mark)
    {
        mark.Captured = false;
        mark.CapturedAge = 0f;
        var sub = mark.Subject;
        if (sub != null)
        {
            if (sub.GetNodeOrNull("RailBall") is Node ball)
            {
                sub.RemoveChild(ball);
                ball.QueueFree();
            }
            foreach (var child in sub.GetChildren())
                if (child is MeshInstance3D mesh) mesh.Visible = true;
            if (mark.SavedCollision && sub is PhysicsBody3D co)
            {
                co.CollisionLayer = mark.SavedLayer;
                co.CollisionMask = mark.SavedMask;
                if (_owner is PhysicsBody3D player) co.RemoveCollisionExceptionWith(player);
            }
        }
        mark.SavedCollision = false;
        if (sub is RigidBody3D rb) rb.Freeze = false;
    }

    void UpdateDetector()
    {
        if (_owner is PlayerController player && player.Lock.Locked)
        {
            DetectorStrength = 0f;
            DetectorText = CapturedCount > 0 ? $"SHOULDER x{CapturedCount}" : "";
            StopRumble();
            return;
        }
        float reach = LiveTuning.Get("volt.detector_range", Constants.VoltDetectorRange);
        float nearest = reach;
        var here = _owner.GlobalPosition;
        foreach (var mark in Magnetic.All)
        {
            if (!GodotObject.IsInstanceValid(mark) || mark.Captured || mark.Subject == null || !mark.Subject.IsInsideTree()) continue;
            nearest = Mathf.Min(nearest, here.DistanceTo(mark.Subject.GlobalPosition));
        }
        DetectorStrength = nearest >= reach ? 0f : 1f - nearest / reach;
        DetectorText = DetectorStrength > 0.02f
            ? $"METAL DETECTOR  {DetectorStrength * 100f:0}%"
            : CapturedCount > 0 ? $"SHOULDER x{CapturedCount}" : "";
        if (DetectorStrength > 0.02f)
        {
            RumbleWeak = DetectorStrength * 0.45f;
            RumbleStrong = DetectorStrength;
            if (Input.GetConnectedJoypads().Count > 0)
                Input.StartJoyVibration(0, RumbleWeak, RumbleStrong, 0.15f);
        }
        else StopRumble();
    }

    void StopRumble()
    {
        if (RumbleStrong <= 0f && RumbleWeak <= 0f) return;
        RumbleWeak = 0f;
        RumbleStrong = 0f;
        if (Input.GetConnectedJoypads().Count > 0) Input.StopJoyVibration(0);
    }

    void ClearCaptured()
    {
        foreach (var mark in _captured)
        {
            if (mark == null || !GodotObject.IsInstanceValid(mark) || mark.Subject == null || !mark.Subject.IsInsideTree()) continue;
            mark.Subject.GetParent()?.RemoveChild(mark.Subject);
            mark.Subject.QueueFree();
        }
        _captured.Clear();
    }

    void EndMagnetic()
    {
        LastComboName = "Magnetic control";
        Say(CapturedCount > 0 ? $"MAGNETIC CONTROL stored {CapturedCount}" : "MAGNETIC CONTROL");
    }

    void FireRail(Ctx c)
    {
        int pieces = _captured.Count;
        LastRailPieces = pieces;
        LastComboName = "Rail gun";
        if (pieces <= 0)
        {
            LastRailDamage = 0f;
            LastRailPierce = 0;
            Say("RAIL GUN needs metal.");
            return;
        }
        float dmg = ScalePower(LiveTuning.Get("volt.rail_damage", Constants.VoltRailDamage) * pieces);
        LastRailDamage = dmg;
        ClearCaptured();
        var from = CircleCenter(LastHand);
        LastCastFrom = from;
        Vector3 dir;
        if (UseRailAim)
        {
            dir = RailAim - from;
            UseRailAim = false;
        }
        else
        {
            var look = LookFromEye(LiveTuning.Get("volt.rail_range", Constants.VoltRailRange), assistLock: false);
            dir = look.End - from;
            if (dir.LengthSquared() < 0.0001f) dir = look.Dir;
        }
        if (dir.LengthSquared() < 0.0001f) dir = -_owner.GlobalBasis.Z;
        dir = dir.Normalized();
        float range = LiveTuning.Get("volt.rail_range", Constants.VoltRailRange);
        float wall = StaticAlong(from, dir, range);
        LastRailWall = wall;
        int pierced = PierceRail(from, dir, dmg, pieces, wall);
        LastRailPierce = pierced;
        var visual = new RailShot
        {
            Velocity = dir * LiveTuning.Get("volt.rail_speed", Constants.VoltRailSpeed),
            Damage = dmg,
            Pierce = pieces,
            OwnerBody = _owner,
            VisualOnly = true,
            Range = wall,
            TopLevel = true,
        };
        World.AddChild(visual);
        visual.GlobalPosition = from + dir * 0.8f;
        PolarityFx.Burst(World, from, Polarity.Electrostatic, false, 0.7f + 0.2f * pieces);
        Say($"RAIL GUN x{pieces} {dmg:0} through {pierced} wall {wall:0.0}");
    }

    /// <summary>Distance along the aim to the first static body. Characters are skipped so the shot can reach the wall behind them.</summary>
    float StaticAlong(Vector3 from, Vector3 dir, float range)
    {
        var space = _owner.GetWorld3D()?.DirectSpaceState;
        if (space == null) return range;
        var exclude = new Godot.Collections.Array<Rid>();
        if (_owner is CollisionObject3D owner) exclude.Add(owner.GetRid());
        var cursor = from + dir * 0.35f;
        var end = from + dir * range;
        for (int i = 0; i < 8; i++)
        {
            if ((end - cursor).Dot(dir) < 0.05f) return range;
            using var q = PhysicsRayQueryParameters3D.Create(cursor, end);
            q.Exclude = exclude;
            var hit = space.IntersectRay(q);
            if (hit.Count == 0) return range;
            var col = hit["collider"].AsGodotObject() as Node;
            var at = (Vector3)hit["position"];
            float along = Mathf.Max(0.4f, (at - from).Dot(dir));
            bool character = col != null && (HealthComponent.FindOn(col) != null || col is CharacterBody3D);
            if (!character) return along;
            if (col is CollisionObject3D body) exclude.Add(body.GetRid());
            cursor = at + dir * 0.25f;
        }
        return range;
    }

    int PierceRail(Vector3 from, Vector3 dir, float dmg, int pieces, float wall)
    {
        float range = Mathf.Min(LiveTuning.Get("volt.rail_range", Constants.VoltRailRange), wall);
        LastStruck.Clear();
        LastRailBlock = "";
        var line = new List<(float along, StatusHost host, HealthComponent hp)>();
        foreach (var host in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(host) || !GodotObject.IsInstanceValid(host.Body) || host.Body == _owner || host.IsAlly) continue;
            var p = host.Body.GlobalPosition;
            float along = (p - from).Dot(dir);
            // The body center can sit just past the wall face. Keep anyone whose chest is still in front of it.
            if (along < 0.6f || along > range - 0.05f) continue;
            if (p.DistanceTo(from + dir * along) > 1.25f) continue;
            var hp = HealthComponent.FindOn(host.Body);
            if (hp == null || hp.IsDead) continue;
            if (host.Body is PlayerController player && player.Embodied.StopsProjectiles)
            {
                player.Caster?.NoteDeflect();
                LastRailBlock = player.Name;
                break;
            }
            line.Add((along, host, hp));
        }
        int pierced = 0;
        foreach (var hit in line.OrderBy(h => h.along))
        {
            if (pierced >= pieces) break;
            hit.hp.Damage(dmg, _owner);
            hit.host.Apply(StatusIds.Stunned);
            LastStruck.Add(hit.host.Body);
            if (LastRailBlock.Length == 0) LastRailBlock = hit.host.Body.Name;
            pierced++;
        }
        if (pierced == 0 && LastRailBlock.Length == 0) LastRailBlock = "none";
        return pierced;
    }

    public void DeliverArc(PyreShot shot, Node hit, Vector3 normal)
    {
        Vector3 at = shot.IsInsideTree() ? shot.GlobalPosition : shot.Point;
        LastHitPoint = at;
        LastTarget = hit as Node3D;
        LastStruck.Clear();
        LastSplashed = 0;
        LastImpactDamage = 0f;
        LastConducted = 0;
        var host = StatusHost.FindOn(hit);
        float potency = Mathf.Clamp(shot.Charge, 0f, 1f);
        _pot = Potency(potency) * (Lent(Polarity.Electrostatic) ? 0.5f : 1f);
        LastPotency = _pot;
        float raw = Mathf.Lerp(LiveTuning.ShockDamageMin, LiveTuning.ShockDamageMax, potency) * _pot;
        bool metalOrLiving = host != null && (host.Living || host.Material == MaterialKind.Metal || host.Profile.Conductive);
        if (host != null && FriendlyFire.Hurts(host) && metalOrLiving)
        {
            var hp = HealthComponent.FindOn(host.Body);
            if (hp != null && !hp.IsDead)
            {
                float dealt = ScalePower(raw * WetBonus(host)) * FriendlyFire.Scale(host);
                hp.Damage(dealt, _owner);
                host.Apply(StatusIds.Stunned);
                PartStatus.Land(hit, at, _owner.GlobalPosition, PartStatus.Kind.Shock, _owner);   // 12/10: the limb it met
                LastImpactDamage = dealt;
                LastStruck.Add(host.Body);
            }
        }
        if (host != null) Conduct(at, host, LastImpactDamage > 0f ? LastImpactDamage : ScalePower(raw));
        float gate = LiveTuning.Get("volt.splash_charge", Constants.VoltSplashCharge);
        float splashR = LiveTuning.Get("volt.splash_radius", Constants.VoltSplashRadius);
        float splashCharge = shot.Bar > 0f ? shot.Bar : shot.Charge;
        LastComboRadius = splashCharge > gate ? splashR : 0f;
        if (splashCharge > gate)
        {
            float splash = LiveTuning.Get("volt.splash_damage", Constants.VoltSplashDamage);
            foreach (var other in StatusHost.All.ToArray())
            {
                if (!GodotObject.IsInstanceValid(other) || other.Body == null || other.Body == _owner || other.Body == hit || !FriendlyFire.Hurts(other)) continue;
                if (!other.Living && other.Material != MaterialKind.Metal && !other.Profile.Conductive) continue;
                if (other.Body.GlobalPosition.DistanceTo(at) > splashR) continue;
                var hp = HealthComponent.FindOn(other.Body);
                if (hp == null || hp.IsDead) continue;
                hp.Damage(ScalePower(splash * WetBonus(other)) * FriendlyFire.Scale(other), _owner);
                other.Apply(StatusIds.Stunned);
                LastSplashed++;
            }
        }
        PolarityFx.Burst(World, at, Polarity.Electrostatic, false, 0.7f + potency);
        Say($"ARC FLASH {LastImpactDamage:0} splash {LastSplashed}");
    }

    void TickLightning(float d, bool held)
    {
        float limit = LiveTuning.Get("volt.lightning_seconds", Constants.VoltLightningSeconds);
        if (!held) { _flameSpent = false; StopFlame(); return; }
        if (_flameT >= limit) { StopFlame(true); return; }
        float pct = LiveTuning.Get("volt.lightning_pool", Constants.VoltLightningPool);
        if (!DebugSettings.UnlimitedPowers && !_energy.TrySpendEnergy(Constants.EnergyMax * (pct / 100f) * d, Polarity.Electrostatic))
        {
            StopFlame();
            Say("Force lightning stops. Not enough Ramiri.");
            return;
        }
        _flameT += d;
        _flameTick -= d;
        float range = LiveTuning.Get("volt.lightning_range", Constants.VoltLightningRange);
        var line = BeamLine(_flameHand, range);
        var from = line.From;
        var to = line.To;
        ShowFlameBeam(from, to);
        if (_flameTick > 0f) return;
        _flameTick = LiveTuning.Get("volt.lightning_tick", Constants.VoltLightningTick);
        OnReach?.Invoke(Polarity.Electrostatic, 0f, to, Vector3.Up, true);
        float dmg = ScalePower(LiveTuning.Get("volt.lightning_damage", Constants.VoltLightningDamage));
        float chain = LiveTuning.Get("volt.lightning_chain", Constants.VoltLightningChain);
        var hitHosts = new List<StatusHost>();
        foreach (var host in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(host) || !GodotObject.IsInstanceValid(host.Body) || host.Body == _owner || !FriendlyFire.Hurts(host)) continue;
            var p = host.Body.GlobalPosition + Vector3.Up * 1.05f;
            if (DistanceToSegment(p, from, to) > 0.75f) continue;
            ShockBolt(host, dmg, conduct: true);
            hitHosts.Add(host);
        }
        int jumps = 0;
        // Playtest 12/10 (Oriid): the lightning chains on from each body it reaches, not just one jump from the first.
        int maxJumps = Mathf.RoundToInt(LiveTuning.Get("volt.lightning_hops", Constants.VoltLightningHops));
        for (int qi = 0; qi < hitHosts.Count && jumps < maxJumps; qi++)
        {
            var host = hitHosts[qi];
            if (!GodotObject.IsInstanceValid(host) || host.Body == null) continue;
            StatusHost next = null;
            float best = chain;
            foreach (var other in StatusHost.All.ToArray())
            {
                if (!GodotObject.IsInstanceValid(other) || !GodotObject.IsInstanceValid(other.Body) || other.Body == _owner || !FriendlyFire.Hurts(other) || hitHosts.Contains(other) || other == host) continue;
                if (!other.Living && other.Material != MaterialKind.Metal && !other.Profile.Conductive) continue;
                float dist = other.Body.GlobalPosition.DistanceTo(host.Body.GlobalPosition);
                if (dist < best) { best = dist; next = other; }
            }
            if (next == null) continue;
            ShockBolt(next, dmg);
            hitHosts.Add(next);
            PolarityFx.Arc(World, host.Body.GlobalPosition + Vector3.Up, next.Body.GlobalPosition + Vector3.Up, PolarityVisuals.Color(Polarity.Electrostatic), 0.35f);
            jumps++;
        }
        if (jumps > LastChainJumps) LastChainJumps = jumps;
    }

    void ShockBolt(StatusHost host, float dmg, bool conduct = false)
    {
        var hp = HealthComponent.FindOn(host.Body);
        if (hp == null || hp.IsDead) return;
        float dealt = dmg * WetBonus(host) * FriendlyFire.Scale(host);
        hp.Damage(dealt, _owner);
        host.Apply(StatusIds.Stunned);
        LastTarget = host.Body;
        if (!LastStruck.Contains(host.Body)) LastStruck.Add(host.Body);
        if (conduct) Conduct(host.Body.GlobalPosition, host, dealt);
    }

    /// <summary>
    /// One hop. A conductive body, or a wet one, passes the shock to other bodies within the conduct radius.
    /// Falloff is linear to the edge. Those neighbors do not pass it on again.
    /// </summary>
    void Conduct(Vector3 at, StatusHost source, float damage)
    {
        LastConducted = 0;
        if (source == null || damage <= 0.5f || World == null) return;
        float cond = MaterialProfiles.Electrical(source.Material);
        if (source.Has(StatusIds.Wet))
            cond = Mathf.Max(cond, LiveTuning.Get("mat.wet.elec", Constants.VoltWetConduct));
        if (cond < LiveTuning.Get("volt.conduct_min", Constants.VoltConductMin)) return;
        float radius = LiveTuning.Get("volt.conduct_radius", Constants.VoltConductRadius);
        foreach (var other in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(other) || other == source || !GodotObject.IsInstanceValid(other.Body)) continue;
            if (other.Body == _owner || !FriendlyFire.Hurts(other)) continue;
            float dist = other.Body.GlobalPosition.DistanceTo(at);
            if (dist > radius) continue;
            float fall = 1f - dist / Mathf.Max(0.05f, radius);
            float share = damage * cond * fall;
            if (share < 0.5f) continue;
            var hp = HealthComponent.FindOn(other.Body);
            if (hp == null || hp.IsDead) continue;
            hp.Damage(share, _owner);
            other.Apply(StatusIds.Stunned);
            LastConducted++;
            if (!LastStruck.Contains(other.Body)) LastStruck.Add(other.Body);
            PolarityFx.Arc(World, at + Vector3.Up * 0.4f, other.Body.GlobalPosition + Vector3.Up * 0.9f,
                PolarityVisuals.Color(Polarity.Electrostatic), 0.45f);
        }
    }

    static float WetBonus(StatusHost host)
        => host != null && host.Has(StatusIds.Wet) ? LiveTuning.Get("volt.wet_bonus", Constants.VoltWetBonus) : 1f;
}
