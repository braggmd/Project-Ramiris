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
            if (_gazeTime >= pullAt && _gazeTime < grabAt) Nudge(_gaze, d);
            if (_gazeTime >= grabAt && Capture(_gaze))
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
        var to = _owner.GlobalPosition + Vector3.Up * 1.45f - body.GlobalPosition;
        if (to.LengthSquared() < 0.05f) return;
        float speed = ScalePower(LiveTuning.Get("volt.pull_speed", Constants.VoltPullSpeed));
        var dir = to.Normalized();
        if (body is RigidBody3D rb && !rb.Freeze)
        {
            rb.Sleeping = false;
            rb.LinearVelocity = dir * speed;
        }
        else body.GlobalPosition += dir * speed * d;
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
        _captured.Add(mark);
        return true;
    }

    void TickCaptured(float d)
    {
        float life = LiveTuning.Get("volt.capture_life", Constants.VoltCaptureLife);
        var shoulder = _owner.GlobalPosition + Vector3.Up * 1.62f + _owner.GlobalBasis.X * 0.32f;
        float rad = _captured.Count >= 3 ? 0.22f : _captured.Count == 2 ? 0.38f : 0.26f;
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
            float ang = _clock * 2.6f + i * Mathf.Tau / Mathf.Max(1, _captured.Count);
            mark.Subject.GlobalPosition = shoulder + new Vector3(Mathf.Cos(ang) * rad, 0.06f * Mathf.Sin(ang * 2f), Mathf.Sin(ang) * rad);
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

    static void Drop(Magnetic mark)
    {
        mark.Captured = false;
        mark.CapturedAge = 0f;
        if (mark.Subject is RigidBody3D rb) rb.Freeze = false;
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
        var from = HandPos(Hand.Right);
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
            var q = PhysicsRayQueryParameters3D.Create(cursor, end);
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
        _pot = Potency(potency);
        LastPotency = _pot;
        float raw = Mathf.Lerp(LiveTuning.ShockDamageMin, LiveTuning.ShockDamageMax, potency) * _pot;
        if (host != null && !host.IsAlly)
        {
            var hp = HealthComponent.FindOn(host.Body);
            if (hp != null && !hp.IsDead)
            {
                float dealt = ScalePower(raw * WetBonus(host));
                hp.Damage(dealt, _owner);
                host.Apply(StatusIds.Stunned);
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
                if (!GodotObject.IsInstanceValid(other) || other.Body == null || other.Body == _owner || other.Body == hit || other.IsAlly) continue;
                if (other.Body.GlobalPosition.DistanceTo(at) > splashR) continue;
                var hp = HealthComponent.FindOn(other.Body);
                if (hp == null || hp.IsDead) continue;
                hp.Damage(ScalePower(splash * WetBonus(other)), _owner);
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
        if (!DebugSettings.UnlimitedPowers && !_energy.TrySpendEnergy(Constants.EnergyMax * (pct / 100f) * d))
        {
            StopFlame();
            Say("Force lightning stops. Not enough Ramiris.");
            return;
        }
        _flameT += d;
        _flameTick -= d;
        var from = HandPos(_flameHand);
        float range = LiveTuning.Get("volt.lightning_range", Constants.VoltLightningRange);
        var look = LookFromEye(range, assistLock: false);
        var dir = look.End - from;
        if (dir.LengthSquared() < 0.0001f) dir = look.Dir;
        dir = dir.Normalized();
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
        _flameTick = LiveTuning.Get("volt.lightning_tick", Constants.VoltLightningTick);
        float dmg = ScalePower(LiveTuning.Get("volt.lightning_damage", Constants.VoltLightningDamage));
        float chain = LiveTuning.Get("volt.lightning_chain", Constants.VoltLightningChain);
        var hitHosts = new List<StatusHost>();
        foreach (var host in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(host) || !GodotObject.IsInstanceValid(host.Body) || host.Body == _owner || host.IsAlly) continue;
            var p = host.Body.GlobalPosition + Vector3.Up * 1.05f;
            if (DistanceToSegment(p, from, to) > 0.75f) continue;
            ShockBolt(host, dmg, conduct: true);
            hitHosts.Add(host);
        }
        int jumps = 0;
        foreach (var host in hitHosts.ToArray())
        {
            if (!GodotObject.IsInstanceValid(host) || host.Body == null) continue;
            StatusHost next = null;
            float best = chain;
            foreach (var other in StatusHost.All.ToArray())
            {
                if (!GodotObject.IsInstanceValid(other) || !GodotObject.IsInstanceValid(other.Body) || other.IsAlly || hitHosts.Contains(other) || other == host) continue;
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
        float dealt = dmg * WetBonus(host);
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
            if (other.Body == _owner || other.IsAlly) continue;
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
