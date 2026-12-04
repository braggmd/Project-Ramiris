using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>The whole final fight: tier 1's seven games, and the routes through tiers 2 and 3 (combat 12/04). Tag: celfight.</summary>
public partial class CoreLoopTest
{
    async Task CelestialFightTests()
    {
        ReleaseAll();
        ElementWorld.Reset();
        LevelBeats.Enabled = false;
        StoryFlags.ClearPrefix("scene.gf_cel"); StoryFlags.ClearPrefix("scene.cel_"); StoryFlags.ClearPrefix("celestial.");
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home + new Vector3(0f, 0f, 8f), 0f, 10);
        P.Health.SetCurrent(P.Health.MaxHealth);
        P.CombatOverride = () => true;

        var routes = new Dictionary<string, string> { [""] = "open", ["good"] = "seal", ["temp"] = "seal", ["iron_seal"] = "seal", ["redemption"] = "seal",
            ["best"] = "best", ["final_king"] = "best", ["damnation"] = "damnation", ["unmaking"] = "unmaking" };
        bool routeOk = routes.All(kv => CelestialFight.Route(kv.Key) == kv.Value);
        Check(routeOk, "celfight The ending picks the fight: seal routes stop at the puppet, the Unmaking stops it playing, best and damnation go on to the sky and the land",
            string.Join(" ", routes.Select(kv => $"{kv.Key}={CelestialFight.Route(kv.Key)}")), "celfight");

        string ending = "";
        CelestialFight f = null;
        async Task<CelestialFight> Fight(string place)
        {
            if (f != null && IsInstanceValid(f)) { if (f.Body != null && IsInstanceValid(f.Body)) f.Body.QueueFree(); f.QueueFree(); }
            await Frames(3);
            ending = "";
            var nf = CelestialFight.Begin(_main, home, P, place);
            nf.Ending = () => ending; nf.Holds = _ => true;
            nf.SetProcess(false);
            nf.Moves.Calm(9999f);
            nf.Games.SetPhysicsProcess(false);
            await Frames(3);
            return nf;
        }

        // tier 1: one game per step; the fold only on the stair, and last
        f = await Fight("seal_stone");
        for (int i = 0; i < 9; i++) f.StepTaken();
        bool noFold = f.Games.Open.Count == 6 && !f.Games.Open.Contains("fold");
        var stair = await Fight("stair_of_seven");
        f = stair;
        f.StepTaken(); f.StepTaken();
        bool two = f.Games.Open.SequenceEqual(new[] { "sweep", "mirror" });
        for (int i = 0; i < 6; i++) f.StepTaken();
        bool foldLast = f.Games.Open.Count == 7 && f.Games.Open[^1] == "fold";
        Check(noFold && two && foldLast, "celfight Tier 1 adds one game per step of the act; the fold (pride) comes only on the stair, and last",
            $"stone={noFold} stair={string.Join(",", f.Games.Open)}", "celfight");

        // each game's way out, and its catch
        var g = f.Games; var mv = f.Moves;
        async Task<bool> Escapes(string game, System.Action setup)
        {
            await Place(home + new Vector3(0f, 0f, 8f), 0f, 2);
            int c0 = mv.Caught, e0 = g.Escaped;
            g.DebugStart(game); setup(); g.DebugFinish();
            if (!(g.Escaped == e0 + 1 && mv.Caught == c0)) GD.Print($"escape {game}: escaped {e0}->{g.Escaped} caught {c0}->{mv.Caught} cur={g.Current} answered={g.Answered}");
            return g.Escaped == e0 + 1 && mv.Caught == c0;
        }
        async Task<bool> Catches(string game, System.Action setup)
        {
            await Place(home + new Vector3(0f, 0f, 8f), 0f, 2);
            int c0 = mv.Caught; var at = P.GlobalPosition;
            g.DebugStart(game); setup(); g.DebugFinish();
            return mv.Caught == c0 + 1 && P.GlobalPosition.DistanceTo(at) > 4.5f;
        }
        bool sweepOut = await Escapes("sweep", () => P.GlobalPosition = g.GapAt);
        bool sweepIn = await Catches("sweep", () => { });
        g.Cast(Polarity.Thermal);   // the mirror copies your last cast: answer with another power
        bool mirrorOut = await Escapes("mirror", () => g.Cast(Polarity.Kinetic));
        g.Cast(Polarity.Thermal);
        bool mirrorIn = await Catches("mirror", () => g.Cast(Polarity.Thermal));
        bool lullSlow = false;
        bool lullIn = await Catches("lull", () => { g.DebugFinish(); });
        g.DebugStart("lull"); g.Tick(0.016f); lullSlow = P.HoldSpeedMult == 0.5f; P.GlobalPosition = g.LullAt + new Vector3(7f, 0f, 0f); g.DebugFinish();
        bool lullOut = P.HoldSpeedMult == 1f;
        g.LitAt = _ => true; bool swallowOut = await Escapes("swallow", () => { });
        g.LitAt = _ => false; bool swallowIn = await Catches("swallow", () => { });
        g.LitAt = null;
        bool lureOut = await Escapes("lure", () => P.GlobalPosition = g.LureReal);
        bool lureIn = await Catches("lure", () => P.GlobalPosition = g.LureFalse);
        Check(sweepOut && sweepIn && mirrorOut && mirrorIn && lullIn && lullSlow && lullOut && swallowOut && swallowIn && lureOut && lureIn,
            "celfight Each game has its way out: the sweep's gap, a different power for the mirror, dash out of the lull, a lit glow against the swallow, the real voice of the lure; miss it and you're thrown back",
            $"sweep={sweepOut}/{sweepIn} mirror={mirrorOut}/{mirrorIn} lull={lullSlow}/{lullOut}/{lullIn} swallow={swallowOut}/{swallowIn} lure={lureOut}/{lureIn}", "celfight");

        // every game is also answered at once by its sin's virtue power: all seven powers have a job
        int ans0 = g.Answered;
        foreach (var s in CelestialSins.Seven) { g.DebugStart(s.Game); g.Cast(s.Pol); }
        bool allSeven = g.Answered == ans0 + 7 && CelestialSins.Seven.All(s => mv.SinsAnswered.Contains(s.Id)) && g.Current == "";
        Check(allSeven, "celfight A cast of the sin's own virtue power answers its game at once: Dawnlight the sweep, Aqua the mirror, Thrum the gather, Volt the lull, Pyre the swallow, Hoarfrost the lure, Draw the fold",
            $"answered={g.Answered - ans0} sins={string.Join(",", mv.SinsAnswered)}", "celfight");

        // a seal route: the act commits, it is sealed again still playing
        ending = "good"; f.Step();
        bool sealedOk = f.Outcome == "sealed" && f.Now == CelestialFight.Phase.Done && f.Lines.Contains("gf_cel_puppet_still");
        // the Unmaking: it stops playing
        f = await Fight("tether_line"); ending = "unmaking"; f.Step();
        bool unmade = f.Outcome == "unmaking";
        Check(sealedOk && unmade, "celfight Seal routes end at tier 1 (sealed again while still playing); the Unmaking ends it with the Celestial no longer playing",
            $"seal={f.Outcome} sealed={sealedOk} unmade={unmade}", "celfight");

        // best: tier 1 -> the sky -> pulled down -> the land -> the stalemate, and Ramiris steps in
        f = await Fight("stair_of_seven"); ending = "best"; f.Step();
        bool sky = f.Now == CelestialFight.Phase.Tier2 && f.Moves.Data.Id == "celestial_sky" && f.Lines.Contains("cel_tear");
        f.Moves.Calm(9999f);
        await Frames(3);
        f.Body.Health.Damage(f.Body.Health.MaxHealth * 2f, P);
        await Frames(4);
        bool landed = f.Now == CelestialFight.Phase.Tier3 && f.Moves.Data.Id == "celestial_land" && f.Lines.Contains("cel_crash");
        f.Moves.Calm(9999f);
        await Frames(3);
        f.Body.Health.SetCurrent(f.Body.Health.MaxHealth * 0.16f);
        f.Body.Health.Damage(f.Body.Health.MaxHealth * 0.05f, P);
        await Frames(3);
        f.Step();
        bool ramiris = f.Outcome == "ramiris" && StoryFlags.Has("celestial.stalemate.ramiris") && f.Lines.Contains("cel_stalemate");
        Check(sky && landed && ramiris, "celfight Best route: the sky, then it pulls you down onto the land, then the stalemate, and Ramiris steps in",
            $"sky={sky} landed={landed} outcome={f.Outcome}", "celfight");

        // damnation: same fight, but the sacrifices tip the stalemate
        StoryFlags.ClearPrefix("celestial.");
        f = await Fight("black_seam"); ending = "damnation"; f.Step();
        f.Moves.Calm(9999f);
        f.DebugTier(3);
        await Frames(3);
        f.Moves.Calm(9999f);
        f.Body.Health.SetCurrent(f.Body.Health.MaxHealth * 0.16f);
        f.Body.Health.Damage(f.Body.Health.MaxHealth * 0.05f, P);
        await Frames(3);
        f.Step();
        Check(f.Outcome == "sacrifices" && StoryFlags.Has("celestial.stalemate.sacrifices") && !StoryFlags.Has("celestial.stalemate.ramiris"),
            "celfight Damnation: no Ramiris; the sacrifices tip the stalemate", $"outcome={f.Outcome}", "celfight");

        if (f.Body != null && IsInstanceValid(f.Body)) f.Body.QueueFree();
        f.QueueFree();
        foreach (var n in _main.GetChildren().OfType<BossArenaChemistry>()) n.QueueFree();
        ElementWorld.Reset();
        P.HoldSpeedMult = 1f;
        P.CombatOverride = null;
        await Frames(2);
    }
}
