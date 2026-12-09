using System;
using System.Collections.Generic;
using System.Linq;
using Remiris.Combat;
using Remiris.Field;
using Remiris.Items;
using Remiris.Shared;

namespace Remiris.Skills;

/// <summary>v6 skill + attribute FOUNDATION (Researcher's skill plan, Oriid A-2..A-7). Minimal on purpose: attributes,
/// Soul Level, tiers, use-based proficiency XP, the Dual Wield skill, three-tier reveal and story-lock gates. NOT built
/// (hooks only): skill combinations and level-3 branching. Every number lives in Constants (v6 PROTOTYPE block).</summary>
/// <remarks>v10 (12/09, RAM-11; genre lock 12/05, Design C): the seven v6 attributes folded into the three sides of Oriid's
/// tree. Physical took Might, Stamina and Agility; Magical took Willpower and Attunement; Intelligence took Precision and
/// Presence. A skill's main stat is its family's side (martial = Physical, powers = Magical); its needs moved with the
/// fold (two needs on one side keep the higher). Old saves name the old seven: their points come back free (the one
/// respec when the fold lands), see <see cref="AttrFold"/>.</remarks>
public enum Attr { Physical, Magical, Intelligence }

/// <summary>v10 (12/09): where each of the seven old attribute names went, for old saves and old data.</summary>
public static class AttrFold
{
    public static readonly IReadOnlyDictionary<string, Attr> Old = new Dictionary<string, Attr>(StringComparer.OrdinalIgnoreCase)
    {
        ["Might"] = Attr.Physical, ["Stamina"] = Attr.Physical, ["Agility"] = Attr.Physical,
        ["Willpower"] = Attr.Magical, ["Attunement"] = Attr.Magical,
        ["Precision"] = Attr.Intelligence, ["Presence"] = Attr.Intelligence,
    };
    /// <summary>A stat name from a save or data: one of the three (old = false), or one of the old seven (old = true,
    /// a = its side).</summary>
    public static bool TryParse(string name, out Attr a, out bool old)
    {
        old = false;
        if (Enum.TryParse(name, false, out a) && Enum.IsDefined(a)) return true;
        old = Old.TryGetValue(name ?? "", out a);
        return old;
    }
    /// <summary>Puts saved stat values back. Three-stat names load as they are. A save from before the fold names the old
    /// seven: their base points are not carried (the stats stay at the start, so every point is free again: the one
    /// respec), and their permanent merges go to their side, the highest of each side kept.</summary>
    public static void Restore(Attributes at, IReadOnlyDictionary<string, int> baseVals, IReadOnlyDictionary<string, int> perm)
    {
        if (baseVals != null) foreach (var (k, v) in baseVals) if (TryParse(k, out var a, out bool old) && !old) at.Base[a] = v;
        if (perm == null) return;
        var folded = new Dictionary<Attr, int>();
        foreach (var (k, v) in perm)
            if (TryParse(k, out var a, out bool old))
            {
                if (!old) at.Permanent[a] = v;
                else folded[a] = Math.Max(folded.GetValueOrDefault(a), v);
            }
        foreach (var (a, v) in folded) at.Permanent[a] = Math.Max(at.Permanent[a], v);
    }
}

/// <summary>Where a use happened - sets the XP multiplier (Oriid: air &lt; dummy &lt; enemy &lt; teacher).</summary>
public enum XpSource { Air, Dummy, Enemy, Teacher }

/// <summary>A-6 reveal tiers, plus A-7's story lock (a distinct state with the locked-door icon).</summary>
public enum Reveal { Blacked, Grayed, Full, StoryLocked }

/// <summary>Attributes 0-100 with three internal layers. The UI only ever shows Combined plus a small +N (Buff);
/// the layers are debug-only (Oriid A-2/A-3).</summary>
public sealed class Attributes
{
    public readonly Dictionary<Attr, int> Base = new(), Permanent = new(), Temporary = new();
    public Attributes() { Reset(); }
    public void Reset() { foreach (var a in Enum.GetValues<Attr>()) { Base[a] = Constants.AttributeStart; Permanent[a] = 0; Temporary[a] = 0; } }
    public int Combined(Attr a) => Math.Clamp(Base[a] + Permanent[a] + Temporary[a], 0, 100);
    /// <summary>The "+N" next to the number: everything above the base (permanent merges + temporary buffs).</summary>
    public int Buff(Attr a) => Combined(a) - Math.Clamp(Base[a], 0, 100);
    /// <summary>Soul Level (A-3; formula still open as SK-N22). PROTOTYPE: 1 + Soul points spent on base attributes
    /// above their start value, capped at 99.</summary>
    public int SoulLevel => Math.Clamp(1 + Enum.GetValues<Attr>().Sum(a => Math.Max(0, Math.Min(100, Base[a]) - Constants.AttributeStart)), 1, 99);
    /// <summary>Attribute tier (canon Nov 4): 0 below 10, I 10-25, II 25-50, III 50-75, IV 75-95, V 95-99, VI 100.
    /// Boundaries belong to the higher tier.</summary>
    public static int Tier(int v) => v >= 100 ? 6 : v >= 95 ? 5 : v >= 75 ? 4 : v >= 50 ? 3 : v >= 25 ? 2 : v >= 10 ? 1 : 0;
    public static string TierName(int t) => t switch { 1 => "I", 2 => "II", 3 => "III", 4 => "IV", 5 => "V", 6 => "VI", _ => "-" };
    public static string Symbol(Attr a) => a switch { Attr.Physical => "PHY", Attr.Magical => "MAG", _ => "INT" };
}

/// <summary>One skill. Glyph = Framer's Skill Glyphs v1.1 placeholder id (res://textures/v6/glyphs/remiris_skill_{Glyph}_420.png;
/// null = text only). GradeArt = the id that has novice / master / legendary grade art (only Repel in v1.1).</summary>
public sealed record SkillDef(string Id, string Name, string Family, Attr MainStat, Dictionary<Attr, int> Needs,
    string Glyph = null, Polarity? Power = null, string StoryGate = null, string GradeArt = null);

public sealed class SkillState
{
    public float Xp;
    public bool Learned;
    public int Level => Skills.LevelFor(Xp);
}

/// <summary>Hooks only (Oriid: no skill combinations and no level-3 branching in v6).</summary>
public interface ISkillComboHook { SkillDef Combine(SkillDef a, SkillDef b); }
public interface ISkillBranchHook { IReadOnlyList<string> BranchesAt(SkillDef skill, int level); }

public static class Skills
{
    public static readonly Attributes Attrs = new();
    public static readonly Dictionary<string, SkillState> State = new();
    /// <summary>A-7 story nodes found so far (quest lines / teachers). Story content sets these later.</summary>
    public static readonly HashSet<string> StoryUnlocked = new();
    public static ISkillComboHook ComboHook;     // v6: hook only - null
    public static ISkillBranchHook BranchHook;   // v6: hook only - null
    /// <summary>The active dominant hand (A-5) - the player wires this to the Primary hand setting.</summary>
    public static Func<Hand> DominantHand = () => Hand.Right;
    /// <summary>12/09 plan job 8: Intelligence and Study fruit speed every skill's XP (Growth binds it).</summary>
    public static Func<float> XpMult;
    public static event Action<string, int> LevelUp;
    public static float LastAward { get; private set; }

    public const string DualWield = "dual_wield", LooseGrip = "loose_grip", TightGrip = "tight_grip", Parry = "guard_parry";

    static Dictionary<Attr, int> N(params (Attr, int)[] x) => x.ToDictionary(p => p.Item1, p => p.Item2);

    /// <summary>The v6 list: the martial examples from the skill plan §7 plus Framer's glyph skills (§3a). Needs are
    /// PROTOTYPE placeholders (some deliberately high so the three reveal tiers show).</summary>
    public static readonly List<SkillDef> Defs = new()
    {
        new(LooseGrip,  "Loose Grip",      "Martial", Attr.Physical, N((Attr.Physical, 8))),
        new(TightGrip,  "Tight Grip",      "Martial", Attr.Physical, N((Attr.Physical, 10))),
        new(DualWield,  "Dual Wield",      "Martial", Attr.Physical, N((Attr.Physical, 12))),
        new(Parry,      "Guard and Parry", "Martial", Attr.Physical, N((Attr.Intelligence, 6))),
        new("ignite",   "Ignite",          "Remiris", Attr.Magical,  N((Attr.Magical, 8)),                            "ignite",  Polarity.Thermal),
        new("frost",    "Frost",           "Remiris", Attr.Magical,  N((Attr.Magical, 8)),                            "frost",   Polarity.Kinetic),
        new("rime_form","Rime Form",       "Remiris", Attr.Magical,  N((Attr.Magical, 22)),                           "rime_form", Polarity.Kinetic),
        new("shock",    "Shock",           "Remiris", Attr.Magical,  N((Attr.Magical, 10)),                           "shock",   Polarity.Electrostatic),
        new("chain_lightning", "Chain Lightning", "Remiris", Attr.Magical, N((Attr.Magical, 35), (Attr.Intelligence, 20)), "chain_lightning", Polarity.Electrostatic),
        new("mend",     "Mend",            "Remiris", Attr.Magical,  N((Attr.Intelligence, 12)),                      "mend",    Polarity.Luminous),
        new("well",     "Well",            "Remiris", Attr.Magical,  N((Attr.Magical, 10), (Attr.Intelligence, 8)),  "well",    Polarity.Gravitational),
        new("anchor",   "Anchor",          "Remiris", Attr.Magical,  N((Attr.Physical, 40)),                          "anchor",  Polarity.Gravitational),
        new("repel",    "Repel",           "Remiris", Attr.Magical,  N((Attr.Magical, 9)),                            "repel",   Polarity.Resonant, GradeArt: "repel"),
        new("unbind",   "Unbind",          "Remiris", Attr.Magical,  N((Attr.Magical, 14)),                           "unbind",  Polarity.Resonant, StoryGate: "teacher_unbind"),
        new("douse",    "Douse",           "Remiris", Attr.Magical,  N((Attr.Magical, 8)),                            "douse",   Polarity.Aqua),
        new("tide",     "Tide",            "Remiris", Attr.Magical,  N((Attr.Magical, 50)),                           "tide",    Polarity.Aqua),
    };
    public static SkillDef Def(string id) => Defs.FirstOrDefault(d => d.Id == id);
    public static SkillState Of(string id) { if (!State.TryGetValue(id, out var s)) State[id] = s = new SkillState(); return s; }
    public static int Level(string id) => Of(id).Level;

    /// <summary>Level from XP (Constants.SkillLevelXp: index = level, 0-10).</summary>
    public static int LevelFor(float xp) { int l = 0; for (int i = 1; i < Constants.SkillLevelXp.Length; i++) if (xp >= Constants.SkillLevelXp[i]) l = i; return l; }
    /// <summary>Levels 1-5 are "discovered" (weaker), 5-10 the full skill (WB-G7).</summary>
    public static bool IsDiscoveredOnly(int level) => level >= 1 && level < Constants.SkillDiscoverMax;
    /// <summary>Strength multiplier: 0.6 at level 1 rising to 1.0 at level 5; 0 if not learned.</summary>
    public static float Potency(int level) => level <= 0 ? 0f : level >= Constants.SkillDiscoverMax ? 1f
        : Constants.DiscoveredPotencyAt1 + (1f - Constants.DiscoveredPotencyAt1) * (level - 1) / (Constants.SkillDiscoverMax - 1f);

    /// <summary>How many attribute points short of the requirement (0 = met). Uses the worst attribute.</summary>
    public static int Gap(SkillDef d) => d.Needs.Count == 0 ? 0 : d.Needs.Max(kv => Math.Max(0, kv.Value - Attrs.Combined(kv.Key)));
    public static bool StoryLocked(SkillDef d) => d.StoryGate != null && !StoryUnlocked.Contains(d.StoryGate);
    /// <summary>A-6/A-7. Judgement call (SK-N26 open): a story lock shows the locked-door icon even when the skill is
    /// also more than 20 points short.</summary>
    public static Reveal RevealOf(SkillDef d)
    {
        if (StoryLocked(d)) return Reveal.StoryLocked;
        int g = Gap(d);
        return g > Constants.RevealBlackGap ? Reveal.Blacked : g > Constants.RevealFullGap ? Reveal.Grayed : Reveal.Full;
    }
    public static bool CanLearn(SkillDef d) => !StoryLocked(d) && Gap(d) == 0;
    public static bool Learn(string id) { var d = Def(id); if (d == null || !CanLearn(d)) return false; var s = Of(id); if (!s.Learned) { s.Learned = true; s.Xp = Math.Max(s.Xp, Constants.SkillLevelXp[1]); } SyncHooks(); return true; }

    public static float SourceMult(XpSource s) => s switch { XpSource.Air => Constants.XpAir, XpSource.Dummy => Constants.XpDummy, XpSource.Enemy => Constants.XpEnemy, _ => Constants.XpTeacher };
    /// <summary>Main-stat boost: x(1 + 0.02 per point above 10), capped at x2.</summary>
    public static float StatMult(Attr main) => Math.Min(Constants.XpStatBonusCap, 1f + Constants.XpStatBonusPerPoint * Math.Max(0, Attrs.Combined(main) - Constants.AttributeStart));
    /// <summary>A-5: the active dominant hand earns 1.25x, the off hand 1x - even while dual wielding. Read live, so a
    /// swap moves the bonus at once; XP already earned is never recalculated.</summary>
    public static float HandMult(Hand h) => h == DominantHand() ? Constants.XpDominantHand : Constants.XpOffHand;

    /// <summary>Award use XP to a learned skill. Returns the XP added (0 when the skill isn't learned).</summary>
    public static float Award(string id, XpSource src, Hand hand, float uses = 1f)
    {
        var d = Def(id); var s = Of(id);
        if (d == null || !s.Learned) { LastAward = 0f; return 0f; }
        int before = s.Level;
        float xp = Constants.XpPerUse * uses * SourceMult(src) * StatMult(d.MainStat) * HandMult(hand) * (XpMult?.Invoke() ?? 1f);
        s.Xp += xp; LastAward = xp; SoulProgress.NoteUse(xp * SoulProgress.UseShare);
        if (s.Level != before) { SyncHooks(); LevelUp?.Invoke(id, s.Level); }
        return xp;
    }

    /// <summary>A weapon swing / cast landed (or whiffed). Picks the proficiency skill(s) and awards XP.</summary>
    public static void OnUse(Grip grip, bool dual, Hand hand, XpSource src)
    {
        Award(grip == Grip.Tight ? TightGrip : LooseGrip, src, hand);
        if (dual) Award(DualWield, src, hand);
    }
    public static string SkillForPower(Polarity p) => p switch
    {
        Polarity.Thermal => "ignite",
        Polarity.Kinetic => "frost",
        Polarity.Electrostatic => "shock",
        Polarity.Luminous => "mend",
        Polarity.Gravitational => "well",
        Polarity.Resonant => "repel",
        Polarity.Aqua => "douse",
        _ => null,
    };

    /// <summary>Push skill levels into the v5.7 weapon-efficiency hook. Unlearned Dual Wield = level 0 = the v5.7
    /// unskilled values, unchanged.</summary>
    public static void SyncHooks()
    {
        WeaponEfficiency.SkillLevels[Proficiency.DualWield] = Of(DualWield).Learned ? Level(DualWield) : 0;
        WeaponEfficiency.SkillLevels[Proficiency.OneHanded] = Of(LooseGrip).Learned ? Level(LooseGrip) : 0;
        WeaponEfficiency.SkillLevels[Proficiency.TwoHanded] = Of(TightGrip).Learned ? Level(TightGrip) : 0;
        WeaponEfficiency.Skill = SkillFactor.Instance;
    }
    /// <summary>Dual-wield lock-on tracking: v5.7 unskilled value, +0.05 per Dual Wield level, max 1.</summary>
    public static float DualTracking => Math.Min(1f, Constants.DualUnskilledTracking + Constants.DualTrackingPerLevel * WeaponEfficiency.SkillLevel(Proficiency.DualWield));

    /// <summary>Grade for the art (SK-N7 still open; PROTOTYPE): levels 1-4 Novice, 5-9 Master, 10 Legendary.</summary>
    public static string GradeOf(int level) => level >= 10 ? "legendary" : level >= Constants.SkillDiscoverMax ? "master" : level >= 1 ? "novice" : null;
    public static string GlyphPath(SkillDef d)
    {
        if (d.Glyph == null) return null;
        var g = GradeOf(Level(d.Id));
        if (d.GradeArt != null && g != null && Of(d.Id).Learned) return $"res://textures/v6/glyphs/remiris_skill_{d.GradeArt}_{g}_230.png";
        return $"res://textures/v6/glyphs/remiris_skill_{d.Glyph}_420.png";
    }
    /// <summary>The 3-frame glow loop frames (only Ignite and Shock have them in v1.1; others pulse procedurally).</summary>
    public static string[] GlowFrames(SkillDef d) => d.Glyph is "ignite" or "shock" ? new[] { 1, 2, 3 }.Select(i => $"res://textures/v6/glyphs/remiris_skill_{d.Glyph}_shift_f{i}_260.png").ToArray() : null;

    public static void Reset()
    {
        Attrs.Reset(); State.Clear(); StoryUnlocked.Clear(); LastAward = 0f; SoulProgress.Reset();
        WeaponEfficiency.SkillLevels.Clear(); WeaponEfficiency.Skill = new NoSkillFactor();
    }
}

/// <summary>v6 skill factor: only Dual Wield changes anything yet. Each level adds 3 % of the unskilled dual value's gap
/// toward 1.0 (PROTOTYPE), so level 10 dual wield = x1.3 on top of the unskilled column (capped so dual never beats 1.0
/// of the Loose column). Level 0 = x1.0 = v5.7.</summary>
public sealed class SkillFactor : IWeaponSkillFactor
{
    public static readonly SkillFactor Instance = new();
    public float Factor(ItemDefinition weapon, Grip grip, bool dualWield, int skillLevel)
    {
        if (!dualWield || grip == Grip.Tight || skillLevel <= 0) return 1f;
        var e = WeaponEfficiency.Of(weapon);
        float f = 1f + Constants.DualSkillFactorPerLevel * skillLevel;
        float cap = e.Dual > 0f ? Math.Max(1f, e.Loose / e.Dual) : 1f;
        return Math.Min(f, cap);
    }
}
