using System.Collections.Generic;
using Remiris.Items;
using Remiris.Shared;

namespace Remiris.Combat;

/// <summary>v5.7 (Oriid, canon): the ONE place grip and guard names are spelled. Rename here and every HUD / help /
/// message line follows.</summary>
public static class GripNames
{
    public static string Of(Grip g) => g == Grip.Tight ? "Tight" : "Loose";
    public const string DualWield = "dual wield";
    public static string Describe(Grip g, bool dual) => g == Grip.Tight ? $"{Of(Grip.Tight)} (two-handed)" : dual ? $"{Of(Grip.Loose)} ({DualWield})" : $"{Of(Grip.Loose)} (one-handed)";
    public static string Of(Guard g) => g == Guard.Defense ? "Defense" : "Offense";
}

/// <summary>One weapon's efficiency per grip (multiplies damage; below 1 it also slows the swing).</summary>
public readonly record struct GripEfficiency(float Loose, float Tight, float Dual)
{
    public float For(Grip g, bool dual) => g == Grip.Tight ? Tight : dual ? Dual : Loose;
}

/// <summary>v5.7 (Oriid): the weapon proficiencies a skill level will exist for. Dual wield is a SKILL (canon); there is
/// no skill / XP system yet, so every level is 0 = unskilled.</summary>
public enum Proficiency { OneHanded, TwoHanded, DualWield }

/// <summary>Plug-in point for the coming skill system (Researcher's skill plan: efficiency = grip x grade x requirement
/// check x armour load). Gets the proficiency's skill level (0 = unskilled, the v5.7 default for everything) and returns a
/// multiplier on top of the grip table (1.0 = no change). Planned (NOT built): XP from use - very low against nothing,
/// more against a dummy, most against enemies or a teacher - with a proficiency-stat bonus to XP gain later.</summary>
public interface IWeaponSkillFactor
{
    float Factor(ItemDefinition weapon, Grip grip, bool dualWield, int skillLevel);
}

/// <summary>Default: no skills yet - level 0 is the table's unskilled value (x1.0 on top).</summary>
public sealed class NoSkillFactor : IWeaponSkillFactor
{
    public float Factor(ItemDefinition weapon, Grip grip, bool dualWield, int skillLevel) => 1f;
}

/// <summary>v5.7 (Oriid): per-weapon grip efficiency (PROTOTYPE default table) x the skill factor hook.</summary>
public static class WeaponEfficiency
{
    /// <summary>Default table by item id (PROTOTYPE). The Dual column is the UNSKILLED dual-wield value (Oriid: less
    /// damage, slower, worse control - see Constants.DualUnskilledTracking). Exception kept: heavy hammers are poor
    /// one-handed, and a dual-wielded hammer still beats a single one-handed hammer.</summary>
    public static readonly Dictionary<string, GripEfficiency> Table = new()
    {
        [ItemDatabase.StreetCleaver]  = new(1.00f, 1.10f, 0.75f),
        [ItemDatabase.GuardFlechette] = new(1.00f, 1.05f, 0.70f),
        [ItemDatabase.ShadowNeedle]   = new(1.00f, 0.90f, 0.80f),
        [ItemDatabase.IronMaul]       = new(0.55f, 1.00f, 0.70f),
        [ItemDatabase.GuardBlade]     = new(1.00f, 1.10f, 0.75f),
    };
    /// <summary>Weapons not in the table: by class (heavy blunt like the maul, the rest like the cleaver).</summary>
    public static GripEfficiency Default(ItemDefinition w) => w?.Class == WeaponClass.Blunt ? new(0.55f, 1.00f, 0.70f) : new(1.00f, 1.10f, 0.75f);

    public static IWeaponSkillFactor Skill = new NoSkillFactor();
    /// <summary>Skill level per proficiency (all 0 = unskilled in v5.7; nothing raises them yet).</summary>
    public static readonly Dictionary<Proficiency, int> SkillLevels = new();
    public static int SkillLevel(Proficiency p) => SkillLevels.TryGetValue(p, out var l) ? l : 0;
    public static Proficiency ProficiencyFor(Grip g, bool dual) => g == Grip.Tight ? Proficiency.TwoHanded : dual ? Proficiency.DualWield : Proficiency.OneHanded;

    public static GripEfficiency Of(ItemDefinition w) => w != null && Table.TryGetValue(w.Id, out var e) ? e : Default(w);
    /// <summary>Total efficiency = grip table x skill factor (1.0 until skills exist).</summary>
    public static float For(ItemDefinition w, Grip g, bool dual) => w == null ? 1f : Of(w).For(g, dual) * (Skill?.Factor(w, g, dual, SkillLevel(ProficiencyFor(g, dual))) ?? 1f);
    /// <summary>Swing-time multiplier from efficiency: 1 at >= 1, slower below (0.55 -> x1.45).</summary>
    public static float TimeMult(float eff) => eff >= 1f ? 1f : 1f + (1f - eff);
}
