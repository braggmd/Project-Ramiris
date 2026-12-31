using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    /// <summary>12/31: every other labyrinth from its door to its Keeper on the player's own feet. BodyPath finds the way in the level as
    /// it stands, StepWalker walks it with the player's buttons, and each room's own answer is given from where the player stands
    /// (casts are handed to the pieces, as in the Draw walk). --lab=pyre,volt picks some; --lab-trace prints each leg.</summary>
    async Task LabWalkTests()
    {
        var pick = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--lab="))?["--lab=".Length..].Split(',');
        foreach (var id in new[] { "pyre", "hoarfrost", "volt", "aqua", "thrum", "dawnlight" }) if (pick == null || pick.Contains(id)) await LabWalk(id);
    }

    async Task LabWalk(string id)
    {
        var flags = StoryFlags.All.ToList(); var home = P.GlobalPosition; bool trace = OS.GetCmdlineUserArgs().Contains("--lab-trace");
        StoryFlags.ClearPrefix("power."); StoryFlags.ClearPrefix("labyrinth." + id); StoryFlags.ClearPrefix("hoar_");
        bool talks = LevelBeats.Enabled; LevelBeats.Enabled = false; bool gating = Remiris.Story.Labyrinths.Gating; Remiris.Story.Labyrinths.Gating = true; PyreKit.Register();
        var lv = Blockout.Build(_main, id, new Vector3(5200f, 400f, 5200f), P, spawnFoes: false); await Frames(6);
        string at = ""; int respawns = lv.Respawns; var legs = new List<string>();
        P.TeleportTo(lv.Entry(lv.Data.Rooms[0].Id), Mathf.Pi); P.ClearCrouch(); await Frames(6);
        BlockoutData.Room R(string room) => lv.Data.AllRooms.First(r => r.Id == room);
        Vector3 W(string room, float x, float y, float z) => lv.World(R(room), new Vector3(x, y, z));
        string Here() => $"at={lv.ToLocal(P.GlobalPosition).Snapped(0.1f)}";
        async Task<bool> Go(string name, Vector3 to, bool leaps = false)
        {
            for (int tries = 0; tries < (leaps ? 12 : 3); tries++)
            {
                var path = BodyPath.Find(lv, P.GlobalPosition, to, GetTree().GetNodesInGroup("enemy").OfType<CollisionObject3D>().Select(e => e.GetRid()).Append(P.GetRid()), leaps: leaps);
                if (!path.Found) { at = $"{name}: no way {Here()} to={lv.ToLocal(to).Snapped(0.1f)} nearest={lv.ToLocal(path.Nearest).Snapped(0.1f)} looked={path.Looked} {path.Why(to)}"; if (trace) GD.Print("[lab] " + at); return false; }
                if (path.Shifted > 0) GD.Print($"[lab] {id} {name}: found from half a cell over ({path.Shifted}) {Here()}"); var w = new StepWalker(path.Steps) { High = 0.5f }; bool ok = true;
                for (int i = 0; i < 60 * 240 && ok && !w.Done; i++) { ok = w.Tick(P, 1f / 60f); await Frames(1); if (trace && w.Stuck > 1.5f && i % 90 == 0) GD.Print($"[lab]   slow: {w.Where(P)} {Here()} v={P.Velocity.Snapped(0.1f)} floor={P.IsOnFloor()} hang={P.Traverse.Now} hits={string.Join(" ", Enumerable.Range(0, P.GetSlideCollisionCount()).Select(c => P.GetSlideCollision(c)).Select(c => (c.GetCollider() as Node)?.Name + " " + c.GetNormal().Snapped(0.1f)))} {(lv.Kit is DawnKit dk ? $"band={dk.BandX:0} push={dk.Push.Snapped(0.1f)}" : "")}"); }
                w.Release(); at = $"{name}: {w.Where(P)} {Here()}"; if (trace) GD.Print($"[lab] {id} {at} steps={path.Steps.Count} looked={path.Looked} seconds={w.Seconds:0}");
                if (ok && w.Done) { legs.Add(name); return true; }
                if (w.At > 0)
                {   // 12/31: stopped against the edge of a slope (Dawnlight's fifth room): back the way it came for a moment, as a person would, then look again
                    var back = new StepWalker(Enumerable.Range(1, 3).Select(n => w.At - n).Where(n => n >= 0).Select(n => (path.Steps[n].At, ""))) { High = 0.5f };
                    for (int i = 0; i < 60 * 3 && !back.Done && back.Tick(P, 1f / 60f); i++) await Frames(1);
                    back.Release();
                }
            }
            return false;
        }
        async Task<bool> Until(string name, int frames, System.Func<bool> done) { for (int i = 0; i < frames && !done(); i++) await Frames(1); at = $"{name} {Here()}"; if (trace) GD.Print($"[lab] {id} {at} {done()}"); return done(); }
        async Task Press(string action, int frames) { Input.ActionPress(action); await Frames(frames); Input.ActionRelease(action); await Frames(4); }

        var kp = lv.KeeperSpot.pos;
        bool all = id switch
        {
            "pyre" => await Pyre(), "hoarfrost" => await Hoar(), "volt" => await Volt(), "aqua" => await Aqua(), "thrum" => await Thrum(), _ => await Dawn(),
        };
        var gap = P.GlobalPosition - kp; bool keeper = (gap with { Y = 0f }).Length() <= 14f && Mathf.Abs(gap.Y) < 6f;
        Check(all && keeper && lv.Respawns == respawns, $"labwalk {id}: a body walks the labyrinth from its door to its Keeper with its own buttons, through every room", $"all={all} keeper={keeper} respawns={lv.Respawns - respawns} legs={legs.Count} last=\"{at}\"", "labwalk");
        LevelBeats.Enabled = talks; Remiris.Story.Labyrinths.Gating = gating; lv.QueueFree(); await Frames(3); P.ClearCrouch(); P.TeleportTo(home, 0f); foreach (var f in StoryFlags.All.ToList()) StoryFlags.Clear(f); foreach (var f in flags) StoryFlags.Set(f); await Frames(3);

        async Task<bool> Keeper() { var to = kp + ((P.GlobalPosition - kp) with { Y = 0f }).Normalized() * 11f; return await Go("the Keeper", to with { Y = kp.Y }); }

        async Task<bool> Pyre()
        {
            var k = (PyreKit)lv.Kit;
            if (!await Go("r1 lamp", W("pyre_r1", 0f, -10f, 20.8f))) return false;
            await Press(InputActions.Use, 6); if (!k.SourceTaken) { at = "r1: the flame is not in reach " + Here(); return false; }
            foreach (var l in k.Lamps.Where(l => l.Room == "pyre_r1")) l.Host.Apply(StatusIds.Heated);
            await Frames(10); if (!await Go("r2", W("pyre_r2", 0f, 0f, 6f))) return false;
            k.Fuels.First(f => f.Id == "r2_rootsA").Host.Apply(StatusIds.Heated);
            if (!await Until("r2 roots", 900, () => k.Fuels.First(f => f.Id == "r2_rootsA").Burnt) || !await Go("r3", W("pyre_r3", -6f, 0f, 3f))) return false;
            k.Lamps.First(l => l.Id == "r3_niche_W").Host.Apply(StatusIds.Heated);
            if (!await Until("r3 line", 900, () => k.Wicks.All(w => w.Lit)) || !await Go("r4", W("pyre_r4", 0f, 0f, 6f))) return false;
            foreach (var l in new[] { "r4_a1", "r4_b1", "r4_c1" }) k.Lamps.First(x => x.Id == l).Host.Apply(StatusIds.Heated);
            await Frames(20);
            if (!await Go("r5", W("pyre_r5", 1f, 0f, 3f)) || !await Go("r5 end", W("pyre_r5", 0f, lv.ExitY("pyre_r5"), 28.5f)) || !await Go("r6", W("pyre_r6", 0f, 0f, 3f))) return false;
            var foot = P.GlobalPosition; if (!await Go("r6 top by the ledges", W("pyre_r6", 0f, 12f, 8.7f), true)) return false;
            P.TeleportTo(foot, 0f); k.BlowStore(); await Frames(10); if (!await Go("r6 top by the rubble", W("pyre_r6", 0f, 12f, 8.7f))) return false;   // and the quick way, for whoever burned the store
            return await Keeper();
        }
        async Task<bool> Hoar()
        {
            var k = (HoarfrostKit)lv.Kit;
            void Chill(HoarfrostKit.Lip l) => l.Host.Apply(StatusIds.Chilled);
            async Task<bool> Cross(string room, params Vector3[] to)
            {   // a cast at each lip as the player reaches it, and on over the ice
                var r = R(room); var w = new StepWalker(to.Select(q => (W(room, q.X, q.Y, q.Z), ""))); bool ok = true;
                for (int i = 0; i < 60 * 40 && ok && !w.Done; i++)
                {
                    foreach (var l in k.Lips.Where(l => l.Room == r && !l.Grown && ((lv.ToGlobal(l.At) - P.GlobalPosition) with { Y = 0f }).Length() < 2.6f).ToList()) Chill(l);
                    ok = w.Tick(P, 1f / 60f); await Frames(1);
                }
                w.Release(); at = $"{room} ice: {w.Where(P)} {Here()} falls={lv.Respawns - respawns}"; if (trace) GD.Print($"[lab] {id} {at}"); return ok && w.Done;
            }
            if (!await Go("guide", W("hoar_guide", 1f, 0f, 7.5f))) return false;
            foreach (var h in lv.FindChildren("*", "", true, false).OfType<Breakable>().Where(b => b.DistanceTo(P.GlobalPosition) < 6f)) h.Break();
            await Frames(10);
            if (!await Go("r1", W("hoar_r1", 0f, 0f, 8f)) || !await Cross("hoar_r1", new Vector3(0f, 0f, 15f)) || !await Go("r2", W("hoar_r2", 0f, 0f, 4.8f)) || !await Cross("hoar_r2", new(0f, 1.5f, 12f), new(1f, 1.5f, 18f), new(1f, 0f, 26f))) return false;
            if (!await Go("r3", W("hoar_r3", 0f, 0f, 8.6f)) || !await Cross("hoar_r3", new Vector3(0f, 0f, 14.5f))) return false;
            var door = lv.Doors.Values.First(d => d.Kind == "door_frozen"); var heat = door.Body.FindChildren("*", "", true, false).OfType<StatusHost>().First();
            if (!await Go("r3 door", W("hoar_r3", 0f, 0f, 18f))) return false;
            if (!await Until("r3 thaw", 600, () => { heat.Apply(StatusIds.Heated); return door.Open; })) return false;
            if (!await Go("r4", W("hoar_r4", 0f, 0f, 18f))) return false;
            lv.SetState("r4_plate.on"); await Frames(10);
            if (!await Go("r5", W("hoar_r5", 0f, 0f, 3f)) || !await Go("r5 grate", W("hoar_r5", 0f, 0f, 33f))) return false;
            foreach (var h in lv.FindChildren("*", "", true, false).OfType<Breakable>().Where(b => b.DistanceTo(P.GlobalPosition) < 6f)) h.Break();
            await Frames(10); if (!await Go("r6 lip", W("hoar_r6", 0f, 0f, 1.6f))) return false;
            foreach (var v in k.Veins)
            {
                v.Host.Apply(StatusIds.Chilled); await Frames(3); var spot = v.Body.GlobalPosition + Vector3.Up * 0.15f;
                var w = new StepWalker(new[] { (spot, "leap") }); bool ok = true; for (int i = 0; i < 60 * 12 && ok && !w.Done; i++) { ok = w.Tick(P, 1f / 60f); if (i % 200 == 199) v.Host.Apply(StatusIds.Chilled); await Frames(1); }
                w.Release(); at = $"r6 vein {k.Veins.IndexOf(v)}: {w.Where(P)} {Here()}"; if (trace) GD.Print($"[lab] {id} {at}"); if (!ok || !w.Done) return false;
            }
            return k.ShaftMisses == 0 && await Keeper();
        }
        async Task<bool> Volt()
        {
            var k = (VoltKit)lv.Kit;
            if (!await Go("r1 pylon", W("volt_r1", 0f, 0f, -1.8f)) || !await Until("r1 source", 60, () => StoryFlags.Has("power.volt"))) return false;
            k.Hit(Polarity.Electrostatic, W("volt_r1", 0f, 0f, 0f));
            if (!await Go("r1 arch", W("volt_r1", 0f, 0f, 13.5f)) || !await Go("r2 break", W("volt_r2", -10f, 0f, 0f))) return false;
            k.Hit(Polarity.Electrostatic, P.GlobalPosition); if (!await Until("r2 wire", 240, () => k.WireLive) || !await Go("r2 bridge", W("volt_r2", 0f, 0f, 20f))) return false;
            if (!await Go("r3 plaque", W("volt_r3", -15f, 0f, -6f))) return false;
            foreach (int s in k.Order) { var sw = k.Pieces.First(p => p.Id == $"v3_switch_{s}").At; if (!await Go($"r3 switch {s}", sw + lv.GlobalBasis * new Vector3(0f, 0f, -1.2f))) return false; k.Hit(Polarity.Electrostatic, sw); }
            if (!await Go("r4", W("volt_r4", 0f, 0f, 0f)) || !await Go("r5", W("volt_r5", 0f, 0f, -20f))) return false;
            for (int i = 0; i < 3; i++) if (!await Go($"r5 switch {i}", k.Pieces.First(p => p.Id == $"v5_switch_{i}").At + new Vector3(1.2f, 0f, 0f))) return false; else k.ChargeRidge(i, true);
            foreach (var b in k.Pieces.Where(p => p.Kind == "circuit_break").ToList()) { if (!await Go("r6 " + b.Id, b.At)) return false; int n = k.CircuitAt; if (!await Until("r6 hold", 400, () => { k.Hit(Polarity.Electrostatic, b.At); return k.CircuitAt > n; })) return false; }
            return !k.FenceUp && await Keeper();
        }
        async Task<bool> Aqua()
        {
            var k = (AquaKit)lv.Kit;
            if (!await Go("r1 pool", W("aqua_r1", 0f, 0f, -2f)) || !await Go("r1 crab", W("aqua_r1", 0f, 0f, 0f)) || !await Until("r1 source", 60, () => StoryFlags.Has("power.aqua"))) return false;
            k.Hit(Polarity.Aqua, P.GlobalPosition); await Frames(5);
            if (!await Go("r2 hall", W("aqua_r2", -10f, 0f, 0f))) return false;
            k.Pump(); if (!await Go("r2 lever", W("aqua_r2", -8.6f, 0f, 6f))) return false; await Press(InputActions.Use, 6); k.Pump(); await Until("r2 water", 400, () => k.LiftY > 5.8f); if (k.Halls != AquaKit.HallStep.Raised) { at = "r2 lever " + Here(); return false; }
            if (!await Go("r3 face", W("aqua_r3", 0f, 0f, -2f))) return false;
            foreach (var s in lv.Chemistry.Sensors.Where(s => s.Id.StartsWith("a3_basin"))) s.On = true;
            for (int i = 0; i < 12; i++) k.Hit(Polarity.Aqua, W("aqua_r3", 0f, 0f, 0f)); await Frames(5);
            if (!await Go("r3 through", W("aqua_r3", 0f, 0f, 2.5f)) || !await Go("r4 mouth", W("aqua_r4", 0f, 0f, -30f))) return false;
            for (int i = 0; i < k.Segments.Count; i++) k.Segments[i] = 1f; await Frames(4);
            if (!await Go("r4 far end", W("aqua_r4", 0f, 0f, 31f)) || !await Go("r5", W("aqua_r5", 0f, 0f, 2f))) return false;
            await Frames(10); for (int i = 0; i < 5; i++) k.Settle(i, false); await Frames(10);
            if (!await Go("r5 door", W("aqua_r5", 0f, 0f, 22f)) || !await Go("r6", W("aqua_r6", 0f, 0f, -8f))) return false;
            k.Hit(Polarity.Aqua, W("aqua_r6", 0f, 0f, 0f)); k.Hit(Polarity.Kinetic, W("aqua_r6", 0f, 0f, 0f)); await Frames(4);
            return await Go("r6 through the wave", W("aqua_r6", 0f, 0f, 8f)) && await Keeper();
        }
        async Task<bool> Thrum()
        {
            var k = (ThrumKit)lv.Kit;
            // the ring: a pulse shows the gaps for six seconds. Go as near as the closed wood lets a body, pulse there, and through
            async Task<bool> Ring(string name, float z)
            {
                var to = W("thrum_r2", 0f, 0f, z); int gap = Enumerable.Range(0, LevelTuning.TreeRing).First(i => i % (LevelTuning.TreeRing / LevelTuning.TreeGaps) == k.OpenGap && (Mathf.Cos(i * Mathf.Tau / LevelTuning.TreeRing) > 0.4f) == (z > 0f));
                float a = gap * Mathf.Tau / LevelTuning.TreeRing, near = z > 0f ? 27f : 33f, past = z > 0f ? 33f : 27f; Vector3 By(float r) => W("thrum_r2", Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r);
                if (!await Go(name + " at the gap", By(near))) return false; if (k.OpenGap != gap % (LevelTuning.TreeRing / LevelTuning.TreeGaps)) return await Ring(name, z);
                k.Hit(Polarity.Resonant, W("thrum_r2", 0f, 0f, 0f)); await Frames(4); return await Go(name + " through", By(past)) && await Go(name, to);
            }
            if (!await Go("r1 tree", W("thrum_r1", -1.9f, 0f, -1.9f) + Vector3.Zero)) return false;
            await Press(InputActions.HandRight, 300); if (!StoryFlags.Has("power.thrum")) { at = $"r1 hum={k.Hum:0.0} {Here()}"; return false; }
            if (!await Ring("r2 middle", 0f) || !await Ring("r2 out", 36f) || !await Go("r3 door", W("thrum_r3", 0f, 0f, -1.6f))) return false;
            await Press(InputActions.Use, 6); if (!await Go("r3 through", W("thrum_r3", 0f, 0f, 2f)) || !await Go("r4 wall", W("thrum_r4", 0f, 0f, 7.5f))) return false;
            k.Hit(Polarity.Resonant, W("thrum_r4", 0f, 0f, 10f)); k.Hit(Polarity.Thermal, W("thrum_r4", 0f, 0f, 10f)); await Frames(4);
            if (!await Go("r4 through", W("thrum_r4", 0f, 0f, 13f)) || !await Go("r5 door", W("thrum_r5", 0f, 0f, -1.6f))) return false;
            k.Hit(Polarity.Thermal, W("thrum_r5", 0f, 0f, 0f)); await Frames(4);
            if (!await Go("r5 through", W("thrum_r5", 0f, 0f, 2f)) || !await Go("r6 door", W("thrum_r6", 0f, 0f, -1.6f))) return false;
            await Press(InputActions.Use, 6); bool ok = await Go("r6 through", W("thrum_r6", 0f, 0f, 2f)) && await Keeper(); P.Health.SetCurrent(9999f); return ok;
        }
        async Task<bool> Dawn()
        {
            var k = (DawnKit)lv.Kit;
            if (!await Go("r1 edge", W("dawn_r1", 0f, 0f, -41f))) return false;
            if (!await Until("r1 the band", 60 * 100, () => Mathf.Abs(k.BandX) < 1.5f)) return false;
            if (!await Go("r1 across", W("dawn_r1", -6f, 0f, 38f)) || !await Go("r2", W("dawn_r2", LevelTuning.WaitLightSpot.X, 0f, LevelTuning.WaitLightSpot.Z))) return false;
            if (!await Until("r2 the wait", 60 * 100, () => lv.Doors["d2_door"].Open) || !await Go("r2 door", W("dawn_r2", 0f, 0f, 13.5f)) || !await Go("r3 hand", W("dawn_r3", 0f, 0f, 8.2f))) return false;
            if (!await Until("r3 the light", 60, () => StoryFlags.Has("power.dawnlight"))) return false;
            var r4 = R("dawn_r4"); if (!await Go("r4 edge", W("dawn_r4", 0f, 0f, -29f))) return false;
            for (float z = -26f; z <= 28f; z += 3f) { k.Hit(Polarity.Luminous, W("dawn_r4", 0f, 0f, z)); if (!await Go($"r4 {z:0}", W("dawn_r4", 0f, 0f, z))) return false; }
            if (!await Go("r5", W("dawn_r5", 0f, 0f, 0f)) || !await Go("r6", W("dawn_r6", 0f, 0f, 6f)) || !await Until("r6 the light waits", 60 * 100, () => lv.States.Contains("d6_edge.open"))) return false;
            return await Keeper();
        }
    }
}
