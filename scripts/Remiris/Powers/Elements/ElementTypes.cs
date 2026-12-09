using Godot;
using Remiris.Shared;

namespace Remiris.World;

/// <summary>v9 world chemistry (OPTION, 12/03): the eight things a power, a weapon, the weather or a fire can give off.
/// The world reacts to stimuli, never to a power's name, so a new source is one line in <see cref="Stimuli.Of"/>.
/// Table: vault Claude/systems/Powers_depth_pass_v1_OPTION.md, "The full reaction table".</summary>
/// v9 (12/04, all seven powers): Pull = Draw's gravity well (gathers clouds, draws flames in, tears cracked and roped pieces
/// down); Dark = Shadow, Dawnlight's dark twin (snuffs small flames and lamps, leaves a pool of dark to hide in). Appended only.
public enum Stimulus { Heat, Cold, Wet, Shock, Force, Blast, Light, Sound, Pull, Dark }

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
    /// also Sound; Draw's is also Pull. Dawnlight gives Light; a Shadow wielder's Dawnlight casts give Dark instead (ElementWorld.ShadowSide).</summary>
    public static Stimulus[] Of(Polarity p) => p switch
    {
        Polarity.Thermal => new[] { Stimulus.Heat },
        Polarity.Kinetic => new[] { Stimulus.Cold },          // internal Kinetic = Hoarfrost (Elements.cs)
        Polarity.Aqua => new[] { Stimulus.Wet },
        Polarity.Electrostatic => new[] { Stimulus.Shock },
        Polarity.Resonant => new[] { Stimulus.Force, Stimulus.Sound },
        Polarity.Gravitational => new[] { Stimulus.Force, Stimulus.Pull },   // a pull, not a push: ElementWorld drops Force's direction for Draw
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
    /// <summary>The temperature a fire on this fuel settles at (0.75 = an ordinary orange flame; see <see cref="FireTint"/>).</summary>
    public static float FuelTemp(Surface s) => s switch
    {
        Surface.Grass => 0.7f, Surface.Brush => 0.8f, Surface.Planks => 0.75f, Surface.Cloth => 0.7f, Surface.Sludge => 1.05f, _ => 0.75f,
    };

    /// <summary>The temperature a fire lit by heat of this strength starts at: a quick Pyre about 0.7 (orange), a charged
    /// one about 1.2 (yellow-white), lightning about 1.55 (white going blue).</summary>
    public static float TempFromHeat(float strength) => 0.35f + 0.55f * strength;

    /// <summary>Fire colour by temperature: deep red (dying, smothered), orange (ordinary), yellow, white, blue-white.</summary>
    public static Color FireTint(float temp)
    {
        if (temp < 0.75f) return new Color("#B8281A").Lerp(new Color("#FF7A22"), Mathf.Clamp((temp - 0.35f) / 0.4f, 0f, 1f));
        if (temp < 1.05f) return new Color("#FF7A22").Lerp(new Color("#FFD24A"), (temp - 0.75f) / 0.3f);
        if (temp < 1.35f) return new Color("#FFD24A").Lerp(new Color("#FFF4DC"), (temp - 1.05f) / 0.3f);
        return new Color("#FFF4DC").Lerp(new Color("#A8D4FF"), Mathf.Clamp((temp - 1.35f) / 0.35f, 0f, 1f));
    }

    /// <summary>Volt arc colour by level (the shock's strength): bright cyan for a quick cast, cyan-white charged (white under a colour filter),
    /// violet at full power, white-pink for a sky strike.</summary>
    public static Color VoltTint(float level)
    {
        // readability pass (12/04): the quick arc was #4FA8FF, the same blue as clear water (it hid on the water it made
        // deadly); it is now a bright cyan. The charged arc turns white under every colour filter (cyan reads as ice or as the quick arc there).
        var quick = ElementPalette.VoltQuick; var charged = ElementPalette.VoltCharged;
        if (level < 1f) return quick.Lerp(charged, Mathf.Clamp((level - 0.5f) / 0.5f, 0f, 1f));
        if (level < 1.5f) return charged.Lerp(new Color("#9A5CFF"), (level - 1f) / 0.5f);
        return new Color("#9A5CFF").Lerp(new Color("#FFB0E8"), Mathf.Clamp((level - 1.5f) / 0.7f, 0f, 1f));
    }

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
