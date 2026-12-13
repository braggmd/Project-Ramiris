using System.Linq;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    /// <summary>Direction rethink 12/13 (Oriid's card): the player sees Before, Chapters 1 to 5 and After; acts stay internal.</summary>
    void ChapterTests()
    {
        var errs = StoryChapters.Validate();
        Check(errs.Count == 0, "chapters: every act maps to a chapter; Act 1 splits into Before, Chapter 1 (Awakening to the writ) and Chapter 2; old Acts 4 and 5 are Chapter 5",
            string.Join("; ", errs.Take(3)), "chapters");
        var saved = StoryFlags.All.ToList();
        try
        {
            StoryFlags.Set(StoryChapters.FlagAwakened); StoryFlags.Clear(StoryChapters.FlagPyre); StoryFlags.Clear(StoryChapters.FlagWrit);
            string where = StoryChapters.Label(StoryChapters.OfAct(Campaign.ActOf("1.2")));
            Check(where == "Chapter 1: " + StoryChapters.Title("1") && !where.Contains("Campaign:"),
                "chapters: a campaign save made after the Awakening is labelled with its chapter, not the internal id", $"label={where}", "chapters");
        }
        finally { StoryFlags.Load(saved); }
    }
}
