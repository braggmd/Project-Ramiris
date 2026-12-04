using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Story;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 world chemistry (OPTION, 12/03): the big boss arenas' environmental play (Levels/BossArenaChemistry.cs)
/// and Overtime's road (LevelChemistryOvertime.cs). Tag chem.</summary>
public partial class CoreLoopTest
{
    async Task BossArenaTests()
    {
        var root = new Node3D { Name = "BossArenaRoot" };
        AddChild(root);
        ElementWorld.Reset();
        try
        {
            // ---- Cassius's door landing: pillars break the seal line, own ice anchors, the crafts, the mantle drops the cover
            var c0 = new Vector3(9000f, 0f, 9000f);
            var cas = BossArenaChemistry.Build(root, "archon_cassius", c0);
            cas.PriestLivesOverride = _ => false; cas.RelightBraziers();   // every priest dead: no brazier light (BossElementTests has them)
            await Frames(2);
            var behind = c0 + new Vector3(-6f * 1.6f, 0.1f, -3f + 11f * 0.6f);   // in the line from the door through the west pillar
            var lineDir = (cas.Pillars[0].Center - cas.Door) with { Y = 0 };
            behind = cas.Door + lineDir.Normalized() * (lineDir.Length() + 4f);
            behind.Y = c0.Y + 0.1f;
            var open = c0 + new Vector3(-3f, 0.1f, -9f);   // between the door and the pillars
            bool sealed1 = cas.SealBlocked(behind) && !cas.SealBlocked(open);
            var runnel = c0 + new Vector3(4f, 0.05f, -6f);
            ElementWorld.ApplyStimulusAt(runnel, Stimulus.Cold, 1f, 0.8f, P);
            bool anchored = cas.Anchored(runnel) && !cas.Anchored(open);
            cas.SeatsOverride = new() { runnel, behind };   // player 1 on their ice, player 2 behind a pillar
            var rep = cas.SeatReport();
            bool seats = rep.anchored == 1 && rep.shielded == 1;
            cas.OnMove("dimmed_arena");
            bool dark = cas.Dark && !cas.LitAt(open);
            ElementWorld.ApplyStimulusAt(open + new Vector3(2f, 0f, 0f), Stimulus.Heat, 1f, 0.8f, P);   // Pyre on bare moon stone fizzles, and lights
            bool lit = cas.LitAt(open) && !cas.LitAt(c0 + new Vector3(10f, 0.1f, -8f));
            cas.OnMove("sludge_tide");
            bool tide = ElementWorld.CellAt(c0 + new Vector3(0, 0.05f, 2f)) is { Now: Surface.Sludge };
            for (int i = 0; i < 3; i++) ElementWorld.ApplyStimulusAt(c0 + new Vector3(0, 0.05f, 2f), Stimulus.Wet, 1f, 1.5f, P);
            bool washed = ElementWorld.CellAt(c0 + new Vector3(0, 0.05f, 2f)) is { Now: not Surface.Sludge };
            cas.SetStage(3);
            bool cracked = cas.Pillars.All(p => p.Cracked);
            cas.Tick(BossArenaChemistry.PillarFallSeconds + 0.1f);
            bool fell = cas.Pillars.All(p => p.Broken) && !cas.SealBlocked(behind) && cas.Notes.Contains("pillars_fell");
            Check(sealed1 && anchored && seats && dark && lit && tide && washed && cracked && fell,
                "boss arenas Cassius's door landing: a pillar breaks the seal line, ice you froze in the runnels anchors you, every seat is asked (one anchored, one shielded), the dimmed landing is lit only near a Pyre cast, the sludge tide washes off with Aqua, and the mantle cracks the pillars that fall 20 s later",
                $"seal={sealed1} anchor={anchored} seats={rep} dark={dark} lit={lit} tide={tide}/{washed} pillars={cracked}/{fell}", "chem");
            cas.QueueFree(); ElementWorld.Reset(); await Frames(1);

            // ---- Wade's plaza: a slam opens a row, the rows close in, the well pulls water to his feet, Volt finds him
            var w0 = new Vector3(9100f, 0f, 9000f);
            var wade = BossArenaChemistry.Build(root, "army_wade", w0);
            await Frames(2);
            bool rows = wade.Rows.Count == 12;
            var row = wade.Rows[2];
            ElementWorld.ApplyStimulusAt(row.Center, Stimulus.Force, 1.5f, 1f, P);
            bool gap = row.Broken && wade.Notes.Contains("row_gap");
            float xBefore = wade.ToLocal(wade.Rows[8].GetParent<Node3D>().GlobalPosition).X;
            wade.SetStage(1);
            float xAfter = wade.ToLocal(wade.Rows[8].GetParent<Node3D>().GlobalPosition).X;
            bool close = Mathf.Abs(xAfter) < Mathf.Abs(xBefore) - 2.5f;
            var him = w0 + new Vector3(0f, 0.05f, 1f);   // 5 m from the fountain
            wade.BossAt = () => him;
            wade.OnMove("ground_well");
            bool puddle = ElementWorld.CellAt(him) is { Now: Surface.Water } && wade.Notes.Contains("well_puddle");
            ElementWorld.ApplyStimulusAt(him + new Vector3(1f, 0f, 0f), Stimulus.Shock, 1f, 0.6f, P);
            bool live = ElementWorld.Electrified(him);
            Check(rows && gap && close && puddle && live,
                "boss arenas Wade's plaza: a Thrum slam opens a gap in a shield row, at his first break the rows close in, his ground well runs the fountain's water into a puddle at his feet, and a Volt cast then charges the puddle he stands in",
                $"rows={rows} gap={gap} close={xBefore:0.0}->{xAfter:0.0} puddle={puddle} live={live}", "chem");
            wade.QueueFree(); ElementWorld.Reset(); await Frames(1);

            // ---- the priests' stands
            var m0 = new Vector3(9200f, 0f, 9000f);
            var mender = BossArenaChemistry.Build(root, "hunt_mender", m0);
            await Frames(2);
            var tank = mender.Tanks[0];
            ElementWorld.ApplyStimulusAt(tank.Center, Stimulus.Force, 1f, 0.8f, P);
            var spill = m0 + new Vector3(-7f * 0.8f, 0.05f, -5f * 0.8f);
            bool spilled = tank.Broken && ElementWorld.CellAt(spill) is { Now: Surface.Sludge };
            for (int i = 0; i < 3; i++) ElementWorld.ApplyStimulusAt(spill, Stimulus.Wet, 1f, 2.5f, P);
            bool regrow = mender.RegrowLost && mender.Notes.Contains("regrow_lost");
            mender.QueueFree(); ElementWorld.Reset(); await Frames(1);

            var s0 = new Vector3(9300f, 0f, 9000f);
            var shep = BossArenaChemistry.Build(root, "hunt_shepherd", s0);
            await Frames(2);
            ElementWorld.ApplyStimulusAt(shep.Bales[0].Center, Stimulus.Heat, 1.2f, 0.8f, P);
            for (int i = 0; i < 10; i++) ElementWorld.Step(0.1f);
            bool scatter = shep.Notes.Contains("flock_scatter");
            int before = ElementWorld.Events;
            ElementWorld.ApplyStimulusAt(s0 + new Vector3(0f, 0.05f, 6f), Stimulus.Heat, 1f, 0.6f, P);   // the mud pen
            bool fizzled = ElementWorld.Recent.Any(e => e.Kind == ElementEventKind.Fizzle && e.With == Stimulus.Heat);
            shep.QueueFree(); ElementWorld.Reset(); await Frames(1);

            var ch0 = new Vector3(9400f, 0f, 9000f);
            var chan = BossArenaChemistry.Build(root, "hunt_chandler", ch0);
            await Frames(2);
            chan.SetStage(1);
            ElementWorld.ApplyStimulusAt(ch0 + new Vector3(-7f, 0.05f, 0f), Stimulus.Heat, 1f, 0.6f, P);
            chan.Tick(BossArenaChemistry.LightSeconds + 1f);   // the cast's own glow is gone; the stretch stays lit
            bool stretch = chan.Dark && chan.LitAt(ch0 + new Vector3(-8.5f, 0.1f, 2f)) && !chan.LitAt(ch0 + new Vector3(7f, 0.1f, 0f));
            ElementWorld.ApplyStimulusAt(chan.Mains[0].Center, Stimulus.Shock, 1.5f, 0.8f, P);
            ElementWorld.ApplyStimulusAt(chan.Mains[0].Center, Stimulus.Shock, 1.5f, 0.8f, P);
            for (int i = 0; i < 40; i++) ElementWorld.Step(0.1f);
            bool blew = chan.Mains[0].Broken;
            chan.QueueFree(); ElementWorld.Reset(); await Frames(1);

            var a0 = new Vector3(9500f, 0f, 9000f);
            var alm = BossArenaChemistry.Build(root, "hunt_almoner", a0);
            await Frames(2);
            ElementWorld.ApplyStimulusAt(alm.Cauldrons[0].Center, Stimulus.Blast, 1f, 1f, P);
            alm.Tick(0.1f);
            bool tipped = alm.Notes.Contains("cauldron_tipped") && ElementWorld.CellAt(a0 + new Vector3(-5f, 0.05f, 2f)) is { Now: Surface.Water };
            alm.QueueFree(); ElementWorld.Reset(); await Frames(1);

            var r0 = new Vector3(9600f, 0f, 9000f);
            var rd = BossArenaChemistry.Build(root, "hunt_reader", r0);
            await Frames(2);
            ElementWorld.ApplyStimulusAt(r0 + new Vector3(3.5f, 0.05f, 0f), Stimulus.Shock, 1f, 0.5f, P);
            bool rail = ElementWorld.Electrified(r0 + new Vector3(-3.5f, 0.05f, 0f));
            rd.QueueFree(); ElementWorld.Reset(); await Frames(1);
            Check(spilled && regrow && scatter && fizzled && stretch && blew && tipped && rail,
                "boss arenas the priests' stands: a broken Mender tank spills sludge and washing it takes the Warden's regrowth; a lit straw bale scatters the Shepherd's flock and Pyre fizzles on his mud pens; a Pyre cast keeps a Chandler dark stretch lit for the phase and a crystal main blows; a tipped Almoner cauldron spills its soup; Volt on the Reader's rail runs right round it",
                $"mender={spilled}/{regrow} shepherd={scatter}/{fizzled} chandler={stretch}/{blew} almoner={tipped} reader={rail}", "chem");

            // ---- the Celestial: stopped time holds the world; a touched fire cannot spread; props land as their element
            var x0 = new Vector3(9700f, 0f, 9000f);
            var crater = BossArenaChemistry.Build(root, "celestial", x0, "tier3");
            await Frames(2);
            bool stopped = ElementWorld.Grid.TimeStopped && ElementWorld.Grid.HeldCount > 100;
            var rim = x0 + new Vector3(16f, 0.05f, 0f);
            int touched = ElementWorld.Grid.In(rim, 0.6f).Count;
            ElementWorld.ApplyStimulusAt(rim, Stimulus.Heat, 1.5f, 0.6f, P);
            for (int i = 0; i < 80; i++) ElementWorld.Step(0.1f);
            int burnt = ElementWorld.Grid.In(rim, 6f).Count(c => c.Base == Surface.Grass && (c.Burning || c.Now == Surface.Ash));
            bool held = burnt > 0 && burnt <= touched;
            var puddle2 = x0 + new Vector3(-6f, 0.05f, 4f);
            ElementWorld.ApplyStimulusAt(puddle2, Stimulus.Cold, 1f, 0.8f, P);
            bool frozenPuddle = ElementWorld.Slippery(puddle2);
            crater.QueueFree(); await Frames(1);
            bool resumed = !ElementWorld.Grid.TimeStopped;
            ElementWorld.Reset();
            var sky = BossArenaChemistry.Build(root, "celestial", x0, "tier2");
            await Frames(1);
            sky.SeatsOverride = new() { sky.Props[0].At + Vector3.Down, x0 };
            var prop = sky.NearestProp(sky.SeatsOverride[0]);
            bool nearest = prop != null && sky.NearestProp(sky.SeatsOverride[1]) == null;
            ElementWorld.Paint(x0 + new Vector3(0, 0.02f, 0), new Vector2(4, 4), Surface.Water, outdoors: true);
            sky.Throw(prop, x0 + new Vector3(0, 0.05f, 0), P);
            bool thrown = prop.Spent && sky.Notes.Contains("prop_bolt") && ElementWorld.Electrified(x0 + new Vector3(1f, 0.05f, 1f));
            sky.QueueFree(); ElementWorld.Reset(); await Frames(1);
            Check(stopped && held && frozenPuddle && resumed && nearest && thrown,
                "boss arenas the Celestial: the crater's world is held outside time, a player's fire burns where it lands but cannot spread into the held grass, Hoarfrost still freezes a stopped puddle it touches, time resumes when the arena goes, and in the stopped sky a frozen bolt thrown into water lands as Volt",
                $"stopped={stopped} burnt={burnt}/{touched} puddle={frozenPuddle} resumed={resumed} prop={nearest}/{thrown}", "chem");
        }
        finally { root.QueueFree(); ElementWorld.StartTime(); ElementWorld.Reset(); await Frames(1); }

        // ---- Overtime's road: ice on the track ditches a wagon, a verge fire balks the horses, soaked mud bogs them
        {
            var ov = Blockout.Build(this, "overtime", new Vector3(-9000f, 0f, -9000f), null, spawnFoes: false);
            await Frames(4);
            var k = (OvertimeKit)ov.Kit;
            bool painted = ov.Chemistry.OvertimePainted > 0 && ElementWorld.CellAt(k.Road[1] + Vector3.Up * 0.05f) is { Now: Surface.Mud };
            k.Feet = k.BikeAt; k.Step(0.1f, true);
            k.Step(1f);
            var feet0 = k.Wagons[0].Body.GlobalPosition + Vector3.Down * 1.05f;
            ElementWorld.ApplyStimulusAt(feet0, Stimulus.Cold, 1f, 1.5f, P);
            await Frames(2);
            bool ice = k.Wagons[0].Stopped;
            var feet1 = k.Wagons[1].Body.GlobalPosition + Vector3.Down * 1.05f;
            ElementWorld.ApplyStimulusAt(feet1, Stimulus.Wet, 1f, 2f, P);
            await Frames(3);
            bool bog = ov.Chemistry.OvertimeBog > 0f && !k.Wagons[1].Stopped;
            var w2 = k.Wagons[2].Body.GlobalPosition;
            var side = (k.Road[1] - k.Road[0]).Normalized().Cross(Vector3.Up);
            var verge = w2 + Vector3.Down * 1.05f + side * 2.2f;
            ElementWorld.ApplyStimulusAt(verge, Stimulus.Heat, 1.5f, 0.6f, P);
            await Frames(3);
            bool balk = k.Wagons[2].Stopped;
            ov.QueueFree(); await Frames(2);
            StoryFlags.Clear("overtime"); WorldState.Set("overtime", "");
            ElementWorld.Reset();
            Check(painted && ice && bog && balk,
                "boss arenas Overtime's road: the track is mud between grass verges; Hoarfrost on the track ditches a wagon, Aqua bogs one in wet mud, and a verge fire beside one balks its horses into the ditch",
                $"painted={painted} ice={ice} bog={bog} balk={balk}", "chem");
        }
    }
}
