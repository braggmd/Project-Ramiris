using System.Collections.Generic;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.World;

/// <summary>Per-material polarity multipliers + property flags.</summary>
public readonly record struct MaterialProfile(
    float Kinetic, float Thermal, float Electrostatic, float Gravitational, float Luminous, float Resonant,
    bool Flammable, bool Conductive, bool Crystal)
{
    public float Mul(Polarity p) => p switch
    {
        Polarity.Kinetic => Kinetic,
        Polarity.Thermal => Thermal,
        Polarity.Electrostatic => Electrostatic,
        Polarity.Gravitational => Gravitational,
        Polarity.Luminous => Luminous,
        _ => Resonant,
    };
}

/// <summary>
/// The only material table (BUILD_CONTEXT.md §7: "5 materials x 6 polarity muls + flags"). The five materials and the
/// flag names (flammable / conductive / crystal) are from the docs; every multiplier value is PROTOTYPE.
/// </summary>
public static class MaterialProfiles
{
    public static readonly Dictionary<MaterialKind, MaterialProfile> Table = new()
    {
        //                                   Kin   Thm   Elec  Grav  Lum   Res    flam   cond   crystal
        { MaterialKind.Debris,  new MaterialProfile(1.0f, 1.0f, 0.5f, 1.0f, 1.0f, 0.5f,  true,  false, false) },
        { MaterialKind.Timber,  new MaterialProfile(1.0f, 1.0f, 0.5f, 1.0f, 1.0f, 0.8f,  true,  false, false) },
        { MaterialKind.Stone,   new MaterialProfile(0.8f, 0.5f, 0.3f, 1.0f, 1.0f, 1.0f,  false, false, false) },
        { MaterialKind.Crystal, new MaterialProfile(0.9f, 0.8f, 0.8f, 1.0f, 1.5f, 1.5f,  false, false, true) },
        { MaterialKind.Metal,   new MaterialProfile(0.9f, 1.2f, 1.5f, 1.0f, 1.2f, 1.2f,  false, true,  false) },
        // v5.5 (Oriid): Thrall bodies are black sludge, and the sludge burns - Pyre sets every Thrall type on fire
        { MaterialKind.Sludge,  new MaterialProfile(0.9f, 1.2f, 0.6f, 1.0f, 1.0f, 0.8f,  true,  false, false) },
    };

    public static MaterialProfile Get(MaterialKind k) => Table[k];

    /// <summary>PROTOTYPE heat model. Capacity slows the change. Conductivity speeds heating. CoolPerSecond is the drop once the wave is gone.
    /// IgniteAt and ExpandAt are fractions of max heat. Below zero means that material does not ignite or expand.</summary>
    public readonly record struct ThermalTraits(float Capacity, float Conductivity, float CoolPerSecond, float IgniteAt, float ExpandAt);

    static ThermalTraits ThermalDefault(MaterialKind k) => k switch
    {
        MaterialKind.Metal => new(0.35f, 2.4f, 1.6f, -1f, 0.80f),
        MaterialKind.Stone => new(1.8f, 0.30f, 0.12f, -1f, -1f),
        MaterialKind.Timber => new(1.0f, 0.80f, 0.35f, 0.70f, -1f),
        MaterialKind.Debris => new(0.9f, 0.9f, 0.4f, 0.75f, -1f),
        MaterialKind.Sludge => new(0.8f, 1.0f, 0.45f, 0.55f, -1f),
        _ => new(1.4f, 0.4f, 0.2f, -1f, -1f),
    };

    static string Id(MaterialKind k) => k switch
    {
        MaterialKind.Timber => "timber",
        MaterialKind.Stone => "stone",
        MaterialKind.Metal => "metal",
        MaterialKind.Debris => "debris",
        MaterialKind.Sludge => "sludge",
        MaterialKind.Crystal => "crystal",
        _ => "crystal",
    };

    public static ThermalTraits Thermal(MaterialKind k)
    {
        var d = ThermalDefault(k);
        string id = Id(k);
        return new ThermalTraits(
            LiveTuning.Get($"mat.{id}.heat_capacity", d.Capacity),
            LiveTuning.Get($"mat.{id}.heat_conductivity", d.Conductivity),
            LiveTuning.Get($"mat.{id}.heat_cool", d.CoolPerSecond),
            d.IgniteAt,
            d.ExpandAt);
    }

    /// <summary>0 to 1. Metal is high. Stone and wood are low. Wet is applied by the caller.</summary>
    public static float Electrical(MaterialKind k)
    {
        float fallback = k switch
        {
            MaterialKind.Metal => Constants.ElecMetal,
            MaterialKind.Sludge => Constants.ElecSludge,
            MaterialKind.Crystal => Constants.ElecCrystal,
            MaterialKind.Debris => Constants.ElecDebris,
            MaterialKind.Timber => Constants.ElecTimber,
            MaterialKind.Stone => Constants.ElecStone,
            _ => 0.1f,
        };
        return LiveTuning.Get($"mat.{Id(k)}.elec", fallback);
    }
}
