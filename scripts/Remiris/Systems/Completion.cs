using System;
using System.Collections.Generic;
using System.Linq;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>
/// [DRAFT - Claude] quests thread 12/04: 100% completion across New Game+ lives, and warnings before anything is missed.
///
/// The life ledger. A rebirth resets the world (Levels/Rebirth), so before this the record only counted the life in hand:
/// a quest closed by a choice, a city work, a labyrinth step or a lit waystone from an earlier life no longer counted,
/// and 100% could only be reached in one life (which some exclusive quests make impossible). Now everything this life
/// finished is written to the soul at the rebirth (Rebirth.Carry.Ever) and comes back as ever.&lt;key&gt; flags, and the
/// record counts this life OR any earlier one. Keys: quest.&lt;id&gt;, lab.&lt;labyrinth&gt;.&lt;step&gt;, works.&lt;id&gt;.&lt;n&gt;, bounty.&lt;template&gt;,
/// map.region.&lt;id&gt;, map.stone.&lt;id&gt;, map.place.&lt;id&gt;. Endings, Field Grammar and the codex already carried.
///
/// Missables. An act turning closes every side quest whose acts end there. When the main story reaches the last quest of
/// an act, <see cref="Warn"/> names what will close (once per act per life), so nothing is lost without a word. A quest
/// missed is never lost for good: it comes back in the next life, and the record counts it there.
/// </summary>
public static class Completion
{
    public const string EverPrefix = "ever.", WarnedPrefix = "missable.warned.";
    public static readonly string[] LabSteps = { "walk", "keeper", "cleared", "proving", "trial", "own_step" };
    /// <summary>The missable warning: (act closing, quest titles). The HUD shows it; the journal keeps the line.</summary>
    public static Action<string, List<string>> Warn;
    public static string LastWarning { get; private set; } = "";
    /// <summary>The main route's quests in order (the running campaign's route; tests point it at a loaded route).</summary>
    public static Func<string[]> RouteQuests = () => QuestCampaign.Route?.Quests;
    static bool _installed;

    public static bool Ever(string key) => StoryFlags.Has(EverPrefix + key);

    // ---------------------------------------------------------------- what this life finished
    /// <summary>Every completion key this life has earned (written to the soul at a rebirth).</summary>
    public static List<string> KeysNow()
    {
        var keys = new List<string>();
        if (!QuestLog.Loaded) QuestLog.Load(new List<string>());
        keys.AddRange(QuestLog.All.Keys.Where(q => QuestLog.State(q) == "done").Select(q => "quest." + q));
        foreach (var l in Labyrinths.All) foreach (var s in LabSteps) if (StoryFlags.Has(Labyrinths.Prefix + l.Id + "." + s)) keys.Add($"lab.{l.Id}.{s}");
        foreach (var w in CityWorks.Works) for (int n = 1; n <= CityWorks.StageOf(w.Id); n++) keys.Add($"works.{w.Id}.{n}");
        foreach (var t in Bounties.Templates.Keys) if (BountyPaid(t)) keys.Add("bounty." + t);
        WorldMap.RegionById("lucendra");
        foreach (var r in WorldMap.Regions.Where(r => !r.OffMap)) if (WorldMap.StateOf(r.Id) >= WorldMap.Known.Seen) keys.Add("map.region." + r.Id);
        foreach (var w in WorldMap.Waystones) if (WorldMap.Lit(w)) keys.Add("map.stone." + w.Id);
        foreach (var p in WorldMap.Places) if (WorldMap.PlaceKnown(p)) keys.Add("map.place." + p.Id);
        return keys;
    }

    static bool BountyPaid(string template)
    {
        string head = WorldState.ValuePrefix + "bounty." + template + ".";
        return StoryFlags.All.Any(f => f.StartsWith(head) && f.Contains(".count="));
    }

    /// <summary>This life's keys plus the earlier lives' (Rebirth.Gather).</summary>
    public static List<string> Gather(IEnumerable<string> earlier)
    {
        var all = new SortedSet<string>(earlier ?? Enumerable.Empty<string>());
        foreach (var k in KeysNow()) all.Add(k);
        foreach (var f in StoryFlags.All.Where(f => f.StartsWith(EverPrefix))) all.Add(f[EverPrefix.Length..]);
        return all.ToList();
    }

    /// <summary>Earlier lives' keys back as flags (Rebirth.Apply).</summary>
    public static void Restore(IEnumerable<string> ever) { foreach (var k in ever ?? Enumerable.Empty<string>()) StoryFlags.Set(EverPrefix + k); }

    // ---------------------------------------------------------------- the record
    static int Count(IEnumerable<string> keys, HashSet<string> now) => keys.Count(k => now.Contains(k) || Ever(k));

    /// <summary>Every part of the record, counting this life or any earlier one.</summary>
    public static List<RunStats.Part> Parts()
    {
        var flags = StoryFlags.All.ToHashSet();
        var now = KeysNow().ToHashSet();
        var parts = new List<RunStats.Part>();
        Codex.Load();
        parts.Add(new RunStats.Part("Foe codex", Codex.Foes.Keys.Count(id => flags.Contains(Codex.SeenPrefix + id)), Codex.Foes.Count));
        parts.Add(new RunStats.Part("People met", Codex.People.Count(id => flags.Contains(Codex.MetPrefix + id)), Codex.People.Count));
        parts.Add(new RunStats.Part("Field Grammar", GrammarNotebook.Found, GrammarNotebook.Total));
        WorldMap.RegionById("lucendra");
        var map = WorldMap.Regions.Where(r => !r.OffMap).Select(r => "map.region." + r.Id)
            .Concat(WorldMap.Waystones.Select(w => "map.stone." + w.Id)).Concat(WorldMap.Places.Select(p => "map.place." + p.Id)).ToList();
        parts.Add(new RunStats.Part("Map", Count(map, now), map.Count));
        var labs = Labyrinths.All.SelectMany(l => LabSteps.Select(s => $"lab.{l.Id}.{s}")).ToList();
        parts.Add(new RunStats.Part("Labyrinths", Count(labs, now), labs.Count));
        if (!QuestLog.Loaded) QuestLog.Load(new List<string>());
        var quests = QuestLog.All.Keys.Select(q => "quest." + q).ToList();
        parts.Add(new RunStats.Part("Quests finished", Count(quests, now), quests.Count));
        var bounties = Bounties.Templates.Keys.Select(t => "bounty." + t).ToList();
        parts.Add(new RunStats.Part("Bounties", Count(bounties, now), bounties.Count));
        var works = CityWorks.Works.SelectMany(w => Enumerable.Range(1, w.Stages.Count).Select(n => $"works.{w.Id}.{n}")).ToList();
        parts.Add(new RunStats.Part("City works", Count(works, now), works.Count));
        parts.Add(new RunStats.Part("Endings", EndingTracker.SeenCount, EndingTracker.All.Length));
        var achs = Remiris.Platform.StoreAchievements.All;
        parts.Add(new RunStats.Part("Feats", achs.Count(a => Remiris.Platform.PlatformHub.Backend.IsUnlocked(a.Api)), achs.Count));
        return parts;
    }

    // ---------------------------------------------------------------- missables
    static int ActNum(string a) => a == "prologue" ? 0 : a == "epilogue" ? 6 : int.TryParse(a, out var n) ? n : -1;

    /// <summary>Side quests heard or under way that close when the story moves from <paramref name="act"/> to the next act.</summary>
    public static List<QuestData> ClosingAfter(string act)
    {
        int a = ActNum(act);
        if (!QuestLog.Loaded) QuestLog.Load(new List<string>());
        return QuestLog.All.Values
            .Where(q => q.Kind != "main" && QuestLog.State(q.Id) is "heard" or "active")
            .Where(q => q.Acts.Select(ActNum).DefaultIfEmpty(-1).Max() == a)
            .OrderBy(q => q.Title).ToList();
    }

    /// <summary>True when the main story's current quest is the last of its act (the next one on the route is later).</summary>
    public static bool LastOfAct(string current)
    {
        if (current.Length == 0 || !QuestLog.All.TryGetValue(current, out var q) || q.Acts.Length == 0) return false;
        if (q.Kind != "main") return false;
        // the main story's quests in route order (routes mix in side quests, whose acts do not mark the story's turn)
        var route = RouteQuests?.Invoke()?.Where(id => QuestLog.All.TryGetValue(id, out var x) && x.Kind == "main" && x.Acts.Length > 0).ToArray();
        if (route == null) return false;
        int i = Array.IndexOf(route, current);
        if (i < 0 || i + 1 >= route.Length) return false;
        return ActNum(QuestLog.All[route[i + 1]].Acts[0]) > ActNum(q.Acts[0]);
    }

    /// <summary>Warn once per act per life if quests would close. Returns the warning line or "".</summary>
    public static string CheckAct(string current)
    {
        if (!LastOfAct(current)) return "";
        string act = QuestLog.All[current].Acts[0];
        if (StoryFlags.Has(WarnedPrefix + act)) return "";
        var closing = ClosingAfter(act);
        if (closing.Count == 0) return "";
        StoryFlags.Set(WarnedPrefix + act);
        var titles = closing.Select(q => q.Title).ToList();
        QuestRemix.LoadLinesOnce();   // the story thread's wording (quest_remix_lines.json lastWarning), else the plain one
        LastWarning = closing.Count == 1
            ? (QuestRemix.WarnOne.Length > 0 ? QuestRemix.WarnOne.Replace("{title}", titles[0]) : $"When this is done the story moves on, and \"{titles[0]}\" will close for this life.")
            : (QuestRemix.WarnMany.Length > 0 ? QuestRemix.WarnMany.Replace("{count}", closing.Count.ToString()).Replace("{titles}", string.Join("; ", titles))
                : $"When this is done the story moves on, and {closing.Count} unfinished quests will close for this life: {string.Join("; ", titles)}.");
        Warn?.Invoke(act, titles);
        return LastWarning;
    }

    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        QuestCampaign.QuestChanged += id => CheckAct(id);
    }

    // ---------------------------------------------------------------- reachability
    /// <summary>Things the record counts that the game can never give: people no talk names, bosses whose reward is no
    /// item, feats with nothing to earn them. Each is a hole in 100%.</summary>
    public static List<string> Validate()
    {
        var errs = new List<string>();
        Codex.Load();
        var speakers = new HashSet<string>();
        foreach (var id in Dialogue.Ids())
        {
            var d = Dialogue.Load(id, new List<string>());
            if (d == null) continue;
            foreach (var n in d.Nodes.Values) if (!string.IsNullOrEmpty(n.Who)) speakers.Add(n.Who);
        }
        foreach (var p in Codex.People)
            if (!Codex.MetOn.ContainsKey(p) && !Codex.Speakers.Where(kv => kv.Value == p).Any(kv => speakers.Contains(kv.Key))) errs.Add($"completion: person {p} never speaks in any talk, so People can never reach 100%");
        foreach (var b in BossData.LoadAll())
            foreach (var r in b.Rewards.Where(r => r.StartsWith("trophy_"))) if (!Items.Known(r)) errs.Add($"completion: boss {b.Id} rewards unknown trophy {r}");
        return errs;
    }
}
