using System;
using System.Collections.Generic;
using System.Linq;
using Remiris.Field;
using Remiris.Shared;

namespace Remiris.Skills;

public enum ComboKind { SkillCombo, CrossReaction, Sync }

/// <summary>v6.1 (Oriid, addendum 3): a combo / reaction that has a glyph. Placeholder data - WB-G5 (combos) is still open.</summary>
public sealed record ComboDef(string Id, string Name, ComboKind Kind, string Glyph, string[] Parts, (Polarity a, Polarity b)? Pair, string UnlockFlag)
{
    public string GlyphPath => ComboGlyphs.Dir + Glyph + "_420.png";
}

/// <summary>v6.1: Framer's combo glyph sample v1 (420 px in game; the 840 px source lives in art_source/v61/combos).
/// Cutting Rush is a PLACEHOLDER skill combo (Slash + Flash Step) - neither skill nor the combo system exists yet, so
/// it is unlocked only by the debug flag (F2 / Dbg "combo.cutting_rush") and does nothing in play.</summary>
public static class ComboGlyphs
{
    public const string Dir = "res://textures/v61/combos/";
    public static readonly ComboDef[] Defs =
    {
        new("cutting_rush", "Cutting Rush", ComboKind.SkillCombo, "remiris_combo_cutting_rush", new[] { "Slash", "Flash Step" }, null, "combo.cutting_rush"),
        new("plasma_burst", "Plasma burst", ComboKind.CrossReaction, "remiris_combo_plasma_burst", new[] { "Pyre", "Volt" }, (Polarity.Thermal, Polarity.Electrostatic), null),
        new("storm_well", "Storm well", ComboKind.CrossReaction, "remiris_combo_storm_well", new[] { "Volt", "Draw" }, (Polarity.Electrostatic, Polarity.Gravitational), null),
        new("steam_veil", "Steam Veil", ComboKind.Sync, "remiris_combo_steam_veil", new[] { "Aqua", "Pyre" }, (Polarity.Thermal, Polarity.Aqua), null),
    };
    /// <summary>Debug unlocks (placeholder skill combos have no real unlock yet).</summary>
    public static readonly HashSet<string> Unlocked = new();
    public static bool IsUnlocked(ComboDef d) => d.UnlockFlag == null || Unlocked.Contains(d.UnlockFlag);

    public static ComboDef ForName(string reactionName) => Defs.FirstOrDefault(d => string.Equals(d.Name, reactionName, StringComparison.OrdinalIgnoreCase));
    public static ComboDef ForPair(Polarity a, Polarity b) => Defs.FirstOrDefault(d => d.Pair is { } p && ((p.a == a && p.b == b) || (p.a == b && p.b == a)));

    /// <summary>Raised when a sync fires (v6.2.1: every sync; the glyph is null when the sync has none).</summary>
    public static event Action<ComboDef> Fired;
    public static event Action<string, bool, ComboDef> SyncFired;
    public static readonly List<string> Log = new();
    public static ComboDef LastFired { get; private set; }
    public static string LastName { get; private set; }
    public static bool LastHeavy { get; private set; }
    public static void NotifyReaction(string name, bool heavy = false)
    {
        var d = ForName(name);
        LastName = name; LastHeavy = heavy;
        Log.Add(heavy ? name + " (heavy)" : name); if (Log.Count > 20) Log.RemoveAt(0);
        SyncFired?.Invoke(name, heavy, d);
        if (d == null) return;
        LastFired = d;
        Fired?.Invoke(d);
    }
    public static void Reset() { Unlocked.Clear(); Log.Clear(); LastFired = null; LastName = null; LastHeavy = false; }
}
