using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Characters;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Field;

/// <summary>
/// v7.3 forward water wall. Placed ahead of the aim, then left where it is.
/// A hit is blocked only when the segment from attacker to target crosses the face.
/// The same hit is not reflected and is not applied. Numbers are prototype baselines.
/// The embodiment bubble is a different idea and is not this object.
/// </summary>
public partial class AquaWall : Node3D
{
    public static readonly List<AquaWall> All = new();
    public Node3D Caster;
    public float Width = 4f, Height = 2.5f, Durability = 80f, Life = 8f;
    public float Age { get; private set; }
    public bool Broken { get; private set; }

    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree() => All.Remove(this);

    public static AquaWall Place(Node3D world, Node3D owner, Vector3 flatForward)
    {
        foreach (var old in All.ToArray())
            if (old.Caster == owner && GodotObject.IsInstanceValid(old)) old.QueueFree();
        var dir = flatForward;
        dir.Y = 0f;
        if (dir.LengthSquared() < 0.0001f) dir = Vector3.Forward;
        dir = dir.Normalized();
        float distance = LiveTuning.Get("aqua.wall_distance", Constants.AquaWallDistance);
        float width = LiveTuning.Get("aqua.wall_width", Constants.AquaWallWidth);
        float height = LiveTuning.Get("aqua.wall_height", Constants.AquaWallHeight);
        var wall = new AquaWall
        {
            Caster = owner,
            Width = width,
            Height = height,
            Durability = LiveTuning.Get("aqua.wall_durability", Constants.AquaWallDurability),
            Life = LiveTuning.Get("aqua.wall_life", Constants.AquaWallLife),
            Name = "WaterWall",
            TopLevel = true,
        };
        wall.Position = owner.GlobalPosition + dir * distance + Vector3.Up * (height * 0.5f);
        wall.Basis = Basis.LookingAt(dir, Vector3.Up);
        world.AddChild(wall);
        wall.BuildVisual();
        return wall;
    }

    public static AquaWall ForOwner(Node3D owner) => All.FirstOrDefault(w => GodotObject.IsInstanceValid(w) && w.Caster == owner && !w.Broken);

    public static bool TryLine(Vector3 from, Vector3 to)
    {
        foreach (var wall in All.ToArray())
            if (GodotObject.IsInstanceValid(wall) && !wall.Broken && wall.Crosses(from, to)) return true;
        return false;
    }

    public static bool TryAbsorb(Node source, Node victim, float amount)
    {
        if (source is not Node3D from || victim is not Node3D to || from == to) return false;
        var a = from.GlobalPosition + Vector3.Up * 1.1f;
        var b = to.GlobalPosition + Vector3.Up * 1.1f;
        foreach (var wall in All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(wall) || wall.Broken) continue;
            if (!wall.Crosses(a, b)) continue;
            wall.Absorb(amount);
            return true;
        }
        return false;
    }

    /// <summary>True when the segment crosses the wall's face, inside its width and height. A same-side hit does not.</summary>
    public bool Crosses(Vector3 from, Vector3 to)
    {
        var inv = GlobalTransform.AffineInverse();
        var a = inv * from;
        var b = inv * to;
        if (Mathf.Abs(a.Z - b.Z) < 0.0001f) return false;
        float t = a.Z / (a.Z - b.Z);
        if (t < 0f || t > 1f) return false;
        var p = a.Lerp(b, t);
        return Mathf.Abs(p.X) <= Width * 0.5f && Mathf.Abs(p.Y) <= Height * 0.5f;
    }

    public void Absorb(float amount)
    {
        Durability -= Mathf.Max(0f, amount);
        if (Durability > 0f) return;
        Broken = true;
        QueueFree();
    }

    public override void _Process(double delta)
    {
        Age += (float)delta;
        if (Age >= Life) QueueFree();
    }

    void BuildVisual()
    {
        var mat = new StandardMaterial3D
        {
            AlbedoColor = new Color(PolarityVisuals.Color(Polarity.Aqua), 0.22f),
            EmissionEnabled = true,
            Emission = PolarityVisuals.Color(Polarity.Aqua),
            EmissionEnergyMultiplier = 0.6f,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            Roughness = 0.15f,
        };
        AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(Width, Height, 0.28f) },
            MaterialOverride = mat,
        });
        var ring = new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = Width * 0.22f, OuterRadius = Width * 0.28f },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color(PolarityVisuals.Accent(Polarity.Aqua), 0.85f),
                EmissionEnabled = true,
                Emission = PolarityVisuals.Accent(Polarity.Aqua),
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            },
            Position = new Vector3(0f, 0f, 0.16f),
        };
        AddChild(ring);
    }
}
