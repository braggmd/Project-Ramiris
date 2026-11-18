using Remiris.Core;

namespace Remiris.Story;

/// <summary>
/// B10 headless spike. One encounter-shaped step runner on story flags. Not a quest system.
/// </summary>
public static class EncounterSpike
{
    public const string Seen = "encounter.seen";
    public const string Fought = "encounter.fought";
    public const string Done = "encounter.done";

    /// <summary>Advance one beat when the previous flag is set. Returns whether a flag was written.</summary>
    public static bool Advance()
    {
        if (!StoryFlags.Has(Seen)) return false;
        if (!StoryFlags.Has(Fought)) { StoryFlags.Set(Fought); return true; }
        if (!StoryFlags.Has(Done)) { StoryFlags.Set(Done); return true; }
        return false;
    }

    /// <summary>The festival attack, through the encounter steps, then the seen flag.</summary>
    public static void ResolveFestival()
    {
        if (!StoryFlags.Has(Seen)) StoryFlags.Set(Seen);
        if (!StoryFlags.Has(Fought)) StoryFlags.Set(Fought);
        if (!StoryFlags.Has(Done)) StoryFlags.Set(Done);
        StoryFlags.SeeFestivalAttack();
    }
}
