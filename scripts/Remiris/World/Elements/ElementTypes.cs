using Remiris.Shared;

namespace Remiris.World;

/// <summary>v9 world chemistry (OPTION, 12/03): the eight things a power, a weapon, the weather or a fire can give off.
/// The world reacts to stimuli, never to a power's name, so a new source is one line in <see cref="Stimuli.Of"/>.
/// Table: vault Claude/systems/Powers_depth_pass_v1_OPTION.md, "The full reaction table".</summary>
public enum Stimulus { Heat, Cold, Wet, Shock, Force, Blast, Light, Sound }

/// <summary>What a patch of ground is made of. One cell of <see cref="ElementGrid"/> holds one surface.
/// None = bare ground that nothing changes (the default everywhere nobody painted).</summary>
/// Sludge = the Mender's black water: Aqua washes it clean for good (it turns to clear water), fire only burns it off
/// for a while, and it coats anyone wading in it with oil.
public enum Surface { None, Grass, Brush, Planks, Cloth, Stone, Ancient, Metal, Water, Ice, Mud, Snow, Ash, Sludge }

/// <summary>What a breakable structure is made of. Ancient = Inheritance (divine-age) work: it never breaks.</summary>
public enum StructMat { Timber, Rope, Cloth, Stone, Ancient, Metal, Ice, Crystal, Glass }

public static class Stimuli
{
    /// <summary>The stimuli each power gives off (its cast lands). Thrum and Draw give Force (push or pull); Thrum's ring is
    /// also Sound. Dawnlight gives Light only. Shadow (Dawnlight's dark twin) gives nothing to the world yet.</summary>
    public static Stimulus[] Of(Polarity p) => p switch
    {
        Polarity.Thermal => new[] { Stimulus.Heat },
        Polarity.Kinetic => new[] { Stimulus.Cold },          // internal Kinetic = Hoarfrost (Elements.cs)
        Polarity.Aqua => new[] { Stimulus.Wet },
        Polarity.Electrostatic => new[] { Stimulus.Shock },
        Polarity.Resonant => new[] { Stimulus.Force, Stimulus.Sound },
        Polarity.Gravitational => new[] { Stimulus.Force },
        Polarity.Luminous => new[] { Stimulus.Light },
        _ => System.Array.Empty<Stimulus>(),
    };

    public static bool Flammable(Surface s) => s is Surface.Grass or Surface.Brush or Surface.Planks or Surface.Cloth or Surface.Sludge;

    /// <summary>Seconds a full cell of this fuel burns.</summary>
    public static float Fuel(Surface s) => s switch
    {
        Surface.Grass => ElementTuning.FuelGrass,
        Surface.Brush => ElementTuning.FuelBrush,
        Surface.Planks => ElementTuning.FuelPlanks,
        Surface.Cloth => ElementTuning.FuelCloth,
        Surface.Sludge => ElementTuning.FuelSludge,
        _ => 0f,
    };

    /// <summary>How fast heat soaks in (1 = grass). Dry brush catches fastest, planks slowest.</summary>
    public static float Catch(Surface s) => s switch
    {
        Surface.Brush => 1.6f,
        Surface.Grass => 1f,
        Surface.Cloth => 1.8f,
        Surface.Planks => 0.45f,
        Surface.Sludge => 0.7f,
        _ => 0f,
    };

    public static bool Conducts(Surface s) => s is Surface.Metal or Surface.Water;
    public static bool Walkable(Surface s) => s != Surface.Water;
}
