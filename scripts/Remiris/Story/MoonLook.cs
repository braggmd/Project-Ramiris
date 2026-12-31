using Godot;
using Remiris.Levels;

namespace Remiris.Story;

/// <summary>12/31 [DRAFT - Claude]: the light in the moon prison: a black sky, one hard cold light, and stars over the open halls
/// (it stood in the city's dusk). One draw for the stars; everything is put back when the prison leaves the tree.</summary>
public static class MoonLook
{
    const int Stars = 420; const float Far = 900f;
    public static void Raise(Blockout moon)
    {
        var light = RoadLight.Raise(moon, "moon_prison"); if (moon.Kit is MoonKit k) k.Dark = light;
        StarField(moon, new Vector3(0f, 20f, 180f));
    }
    /// <summary>A sky full of stars round a point, in one draw.</summary>
    public static MultiMeshInstance3D StarField(Node3D under, Vector3 middle)
    {
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = new QuadMesh { Size = Vector2.One * 1.7f }, InstanceCount = Stars };
        var rng = new RandomNumberGenerator { Seed = 1231 };
        for (int i = 0; i < Stars; i++)
        {
            float up = rng.RandfRange(0.03f, 1f), turn = rng.RandfRange(0f, Mathf.Tau), flat = Mathf.Sqrt(1f - up * up);
            var at = new Vector3(Mathf.Cos(turn) * flat, up, Mathf.Sin(turn) * flat) * Far;
            var look = Basis.LookingAt(at.Normalized(), Mathf.Abs(up) > 0.98f ? Vector3.Right : Vector3.Up);
            mm.SetInstanceTransform(i, new Transform3D(look.Scaled(Vector3.One * rng.RandfRange(0.5f, 1.5f)), at));
            float b = rng.RandfRange(0.35f, 1f); mm.SetInstanceColor(i, new Color(b, b, b * rng.RandfRange(0.95f, 1.15f)));
        }
        var field = new MultiMeshInstance3D
        {
            Name = "Stars", Multimesh = mm, Position = middle, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled, DisableFog = true },
        };
        under.AddChild(field); return field;
    }
}
