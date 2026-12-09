using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Art;

namespace Remiris.Tests;

/// <summary>Art kit (12/09: grounded look, no toon): kit shader, dusk Environment, blend-proportion base figures. Tag: art.</summary>
public partial class CoreLoopTest
{
    async Task ArtKitTests()
    {
        var shader = ToonKit.ToonShader;
        Check(shader != null && shader.GetMode() == Shader.Mode.Spatial,
            "Art kit: workshop_toon.gdshader loads as a spatial shader", $"shader={(shader != null)}", "art");
        // 12/09 (Oriid's card): no toon shading. Both world shaders light smoothly (wrapped light, a specular) with no band steps.
        var band = GD.Load<Shader>(ProxyArt.ToonShaderPath);
        bool Grounded(Shader s) => s != null && !s.Code.Contains("specular_disabled") && s.Code.Contains("SPECULAR_LIGHT") && s.Code.Contains("wrap")
            && !s.Code.Contains("smoothstep(band_low") && !s.Code.Contains("smoothstep(band_lit");
        Check(Grounded(shader) && Grounded(band) && Remiris.Art.LightPalette.Lamp == "#E8B060" && Remiris.Art.LightPalette.Grate == "#C8CCDC"
            && Remiris.Art.LightPalette.ColdLamp == "#D8E4E8" && Remiris.Art.LightPalette.StoneGlow == "#FFE2A0",
            "Art look 12/09: kit and proxy shaders are grounded (no toon bands); light hexes match the inbox rulings",
            $"kit={Grounded(shader)} proxy={Grounded(band)}", "art");

        var holder = new Node3D { Name = "ArtKitProbe" };
        var opaque = new MeshInstance3D { Mesh = new BoxMesh(), MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#8A4E3A") } };
        var glass = new MeshInstance3D { Mesh = new BoxMesh(), MaterialOverride = new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha } };
        var flat = new MeshInstance3D { Mesh = new BoxMesh(), MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded } };
        holder.AddChild(opaque); holder.AddChild(glass); holder.AddChild(flat);
        AddChild(holder);
        int n = ToonKit.Apply(holder);
        var sm = opaque.MaterialOverride as ShaderMaterial;
        Color got = sm != null ? (Color)sm.GetShaderParameter("albedo") : default;
        Check(n == 1 && sm != null && got.IsEqualApprox(new Color("#8A4E3A"))
              && glass.MaterialOverride is StandardMaterial3D && flat.MaterialOverride is StandardMaterial3D,
            "Art kit: ToonKit.Apply turns opaque lit materials toon (same colour) and leaves transparent and unshaded ones alone",
            $"converted={n} toon={(sm != null)} glass/flat kept={(glass.MaterialOverride is StandardMaterial3D)}/{(flat.MaterialOverride is StandardMaterial3D)}", "art");
        holder.QueueFree();

        var env = GD.Load<Godot.Environment>(ToonKit.DuskEnvironmentPath);
        var lighting = GD.Load<PackedScene>(ToonKit.DuskLightingScenePath)?.Instantiate<Node3D>();
        var sun = lighting?.GetNodeOrNull<DirectionalLight3D>("DuskSun");
        Check(env != null && env.FogEnabled && sun != null && sun.LightColor.R > sun.LightColor.B,
            "Art kit: dusk Environment and lighting scene load; the dusk sun is warm",
            $"env={(env != null)} sun={(sun != null)} col={(sun?.LightColor.ToHtml() ?? "-")}", "art");
        lighting?.QueueFree();

        foreach (var (path, h) in new[] { ("res://art/kit/characters/blend_base_a.tscn", 1.80f), ("res://art/kit/characters/blend_base_b.tscn", 1.70f) })
        {
            var fig = GD.Load<PackedScene>(path)?.Instantiate<Node3D>();
            var mesh = fig?.GetNodeOrNull<MeshInstance3D>("Mesh");
            if (fig != null) AddChild(fig);
            await Frames(2);
            var box = mesh?.Mesh?.GetAabb() ?? default;
            var app = fig?.GetNodeOrNull<ToonApplier>("ToonApplier");
            Check(mesh != null && Mathf.Abs(box.Size.Y - h) < 0.05f && Mathf.Abs(box.Position.Y) < 0.02f && app != null && app.Converted > 0,
                $"Art kit: {path.Split('/').Last()} is {h:0.00} m tall, feet on y=0, and turns toon on ready",
                $"size={box.Size} pos={box.Position} converted={app?.Converted ?? -1}", "art");
            fig?.QueueFree();
        }
    }
}
