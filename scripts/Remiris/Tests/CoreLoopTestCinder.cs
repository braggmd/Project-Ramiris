using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 combat round 2: the Cinder Warden rebuilt around posture, weave arts and the burning arena. Tag: cinder.</summary>
public partial class CoreLoopTest
{
    async Task CinderTests()
    {
        ReleaseAll();
        ElementWorld.Reset();
        var home = new Vector3(70f, 0.05f, -70f);
        await Place(home + new Vector3(0f, 0f, 5f), 0f, 10);
        P.Health.SetCurrent(P.Health.MaxHealth);

        var errs = new List<string>();
        var data = BossData.Load("keeper_cinder_warden", errs);
        bool dataOk = errs.Count == 0 && data.Moves.Count == 5 && data.MaxStage == 3 && data.PostureBreaksWard && data.ArenaGround == "grass"
            && data.Moves.Single(m => m.Id == "cinder_rush").Unblockable && data.Phases.Select(p => p.AddMove).SequenceEqual(new[] { "lamp_slam", "drink_fire", "brazier_relight", "cinder_rush" });

        var body = EnemyAI.Spawn(_main, data.Body, home, 0f);
        await Frames(3);
        body.Freeze_(true);
        var run = BossRunner.Attach(body, data, P, _ => true);
        await Frames(4);
        var mv = run.Moves;
        float pmax = body.PostureMax;
        bool arena = mv != null && mv.PaintedCells > 200 && ElementWorld.CellAt(home + new Vector3(4f, 0f, 0f))?.Now == Surface.Grass;
        Check(dataOk && arena && pmax >= 400f,
            "cinder the Cinder Warden's fight file: five moves on four ward stages (lamp slam, drink the fire, relight, an unblockable cinder rush), a grass ring painted round it, and a boss-size posture bar",
            $"errs={string.Join(";", errs)} data={dataOk} painted={mv?.PaintedCells} arena={arena} postureMax={pmax:0}", "cinder");

        async Task RunMove(string id) { mv.DebugStart(id); for (int i = 0; i < 200 && mv.Now != BossMoves.Step.Recover; i++) await Frame(); }

        // ---- the lamp slam sets the ground burning
        await RunMove("lamp_slam");
        int burning = ElementWorld.Grid.All.Count(c => c.Burning && c.Center.DistanceTo(home) < 6f);
        Check(burning >= 5, "cinder Lamp slam sets the grass where it lands burning", $"burning cells={burning}", "cinder");
        await Frames(60);

        // ---- drink the fire: burning ground mends its ward and posture; doused ground gives it nothing (braziers out)
        foreach (var b in run.Braziers) b.Set(false);
        run.Ward.Feed(-0.5f);
        body.DebugSetPosture(300f);
        ElementWorld.ApplyElementAt(home + new Vector3(2f, 0f, 2f), Polarity.Thermal, 1.5f, 2.5f, null);
        await Frames(2);
        int fires = ElementWorld.Grid.All.Count(c => c.Burning && c.Center.DistanceTo(home) <= Constants.BossDrinkRadius);
        float w0 = run.Ward.Integrity, p0 = body.Posture; int d0 = mv.CellsDrunk;
        await RunMove("drink_fire");
        int drunk = mv.CellsDrunk - d0;
        bool drank = fires > 0 && drunk > 0 && run.Ward.Integrity > w0 + 0.01f && body.Posture < p0 - 10f
            && ElementWorld.Grid.All.Count(c => c.Burning && c.Center.DistanceTo(home) <= Constants.BossDrinkRadius) < fires;
        await Frames(70);
        // the counter: douse the fire first (Aqua / Undertow), and the drink finds nothing
        ElementWorld.ApplyElementAt(home + new Vector3(-2f, 0f, 2f), Polarity.Thermal, 1.5f, 2.5f, null);
        await Frames(2);
        ElementWorld.ApplyElementAt(home, Polarity.Aqua, 1.5f, Constants.BossDrinkRadius + 1f, null);
        await Frames(2);
        int left = ElementWorld.Grid.All.Count(c => c.Burning && c.Center.DistanceTo(body.GlobalPosition) <= Constants.BossDrinkRadius);
        run.Ward.Feed(-0.3f);
        w0 = run.Ward.Integrity; d0 = mv.CellsDrunk;
        await RunMove("drink_fire");
        bool starved = mv.CellsDrunk == d0 && Mathf.IsEqualApprox(run.Ward.Integrity, w0, 0.005f);
        Check(drank && starved, "cinder Drink the fire: each burning cell near it mends its ward and posture; douse the fire first and it drinks nothing",
            $"fires={fires} drunk={drunk} ward {w0:0.00}->{run.Ward.Integrity:0.00} posture {p0:0}->{body.Posture:0} drank={drank} starved={starved} (left burning {left}, drunk {mv.CellsDrunk - d0})", "cinder");
        await Frames(70);

        // ---- relight brings back the dark braziers
        foreach (var b in run.Braziers) b.Set(false);
        await RunMove("brazier_relight");
        bool relit = run.Lit == run.Braziers.Count;
        Check(relit, "cinder Relight relights every dark brazier", $"lit={run.Lit}/{run.Braziers.Count}", "cinder");
        await Frames(70);

        // ---- a posture break stops the move in hand and cracks the ward
        body.DebugSetPosture(0f);
        bool wardWas = run.Ward.Up;
        int int0 = mv.Interrupts;
        mv.DebugStart("lamp_slam");
        await Frames(5);
        body.AddPosture(body.PostureMax * 2f, P);
        await Frames(2);
        bool stopped = mv.Interrupts == int0 + 1 && mv.Now == BossMoves.Step.Idle && body.PostureBroken;
        bool cracked = wardWas && !run.Ward.Up && run.Ward.BrokenBy == "posture";
        Check(stopped && cracked, "cinder a posture break staggers the Warden out of its move and cracks its ward: steel and parries are a way through",
            $"stopped={stopped} (interrupts {mv.Interrupts - int0}, now {mv.Now}, broken {body.PostureBroken}) cracked={cracked} (by {run.Ward.BrokenBy})", "cinder");
        for (int i = 0; i < 400 && body.PostureBroken; i++) await Frame();

        // ---- cinder rush: unblockable, hits on its line, misses a player who stepped aside, leaves fire
        P.Health.SetCurrent(P.Health.MaxHealth);
        await Place(home + new Vector3(0f, 0f, 5f), 0f, 5);
        body.GlobalPosition = home;
        await Frames(2);
        int rh0 = mv.RushHits; float hp0 = P.Health.Current;
        mv.DebugStart("cinder_rush");
        for (int i = 0; i < 200 && mv.Now != BossMoves.Step.Recover; i++) { P.DebugGuard(true, false); await Frame(); }
        bool rushHit = mv.RushHits == rh0 + 1 && P.Health.Current < hp0 - 5f && body.GlobalPosition.DistanceTo(home) > 3f;
        bool trail = ElementWorld.Grid.All.Any(c => c.Burning && c.Center.DistanceTo(home + new Vector3(0f, 0f, 2.5f)) < 2f);
        for (int i = 0; i < 300 && mv.Now != BossMoves.Step.Idle; i++) await Frame();
        P.Health.SetCurrent(P.Health.MaxHealth);
        var from = body.GlobalPosition;
        await Place(from + new Vector3(0f, 0f, 5f), 0f, 5);
        mv.DebugStart("cinder_rush");
        int ms0 = mv.Missed; rh0 = mv.RushHits;
        for (int i = 0; i < 120 && mv.Now == BossMoves.Step.Windup && mv.WindupLeft > Constants.BossRushLockSeconds - 0.1f; i++) await Frame();
        await Place(body.GlobalPosition + new Vector3(4f, 0f, 0f), 0f, 1);   // steps aside before it goes (the Warden holds still in its windup)
        var aside = P.GlobalPosition;
        for (int i = 0; i < 200 && mv.Now != BossMoves.Step.Recover; i++) await Frame();
        bool sidestep = mv.RushHits == rh0 && mv.Missed == ms0 + 1;
        Check(rushHit && trail && sidestep, "cinder Cinder rush is unblockable: it smashes a guarding player on its line, leaves a trail of fire, and misses one who stepped off the line",
            $"hit={rushHit} (hp {hp0:0}->{P.Health.Current:0} ignored {P.Health.DamageIgnored} god {P.Health.GodMode} moved {body.GlobalPosition.DistanceTo(home):0.0}) trail={trail} sidestep={sidestep} (from {from} aside {aside} missed {mv.Missed - ms0} hits {mv.RushHits - rh0} now {mv.Now} broken {body.PostureBroken})", "cinder");

        body.QueueFree();
        ElementWorld.Reset();
        P.Health.SetCurrent(P.Health.MaxHealth);
        ReleaseAll();
        await Frames(5);
    }
}
