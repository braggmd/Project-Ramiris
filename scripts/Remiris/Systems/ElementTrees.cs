using System;
using System.Collections.Generic;
using System.Linq;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Skills;

namespace Remiris.Systems;

/// <summary>
/// [DRAFT - Claude] quests thread 12/04 quest-flow audit. Each element's tree tier as story flags tree.&lt;power&gt;.tier&lt;n&gt;.
/// The personal steps behind every King's Trial (q_own_*, data/lore/personal_steps.json: "opens once that element's tree
/// is at tier 5") start on tree.&lt;power&gt;.tier5, and nothing set it: the seven own steps, their Ascension forks and the
/// full Awakening (every own step is a seed, Systems/Ascension) could never open in play. The tree is the power's own
/// skill (ignite, frost, shock, douse, repel, well, mend; levels 1-10, full from 5), so tier n = that skill at level n.
/// Flags stay set (a respec never closes a door already opened). A power carried into New Game+ (carried.&lt;power&gt;)
/// counts as tier 5, as the personal-steps note says.
/// </summary>
public static class ElementTrees
{
    public static readonly (string Power, Polarity Pol)[] Powers =
    {
        ("pyre", Polarity.Thermal), ("hoarfrost", Polarity.Kinetic), ("volt", Polarity.Electrostatic), ("aqua", Polarity.Aqua),
        ("thrum", Polarity.Resonant), ("draw", Polarity.Gravitational), ("dawnlight", Polarity.Luminous),
    };
    public const int OwnStepTier = 5;
    static bool _installed;

    public static string PowerOfSkill(string skill) => Powers.FirstOrDefault(p => Remiris.Skills.Skills.SkillForPower(p.Pol) == skill).Power ?? "";
    public static int TierOf(string power) { var p = Powers.FirstOrDefault(x => x.Power == power); return p.Power == null ? 0 : Remiris.Skills.Skills.Level(Remiris.Skills.Skills.SkillForPower(p.Pol)); }
    public static string Flag(string power, int tier) => $"tree.{power}.tier{tier}";

    public static void Note(string power, int level)
    {
        if (power.Length == 0) return;
        for (int n = 1; n <= Math.Min(level, 10); n++) if (!StoryFlags.Has(Flag(power, n))) StoryFlags.Set(Flag(power, n));
    }

    /// <summary>Set every tier flag the current skills (and NG+ carried powers) reach. Safe to call any time (on load).</summary>
    public static void Sync()
    {
        foreach (var (power, _) in Powers)
        {
            Note(power, TierOf(power));
            if (StoryFlags.Has("carried." + power)) Note(power, OwnStepTier);
        }
    }

    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        Remiris.Skills.Skills.LevelUp += (skill, level) => Note(PowerOfSkill(skill), level);
        StoryFlags.FlagSet += f => { if (f.StartsWith("carried.")) Note(f[8..], OwnStepTier); };
        SaveV2.FlagsLoaded += Sync;   // a save from before 12/04 gets its tiers from its skills
        Sync();
    }
}
