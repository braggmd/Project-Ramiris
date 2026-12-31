using System.Collections.Generic;
using System.Linq;
using Remiris.Story;

namespace Remiris.Debugging;

/// <summary>12/31: how long a bot spent in each chapter of the story (Before, 1 to 5, After), with what it counted there. A bot that
/// skips the walks is far quicker than a person, so the fights and the reading are kept apart from the whole. [DRAFT - Claude]</summary>
public sealed class ChapterClock
{
    public sealed class Span { public string Chapter; public float Seconds, FightSeconds; public int Fights, Deaths, Words, Cards; public readonly List<string> Quests = new(); }
    public readonly List<Span> Spans = new();
    float _t0, _f0; int _n0, _d0, _w0, _c0;

    public Span Now => Spans.LastOrDefault();

    /// <summary>Once a frame, with the bot's running totals. Returns the line to note when a chapter has just ended.</summary>
    public string Tick(float seconds, float fightSeconds = 0f, int fights = 0, int deaths = 0, int words = 0, int cards = 0)
    {
        string at = StoryChapters.Current, line = null;
        if (Now == null || Now.Chapter != at)
        {
            if (Now != null) line = Line(Now);
            Spans.Add(new Span { Chapter = at });
            _t0 = seconds; _f0 = fightSeconds; _n0 = fights; _d0 = deaths; _w0 = words; _c0 = cards;
        }
        var s = Now;
        s.Seconds = seconds - _t0; s.FightSeconds = fightSeconds - _f0; s.Fights = fights - _n0; s.Deaths = deaths - _d0; s.Words = words - _w0; s.Cards = cards - _c0;
        string q = Remiris.Systems.QuestCampaign.Current;
        if (q.Length > 0 && !s.Quests.Contains(q)) s.Quests.Add(q);
        return line;
    }

    public static string Line(Span s) => $"chapter {s.Chapter}: {s.Seconds:0} s, {s.Quests.Count} quests, {s.Fights} fights in {s.FightSeconds:0} s, {s.Deaths} deaths, {s.Words} words on {s.Cards} cards (about {s.Words / FightBot.ReadWordsPerMinute:0} min to read)";
    public IEnumerable<string> Lines => Spans.Select(Line);
}
