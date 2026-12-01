using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Remiris.AI;

/// <summary>v5.5: a loose rock lying on the route (existing festival rubble - nothing is created). E picks it up into the
/// inventory (carry up to StealthTuning.RockCarryMax). A thrown rock comes to rest as one of these again.</summary>
public partial class RockPickup : Node3D
{
    public static readonly List<RockPickup> All = new();
    public bool Taken { get; private set; }
    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree() => All.Remove(this);

    static StandardMaterial3D _mat, _hl;
    MeshInstance3D _mesh, _ring;

    public static RockPickup Make(Vector3 at, int seed = 0)
    {
        var r = new RockPickup { Name = "Rock" };
        r.Position = at;
        _mat ??= new StandardMaterial3D { AlbedoColor = new Color(0.46f, 0.43f, 0.40f), Roughness = 0.95f };
        _hl ??= new StandardMaterial3D
        {
            AlbedoColor = new Color(1f, 0.95f, 0.75f, 0.5f),
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled
        };
        var rng = new RandomNumberGenerator { Seed = (ulong)(1000 + seed) };
        r._mesh = new MeshInstance3D { Name = "Stone", Mesh = new SphereMesh { Radius = 0.11f, Height = 0.16f, RadialSegments = 7, Rings = 4 }, MaterialOverride = _mat };
        r._mesh.Position = Vector3.Up * 0.07f;
        r._mesh.Rotation = new Vector3(rng.RandfRange(-0.4f, 0.4f), rng.RandfRange(0, Mathf.Tau), rng.RandfRange(-0.4f, 0.4f));
        r._mesh.Scale = new Vector3(rng.RandfRange(0.9f, 1.3f), 1f, rng.RandfRange(0.8f, 1.1f));
        r.AddChild(r._mesh);
        r._ring = new MeshInstance3D { Name = "Glint", Mesh = new TorusMesh { InnerRadius = 0.2f, OuterRadius = 0.24f, Rings = 16, RingSegments = 4 }, MaterialOverride = _hl, Visible = false };
        r._ring.Position = Vector3.Up * 0.02f;
        r.AddChild(r._ring);
        return r;
    }

    /// <summary>Highlight while it is the pickup the E prompt points at.</summary>
    public void SetHighlight(bool on)
    {
        if (_ring != null) _ring.Visible = on;
        Remiris.World.InteractableOutline.Set(this, on);
    }

    public void Take() { Taken = true; QueueFree(); }

    public static RockPickup Nearest(Vector3 feet, float radius)
        => All.Where(r => IsInstanceValid(r) && r.IsInsideTree() && !r.Taken)
              .Where(r => Flat(r.GlobalPosition - feet).Length() <= radius && Mathf.Abs(r.GlobalPosition.Y - feet.Y) < 1.2f)
              .OrderBy(r => Flat(r.GlobalPosition - feet).Length()).FirstOrDefault();

    static Vector3 Flat(Vector3 v) => new(v.X, 0f, v.Z);
}
