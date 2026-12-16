using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>[DRAFT - Claude, story thread 12/04] The ending slides (data/endings/epilogue_slides.json, es_*.json): every
/// slide loads clean, each ending shows the first slide of each group whose need holds, and the slides follow the
/// companions' fates, the Wardens' record and the city's ruler. Tag: slides.</summary>
public partial class CoreLoopTest
{
    async Task SlidesTests()
    {
        var fgWas = Remiris.Systems.Virtues.GrammarPct;
        Remiris.Systems.Virtues.GrammarPct = () => 70;   // design audit 12/16: the seal endings answer by the one ending rule (Field Grammar 60)
        var keep = StoryFlags.All.ToList();
        var errs = new List<string>();
        if (!EndingPlaces.Loaded) EndingPlaces.Load(errs);
        var bad = new List<string>();
        int files = 0;
        foreach (var id in Dialogue.Ids().Where(i => i.StartsWith("es_")))
        {
            files++;
            var e = new List<string>();
            if (Dialogue.Load(id, e) == null || e.Count > 0) bad.Add($"{id}: {string.Join(";", e)}");
        }
        void Recruit() { foreach (var c in new[] { "saiya", "rhen", "kaelin", "lirael" }) StoryFlags.Set($"companion.{c}.recruited"); }
        void PriestsDown() { foreach (var p in StoryDraft.Priests.Where(p => p.Id != "cassius")) StoryFlags.Set(Campaign.FlagPriestDead + p.Id); }
        string Act(string place, string group = "", string vessel = "player") => EndingPlaces.Act(place, group, vessel) == null ? null : EndingRun.Commit();
        var shown = new Dictionary<string, List<string>>();
        void Run(string name, System.Action setup, System.Func<string> commit, string[] want, string[] not = null)
        {
            StoryFlags.Clear(); EndingPlaces.Reset();
            Recruit(); setup();
            string cycle = commit() ?? "";
            var seq = EndingRun.Sequence(cycle);
            var slides = seq.Where(s => s.StartsWith("es_")).ToList();
            shown[name] = slides;
            foreach (var w in want) if (!slides.Contains(w)) bad.Add($"{name}: {w} missing");
            foreach (var w in not ?? System.Array.Empty<string>()) if (slides.Contains(w)) bad.Add($"{name}: {w} shown");
            int last = seq.FindLastIndex(s => s.StartsWith("ep_") || s.StartsWith("cs_"));
            if (slides.Count > 0 && seq.IndexOf(slides[0]) < last) bad.Add($"{name}: slides play before the Epilogue ends");
        }
        Run("ascension", () =>
        {
            StoryFlags.Set("ending.best_ready"); StoryFlags.Set("romance.saiya"); StoryFlags.Set("companion.rhen.dead");
            StoryFlags.Set("pq.kaelin.faced"); StoryFlags.Set("companion.lirael.left"); WorldState.Set("wade_branch", "good");
            StoryFlags.Set("pq.wade.stair"); StoryFlags.Set("warden.ysgar.worthy"); StoryFlags.Set("works.given"); StoryFlags.Set("works.patron"); StoryFlags.Set("warden.ysgar.met"); WorldState.Set("leader", "council");
        }, () => Act("stair_of_seven"),
            new[] { "es_open_ascension", "es_city_council", "es_works_patron", "es_rabbit_answer", "es_cult_stone", "es_wardens_cloth_light", "es_comp_saiya_love", "es_comp_rhen_dead",
                    "es_comp_kaelin_pq_faced", "es_comp_lirael_left", "es_wade_stair", "es_player_ascension", "es_turn_ascension" },
            new[] { "es_comp_saiya_plain", "es_wade_home", "es_city_lit" });
        Run("saiya", () => { StoryFlags.Set("ending.best_ready"); StoryFlags.Set("companion.saiya.oath"); StoryFlags.Set("saiya.mastered"); }, EndingRun.SaiyaClimbs,
            new[] { "es_open_saiyas_ascension", "es_comp_saiya_ascender", "es_comp_rhen_plain", "es_player_saiya", "es_turn_saiyas_ascension" });
        Run("parting", () => { PriestsDown(); StoryFlags.Set("companion.kaelin.oath"); StoryFlags.Set("pq.rhen.pole"); StoryFlags.Set("works.given"); StoryFlags.Set("works.mending.3"); }, () => Act("seal_stone", "", "kaelin"),
            new[] { "es_open_the_parting", "es_comp_kaelin_vessel", "es_comp_rhen_pq_pole", "es_works_mending", "es_cult_hoods", "es_player_parting" });
        Run("iron", () => { StoryFlags.Set("heart.evil_run"); WorldState.Set("wade_branch", "good"); StoryFlags.Set("romance.lirael"); StoryFlags.Set("works.given"); }, () => Act("iron_ring", "companions"),
            new[] { "es_open_iron_seal", "es_city_iron", "es_works_given_iron", "es_rabbit_iron", "es_cult_iron", "es_comp_saiya_iron_token", "es_comp_lirael_iron_token", "es_wade_iron_token", "es_player_iron", "es_turn_iron_seal" },
            new[] { "es_comp_lirael_love_iron" });
        Run("damnation", () => StoryFlags.Set("heart.evil_run"), () => Act("tether_line"), new[] { "es_open_damnation", "es_turn_damnation" }, new[] { "es_city_lit", "es_comp_saiya_plain" });
        int damn = shown["damnation"].Count;

        StoryFlags.Load(keep); EndingPlaces.Reset();
        await Frames(1);
        Remiris.Systems.Virtues.GrammarPct = fgWas;
        Check(bad.Count == 0 && files >= 100 && damn == 2 && errs.Count == 0,
            "slides: every ending slide loads clean, and each ending shows the first slide per group whose need holds (companion fates, the Wardens' record, the ruler), after its Epilogue",
            $"files={files} bad={bad.Count} {string.Join(" | ", bad.Take(8))} damn={damn} asc={string.Join(",", shown.GetValueOrDefault("ascension") ?? new())} errs={string.Join(";", errs)}", "slides");
    }
}
