using System.Collections.Generic;
using Godot;
using Remiris.Core;

namespace Remiris.Art;

/// <summary>Art kit. Since Oriid's card of 12/09 the look is GROUNDED STYLIZED REALISM: the kit shader (old file name
/// workshop_toon.gdshader, kept so materials and batchers keep working) is smooth wrapped light with a soft specular, not
/// toon bands. Dusk light and Blend proportions stay. The "Toon" names below are historical.
/// Opt-in. Nothing calls this by default, so existing scenes and tests keep their StandardMaterial3D.
/// <c>ToonKit.Apply(root)</c> swaps every opaque, lit StandardMaterial3D under <paramref name="root"/> for a
/// <c>workshop_toon.gdshader</c> ShaderMaterial with the same colour, texture and glow.
/// Transparent and unshaded materials (VFX, HUD markers, runes) are left alone.</summary>
public static class ToonKit
{
    public const string ShaderPath = "res://art/kit/shaders/workshop_toon.gdshader";
    public const string DuskEnvironmentPath = "res://art/kit/lighting/dusk_environment.tres";
    public const string DuskLightingScenePath = "res://art/kit/lighting/dusk_lighting.tscn";

    static Shader _shader;
    static readonly Dictionary<Material, ShaderMaterial> Cache = new();

    public static Shader ToonShader => _shader ??= EngineCalls.Load<Shader>(ShaderPath);

    /// <summary>A toon material in one flat colour, with optional glow (lamps, windows, power colours).</summary>
    public static ShaderMaterial Make(Color albedo, Color? emission = null, float emissionEnergy = 0f)
    {
        var m = new ShaderMaterial { Shader = ToonShader };
        m.SetShaderParameter("albedo", albedo);
        if (emission is Color e)
        {
            m.SetShaderParameter("emission", e);
            m.SetShaderParameter("emission_energy", emissionEnergy);
        }
        return m;
    }

    /// <summary>True when a material should become toon: an opaque, lit StandardMaterial3D.</summary>
    public static bool Convertible(Material m) =>
        m is StandardMaterial3D s
        && s.Transparency == BaseMaterial3D.TransparencyEnum.Disabled
        && s.ShadingMode != BaseMaterial3D.ShadingModeEnum.Unshaded;

    /// <summary>Toon copy of a StandardMaterial3D. Copies are shared per source material.</summary>
    public static ShaderMaterial From(StandardMaterial3D s)
    {
        if (Cache.TryGetValue(s, out var hit)) return hit;
        var m = Make(s.AlbedoColor,
            s.EmissionEnabled ? s.Emission : null,
            s.EmissionEnabled ? s.EmissionEnergyMultiplier : 0f);
        // Triplanar textures need world UVs the toon shader does not compute; keep their colour only.
        if (s.AlbedoTexture != null && !s.Uv1Triplanar) m.SetShaderParameter("albedo_texture", s.AlbedoTexture);
        Cache[s] = m;
        return m;
    }

    /// <summary>Swap materials under <paramref name="root"/>. Returns how many slots changed.</summary>
    public static int Apply(Node root)
    {
        int n = 0;
        foreach (var node in root.FindChildren("*", "", true, false))
            n += ApplyOne(node);
        n += ApplyOne(root);
        return n;
    }

    static int ApplyOne(Node node)
    {
        int n = 0;
        if (node is GeometryInstance3D g && Convertible(g.MaterialOverride))
        {
            g.MaterialOverride = From((StandardMaterial3D)g.MaterialOverride);
            n++;
        }
        if (node is MeshInstance3D mi && mi.Mesh != null && mi.MaterialOverride == null)
        {
            for (int i = 0; i < mi.GetSurfaceOverrideMaterialCount(); i++)
            {
                var active = mi.GetActiveMaterial(i);
                if (!Convertible(active)) continue;
                mi.SetSurfaceOverrideMaterial(i, From((StandardMaterial3D)active));
                n++;
            }
        }
        // CSG shapes keep their material on each concrete type, so it is read and set by property name
        if (node is CsgPrimitive3D csg && csg.Get("material").As<Material>() is Material csgMat && Convertible(csgMat))
        {
            csg.Set("material", From((StandardMaterial3D)csgMat));
            n++;
        }
        return n;
    }

    /// <summary>Put the dusk Environment on a WorldEnvironment (or make one under <paramref name="root"/>).</summary>
    public static WorldEnvironment UseDusk(Node root)
    {
        var env = EngineCalls.Load<Godot.Environment>(DuskEnvironmentPath);
        var we = root.FindChildren("*", "WorldEnvironment", true, false) is { Count: > 0 } list
            ? (WorldEnvironment)list[0]
            : null;
        if (we == null)
        {
            we = new WorldEnvironment { Name = "WorldEnvironment" };
            root.AddChild(we);
        }
        we.Environment = env;
        return we;
    }
}
