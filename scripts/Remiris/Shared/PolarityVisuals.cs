using System.Collections.Generic;
using Godot;

namespace Remiris.Shared;

/// <summary>Look of one polarity.
/// Primary = main hue (and the RMB / positive write). Accent = the sheet's second swatch.
/// Negative = color used for the MMB / negative write (Thermal cold, Gravity hill, Luminous shroud, ...).</summary>
public readonly record struct PolarityLook(Color Primary, Color Accent, Color Negative, float Glow, string Glyph, string Shape, string Motion);

/// <summary>
/// THE single color table for polarities, statuses, overload stages and the world palette.
/// Source: art sheet /workspace/ramiris/art/remiris_polarity_look_sheet_v2.png ("Remiris · Polarity Look Sheet", v2).
/// Hex values marked [sheet] are printed on v2. [sampled] = not printed, picked from the sheet's pixels.
/// [not on sheet] = v2 doesn't cover it; the nearest sheet color is used.
/// Nothing else in the code hard-codes a polarity color.
/// </summary>
public static class PolarityVisuals
{
    static Color H(string hex) => Godot.Color.FromHtml(hex);

    public static readonly Dictionary<Polarity, PolarityLook> Table = new()
    {
        { Polarity.Kinetic, new(H("#EAF4FF"), H("#C8F5FF"), H("#C8F5FF"), 3.0f, "K",           // v6.1 Framer final: Hoarfrost #EAF4FF frosty white
            "chevrons and straight speed streaks", "fast linear push, short trail, snap stop") },
        { Polarity.Thermal, new(H("#E0442A"), H("#FFC896"), H("#96C4FF"), 3.0f, "T",   /* v6.1 Framer final: Pyre #E0442A */           // [sheet] heat orange, shimmer peach, cold ice blue
            "split disc, warm half and cold half", "heat rises in shimmer, cold falls as frost") },
        { Polarity.Electrostatic, new(H("#C77DFF"), H("#F2E6FF"), H("#F2E6FF"), 4.0f, "E",   /* v6.1: Volt #C77DFF, white-hot core #F2E6FF */     // [sheet]
            "jagged branching zigzags", "instant flicker, crawls along metal") },
        { Polarity.Gravitational, new(H("#6B4FA8"), H("#2A1A4A"), H("#A08CF0"), 2.0f, "G",   /* v6.1: Draw glow #6B4FA8 (primary, so VFX stay visible), fill #2A1A4A */     // [sheet]
            "tightening rings around a black core", "slow inward spiral, light bends at the rim") },
        { Polarity.Luminous, new(H("#FFE296"), H("#FFF8DC"), H("#2E2A3F"), 5.0f, "L",          // [sheet] gold / white; shroud #2E2A3F (v2 "shroud #2E2A3F hides")
            "radiant star, long and short rays", "bloom swells, then a clean flash") },
        { Polarity.Resonant, new(H("#3FE0B0"), H("#AAFFE1"), H("#AAFFE1"), 3.0f, "R",          // [sheet]
            "concentric ripples and sine waves", "pulsing rings that travel outward") },
        { Polarity.Aqua, new(H("#245CDC"), H("#9BB8F2"), H("#9BB8F2"), 2.5f, "A",              // v6.1 Framer final: Aqua #245CDC deep blue
            "falling drop root, spray fan", "spray arcs out, drips settle") },
    };

    /// <summary>Gravitational black core. [sampled] ~#06040E.</summary>
    public static readonly Color GravityCore = H("#2A1A4A");   // v6.1: Draw dark well
    /// <summary>Gold seal = Remiris itself (ring around every polarity on the sheet). [sampled] ~#DBB878.</summary>
    public static readonly Color SealGold = H("#DBB878");

    /// <summary>v6.1: Volt's white-hot core (bolts / arcs draw it inside the violet).</summary>
    public static readonly Color VoltCore = H("#F2E6FF");
    /// <summary>v6.1: Draw's dark-well fill (#2A1A4A) under its #6B4FA8 glow.</summary>
    public static readonly Color DrawFill = H("#2A1A4A");
    /// <summary>v6.1: fill colour of a power's slot / body (Draw = dark well, others = primary).</summary>
    public static Color Fill(Polarity p) => p == Polarity.Gravitational ? DrawFill : Table[p].Primary;
    /// <summary>v6.1: inner core colour (Volt = white-hot core, others = accent).</summary>
    public static Color Core(Polarity p) => p == Polarity.Electrostatic ? VoltCore : Table[p].Accent;

    /// <summary>Art Bible final (12/03): the colour a power wears on the HUD (Pyre glyph orange, Hoarfrost halo blue, others their main hue).</summary>
    public static Color Hud(Polarity p) => p switch
    {
        Polarity.Thermal => PyreHud,
        Polarity.Kinetic => HoarfrostHud,
        _ => Table[p].Primary,
    };
    public static readonly Color PyreHud = H("#FF7A2E");
    public static readonly Color HoarfrostHud = H("#96C4FF");
    /// <summary>Art Bible final: Shadow is true black with this violet rim.</summary>
    public static readonly Color ShadowRim = H("#6A3A8A");

    public static PolarityLook Get(Polarity p) => Table[p];
    public static Color Color(Polarity p, bool negative = false) => negative ? Table[p].Negative : Table[p].Primary;
    public static Color Accent(Polarity p) => Table[p].Accent;

    // ---- Overload · ungrammatical discharge [sheet v2]. Safe uses the gold seal.
    public static readonly Color OverloadSafe = SealGold;
    public static readonly Color OverloadWarning = H("#FFBE46");
    public static readonly Color OverloadCritical = H("#EB3C32");
    public static readonly Color OverloadExploding = H("#FFFAF0");

    /// <summary>Shroud rim: "gold rim at 25%" [sheet v2] = SealGold at 25 % alpha.</summary>
    public static readonly Color ShroudRim = new(SealGold, 0.25f);
    /// <summary>Pitch sheen (Oriid 12/04: no oil in the world; the status id stays "oil") [sheet v2] "Oil #2A2418, sheen #7A5CA0".</summary>
    public static readonly Color OilSheen = H("#7A5CA0");
    public static Color Overload(OverloadState s) => s switch
    {
        OverloadState.Safe => OverloadSafe,
        OverloadState.Warning => OverloadWarning,
        OverloadState.Critical => OverloadCritical,
        _ => OverloadExploding,
    };

    // ---- "Dark Cloud" world palette: muted, warm, low-poly world so Remiris color is the loudest thing on screen. [sheet]
    // gen_scenes.py mirrors these values for the generated .tscn materials (keep in sync).
    public static readonly Color Basalt = H("#2B2D3A");
    public static readonly Color Slate = H("#4A4E63");
    public static readonly Color SinteredStone = H("#C9B99A");
    public static readonly Color OldBrass = H("#967848");
    public static readonly Color Timber = H("#6E5A48");
    public static readonly Color Verdigris = H("#6E8C80");
    public static readonly Color LampAmber = H("#E8B060");

    /// <summary>Material state tints - "tint the surface, not the object" [sheet v2 Material States], keyed by StatusIds.
    /// "bound" is the sheet's Welded. Dazzled / revealed use the Luminous swatches [sheet]. Detuned is [not on sheet]
    /// and uses Verdigris from the Dark Cloud palette.</summary>
    public static readonly Dictionary<string, Color> StatusColors = new()
    {
        { "heated",   H("#FF9E5A") },   // warm edge glow
        { "smolder",  H("#C2471E") },   // ember flecks, thin smoke
        { "burn",     H("#FF6A1A") },   // open flame
        { "charred",  H("#1E1A18") },   // matte black, ash
        { "scorch",   H("#C45A18") },   // dry heat on something that will not catch
        { "chilled",  H("#CFEFFF") },   // frost rim
        { "frozen",   H("#96C4FF") },   // ice skin, slows
        { "wet",      H("#4A6E8A") },   // darker, glossy
        { "steam",    H("#D8E2E8") },   // soft white puffs
        { "oil",      H("#2A2418") },   // sheen #7A5CA0 (OilSheen)
        { "charged",  H("#C77DFF") },   // crawling sparks
        { "bound",    H("#3FE0B0") },   // Welded: teal seam lines
        { "shrouded", H("#2E2A3F") },   // gold rim at 25% (ShroudRim)
        { "detuned",  H("#6E8C80") },   // [not on sheet] Verdigris
        { "stunned",  H("#F2E6FF") },   // [not on sheet] v5 Electricity stun = Electrostatic accent
        { "dazzled",  H("#FFF8DC") },   // Luminous accent
        { "revealed", H("#FFE296") },   // Luminous primary
    };

    /// <summary>States whose tint also emits light (glow); the rest are matte surface tints.</summary>
    public static readonly HashSet<string> GlowingStates = new() { "heated", "smolder", "burn", "scorch", "charged", "bound", "revealed", "dazzled", "stunned" };

    public static Color Status(string id) =>
        Remiris.Core.AccessOptions.ColourMode is >= 1 and <= 3 && StatusBySet[Remiris.Core.AccessOptions.ColourMode - 1].TryGetValue(id, out var f) ? f
        : StatusColors.TryGetValue(id, out var c) ? c : Colors.White;

    /// <summary>Readability pass (elements thread, 12/04): foe marks that collapse under a colour filter (Access > Colour
    /// filter), checked by simulation (Powers/Elements/ElementPalette.Audit). Red-weak and green-weak: stunned turns electric
    /// yellow (it matched the chilled frost rim) and steam a greyer white. Blue-weak: stunned turns magenta (it matched
    /// dazzled) and shrouded a lighter violet-black (it matched pitch). Every other mark keeps its sheet colour.</summary>
    static readonly Dictionary<string, Color>[] StatusBySet =
    {
        new() { { "stunned", H("#FFFF32") }, { "steam", H("#B8C0C4") } },
        new() { { "stunned", H("#FFFF32") }, { "steam", H("#B8C0C4") } },
        new() { { "stunned", H("#FF60FF") }, { "shrouded", H("#4A3A6A") } },
    };

    /// <summary>Conduit: bound = resonant teal, ringing (unbound, dangerous) = overload critical red.</summary>
    public static readonly Color ConduitBound = H("#3FE0B0");
    public static readonly Color ConduitRinging = OverloadCritical;
}
