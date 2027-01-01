using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>Continuity pass (12/03): every one of the nine endings can be reached through the game's own commit code, names
/// its cycle ending, and the files its Epilogue needs have their file-level needs met. Tag: endings9.</summary>
public partial class CoreLoopTest
{
    async Task Endings9Tests()
    {
        var keep = StoryFlags.All.ToList();
        var fgWas = Remiris.Systems.Virtues.GrammarPct;
        Remiris.Systems.Virtues.GrammarPct = () => 70;   // design audit 12/16: the seal endings answer by the one ending rule (Field Grammar 60)
        var errs = new List<string>();
        if (!EndingPlaces.Loaded) EndingPlaces.Load(errs);
        var bad = new List<string>();
        var got = new Dictionary<string, string>();

        string Run(string want, System.Action setup, System.Func<string> commit, params string[] mustPlay)
        {
            StoryFlags.Clear(); EndingPlaces.Reset();
            setup();
            string cycle = commit() ?? "";
            got[want] = cycle;
            if (cycle != want) bad.Add($"{want}: committed as '{cycle}' (ws.ending={WorldState.Get("ending")})");
            if (cycle != "the_unmaking" && !StoryFlags.Has("ending.chosen")) bad.Add($"{want}: ending.chosen unset");
            var seq = EndingRun.Sequence(cycle);
            if (seq.Count == 0) bad.Add($"{want}: no files");
            foreach (var id in seq)
            {
                if (id.StartsWith("cs_")) { if (!FileAccess.FileExists($"res://data/cutscenes/{id}.json")) bad.Add($"{want}: cutscene {id} missing"); continue; }
                var e = new List<string>();
                if (Dialogue.Load(id, e) == null || e.Count > 0) bad.Add($"{want}: talk {id} missing or fails its check");
            }
            foreach (var id in mustPlay)
                if (!seq.Contains(id) && !id.StartsWith("ec_unmaking")) bad.Add($"{want}: {id} not in its sequence");
                else if (!Dialogue.Playable(id)) bad.Add($"{want}: {id} would be skipped (need unmet)");
            return cycle;
        }
        void Best() { StoryFlags.Set("ending.best_ready"); }
        void Evil() { StoryFlags.Set("heart.evil_run"); }
        void PriestsDown() { foreach (var p in StoryDraft.Priests.Where(p => p.Id != "cassius")) StoryFlags.Set(Campaign.FlagPriestDead + p.Id); }
        string Act(string place, string group = "", string vessel = "player") => EndingPlaces.Act(place, group, vessel) == null ? null : EndingRun.Commit();

        Run("ascension", Best, () => Act("stair_of_seven"), "a5_stair_climb", "ep_stair_descent", "ep_afterlight_unlit", "ep_evening");
        Run("saiyas_ascension", () => { Best(); StoryFlags.Set("companion.saiya.oath"); StoryFlags.Set("saiya.mastered"); }, EndingRun.SaiyaClimbs, "a5_stair_saiya", "ep_saiya_visit");
        bool saiyaHidden = got["saiyas_ascension"] == "saiyas_ascension" && !Dialogue.Session.Met("!ending.ascender=saiya");
        Run("the_watch", PriestsDown, () => Act("seal_stone"), "a5_vessel_player", "ep_vessel_player", "ep_vessel_dusk_player");
        Run("the_parting", () => { PriestsDown(); StoryFlags.Set("companion.kaelin.oath"); }, () => Act("seal_stone", "", "kaelin"), "a5_vessel_kaelin", "ep_vessel_kaelin", "ep_vessel_dusk_companion");
        Run("redemption", Evil, () => Act("black_seam"), "a5_black_seam", "ep_afterlight_late", "ec_crown_redemption");
        Run("iron_seal", Evil, () => Act("iron_ring", "companions"), "a5_iron_ring", "ep_afterlight_cold", "ep_evening_iron");
        Run("damnation", Evil, () => Act("tether_line"), "a5_tether_line");
        Run("the_unmaking", () => { WorldState.Set("district.ring.state", "lost"); WorldState.Set("district.spine.state", "lost"); },
            () => { var c = EndingRun.UnmakingCause(); EndingRun.Unmaking(c); return EndingRun.Cycle; }, "a5_unmaking");
        // the next life's wake names the cause
        var carry = Rebirth.Gather("");
        StoryFlags.Clear();
        Rebirth.WakeFlags(carry);
        bool why = carry.LastEnding == "the_unmaking" && carry.UnmakingCause == "city" && Dialogue.Playable("ec_unmaking_why_city") && !Dialogue.Playable("ec_unmaking_why_window");
        Run("the_final_king", () => { Best(); foreach (var s in new[] { "ascension", "saiyas_ascension", "the_watch", "the_parting", "redemption", "iron_seal", "damnation" }) StoryFlags.Set("ngplus.seen." + s); },
            () => Act("stair_of_seven"), "a5_final_king", "ep_final_king");
        bool fk = WorldState.Get("ending") == "final_king" && !EndingRun.Rebirths("the_final_king") && !EndingRun.Credits("the_unmaking")
            && Dialogue.Playable("mb_last_image_ended") && !Dialogue.Playable("mb_last_image_sealed") && Dialogue.Load("after_echo", new()).StartNow == "quiet";   // 01/01: the moon broke, yet two moons rose over the last picture, and the echo still offered a way back

        StoryFlags.Load(keep); EndingPlaces.Reset();
        await Frames(1);
        Remiris.Systems.Virtues.GrammarPct = fgWas;
        Check(bad.Count == 0 && saiyaHidden && why && fk && errs.Count == 0,
            "endings9: all nine endings commit through the game's own code, name their cycle ending, and every file their Epilogue plays exists and has its need met (the Unmaking's cause reaches the next wake)",
            $"bad={bad.Count} {string.Join(" | ", bad.Take(8))} saiyaHidden={saiyaHidden} why={why} ({carry.LastEnding}/{carry.UnmakingCause}) fk={fk} got={string.Join(",", got.Select(kv => kv.Key + "=" + kv.Value))} errs={string.Join(";", errs)}", "endings9");
    }
}
