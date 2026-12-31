using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Levels;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.Tests;

/// <summary>12/29, the two-hour slice: break-ins (data/world/break_ins.json, Levels/BreakIn.cs). Tag: breakin.</summary>
public partial class CoreLoopTest
{
    /// <summary>Builds a Fire cast on the page's own call and puts Fire in the casting hand.</summary>
    void BuiltCastInHand(string shape, string twist)
    {
        Casts.Build("pyre", shape, twist);
        P.Caster.Assign(Remiris.Shared.Polarity.Thermal, Remiris.Field.Hand.Right, true);
        P.Energy.DebugRefill();
    }

    async Task BreakInTests()
    {
        ReleaseAll();
        var ids = BreakIn.All.Select(d => d.Id).ToList();
        Check(ids.Contains("guardhouse") && ids.Contains("soup_hall") && ids.Contains("vein_warehouse") && ids.Contains("vein_tally") && BreakIn.All.All(d => d.Ways.Count >= 3 && d.Foes.Count >= 3 && d.Ways.All(w => w.Walk.Count > 2)),
            "breakin the guardhouse, the soup hall, the Veinworks warehouse and the tally house load, each with three ways in and people inside", string.Join(",", ids), "breakin");
        {   // the soup hall behind them opens the way to Tallow Lane, and one house brought home closes that quest
            var kept = StoryFlags.All.ToList(); string act = QuestLog.Act; const string Q = "q_tallow_lane", B = "tallow_lane";
            if (!QuestLog.Loaded) QuestLog.Load(new List<string>());
            StoryFlags.Clear(); QuestLog.Act = "1"; CityWorks.Install();
            var seen = new List<string>();
            void Look() { QuestLog.Refresh(); seen.Add(QuestLog.State(Q) == "active" ? QuestLog.Current(Q)?.Id ?? "" : QuestLog.State(Q)); }
            Look();
            StoryFlags.Set("breakin.soup_hall.done"); Look();
            CityWorks.ClearPlot(B, "s1"); Look();
            CityWorks.Find(B, "dov"); Look();
            CityWorks.Settle(B, "s1", "dov", out _); Look();
            CityWorks.Dawn(); Look();
            var pin = WorldMap.Resolve(QuestLog.All[Q].Where);
            QuestLog.Act = act; StoryFlags.Load(kept);
            Check(string.Join(",", seen) == "heard,cut,find,give,home,done" && pin is { place: true, name: "Tallow Lane" },
                "breakin the soup hall leads on to Tallow Lane: its quest opens there, follows root, person, plot and dawn, and the map knows the lane", $"{string.Join(",", seen)} pin={pin?.name}", "breakin");
        }
        var floor = new CsgBox3D { Name = "BreakInFloor", Size = new Vector3(90f, 1f, 90f), UseCollision = true };
        _main.AddChild(floor);
        float x = 4000f;
        var before = StoryFlags.All.ToList(); bool known0 = Casts.AllKnown; Casts.AllKnown = true;
        // --breakin-only=id,id: some of the places, so the walks can run side by side while a plan is being drawn
        var only = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--breakin-only="))?["--breakin-only=".Length..].Split(',');
        foreach (var d in BreakIn.All.Where(d => only == null || only.Contains(d.Id)))
        {
            var c = new Vector3(x, 300f, 4000f); x += 200f;
            floor.GlobalPosition = c + Vector3.Down * 0.5f;
            var b = BreakIn.Build(_main, d, c - d.At);
            await Frames(4);
            BreakInLookTest(b);

            // a body takes every way in on its own buttons, with nobody home
            foreach (var way in d.Ways)
            {
                var first = b.W(way.Walk[0].At);
                b.Begin(P);
                foreach (var e in b.Foes) { e.Freeze_(true); e.GlobalPosition += Vector3.Up * 60f; }
                P.TeleportTo(first + Vector3.Up * 0.1f, 0f);
                await Frames(4);
                P.ClearCrouch();
                if (way.Walk.Any(s => s.Act == "cast")) BuiltCastInHand("scatter", "leap");
                var w = StepWalker.For(b, way.Id);
                bool ok = true;
                for (int i = 0; i < 60 * 60 && ok && !w.Done && !b.Reached; i++) { ok = w.Tick(P, 1f / 60f); await Frames(1); }
                w.Release();
                if (d.GoalUse) { b.DebugUse = true; b.Tick(0.016f); }
                Check(ok && b.Reached && b.WayIn == way.Id, $"breakin {d.Id}: a player walks in by the {way.Id} with their own buttons and reaches what they came for",
                    $"ok={ok} reached={b.Reached} way='{b.WayIn}' {w.Where(P)} at={b.ToLocal(P.GlobalPosition).Snapped(0.1f)} t={w.Seconds:0.0}s", "breakin");
                b.End();
                await Frames(2);
            }

            // (a house that borrows from others is walked with the others robbed; its full strength is counted further down)
            var borrowed = d.Foes.Select(f => f.Unless).Append(d.Bell?.Unless ?? "").Append(d.Pen?.Unless ?? "").Where(u => u.Length > 0).Distinct().ToList();
            foreach (var u in borrowed) StoryFlags.Set(u);
            string sqAt = WorldState.Get("squad.dust.at"); if (d.Squad.Length > 0) BreakIn.MoveSquad(d.Squad, "elsewhere");   // (the shared squad has been drawn off; tag market checks it)
            // everybody awake: a patient player who waits for backs to turn gets there by every quiet way without being seen
            // 12/31: the guardhouse stairs used to go wrong about one time in eight, by when the walk began against the guards' beats: begun
            // at three other moments, no guard gets as far as turning a head
            if (d.Id == "guardhouse")
            {
                float top = 0f; int inside = 0;
                foreach (int late in new[] { 7, 11, 22 })
                {
                    b.Begin(P); P.TeleportTo(b.W(d.Ways.First(w => w.Id == "stairs").Walk[0].At) + Vector3.Up * 0.1f, 0f); P.ClearCrouch(); await Frames(late);
                    var w = StepWalker.For(b, "stairs"); w.Sneak = true; w.Watch = b; bool ok = true;
                    for (int i = 0; i < 60 * 120 && ok && !w.Done && !b.Reached && !b.Seen; i++) { ok = w.Tick(P, 1f / 60f); await Frames(1); foreach (var e in b.Foes) if (IsInstanceValid(e)) top = Mathf.Max(top, e.Sense.Awareness); }
                    w.Release(); if (b.Reached && !b.Seen) inside++;
                    b.End(); P.ClearCrouch(); await Frames(2);
                }
                Check(inside == 3 && top < 0.3f, "breakin guardhouse: by the stairs at three other moments of the guards' beats, and nobody turns a head", $"inside={inside}/3 top={top:0.00}", "breakin");
            }
            foreach (var way in d.Ways.Where(w => w.Id != "front"))
            {
                b.Begin(P);
                P.TeleportTo(b.W(way.Walk[0].At) + Vector3.Up * 0.1f, 0f);
                P.ClearCrouch();
                await Frames(4);
                if (way.Walk.Any(s => s.Act == "cast")) BuiltCastInHand("scatter", "leap");
                var w = StepWalker.For(b, way.Id); w.Sneak = true; w.Watch = b;
                bool ok = true; string by = "";
                for (int i = 0; i < 60 * 240 && ok && !w.Done && !b.Reached && !b.Seen; i++) { ok = w.Tick(P, 1f / 60f); await Frames(1); }
                if (b.Seen) by = string.Join(";", b.Foes.Where(BreakIn.Hunts).Select(e => $"{b.Foes.IndexOf(e)}@{b.ToLocal(e.GlobalPosition).Snapped(0.1f)}"));
                w.Release();
                if (d.GoalUse) { b.DebugUse = true; b.Tick(0.016f); }
                Check(ok && b.Reached && !b.Seen, $"breakin {d.Id}: a patient player gets in by the {way.Id} and nobody ever sees them",
                    $"ok={ok} reached={b.Reached} seenBy={by} {w.Where(P)} at={b.ToLocal(P.GlobalPosition).Snapped(0.1f)} t={w.Seconds:0}s waited={w.Waited:0}s longest=[{w.LongWait}]", "breakin");
                // with someone in tow, the way out is half the job: back by the same way (nobody climbs a shaft with them)
                if (d.Captive && b.Reached && !b.Seen && StepWalker.Back(b, way.Id == "shaft" ? "channel" : way.Id) is { } home)
                {
                    b.DebugUse = false; home.Watch = b; bool walked = true;
                    for (int i = 0; i < 60 * 120 && walked && !home.Done && !b.Seen; i++) { walked = home.Tick(P, 1f / 60f); await Frames(1); }
                    if (b.Seen) by = string.Join(";", b.Foes.Where(BreakIn.Hunts).Select(e => $"{b.Foes.IndexOf(e)}@{b.ToLocal(e.GlobalPosition).Snapped(0.1f)}"));
                    home.Release();
                    Check(walked && home.Done && !b.Seen, $"breakin {d.Id}: in by the {way.Id}, a patient player gets back out with the prisoner and nobody ever sees them",
                        $"walked={walked} seenBy={by} {home.Where(P)} at={b.ToLocal(P.GlobalPosition).Snapped(0.1f)} t={home.Seconds:0}s waited={home.Waited:0}s", "breakin");
                }
                b.End(); P.ClearCrouch();
                await Frames(2);
            }

            foreach (var u in borrowed) StoryFlags.Clear(u);
            if (d.Squad.Length > 0) BreakIn.MoveSquad(d.Squad, sqAt);

            // the open door, with everybody awake: a hungry face with a bowl crosses the hall and nobody turns
            if (d.Cover != null)
            {
                var front = d.Ways.First(w => w.Id == "front");
                b.Begin(P);
                P.ClearCrouch();
                P.TeleportTo(b.W(d.Front) + Vector3.Up * 0.1f, 0f);
                await Frames(4);
                var w = StepWalker.For(b, "front");
                int table = front.Walk.FindIndex(s => s.Act == "cover");
                for (int i = 0; i < 60 * 20 && w.At <= table; i++) { if (!w.Tick(P, 1f / 60f)) break; await Frames(1); }
                w.Release();
                bool bowl = b.Covered;
                await Frames(120);
                Check(bowl && !b.Seen && b.WayIn == "front", $"breakin {d.Id}: walk in upright, take a bowl, and the hands serving in the hall think nothing of it", $"bowl={bowl} seen={b.Seen} {w.Where(P)} states={string.Join(",", b.Foes.Select(e => e.State))}", "breakin");
                P.DebugCrouch(true); await Frames(20);
                Check(!b.Covered, $"breakin {d.Id}: crouching with the bowl gives it away", $"covered={b.Covered}", "breakin");
                P.ClearCrouch(); b.End(); await Frames(2);
            }

            // a passer-by: upright and off the walls, straight past the lookout, is nobody's business
            {
                b.Begin(P);
                var look = b.Foes.First(e => e.HasMeta("spotter"));
                P.ClearCrouch();
                var beat = d.Foes.First(f => f.Spotter).Loop; var mid = (beat[0] + beat[^1]) * 0.5f;   // beside the middle of the beat
                float outBy = Remiris.Shared.Constants.BreakInPasserBy + 1.5f;
                var off = Mathf.Abs(mid.X) > d.Half.X ? new Vector3(Mathf.Sign(mid.X) * (d.Half.X + outBy), 0.1f, mid.Z) : new Vector3(mid.X, 0.1f, Mathf.Sign(mid.Z) * (d.Half.Y + outBy));
                P.TeleportTo(b.W(off), 0f);
                await Frames(150);
                bool passes = !b.Seen && look.Sense.Awareness < 0.5f;
                P.TeleportTo(b.W(mid - (off - mid).Normalized() * 1.2f + Vector3.Up * 0.1f), 0f);   // up by the wall, on the lookout's own beat
                bool noticed = false; var trail = new List<string>();
                for (int i = 0; i < 1300 && !noticed; i++) { await Frames(1); if (i % 60 == 0) trail.Add($"{b.ToLocal(look.GlobalPosition).X:0},{b.ToLocal(look.GlobalPosition).Z:0}:{look.Sense.Blocked}"); noticed = look.Sense.Awareness > 0.3f || b.Seen; }
                Check(passes && noticed, $"breakin {d.Id}: a passer-by in the street is nobody's business; the same stranger up by the wall is", $"passes={passes} noticed={noticed} aware={look.Sense.Awareness:0.00} gap={look.GlobalPosition.DistanceTo(P.GlobalPosition):0.0} state={look.State} trail={string.Join(" ", trail)} sees={look.Sense.Sees} target={look.Target != null} at={b.ToLocal(look.GlobalPosition).Snapped(0.1f)} me={b.ToLocal(P.GlobalPosition).Snapped(0.1f)}", "breakin");
                P.ClearCrouch(); b.End(); await Frames(2);
            }

            // a barrier: slow and quiet by hand, at once by blade with a noise, boards by heat
            b.Begin(P);
            foreach (var e in b.Foes) e.Freeze_(true);
            var bar = b.Barriers[0];
            P.TeleportTo(b.W(d.Ways.First(w => w.Walk.Any(s => s.Act == "open")).Walk.First(s => s.Act == "open").At) + Vector3.Up * 0.05f, 0f);
            await Frames(2);
            b.DebugUse = true; b.Tick(bar.Def.Hold * 0.5f); bool half = !bar.Open;
            b.DebugUse = true; b.Tick(bar.Def.Hold * 0.6f); bool hand = bar.Open && bar.How == "hand";
            Check(half && hand, $"breakin {d.Id}: the {bar.Def.Kind} come loose by hand if Use is held long enough", $"half={half} hand={hand}", "breakin");

            // a crystal lock: no hand or blade opens it, a plain cast lights one eye for a breath, and only the right built casts light them all
            foreach (var way in d.Ways.Where(w => w.Walk.Any(s => s.Act == "cast")))
            {
                var stand = b.W(way.Walk.First(s => s.Act == "cast").At) + Vector3.Up * 0.05f;
                var got = new List<string>();
                async Task<bool> Try(string shape, string twist, Vector3? from = null)
                {
                    b.Begin(P);
                    foreach (var e in b.Foes) { e.Freeze_(true); e.GlobalPosition += Vector3.Up * 60f; }
                    var l = b.Barriers.First(q => q.Def.Eyes.Count > 0);
                    P.TeleportTo(from ?? stand, 0f); P.ClearCrouch();
                    if (shape.Length > 0) BuiltCastInHand(shape, twist); else { BuiltCastInHand("scatter", "leap"); Foci.Equip("pyre", ""); }
                    await Frames(10);
                    int most = 0;
                    await CastAs(P, Remiris.Shared.Polarity.Thermal, b.W(l.Def.Eyes[0]));
                    for (int i = 0; i < 100 && !l.Open; i++) { await Frame(); most = Mathf.Max(most, l.Lit); }
                    got.Add($"{(shape.Length > 0 ? shape + "/" + twist : "plain")}={(l.Open ? "open" : most.ToString())}");
                    bool open = l.Open;
                    if (twist == "echo") await Frames(70);   // its echo must not light the next try's eyes
                    return open;
                }
                bool plain = await Try("", ""); string first = got[0];
                bool leap = await Try("scatter", "leap"), leapLance = await Try("lance", "leap");
                // the warehouse's three in a row fall to a fan alone; the tally house's pair to one line through the slit
                bool other = b.Barriers.First(q => q.Def.Eyes.Count > 0).Def.Eyes.Count == 3 ? await Try("scatter", "echo") && !await Try("lance", "drink")
                    : await Try("lance", "drink", b.W(new Vector3(18.4f, 0.05f, -3.1f))) && !await Try("scatter", "echo");
                var shut = b.Barriers.First(q => q.Def.Eyes.Count > 0);
                b.Begin(P); foreach (var e in b.Foes) e.Freeze_(true);
                shut = b.Barriers.First(q => q.Def.Eyes.Count > 0);
                P.TeleportTo(b.W(shut.Def.At with { Y = 0.05f } + (stand - b.W(shut.Def.At)).Normalized().Rotated(Vector3.Up, -b.GlobalRotation.Y) * 1.3f), 0f);
                await Frames(2);
                for (int i = 0; i < 6; i++) { b.DebugUse = true; b.Tick(1f); }
                bool byHand = shut.Open;
                Check(!plain && first.EndsWith("=1") && leap && leapLance && other && !byHand,
                    $"breakin {d.Id}: the crystal lock keeps out hands and a plain cast (one eye), and opens to a cast the player built", $"hand={byHand} {string.Join(" ", got)}", "breakin");
                b.End();
                b.Begin(P); foreach (var e in b.Foes) e.Freeze_(true);
            }

            // somebody hunting the player close by: what they came for stays on its shelf
            if (d.GoalUse)
            {
                P.TeleportTo(b.W(d.Goal) + Vector3.Up * 0.05f, 0f);
                await Frames(2);
                b.DebugUse = false;
                b.Foes[0].GlobalPosition = b.W(d.Goal + new Vector3(3f, 0.05f, 0f));
                b.Foes[0].DebugForceWindup();
                b.DebugUse = true; b.Tick(0.016f);
                bool stopped = !b.Reached && b.Seen && b.Hunted;
                b.Foes[0].DebugGoTo(b.W(d.Front));
                b.DebugUse = true; b.Tick(0.016f);
                Check(stopped && b.Reached, $"breakin {d.Id}: it cannot be taken with a hunter close by, and can once they are off the trail", $"stopped={stopped} after={b.Reached}", "breakin");
            }
            b.End();
            b.QueueFree();
            await Frames(3);
        }
        floor.QueueFree();
        StoryFlags.Load(before); Casts.AllKnown = known0; P.Energy.DebugRefill();

        // the slice's puzzle rule: anything that ought to work does. Fire held on the wax seals opens the cold lamps' door
        PyreKit.Register();
        var pyre = Blockout.Build(_main, "pyre", new Vector3(4000f, 340f, 5000f), null, spawnFoes: false);
        await Frames(4);
        var pk = pyre.Kit as PyreKit;
        pk.SetPhysicsProcess(false);
        var door = pyre.Doors["r4_seals"];
        var wax = door.Body?.FindChild("StatusHost", true, false) as Remiris.World.StatusHost;
        void Melt(float t) { for (float i = 0f; i < t; i += 0.25f) { wax?.Apply(Remiris.World.StatusIds.Heated); pk.Step(0.25f); } }
        Melt(PyreTuning.SealMeltSeconds * 0.5f); bool holds = wax != null && !door.Open && pk.SealHeat > 0f;
        Melt(PyreTuning.SealMeltSeconds); bool melts = door.Open && pk.SealsMelted && pk.Lamps.Where(l => l.Cage.Length > 0).All(l => !l.Lit);
        Check(holds && melts, "breakin Pyre: heat held on the wax seals melts the cold lamps' door open without a lamp lit (counting them still works)", $"wax={wax != null} holds={holds} melts={melts} heat={pk.SealHeat:0.0}", "breakin");
        pyre.QueueFree();

        // the slice route loads clean, and people speak to how each break-in went
        var errs = new List<string>();
        var route = Remiris.Story.QuestData.LoadRoute(Remiris.Story.Campaign.SliceRingRoute, errs, null);
        bool talksOk = true; var said = new List<string>();
        foreach (var (talk, node, place) in new[] { ("ch1_writ", "vale", "guardhouse"), ("ch4_flame_verdict", "book", "soup_hall"), ("ch2_tally_ida", "ida", "vein_tally") })
        {
            StoryFlags.Clear();
            var n = Remiris.Story.Dialogue.Load(talk, errs).Nodes[node];
            string plain = Remiris.Story.Dialogue.LineNow(n);
            StoryFlags.Set($"breakin.{place}.ghost"); string ghost = Remiris.Story.Dialogue.LineNow(n);
            StoryFlags.Clear(); StoryFlags.Set($"breakin.{place}.loud"); string loud = Remiris.Story.Dialogue.LineNow(n);
            talksOk &= plain != ghost && ghost != loud && plain != loud; said.Add($"{talk}: {plain != ghost}/{loud != plain}");
        }
        // the Veinworks jobs (12/30): both in New Game, one after the other, and in the slice in the same order; a quiet warehouse has no
        // night shift, the clerk's seal needs no break-in, and what was done with the cart book is remembered after the Cascade
        StoryFlags.Clear();
        var main = Remiris.Story.QuestData.LoadRoute(Remiris.Story.Campaign.Act1Route, errs, null)?.Quests.ToList() ?? new List<string>();
        var ring = route?.Quests.ToList() ?? new List<string>();
        bool inOrder = ring.Count > 9 && ring[^1] == "q_main_ch4_oath" && ring[^2] == "q_main_ch4_flame_test" && ring.Where(main.Contains).SequenceEqual(main.Where(ring.Contains));   // the slice is New Game's own order (its district quests stand where they like), and the oath follows "come at midnight"
        bool jobs = main.IndexOf("q_main_ch2_carts") == main.IndexOf("q_main_ch2_first_job") + 1 && main.Contains("q_main_ch2_carts") && inOrder
            && Remiris.Story.Campaign.BreakInTalks["ch2_job_inside"] == "vein_warehouse" && Remiris.Story.Campaign.BreakInTalks["ch2_tally"] == "vein_tally";
        bool Changes(string talk, string node, string flag)
        {
            var n = Remiris.Story.Dialogue.Load(talk, errs).Nodes[node];
            string was = Remiris.Story.Dialogue.LineNow(n); StoryFlags.Set(flag); string now = Remiris.Story.Dialogue.LineNow(n); StoryFlags.Clear(flag);
            return was != now;
        }
        bool told = Changes("ch2_job_inside", "found_shift", "breakin.vein_warehouse.ghost") && Changes("ch2_after_cascade", "vale", "ch2.carts.doors")
            && Changes("ch2_after_cascade", "vale", "ch2.carts.flame") && Changes("ch2_after_cascade", "roof", "ch2.carts.spoiled");
        bool dug = !Remiris.Story.Campaign.WalksIn("ch2_job_inside"); StoryFlags.Set("ch2.job.seal"); dug &= Remiris.Story.Campaign.WalksIn("ch2_job_inside");
        Check(jobs && told && dug && errs.Count == 0, "breakin the Veinworks jobs follow each other in New Game, the slice keeps New Game's order and ends on the oath; a seal walks in, a quiet job has no night shift, and Vale remembers who was told",
            $"jobs={jobs} told={told} seal={dug} errs={string.Join(";", errs.Take(3))}", "breakin");
        StoryFlags.Clear();
        Check(route != null && route.Quests.Contains("q_main_ch1_writ") && errs.Count == 0 && talksOk,
            "breakin the slice route loads clean, and Dame Vale speaks to a quiet break-in and a loud one differently", $"route={route?.Quests.Length} errs={string.Join(";", errs.Take(3))} {string.Join(" ", said)}", "breakin");
        ReleaseAll();
        await Frames(2);
    }
}
