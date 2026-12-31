using System;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Movement;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Levels;

/// <summary>12/31 [DRAFT - Claude, PROTOTYPE numbers]: the hover bike, a ride that works anywhere there is ground (World Frame III: the race is a vehicle
/// section in the spirit of Jak and Daxter's). A brass and wood skiff on a pale crystal keel (Ring_tower_Overtime_crowds_art_v1_OPTION.md).
///
///   Forward and back   the throttle and the brake; from a stand, back is a slow reverse. Left and right steer. It slides a little: the nose turns
///                      first and the way it is going follows (BikeGrip).
///   Jump               a kick from the keel: over a low wall, a cart's shafts, a line across the road.
///   Use                off it, or on it when standing beside it. It stays where it was left.
///   The view           is the player's own and turns with the bike; look aside and it comes back by itself. Every power works from the saddle.
///   Water, grass       the host says how fast each ground lets it go (TopSpeed). Walls stop it: a glancing touch slides along, a square one throws it back.
/// The player's body is carried through PlayerController.Saddle. Numbers: Constants Bike*. Tests: tag overtime.</summary>
public partial class HoverBike : Node3D
{
    public PlayerController Rider { get; private set; }
    public bool Ridden => Rider != null;
    public float Speed { get; private set; }
    public float Yaw { get; private set; }
    public float Lift { get; private set; }                       // m over its hover: the kick
    public Vector3 Moving { get; private set; }                   // m/s, the way it is really going
    public int Bumps { get; private set; }
    public int Kicks { get; private set; }
    public float Snagged { get; private set; }                    // s the keel is still held
    /// <summary>The host's word on the ground at a point: the speed the bike can hold there.</summary>
    public Func<Vector3, float> TopSpeed = _ => Constants.BikeTop;
    /// <summary>The bike ran into somebody at this speed. True: it goes on through them.</summary>
    public Func<EnemyAI, float, bool> Rammed;
    public Action<float> Bumped;
    /// <summary>The host's word that the rider may stay in the saddle or get off (cards, the end).</summary>
    public bool Locked;
    public Vector3 Forward => new(-Mathf.Sin(Yaw), 0f, -Mathf.Cos(Yaw));

    Node3D _body, _wake; SpotLight3D _lamp; float _rise, _ground, _lean, _t, _kickRest, _lookHeld, _pitch, _steer; Func<HumanRig, float, bool> _pose; bool _useWas;
    PhysicsRayQueryParameters3D _ray;

    public static HoverBike Stand(Node parent, Vector3 at, float yaw)
    {
        var b = new HoverBike { Name = "HoverBike", Yaw = yaw }; parent.AddChild(b); b.GlobalPosition = at; b.Rotation = new(0f, yaw, 0f); b._ground = at.Y; b.Build(); return b;
    }

    // ------------------------------------------------------------------ the thing itself
    static MeshInstance3D Part(Node3D on, Mesh mesh, Vector3 at, Material m, Vector3 rot = default) { var n = new MeshInstance3D { Mesh = mesh, MaterialOverride = m, Position = at, RotationDegrees = rot }; on.AddChild(n); return n; }
    static BoxMesh Cube(float x, float y, float z) => new() { Size = new(x, y, z) };
    static StandardMaterial3D Plain(string c, float rough, float metal = 0f) => new() { AlbedoColor = new Color(c), Roughness = rough, Metallic = metal };
    static StandardMaterial3D Glow(string c, float power, float alpha = 1f) => new() { AlbedoColor = new Color(c) with { A = alpha }, EmissionEnabled = true, Emission = new Color(c), EmissionEnergyMultiplier = power, Transparency = alpha < 1f ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled };
    void Build()
    {
        AddChild(_body = new Node3D { Name = "Hull", Position = Vector3.Up * Constants.BikeHover });
        var wood = Plain("#6B4A30", 0.7f); var dark = Plain("#3E2C20", 0.8f); var brass = Plain("#B08A46", 0.35f, 0.75f); var keel = Glow("#BFE4F2", 1.7f);
        // a narrow hull: planks between two brass rails, a raised prow, a seat, the keel slung under it
        Part(_body, Cube(0.42f, 0.2f, 2.3f), new(0f, 0.2f, 0.05f), wood); Part(_body, Cube(0.3f, 0.1f, 1.9f), new(0f, 0.07f, 0.1f), dark);
        foreach (float s in new[] { -1f, 1f })
        {
            Part(_body, new CylinderMesh { TopRadius = 0.035f, BottomRadius = 0.035f, Height = 2.3f, RadialSegments = 8 }, new(s * 0.23f, 0.3f, 0.05f), brass, new(90f, 0f, 0f));
            Part(_body, Cube(0.62f, 0.04f, 0.5f), new(s * 0.48f, 0.12f, 0.75f), brass, new(0f, s * 24f, s * -14f)); Part(_body, Cube(0.05f, 0.34f, 0.46f), new(s * 0.76f, 0.2f, 0.86f), wood, new(-16f, 0f, 0f));   // side fins
            Part(_body, Cube(0.2f, 0.04f, 0.34f), new(s * 0.32f, 0.06f, -0.12f), brass);   // foot plates
            Part(_body, new CylinderMesh { TopRadius = 0.022f, BottomRadius = 0.022f, Height = 0.34f, RadialSegments = 6 }, new(s * 0.2f, 0.86f, -0.56f), dark, new(0f, 0f, 90f));
        }
        Part(_body, new PrismMesh { Size = new(0.42f, 0.8f, 0.3f) }, new(0f, 0.34f, -1.36f), wood, new(-64f, 0f, 0f)); Part(_body, Cube(0.1f, 0.12f, 0.8f), new(0f, 0.46f, -1.3f), brass, new(24f, 0f, 0f));
        Part(_body, Cube(0.07f, 0.62f, 0.07f), new(0f, 0.58f, -0.62f), brass, new(14f, 0f, 0f)); Part(_body, Cube(0.34f, 0.12f, 0.72f), new(0f, 0.38f, 0.3f), Plain("#7A3E2A", 0.85f)); Part(_body, Cube(0.3f, 0.16f, 0.12f), new(0f, 0.48f, 0.68f), Plain("#7A3E2A", 0.85f));
        Part(_body, new PrismMesh { Size = new(0.22f, 1.7f, 0.2f) }, new(0f, -0.1f, 0.05f), keel, new(90f, 0f, 0f)); Part(_body, new SphereMesh { Radius = 0.11f, Height = 0.22f, RadialSegments = 12, Rings = 6 }, new(0f, 0.6f, -0.98f), Glow("#FFE2A8", 2.6f));
        _body.AddChild(_lamp = new SpotLight3D { Position = new(0f, 0.7f, -1.1f), RotationDegrees = new(-7f, 0f, 0f), LightColor = new Color("#FFE0B0"), LightEnergy = 5f, SpotRange = 46f, SpotAngle = 30f, SpotAttenuation = 0.7f });
        _body.AddChild(new OmniLight3D { Position = new(0f, -0.1f, 0.2f), LightColor = new Color("#A8D8F0"), LightEnergy = 0.9f, OmniRange = 4.5f });
        AddChild(_wake = new Node3D { Name = "Wake", Visible = false }); foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 3; i++) Part(_wake, Cube(0.1f + i * 0.09f, 0.01f, 1.6f), new(s * (0.2f + i * 0.24f), 0.07f, 1.6f + i * 1.3f), Glow("#A8DCF4", 1.1f - i * 0.3f, 0.34f - i * 0.09f), new(0f, s * 8f, 0f));
    }

    // ------------------------------------------------------------------ on and off
    public bool Near(PlayerController p) => p != null && new Vector2(p.GlobalPosition.X - GlobalPosition.X, p.GlobalPosition.Z - GlobalPosition.Z).Length() < Constants.BikeReach && Mathf.Abs(p.GlobalPosition.Y - GlobalPosition.Y) < 1.8f;
    public void Mount(PlayerController p)
    {
        if (Ridden || p == null) return;
        Rider = p; p.ClearCrouch(); p.TeleportTo(Seat, Yaw); p.Saddle = Carry; p.SaddleYaw = Yaw; _useWas = true; Speed = 0f; Moving = Vector3.Zero;
        if (p.Rig is HumanRig r && IsInstanceValid(r)) { _pose ??= (rig, _) => Sit(rig); r.PoseOverlay = _pose; }
        Remiris.Audio.AudioHooks.Play("hover_start", GlobalPosition);
    }
    public void Dismount(bool beside = true)
    {
        var p = Rider; Rider = null; Snagged = 0f; if (p == null || !IsInstanceValid(p)) return;
        p.Saddle = null; p.SaddleYaw = null; if (p.Rig is HumanRig r && IsInstanceValid(r) && r.PoseOverlay == _pose) { r.PoseOverlay = null; r.SetRoot(Vector3.Zero, Vector3.Zero); }
        if (!beside) return;
        var side = new Vector3(Mathf.Cos(Yaw), 0f, -Mathf.Sin(Yaw)); if (Hits(GlobalPosition + Vector3.Up * 0.8f, side * 1.2f, out _, out _)) side = -side;
        p.TeleportTo(GlobalPosition + side * 0.95f + Vector3.Up * 0.05f, p.Rotation.Y); p.Velocity = Moving * 0.25f;
    }
    public void Place(Vector3 at, float yaw) { GlobalPosition = at; Yaw = yaw; Rotation = new(0f, yaw, 0f); _ground = at.Y; Speed = Lift = _rise = Snagged = 0f; Moving = Vector3.Zero; if (Ridden) { Rider.TeleportTo(Seat, yaw); Rider.SaddleYaw = yaw; } }
    Vector3 Seat => GlobalPosition + Vector3.Up * (Constants.BikeHover + Lift + 0.12f);
    public override void _ExitTree() => Dismount(false);

    // ------------------------------------------------------------------ the ride
    float? _autoThrottle; float _autoSteer; bool _autoKick;
    /// <summary>Pictures, tests: these hands on the bars (null: the rider's own).</summary>
    public void Auto(float? throttle, float steer, bool kick) { _autoThrottle = throttle; _autoSteer = steer; _autoKick = kick; }
    public void Push(float speed) { Speed = speed; Moving = Forward * speed; }
    void Carry(float d, MoveInput mi)
    {
        if (Rider == null) return;
        if (Rider.Health.IsDead) { Dismount(false); return; }
        bool use = Input.IsActionPressed(InputActions.Use), off = use && !_useWas; _useWas = use;
        if (off && !Locked && Speed < Constants.BikeOffAt) { Dismount(); return; }
        if (_autoThrottle is { } th) { bool k = _autoKick; _autoKick = false; Step(d, th, _autoSteer, k); return; }
        Step(d, -mi.Move.Y, mi.Move.X, mi.JumpPressed);
    }
    /// <summary>Something has hold of the keel: down to a crawl, and no more than that for a while.</summary>
    public void Snag(float seconds) { Snagged = Mathf.Max(Snagged, seconds); Speed = Mathf.Min(Speed, Constants.BikeSnag); Moving = Moving.LimitLength(Constants.BikeSnag); }
    public void Slow(float keep) { Speed *= keep; Moving *= keep; }

    /// <summary>One physics step. Throttle -1..1, steer -1..1 (right is +).</summary>
    public void Step(float d, float throttle, float steer, bool kick)
    {
        _t += d; _kickRest -= d; Snagged = Mathf.Max(0f, Snagged - d); float top = Snagged > 0f ? Constants.BikeSnag : TopSpeed(GlobalPosition);
        if (throttle > 0.05f) Speed = Speed < 0f ? Speed + Constants.BikeBrake * d : Speed > top ? Mathf.MoveToward(Speed, top, Constants.BikeDrag * d) : Mathf.Min(top, Speed + Constants.BikeAccel * throttle * (1.25f - 0.5f * Mathf.Max(0f, Speed) / Constants.BikeTop) * d);
        else if (throttle < -0.05f) Speed = Mathf.Max(-Constants.BikeBack, Speed - (Speed > 0f ? Constants.BikeBrake : Constants.BikeAccel) * -throttle * d);
        else Speed = Mathf.MoveToward(Speed, 0f, (Speed > top ? Constants.BikeDrag : Constants.BikeCoast) * d);
        _steer = Mathf.MoveToward(_steer, steer, 7f * d); float turn = _steer * Constants.BikeTurn * Mathf.Lerp(1.25f, 0.8f, Mathf.Clamp(Speed / Constants.BikeTop, 0f, 1f)) * d; Yaw = Mathf.Wrap(Yaw - turn, -Mathf.Pi, Mathf.Pi);
        Moving = Moving.Lerp(Forward * Speed, 1f - Mathf.Exp(-Constants.BikeGrip * d));
        if (kick && _kickRest <= 0f && Lift <= 0.02f) { _rise = Constants.BikeKick; _kickRest = Constants.BikeKickRest; Kicks++; Remiris.Audio.AudioHooks.Play("dodge", GlobalPosition); }
        if (_rise != 0f || Lift > 0f) { _rise -= Constants.BikeFall * d; Lift += _rise * d; if (Lift <= 0f) { Lift = 0f; _rise = 0f; } }
        Move(d); if (Rider == null) return;   // (a host may put the rider off as it lands)
        // the look: lean into the turn, nose up under power
        _lean = Mathf.Lerp(_lean, -_steer * 0.42f * Mathf.Clamp(Speed / 18f, 0f, 1f), 1f - Mathf.Exp(-7f * d)); _pitch = Mathf.Lerp(_pitch, (throttle > 0f && Speed < top - 2f ? 0.1f : throttle < 0f && Speed > 1f ? -0.09f : 0f) + _rise * 0.03f, 1f - Mathf.Exp(-6f * d));
        // the rider goes along; the view turns with the bike and comes back to it when left alone
        Rider.GlobalPosition = Seat; Rider.Velocity = Moving; Rider.SaddleYaw = Yaw; Rider.RotateY(-turn);
        bool looking = Input.GetVector(InputActions.LookLeft, InputActions.LookRight, InputActions.LookUp, InputActions.LookDown).Length() > 0.15f || Input.GetLastMouseVelocity().Length() > 60f || Rider.Lock is { Locked: true };
        _lookHeld = looking ? Constants.BikeLookHold : Mathf.Max(0f, _lookHeld - d); if (_lookHeld <= 0f) Rider.RotateY(Mathf.Wrap(Yaw - Rider.Rotation.Y, -Mathf.Pi, Mathf.Pi) * (1f - Mathf.Exp(-Constants.BikeLookBack * d)));
    }
    void Move(float d)
    {
        var go = Moving * d; float speed = Moving.Length();
        if (speed > 0.05f)
        {
            var dir = Moving / speed; float nose = Speed >= 0f ? 1.35f : 1.1f;
            foreach (float side in new[] { 0f, -0.5f, 0.5f })
            {
                var from = GlobalPosition + Vector3.Up * (Constants.BikeHover + Lift + 0.05f) + new Vector3(-dir.Z, 0f, dir.X) * side; if (!Hits(from, go + dir * nose, out var who, out var n)) continue;
                if (who is EnemyAI e) { if (Rammed?.Invoke(e, speed) != false) { go = Moving * d; continue; } go = Vector3.Zero; Speed *= -0.2f; Moving *= -0.2f; break; }
                n = (n with { Y = 0f }).Normalized(); if (n == Vector3.Zero) continue; float into = -dir.Dot(n);
                if (into < Constants.BikeGlance)
                {   // along it, the nose brought round
                    var along = (dir + n * into).Normalized(); Moving = along * speed * (1f - into * 0.4f); Speed = Mathf.Sign(Speed) * Moving.Length(); if (Speed > 0f) Yaw = Mathf.LerpAngle(Yaw, Mathf.Atan2(-along.X, -along.Z), 0.35f); go = Moving * d + n * 0.03f; break;
                }
                Bumps++; if (speed > 5f) { Bumped?.Invoke(speed); Remiris.Audio.AudioHooks.Play("rock_impact", GlobalPosition); }
                Moving = n * Mathf.Min(7f, speed * 0.3f); Speed = 0f; go = n * 0.12f; break;
            }
        }
        var at = GlobalPosition + go; _ray = PhysicsRayQueryParameters3D.Create(at + Vector3.Up * 1.2f, at + Vector3.Down * 4f); _ray.Exclude = Skip; var hit = GetWorld3D().DirectSpaceState.IntersectRay(_ray);
        if (hit.Count > 0 && hit["collider"].AsGodotObject() is not EnemyAI) { float y = ((Vector3)hit["position"]).Y; if (Lift > 0f) { float drop = _ground - y; if (Mathf.Abs(drop) > 0.05f) Lift = Mathf.Max(0f, Lift + drop); _ground = y; } else _ground = Mathf.Lerp(_ground, y, 1f - Mathf.Exp(-14f * d)); }
        GlobalPosition = new(at.X, _ground, at.Z); Rotation = new(0f, Yaw, 0f);
    }
    Godot.Collections.Array<Rid> Skip => Rider != null && IsInstanceValid(Rider) ? new() { Rider.GetRid() } : new();
    bool Hits(Vector3 from, Vector3 along, out GodotObject who, out Vector3 n)
    {
        who = null; n = Vector3.Zero; if (!IsInsideTree()) return false; using var q = PhysicsRayQueryParameters3D.Create(from, from + along); q.Exclude = Skip; var hit = GetWorld3D().DirectSpaceState.IntersectRay(q); if (hit.Count == 0) return false;
        who = hit["collider"].AsGodotObject(); n = (Vector3)hit["normal"]; return true;
    }

    public override void _Process(double delta)
    {
        if (_body == null) return;
        float t = Time.GetTicksMsec() * 0.001f; _body.Position = new(0f, Constants.BikeHover * (Ridden ? 1f : 0.45f) + Lift + Mathf.Sin(t * 2.4f) * 0.025f, 0f); _body.Rotation = new(_pitch, 0f, _lean); _lamp.Visible = Ridden;
        _wake.Visible = Ridden && Speed > 6f; if (_wake.Visible) _wake.Scale = new(1f, 1f, Mathf.Clamp(Speed / 20f, 0.3f, 1.5f) * (1f + 0.08f * Mathf.Sin(t * 31f)));
    }
    public override void _PhysicsProcess(double delta) { if (Ridden) return; Speed = 0f; Moving = Vector3.Zero; if (Lift > 0f) Lift = Mathf.Max(0f, Lift - 3f * (float)delta); }

    /// <summary>In the saddle: knees up on the plates, hands on the bars unless a hand has a power or a blade to see to.</summary>
    bool Sit(HumanRig r)
    {
        if (Rider == null) return false;
        void S(int j, float v) => r.SetTarget(j, v); bool busy = Rider.Caster is { IsCharging: true } || Rider.Aiming || Rider.Combat is { } cb && cb.Phase != CombatPhase.Idle;
        S(HumanRig.Joint.ThLX, 1.25f); S(HumanRig.Joint.ThRX, 1.25f); S(HumanRig.Joint.ThLZ, -0.3f); S(HumanRig.Joint.ThRZ, 0.3f); S(HumanRig.Joint.KnL, -1.35f); S(HumanRig.Joint.KnR, -1.35f); S(HumanRig.Joint.HipDrop, 0f);
        if (!busy)
        {
            S(HumanRig.Joint.SpineX, -0.3f - Mathf.Clamp(Speed / Constants.BikeTop, 0f, 1f) * 0.22f); S(HumanRig.Joint.SpineZ, _lean * 0.5f); S(HumanRig.Joint.ChestX, -0.1f); S(HumanRig.Joint.HeadX, 0.32f); S(HumanRig.Joint.HeadY, _steer * -0.25f);
            S(HumanRig.Joint.ShLX, 1.4f); S(HumanRig.Joint.ShRX, 1.4f); S(HumanRig.Joint.ShLZ, -0.08f); S(HumanRig.Joint.ShRZ, 0.08f); S(HumanRig.Joint.ElL, 0.35f); S(HumanRig.Joint.ElR, 0.35f); r.SetPoseName("ride");
        }
        r.SetRoot(new(0f, Constants.BikeSeat, 0f), new(0f, 0f, _lean * 0.8f)); return true;
    }
}
