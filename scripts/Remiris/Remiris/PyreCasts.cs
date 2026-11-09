using Godot;
using Remiris.Characters;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.World;

namespace Remiris.Field;

/// <summary>SPL. Flies along the aim and applies Pyre's hit plus, above 80% charge, a 2 m splash.</summary>
public partial class PyreShot : Node3D
{
    public Vector3 Velocity;
    public float Charge;
    public float Bar;
    /// <summary>Impact point when the shot is applied before it enters the tree.</summary>
    public Vector3 Point;
    public bool VisualOnly;
    public bool Cold;
    public bool Volt;
    public Node3D OwnerBody;
    public PolarityCaster Source;
    public float Range = 40f;
    float _travel;

    public override void _Ready()
    {
        var col = PolarityVisuals.Color(Volt ? Polarity.Electrostatic : Cold ? Polarity.Kinetic : Polarity.Thermal);
        float s = Mathf.Lerp(0.18f, 0.72f, Mathf.Clamp(Charge, 0f, 1f));
        AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = s, Height = s * 2f },
            MaterialOverride = PolarityFx.Glow(col, 2.4f, 0.9f),
        });
    }

    public override void _PhysicsProcess(double delta)
    {
        if (VoltField.Halt(this, GlobalPosition, OwnerBody)) { QueueFree(); return; }
        float d = (float)delta;
        var step = Velocity * d;
        var to = GlobalPosition + step;
        var space = GetWorld3D()?.DirectSpaceState;
        if (space == null) { QueueFree(); return; }
        var q = PhysicsRayQueryParameters3D.Create(GlobalPosition, to);
        if (OwnerBody is CollisionObject3D body) q.Exclude = new Godot.Collections.Array<Rid> { body.GetRid() };
        var hit = space.IntersectRay(q);
        if (!VisualOnly && hit.Count > 0)
        {
            GlobalPosition = (Vector3)hit["position"];
            Source?.DeliverFireball(this, hit["collider"].AsGodotObject() as Node, (Vector3)hit["normal"]);
            QueueFree();
            return;
        }
        if (VisualOnly && hit.Count > 0) { QueueFree(); return; }
        GlobalPosition = to;
        _travel += step.Length();
        if (_travel >= Range) QueueFree();
    }
}

/// <summary>DPL. Heats every material in the radius. Metal climbs fastest. Wood ignites. Stone barely moves.</summary>
public partial class HeatWave : Node3D
{
    public float Radius = Constants.PyreHeatRadius;
    public float Life = Constants.PyreHeatLife;
    public float Rate = Constants.PyreHeatRate;
    /// <summary>1 heats. -1 chills. Same volume, opposite sign.</summary>
    public int Sign = 1;
    float _age;
    public static readonly System.Collections.Generic.List<HeatWave> All = new();
    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree() => All.Remove(this);
    public static bool Heating(Vector3 p) => Covers(p, 1);
    public static bool Chilling(Vector3 p) => Covers(p, -1);
    static bool Covers(Vector3 p, int sign)
    {
        foreach (var w in All)
            if (GodotObject.IsInstanceValid(w) && w.IsInsideTree() && w.Sign == sign && p.DistanceTo(w.GlobalPosition) <= w.Radius) return true;
        return false;
    }
    StandardMaterial3D _mat;

    public static HeatWave Spawn(Node parent, Vector3 at, float radius)
    {
        var wave = new HeatWave
        {
            Name = "HeatWave",
            Radius = radius,
            Life = LiveTuning.Get("pyre.heat_life", Constants.PyreHeatLife),
            Rate = LiveTuning.Get("pyre.heat_rate", Constants.PyreHeatRate),
        };
        parent.AddChild(wave);
        wave.GlobalPosition = at;
        return wave;
    }

    public static HeatWave SpawnCold(Node parent, Vector3 at, float radius)
    {
        var wave = new HeatWave
        {
            Name = "ColdWave",
            Sign = -1,
            Radius = radius,
            Life = LiveTuning.Get("hoarfrost.cold_life", Constants.HoarfrostColdLife),
            Rate = LiveTuning.Get("hoarfrost.cold_rate", Constants.HoarfrostColdRate),
        };
        parent.AddChild(wave);
        wave.GlobalPosition = at;
        return wave;
    }

    public override void _Ready()
    {
        var col = PolarityVisuals.Color(Sign < 0 ? Polarity.Kinetic : Polarity.Thermal);
        _mat = new StandardMaterial3D
        {
            AlbedoColor = new Color(col, 0.22f),
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = Radius, Height = Radius * 2f },
            MaterialOverride = _mat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        _age += d;
        if (_mat != null) _mat.AlbedoColor = new Color(_mat.AlbedoColor, 0.22f * (1f - Mathf.Clamp(_age / Mathf.Max(0.2f, Life), 0f, 1f)));
        foreach (var host in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(host) || host.Body == null) continue;
            if (host.Body.GlobalPosition.DistanceTo(GlobalPosition) > Radius) continue;
            if (Sign < 0) host.AbsorbCold(d, Rate);
            else host.AbsorbHeat(d, Rate);
        }
        var player = GetTree()?.GetFirstNodeInGroup("player") as PlayerController;
        if (player != null && player.GlobalPosition.DistanceTo(GlobalPosition) <= Radius)
            if (Sign < 0) player.Temperature?.Cool(d, Constants.BodyTempZoneRate);
            else player.Temperature?.Heat(d, Constants.BodyTempZoneRate);
        if (_age >= Life) QueueFree();
    }
}

/// <summary>DPH at full combined charge. Blast outward, then pull inward. Godmode skips player harm.</summary>
public partial class MiniNuke : Node3D
{
    public float Radius = Constants.PyreNukeRadius;
    public Node3D OwnerBody;
    float _age;
    bool _pulled;

    public static MiniNuke Spawn(Node parent, Vector3 at, float radius, Node3D owner)
    {
        var nuke = new MiniNuke { Name = "MiniNuke", Radius = radius, OwnerBody = owner };
        parent.AddChild(nuke);
        nuke.GlobalPosition = at;
        nuke.ShowBurst();
        return nuke;
    }

    void ShowBurst()
    {
        PolarityFx.Burst(GetParent(), GlobalPosition, Polarity.Thermal, false, 2.2f);
        var ring = PolarityFx.Ring(GetParent(), GlobalPosition, PolarityVisuals.Color(Polarity.Thermal), Radius, 0.45f);
        ring.RotationDegrees = new Vector3(90, 0, 0);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_age <= 0f) Push(outward: true);
        _age += (float)delta;
        float explode = LiveTuning.Get("pyre.nuke_explode", Constants.PyreNukeExplode);
        float implode = LiveTuning.Get("pyre.nuke_implode", Constants.PyreNukeImplode);
        if (!_pulled && _age >= explode)
        {
            _pulled = true;
            Push(outward: false);
        }
        if (_age >= explode + implode) QueueFree();
    }

    void Push(bool outward)
    {
        float radius = LiveTuning.Get("pyre.nuke_radius", Radius);
        float push = LiveTuning.Get("pyre.nuke_push", Constants.PyreNukePush);
        float dmg = LiveTuning.Get("pyre.nuke_damage", Constants.PyreNukeDamage);
        if (OwnerBody is PlayerController owner && owner.Caster != null) dmg = owner.Caster.ScalePower(dmg);
        var space = GetWorld3D()?.DirectSpaceState;
        if (space == null) return;
        var q = new PhysicsShapeQueryParameters3D
        {
            Shape = new SphereShape3D { Radius = radius },
            Transform = new Transform3D(Basis.Identity, GlobalPosition),
            CollideWithBodies = true,
        };
        foreach (var hit in space.IntersectShape(q, 64))
        {
            if (hit["collider"].AsGodotObject() is not Node3D body || body == OwnerBody) continue;
            if (body is PlayerController player)
            {
                if (DebugSettings.GodMode) continue;
                if (outward) player.GetNodeOrNull<HealthComponent>("HealthComponent")?.Damage(dmg * 0.5f, OwnerBody);
                continue;
            }
            var away = body.GlobalPosition - GlobalPosition;
            if (away.LengthSquared() < 0.04f) away = Vector3.Up;
            var dir = away.Normalized() * (outward ? 1f : -1f);
            if (body is RigidBody3D rb && !rb.Freeze)
            {
                rb.Sleeping = false;
                rb.LinearDamp = 0.05f;
                float inward = LiveTuning.Get("pyre.nuke_implode_scale", Constants.PyreNukeImplodeScale);
                rb.ApplyCentralImpulse(dir * push * (outward ? 1f : inward) * rb.Mass);
            }
            else if (outward && body is CharacterBody3D actor)
                actor.Velocity += dir * push;
            if (!outward) continue;
            var host = StatusHost.FindOn(body);
            if (host != null && host.Profile.Flammable) host.Apply(StatusIds.HeatWrite, 4);
            HealthComponent.FindOn(body)?.Damage(dmg, OwnerBody);
        }
    }
}

/// <summary>Test-room puzzle prop. A metal bar that slides once its heat crosses the expansion threshold.</summary>
public partial class ThermalBar : RigidBody3D
{
    public bool Tripped { get; private set; }
    public bool Contracted { get; private set; }

    public static ThermalBar Spawn(Node parent, Vector3 at)
    {
        var bar = new ThermalBar { Name = "ThermalBar", Mass = 12f, Position = at, CanSleep = false, GravityScale = 1f };
        bar.AxisLockLinearY = true;
        bar.AxisLockAngularX = true;
        bar.AxisLockAngularY = true;
        bar.AxisLockAngularZ = true;
        parent.AddChild(bar);
        return bar;
    }

    public override void _Ready()
    {
        AddToGroup("test_room_spawn");
        AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.4f, 0.2f, 0.2f) } });
        AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(1.4f, 0.2f, 0.2f) },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.72f, 0.74f, 0.78f), Metallic = 0.8f },
        });
        AddChild(new StatusHost { Material = MaterialKind.Metal });
        StatusHost.OnExpanded += OnExpanded;
        StatusHost.OnContracted += OnContracted;
    }

    public override void _ExitTree()
    {
        StatusHost.OnExpanded -= OnExpanded;
        StatusHost.OnContracted -= OnContracted;
    }

    void OnExpanded(StatusHost host)
    {
        if (host?.Body != this || Tripped) return;
        Tripped = true;
        ApplyCentralImpulse(Vector3.Right * 30f);
    }

    void OnContracted(StatusHost host)
    {
        if (host?.Body != this || Contracted) return;
        Contracted = true;
        ApplyCentralImpulse(Vector3.Left * 30f);
    }
}
