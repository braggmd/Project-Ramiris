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
        AddToGroup("remiris_cast");
        var pol = Volt ? Polarity.Electrostatic : Cold ? Polarity.Kinetic : Polarity.Thermal;
        if (Cold)
        {
            // 12/13 flair: a spinning shard of real ice, not a glowing ball
            var (ice, frost) = PowerLook.IceMats();
            _body = new Node3D { Name = "Shard" };
            float k = Mathf.Lerp(0.16f, 0.34f, Mathf.Clamp(Charge, 0f, 1f));   // a shard, not a boulder: length 0.5-1.1 m
            var fwd = PowerLook.Crystal(Vector3.Forward, k * 3.2f, k * 0.28f, ice);
            var back = PowerLook.Crystal(Vector3.Back, k * 1.1f, k * 0.26f, frost);
            _body.AddChild(fwd); _body.AddChild(back);
            AddChild(_body);
        }
        else
        {
            // 12/13 flair: a smaller hot core; the trail and its light carry the size
            AddChild(new MeshInstance3D
            {
                Name = "Core",
                Mesh = new SphereMesh { Radius = s * (Volt ? 0.3f : 0.32f), Height = s * (Volt ? 0.6f : 0.64f), RadialSegments = 16, Rings = 8 },
                MaterialOverride = PolarityFx.Glow(Volt ? col : new Color("#FFB070"), 1.6f, 0.9f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
            AddChild(new MeshInstance3D { Name = "Glow", Mesh = new QuadMesh { Size = Vector2.One * s * 2f }, MaterialOverride = PowerLook.Bloom(col, Volt ? 0.4f : 0.3f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        _trail = PowerFlair.Trail(pol, s);
        AddChild(_trail);
    }

    Node3D _trail, _body;
    float _roll;

    /// <summary>The shot is done: leave the trail to fade where it is, then go.</summary>
    void End()
    {
        PowerFlair.Leave(_trail);
        _trail = null;
        QueueFree();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (VoltField.Halt(this, GlobalPosition, OwnerBody)) { End(); return; }
        float d = (float)delta;
        var step = Velocity * d;
        var to = GlobalPosition + step;
        var space = GetWorld3D()?.DirectSpaceState;
        if (space == null) { End(); return; }
        using var q = PhysicsRayQueryParameters3D.Create(GlobalPosition, to);
        if (OwnerBody is CollisionObject3D body) q.Exclude = new Godot.Collections.Array<Rid> { body.GetRid() };
        var hit = space.IntersectRay(q);
        if (!VisualOnly && hit.Count > 0)
        {
            GlobalPosition = (Vector3)hit["position"];
            Source?.DeliverFireball(this, hit["collider"].AsGodotObject() as Node, (Vector3)hit["normal"]);
            End();
            return;
        }
        if (VisualOnly && hit.Count > 0) { End(); return; }
        GlobalPosition = to;
        if (_body != null && Velocity.LengthSquared() > 0.01f)   // the shard points along its flight and spins
        {
            _roll += d * 14f;
            var v = Velocity.Normalized();
            _body.Basis = Basis.LookingAt(v, Mathf.Abs(v.Y) > 0.95f ? Vector3.Right : Vector3.Up).Rotated(v, _roll);
        }
        _travel += step.Length();
        if (_travel >= Range) End();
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
    public Vector3 Origin;
    public bool HasOrigin;
    MeshInstance3D _ball;

    public static HeatWave Spawn(Node parent, Vector3 at, float radius) => Spawn(parent, at, radius, at, false);

    public static HeatWave Spawn(Node parent, Vector3 at, float radius, Vector3 from)
        => Spawn(parent, at, radius, from, true);

    static HeatWave Spawn(Node parent, Vector3 at, float radius, Vector3 from, bool aimed)
    {
        var wave = new HeatWave
        {
            Name = "HeatWave",
            Radius = radius,
            Origin = from,
            HasOrigin = aimed,
            Life = LiveTuning.Get("pyre.heat_life", Constants.PyreHeatLife),
            Rate = LiveTuning.Get("pyre.heat_rate", Constants.PyreHeatRate),
        };
        parent.AddChild(wave);
        wave.GlobalPosition = at;
        return wave;
    }

    public static HeatWave SpawnCold(Node parent, Vector3 at, float radius) => SpawnCold(parent, at, radius, at, false);

    public static HeatWave SpawnCold(Node parent, Vector3 at, float radius, Vector3 from)
        => SpawnCold(parent, at, radius, from, true);

    static HeatWave SpawnCold(Node parent, Vector3 at, float radius, Vector3 from, bool aimed)
    {
        var wave = new HeatWave
        {
            Name = "ColdWave",
            Sign = -1,
            Radius = radius,
            Origin = from,
            HasOrigin = aimed,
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
        _ball = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = Radius, Height = Radius * 2f },
            MaterialOverride = _mat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Scale = Vector3.One * 0.12f,
        };
        AddChild(_ball);
    }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        _age += d;
        // The volume grows out to its radius, then fades. It used to pop in at full size and read as a cut-off slab.
        float grow = Mathf.Clamp(_age / 0.45f, 0f, 1f);
        if (_ball != null) _ball.Scale = Vector3.One * Mathf.Lerp(0.12f, 1f, grow);
        if (_mat != null) _mat.AlbedoColor = new Color(_mat.AlbedoColor, 0.22f * grow * (1f - Mathf.Clamp(_age / Mathf.Max(0.2f, Life), 0f, 1f)));
        foreach (var host in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(host) || host.Body == null) continue;
            if (host.Body.GlobalPosition.DistanceTo(GlobalPosition) > Radius) continue;
            if (Sign < 0) host.AbsorbCold(d, Rate);
            else host.AbsorbHeat(d, Rate);
        }
        foreach (var player in Remiris.Coop.PlayableRoster.Players(GetTree()))   // C1: every player in the zone
            if (player.GlobalPosition.DistanceTo(GlobalPosition) <= Radius)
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
    public static readonly System.Collections.Generic.List<MiniNuke> All = new();

    public Vector3 Origin;
    MeshInstance3D _core;

    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree() => All.Remove(this);

    public static MiniNuke Spawn(Node parent, Vector3 at, float radius, Node3D owner)
        => Spawn(parent, at, radius, owner, at);

    public static MiniNuke Spawn(Node parent, Vector3 at, float radius, Node3D owner, Vector3 from)
    {
        var nuke = new MiniNuke { Name = "MiniNuke", Radius = radius, OwnerBody = owner, Origin = from };
        parent.AddChild(nuke);
        nuke.GlobalPosition = at;
        nuke.ShowBurst();
        return nuke;
    }

    void ShowBurst()
    {
        PolarityFx.Burst(GetParent(), GlobalPosition, Polarity.Thermal, false, 2.2f);
        var ring = PolarityFx.Ring(GetParent(), GlobalPosition, PolarityVisuals.Color(Polarity.Thermal), Radius, 0.7f);
        ring.RotationDegrees = new Vector3(90, 0, 0);
        _core = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = Radius * 0.55f, Height = Radius * 1.1f },
            MaterialOverride = PolarityFx.Glow(PolarityVisuals.Color(Polarity.Thermal), 1.4f, 0.55f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Scale = Vector3.One * 0.08f,
        };
        AddChild(_core);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_age <= 0f) Push(outward: true);
        _age += (float)delta;
        float explode = LiveTuning.Get("pyre.nuke_explode", Constants.PyreNukeExplode);
        float implode = LiveTuning.Get("pyre.nuke_implode", Constants.PyreNukeImplode);
        if (_core != null)
        {
            float u = _age < explode
                ? Mathf.Clamp(_age / Mathf.Max(0.05f, explode), 0f, 1f)
                : Mathf.Clamp((_age - explode) / Mathf.Max(0.05f, implode), 0f, 1f);
            _core.Scale = Vector3.One * (_age < explode ? Mathf.Lerp(0.08f, 1f, u) : Mathf.Lerp(1f, 0.1f, u));
        }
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
        using var q = new PhysicsShapeQueryParameters3D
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
