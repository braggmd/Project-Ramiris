using Remiris.Core;

namespace Remiris.Story;

public enum Age { Child, Teen, Adult }

/// <summary>v9 M1: the player's age stage (vault: child through the Festival and Lockdown, teen from the Act 1 time
/// skip, adult from the Awakening). Stored as one story flag, "age.stage.child|teen|adult".
/// RomanceAllowed fails closed: it is true only when the adult flag itself is set. A missing or unknown stage reads
/// as Child, so nothing romantic can ever be offered by accident.</summary>
public static class AgeStage
{
    public const string Prefix = "age.stage.";

    public static Age Current =>
        StoryFlags.Has(Prefix + "adult") ? Age.Adult : StoryFlags.Has(Prefix + "teen") ? Age.Teen : Age.Child;

    public static void Set(Age a)
    {
        StoryFlags.ClearPrefix(Prefix);
        StoryFlags.Set(Prefix + a.ToString().ToLowerInvariant());
    }

    public static bool RomanceAllowed() => StoryFlags.Has(Prefix + "adult") && !StoryFlags.Has(Prefix + "teen") && !StoryFlags.Has(Prefix + "child");

    public static string Label => Current switch { Age.Adult => "adult", Age.Teen => "teen", _ => "child" };
}
