using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 combat round 6: the big fights read their arena's chemistry (Story/BossMovesArena.cs). Tag: arenafight.</summary>
public partial class CoreLoopTest
{
    async Task ArenaFightTests()
    {
        ReleaseAll();
        ElementWorld.Reset();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home + new Vector3(0f, 0f, 6f), 0f, 10);
        P.Health.SetCurrent(P.Health.MaxHealth);
        P.CombatOverride = () => true;
        EnemyAI body = null; BossMoves mv = null; BossArenaChemistry arena = null;
        async Task Boss(string id, Vector3 at, string part = "")
        {
            if (arena != null && IsInstanceValid(arena)) arena.QueueFree();
            foreach (var e in mv?.Summoned ?? new List<EnemyAI>()) if (IsInstanceValid(e)) e.QueueFree();
            if (body != null && IsInstanceValid(body)) body.QueueFree();
            ElementWorld.Reset();
            await Frames(3);
            var errs = new List<string>();
            var d = BossData.Load(id, errs);
            body = EnemyAI.Spawn(_main, d.Body, at, 0f);
            body.Health.MaxHealth = d.Health; body.Health.Heal(d.Health);
            await Frames(3);
            body.Freeze_(true);
            mv = BossRunner.Attach(body, d, P, _ => true).Moves;
            mv.Calm(999f);
            arena = mv.BuildArena(home, part);
            await Frames(3);
        }
        async Task Rest() { for (int i = 0; i < 400 && mv.Now != BossMoves.Step.Idle; i++) await Frame(); await Frames(3); }

        // ---- Cassius: the player's own ice in a runnel holds them against the seal pull
        await Boss("archon_cassius", home + new Vector3(0f, 0f, 4f));
        var runnel = home + new Vector3(4f, 0.05f, -6f);
        ElementWorld.ApplyStimulusAt(runnel, Stimulus.Cold, 1f, 0.8f, P);
        await Place(runnel, 0f, 30);   // let the boots settle on the ice first
        bool anchoredAt = arena.Anchored(P.GlobalPosition);
        var p0 = P.GlobalPosition;
        var away = ((p0 - body.GlobalPosition) with { Y = 0f }).Normalized();
        mv.DebugStart("seal_pull"); await Rest();
        // the seal's landing blow knocks the player straight away from him; anything else would be the pull
        var mvd = (P.GlobalPosition - p0) with { Y = 0f };
        float moved = (mvd - away * mvd.Dot(away)).Length();
        Check(anchoredAt && mv.SealHeld > 0 && moved < 0.6f, "arenafight Ice a player froze in Cassius's runnel holds them against the seal pull",
            $"anchored={anchoredAt} held={mv.SealHeld} moved={moved:0.00}", "arenafight");

        // ---- a live runnel under Cassius bites his posture
        var other = home + new Vector3(-4f, 0.05f, -6f);
        body.GlobalPosition = other;
        body.DebugSetPosture(0f);
        ElementWorld.ApplyStimulusAt(other, Stimulus.Shock, 1f, 0.8f, P);
        await Frames(4);
        Check(mv.RunnelShocks >= 1 && body.Posture > 0f, "arenafight Volt in a runnel shocks Cassius when he stands in it",
            $"shocks={mv.RunnelShocks} posture={body.Posture:0}", "arenafight");

        // ---- Wade: ice under his charge sends him sliding past; his own puddle in plate takes a charge
        await Boss("army_wade", home + new Vector3(0f, 0f, -2f));
        await Place(home + new Vector3(0f, 0f, 6f), 0f, 2);
        ElementWorld.Paint(body.GlobalPosition, new Vector2(3f, 3f), Surface.Ice, false);
        body.DebugSetPosture(0f);
        int rushHits = mv.RushHits;
        mv.DebugStart("charge"); await Rest();
        Check(mv.Slides == 1 && mv.RushHits == rushHits && body.Posture > 0f, "arenafight Ice under Wade's charge sends him sliding past, a miss that rocks his posture",
            $"slides={mv.Slides} hits={mv.RushHits - rushHits} posture={body.Posture:0}", "arenafight");
        ElementWorld.Paint(body.GlobalPosition, new Vector2(3f, 3f), Surface.Water, false);
        ElementWorld.ApplyStimulusAt(body.GlobalPosition, Stimulus.Shock, 1f, 0.8f, P);
        await Frames(4);
        Check(mv.PlateShocks >= 1 && (StatusHost.FindOn(body)?.Has(StatusIds.Stunned) ?? false), "arenafight Wade standing in water in plate is stunned by a live charge",
            $"shocks={mv.PlateShocks}", "arenafight");

        // ---- the Mender: once sludge is washed clean he cannot regrow
        await Boss("hunt_mender", home + new Vector3(0f, 0f, -2f));
        var tank = arena.Tanks[0];
        ElementWorld.ApplyStimulusAt(tank.Center, Stimulus.Force, 1f, 0.8f, P);
        var spill = home + new Vector3(-7f * 0.8f, 0.05f, -5f * 0.8f);
        for (int i = 0; i < 3; i++) ElementWorld.ApplyStimulusAt(spill, Stimulus.Wet, 1f, 2.5f, P);
        int n0 = mv.Summoned.Count;
        mv.DebugStart("regrow_warden"); await Rest();
        Check(arena.RegrowLost && mv.Summoned.Count == n0, "arenafight Washing the Mender's sludge clean takes his regrowth away for the fight",
            $"lost={arena.RegrowLost} summoned={mv.Summoned.Count - n0} tell={mv.LastTell}", "arenafight");

        // ---- the Chandler: in her dark a seat out of the light gets no tell text
        await Boss("hunt_chandler", home + new Vector3(0f, 0f, -2f));
        await Place(home + new Vector3(-7f, 0.1f, -3.5f), 0f, 2);   // beside a grate walk
        arena.Dim(10f);
        bool hidden = mv.TellHidden;
        ElementWorld.ApplyStimulusAt(home + new Vector3(-7f, 0.05f, -6f), Stimulus.Heat, 1f, 0.6f, P);   // Pyre on the iron grate fizzles, and its glow lights 6 m
        await Frames(2);
        Check(hidden && !mv.TellHidden, "arenafight In the Chandler's dark the tell text is hidden until a Pyre cast lights the player",
            $"hidden={hidden} after={mv.TellHidden} cell={ElementWorld.CellAt(P.GlobalPosition)?.Now} lit={arena.LitAt(P.GlobalPosition)}", "arenafight");

        // ---- the Celestial's stopped sky: a prop thrown back lands as its element and hurts it
        await Boss("celestial_land", home + new Vector3(0f, 0f, -2f), "tier2");
        var prop = arena.Props.FirstOrDefault();
        if (prop != null) P.GlobalPosition = prop.At + Vector3.Down * 0.5f;
        float hp = body.Health.Current;
        bool thrown = prop != null && mv.ThrowProp(P);
        Check(thrown && prop.Spent && mv.PropHits == 1 && body.Health.Current < hp, "arenafight In the stopped sky a player beside a prop throws it at the Celestial and it hurts",
            $"props={arena.Props.Count} thrown={thrown} hp={hp:0}->{body.Health.Current:0}", "arenafight");

        if (arena != null && IsInstanceValid(arena)) arena.QueueFree();
        if (body != null && IsInstanceValid(body)) body.QueueFree();
        ElementWorld.Reset();
        P.CombatOverride = null;
        P.Health.SetCurrent(P.Health.MaxHealth);
        await Frames(3);
    }
}
