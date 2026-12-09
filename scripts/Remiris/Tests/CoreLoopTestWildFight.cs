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

/// <summary>v9 combat round 6: wildlife tempers and fights, the Thunderhoof hunt and the Windstrider. Tag: wild.</summary>
public partial class CoreLoopTest
{
    async Task WildTests()
    {
        ReleaseAll();
        ElementWorld.Reset();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home, 0f, 10);
        P.Health.SetCurrent(P.Health.MaxHealth);
        var made = new List<EnemyAI>();
        EnemyAI Wild(string creature, Vector3 off)
        {
            var e = EnemyAI.Spawn(_main, EnemyAI.Wildlife[creature].Def, home + off, 0f, null, "eco:" + creature);
            made.Add(e);
            return e;
        }
        async Task Clear() { foreach (var e in made) if (IsInstanceValid(e)) e.QueueFree(); made.Clear(); await Frames(3); await Place(home, 0f, 3); }

        // ---- data: every fighting temper has a kit with a perilous move; small game has none; the art sets cover every creature
        bool kits = EnemyAI.Wildlife.Values.All(w => EnemyDefs.Table.ContainsKey(w.Def)
            && (w.Temper == WildTemper.Skittish ? FoeMoves.For(EnemyDefs.Get(w.Def)) == null
                : w.Def == "wl_deer" || (FoeMoves.For(EnemyDefs.Get(w.Def)) ?? FaunaKits.Table.GetValueOrDefault(w.Def))?.Any(m => m.Peril != Peril.None) == true));   // integration: the charged fauna (combat 0035) carry their kits in FaunaKits
        var noArt = EnemyAI.Wildlife.Keys.Where(c => Remiris.Combat.CombatAnim.Section("wildlife", EnemyAI.WildArtKeyOf(c)) == null).ToList();
        var errs = new List<string>();
        var th = BossData.Load("hunt_thunderhoof", errs);
        bool thData = errs.Count == 0 && th.Moves.Count == 5 && th.MaxStage == 2 && th.EdgePower == Polarity.Electrostatic && th.Body == "wl_thunderhoof"
                      && Remiris.Combat.CombatAnim.Section("bosses", "hunt_thunderhoof") != null;
        Check(kits && noArt.Count == 0 && thData, "wild Every wild creature maps to a body; fighters have a kit with a perilous move; every creature has its clips; the Thunderhoof hunt loads",
            $"kits={kits} noKit={string.Join(",", EnemyAI.Wildlife.Where(kv => !(EnemyDefs.Table.ContainsKey(kv.Value.Def) && (kv.Value.Temper == WildTemper.Skittish ? FoeMoves.For(EnemyDefs.Get(kv.Value.Def)) == null : kv.Value.Def == "wl_deer" || (FoeMoves.For(EnemyDefs.Get(kv.Value.Def)) ?? FaunaKits.Table.GetValueOrDefault(kv.Value.Def))?.Any(m => m.Peril != Peril.None) == true))).Select(kv => kv.Key + ":" + kv.Value.Temper))} noArt={string.Join(",", noArt)} errs={string.Join(";", errs)} th={th?.Moves.Count}/{th?.MaxStage}/{th?.EdgePower}/{th?.Body}", "wild");

        // ---- skittish: a rabbit bolts when the player comes near and never fights
        var rab = Wild("rabbit", new Vector3(0f, 0f, -6f));
        await Frames(40);
        float away = rab.GlobalPosition.DistanceTo(home);
        Check(rab.Spooks > 0 && !rab.Aggro && away > 6.5f, "wild Small game bolts from the player and never fights",
            $"spooks={rab.Spooks} aggro={rab.Aggro} dist={away:0.0}", "wild");
        await Clear();

        // ---- herd: hurt one deer and the herd scatters; hurt one bison and the herd turns on you
        var d1 = Wild("red_deer", new Vector3(-2f, 0f, -14f)); var d2 = Wild("red_deer", new Vector3(2f, 0f, -14f));
        var b1 = Wild("bison", new Vector3(-3f, 0f, 14f)); var b2 = Wild("bison", new Vector3(3f, 0f, 14f));
        await Frames(10);
        bool grazing = !d1.Aggro && !b1.Aggro && b1.State is AiState.Idle or AiState.Patrol;
        d1.Health.Damage(5f, P); b1.Health.Damage(5f, P);
        await Frames(10);
        Check(grazing && d1.SpookedNow && d2.SpookedNow && !d2.Aggro && b1.Aggro && b2.Aggro && b2.State is AiState.Chase or AiState.Approach or AiState.Circle or AiState.Windup,
            "wild A herd grazes until one is hurt: deer scatter together, bison turn on the player together",
            $"graze={grazing} deer={d1.SpookedNow}/{d2.SpookedNow} bison={b1.Aggro}/{b2.Aggro} {b2.State}", "wild");
        await Clear();

        // ---- defensive: a boar ignores you at a distance and fights when cornered; badly hurt it breaks off and runs
        var boar = Wild("wild_boar", new Vector3(0f, 0f, -8f));
        await Frames(20);
        bool calm = !boar.Aggro;
        await Place(home + new Vector3(0f, 0f, -5.5f), 0f, 1);
        await Frames(20);
        bool cornered = boar.Aggro;
        boar.Health.SetCurrent(boar.Health.MaxHealth * 0.3f);
        boar.Health.Damage(10f, P);
        await Frames(5);
        Check(calm && cornered && boar.BrokeOff && boar.SpookedNow && !boar.Aggro, "wild A boar leaves you be at a distance, fights when cornered, and runs when badly hurt",
            $"calm={calm} cornered={cornered} brokeOff={boar.BrokeOff} spooked={boar.SpookedNow}", "wild");
        await Clear();

        // ---- territorial: a bear rises inside its ground and settles when you leave it
        var bear = Wild("brown_bear", new Vector3(0f, 0f, -15f));
        await Frames(10);
        bool rose = bear.Aggro;
        await Place(home + new Vector3(0f, 0f, 120f), 0f, 1);
        for (int i = 0; i < 60 * 8 && bear.Aggro; i++) await Frame();
        Check(rose && !bear.Aggro, "wild A bear fights inside its ground (20 m) and settles once the player has left it",
            $"rose={rose} aggroAfter={bear.Aggro}", "wild");
        await Clear();

        // ---- predator: wolves keep off by day and hunt at night, as a pack
        EnemyAI.ForceNight = false;
        var w1 = Wild("gray_wolf", new Vector3(0f, 0f, -6f));
        await Frames(10);
        bool dayOff = !w1.Aggro && w1.Spooks > 0;
        await Clear();
        EnemyAI.ForceNight = true;
        var w2 = Wild("gray_wolf", new Vector3(-1f, 0f, -16f)); var w3 = Wild("gray_wolf", new Vector3(1f, 0f, -16f));
        await Frames(10);
        bool hunt = w2.Aggro && w3.Aggro;
        Check(dayOff && hunt, "wild Wolves keep their distance by day and hunt as a pack at night",
            $"day: aggro={!dayOff} spooks; night={w2.Aggro}/{w3.Aggro}", "wild");

        // ---- a wolf fights with tells and posture: its leg bite is a perilous sweep
        int per0 = w2.PerilousStarted;
        w2.ForceMoveId = "leg_bite"; w2.Enter(AiState.Windup);
        await Frames(2);
        bool tell = w2.CurrentPeril == Peril.Sweep && w2.PerilousStarted == per0 + 1;
        w2.PostureOverride = true;   // v10 RAM-12: a wolf is fodder; this checks its break when a fight gives it a bar
        w2.DebugSetPosture(w2.PostureMax * 0.99f);
        w2.AddPosture(w2.PostureMax * 0.2f, P);
        Check(tell && w2.PostureBroken, "wild A wolf's leg bite winds up as a perilous sweep, and a wolf's posture breaks like any foe's",
            $"peril={w2.CurrentPeril} started={w2.PerilousStarted - per0} broken={w2.PostureBroken}", "wild");
        EnemyAI.ForceNight = null;
        await Clear();

        // ---- Thunderhoof herd: Volt calms it
        var t1 = Wild("thunderhoof_bison", new Vector3(-3f, 0f, -12f)); var t2 = Wild("thunderhoof_bison", new Vector3(3f, 0f, -12f));
        await Frames(5);
        t1.Health.Damage(5f, P);
        await Frames(5);
        bool roused = t1.Aggro && t2.Aggro;
        StatusHost.FindOn(t1)?.Apply(StatusIds.Charged);
        await Frames(5);
        Check(roused && t1.Calmed && t2.Calmed && !t1.Aggro && !t2.Aggro, "wild A roused Thunderhoof herd is calmed by a Volt mark on one of them",
            $"roused={roused} calmed={t1.Calmed}/{t2.Calmed}", "wild");
        await Clear();

        // ---- Windstrider: breaking its posture calms it; killing one costs the Windborne's standing
        StoryFlags.ClearPrefix("wild.windstrider");
        var ws = Wild("windstrider", new Vector3(0f, 0f, -6f));
        await Frames(5);
        ws.Health.Damage(5f, P);
        await Frames(3);
        bool fights = ws.Aggro;
        ws.ForceBreak(1.5f);
        await Frames(3);
        bool settled = ws.Calmed && !ws.Aggro && StoryFlags.Has("wild.windstrider.calmed");
        int st0 = Standing.Of("nomads");
        ws.Health.Damage(ws.Health.MaxHealth * 4f, P);
        await Frames(3);
        Check(fights && settled && Standing.Of("nomads") == st0 - Constants.WindstriderKillStanding && StoryFlags.Has("wild.windstrider.killed"),
            "wild A Windstrider fights back, a broken posture calms it, and killing one costs the Windborne's standing",
            $"fights={fights} settled={settled} standing {st0}->{Standing.Of("nomads")}", "wild");
        Standing.Add("nomads", Constants.WindstriderKillStanding);
        await Clear();

        // ---- the Thunderhoof hunt: the storm call strikes where you stood, and its next stampede runs at the strike
        EnemyAI body = EnemyAI.Spawn(_main, th.Body, home + new Vector3(0f, 0f, -10f), 0f);
        made.Add(body);
        body.Health.MaxHealth = th.Health; body.Health.Heal(th.Health);
        await Frames(3);
        body.Freeze_(true);
        P.CombatOverride = () => true;
        var run = BossRunner.Attach(body, th, P, _ => true);
        var mv = run.Moves;
        mv.Calm(999f);
        await Frames(3);
        async Task Rest() { for (int i = 0; i < 300 && mv.Now != BossMoves.Step.Idle; i++) await Frame(); await Frames(3); }
        float hp0 = P.Health.Current;
        mv.DebugStart("storm_call"); await Rest();
        bool struck = mv.Bolts == 1 && P.Health.Current < hp0 && mv.BoltAt != null;
        var boltAt = mv.BoltAt ?? Vector3.Zero;
        await Place(home + new Vector3(6f, 0f, 0f), 0f, 1);
        mv.DebugStart("thunderhoof_charge"); await Rest();
        var dirTo = (boltAt - (home + new Vector3(0f, 0f, -10f))) with { Y = 0f };
        var moved = (body.GlobalPosition - (home + new Vector3(0f, 0f, -10f))) with { Y = 0f };
        bool atBolt = mv.BoltAt == null && moved.Length() > 2f && moved.Normalized().Dot(dirTo.Normalized()) > 0.9f;
        body.DebugSetPosture(0f);
        mv.EdgeHit();
        bool edge = body.Posture / body.PostureMax >= Constants.PriestEdgePosture - 0.01f;
        Check(struck && atBolt && edge, "wild The Thunderhoof's storm call strikes where the player stood, its next stampede runs at the strike, and Volt is its edge",
            $"struck={struck} bolts={mv.Bolts} atBolt={atBolt} moved={moved.Length():0.0} edge={body.Posture / body.PostureMax:0.00}", "wild");
        P.CombatOverride = null;
        await Clear();
        P.Health.SetCurrent(P.Health.MaxHealth);
    }
}
