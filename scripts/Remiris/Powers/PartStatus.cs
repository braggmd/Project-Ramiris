using System.Collections.Generic;
using Godot;
using Remiris.Combat;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Field;

/// <summary>Playtest 12/10 (Oriid: "burn the torso versus the feet, freeze one hand") [DRAFT - Claude, PROTOTYPE numbers in Constants]:
/// a power shot that lands on a body also marks the PART it met (the combat lane's <see cref="HitZones"/>), and the part does something:
///   Frost  - a hand or arm ices over: the arm is weak and its swing stops (weapon arm); iced feet hobble; torso/head keep the whole-body chill.
///   Burn   - burning feet hobble (they stamp it out); a burning head is blinded for a moment; a torso burn is the plain burn.
///   Shock  - a jolted arm drops its swing; jolted legs seize (short stun); a jolted head is dazed.
/// The whole-body statuses (Burn, Chilled, Frozen, Stunned) still come from StatusHost as before. The part mark adds a crust
/// of ice, a lick of flame, or a crackle on that limb only, following the part as the body moves, until it wears off.</summary>
public partial class PartStatus : Node3D
{
    public enum Kind { Frost, Burn, Shock }

    public static int Marks { get; private set; }
    public static BodyPart LastPart { get; private set; } = BodyPart.Torso;
    public static Kind LastKind { get; private set; }
    public static string LastEffect { get; private set; } = "";

    static readonly Dictionary<ulong, PartStatus> _live = new();

    Node3D _body;
    BodyPart _part;
    Kind _kind;
    float _t, _life;
    MeshInstance3D _crust;
    StandardMaterial3D _mat;

    /// <summary>Is <paramref name="part"/> of <paramref name="body"/> marked with <paramref name="kind"/> right now?</summary>
    public static bool Has(Node3D body, BodyPart part, Kind kind)
        => body != null && _live.TryGetValue(Key(body, part, kind), out var m) && GodotObject.IsInstanceValid(m) && m._t > 0f;

    static ulong Key(Node3D body, BodyPart part, Kind kind) => body.GetInstanceId() * 16UL + (ulong)part * 4UL + (ulong)kind;

    /// <summary>A shot from <paramref name="from"/> landed on <paramref name="hit"/> at <paramref name="at"/>: mark the part it met.
    /// Returns the part (Torso when nothing could be resolved).</summary>
    public static BodyPart Land(Node hit, Vector3 at, Vector3 from, Kind kind, Node3D source)
    {
        var body = BodyOf(hit);
        if (body == null || !body.IsInsideTree()) return BodyPart.Torso;
        if (Remiris.Characters.HealthComponent.FindOn(body) is not { IsDead: false }) return BodyPart.Torso;
        var host = StatusHost.FindOn(body);
        if (host != null && !FriendlyFire.Hurts(host)) return BodyPart.Torso;
        if (body == source) return BodyPart.Torso;
        var part = PartNear(body, at, from);
        float life = kind switch
        {
            Kind.Frost => Constants.PartFrostSeconds,
            Kind.Burn => Constants.PartBurnSeconds,
            _ => Constants.PartShockSeconds,
        };
        LastPart = part; LastKind = kind; Marks++;
        LastEffect = Effect(body, part, kind, life);
        var key = Key(body, part, kind);
        if (_live.TryGetValue(key, out var m) && GodotObject.IsInstanceValid(m)) { m._t = m._life = life; return part; }
        var world = body.GetTree().CurrentScene ?? body.GetParent();
        if (world == null) return part;
        m = new PartStatus { Name = $"Part{kind}{part}", _body = body, _part = part, _kind = kind, _t = life, _life = life, TopLevel = true };
        world.AddChild(m);
        _live[key] = m;
        return part;
    }

    /// <summary>A shot knows where it landed: the zone whose capsule holds (or nearly holds) that point wins, so a shard
    /// on an outstretched hand ices the hand even from the front. Otherwise the combat lane's height bands decide.</summary>
    static BodyPart PartNear(Node3D body, Vector3 at, Vector3 from)
    {
        BodyPart best = BodyPart.Torso; float bestD = float.MaxValue;
        foreach (var z in HitZones.ZonesOf(body))
        {
            float d = HitZones.DistToSegment(at, z.A, z.B) - z.Radius;
            if (d < bestD) { bestD = d; best = z.Part; }
        }
        return bestD <= 0.12f ? best : HitZones.PartAt(body, at, from);
    }

    static Node3D BodyOf(Node n)
    {
        for (var c = n; c != null; c = c.GetParent())
            if (c is RigidBody3D or CharacterBody3D) return c as Node3D;
        return n as Node3D;
    }

    /// <summary>What the mark does to a foe (dummies only show it). Returns a short note for tests and the log.</summary>
    static string Effect(Node3D body, BodyPart part, Kind kind, float life)
    {
        Remiris.AI.EnemyAI e = null;
        for (Node c = body; c != null && e == null; c = c.GetParent()) e = c as Remiris.AI.EnemyAI;
        bool arm = part is BodyPart.ArmL or BodyPart.ArmR;
        bool weaponArm = part == BodyPart.ArmR || (e != null && e.Kind == Remiris.AI.EnemyAI.ThrallKind.Hulk);
        switch (kind)
        {
            case Kind.Frost when arm:
                if (e != null) { e.WeakenArm(life); if (weaponArm) e.InterruptSwing(); }
                return weaponArm ? "iced weapon hand" : "iced hand";
            case Kind.Frost when part == BodyPart.Legs:
                e?.Hobble(life);
                return "iced feet";
            case Kind.Burn when part == BodyPart.Legs:
                e?.Hobble(life * 0.6f);
                return "burning feet";
            case Kind.Burn when part == BodyPart.Head:
                e?.StunFor(Constants.PartBurnBlind);
                return "burning head";
            case Kind.Shock when arm:
                e?.InterruptSwing();
                if (e != null) e.WeakenArm(life);
                return "jolted arm";
            case Kind.Shock when part == BodyPart.Legs:
                e?.StunFor(Constants.PartShockSeize);
                return "legs seize";
            case Kind.Shock when part == BodyPart.Head:
                e?.StunFor(Constants.PartShockSeize * 1.5f);
                return "dazed";
            default:
                return kind == Kind.Burn ? "burning body" : kind == Kind.Frost ? "chilled body" : "jolted body";
        }
    }

    public override void _Ready()
    {
        var col = _kind switch
        {
            Kind.Frost => PolarityVisuals.Color(Polarity.Kinetic),
            Kind.Burn => PolarityVisuals.Color(Polarity.Thermal),
            _ => PolarityVisuals.Color(Polarity.Electrostatic),
        };
        _mat = new StandardMaterial3D
        {
            AlbedoColor = new Color(col, _kind == Kind.Frost ? 0.75f : 0.55f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            EmissionEnabled = true,
            Emission = col,
            EmissionEnergyMultiplier = _kind == Kind.Frost ? 0.6f : 1.6f,
            ShadingMode = _kind == Kind.Frost ? BaseMaterial3D.ShadingModeEnum.PerPixel : BaseMaterial3D.ShadingModeEnum.Unshaded,
            Roughness = 0.15f,
            BlendMode = _kind == Kind.Frost ? BaseMaterial3D.BlendModeEnum.Mix : BaseMaterial3D.BlendModeEnum.Add,
        };
        _crust = new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.5f, Height = 2f, RadialSegments = 10, Rings = 4 }, MaterialOverride = _mat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(_crust);
        Follow();
    }

    /// <summary>Wrap the part: the capsule runs along the zone, a little fatter than the limb.</summary>
    void Follow()
    {
        if (!GodotObject.IsInstanceValid(_body) || !_body.IsInsideTree()) return;
        foreach (var z in HitZones.ZonesOf(_body))
        {
            if (z.Part != _part) continue;
            var a = z.A; var b = z.B;
            if (_part == BodyPart.Legs && _kind != Kind.Shock) { a = a.Lerp(b, 0f); b = a.Lerp(b, 0.45f); }   // feet and shins, not the thighs
            var mid = (a + b) * 0.5f;
            var axis = b - a;
            float len = Mathf.Max(0.2f, axis.Length());
            var up = axis.LengthSquared() > 1e-4f ? axis.Normalized() : Vector3.Up;
            var side = Mathf.Abs(up.Dot(Vector3.Forward)) > 0.95f ? Vector3.Right : Vector3.Forward;
            var x = up.Cross(side).Normalized();
            var zb = x.Cross(up).Normalized();
            float r = z.Radius * 1.25f + 0.03f;
            float pulse = _kind == Kind.Frost ? 1f : 1f + 0.12f * Mathf.Sin(_t * 18f);
            GlobalTransform = new Transform3D(new Basis(x * r * 2f * pulse, up * (len + r * 2f) * 0.5f, zb * r * 2f * pulse), mid);
            return;
        }
    }

    public override void _Process(double delta)
    {
        _t -= (float)delta;
        bool dead = !GodotObject.IsInstanceValid(_body) || !_body.IsInsideTree()
                    || Remiris.Characters.HealthComponent.FindOn(_body) is { IsDead: true };
        if (_t <= 0f || dead)
        {
            foreach (var kv in _live) if (kv.Value == this) { _live.Remove(kv.Key); break; }
            QueueFree();
            return;
        }
        Follow();
        float fade = Mathf.Clamp(_t / 0.4f, 0f, 1f);
        var c = _mat.AlbedoColor; c.A = (_kind == Kind.Frost ? 0.75f : 0.55f) * fade; _mat.AlbedoColor = c;
        if (_kind == Kind.Shock) _crust.Visible = ((int)(_t * 30f) % 3) != 0;   // a crackle, not a steady glow
    }
}
