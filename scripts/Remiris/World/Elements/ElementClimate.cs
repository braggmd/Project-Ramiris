using Godot;
using Remiris.Shared;

namespace Remiris.World;

/// <summary>Drought and dew (OPTION, 12/04, Claude's addition to Oriid's weather list). Reads the weather thread's
/// climate (spells, day part, weather); never sets the weather itself.
/// Drought: every day a dry spell runs, the land gets drier: fuel catches a little faster and wet things dry faster,
/// growing day by day (capped), so the third day of a dry spell is tinder. A wet spell leaves the undergrowth damp.
/// Dew lives on the grid (ElementGrid.Dew, set by the weather thread): a quick Pyre only dries dewy grass, and fire
/// spreads slower into it.</summary>
public static class ElementClimate
{
    /// <summary>How many days the current dry run has lasted, counting today (0 when it isn't a dry spell). Capped at 6.</summary>
    public static int DryDays(int day)
    {
        int n = 0;
        while (n < 6 && day - n >= 1 && Climate.SpellAt(day - n) == Spell.Dry) n++;
        return n;
    }

    /// <summary>(catch, dry) multipliers for the drought or damp of a day, on top of the day part and the weather.</summary>
    public static (float catchScale, float dry) DroughtFor(int day)
    {
        var spell = Climate.SpellAt(day);
        if (spell == Spell.Wet) return (ElementTuning.DampCatch, 0.85f);
        int d = DryDays(day);
        if (d <= 1) return (1f, 1f);
        return (1f + ElementTuning.DroughtPerDay * (d - 1), 1f + 0.1f * (d - 1));
    }
}
