using System.Collections.Generic;
using System.Linq;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    /// <summary>12/16 content gaps from the Chapter 3-5 route: labyrinth rumours set in play, the tomb's Echo step, and
    /// priest hunts walked step by step on the Open Board.</summary>
    void ChapterGapTests1216()
    {
        // every ordinary reply in the talk that tells of a labyrinth sets its known flag (a knows.* reply may set it too)
        bool AllSet(string talk, string flag, out string why)
        {
            var e = new List<string>();
            var d = Dialogue.Load(talk, e);
            why = d == null ? "no file" : e.Count > 0 ? e[0] : "";
            if (d == null || e.Count > 0) return false;
            var opts = d.Nodes.Values.SelectMany(n => n.Options).Where(o => !o.Need.Any(c => c.StartsWith("knows."))).ToList();
            why = $"{opts.Count(o => o.Set.Contains(flag))}/{opts.Count}";
            return opts.Count > 0 && opts.All(o => o.Set.Contains(flag));
        }
        var rumours = new (string talk, string flag)[] { ("a2_open_map_warden", "labyrinth.volt.known"), ("a2_rhen_test", "labyrinth.aqua.known"), ("a2_mender_sickbed", "labyrinth.thrum.known") };
        var bad = new List<string>();
        foreach (var (t, f) in rumours) if (!AllSet(t, f, out var why)) bad.Add($"{t}:{why}");
        var meet = Dialogue.Load("a2_rhen_meet", new List<string>());
        bool rhenAlt = meet != null && meet.Nodes["join"].Alts.Any(a => a.Need.Contains("labyrinth.volt.cleared"));
        string dawn = Godot.FileAccess.GetFileAsString("res://data/levels/dawnlight_blockout.json");
        bool dawnEcho = dawn.Contains("\"sets\": \"labyrinth.dawnlight.echo\"");
        Check(bad.Count == 0 && rhenAlt && dawnEcho,
            "chapters 12/16: Chapter 3-5 labyrinth rumours are heard in play (road warden: Stormheart, Rhen: the Azure tide pool, the Mender's chart: Ironroot); Rhen knows when Stormheart is walked; the tomb's Echo sets its step",
            $"bad=[{string.Join(", ", bad)}] rhenAlt={rhenAlt} dawnEcho={dawnEcho}", "chapters");

        // hunts: each priest's lines come from its encounter without the boss; the step order is "reached", not "equal"
        if (!QuestLog.Loaded || QuestLog.All.Count == 0) QuestLog.Load(new List<string>());

        // design audit 12/16 data fixes: household talks are alternatives (one plays per run, so the step can finish);
        // Saiya and Wade set their recruit flag where they join; main quests pay marks; cargo runs shelved; the family
        // origin's parents are carried off, not killed on screen (they are ransomed alive in Chapter 3)
        bool alt(string q, string first) => QuestLog.All.TryGetValue(q, out var qd) && qd.Steps[0].Done.Any(c => c.StartsWith("scene:" + first) && c.Split('|').Length >= 4);
        bool households = alt("q_main_sc_1_12", "a1_choke2_brin") && alt("q_main_sc_1_09", "a1_named_brin") && alt("q_main_sc_2_01", "a2_winter_brin");
        var savedH = StoryFlags.All.ToList();
        bool pick;
        try
        {
            StoryFlags.ClearPrefix("household."); StoryFlags.Set("household.pell");
            pick = Remiris.Systems.QuestCampaign.ForThisPlayer("a1_choke2_pell") && !Remiris.Systems.QuestCampaign.ForThisPlayer("a1_choke2_none") && !Remiris.Systems.QuestCampaign.ForThisPlayer("a1_choke2_brin");
            StoryFlags.ClearPrefix("household."); StoryFlags.Set("household.none");
            pick &= Remiris.Systems.QuestCampaign.ForThisPlayer("a1_choke2_none") && !Remiris.Systems.QuestCampaign.ForThisPlayer("a1_choke2_pell") && Remiris.Systems.QuestCampaign.ForThisPlayer("ic_r6_none");
        }
        finally { StoryFlags.Load(savedH); }
        bool Sets(string talk, string flag) => Dialogue.Load(talk, new List<string>()) is { } d && d.Nodes.Values.SelectMany(n => n.Options).Any(o => o.Set.Contains(flag));
        bool recruits = Sets("fh_saiya_join", "companion.saiya.recruited") && Sets("a4_wade_door", "companion.wade.recruited");
        string rewards = Godot.FileAccess.GetFileAsString("res://data/economy/quest_rewards.json");
        bool marks = rewards.Contains("\"main\": \"M\"");
        string cs = Godot.FileAccess.GetFileAsString("res://data/cutscenes/cs_p_first_family.json");
        var death = Dialogue.Load("pro_first_death_family", new List<string>());
        bool carried = !cs.Contains("\"dark\"") && cs.Contains("reaching for them") && death != null && !death.Nodes.Values.Any(n => n.Line.Contains("cold, and going dark"));
        Check(households && pick && recruits && marks && !Remiris.Systems.Wealth.CargoTrade && carried,
            "chapters 12/16 audit: household talks are alternatives (the shelter elder's are for no household), Saiya and Wade are recruited where they join, main quests pay marks, cargo runs are shelved, the family's parents are carried off",
            $"households={households} pick={pick} recruits={recruits} marks={marks} cargo={Remiris.Systems.Wealth.CargoTrade} carried={carried}", "chapters");
        var priests = new[] { "kessel", "varn", "ondrak", "saur", "ruhl" };
        var lines = priests.ToDictionary(p => p, Campaign.HuntLines);
        bool linesOk = lines.Values.All(w => w.Count > 0 && w.All(f => f.Count > 0 && f.All(x => !x.Boss) && f.Sum(x => x.Count) <= Remiris.Shared.Constants.HuntLinesCap));
        bool stepsOk = priests.All(p => QuestLog.All.TryGetValue(Campaign.HuntQuest(p), out var q)
            && new[] { "seed", "trail", "first_face", "stand" }.All(id => q.Steps.Any(s => s.Id == id && s.Goal.Length > 0)));
        string key = Campaign.HuntStepKey("ondrak"), was = WorldState.Get(key);
        bool reach;
        try
        {
            WorldState.Set(key, "first_face");
            reach = Campaign.HuntReached("ondrak", "seed") && Campaign.HuntReached("ondrak", "trail") && Campaign.HuntReached("ondrak", "first_face") && !Campaign.HuntReached("ondrak", "stand");
        }
        finally { WorldState.Set(key, was); }
        Check(linesOk && stepsOk && reach,
            "chapters 12/16: a priest hunt on the Open Board walks its own steps (seed, a trail marker, the priest's lines, the stand) so the journal follows it and nothing is set by force",
            $"lines={string.Join(",", lines.Select(kv => kv.Key + ":" + kv.Value.Count))} steps={stepsOk} reach={reach} key={key}", "chapters");
    }
}
