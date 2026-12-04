using System;
using System.Collections.Generic;
using System.Linq;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>v9 quests (OPTION, quest structure thread 12/04): the one quest the HUD line and the held-button pin follow
/// (HUD doc: one tracked quest, no floating markers). The player picks it in the journal (T cycles); with no pick, or
/// once the pick ends, it is the main story's current quest. Saved as ws.quest.track.</summary>
public static class QuestTracker
{
    public const string Key = "quest.track";
    public static event Action<string> Changed;

    static readonly string[] KindOrder = { "main", "companion", "priest_hunt", "labyrinth", "faction", "district", "street_event", "skill", "work_order" };

    /// <summary>Quests the player can track: active ones, the main story's current quest first, then by kind and act.</summary>
    public static List<string> Trackable()
    {
        var list = new List<string>();
        if (QuestCampaign.Current.Length > 0) list.Add(QuestCampaign.Current);
        list.AddRange(QuestLog.All.Values
            .Where(q => QuestLog.State(q.Id) == "active" && !list.Contains(q.Id) && !(q.Kind == "main" && QuestCampaign.Enabled))
            .OrderBy(q => Array.IndexOf(KindOrder, q.Kind)).ThenBy(q => Array.IndexOf(QuestData.ActNames, q.Acts.FirstOrDefault() ?? "")).ThenBy(q => q.Id)
            .Select(q => q.Id));
        return list;
    }

    /// <summary>The tracked quest now: the pick while it is still active, else the main story's current quest.</summary>
    public static string Tracked
    {
        get
        {
            string pick = WorldState.Get(Key);
            if (pick.Length > 0 && QuestLog.State(pick) == "active") return pick;
            return QuestCampaign.Current;
        }
    }

    public static bool Track(string id)
    {
        if (id.Length > 0 && QuestLog.State(id) != "active" && id != QuestCampaign.Current) return false;
        WorldState.Set(Key, id);
        Changed?.Invoke(Tracked);
        return true;
    }

    /// <summary>Journal T: move the pick to the next trackable quest, wrapping round.</summary>
    public static string Cycle()
    {
        var all = Trackable();
        if (all.Count == 0) return "";
        int i = all.IndexOf(Tracked);
        Track(all[(i + 1) % all.Count]);
        return Tracked;
    }

    /// <summary>The HUD objective line for the tracked quest: the player's own journal goal, then the step goal.</summary>
    public static string Objective(string fallbackQuest = "")
    {
        string q = Tracked.Length > 0 ? Tracked : fallbackQuest;
        if (q.Length == 0) return "";
        string goal = QuestText.For(q) != null ? QuestText.Goal(q) : QuestLog.Current(q)?.Goal ?? QuestText.Goal(q);
        return goal;
    }

    /// <summary>Where the held-button pin points: the tracked quest's place, or "" (no pin).
    /// 12/04 audit: the current step leads. Its own "where", else the place an at: step waits on, else the quest's where.
    /// Before this, a step that sends you to a place pinned only the quest's region (or nothing, for quests with no where).</summary>
    public static string Pin()
    {
        if (!QuestLog.All.TryGetValue(Tracked, out var q)) return "";
        var s = QuestLog.Current(Tracked);
        if (s != null)
        {
            if (s.Where.Length > 0) return s.Where;
            foreach (var c in s.Done)
                foreach (var side in c.Split('|'))
                {
                    string t = side.Trim();
                    if (t.StartsWith("at:") && WorldMap.Resolve(t[3..]) != null) return t[3..];
                }
        }
        return q.Where;
    }

    /// <summary>The encounter the tracked quest's current step waits on, or "" (the stage code opens it on arrival).</summary>
    public static string NextFight()
    {
        var s = QuestLog.Current(Tracked);
        if (s == null) return "";
        foreach (var c in s.Done)
            foreach (var side in c.Split('|'))
            {
                string t = side.Trim();
                if (t.StartsWith("fight:") && !Encounters.Over(t[6..])) return t[6..];
            }
        return "";
    }

    public static List<string> Validate()
    {
        var errs = new List<string>();
        var snap = Remiris.Core.StoryFlags.All.ToList();
        try
        {
            if (!QuestLog.Loaded) QuestLog.Load(new List<string>());
            var q = QuestLog.All.Values.FirstOrDefault(x => x.Kind != "main");
            if (q == null) return errs;
            WorldState.Set(QuestLog.Key(q.Id), "active");
            if (!Track(q.Id) || Tracked != q.Id) errs.Add("quest tracker: an active quest could not be tracked");
            WorldState.Set(QuestLog.Key(q.Id), "done");
            if (Tracked == q.Id) errs.Add("quest tracker: a finished quest stayed tracked");
            if (Track("q_not_a_quest")) errs.Add("quest tracker: tracked a quest that is not active");
        }
        finally { Remiris.Core.StoryFlags.Load(snap); }
        return errs;
    }
}
