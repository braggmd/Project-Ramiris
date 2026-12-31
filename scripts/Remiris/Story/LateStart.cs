using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;

namespace Remiris.Story;

/// <summary>12/31: --story-set=flag,flag gives a run that starts late (--chapter=quest:ID, the Windows build's Chapter 5 shortcuts) what a whole
/// game would have earned by then. Short words: powers (all seven), grammar=70 (percent), priests (the five hunts are over),
/// best (all that the best ending asks), ws:key=n (a world number),
/// cruel (one of the story's great choices taken the evil way, which is what the evil endings ask).</summary>
public static class LateStart
{
    /// <summary>Soul XP a whole game has when each act begins, read off the bots' whole runs of 12/31 (they do the main story and the hunts only).</summary>
    static readonly (string Route, float Xp)[] SoulAt =
    {
        (Campaign.Act1Route, 0f), (Campaign.Act2Route, 270f), (Campaign.Act3Route, 480f), (Campaign.Act4Route, 740f), (Campaign.Act5Route, 950f), (Campaign.AfterRoute, 1040f),
    };
    /// <summary>The soul XP a jump to this chapter should arrive with: the act's own, plus its share of the act for the quests before it.</summary>
    public static float SoulFor(string chapter)
    {
        if (string.IsNullOrEmpty(chapter)) return 0f;
        if (chapter is "after" or "end") return SoulAt[^1].Xp;
        var (route, quest) = chapter.StartsWith("quest:") ? (Campaign.ActRouteOf(chapter[6..]), chapter[6..]) : Campaign.QuestActStart.GetValueOrDefault(chapter, ("", ""));
        int i = System.Array.FindIndex(SoulAt, a => a.Route == route);
        if (i < 0) return 0f;
        var quests = QuestData.LoadRoute(route, new List<string>(), null)?.Quests?.ToList();
        int at = quests?.IndexOf(quest) ?? -1;
        if (at <= 0 || i + 1 >= SoulAt.Length) return SoulAt[i].Xp;
        return Mathf.Lerp(SoulAt[i].Xp, SoulAt[i + 1].Xp, (float)at / quests.Count);
    }
    /// <summary>A jump arrives with the level a whole game would have by then (12/31: the Chapter 5 shortcuts met Cassius at level 1, with nothing to spend).
    /// Never takes anything away, and a New Game from its first quest gets nothing.</summary>
    public static void Soul(string chapter)
    {
        float due = SoulFor(chapter);
        if (due > Remiris.Skills.SoulProgress.Xp) Remiris.Skills.SoulProgress.Restore(due);
    }

    static bool _done;
    /// <summary>What was set, for the bots' notes.</summary>
    public static string Given { get; private set; } = "";
    public static string Apply()
    {
        if (_done) return Given;
        _done = true;
        var set = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--story-set="))?["--story-set=".Length..].Split(',', System.StringSplitOptions.RemoveEmptyEntries) ?? System.Array.Empty<string>();
        foreach (var s in set)
            if (s.StartsWith("grammar=") && int.TryParse(s["grammar=".Length..], out int pct)) { for (int i = 0; i < Campaign.GrammarFragments && Campaign.GrammarPct() < pct; i++) StoryFlags.Set(Campaign.FlagGrammar + i); }
            else if (s.StartsWith("ws:") && s.Split('=') is { Length: 2 } kv && int.TryParse(kv[1], out int worth)) WorldState.Set(kv[0][3..], worth);   // ws:overtime_lost=1
            else if (s == "best") StoryFlags.Set(EndingRule.FlagBestReady);
            else if (s == "powers") foreach (var l in Labyrinths.All) StoryFlags.Set("power." + l.Id);
            else if (s == "priests") foreach (var p in StoryDraft.Priests.Where(p => p.Id != "cassius")) StoryFlags.Set(Campaign.FlagPriestDead + p.Id);
            else if (s == "cruel") { Remiris.Systems.HeartBands.Hook(); if (Remiris.Systems.HeartBands.Choices.FirstOrDefault(c => c.Main && c.Options.ContainsKey("evil")) is { } worst) { Remiris.Systems.HeartBands.Pick(worst.Id, "evil"); Remiris.Systems.Virtues.StampEvilRun(); } }
            else StoryFlags.Set(s);
        return Given = string.Join(", ", set);
    }
}
