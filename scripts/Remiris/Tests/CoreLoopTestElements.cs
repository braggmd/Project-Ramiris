using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 world chemistry (OPTION, 12/03): one check per reaction rule of the element sandbox (ground, structures,
/// bodies), so a change cannot quietly break a rule. Tag: chem. Built far from the yard at x 3000.</summary>
public partial class CoreLoopTest
{
    static readonly Vector3 ElemO = new(3000f, 0f, 3000f);

    Breakable ElemPart(Node3D parent, string name, StructMat mat, Vector3 size, Vector3 at, bool cracked = false)
    {
        var body = new StaticBody3D { Name = name };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size } });
        parent.AddChild(body);
        body.GlobalPosition = ElemO + at;
        var b = new Breakable { Name = "Breakable", Mat = mat, Cracked = cracked };
        body.AddChild(b);
        return b;
    }

    void ElemRun(float seconds) { for (float t = 0; t < seconds; t += 0.1f) ElementWorld.Step(0.1f); }

    async Task WorldChemistryTests()
    {
        bool keepAuto = ElementWorld.AutoStep;
        ElementWorld.AutoStep = false;
        ElementWorld.Reset();
        var g = ElementWorld.Grid;
        var root = new Node3D { Name = "ElementsTest" };
        AddChild(root);
        try
        {
            // ---- the power table: every power gives the stimuli the design says, and charge sets strength
            bool table = Stimuli.Of(Polarity.Thermal).SequenceEqual(new[] { Stimulus.Heat }) && Stimuli.Of(Polarity.Kinetic).SequenceEqual(new[] { Stimulus.Cold })
                         && Stimuli.Of(Polarity.Aqua).SequenceEqual(new[] { Stimulus.Wet }) && Stimuli.Of(Polarity.Electrostatic).SequenceEqual(new[] { Stimulus.Shock })
                         && Stimuli.Of(Polarity.Resonant).SequenceEqual(new[] { Stimulus.Force, Stimulus.Sound }) && Stimuli.Of(Polarity.Gravitational).SequenceEqual(new[] { Stimulus.Force })
                         && Stimuli.Of(Polarity.Luminous).SequenceEqual(new[] { Stimulus.Light });
            bool strength = Near(ElementWorldNode.StrengthOf(0f), 0.6f, 0.01f) && Near(ElementWorldNode.StrengthOf(1f), 1.5f, 0.01f);
            Check(table && strength, "elements every power puts its stimuli into the world (Pyre heat, Hoarfrost cold, Aqua wet, Volt shock, Thrum force and sound, Draw force, Dawnlight light); a tap is 0.6, a full charge 1.5",
                $"table={table} strength={strength}", "chem");

            // ---- fire: lights grass, spreads cell to cell, burns out to ash, grows back
            g.Paint(ElemO + new Vector3(0, 0, 0), new Vector2(9, 3), Surface.Grass);
            ElementWorld.ApplyElementAt(ElemO + new Vector3(-4f, 0, 0), Polarity.Thermal, 0.6f, 0.5f);
            var west = g.At(ElemO + new Vector3(-3.6f, 0, 0.2f));
            var east = g.At(ElemO + new Vector3(4.2f, 0, 0.2f));
            bool lit = west is { Burning: true } && east is { Burning: false };
            ElemRun(3f);
            int mid = g.All.Count(c => c.Burning || c.Now == Surface.Ash);
            ElemRun(25f);
            bool spread = east.Now == Surface.Ash && west.Now == Surface.Ash && g.BurningCount == 0;
            ElemRun(ElementTuning.RegrowSeconds + 1f);
            bool regrew = west.Now == Surface.Grass && west.Fuel > 0f;
            Check(lit && mid > 3 && mid < 27 && spread && regrew,
                "elements a quick Pyre cast lights grass, the fire walks cell to cell across the field, burns out to ash, and the grass grows back",
                $"lit={lit} after3s={mid}/27 spread={spread} regrew={regrew}", "chem");

            // ---- wet fuel will not catch until the heat has dried it; the drying makes steam
            ElementWorld.Reset();
            g.Paint(ElemO, new Vector2(3, 3), Surface.Grass);
            ElementWorld.ApplyElementAt(ElemO, Polarity.Aqua, 1f, 2f);
            var wc = g.At(ElemO);
            ElementWorld.ApplyElementAt(ElemO, Polarity.Thermal, 0.6f, 0.5f);
            bool wetHeld = !wc.Burning && wc.Steam > 0f;
            ElementWorld.ApplyElementAt(ElemO, Polarity.Thermal, 1.5f, 0.5f);
            ElementWorld.ApplyElementAt(ElemO, Polarity.Thermal, 1.5f, 0.5f);
            bool driedLit = wc.Burning;
            ElementWorld.ApplyElementAt(ElemO, Polarity.Aqua, 0.6f, 1f);
            bool doused = !wc.Burning && wc.Wet > 0f;
            ElementWorld.ApplyElementAt(ElemO, Polarity.Thermal, 1.5f, 0.5f);
            ElementWorld.ApplyElementAt(ElemO, Polarity.Thermal, 1.5f, 0.5f);
            ElementWorld.ApplyElementAt(ElemO, Polarity.Thermal, 1.5f, 0.5f);
            ElementWorld.ApplyElementAt(ElemO, Polarity.Kinetic, 1f, 0.5f);
            bool frostOut = !wc.Burning;
            Check(wetHeld && driedLit && doused && frostOut,
                "elements wet grass only steams under a quick heat cast, enough heat dries and lights it, Aqua puts it out, and a strong frost cast puts a fire out too",
                $"wetHeld={wetHeld} driedLit={driedLit} doused={doused} frostOut={frostOut}", "chem");

            // ---- water: frost makes a walkable sheet that thaws back; heat makes steam; fire beside ice melts it
            ElementWorld.Reset();
            g.Paint(ElemO, new Vector2(6, 4), Surface.Water);
            ElementWorld.ApplyElementAt(ElemO, Polarity.Kinetic, 1.5f, 1.5f);
            var ic = g.At(ElemO + Vector3.Down * 0.8f);
            bool frozen = ic is { Now: Surface.Ice } && g.All.Count(c => c.Now == Surface.Ice) >= 9;
            await Frames(3);
            bool solid = ElementView.Instance == null || ElementView.Instance.IceSolidAt(ic);
            bool walk = ElementWorld.Slippery(ElemO);
            ElemRun(ElementTuning.IceSeconds * 1.3f);
            bool thawed = ic.Now == Surface.Water;
            await Frames(3);
            bool gone = ElementView.Instance == null || !ElementView.Instance.IceSolidAt(ic);
            ElementWorld.ApplyElementAt(ElemO, Polarity.Thermal, 1f, 1f);
            bool steam = ic.Steam > 0f && ElementWorld.InSteam(ElemO);
            ElementWorld.ApplyElementAt(ElemO, Polarity.Resonant, 1f, 2f, null, Vector3.Forward);
            bool cleared = ic.Steam <= 0f;
            Check(frozen && solid && walk && thawed && gone && steam && cleared,
                "elements Hoarfrost freezes water into a solid ice sheet you can stand on (slick underfoot) that thaws back; Pyre on water makes steam and a Thrum push clears it",
                $"frozen={frozen} solid={solid} slick={walk} thawed={thawed} colliderGone={gone} steam={steam} cleared={cleared}", "chem");

            // ---- shock: fills the whole connected pool, not a separate one, and ice does not carry it
            ElementWorld.Reset();
            g.Paint(ElemO, new Vector2(8, 4), Surface.Water);
            g.Paint(ElemO + new Vector3(12, 0, 0), new Vector2(3, 3), Surface.Water);
            ElementWorld.ApplyElementAt(ElemO + new Vector3(-3.5f, 0, 0), Polarity.Electrostatic, 1f, 0.5f);
            int live = g.All.Count(c => c.Charge > 0f);
            bool apart = g.At(ElemO + new Vector3(12f, -0.5f, 0)) is { Charge: 0f };
            ElemRun(3f);
            bool fades = g.All.All(c => c.Charge <= 0f);
            ElementWorld.ApplyElementAt(ElemO + new Vector3(0.5f, 0, 0), Polarity.Kinetic, 1.5f, 1.2f);   // an ice dam across the middle
            foreach (var c in g.All.Where(c => c.X == Mathf.FloorToInt(ElemO.X) && c.Now == Surface.Water)) ElementWorld.ApplyElementAt(c.Center, Polarity.Kinetic, 1.5f, 0.3f);
            ElementWorld.ApplyElementAt(ElemO + new Vector3(-3.5f, 0, 0), Polarity.Electrostatic, 1f, 0.5f);
            bool dammed = g.At(ElemO + new Vector3(3.5f, -0.5f, 0)) is { Charge: 0f } && g.At(ElemO + new Vector3(-3.5f, -0.5f, 0)) is { Charge: > 0f };
            Check(live == 32 && apart && fades && dammed,
                "elements Volt on water electrifies the whole connected pool (32 of 32 cells), never a separate pool, fades in seconds, and an ice dam stops it",
                $"live={live}/32 apart={apart} fades={fades} dammed={dammed}", "chem");

            // ---- force fans fire downwind; rain stops new fires outdoors and burns fires down
            ElementWorld.Reset();
            g.Paint(ElemO, new Vector2(11, 1), Surface.Grass);
            var mid0 = g.At(ElemO + new Vector3(0.2f, 0, 0));
            g.Ignite(mid0);
            ElementWorld.ApplyElementAt(mid0.Center, Polarity.Resonant, 1.2f, 0.5f, null, Vector3.Right);
            ElemRun(2.5f);
            int downwind = g.All.Count(c => (c.Burning || c.Now == Surface.Ash) && c.X > mid0.X);
            int upwind = g.All.Count(c => (c.Burning || c.Now == Surface.Ash) && c.X < mid0.X);
            ElementWorld.Reset();
            ElementWorld.Raining = true;
            g.Paint(ElemO, new Vector2(3, 3), Surface.Grass);
            ElementWorld.ApplyElementAt(ElemO, Polarity.Thermal, 1.5f, 0.5f);
            bool rainNoFire = g.BurningCount == 0;
            g.Paint(ElemO + new Vector3(0, 0, 10), new Vector2(3, 3), Surface.Grass, outdoors: false);
            ElementWorld.ApplyElementAt(ElemO + new Vector3(0, 0, 10), Polarity.Thermal, 1.5f, 0.5f);
            bool indoorsBurns = g.BurningCount > 0;
            ElementWorld.Raining = false;
            Check(downwind > upwind + 1 && rainNoFire && indoorsBurns,
                "elements a Thrum push fans a fire downwind (it spreads faster that way), and rain stops a new fire outdoors while one under a roof still burns",
                $"downwind={downwind} upwind={upwind} rainNoFire={rainNoFire} indoorsBurns={indoorsBurns}", "chem");

            // ---- bodies: fire burns them, live water shocks them, water soaks them, a burning body lights the grass it walks on
            ElementWorld.Reset();
            g.Paint(ElemO + new Vector3(0, 0, 20), new Vector2(3, 3), Surface.Grass);
            g.Paint(ElemO + new Vector3(10, 0, 20), new Vector2(3, 3), Surface.Water);
            var floor = new StaticBody3D { Name = "ElemFloor" };
            floor.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(40, 1, 10) } });
            root.AddChild(floor);
            floor.GlobalPosition = ElemO + new Vector3(5, -1.3f, 20);
            var dFire = GD.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<TrainingDummy>();
            var dWater = GD.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<TrainingDummy>();
            dFire.Name = "ElemDummyFire"; dWater.Name = "ElemDummyWater";
            root.AddChild(dFire); root.AddChild(dWater);
            dFire.GlobalPosition = ElemO + new Vector3(0, 0, 20); dWater.GlobalPosition = ElemO + new Vector3(10, -0.8f, 20);
            dFire.Freeze = true; dWater.Freeze = true;
            await Frames(2);
            var hf = StatusHost.FindOn(dFire); var hw = StatusHost.FindOn(dWater);
            ElementWorld.Bodies();
            bool soaked = hw.Has(StatusIds.Wet);
            g.Ignite(g.At(ElemO + new Vector3(0, 0, 20)));
            float hp0 = dWater.Health.Current;
            ElementWorld.ApplyElementAt(ElemO + new Vector3(10, 0, 21), Polarity.Electrostatic, 1f, 0.5f);
            for (int i = 0; i < 4; i++) ElementWorld.Bodies();
            bool burnt = hf.TopThermal() == StatusIds.Burn;
            bool shocked = hw.Has(StatusIds.Charged) && dWater.Health.Current < hp0;
            ElementWorld.Reset();
            g.Paint(ElemO + new Vector3(0, 0, 20), new Vector2(3, 3), Surface.Grass);
            if (!hf.Has(StatusIds.Burn)) hf.Apply(StatusIds.HeatWrite, 3);
            ElementWorld.Bodies();
            bool carried = g.At(ElemO + new Vector3(0, 0, 20)) is { Burning: true };
            Check(soaked && burnt && shocked && carried,
                "elements standing in water soaks a body, standing in fire sets it burning, live water shocks and hurts whoever wades in it, and a burning body lights the grass under it",
                $"soaked={soaked} burnt={burnt} shocked={shocked} (hp {hp0:0}->{dWater.Health.Current:0}) carried={carried}", "chem");
            hf.ClearAll(); hw.ClearAll();
            dFire.QueueFree(); dWater.QueueFree();

            // ---- structures
            ElementWorld.Reset();
            var door = ElemPart(root, "ElemDoor", StructMat.Timber, new Vector3(1.8f, 2.4f, 0.2f), new Vector3(0, 1.2f, 40));
            var wetDoor = ElemPart(root, "ElemWetDoor", StructMat.Timber, new Vector3(1.8f, 2.4f, 0.2f), new Vector3(6, 1.2f, 40));
            var crate = new RigidBody3D { Name = "ElemCrate", Freeze = true };
            crate.AddChild(new CollisionShape3D { Shape = new BoxShape3D() });
            root.AddChild(crate);
            crate.GlobalPosition = ElemO + new Vector3(12, 2, 40);
            var rope = ElemPart(root, "ElemRope", StructMat.Rope, new Vector3(0.07f, 1.5f, 0.07f), new Vector3(12, 3.3f, 40));
            rope.Holds = crate;
            await Frames(2);
            int damaged = 0; Breakable.PropertyDamaged += Count; void Count(Breakable b, Node n) => damaged++;
            ElementWorld.ApplyElementAt(ElemO + new Vector3(6, 1.2f, 40), Polarity.Aqua, 1f, 0.5f);
            ElementWorld.ApplyElementAt(ElemO + new Vector3(0, 1.2f, 40), Polarity.Thermal, 1.5f, 0.5f);
            ElementWorld.ApplyElementAt(ElemO + new Vector3(6, 1.2f, 40), Polarity.Thermal, 0.6f, 0.5f);
            ElementWorld.ApplyElementAt(ElemO + new Vector3(12, 3.6f, 40), Polarity.Thermal, 0.6f, 0.3f);
            bool doorLit = door.Burning && !wetDoor.Burning && rope.Burning;
            ElemRun(ElementTuning.RopeBurnSeconds + 0.3f);
            bool dropped = rope.Broken && !crate.Freeze;
            ElemRun(60f / ElementTuning.TimberBurnDps + 1f);
            bool burntDown = door.Broken && !wetDoor.Broken;
            Breakable.PropertyDamaged -= Count;
            Check(doorLit && dropped && burntDown && damaged >= 2,
                "elements Pyre lights a timber door but not a soaked one, burns a rope through so the crate it held falls, burns the door down, and each break is reported as property damage",
                $"lit={doorLit} dropped={dropped} burntDown={burntDown} damageEvents={damaged}", "chem");

            var stone = ElemPart(root, "ElemStone", StructMat.Stone, new Vector3(4, 3, 0.8f), new Vector3(0, 1.5f, 50));
            var cracked = ElemPart(root, "ElemCracked", StructMat.Stone, new Vector3(4, 3, 0.8f), new Vector3(8, 1.5f, 50), cracked: true);
            var ancient = ElemPart(root, "ElemAncient", StructMat.Ancient, new Vector3(1.4f, 5, 1.4f), new Vector3(16, 2.5f, 50));
            await Frames(2);
            ElementWorld.ApplyElementAt(ElemO + new Vector3(0, 1.5f, 50), Polarity.Resonant, 0.6f, 0.6f, null, Vector3.Forward);
            bool lightPush = stone.Hp == stone.MaxHp;
            ElementWorld.Strike(stone.GetParent(), 30f, false);
            bool lightHit = stone.Hp >= stone.MaxHp - 2f;
            ElementWorld.ApplyElementAt(ElemO + new Vector3(8, 1.5f, 50), Polarity.Resonant, 1f, 0.6f, null, Vector3.Forward);
            bool rang = cracked.Broken;
            ElementWorld.Blast(ElemO + new Vector3(0, 1.5f, 50.6f), 3f, 1f);
            ElementWorld.Blast(ElemO + new Vector3(0, 1.5f, 50.6f), 3f, 1f);
            bool blasted = stone.Broken;
            for (int i = 0; i < 4; i++) ElementWorld.Blast(ElemO + new Vector3(16, 2.5f, 51f), 3f, 1.5f);
            ElementWorld.Strike(ancient.GetParent(), 999f, true);
            ElementWorld.ApplyElementAt(ElemO + new Vector3(16, 2.5f, 51f), Polarity.Luminous, 1f, 1f);
            bool ancientHolds = !ancient.Broken && ancient.Glow > 0f;
            Check(lightPush && lightHit && rang && blasted && ancientHolds,
                "elements Rebuilt stone shrugs off a light push and a light hit, a cracked wall rings apart under Thrum, blasts break stone, and Inheritance stone never breaks but its glyphs glow under Dawnlight",
                $"lightPush={lightPush} lightHit={lightHit} cracked={rang} blasted={blasted} ancient={ancientHolds}", "chem");

            var gate = ElemPart(root, "ElemGate", StructMat.Metal, new Vector3(4, 3, 0.25f), new Vector3(0, 1.5f, 60));
            var fence = new List<Breakable>();
            for (int i = 0; i < 4; i++) fence.Add(ElemPart(root, $"ElemFence{i}", StructMat.Metal, new Vector3(0.12f, 1.3f, 2.05f), new Vector3(10, 0.65f, 60 - i * 2f)));
            var lamp = ElemPart(root, "ElemLamp", StructMat.Crystal, new Vector3(0.6f, 1.6f, 0.6f), new Vector3(10, 0.8f, 53.3f - 0.05f));
            var spare = ElemPart(root, "ElemSpare", StructMat.Crystal, new Vector3(0.8f, 0.8f, 0.8f), new Vector3(11.5f, 0.4f, 51.5f));
            var ice = ElemPart(root, "ElemIce", StructMat.Ice, new Vector3(4, 3, 0.8f), new Vector3(20, 1.5f, 60));
            await Frames(2);
            ElementWorld.ApplyElementAt(ElemO + new Vector3(0, 1.5f, 60.5f), Polarity.Resonant, 1.2f, 0.6f, null, Vector3.Forward);
            bool tough = !gate.Broken;
            ElementWorld.ApplyElementAt(ElemO + new Vector3(0, 1.5f, 60.5f), Polarity.Kinetic, 1.5f, 0.6f);
            bool brittle = gate.Brittle > 0f;
            ElementWorld.Strike(gate.GetParent(), 10f, false);
            bool shattered = gate.Broken;
            ElementWorld.ApplyElementAt(ElemO + new Vector3(10, 0.8f, 60.5f), Polarity.Electrostatic, 1f, 0.4f);
            bool conducted = fence.All(f => f.Charged > 0f) && lamp.Overcharge > 0.3f && !lamp.Broken;
            ElementWorld.ApplyElementAt(ElemO + new Vector3(10, 0.8f, 60.5f), Polarity.Electrostatic, 1.5f, 0.4f);
            ElemRun(1f);
            bool chain = lamp.Broken && spare.Broken;
            ElementWorld.ApplyElementAt(ElemO + new Vector3(20, 1.5f, 60.5f), Polarity.Thermal, 0.6f, 0.6f);
            bool melting = !ice.Broken && ice.Hp < ice.MaxHp;
            ElementWorld.ApplyElementAt(ElemO + new Vector3(20, 1.5f, 60.5f), Polarity.Thermal, 1.5f, 0.6f);
            bool melted = ice.Broken;
            Check(tough && brittle && shattered && conducted && chain && melting && melted,
                "elements an iron gate holds against a push until frost makes it brittle and one hit shatters it; shock runs down a touching fence into a crystal lamp, a second shock blows it and the blast sets off the crystal beside it; heat melts an ice wall",
                $"tough={tough} brittle={brittle} shattered={shattered} conducted={conducted} (lamp {lamp.Overcharge:0.00}) chain={chain} melting={melting} melted={melted}", "chem");

            // ---- supports: a roof comes down when its walls are gone; the King's Restoration puts it all back
            var wallA = ElemPart(root, "ElemWallA", StructMat.Timber, new Vector3(0.3f, 3, 4), new Vector3(0, 1.5f, 70));
            var wallB = ElemPart(root, "ElemWallB", StructMat.Timber, new Vector3(0.3f, 3, 4), new Vector3(5, 1.5f, 70));
            var roof = ElemPart(root, "ElemRoof", StructMat.Timber, new Vector3(5.4f, 0.3f, 4.6f), new Vector3(2.5f, 3.15f, 70));
            roof.SupportedBy.Add(wallA); roof.SupportedBy.Add(wallB);
            await Frames(2);
            wallA.Break();
            await Frames(2);
            bool stands = !roof.Broken;
            wallB.Break();
            await Frames(2);
            bool fell = roof.Broken;
            ElementWorld.RestoreAll();
            bool restored = !roof.Broken && !wallA.Broken && !gate.Broken && !door.Broken && !stone.Broken && !lamp.Broken && roof.Hp == roof.MaxHp;
            Check(stands && fell && restored && (ElementView.Instance == null || ElementView.Instance.LiveDebris == 0),
                "elements a roof stands while one wall holds it and falls when the last goes; the King's Restoration makes every structure whole and clears the rubble",
                $"stands={stands} fell={fell} restored={restored}", "chem");
        }
        finally
        {
            root.QueueFree();
            ElementWorld.Raining = false;
            ElementWorld.Reset();
            ElementWorld.AutoStep = keepAuto;
            await Frames(2);
        }
    }
}
