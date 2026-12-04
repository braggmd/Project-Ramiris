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
            Node blamed = null; void Blame(Breakable b, Node n) { if (b == fence) blamed = n; }
            Breakable.PropertyDamaged += Blame;
            ElementWorld.ApplyStimulusAt(s1 + new Vector3(-7f, 0f, 0f), Stimulus.Heat, 1.5f, 1.2f, P);   // the player lights it
            await Live(3f);
            Breakable.PropertyDamaged -= Blame;
            bool onPlayer = Remiris.Story.PropertyLaw.ByPlayer(blamed);
            bool allRun = herd.All(w => lc.Bolting(w.Body) || w.Body.GlobalPosition.X > w.Home.X + 3f);
            bool together = herd.All(w => w.Body.GlobalPosition.DistanceTo(w.Home) > 8f);
            bool farOnes = herd[3].Body.GlobalPosition.DistanceTo(s1 + new Vector3(-7f, 0, 0)) > LevelChemistry.FearReach;   // past fear reach: it ran with the herd
            Check(allRun && together && farOnes && lc.Stampedes > stamp0 && fence.Broken && lc.Trampled > tr0 && onPlayer && LevelChemistry.SpeedOf("pronghorn") > LevelChemistry.SpeedOf("bison"),
                "elements wildlife a fire spooks one bison and the whole herd stampedes with it, the same way, trampling the timber fence in its path (blamed on the player who lit the fire); the pronghorn outruns them all",
                $"run={allRun} moved={string.Join(",", herd.Select(w => w.Body.GlobalPosition.DistanceTo(w.Home).ToString("0")))} stampedes={lc.Stampedes - stamp0} fence={fence.Broken} blamed={blamed?.Name} trampled={lc.Trampled - tr0}", "chem");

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

    /// <summary>The hunters' small brain against the elements (Levels/LevelChemistryBeasts.cs). Tag chem.</summary>
    async Task BeastChemistryTests(Blockout lv)
    {
        var lc = lv.Chemistry;
        var k = (RegionKit)lv.Kit;
        Vector3 W(float x, float z) => lv.ToGlobal(new Vector3(x, 0.05f, z));
        var made = new List<Node3D>();
        RegionKit.Wild Beast(string creature, Vector3 at)
        {
            var b = new MeshInstance3D { Name = "TestBeast_" + creature, Mesh = new BoxMesh() };
            k.AddChild(b);
            b.GlobalPosition = at + Vector3.Up * 0.45f;
            LevelChemistry.GiveHost(b);
            made.Add(b);
            var w = new RegionKit.Wild { Creature = creature, Body = b, Home = b.GlobalPosition };
            k.Wilds.Add(w);
            return w;
        }
        var seat = new Node3D { Name = "TestSeat" };
        k.AddChild(seat);
        made.Add(seat);
        LevelChemistry.SeatsOverride = new List<Node3D> { seat };
        float drownWas = LevelChemistry.DrownSeconds;
        async Task Live(float seconds, System.Action each = null) { for (float t = 0; t < seconds; t += 1f / 60f) { ElementWorld.Step(1f / 60f); await Frames(1); each?.Invoke(); } }
        void BurnOut() { for (int i = 0; i < 3000 && ElementWorld.Grid.BurningCount > 0; i++) ElementWorld.Step(0.1f); }
        void Clear(RegionKit.Wild w) { if (GodotObject.IsInstanceValid(w.Body)) w.Body.QueueFree(); k.Wilds.Remove(w); }
        try
        {
            // ---- a wall of fire between a wolf and its prey: it circles the edge, never crosses, never runs
            BurnOut();
            var s1 = W(2300f, 1500f);
            ElementWorld.Grid.Paint(s1, new Vector2(40f, 40f), Surface.Stone, true);
            ElementWorld.Grid.Paint(s1, new Vector2(2f, 16f), Surface.Brush, true);
            for (float z = -7.5f; z <= 7.5f; z += 1.5f) ElementWorld.ApplyStimulusAt(s1 + new Vector3(0f, 0f, z), Stimulus.Heat, 1.5f, 1f);
            seat.GlobalPosition = s1 + new Vector3(8f, 0f, 0f);
            var wolf = Beast("gray_wolf", s1 + new Vector3(-9f, 0f, 0f));
            int paced0 = lc.Paced; bool stepped = false; float nearest = 99f;
            await Live(3f, () =>
            {
                if (ElementWorld.Burning(wolf.Body.GlobalPosition) || ElementWorld.Burning(wolf.Body.GlobalPosition + Vector3.Down)) stepped = true;
                nearest = Mathf.Min(nearest, Mathf.Abs(wolf.Body.GlobalPosition.X - s1.X));
            });
            bool circled = lc.Paced > paced0 && !stepped && !lc.Bolting(wolf.Body) && wolf.Body.GlobalPosition.X < s1.X;
            Check(circled,
                "elements wildlife a wolf with a wall of fire between it and the player circles the fire's edge, never steps on it and never runs",
                $"paced={lc.Paced - paced0} mode={lc.ModeOf(wolf.Body)} stepped={stepped} nearestX={nearest:0.0} bolting={lc.Bolting(wolf.Body)}", "chem");

            // ---- set alight, it panics and runs
            wolf.Body.GetNode<StatusHost>("StatusHost").SetTimed(StatusIds.Burn, 1, 2f);
            await Live(0.7f);
            Check(lc.Bolting(wolf.Body), "elements wildlife a burning wolf panics and runs", $"bolting={lc.Bolting(wolf.Body)}", "chem");
            Clear(wolf);
            BurnOut();

            // ---- deep water: a wolf far out drowns, one near the bank gets out, a bear swims
            LevelChemistry.DrownSeconds = 1.5f;
            var s2 = W(2500f, 1500f);
            ElementWorld.Grid.Paint(s2, new Vector2(30f, 30f), Surface.Water, true);
            seat.GlobalPosition = s2 + new Vector3(0f, 0f, 60f);   // far away: nobody to hunt
            var lost = Beast("gray_wolf", s2);
            var bear = Beast("brown_bear", s2 + new Vector3(4f, 0f, 0f));
            int drowned0 = lc.Drowned;
            await Live(2f);
            bool drowned = lc.Drowned > drowned0 && !GodotObject.IsInstanceValid(lost.Body);
            bool swims = GodotObject.IsInstanceValid(bear.Body) && lc.DrowningFor(bear.Body) == 0f;
            LevelChemistry.DrownSeconds = drownWas;
            var near = Beast("gray_wolf", s2 + new Vector3(11.5f, 0f, 0f));   // 3.5 m from the east bank
            await Live(3f);
            bool out_ = GodotObject.IsInstanceValid(near.Body) && near.Body.GlobalPosition.X > s2.X + 14.5f;
            Check(drowned && swims && out_,
                "elements wildlife a wolf in deep water flounders for the bank and drowns if it is too far; one near the bank gets out; a bear swims",
                $"drowned={drowned} bearSwims={swims} nearOut={out_} nearX={(GodotObject.IsInstanceValid(near.Body) ? near.Body.GlobalPosition.X - s2.X : -1):0.0}", "chem");
            Clear(bear); Clear(near);

            // ---- ice: a charging wolf slips on it
            var s3 = W(2700f, 1500f);
            ElementWorld.Grid.Paint(s3, new Vector2(30f, 10f), Surface.Stone, true);
            ElementWorld.Grid.Paint(s3, new Vector2(4f, 10f), Surface.Ice, true);
            seat.GlobalPosition = s3 + new Vector3(10f, 0f, 0f);
            var slider = Beast("gray_wolf", s3 + new Vector3(-6f, 0f, 0f));
            int slip0 = lc.Slipped;
            await Live(1.5f);
            Check(lc.Slipped > slip0, "elements wildlife a wolf charging across ice slips and goes down", $"slipped={lc.Slipped - slip0} mode={lc.ModeOf(slider.Body)}", "chem");
            Clear(slider);

            // ---- the lure: it follows its prey into a pond, the pond is shocked, it stands stunned; then it reaches its prey
            var s4 = W(2900f, 1500f);
            ElementWorld.Grid.Paint(s4, new Vector2(30f, 10f), Surface.Stone, true);
            ElementWorld.Grid.Paint(s4, new Vector2(10f, 10f), Surface.Water, true);
            seat.GlobalPosition = s4 + new Vector3(8f, 0f, 0f);
            var lured = Beast("gray_wolf", s4 + new Vector3(-9f, 0f, 0f));
            await Live(1.2f);
            bool inWater = ElementWorld.CellAt(lured.Body.GlobalPosition + Vector3.Down) is { Now: Surface.Water } || ElementWorld.CellAt(lured.Body.GlobalPosition) is { Now: Surface.Water };
            int shock0 = lc.Shocked, contacts0 = lc.Contacts;
            ElementWorld.ApplyElementAt(s4 + new Vector3(0f, 0f, 3f), Polarity.Electrostatic, 1.2f, 1f, seat);
            await Live(0.3f);
            var held = lured.Body.GlobalPosition;
            await Live(1f);
            bool stunned = lc.Shocked > shock0 && lured.Body.GlobalPosition.DistanceTo(held) < 0.05f;
            Node3D hit = null; void Hit(Node3D b, Node3D s) { if (b == lured.Body) hit = s; }
            LevelChemistry.BeastContact += Hit;
            await Live(6f);
            LevelChemistry.BeastContact -= Hit;
            Check(inWater && stunned && hit == seat && lc.Contacts > contacts0,
                "elements wildlife a wolf follows the player into a pond, a Volt cast into the water stuns it where it stands, and afterwards it reaches the player",
                $"inWater={inWater} shocked={lc.Shocked - shock0} held={stunned} contact={hit?.Name} mode={lc.ModeOf(lured.Body)} at={lured.Body.GlobalPosition - s4} live={ElementWorld.Electrified(lured.Body.GlobalPosition + Vector3.Down)}", "chem");
        }
        finally
        {
            LevelChemistry.SeatsOverride = null;
            LevelChemistry.DrownSeconds = drownWas;
            foreach (var b in made) if (GodotObject.IsInstanceValid(b)) b.QueueFree();
            k.Wilds.RemoveAll(w => made.Contains(w.Body));
        }
    }
}
