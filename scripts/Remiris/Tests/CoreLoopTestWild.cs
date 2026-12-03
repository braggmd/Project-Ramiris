using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 world chemistry (OPTION, 12/03): the open world's wildlife answers the elements (Levels/LevelChemistryWild.cs).
/// Runs inside the world block-out of WorldChemistryTests. Tag chem.</summary>
public partial class CoreLoopTest
{
    async Task WildlifeChemistryTests(Blockout lv)
    {
        var lc = lv.Chemistry;
        var k = (RegionKit)lv.Kit;
        Vector3 W(float x, float z) => lv.ToGlobal(new Vector3(x, 0.05f, z));
        var made = new List<Node3D>();
        RegionKit.Wild Beast(string creature, Vector3 at)
        {
            var b = new MeshInstance3D { Name = "TestWild_" + creature, Mesh = new BoxMesh() };
            k.AddChild(b);
            b.GlobalPosition = at + Vector3.Up * 0.45f;
            LevelChemistry.GiveHost(b);
            made.Add(b);
            var w = new RegionKit.Wild { Creature = creature, Body = b, Home = b.GlobalPosition };
            k.Wilds.Add(w);
            return w;
        }
        async Task Live(float seconds) { for (float t = 0; t < seconds; t += 1f / 60f) { ElementWorld.Step(1f / 60f); await Frames(1); } }
        float flushWas = LevelChemistry.FlushSeconds;
        // the open-world checks before leave fires burning at the cap: let them burn out first
        for (int i = 0; i < 3000 && ElementWorld.Grid.BurningCount > 0; i++) ElementWorld.Step(0.1f);
        try
        {
            // ---- a herd stampedes from fire together, the same way, and tramples a fence in its path
            var s1 = W(900f, 1500f);
            ElementWorld.Grid.Paint(s1 + new Vector3(-9f, -0.03f, 0f), new Vector2(6f, 6f), Surface.Brush, true);
            var herd = new[] { Beast("bison", s1), Beast("bison", s1 + new Vector3(4f, 0, 3f)), Beast("bison", s1 + new Vector3(8f, 0, -3f)), Beast("bison", s1 + new Vector3(11f, 0, 2f)) };
            var fence = ElemPart(k, "TestFence", StructMat.Timber, new Vector3(0.3f, 1.2f, 3f), s1 + new Vector3(14f, 0.6f, 0f) - ElemO);
            await Frames(2);
            int stamp0 = lc.Stampedes, tr0 = lc.Trampled;
            ElementWorld.ApplyStimulusAt(s1 + new Vector3(-7f, 0f, 0f), Stimulus.Heat, 1.5f, 1.2f);
            await Live(3f);
            bool allRun = herd.All(w => lc.Bolting(w.Body) || w.Body.GlobalPosition.X > w.Home.X + 3f);
            bool together = herd.All(w => w.Body.GlobalPosition.DistanceTo(w.Home) > 8f);
            bool farOnes = herd[3].Body.GlobalPosition.DistanceTo(s1 + new Vector3(-7f, 0, 0)) > LevelChemistry.FearReach;   // past fear reach: it ran with the herd
            Check(allRun && together && farOnes && lc.Stampedes > stamp0 && fence.Broken && lc.Trampled > tr0 && LevelChemistry.SpeedOf("pronghorn") > LevelChemistry.SpeedOf("bison"),
                "elements wildlife a fire spooks one bison and the whole herd stampedes with it, the same way, trampling the timber fence in its path; the pronghorn outruns them all",
                $"run={allRun} moved={string.Join(",", herd.Select(w => w.Body.GlobalPosition.DistanceTo(w.Home).ToString("0")))} stampedes={lc.Stampedes - stamp0} fence={fence.Broken} trampled={lc.Trampled - tr0}", "chem");

            // ---- the marmot's whistle: herds 40 m off bolt when it does
            var s2 = W(1100f, 1500f);
            ElementWorld.Grid.Paint(s2 + new Vector3(-6f, -0.03f, 0f), new Vector2(4f, 4f), Surface.Brush, true);
            var marmot = Beast("marmot", s2);
            var elk = Beast("elk", s2 + new Vector3(40f, 0, 0));
            await Frames(2);
            int warn0 = lc.Warnings;
            ElementWorld.ApplyStimulusAt(s2 + new Vector3(-5f, 0f, 0f), Stimulus.Heat, 1.5f, 1f);
            await Live(1.2f);
            Check(lc.Warnings > warn0 && lc.Bolting(marmot.Body) && lc.Bolting(elk.Body),
                "elements wildlife a marmot that bolts from fire whistles, and an elk herd 40 m away bolts too",
                $"warnings={lc.Warnings - warn0} marmot={lc.Bolting(marmot.Body)} elk={lc.Bolting(elk.Body)}", "chem");

            // ---- birds flush from a storm strike far off (past the herds' reach), climb, and land at home again
            LevelChemistry.FlushSeconds = 2f;
            var s3 = W(1300f, 1500f);
            var heron = Beast("heron", s3 + new Vector3(60f, 0, 0));
            var bison = Beast("bison", s3 + new Vector3(60f, 0, 8f));
            await Frames(2);
            int fl0 = lc.Flushes;
            lc.Strike(k, s3);
            await Live(1.5f);
            float up = heron.Body.GlobalPosition.Y - heron.Home.Y;
            bool grazing = !lc.Bolting(bison.Body);
            await Live(10f);
            bool landed = !lc.Flying(heron.Body) && heron.Body.GlobalPosition.DistanceTo(heron.Home) < 0.1f;
            LevelChemistry.FlushSeconds = flushWas;
            Check(lc.Flushes > fl0 && up > 3f && grazing && landed,
                "elements wildlife a strike 60 m off flushes a heron (a bison that far grazes on); the bird climbs away and lands at home again",
                $"flushes={lc.Flushes - fl0} rose={up:0.0} bisonGrazes={grazing} landed={landed}", "chem");

            // ---- a loud blast flushes birds; any power flushes cave bats
            var s4 = W(1500f, 1500f);
            var eagle = Beast("eagle", s4 + new Vector3(20f, 0, 0));
            var bat = Beast("cave_bat", s4 + new Vector3(-15f, 0, 0));
            await Frames(2);
            ElementWorld.Emit(new ElementEvent(ElementEventKind.Detonate, s4));
            await Frames(2);
            bool eagleUp = lc.Flying(eagle.Body), batStill = !lc.Flying(bat.Body) || bat.Body.GlobalPosition.DistanceTo(s4) <= LevelChemistry.LoudReach;
            ElementWorld.ApplyElementAt(s4 + new Vector3(-5f, 0, 0), Polarity.Aqua, 0.6f, 0.5f);
            await Frames(2);
            Check(eagleUp && batStill && lc.Flying(bat.Body),
                "elements wildlife a detonation flushes an eagle 20 m away, and cave bats flush from any power used near them",
                $"eagle={eagleUp} bat={lc.Flying(bat.Body)}", "chem");

            // ---- thunderhoof bison charge toward lightning; Volt calms the herd
            var s5 = W(1700f, 1500f);
            var th = new[] { Beast("thunderhoof_bison", s5 + new Vector3(50f, 0, 0)), Beast("thunderhoof_bison", s5 + new Vector3(54f, 0, 4f)) };
            await Frames(2);
            float d0 = th[0].Body.GlobalPosition.DistanceTo(s5);
            int ch0 = lc.Charges, calm0 = lc.Calmed;
            lc.Strike(k, s5);
            await Live(1.5f);
            float d1 = th[0].Body.GlobalPosition.DistanceTo(s5);
            bool charging = th.All(w => lc.Charging(w.Body));
            ElementWorld.ApplyElementAt(th[0].Body.GlobalPosition + new Vector3(-6f, -0.4f, 0f), Polarity.Electrostatic, 1f, 1f, P);
            await Frames(2);
            bool calmed = th.All(w => !lc.Bolting(w.Body)) && lc.Calmed > calm0;
            Check(d1 < d0 - 5f && charging && lc.Charges > ch0 && calmed,
                "elements wildlife thunderhoof bison stampede toward a lightning strike, and a Volt cast beside them calms the herd",
                $"dist {d0:0}->{d1:0} charging={charging} charges={lc.Charges - ch0} calmed={calmed}", "chem");

            // ---- fire on the hoof: a deer set alight runs from the fire and lights the dry brush it crosses; it lives
            for (int i = 0; i < 3000 && ElementWorld.Grid.BurningCount > 0; i++) ElementWorld.Step(0.1f);
            var s6 = W(1900f, 1500f);
            ElementWorld.Grid.Paint(s6, new Vector2(70f, 14f), Surface.Stone, true);
            ElementWorld.Grid.Paint(s6 + new Vector3(-5f, 0f, 0f), new Vector2(3f, 3f), Surface.Brush, true);
            ElementWorld.Grid.Paint(s6 + new Vector3(16f, 0f, 0f), new Vector2(30f, 3f), Surface.Brush, true);
            var deer = Beast("red_deer", s6);
            await Frames(2);
            var host = deer.Body.GetNode<StatusHost>("StatusHost");
            int af0 = lc.AnimalFires;
            host.SetTimed(StatusIds.Burn, 1, 3f);
            ElementWorld.ApplyStimulusAt(s6 + new Vector3(-5f, 0f, 0f), Stimulus.Heat, 1.5f, 1f);   // the fire it ran from
            await Live(2f);
            bool ran = deer.Body.GlobalPosition.X > s6.X + 6f;
            await Live(4f);
            int trail = Enumerable.Range(4, 20).SelectMany(dx => new[] { -1, 0, 1 }.Select(dz => s6 + new Vector3(dx, 0f, dz))).Count(p => ElementWorld.CellAt(p) is { Burning: true } or { Now: Surface.Ash });
            bool lives = GodotObject.IsInstanceValid(deer.Body) && !host.Has(StatusIds.Burn);
            Check(ran && trail >= 3 && lc.AnimalFires > af0 && lives,
                "elements wildlife a burning deer bolts and lights the dry brush it runs through (fire spreads on the hoof), then the burn goes out and the deer lives",
                $"ran={ran} trail={trail} animalFires={lc.AnimalFires - af0} lives={lives} statuses={string.Join(",", host.Active.Keys)}", "chem");

            // ---- a frozen animal stands still; the skittish bolt from a seat that walks up on them
            var s7 = W(2100f, 1500f);
            var fox = Beast("red_deer", s7);
            await Frames(2);
            fox.Body.GetNode<StatusHost>("StatusHost").SetTimed(StatusIds.Frozen, 1, 5f);
            lc.Strike(k, s7 + new Vector3(-20f, 0, 0));
            var f0 = fox.Body.GlobalPosition;
            await Live(1f);
            bool held = lc.Bolting(fox.Body) && fox.Body.GlobalPosition.DistanceTo(f0) < 0.05f;
            var rabbit = Beast("rabbit", P.GlobalPosition + new Vector3(5f, -0.45f, 0f));
            await Frames(20);
            Check(held && lc.Bolting(rabbit.Body),
                "elements wildlife a frozen deer cannot run from a strike until it thaws, and a rabbit bolts from a player walking within 10 m",
                $"frozenHeld={held} rabbit={lc.Bolting(rabbit.Body)}", "chem");
        }
        finally
        {
            LevelChemistry.FlushSeconds = flushWas;
            foreach (var b in made) if (GodotObject.IsInstanceValid(b)) b.QueueFree();
            k.Wilds.RemoveAll(w => made.Contains(w.Body));
        }
    }
}
