using System.Collections.Generic;
using Remiris.Shared;

namespace Remiris.World;

/// <summary>Per-material polarity multipliers + property flags.</summary>
public readonly record struct MaterialProfile(
    float Kinetic, float Thermal, float Electrostatic, float Gravitational, float Luminous, float Resonant,
    bool Flammable, bool Conductive, bool Crystal)
{
    public float Mul(Polarity p) => p switch
    {
        Polarity.Kinetic => Kinetic, Polarity.Thermal => Thermal, Polarity.Electrostatic => Electrostatic,
        Polarity.Gravitational => Gravitational, Polarity.Luminous => Luminous, _ => Resonant,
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
}
