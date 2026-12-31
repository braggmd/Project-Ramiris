using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Playtest;
using Remiris.World;
using Remiris.Levels;
using Remiris.Core;
using Remiris.Systems;

namespace Remiris.Tests;

/// <summary>v9 AI r9 (OPTION, 12/04): the AI's frame cost in a 20-foe fight, and foes that get stuck. Tag aiperf.</summary>
public partial class CoreLoopTest
{
    /// <summary>A plain floor under a test spot (this part of the test level has no ground for foes).</summary>
    StaticBody3D PerfFloor(Vector3 at, float size)
    {
        var b = new StaticBody3D { Name = "PerfFloor" };
        b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(size, 1f, size) } });
        _main.AddChild(b); b.GlobalPosition = new Vector3(at.X, -0.5f, at.Z);
        return b;
    }

    async Task AiPerfTests()
    {
        if (OS.GetCmdlineUserArgs().Contains("--pocket")) { await StuckPocketTest(); await NavPocketTest(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--crowd")) { await CrowdCostTest(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--navlevel")) { await NavLevelTest(); await NavCompanionTest(); return; }
        ReleaseAll();
        ElementWorld.Reset();
        var home = new Vector3(-80f, 0.05f, 140f);
        await Place(home, 0f, 10);
        P.DebugIFrames(900f);
        var made = new List<EnemyAI>();
        var floor = PerfFloor(home, 80f);
        bool onWas = FrameCost.On;
        try
        {
            for (int i = 0; i < WorstCaseBench.Pack.Length; i++)
            {
                float a = Mathf.Tau * i / WorstCaseBench.Pack.Length;
                var e = EnemyAI.Spawn(_main, WorstCaseBench.Pack[i], home + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (9f + i % 3 * 2f), a + Mathf.Pi);
                made.Add(e);
            }
            await Frames(3);
            foreach (var e in made) { e.Target = P; e.Sense.Awareness = 1f; e.Sense.LastKnown = P.GlobalPosition; e.Sense.HasLastKnown = true; e.Enter(AiState.Chase); }
            await Frames(60);   // settle: squads form, tickets hand out
            FrameCost.On = true; FrameCost.Reset(); FrameCost.TakeBytes();
            var ms = new List<double>();
            var sub = new Dictionary<string, (double ms, double max, long b)>();
            long bytes = 0;
            for (int i = 0; i < 300; i++)
            {
                P.Health.SetCurrent(P.Health.MaxHealth);
                await Frame();
                var t = FrameCost.Take();
                ms.Add(t.TryGetValue(FrameCost.Ai, out var x) ? x.ms : 0.0);
                var bb = FrameCost.TakeBytes();
                bytes += bb.GetValueOrDefault(FrameCost.Ai);
                foreach (var (k, v) in t) if (k.StartsWith("p.")) { var o = sub.GetValueOrDefault(k); sub[k] = (o.ms + v.ms, System.Math.Max(o.max, v.ms), o.b + bb.GetValueOrDefault(k)); }
            }
            FrameCost.On = onWas;
            ms.Sort();
            double mean = ms.Average(), p95 = ms[(int)(ms.Count * 0.95)], max = ms[^1];
            float budget = FrameCost.Budget[FrameCost.Ai];
            GD.Print($"[aiperf] 20 foes: mean {mean:0.00} ms p95 {p95:0.00} max {max:0.00} budget {budget} alloc/frame {bytes / 300} B");
            bool grounded = made.Where(IsInstanceValid).All(e => e.GlobalPosition.Y > -2f);
            Check(grounded && mean <= budget * 2.5f, "aiperf a 20-foe fight's AI stays near its frame budget on this machine (the container's CPU is slow; the budget is for the target PC)",
                $"grounded={grounded} mean={mean:0.00}ms p95={p95:0.00} max={max:0.00} budget={budget} alloc={bytes / 300}B/frame", "aiperf");
        }
        finally
        {
            P.DebugIFrames(0f); StealthWorld.Reset();   // r10: no i-frames or alarms left for later checks
            FrameCost.On = onWas;
            foreach (var e in made) if (IsInstanceValid(e)) e.QueueFree();
            floor.QueueFree();
            await Frames(3);
        }
        await StuckPocketTest();
        await NavPocketTest();
        await NavLevelTest();
        await NavCompanionTest();
        await CrowdCostTest();
    }

    /// <summary>A foe walks into a narrow dead-end pocket chasing a player behind its far wall: the sidesteps fail, it
    /// backs away and round, and gets out of the pocket.</summary>
    async Task StuckPocketTest()
    {
        ReleaseAll();
        var home = new Vector3(-80f, 0.05f, 140f);
        await Place(home + new Vector3(0f, 0f, -8f), 0f, 10);
        P.DebugIFrames(900f);
        var made = new List<Node> { PerfFloor(home, 40f) };
        StaticBody3D Wall(Vector3 at, Vector3 size)
        {
            var b = new StaticBody3D { Name = "PocketWall" };
            b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
            _main.AddChild(b); b.GlobalPosition = at; made.Add(b); return b;
        }
        try
        {
            // the pocket opens to +Z; the player stands past its closed end at -Z
            Wall(home + new Vector3(0f, 1.5f, -2f), new Vector3(6f, 3f, 0.6f));     // the far wall
            Wall(home + new Vector3(-1.6f, 1.5f, 1f), new Vector3(0.5f, 3f, 6f));   // the sides, 2.7 m apart
            Wall(home + new Vector3(1.6f, 1.5f, 1f), new Vector3(0.5f, 3f, 6f));
            await Frames(3);
            var e = EnemyAI.Spawn(_main, "cultist", home + new Vector3(0f, 0f, 0.5f), Mathf.Pi);
            made.Add(e);
            await Frames(3);
            int e0 = EnemyAI.StuckEscalations, s0 = e.StuckRecoveries;
            e.Target = P; e.Sense.Awareness = 1f; e.Sense.LastKnown = P.GlobalPosition; e.Sense.HasLastKnown = true; e.Enter(AiState.Chase);
            bool outOf = false; int frames = 0;
            for (; frames < 900 && !outOf; frames++)
            {
                P.Health.SetCurrent(P.Health.MaxHealth);
                await Frame();
                var o = e.GlobalPosition - home;
                outOf = o.Z > 4.2f || Mathf.Abs(o.X) > 2f || e.GlobalPosition.DistanceTo(P.GlobalPosition) < 4f;
            }
            Check(outOf && EnemyAI.StuckEscalations > e0, "aiperf a foe chasing into a dead-end pocket gives up its failing sidesteps, backs away and round, and gets out",
                $"at={e.GlobalPosition - home} state={e.State} out={outOf} after={frames / 60f:0.0}s sidesteps={e.StuckRecoveries - s0} escalations={EnemyAI.StuckEscalations - e0}", "aiperf");
        }
        finally
        {
            P.DebugIFrames(0f); StealthWorld.Reset();   // r10: no i-frames or alarms left for later checks
            foreach (var n in made) if (IsInstanceValid(n)) n.QueueFree();
            await Frames(3);
        }
    }

    /// <summary>The same dead-end pocket with a navigation mesh baked over it: the foe walks the path round the wall
    /// to the player instead of pushing into the pocket at all.</summary>
    async Task NavPocketTest()
    {
        ReleaseAll();
        var home = new Vector3(-80f, 0.05f, 140f);
        await Place(home + new Vector3(0f, 0f, -8f), 0f, 10);
        P.DebugIFrames(900f);
        var made = new List<Node>();
        var geo = new Node3D { Name = "NavTestGeometry" }; _main.AddChild(geo); made.Add(geo);
        void Box(Vector3 at, Vector3 size)
        {
            var b = new StaticBody3D();
            b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
            geo.AddChild(b); b.GlobalPosition = at;
        }
        try
        {
            Box(new Vector3(home.X, -0.5f, home.Z), new Vector3(40f, 1f, 40f));
            Box(home + new Vector3(0f, 1.5f, -2f), new Vector3(6f, 3f, 0.6f));
            Box(home + new Vector3(-1.6f, 1.5f, 1f), new Vector3(0.5f, 3f, 6f));
            Box(home + new Vector3(1.6f, 1.5f, 1f), new Vector3(0.5f, 3f, 6f));
            var region = AiNav.Bake(geo, geo);
            await Frames(3);
            bool ready = AiNav.Ready(_main.GetWorld3D());
            var e = EnemyAI.Spawn(_main, "cultist", home + new Vector3(0f, 0f, 0.5f), Mathf.Pi);
            made.Add(e);
            await Frames(3);
            int s0 = e.StuckRecoveries;
            e.Target = P; e.Sense.Awareness = 1f; e.Sense.LastKnown = P.GlobalPosition; e.Sense.HasLastKnown = true; e.Enter(AiState.Chase);
            bool reached = false; int frames = 0;
            for (; frames < 600 && !reached; frames++)
            {
                P.Health.SetCurrent(P.Health.MaxHealth);
                e.Sense.LastKnown = P.GlobalPosition; e.Sense.Awareness = 1f;
                await Frame();
                reached = e.GlobalPosition.DistanceTo(P.GlobalPosition) < 3f;
            }
            Check(ready && reached && e.NavRepaths > 0, "aiperf with a navigation mesh baked, a foe in a dead-end pocket walks the path round the wall to the player",
                $"ready={ready} reached={reached} after={frames / 60f:0.0}s repaths={e.NavRepaths} sidesteps={e.StuckRecoveries - s0} at={e.GlobalPosition - home}", "aiperf");
        }
        finally
        {
            P.DebugIFrames(0f); StealthWorld.Reset();   // r10: no i-frames or alarms left for later checks
            foreach (var n in made) if (IsInstanceValid(n)) n.QueueFree();
            await Frames(3);
        }
    }

    /// <summary>A fight starting in a real level bakes a navigation mesh round itself off the main thread: the first
    /// fight pays the level's one-off geometry read, later ones only their own square; foes then have paths there.</summary>
    async Task NavLevelTest()
    {
        var lv = Blockout.Build(this, "world", new Vector3(-64000f, 0f, -64000f), null, spawnFoes: false);
        await Frames(3);
        var k = (RegionKit)lv.Kit;
        var made = new List<Node>();
        try
        {
            var spots = k.DistrictAt.Take(2).Select(kv => kv.Value.at).ToList();
            var ms = new List<double>();
            int b0 = AiNav.Bakes;
            foreach (var at in spots)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                AiNav.EnsureAround(lv, at);
                ms.Add(sw.Elapsed.TotalMilliseconds);
            }
            bool again = AiNav.EnsureAround(lv, spots[0] + new Vector3(3f, 0f, 3f));   // covered already: no new bake
            for (int i = 0; i < 300 && AiNav.PendingBakes > 0; i++) await Frame();
            await Frames(10);   // the region joins the map on the next physics sync
            bool baked = AiNav.Bakes - b0 == spots.Count;
            bool ready = AiNav.Ready(lv.GetWorld3D());
            var path = ready ? AiNav.PathOf(lv.GetWorld3D(), spots[0] + new Vector3(6f, 0f, 0f), spots[0] + new Vector3(-6f, 0f, 4f)) : System.Array.Empty<Vector3>();
            GD.Print($"[aiperf] fight navigation: first call {ms[0]:0} ms (reads the level once), next {ms[1]:0} ms; bakes {AiNav.Bakes - b0}; path {path.Length} corners; regions {NavigationServer3D.MapGetRegions(lv.GetWorld3D().NavigationMap).Count} polys {string.Join(",", lv.GetChildren().OfType<NavigationRegion3D>().Select(r => r.NavigationMesh.GetPolygonCount()))}");
            Check(again && baked && ready && path.Length >= 2 && ms[1] < 10.0,
                "aiperf a fight in a real level bakes a navigation mesh round itself in the background; a second fight's call costs the main thread little, and foes get paths there",
                $"first={ms[0]:0}ms next={ms[1]:0.0}ms bakes={AiNav.Bakes - b0} ready={ready} corners={path.Length}", "aiperf");
        }
        finally
        {
            AiNav.Forget(lv);
            lv.QueueFree();
            await Frames(3);
        }
    }

    /// <summary>With a mesh baked, the companion walks round a wall to the player instead of through it.</summary>
    async Task NavCompanionTest()
    {
        ReleaseAll();
        var home = new Vector3(-80f, 0.05f, 140f);
        var made = new List<Node>();
        var geo = new Node3D { Name = "NavCompGeometry" }; _main.AddChild(geo); made.Add(geo);
        void Box(Vector3 at, Vector3 size)
        {
            var b = new StaticBody3D();
            b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
            geo.AddChild(b); b.GlobalPosition = at;
        }
        bool wasRecruited = Remiris.Core.StoryFlags.Has(Remiris.Story.Companion.FlagRecruited);
        try
        {
            Box(new Vector3(home.X, -0.5f, home.Z), new Vector3(40f, 1f, 40f));
            Box(home + new Vector3(0f, 1.5f, 0f), new Vector3(12f, 3f, 0.6f));   // a wall across, 12 m wide
            AiNav.Bake(geo, geo);
            await Place(home + new Vector3(0f, 0f, -4f), 0f, 10);
            Remiris.Core.StoryFlags.Set(Remiris.Story.Companion.FlagRecruited);
            Remiris.Core.StoryFlags.ClearPrefix(Remiris.Story.Companion.FlagDead); Remiris.Core.StoryFlags.ClearPrefix(Remiris.Story.Companion.FlagSoul);
            if (Remiris.Story.Companion.Instance != null && IsInstanceValid(Remiris.Story.Companion.Instance)) { Remiris.Story.Companion.Instance.QueueFree(); await Frames(2); }
            var c = Remiris.Story.Companion.SpawnBeside(_main, P);
            made.Add(c);
            await Frames(3);
            c.GlobalPosition = home + new Vector3(0f, 0.05f, 4f);   // the far side of the wall
            bool through = false, reached = false; int frames = 0;
            for (; frames < 600 && !reached; frames++)
            {
                await Frame();
                var o = c.GlobalPosition - home;
                if (Mathf.Abs(o.Z) < 0.4f && Mathf.Abs(o.X) < 5.8f) through = true;
                reached = (c.GlobalPosition - P.GlobalPosition).Length() < 3.5f && o.Z < -0.5f;
            }
            Check(reached && !through && c.NavRepaths > 0, "aiperf with a mesh baked, the companion walks round a wall to the player, never through it",
                $"reached={reached} through={through} after={frames / 60f:0.0}s repaths={c.NavRepaths}", "aiperf");
        }
        finally
        {
            if (!wasRecruited) Remiris.Core.StoryFlags.Clear(Remiris.Story.Companion.FlagRecruited);
            foreach (var n in made) if (IsInstanceValid(n)) n.QueueFree();
            await Frames(3);
        }
    }

    /// <summary>The busiest night: lit lanes (the lamps work done) at night, the player at each district's centre; the
    /// townsfolk's life step (4 a second) is timed.</summary>
    async Task CrowdCostTest()
    {
        var saved = Remiris.Core.StoryFlags.All.ToList();
        var lv = Blockout.Build(this, "world", new Vector3(-64000f, 0f, -64000f), null, spawnFoes: false);
        await Frames(3);
        var k = (RegionKit)lv.Kit;
        k.FreezeFoes = true;
        try
        {
            Remiris.Story.WorldState.Set("town.works.lamps", "1");
            CityClock.SkipTo(22f);
            // v10 (12/04): two costs, timed apart. Coming out: a jump into a district while its people get bodies (a model
            // each; the models load and are instanced on a worker, so a step makes one or two). Steady: the life step once
            // the street has its people, which is what the 1 ms budget is for. The steps run back to back here, so the
            // collector is paced between them as frames would, outside the stopwatch.
            double worst = 0, sum = 0, comeWorst = 0; int n = 0, bodies = 0; long bytes = 0;
            var all = new List<double>();
            var come = new List<double>(); int onSpot = 0;
            foreach (var kv in k.DistrictAt)
            {
                var me = kv.Value.at;
                k.LifeStep(me, 0.25f);
                for (int i = 0; i < 8; i++)
                {
                    Remiris.Core.GcPacer.Step();
                    int built = Remiris.Characters.SkinnedBody.CrowdAsyncBuilds; var sw = System.Diagnostics.Stopwatch.StartNew();
                    k.LifeStep(me, 0.25f);
                    // 12/31: without a display a body's mesh is built on this very thread (Core/Workers); in the game a worker does it, so
                    // such a step says nothing about what the player feels
                    if (Remiris.Core.Workers.Headless && Remiris.Characters.SkinnedBody.CrowdAsyncBuilds != built) onSpot++;
                    else { comeWorst = System.Math.Max(comeWorst, sw.Elapsed.TotalMilliseconds); come.Add(sw.Elapsed.TotalMilliseconds); }
                    await Frame();
                }
                for (int i = 0, was = -1; i < 40 && k.ActiveNpcs != was; i++) { was = k.ActiveNpcs; k.LifeStep(me, 0.25f); await Frames(2); }   // the street fills
                for (int i = 0; i < 8; i++)
                {
                    Remiris.Core.GcPacer.Step();
                    long b0 = System.GC.GetAllocatedBytesForCurrentThread();
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    k.LifeStep(me, 0.25f);
                    double ms = sw.Elapsed.TotalMilliseconds;
                    bytes += System.GC.GetAllocatedBytesForCurrentThread() - b0;
                    worst = System.Math.Max(worst, ms); sum += ms; n++; all.Add(ms);
                }
                bodies = System.Math.Max(bodies, k.ActiveNpcs);
            }
            double mean = n > 0 ? sum / n : 0;
            all.Sort(); double median = all.Count > 0 ? all[all.Count / 2] : 0, p90 = all.Count > 0 ? all[(int)(all.Count * 0.9)] : 0;
            come.Sort();
            double comeP95 = come.Count == 0 ? 0 : come[System.Math.Min(come.Count - 1, (int)(come.Count * 0.95))];
            GD.Print($"[aiperf] night crowd: {k.Npcs.Count} people, {k.DistrictAt.Count} districts, bodies max {bodies}/{k.NpcCap}, life step mean {mean:0.00} ms median {median:0.00} p90 {p90:0.00} worst {worst:0.00} ms, {bytes / System.Math.Max(1, n)} B a step; coming out p95 {comeP95:0.00} worst {comeWorst:0.00} ms");
            Check(n > 0 && come.Count >= 100 && bodies <= k.NpcCap && bodies >= 8 && mean <= 1.0 && worst <= 8.0 && comeP95 <= Remiris.Shared.Constants.LifeComeOutP95Ms && comeWorst <= Remiris.Shared.Constants.LifeComeOutWorstMs, "aiperf the busiest night in the city (lit lanes) keeps to the 16 bodies and the townsfolk's life step stays cheap in every district, and people coming out never stall it",
                $"people={k.Npcs.Count} districts={k.DistrictAt.Count} bodies={bodies} mean={mean:0.00}ms worst={worst:0.00}ms comingOut p95={comeP95:0.00}ms worst={comeWorst:0.00}ms steps={come.Count} built here={onSpot}", "aiperf");
        }
        finally
        {
            lv.QueueFree();
            Remiris.Core.StoryFlags.Load(saved);
            await Frames(3);
        }
    }
}
