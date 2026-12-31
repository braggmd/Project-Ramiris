using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 combat round 5: the five priests' Stands (summons, spray, stitch, edge power, withdraw). Tag: priests.</summary>
public partial class CoreLoopTest
{
    async Task PriestTests()
    {
        ReleaseAll();
        ElementWorld.Reset();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home + new Vector3(0f, 0f, 3f), 0f, 10);
        P.Health.SetCurrent(P.Health.MaxHealth);
        P.CombatOverride = () => true;
        var errs = new List<string>();
        var ids = new[] { "almoner", "shepherd", "mender", "reader", "chandler" };
        var all = ids.Select(i => BossData.Load("hunt_" + i, errs)).ToList();
        var edges = new[] { Polarity.Resonant, Polarity.Gravitational, Polarity.Aqua, Polarity.Electrostatic, Polarity.Thermal };
        bool data = errs.Count == 0 && all.All(d => d.Moves.Count == 5 && d.MaxStage == 3 && Mathf.IsEqualApprox(d.WithdrawAt, 0.25f))
            && all.Select(d => d.EdgePower).SequenceEqual(edges.Select(e => (Polarity?)e))
            && all[0].Summons["ledger_call"] == ("binder", 1) && all[0].SummonsTwo["ledger_call"] == 2 && all[1].Summons["chain_hulk"].Foe == "thrall_hulk" && all[2].Summons["skirler_flock"].Count == 3;
        Check(data, "priests All five Stands load: five moves, four stages, an edge power each, withdraw at a quarter health, summons named",
            $"errs={string.Join(";", errs)} moves={string.Join(",", all.Select(d => d.Moves.Count))} edges={string.Join(",", all.Select(d => d.EdgePower))}", "priests");

        EnemyAI body = null; BossMoves mv = null; BossRunner run = null;
        async Task Boss(BossData d)
        {
            foreach (var e in mv?.Summoned ?? new List<EnemyAI>()) if (IsInstanceValid(e)) e.QueueFree();
            if (body != null && IsInstanceValid(body)) body.QueueFree();
            await Frames(3);
            body = EnemyAI.Spawn(_main, d.Body, home, 0f);
            body.Health.MaxHealth = d.Health; body.Health.Heal(d.Health);
            await Frames(3);
            body.Freeze_(true);
            run = BossRunner.Attach(body, d, P, _ => true);
            mv = run.Moves;
            mv.Calm(999f);
            await Frames(3);
        }
        async Task Rest() { for (int i = 0; i < 300 && mv.Now != BossMoves.Step.Idle; i++) await Frame(); await Frames(3); }

        // ---- Almoner: her ledger calls one Binder (one each with two players), who goes for the player
        await Boss(all[0]);
        mv.DebugStart("ledger_call"); await Rest();
        var sum = mv.Summoned.Where(IsInstanceValid).ToList();
        Check(sum.Count == 1 && sum.All(e => e.Def?.Id == "binder" && e.Target == P), "priests The Almoner's ledger call brings one Binder, and it goes for the player",
            $"n={sum.Count} ids={string.Join(",", sum.Select(e => e.Def?.Id))}", "priests");

        // ---- edge power: a Ringing blow (her edge) fills a big share of her posture; a wrong power does not
        body.DebugSetPosture(0f);
        mv.EdgeHit();
        float edgeFill = body.Posture / body.PostureMax;
        Check(edgeFill >= Constants.PriestEdgePosture - 0.01f && mv.EdgeHits == 1, "priests Her edge power lands as a big posture blow",
            $"fill={edgeFill:0.00} hits={mv.EdgeHits}", "priests");

        // ---- withdraw: at a quarter health she stops, cannot be hurt, and the story's chase flag is set
        bool told = false; mv.OnWithdraw += () => told = true;
        body.Health.SetCurrent(body.Health.MaxHealth * 0.2f);
        await Frames(4);
        float hp = body.Health.Current;
        body.Health.Damage(100f);
        Check(mv.Withdrawn && told && StoryFlags.Has("hunt.almoner.withdrew") && Mathf.IsEqualApprox(body.Health.Current, hp),
            "priests At a quarter health she withdraws: no more harm lands and the chase flag is set",
            $"w={mv.Withdrawn} told={told} flag={StoryFlags.Has("hunt.almoner.withdrew")} hp={hp:0}->{body.Health.Current:0}", "priests");

        // ---- 12/31: in the gallery over the core nobody breaks off, so nobody is shielded for it
        await Boss(Remiris.Story.Campaign.PriestData("varn", false)); body.Health.SetCurrent(body.Health.MaxHealth * 0.2f); await Frames(4); bool open = !mv.Withdrawn; body.Health.Damage(1e6f); await Frames(2);
        Check(open && body.Health.IsDead && Remiris.Story.Campaign.PriestData("varn", true).WithdrawAt > 0f, "priests Where a priest may not break off, they can be brought down", $"open={open} hp={body.Health.Current:0}", "priests");

        // ---- Mender: sludge spray paints where the player stood; stitch mends, until his edge (Aqua) washes it away
        ElementWorld.Reset();
        await Boss(all[2]);
        await Place(home + new Vector3(0f, 0f, 5f), 0f, 2);
        mv.DebugStart("sludge_spray"); await Rest();
        int sludge = ElementWorld.Grid.All.Count(c => c.Now == Surface.Sludge && c.Center.DistanceTo(home + new Vector3(0f, 0f, 5f)) < 3f);
        Check(sludge > 0, "priests The Mender's sludge spray lands where the player stood", $"cells={sludge}", "priests");
        body.Health.SetCurrent(body.Health.MaxHealth * 0.6f);
        float before = body.Health.Current;
        mv.DebugStart("stitch"); await Rest();
        float mended = body.Health.Current - before;
        mv.EdgeHit();
        float before2 = body.Health.Current;
        mv.DebugStart("stitch"); await Rest();
        Check(mended > 0f && mv.Stitches == 1 && Mathf.IsEqualApprox(body.Health.Current, before2),
            "priests His stitch mends him, and once Aqua washes the regrowth away it no longer holds",
            $"mended={mended:0} stitches={mv.Stitches} after={body.Health.Current - before2:0}", "priests");

        // ---- Shepherd: release the Warden; Chandler: lamps out makes her blows land harder
        await Boss(all[1]);
        mv.DebugStart("release_warden"); await Rest();
        Check(mv.Summoned.Count(IsInstanceValid) == 1 && mv.Summoned[0].Def?.Id == "thrall_warden", "priests The Shepherd releases a Warden from the pens",
            $"n={mv.Summoned.Count}", "priests");
        await Boss(all[4]);
        mv.DebugStart("lamps_out"); await Rest();
        Check(mv.EclipseLeft > 0f, "priests The Chandler's lamps out darkens the hall", $"left={mv.EclipseLeft:0.0}", "priests");

        foreach (var e in mv.Summoned) if (IsInstanceValid(e)) e.QueueFree();
        if (IsInstanceValid(body)) body.QueueFree();
        P.CombatOverride = null;
        await Frames(3);
    }
}
