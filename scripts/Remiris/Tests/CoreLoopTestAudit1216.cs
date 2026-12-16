using System.Linq;
using Remiris.Core;
using System.Threading.Tasks;
using Godot;
using Remiris.Field;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>Design audit 12/16, first jobs: Journal on the pause list, bars on from the Awakening, foci with their own
/// damage, the fodder bonus on powers. Tag: audit1216.</summary>
public partial class CoreLoopTest
{
    async Task Audit1216Tests()
    {
        const string T = "audit1216";
        var pm = P.PauseUi;
        Check(pm?.JournalButton != null && pm.JournalButton.Text.ToUpper().Contains("JOURNAL") && pm.PackButton != null,
            "Audit: the pause list has a Journal entry beside Pack (the quest list was on the J key only)",
            $"journal={pm?.JournalButton?.Text} pack={pm?.PackButton?.Text}", T);
        Check(Campaign.BareHud(true, false) && !Campaign.BareHud(true, true) && !Campaign.BareHud(false, false),
            "Audit: the first route hides the bars only until the Awakening (both Keeper fights show health and boss bars)",
            $"before={Campaign.BareHud(true, false)} after={Campaign.BareHud(true, true)} later routes={Campaign.BareHud(false, false)}", T);
        float sc = PolarityCaster.FocusShapeDamage("scatter", 1f), la = PolarityCaster.FocusShapeDamage("lance", 1f), lo = PolarityCaster.FocusShapeDamage("lob", 1f), mi = PolarityCaster.FocusShapeDamage("mine", 1f);
        Check(Mathf.IsEqualApprox(sc, 60f) && Mathf.IsEqualApprox(la, 45f) && Mathf.IsEqualApprox(lo, 50f) && Mathf.IsEqualApprox(mi, 80f) && Mathf.IsEqualApprox(PolarityCaster.FocusShapeDamage("lance", 0f), 22.5f),
            "Audit: a full-charge focus hits with its own number (scatter 60, lance 45, lob 50, mine 80), a tap gives half",
            $"scatter={sc} lance={la} lob={lo} mine={mi}", T);
        bool childWas = P.ChildMode;
        var foe = Remiris.AI.EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + new Vector3(0f, 0f, -30f), 0f);
        await Frames(2);
        foe.Freeze_(true);
        float onFodder = Remiris.AI.EnemyAI.FodderPowerMult(foe, P), onWall = Remiris.AI.EnemyAI.FodderPowerMult(_main, P);
        float swingLow = 32f, swingHigh = 51f, castLow = Constants.PyreImpactMin * onFodder, castHigh = Constants.PyreImpactMax * onFodder;
        Check((childWas || Mathf.IsEqualApprox(onFodder, Constants.FodderDamageMult)) && onWall == 1f && (childWas || (castLow >= swingLow - 0.5f && castHigh <= swingHigh + 0.5f)),
            "Audit: powers get the fodder bonus weapons have, so a plain Pyre cast on fodder lands in the cleaver swing's range",
            $"fodder x{onFodder:0.00} other x{onWall:0.00} cast {castLow:0.0}-{castHigh:0.0} swing {swingLow}-{swingHigh} child={childWas}", T);
        foe.QueueFree();
        await Frames(2);

        bool teen = new[] { "a1_job_brin_pay", "a1_job_pell_pay", "a1_job_rook_pay", "a1_job_tovik_pay" }.All(Campaign.HasSetPiece);
        Check(teen, "Audit: every household's teen job has the footpad fight before its pay talk (the first fight the player wins)",
            $"set pieces on all four pay talks={teen}", T);

        // ---- the Festival stair: the blade and the Pack Hunter are a fight before the bite scene
        var keep = new System.Collections.Generic.List<string>();
        foreach (var fl in new[] { "fest.escape.done" }) if (StoryFlags.Has(fl)) keep.Add(fl);
        var origin = new Vector3(4000f, 0f, 4000f);
        async Task<(string end, bool fought, int hits)> Run(string how)
        {
            StoryFlags.ClearPrefix("fest."); StoryFlags.ClearPrefix("course.fest.");
            var lv = Remiris.Levels.Blockout.Build(this, "festival", origin, null, spawnFoes: true);
            await Frames(4);
            var c = lv.Course; c.StairFightForce = true;
            foreach (var b in c.Beats) { if (b.Data.Id == "lockdown_gate") break; c.Step(c.W(b.At.X, b.At.Y, 0.1f), 0.05f, false); }
            bool foughtFirst = c.StairFighting && c.Events.Contains("course.fest.citadel_stair.fight") && !c.Events.Contains("course.fest.citadel_stair.bitten");
            var pack = c.StairPack;
            var foot = Remiris.Levels.FestivalCourse.Spots["citadel_stair"].at;
            for (int i = 0; i < 40 && c.StairFighting; i++)
            {
                if (how == "hits" && pack?.Health != null) pack.Health.Damage(1f, null);
                c.Step(c.W(foot.X, foot.Y, 0.1f), how == "time" ? 1f : 0.05f, false);
            }
            int hits = c.StairHits;
            string end = c.Events.Contains("course.fest.citadel_stair.bitten") ? c.StairFightEnd : "none";
            lv.QueueFree();
            return (end, foughtFirst, hits);
        }
        var (byHits, fought1, hits1) = await Run("hits");
        await Frames(2);
        var (byTime, fought2, hits2) = await Run("time");
        await Frames(2);
        StoryFlags.ClearPrefix("fest."); StoryFlags.ClearPrefix("course.fest.");
        foreach (var fl in keep) StoryFlags.Set(fl);
        Check(fought1 && byHits == "hits" && hits1 == Remiris.Levels.FestivalTuningLevels.StairFightHits && fought2 && byTime == "time" && hits2 == 0,
            "Audit: at the Citadel stair the child fights the Pack Hunter first; the bite and Wade come after three landed blows (or after 20 s), so Wade still makes the kill",
            $"hits run: fought={fought1} end={byHits} hits={hits1}; time run: fought={fought2} end={byTime} hits={hits2}", T);
    }
}
