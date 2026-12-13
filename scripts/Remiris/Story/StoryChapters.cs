using System.Collections.Generic;
using System.Linq;
using Remiris.Core;

namespace Remiris.Story;

/// <summary>
/// The story's chapters as the player sees them (Oriid's card 12/13: Before, Chapters 1 to 5, After; Chapter 1 is one
/// grounding arc from the temple Awakening to the Flame's writ; old Acts 4 and 5 are Chapter 5).
/// The acts stay the internal ids (quest files, routes, ws.act and saves keep them), so nothing saved moves.
/// Act 1 is split by story flags: before the Awakening it is still Before (the years), from the Awakening until Chapter 1
/// ends it is Chapter 1, and after that Chapter 2. Until the writ quest exists, clearing Pyre ends Chapter 1.
/// </summary>
public static class StoryChapters
{
    public const string Before = "before", After = "after";
    /// <summary>Set by the Awakening (campaign.awakened); the writ scene sets <see cref="FlagWrit"/>.</summary>
    public const string FlagAwakened = "campaign.awakened", FlagWrit = "flame.writ.offered", FlagPyre = "labyrinth.pyre.cleared";

    public static IEnumerable<string> Ids => StoryDraft.ChapterTitles.Select(c => c.Id);
    public static bool Known(string id) => !string.IsNullOrEmpty(id) && StoryDraft.ChapterTitles.Any(c => c.Id == id);
    public static string Title(string id) => StoryDraft.ChapterTitles.FirstOrDefault(c => c.Id == id).Title ?? "";

    /// <summary>"Chapter 1: Nobody", or "Before" / "After".</summary>
    public static string Label(string id) => id is Before or After ? Title(id) : Known(id) ? $"Chapter {id}: {Title(id)}" : "";

    /// <summary>True once Chapter 1's arc is over (the writ is offered, or Pyre is cleared until the writ quest exists).</summary>
    public static bool ChapterOneDone => StoryFlags.Has(FlagWrit) || StoryFlags.Has(FlagPyre);

    /// <summary>The chapter for an act id (prologue, 1 to 5, epilogue), reading story flags only to split Act 1.</summary>
    public static string OfAct(string act) => act switch
    {
        "1" => !StoryFlags.Has(FlagAwakened) && !ChapterOneDone ? Before : ChapterOneDone ? "2" : "1",
        "2" => "3",
        "3" => "4",
        "4" or "5" => "5",
        "epilogue" => After,
        _ => Before,
    };

    /// <summary>The chapter the player is in now.</summary>
    public static string Current => OfAct(QuestLog.Act);

    public static List<string> Validate()
    {
        var errs = new List<string>();
        foreach (var a in QuestData.ActNames) if (!Known(OfAct(a))) errs.Add($"chapters: act {a} maps to no chapter");
        if (Ids.Count() != 7) errs.Add("chapters: expected Before, 1 to 5 and After");
        var saved = StoryFlags.All.ToList();
        try
        {
            StoryFlags.Clear(FlagAwakened); StoryFlags.Clear(FlagWrit); StoryFlags.Clear(FlagPyre);
            string years = OfAct("1");
            StoryFlags.Set(FlagAwakened);
            string one = OfAct("1");
            StoryFlags.Set(FlagPyre);
            string two = OfAct("1");
            if (years != Before || one != "1" || two != "2") errs.Add($"chapters: Act 1 split wrong (years={years} awakened={one} pyre={two})");
            if (OfAct("4") != "5" || OfAct("5") != "5") errs.Add("chapters: old Acts 4 and 5 must both be Chapter 5");
            if (Label("1") != "Chapter 1: " + Title("1") || Label(After) != "After") errs.Add("chapters: labels wrong");
        }
        finally { StoryFlags.Load(saved); }
        return errs;
    }
}
