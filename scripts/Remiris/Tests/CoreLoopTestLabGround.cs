using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Levels;
using Remiris.Shared;
using ItemDatabase = Remiris.Items.ItemDatabase;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    /// <summary>12/31: the ground of the two open labyrinths. Poured over from the door at three heights: nothing gets past a site before
    /// it is answered, or off the edge of the place, and each answer lets it on to the next. Then the ways that are not a door: the
    /// climb over the second asking door, the two loops, water that lifts, a wave that carries out, gifts given back.</summary>
    async Task LabGroundTests()
    {
        var flags = StoryFlags.All.ToList(); var home = P.GlobalPosition; bool talks = LevelBeats.Enabled; LevelBeats.Enabled = false; P.TeleportTo(home, 0f);
        StoryFlags.ClearPrefix("power."); StoryFlags.ClearPrefix("labyrinth."); StoryFlags.ClearPrefix("thrum_gift_");
        var pick = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--lab="))?["--lab=".Length..]; if (pick is null or "aqua") await AquaGround(); if (pick is null or "thrum" or "thrum-walk") await ThrumGround(pick == "thrum-walk");
        LevelBeats.Enabled = talks; P.TeleportTo(home, 0f); foreach (var f in StoryFlags.All.ToList()) StoryFlags.Clear(f); foreach (var f in flags) StoryFlags.Set(f); await Frames(3);
    }

    /// <summary>Pours at a body's height and twice higher up, step by step. Says what went wrong, or "".</summary>
    async Task<string> PourThrough(Blockout lv, List<(string site, System.Func<Task> answer)> steps)
    {
        var skip = new Godot.Collections.Array<Rid>(GetTree().GetNodesInGroup("enemy").OfType<CollisionObject3D>().Select(e => e.GetRid()).Append(P.GetRid()));
        var g = lv.OpenGround; var floods = new[] { (1f, 0.5f), (4.7f, 1f), (9f, 1f) }.Select(h => new GroundFlood(lv, g, h.Item1, h.Item2, skip)).ToList();
        Vector2 In(string site) { var a = lv.Data.AllRooms.First(r => r.Id == site).At; return new Vector2(a.X + 6f, a.Z + (site == "aqua_r4" ? -31f : site == "thrum_r4" ? -5f : site == "thrum_r2" ? -37f : -6f)); }
        foreach (var f in floods) { f.Pour(new Vector2(0f, 12f)); if (f.Spilled) return $"off the edge at height {f.High} near {f.SpilledAt}"; }
        for (int i = 0; i < steps.Count; i++)
        {
            string next = i + 1 < steps.Count ? steps[i + 1].site : lv.Data.Keeper.Id;
            if (!floods[0].Reached(In(steps[i].site))) return $"{steps[i].site} itself is out of reach";
            foreach (var f in floods) if (f.Reached(In(next))) return $"{next} is reached at height {f.High} before {steps[i].site} is answered";
            await steps[i].answer(); await Frames(4); foreach (var f in floods) { f.Pour(); if (f.Spilled) return $"off the edge at height {f.High} near {f.SpilledAt} after {steps[i].site}"; }
            GD.Print($"[ground] {steps[i].site} answered: {floods[0].Count} cells");
            if (!floods[0].Reached(In(next))) return $"{next} is out of reach after {steps[i].site} is answered";
        }
        return "";
    }

    async Task AquaGround()
    {
        var lv = Blockout.Build(_main, "aqua", new Vector3(5200f, 400f, 5200f), null, spawnFoes: false); await Frames(6); var k = (AquaKit)lv.Kit; k.Feet = lv.ToGlobal(new Vector3(0f, 0f, 20f));
        Vector3 W(string room, float x, float y, float z) => lv.World(lv.Data.AllRooms.First(r => r.Id == room), new Vector3(x, y, z));
        string wrong = await PourThrough(lv, new()
        {
            ("aqua_r1", async () => { StoryFlags.Set("power.aqua"); k.Hit(Polarity.Aqua, W("aqua_r1", 0f, 0f, 0f)); await Frames(2); }),
            ("aqua_r2", async () => { k.Pump(); await Frames(2); k.PullLever(); k.Pump(); await Until(() => k.LiftY > 5.8f, 400); foreach (var n in new[] { "a2_sill", "a2_sideW", "a2_sideE" }) k.Stops[n].GetChild<CollisionShape3D>(0).Disabled = true; k.Bears.CollisionLayer = 0; }),   // the water's own way is walked below; the pour is level and needs the sill gone
            ("aqua_r3", async () => { foreach (var s in lv.Chemistry.Sensors.Where(s => s.Id.StartsWith("a3_basin"))) s.On = true; for (int i = 0; i < 6; i++) k.Hit(Polarity.Aqua, W("aqua_r3", 0f, 0f, 0f)); await Frames(3); }),
            ("aqua_r4", async () => { for (int i = 0; i < k.Segments.Count; i++) k.Segments[i] = 1f; await Frames(3); }),
            ("aqua_r5", async () => { lv.Entered.Add("aqua_r5"); await Frames(3); for (int i = 0; i < 5; i++) k.Settle(i, false); await Frames(3); }),
            ("aqua_r6", async () => { k.Hit(Polarity.Aqua, W("aqua_r6", 0f, 0f, 0f)); k.Hit(Polarity.Kinetic, W("aqua_r6", 0f, 0f, 0f)); await Frames(3); }),
        });
        Check(wrong == "", "labground aqua: from the door nothing gets past a site before it is answered, at any height a body reaches, or off the edge; each answer opens the way to the next", wrong);
        lv.QueueFree(); await Frames(4);

        // on the player's own feet: the hall's water, the channel's current, the wave
        lv = Blockout.Build(_main, "aqua", new Vector3(5200f, 400f, 5200f), P, spawnFoes: false); await Frames(6); k = (AquaKit)lv.Kit;
        P.TeleportTo(W("aqua_r2", -8f, 0.1f, 0f), 0f); await Frames(10); k.Pump(); k.PullLever(); k.Pump(); await Until(() => k.LiftY > 5.8f, 400); await Frames(20); float up = lv.ToLocal(P.GlobalPosition).Y;
        P.TeleportTo(W("aqua_r2", -10f, 0.1f, -20f), 0f); await Frames(200); k.Pump(); await Until(() => k.LiftY < 0.1f, 400); bool again = k.Halls == AquaKit.HallStep.LeverPulled; k.Pump(); again &= k.Halls == AquaKit.HallStep.Raised;
        k.Segments[0] = 1f; await Frames(3); P.TeleportTo(W("aqua_r4", 0f, 0.1f, -27f), 0f); await Frames(420); float dammed = lv.ToLocal(P.GlobalPosition).Z - 330f; k.Segments[1] = 1f; await Frames(240); float on = lv.ToLocal(P.GlobalPosition).Z - 330f;
        k.Hit(Polarity.Kinetic, W("aqua_r6", 0f, 0f, 0f)); await Frames(3); P.TeleportTo(W("aqua_r6", 0f, 0.1f, 0f), 0f); await Frames(30); bool stood = Mathf.Abs(lv.ToLocal(P.GlobalPosition).Z - 560f) < 1f; await Until(() => k.WaveOpen <= 0f, 500); await Frames(90); float outAt = lv.ToLocal(P.GlobalPosition).Z;
        Check(up > 5.7f && again && dammed is > -23f and < -12.5f && on > dammed + 5f && stood && outAt < 555.2f && k.IsShut("a6_tide"),
            "labground aqua: the hall's water bears the player to the ledge and can be asked down again from outside, cleansed water carries as far as the next plug, and a wave that comes back carries the player out of the gap", $"up={up:0.0} again={again} dammed={dammed:0.0} on={on:0.0} stood={stood} out={outAt:0.0} shut={k.IsShut("a6_tide")}");
        P.TeleportTo(_main.GlobalPosition + Vector3.Up, 0f); lv.QueueFree(); await Frames(4);
    }

    async Task ThrumGround(bool walkOnly = false)
    {
        if (!walkOnly) await ThrumPour();
        await ThrumRound();
    }
    async Task ThrumPour()
    {
        var lv = Blockout.Build(_main, "thrum", new Vector3(5200f, 400f, 5200f), null, spawnFoes: false); await Frames(6); var k = (ThrumKit)lv.Kit; k.Feet = lv.ToGlobal(new Vector3(0f, 0f, 12f)); ThrumKit.HeldOverride = false;
        Vector3 W(string room, float x, float y, float z) => lv.World(lv.Data.AllRooms.First(r => r.Id == room), new Vector3(x, y, z));
        // the two loops are ways round by design: shut here, walked below
        var plugs = new List<StaticBody3D>(); foreach (var (x, z) in new[] { (-60f, 212.8f), (-60f, 227f), (60f, 443f), (60f, 457f) }) { var b = new StaticBody3D { Position = new Vector3(x, 10f, z) }; b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(3f, 22f, 14f) } }); lv.AddChild(b); plugs.Add(b); }
        await Frames(3);
        string wrong = await PourThrough(lv, new()
        {
            ("thrum_r1", async () => { for (int i = 0; i < 4; i++) k.Hit(Polarity.Resonant, W("thrum_r1", 0f, 0f, 0f)); k.Feet = W("thrum_r1", 0f, 0f, -2f); await Frames(4); }),
            ("thrum_r2", async () => { k.Hit(Polarity.Resonant, W("thrum_r2", 0f, 0f, 0f)); await Frames(4); }),
            ("thrum_r3", async () => { k.Give("t3_door"); await Frames(3); }),
            ("thrum_r4", async () => { k.Hit(Polarity.Thermal, W("thrum_r4", 0f, 0f, 10f)); await Frames(3); }),
            ("thrum_r5", async () => { k.Give("t5_door", "Thermal"); await Frames(3); }),
            ("thrum_r6", async () => { k.Give("t6_door"); await Frames(3); }),
        });
        bool lent = Remiris.Field.PolarityCaster.Lent(Polarity.Thermal);
        lv.QueueFree(); await Frames(4); ThrumKit.HeldOverride = null; lent &= !Remiris.Field.PolarityCaster.Lent(Polarity.Thermal);
        Check(wrong == "" && lent, "labground thrum: from the door nothing gets past a site before it is answered, or off the edge; each answer opens the way to the next; a power lent to a door is whole again outside", $"{wrong} lent={lent}");

    }

    /// <summary>With every door shut: the ways of whoever gives nothing, on the player's own buttons, with the hunters on them. Quiet waits for
    /// the trees to stir and keeps its hands still; loud rings its way through and fights what comes. And what the doors took comes back.
    /// --lab=thrum-walk alone; --ways=loop,climb,far picks, --hands=quiet,loud, --way-skill=0.6, --way-trace.</summary>
    async Task ThrumRound()
    {
        string Arg(string k) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(k + "="))?[(k.Length + 1)..];
        var ways = (Arg("--ways") ?? "loop,climb,far").Split(','); var hands = Arg("--hands")?.Split(','); bool trace = OS.GetCmdlineUserArgs().Contains("--way-trace"); float skill = Arg("--way-skill") is { } sk ? sk.ToFloat() : 0.6f;
        // whatever an earlier round left in hand, in the magazine or in the settings: the walker starts with a blade in each hand (an empty left hand casts instead of swinging)
        ReleaseAll(); DebugSettings.Reset(); GameSettings.ResetDefaults(); if (P.Inventory.Items.All(i => i.Item.Def.Id != ItemDatabase.GuardBlade)) P.Inventory.TryAdd(ItemDatabase.Create(ItemDatabase.GuardBlade)); EquipBladeRight(); var leftWas = P.Inventory.Equipped(Remiris.Inventory.EquipSlot.LeftHand)?.Def.Id ?? "nothing"; if (P.Inventory.Items.All(i => i.Item.Def.Id != ItemDatabase.StreetCleaver)) P.Inventory.TryAdd(ItemDatabase.Create(ItemDatabase.StreetCleaver)); EquipHand(ItemDatabase.StreetCleaver, true); P.Energy.DebugRefill(); P.Stamina.Refill(); await Frames(4);
        GD.Print($"[way] sets out with R={P.Inventory.Equipped(Remiris.Inventory.EquipSlot.RightHand)?.Def.Id} L={P.Inventory.Equipped(Remiris.Inventory.EquipSlot.LeftHand)?.Def.Id} (was {leftWas}) weapon={P.Combat?.WeaponName} energy={P.Energy.Energy:0}");
        StoryFlags.Set("power.thrum"); var res = new List<string>(); bool all = true, back = false; float wasSkill = FightBot.Skill; FightBot.Skill = skill;
        float from = Arg("--way-from")?.ToFloat() ?? 0f; foreach (var way in ways) foreach (var hand in hands ?? (way == "far" ? new[] { "loud" } : new[] { "quiet" }))
        {
            var lv = Blockout.Build(_main, "thrum", new Vector3(5200f, 400f, 5200f), P, spawnFoes: true); await Frames(6); var k = (ThrumKit)lv.Kit; k.Beats?.SetProcess(false);
            var line = way == "climb" ? k.ClimbWay.Prepend(new Vector3(0f, 0f, 368f)).Append(new Vector3(0f, 0f, 392f)).ToList() : (way == "loop" ? k.LoopWay.Prepend(new Vector2(0f, 213f)).Append(new Vector2(0f, 227f)) : k.FarWay.Prepend(new Vector2(0f, 443f)).Append(new Vector2(0f, 457f))).Select(v => new Vector3(v.X, 0f, v.Y)).ToList();
            if (from > 0f) line = line.Skip((int)(line.Count * from)).ToList();
            float len = 0f; for (int i = 1; i < line.Count; i++) len += line[i].DistanceTo(line[i - 1]);
            P.TeleportTo(lv.ToGlobal(line[0] + Vector3.Up * 0.1f), 0f); P.Health.SetCurrent(9999f); await Frames(20); float hp = P.Health.Current, low = hp; int noises = 0; void Heard(Remiris.AI.WorldNoise.NoiseEvent e) { if (e.Reacted > 0) noises++; } Remiris.AI.WorldNoise.Emitted += Heard;
            var w = new StepWalker(line.Skip(1).Select(v => (lv.ToGlobal(v), ""))) { High = 1.2f }; var bot = new FightBot(); float t = 0f, fought = 0f, stood = 0f, said = 0f; bool ok = true, fighting = false, knocked = false; ThrumKit.Hush knocking = null; string died = "";
            var foes = lv.FoesByRoom.Values.SelectMany(f => f).ToList(); int before = foes.Count(e => e.Health.IsDead);
            while (ok && !w.Done && t < 420f)
            {
                t += 1f / 60f; await Frames(1); low = Mathf.Min(low, P.Health.Current); if (P.Health.IsDead || P.Health.Current <= 0f) { died = $"fell at {lv.ToLocal(P.GlobalPosition).Snapped(1f)}"; break; }
                var on = foes.Where(e => IsInstanceValid(e) && !e.Health.IsDead && e.GlobalPosition.DistanceTo(P.GlobalPosition) is var gap && (gap < 3.5f || e.Hunting && gap < 14f)).OrderBy(e => e.GlobalPosition.DistanceTo(P.GlobalPosition)).ToList();
                if (trace && (said -= 1f / 60f) <= 0f) { said = k.Stumps.Any(x => x.Rung > 0) ? 0.4f : 5f; GD.Print($"[way] {way}/{hand} {t:0}s at {lv.ToLocal(P.GlobalPosition).Snapped(0.1f)} {w.Where(P)} hp={P.Health.Current:0} vel={P.Velocity.Length():0.0} lock={P.CutsceneLock} yaw={Mathf.RadToDeg(P.GlobalRotation.Y):0} v={P.Velocity.Snapped(0.1f)} on={P.Traverse.Now} fwd={Input.IsActionPressed(InputActions.MoveForward)} back={Input.IsActionPressed(InputActions.MoveBack)} use={Input.IsActionPressed(InputActions.Use)} stuck={w.Stuck:0.0} hit={(P.GetSlideCollisionCount() > 0 ? string.Join(",", Enumerable.Range(0, P.GetSlideCollisionCount()).Select(i => (P.GetSlideCollision(i).GetCollider() as Node)?.Name)) : "")} rung={k.Stumps.Sum(x => x.Rung)} foes on={on.Count} open={string.Join(",", k.Hushes.Where(h => h.Open).Select(h => h.Id))} hunters={string.Join(" ", foes.Where(e => IsInstanceValid(e) && e.Def.Id == "thrall_pack").Select(e => $"{lv.ToLocal(e.GlobalPosition).Snapped(1f)}{e.State}"))}"); }
                if (on.Count > 0) { if (!fighting) { w.Release(); bot.RingDone(); fighting = true; } fought += 1f / 60f; bot.PilotFor(P, on, 1f / 60f); continue; }
                if (fighting) { fighting = false; bot.ReleaseAll(); w.Rejoin(P, 1.2f); }
                var shut = k.Hushes.FirstOrDefault(h => !h.Open && lv.ToGlobal(h.At) is var at && at.DistanceTo(P.GlobalPosition) < (h.Bough ? 5f : 6f) && w.Steps.Skip(w.At).Take(3).Any(s => s.At.DistanceTo(at) < 4f));
                if (knocking is { Open: false }) shut = knocking; knocking = shut is { Deaf: true } ? shut : null;
                if (shut != null) { w.Release(); stood += 1f / 60f; if (shut.Deaf) { knocked = true; var st = k.Stumps.OrderBy(x => x.At.DistanceTo(shut.At)).First(); var by = lv.ToGlobal(st.At); if ((by - P.GlobalPosition).Slide(Vector3.Up).Length() > 1.9f) bot.WalkTo(P, by, 1f / 60f); else { bot.ReleaseAll(); w.HoldUse(Mathf.PosMod(stood, 0.6f) < 0.2f); } } else if (hand == "loud") bot.RingAt(P, lv.ToGlobal(shut.At) + Vector3.Up * 1.2f, 1f / 60f); continue; }
                bot.RingDone(); if (knocked) { knocked = false; bot.ReleaseAll(); w.HoldUse(false); w.Rejoin(P, 1.2f); } ok = w.Tick(P, 1f / 60f);
            }
            w.Release(); bot.ReleaseAll(); Remiris.AI.WorldNoise.Emitted -= Heard; bool done = w.Done && died == ""; all &= done;
            res.Add($"{way} {hand}: {len:0} m in {t:0} s (waited {stood:0}, fought {fought:0}, felled {foes.Count(e => !IsInstanceValid(e) || e.Health.IsDead) - before}, noises heard {noises}, health {hp:0}, lowest {low:0}) done={done} {died} {(done ? "" : $"{w.Where(P)} at {lv.ToLocal(P.GlobalPosition).Snapped(0.1f)}")}"); GD.Print("[way] " + res[^1]);
            if (way == ways[^1] && hand == (hands ?? new[] { hand })[^1])
            {   // the gifts come back at the Keeper's trees
                P.Health.SetCurrent(80f); float h0 = P.Health.Current; k.Give("t6_door"); float hurt = P.Health.Current; k.Give("t5_door", "Thermal"); lv.Entered.Add("thrum_keeper"); await Frames(6); back = hurt < h0 * 0.6f && P.Health.Current > h0 * 0.9f && !Remiris.Field.PolarityCaster.Lent(Polarity.Thermal) && k.GaveBack;
            }
            P.Health.SetCurrent(9999f); P.TeleportTo(_main.GlobalPosition + Vector3.Up, 0f); lv.QueueFree(); await Frames(4);
        }
        FightBot.Skill = wasSkill;
        Check(all && back, "labground thrum: whoever gives nothing gets round on their own feet with the hunters about (the loop, the climb over the wood, the longest way), and what the doors took is given back at the Keeper's trees", string.Join("; ", res) + $" back={back}");
    }
    async Task<bool> Until(System.Func<bool> done, int frames) { for (int i = 0; i < frames && !done(); i++) await Frames(1); return done(); }
}
