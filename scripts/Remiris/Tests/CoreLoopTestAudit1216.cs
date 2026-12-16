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

        // ---- the Festival stair (Oriid 12/16): the child fights the Pack Hunter and can win (Wade, more of the night) or
        // lose (stone, the night, the morning in the Citadel)
        var keep = new System.Collections.Generic.List<string>();
        foreach (var fl in new[] { "fest.escape.done" }) if (StoryFlags.Has(fl)) keep.Add(fl);
        var origin = new Vector3(4000f, 0f, 4000f);
        async Task<(string end, bool fought, int hits, bool won, bool lost)> Run(string how)
        {
            StoryFlags.ClearPrefix("fest."); StoryFlags.ClearPrefix("course.fest.");
            var lv = Remiris.Levels.Blockout.Build(this, "festival", origin, null, spawnFoes: true);
            await Frames(4);
            var c = lv.Course; c.StairFightForce = true;
            foreach (var b in c.Beats) { if (b.Data.Id == "lockdown_gate") break; c.Step(c.W(b.At.X, b.At.Y, 0.1f), 0.05f, false); }
            bool foughtFirst = c.StairFighting && c.Events.Contains("course.fest.citadel_stair.fight") && !c.Events.Contains("course.fest.citadel_stair.bitten");
            var pack = c.StairPack;
            var foot = Remiris.Levels.FestivalCourse.Spots["citadel_stair"].at;
            for (int i = 0; i < 60 && c.StairFighting; i++)
            {
                if (how == "won" && pack?.Health != null && !pack.Health.IsDead) pack.Health.Damage(pack.Health.MaxHealth * 0.3f, null);
                c.Step(c.W(foot.X, foot.Y, 0.1f), how == "time" ? 5f : 0.05f, false);
            }
            int hits = c.StairHits;
            string end = c.Events.Contains("course.fest.citadel_stair.bitten") ? c.StairFightEnd : "none";
            bool won = StoryFlags.Has(Remiris.Levels.FestivalCourse.StairWonFlag), lost = StoryFlags.Has(Remiris.Levels.FestivalCourse.StairLostFlag);
            lv.QueueFree();
            return (end, foughtFirst, hits, won, lost);
        }
        var errs = new System.Collections.Generic.List<string>();
        var stair = Dialogue.Load("pro_stair", errs);
        System.Collections.Generic.List<string> Walk()
        {   // the lines a talk plays from where it opens now (first option each time)
            var lines = new System.Collections.Generic.List<string>();
            var seen = new System.Collections.Generic.HashSet<string>();
            for (string id = stair.StartNow; id.Length > 0 && seen.Add(id) && stair.Nodes.TryGetValue(id, out var n);)
            { lines.Add(n.Who + ": " + n.Line); id = n.Next.Length > 0 ? n.Next : n.Options.FirstOrDefault()?.Goto ?? ""; }
            return lines;
        }
        var (endW, foughtW, hitsW, wonW, lostW) = await Run("won");
        var winLines = Walk();
        await Frames(2);
        var (endL, foughtL, hitsL, wonL, lostL) = await Run("time");
        var loseLines = Walk();
        await Frames(2);
        StoryFlags.ClearPrefix("fest."); StoryFlags.ClearPrefix("course.fest.");
        var oldLines = Walk();
        foreach (var fl in keep) StoryFlags.Set(fl);
        bool winHasWade = winLines.Any(l => l.Contains("gauntlet")) && winLines.Any(l => l.Contains("walking")) && winLines[0].Contains("doesn't get up");
        bool loseNoWade = !loseLines.Any(l => l.Contains("gauntlet") || l.Contains("Wade")) && loseLines.Any(l => l.StartsWith("Katrina") && l.Contains("sorry")) && loseLines.Any(l => l.Contains("stone room")) && loseLines.Last().Contains("morning after");
        Check(errs.Count == 0 && foughtW && endW == "won" && wonW && !lostW && hitsW >= 1 && winHasWade,
            "Stair fight (Oriid 12/16): the child can beat the Pack Hunter; the win shows more of the night and then Wade's moment",
            $"end={endW} fought={foughtW} hits={hitsW} flags won={wonW} lost={lostW} errs={string.Join(";", errs)} opens='{(winLines.Count > 0 ? winLines[0][..System.Math.Min(60, winLines[0].Length)] : "")}'", T);
        Check(foughtL && endL == "time" && lostL && !wonL && loseNoWade && oldLines.Count > 0 && oldLines[0].Contains("gauntlet"),
            "Stair fight (Oriid 12/16): losing is not death: the bite, stone, the night without you, then the Citadel at morning with Katrina (no Wade); the old scene stays for a skipped fight",
            $"end={endL} fought={foughtL} lost={lostL} won={wonL} loseNoWade={loseNoWade} lines={loseLines.Count} oldStart='{(oldLines.Count > 0 ? oldLines[0][..System.Math.Min(50, oldLines[0].Length)] : "")}'", T);
    }
}
