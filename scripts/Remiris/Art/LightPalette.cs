using Godot;

namespace Remiris.Art;

/// <summary>Ramiris world light colours (12/09 inbox rulings RAM-55 to RAM-59, vault For_Claude answers). One place for
/// the hexes so lamps, grates and the Stone never drift into a power colour. Power colours (Dawnlight #FFE296, Hoarfrost
/// #96C4FF ...) stay on powers only; the one exception is the floor seal of the Dawnlight gate.</summary>
public static class LightPalette
{
    /// <summary>The Lumen pillar and the halo band (warm white; RAM-55). The city's crystal conduit lamps share it.</summary>
    public const string Lumen = "#FFF1E0";
    /// <summary>Street lamps, lanterns and stall lights (the art bible lamp; RAM-57b). No oil: crystal or tallow.</summary>
    public const string Lamp = "#E8B060";
    /// <summary>Lit windows (the art bible window).</summary>
    public const string Window = "#D89040";
    /// <summary>A burst drain grate's cold upward light (RAM-57a). Never the Lumen hue.</summary>
    public const string Grate = "#C8CCDC";
    /// <summary>A dark (unlit) lamp's glass (RAM-57c).</summary>
    public const string DarkLamp = "#8A7A5A";
    /// <summary>Tovik's cold lamp: pale lamp glass, not Hoarfrost (RAM-57d).</summary>
    public const string ColdLamp = "#D8E4E8";
    /// <summary>The Stone (PR_temple_stone / DN_awaken_stone): its sunburst glow and emission, and its warm cream body (RAM-58, RAM-59).</summary>
    public const string StoneGlow = "#FFE2A0", StoneEmit = "#FFC860", StoneBody = "#E8E0C8";
    /// <summary>Petrified bodies: cool, rough white marble, apart from the Stone's warm cream (RAM-58e).</summary>
    public const string Petrified = "#E6E6E2";

    public static Color C(string hex) => new(hex);
}
