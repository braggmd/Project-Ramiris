using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>Cassius's palm by which priests live, and the kneeling spared priests he spends at the door (12/04). Tag: cashand.</summary>
public partial class CoreLoopTest
{
    async Task CassiusHandTests()
    {
        LevelBeats.Enabled = false;
        StoryFlags.ClearPrefix("scene.gf_cas");
        var errs = new List<string>();
        var d = BossData.Load("archon_cassius", errs);
        var body = EnemyAI.Spawn(_main, d.Body, P.GlobalPosition + new Vector3(0f, 0f, 30f), 0f);
        body.Health.MaxHealth = d.Health; body.Health.Heal(d.Health);
        await Frames(2);
        var run = BossRunner.Attach(body, d, P, _ => true);
        var mv = run.Moves;
        mv.Calm(999f);
        mv.PriestLives = id => id != "reader";                       // the Reader died in Act 3
        mv.PriestKneels = id => id is "almoner" or "chandler";       // two were spared
        var fb = FightBeats.Attach(this, mv, () => P);
        fb.Step();
        var ring = GetChildren().OfType<KneelRing>().LastOrDefault();
        bool kneel0 = ring != null && ring.Bodies.Count == 2 && ring.Bodies.ContainsKey("almoner") && ring.Bodies.ContainsKey("chandler");

        var palm0 = mv.PalmCrafts();
        bool byWhich = palm0.SequenceEqual(new[] { "binding_crook", "sludge_tide", "dimmed_arena", "hostage_ring" });
        var picks = Enumerable.Range(0, 8).Select(_ => mv.DebugPickCraft()).ToList();
        bool noClause = picks.All(c => c != null && c != "stolen_clause") && picks.Distinct().Count() == 4;
        Check(byWhich && noClause, "cashand Cassius's palm holds a craft for each priest still living: the dead Reader's stolen clause is gone",
            $"palm={string.Join(",", palm0)} picks={string.Join(",", picks)}", "cashand");

        // first ward break: he spends a kneeling priest; the ward comes back at once and her craft leaves
        var ward = run.Ward;
        int reforms0 = ward?.Reforms ?? -1;
        ward?.Break("a clean parry");
        mv.Tick(0.016f);
        await Frames(3);
        fb.Step();
        bool spent1 = mv.Spent.SequenceEqual(new[] { "chandler" }) && ward.Up && ward.Reforms == reforms0 + 1
            && !mv.PalmCrafts().Contains("dimmed_arena") && mv.LastBark.Contains("Mathilde") && fb.Beats.Played.Contains("gf_cas_door_spend");
        ward.Break("a clean parry");
        mv.Tick(0.016f);
        await Frames(3);
        bool spent2 = mv.Spent.SequenceEqual(new[] { "chandler", "almoner" }) && ward.Up && !mv.PalmCrafts().Contains("hostage_ring");
        ward.Break("a clean parry");
        mv.Tick(0.016f);
        await Frames(3);
        bool waits = mv.Spent.Count == 2 && !ward.Up;   // nobody left kneeling: the normal re-form wait
        bool faded = ring != null && ring.Faded.SequenceEqual(new[] { "chandler", "almoner" }) && ring.Bodies.Count == 0;
        Check(kneel0 && faded, "cashand The spared priests kneel in a ring by the door, and each one he spends fades to ash and is gone (integration glue)",
            $"ring={ring != null} kneel0={kneel0} faded={string.Join(",", ring?.Faded ?? new())} left={ring?.Bodies.Count}", "cashand");
        bool priestsBeat = fb.Beats.Played.Contains("gf_cas_door_priests") && !fb.Beats.Played.Contains("gf_cas_door_alone");
        Check(spent1 && spent2 && waits && priestsBeat, "cashand At each ward break he spends a kneeling spared priest by name: the ward re-forms at once and that priest's craft leaves the fight",
            $"spent={string.Join(",", mv.Spent)} up={ward.Up} reforms={ward.Reforms} bark={mv.LastBark} priestsBeat={priestsBeat}", "cashand");

        // the door's other beats: the first anchored seal pull and the first Dawn cut through the mantle
        mv.Used["seal_pull"] = 1;
        mv.DebugAnchorCount();
        bool hadDawn = StoryFlags.Has("power.dawnlight");
        StoryFlags.Set("power.dawnlight");   // the beat's file needs Dawnlight
        mv.Dazzle();
        fb.Step();
        if (!hadDawn) StoryFlags.Clear("power.dawnlight");
        bool anchorBeat = fb.Beats.Played.Contains("gf_cas_door_anchor");
        bool dazzleBeat = fb.Beats.Played.Contains("gf_cas_door_dazzle") == (mv.Stage >= 3);
        Check(anchorBeat && dazzleBeat && mv.Dazzles == 1, "cashand The door's anchor beat waits for an anchored seal pull, and the dazzle beat for a Dawn cut through the mantle",
            $"anchor={anchorBeat} dazzle={dazzleBeat} stage={mv.Stage} dazzles={mv.Dazzles}", "cashand");

        body.QueueFree(); fb.QueueFree(); ring?.QueueFree();
        await Frames(2);
    }
}
