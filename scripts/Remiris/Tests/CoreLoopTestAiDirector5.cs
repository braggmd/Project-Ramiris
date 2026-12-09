using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.Tests;

/// <summary>v9 AI director round 5 (12/04): the road's pace and trouble left behind seeded as bounties. Tag: aidir.</summary>
public partial class CoreLoopTest
{
    async Task AiDirectorRoadTests()
    {
        var saved = StoryFlags.All.ToList();
        var region0 = PacingDirector.Road.RegionHere; var stage0 = RoadEvents.Stage; var act0 = QuestLog.Act;
        PacingDirector.Road.Install(); RoadEvents.Load(); Bounties.Load();
        PacingDirector.Road.Reset(); RoadEvents.Reset();
        var made = new List<EnemyAI>();
        try
        {
            QuestLog.Act = "2";
            // ---- the road's pace: quiet in a fight and a breather, open when calm, quiet a while after each event
            PacingDirector.Fight.Force(PacingDirector.Fight.Phase.Build, 30f); bool fight = RoadEvents.Hold() && PacingDirector.Road.LastHoldWhy == "fight on";
            PacingDirector.Fight.Force(PacingDirector.Fight.Phase.Relax, 30f); bool breather = RoadEvents.Hold();
            PacingDirector.Fight.Force(PacingDirector.Fight.Phase.Calm, 30f); bool open = !RoadEvents.Hold(); string openWhy = Remiris.AI.PacingDirector.Road.LastHoldWhy;
            var calm = RoadEvents.All.Values.First(e => !e.Fight);
            RoadEvents.Start(calm.Id, this, Vector3.Zero, null, 2, 1);
            RoadEvents.Finish("helped");
            bool quiet = RoadEvents.Hold() && PacingDirector.Road.LastHoldWhy.StartsWith("quiet");
            bool noRoll = !RoadEvents.Roll(new System.Random(1));

            // ---- a fight on the road walked past: its foes become trouble in that region (the Verge's own bounty first)
            PacingDirector.Road.Reset();
            RoadEvents.Stage = (root, enc, at, p) => null;
            var fe = RoadEvents.All.Values.First(e => e.Fight && e.Regions.Length > 0
                && e.Waves.SelectMany(w => w).Any(f => f.Count.Length >= 2 && f.Count[1] > 0 && PacingDirector.Road.TemplateFor(e.Regions[0], f.Kind, true) != null));
            PacingDirector.Road.RegionHere = () => fe.Regions[0];
            RoadEvents.Start(fe.Id, this, Vector3.Zero, null, 2, 1);
            RoadEvents.Finish("lapsed");
            var tr = PacingDirector.Road.TroubleNow;
            bool roadTrouble = tr.Count == 1 && tr[0].region == fe.Regions[0] && tr[0].road && Bounties.Templates.ContainsKey(tr[0].template);

            // ---- foes that fought the player and got away are noted; one killed is not
            PacingDirector.Road.Reset();
            PacingDirector.Road.RegionHere = () => "endless_reach";
            var at = P.GlobalPosition + new Vector3(0f, 0f, -6f);
            EnemyAI Foe(string def, string kind, float x)
            {
                var e = EnemyAI.Spawn(_main, def, at + new Vector3(x, 0f, 0f), 0f);
                e.SetMeta("kind", kind); e.Target = P; e.Freeze_(true); made.Add(e); return e;
            }
            var runner = Foe("thrall_pack", "thrall_pack", -2f);
            var slain = Foe("thrall_hulk_claw", "thrall_hulk_claw", 2f);
            await Frames(2);
            var both = new List<EnemyAI> { runner, slain };
            PacingDirector.Road.Frame(both);
            slain.Health.Damage(1e6f, P);
            await Frames(2);
            runner.QueueFree();
            await Frames(2);
            PacingDirector.Road.Frame(both.Where(IsInstanceValid).ToList());
            tr = PacingDirector.Road.TroubleNow;
            bool escaped = PacingDirector.Road.Escapes == 1 && tr.Count == 1 && tr[0].template == "pack_hunters" && tr[0].region == "endless_reach" && !tr[0].road;
            // a hulk with a claw that gets away seeds its own hand's bounty (the hand bounties open in Act 3)
            QuestLog.Act = "3";
            int escapes = PacingDirector.Road.Escapes;
            bool hand = PacingDirector.Road.TemplateFor("verdant_veil", "thrall_hulk_claw", false)?.Id == "hulk_claw"
                        && PacingDirector.Road.TemplateFor("verdant_veil", "thrall_hulk_shield", false)?.Id == "hulk_shield";

            // ---- dawn: at most MaxSeeds (pressure 1: two), newest first; the rest waits; the board takes them
            PacingDirector.Road.Reset();
            PacingDirector.Road.Note("endless_reach", "thrall_pack", "a");
            PacingDirector.Road.Note("verdant_veil", "thrall_hulk_claw", "b");
            PacingDirector.Road.Note("verdant_veil", "binder", "c");
            var seeds = PacingDirector.Road.Seeds(1).ToList();
            bool paced = seeds.Count == Mathf.Clamp(Mathf.RoundToInt(PacingDirector.Road.MaxSeedsBase * PacingDirector.Fight.Pressure), 1, 3)
                         && seeds[0].template == "binder_nest" && PacingDirector.Road.TroubleNow.Count == 3 - seeds.Count;
            bool posted = seeds.All(s => Bounties.Seed(s.region, s.template, s.why, 1)) && seeds.All(s => Bounties.BoardIds(s.region).Contains(s.template));

            Check(fight && breather && open && quiet && noRoll,
                "aidir the road keeps quiet while a fight is on and in a breather, opens when calm, and stays quiet a while after each roadside event",
                $"fight={fight} breather={breather} open={open} ({openWhy}) quiet={quiet} noRoll={noRoll}", "aidir");
            Check(roadTrouble && escaped && hand && paced && posted,
                "aidir trouble left behind becomes work at dawn: a road fight walked past, foes that got away (not the slain), each hulk hand its own bounty; two seeds a dawn at normal pressure, newest first, posted on the board",
                $"road={roadTrouble} ({fe.Id}: {string.Join(",", tr.Select(t => t.template))}) escaped={escaped} ({escapes}) hand={hand} paced={paced} ({string.Join(",", seeds.Select(s => s.template))}) posted={posted}", "aidir");
        }
        finally
        {
            foreach (var e in made) if (IsInstanceValid(e)) e.QueueFree();
            await Frames(2);
            PacingDirector.Road.RegionHere = region0; RoadEvents.Stage = stage0; QuestLog.Act = act0;
            PacingDirector.Road.Reset(); RoadEvents.Reset();
            PacingDirector.Fight.Force(PacingDirector.Fight.Phase.Calm, 0.1f);
            StoryFlags.Load(saved);
        }
    }
}
