using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>12/30: the fights on the roads to the labyrinths (Campaign.RoadFights, Story/ArenasRoad.cs) and the archive's
/// shelves (Story/ShelfWatch.cs). Tag: roads.</summary>
public partial class CoreLoopTest
{
    async Task RoadTests()
    {
        ReleaseAll();
        P.Health.SetCurrent(P.Health.MaxHealth); P.Health.GodMode = true;
        Encounters.Reset();
        bool lift = Remiris.Debugging.TestRoom.Live is { } room && IsInstanceValid(room) && room.IsPhysicsProcessing();
        if (lift) Remiris.Debugging.TestRoom.Live.SetPhysicsProcess(false);   // the room pulls a player outside it back to its pad
        EncounterStage st = null;
        async Task Done()
        {
            if (st != null && IsInstanceValid(st)) { foreach (var e in st.Spawned) if (IsInstanceValid(e)) e.QueueFree(); st.QueueFree(); }
            st = null; await Frames(3); P.Health.SetCurrent(P.Health.MaxHealth);
        }
        try
        {
            // ---- no fight written for a labyrinth's road is left out of the story again
            var written = Encounters.Ids().Select(Encounters.Get).Where(d => d != null && d.Quest.StartsWith("q_lab_")).ToList();
            var left = written.Where(d => !Campaign.RoadFights.TryGetValue(d.Quest["q_lab_".Length..], out var r) || r.Fight != d.Id).Select(d => d.Id).ToList();
            Check(written.Count >= 5 && left.Count == 0, "roads every fight written for a labyrinth's quest has a road it is played on", $"written={written.Count} left={string.Join(",", left)}", "roads");

            // ---- each place: a floor under the arrival, the camp and the way past, and nothing solid on the walk between
            foreach (var (lab, r) in Campaign.RoadFights.Select(k => (k.Key, (Place: k.Value.Place, Near: k.Value.Near))).Concat(Campaign.FightRooms.Select(k => (k.Key, (Place: k.Value, Near: 0f)))))
            {
                var a = Arena.Get(_main, r.Place);
                await Frames(8);
                var space = P.GetWorld3D().DirectSpaceState;
                bool Floor(Vector3 at) => space.IntersectRay(PhysicsRayQueryParameters3D.Create(at + Vector3.Up * 2f, at + Vector3.Down * 2f)) is { Count: > 0 } hit && Mathf.Abs(((Vector3)hit["position"]).Y - a.GlobalPosition.Y) < 0.1f;
                bool Clear(Vector3 from, Vector3 to) => space.IntersectRay(PhysicsRayQueryParameters3D.Create(from + Vector3.Up, to + Vector3.Up)).Count == 0;
                var camp = a.W(a.Camp ?? Vector3.Zero); var spawn = a.W(a.Spawn); var past = a.W(a.Past ?? a.Goal);
                bool ring = Enumerable.Range(0, 8).All(i => Floor(camp + new Vector3(Mathf.Sin(i * Mathf.Tau / 8f), 0f, Mathf.Cos(i * Mathf.Tau / 8f)) * Constants.EncounterSpawnRadius));
                float walk = new Vector2(camp.X - spawn.X, camp.Z - spawn.Z).Length();
                Check(a.Camp != null && Floor(spawn) && Floor(camp) && Floor(past) && ring && Clear(spawn, camp) && Clear(camp, past) && walk > Constants.WatchDistanceMin && walk < 50f && walk > r.Near,
                    $"roads {r.Place}: floor under the arrival, the fight and the way past, and a clear walk between them",
                    $"walk={walk:0} floors={Floor(spawn)}/{Floor(camp)}/{Floor(past)}/{ring} clear={Clear(spawn, camp)}/{Clear(camp, past)}", "roads");
                if (lab != "pyre") { a.QueueFree(); await Frames(2); }
            }

            // ---- the berry slope: the bear keeps to its berries, the pack has not seen the player, the fight is won round the bear
            {
                var a = Arena.Get(_main, "berry_slope");
                await Place(a.W(a.Spawn), 0f, 6);
                var d = Encounters.Get("enc_1_07");
                bool watch = StoryAwareness.Watches(d) && StoryAwareness.CanSlip(d);
                st = EncounterStage.BeginWatch(_main, d, a.W(a.Camp.Value), P, a.W(a.Past.Value));
                await Frames(20);
                var bear = st.Spawned.FirstOrDefault(e => e.Def.Id == "wl_bear"); var pack = st.Spawned.Where(e => e != bear).ToList();
                bool calm = bear != null && !bear.Aggro && bear.HasMeta(EncounterStage.OwnMeta) && !st.Hot;
                P.TeleportTo(bear.GlobalPosition + new Vector3(-9f, 0.2f, 4f), 0f);
                await Frames(20);
                bool roused = bear.Aggro;
                for (int i = 0; i < 20 && !st.Ended; i++)
                {
                    foreach (var e in st.Spawned.Where(e => e != bear && IsInstanceValid(e) && !e.Health.IsDead).ToList()) e.Health.Damage(99999f, P);
                    await Frame();
                }
                Check(watch && calm && roused && pack.Count == 5 && st.Spawned.Count == 10 && st.Outcome == "won" && !bear.Health.IsDead,
                    "roads enc_1_07: the bear leaves a player alone who keeps away, turns on one who comes close, and the cellar mouth is won with it still standing",
                    $"watch={watch} calm={calm} roused={roused} pack={pack.Count} outcome={st.Outcome} bear={(bear.Health.IsDead ? "dead" : "up")}", "roads");
                await Done(); a.QueueFree(); await Frames(2);
            }

            var home = new Vector3(30f, 0.05f, -55f);
            await Place(home, 0f, 8);
            // ---- wolves that have had enough and run are beaten: nobody has to chase the last one
            {
                st = EncounterStage.Begin(_main, "enc_1_10", home + new Vector3(0f, 0f, -4f), P);
                await Frames(4);
                for (int k = 0; k < 40 && !st.Ended; k++)
                {
                    foreach (var e in st.Spawned.Where(e => IsInstanceValid(e) && !e.Health.IsDead && !e.BrokeOff).ToList()) { e.Provoke(); e.Health.SetCurrent(e.Health.MaxHealth * 0.1f); }
                    await Frames(3);
                }
                int ran = st.Spawned.Count(e => IsInstanceValid(e) && !e.Health.IsDead && e.BrokeOff);
                Check(st.Outcome == "won" && ran > 0 && st.Spawned.Count == 11, "roads enc_1_10: wolves that break off and run count as beaten", $"outcome={st.Outcome} ran={ran} of {st.Spawned.Count}", "roads");
                await Done();
            }

            // ---- the archive: a torch, a blow that ends it, a shelf that burns and is beaten out, and the fight lost with the last shelf
            {
                var hall = Arena.Get(_main, Campaign.FightRooms["enc_3_09"]); await Frames(12);
                var at = hall.W(hall.Camp.Value);
                P.TeleportTo(at + new Vector3(0f, 0.1f, 0f), 0f); await Frames(4);
                st = EncounterStage.Begin(_main, "enc_3_09", at, P);
                await Frames(4);
                var w = st.Shelves;
                bool four = w != null && w.Shelves.Count == 4 && w.Standing == 4 && w.Shelves.All(s => s.Books != null);
                foreach (var e in st.Spawned) e.BlowScale = 0f;
                for (int i = 0; i < 900 && w != null && w.Bearer == null; i++) await Frame();
                var first = w?.Bearer; bool ran = first?.Errand != null;
                first?.Health.Damage(1f, P); await Frames(2);
                bool dropped = w != null && w.Bearer == null && w.Dropped == 1 && w.Lit == 0;
                for (int i = 0; i < 2400 && w != null && w.Lit == 0; i++) await Frame();
                var lit = w?.Shelves.FirstOrDefault(s => s.B.Burning);
                if (lit != null) { P.TeleportTo(lit.B.Center with { Y = at.Y + 0.1f } + new Vector3(Mathf.Sign(at.X - lit.B.Center.X) * 1.3f, 0f, 0f), 0f); w.DebugUse = true; }
                for (int i = 0; i < 200 && w != null && w.PutOut == 0; i++) await Frame();
                await Frames(90);
                bool saved = w != null && w.PutOut >= 1 && w.Standing == 4 && lit != null && !lit.B.Burning;
                Check(four && ran && dropped && saved, "roads enc_3_09: a cultist runs a torch to a shelf, a blow makes him drop it, a lit shelf can be beaten out by hand and stays out",
                    $"four={four} ran={ran} dropped={dropped} lit={w?.Lit} out={w?.PutOut} standing={w?.Standing} bearer={(w?.Bearer == null ? "none" : $"{w.Bearer.State} {w.Bearer.GlobalPosition - at}")} up={st.Spawned.Count(e => IsInstanceValid(e) && !e.Health.IsDead)} ended={st.Ended} player={P.GlobalPosition - at} dead={P.Health.IsDead}", "roads");
                w.DebugUse = false;
                foreach (var s in w.Shelves.Take(3)) s.B.Damage(9999f);
                await Frames(3); bool on = !st.Ended && w.Standing == 1;
                w.Shelves[3].B.Damage(9999f); await Frames(3);
                Check(on && st.Outcome == "lost" && Campaign.ShelfPages(4) == 2 && Campaign.ShelfPages(3) == 1 && Campaign.ShelfPages(1) == 0,
                    "roads enc_3_09: the fight goes on while one shelf stands and is lost with the last; four shelves pay two pages, two or three pay one", $"on={on} outcome={st.Outcome}", "roads");
                foreach (var c in GetTree().Root.FindChildren("*", "", true, false).OfType<Remiris.Levels.EncounterChemistry>()) c.QueueFree();
                await Done(); hall.QueueFree(); Remiris.World.ElementWorld.Reset();
            }
        }
        finally
        {
            if (lift && Remiris.Debugging.TestRoom.Live is { } back && IsInstanceValid(back)) back.SetPhysicsProcess(true);
            P.Health.GodMode = false; Encounters.Reset();
        }
    }
}
