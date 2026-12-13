using System.Collections.Generic;
using Remiris.Shared;

namespace Remiris.Skills;

/// <summary>
/// B17 stub. Soul XP comes from skill use and from story-flag milestones.
/// A milestone is not also quest XP. Attributes.SoulLevel stays the old attribute formula.
/// </summary>
public static class SoulProgress
{
    public static float Xp { get; private set; }
    public static int Level => System.Math.Clamp(LevelFor?.Invoke(Xp) ?? 1 + (int)(Xp / Constants.SoulXpPerLevel), 1, 99);
    /// <summary>v9 progression: the level table (Systems/Growth, data/progression/growth.json). Null = the flat prototype formula.</summary>
    public static System.Func<float, int> LevelFor;
    /// <summary>v9 progression: the share of skill-use XP that also feeds the soul (use XP is large; quests stay about 40%).</summary>
    public static float UseShare = 1f;
    static readonly HashSet<string> _fromFlags = new();

    /// <summary>Flag id to soul XP. Not quest XP. Each flag pays once.</summary>
    public static readonly Dictionary<string, float> Milestones = new()
    {
        ["katrina_saw_wade"] = 5f,
        ["wade_saved_player"] = 5f,
        ["prologue_path=citadel"] = 10f,
    };

    /// <summary>12/13 saves lane: extra XP paid on top of a gain (the Echo after a Remember load; Systems/Vessel). Null = none.</summary>
    public static System.Func<float, float> Boost;

    public static void NoteUse(float xp)
    {
        if (xp > 0f) Xp += xp + (Boost?.Invoke(xp) ?? 0f);
    }

    /// <summary>v9 co-op C3: XP the world paid out for a milestone or a quest (not skill use). A guest takes a share.</summary>
    public static event System.Action<string, float> WorldPaid;

    public static void NoteFlag(string flag)
    {
        if (string.IsNullOrEmpty(flag) || !_fromFlags.Add(flag)) return;
        if (Milestones.TryGetValue(flag, out float bonus)) { Xp += bonus; WorldPaid?.Invoke(flag, bonus); }
    }

    /// <summary>Quest XP. A flag that already paid as a milestone pays nothing here.</summary>
    public static float GrantQuest(string id, float xp)
    {
        if (xp <= 0f || _fromFlags.Contains(id) || Milestones.ContainsKey(id)) return 0f;
        Xp += xp + (Boost?.Invoke(xp) ?? 0f);
        WorldPaid?.Invoke(id, xp);
        return xp;
    }

    /// <summary>v9 NG+ rebirth: the soul comes back whole (Levels/Rebirth).</summary>
    public static void Restore(float xp) => Xp = System.Math.Max(0f, xp);

    public static void Reset()
    {
        Xp = 0f;
        _fromFlags.Clear();
    }
}
