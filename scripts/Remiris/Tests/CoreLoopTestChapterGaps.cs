using System.Collections.Generic;
using System.Linq;
using Remiris.AI;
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

        // 12/16 audit job 17: villains on screen. A Cassius scene in each of Chapters 1-4, after a quest on that chapter's
        // route; Ysgar duels at the Second Cascade (Chapter 2), Korrund in Who You House (Chapter 3), both to the death (Oriid 12/16)
        var vb = new List<string>();
        var routeOf = new Dictionary<string, string>();
        foreach (var r in new[] { "act1", "act2", "act3" })
            foreach (var q in QuestData.LoadRoute(r, new List<string>(), null)?.Quests ?? System.Array.Empty<string>()) routeOf.TryAdd(q, r);
        string[] want = { "act1", "act1", "act2", "act3" };
        for (int k = 0; k < Campaign.VillainBeats.Length; k++)
        {
            var (after, talk) = Campaign.VillainBeats[k];
            var e = new List<string>();
            var d = Dialogue.Load(talk, e);
            if (d == null || e.Count > 0) vb.Add($"{talk}: {(d == null ? "no file" : e[0])}");
            else if (!d.Nodes.Values.Any(n => n.Who == Campaign.CassiusName)) vb.Add($"{talk}: Cassius never speaks");
            if (routeOf.GetValueOrDefault(after) != want[k]) vb.Add($"{after}: on {routeOf.GetValueOrDefault(after) ?? "no route"}, wanted {want[k]}");
        }
        var cascade = Encounters.Get(Campaign.CascadeCaptainFight);
        var house = Encounters.Get("enc_2_11");
        bool duels = cascade != null && cascade.CaptainWarden == "ysgar" && cascade.CaptainRole == "duel" && CaptainDuel.IsLast(cascade.Id, "ysgar")
                     && house != null && house.CaptainWarden == "korrund" && house.CaptainRole == "duel" && CaptainDuel.IsLast(house.Id, "korrund")
                     && Remiris.Characters.HumanRig.CastLook(Campaign.CassiusName) != null;
        Check(vb.Count == 0 && duels,
            "chapters 12/16 Villains on screen: a Cassius scene in Chapters 1-4 and a captain duel in Chapters 2 and 3 (design audit job 17)",
            $"beats={(vb.Count == 0 ? "ok" : string.Join("; ", vb))} duels={duels}", "chapters");

        // 12/16 PENDING_FIXES: the Kept Word's steps close on scenes at talk spots; the cards achievement reads a kept
        // activity; Rhen's route door is Aqua (he joins after Stormheart)
        var kw = new List<string>();
        if (!QuestLog.Loaded) QuestLog.Load(new List<string>());
        var rfq = QuestLog.All.GetValueOrDefault("q_region_rf");
        var spots = Remiris.Systems.TalkSpots.Entries();
        foreach (var st in rfq?.Steps ?? new List<QuestData.Step>())
        {
            var scenes = st.Done.SelectMany(c => c.Split('|')).Where(c => c.StartsWith("scene:")).Select(c => c[6..]).ToList();
            if (scenes.Count == 0) { kw.Add(st.Id + ": no scene"); continue; }
            foreach (var t in scenes.Where(t => t.StartsWith("rf_kw_")))
            {
                var e = new List<string>();
                if (Dialogue.Load(t, e) == null || e.Count > 0) kw.Add($"{t}: {(e.Count > 0 ? e[0] : "no file")}");
                if (!spots.Any(x => x.Talk == t && x.Quest == "q_region_rf" && x.Step == st.Id)) kw.Add($"{t}: no spot at step {st.Id}");
            }
        }
        string ach = Godot.FileAccess.GetFileAsString("res://data/platform/achievements.json");
        bool cards = ach.Contains("\"achievement.rooftop_par\"") && !ach.Contains("achievement.tavern_win");
        StoryFlags.Set("labyrinth.aqua.known"); StoryFlags.Set("companion.rhen.recruited");
        bool rhenAqua = Dialogue.Playable("as_door_rhen") && Campaign.LabStory["aqua"].In.Contains("as_door_rhen") && Campaign.LabStory["volt"].In.Contains("a2_volt_rhen_door");
        StoryFlags.Clear("labyrinth.aqua.known"); StoryFlags.Clear("companion.rhen.recruited");
        bool rhenOff = !Dialogue.Playable("a2_volt_rhen_door");
        Check(rfq != null && kw.Count == 0 && cards && rhenAqua && rhenOff,
            "chapters 12/16 The Kept Word's eight open steps close on drafted scenes at talk spots; the cards achievement reads a rooftop run under par; Rhen's route door is the Azure Shallows",
            $"rf={(rfq == null ? "missing" : kw.Count == 0 ? "ok" : string.Join("; ", kw))} cards={cards} rhenAqua={rhenAqua} rhenVoltOff={rhenOff}", "chapters");

        // Oriid 12/16 (Flame card, option A): Test and oath end Chapter 2, plates from Chapter 3. A jump into Chapter 3 or
        // later starts sworn and plated; a save that already took the oath keeps its own choice; later talks no longer
        // promise a Test to come
        var keepF = StoryFlags.All.ToList();
        StoryFlags.Clear();
        Campaign.CatchUpFlame("1.3");
        bool earlyNone = !StoryFlags.Has("veiled_flame.sworn");
        Campaign.CatchUpFlame("2.1");
        bool jumpSworn = StoryFlags.Has("veiled_flame.sworn") && StoryFlags.Has("flame.armor.worn") && Remiris.Characters.HumanRig.PlayerSuit() != null;
        StoryFlags.Clear(); StoryFlags.Set("scene.vf_oath");
        Campaign.CatchUpFlame("4");
        bool walkedKept = !StoryFlags.Has("veiled_flame.sworn");
        // old saves (before 12/16): one inside Chapter 4's quests that never reached the Test starts sworn; one inside the
        // Flame quests plays them, then goes back to the Vow (told apart by Chapter 4's opening quest being done)
        StoryFlags.Clear();
        Campaign.CatchUpFlame("quest:q_hunt_mender");
        bool oldBoardSworn = StoryFlags.Has("veiled_flame.sworn");
        StoryFlags.Clear();
        Campaign.CatchUpFlame("quest:q_main_sc_1_12");
        bool ch2Unsworn = !StoryFlags.Has("veiled_flame.sworn");
        if (!QuestLog.Loaded) QuestLog.Load(new List<string>());
        string s301 = QuestLog.State("q_main_sc_3_01");
        bool newSave = !Campaign.OldFlameSave("q_main_ch4_flame_test") || s301 == "done";
        int forcedAt = QuestLog.Forced.Count;
        QuestLog.ForceDone("q_main_sc_3_01");
        if (QuestLog.Forced.Count > forcedAt) QuestLog.Forced.RemoveRange(forcedAt, QuestLog.Forced.Count - forcedAt);
        bool oldSave = Campaign.OldFlameSave("q_main_ch4_flame_test") && !Campaign.OldFlameSave("q_main_sc_1_12");
        StoryFlags.Load(keepF);
        var oathQ = QuestLog.All.GetValueOrDefault("q_main_ch4_oath");
        string spine = Godot.FileAccess.GetFileAsString("res://data/dialogue/ch3_after_spine.json"), cellar = Godot.FileAccess.GetFileAsString("res://data/dialogue/fl_flame_surrendered.json");
        string cascadeTalk = Godot.FileAccess.GetFileAsString("res://data/dialogue/ch2_after_cascade.json");
        bool flameLines = !spine.Contains("There is a Test for candidates") && !cellar.Contains("bell plaza") && cascadeTalk.Contains("There is a Test for candidates");
        bool title = StoryChapters.Title("2") == "Sworn";
        Check(earlyNone && jumpSworn && walkedKept && oathQ != null && oathQ.Acts.SequenceEqual(new[] { "1" }) && flameLines && oldBoardSworn && ch2Unsworn && newSave && oldSave && title,
            "chapters 12/16 The Flame's Test and oath end Chapter 2 ('Sworn') and the plates are worn from Chapter 3 (Oriid's card): a jump past Chapter 2 starts sworn, a save's own oath choice stands, an old save past the Test's old place starts sworn and one inside the Flame quests goes back to the Vow after the oath, later talks no longer promise the Test",
            $"early={earlyNone} jump={jumpSworn} walked={walkedKept} acts={(oathQ == null ? "none" : string.Join(",", oathQ.Acts))} lines={flameLines} oldBoard={oldBoardSworn} ch2={ch2Unsworn} newSave={newSave} oldSave={oldSave} title={title}", "chapters");
    }
}
