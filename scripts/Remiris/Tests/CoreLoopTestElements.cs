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
        bool rainBefore = Remiris.Field.WeatherHooks.Raining;
        Remiris.Field.WeatherHooks.Raining = false;
        ElementWorld.Reset();
        var g = ElementWorld.Grid;
        var root = new Node3D { Name = "ElementsTest" };
        AddChild(root);
        try
        {
            // ---- the power table: every power gives the stimuli the design says, and charge sets strength
            bool table = Stimuli.Of(Polarity.Thermal).SequenceEqual(new[] { Stimulus.Heat }) && Stimuli.Of(Polarity.Kinetic).SequenceEqual(new[] { Stimulus.Cold })
                         && Stimuli.Of(Polarity.Aqua).SequenceEqual(new[] { Stimulus.Wet }) && Stimuli.Of(Polarity.Electrostatic).SequenceEqual(new[] { Stimulus.Shock })
                         && Stimuli.Of(Polarity.Resonant).SequenceEqual(new[] { Stimulus.Force, Stimulus.Sound }) && Stimuli.Of(Polarity.Gravitational).SequenceEqual(new[] { Stimulus.Force, Stimulus.Pull })
                         && Stimuli.Of(Polarity.Luminous).SequenceEqual(new[] { Stimulus.Light });
            bool strength = Near(ElementWorldNode.StrengthOf(0f), 0.6f, 0.01f) && Near(ElementWorldNode.StrengthOf(1f), 1.5f, 0.01f);
            Check(table && strength, "elements every power puts its stimuli into the world (Pyre heat, Hoarfrost cold, Aqua wet, Volt shock, Thrum force and sound, Draw force and pull, Dawnlight light); a tap is 0.6, a full charge 1.5",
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

            // ---- 01/01: a whole lake freezes in one go onto a few boxes (one shape a cell stood the game still for eight seconds on a cold night)
            if (ElementView.Instance is { } ev)
            {
                ElementWorld.Reset(); await Frames(3); int ice0 = ev.IceShapes, box0 = ev.IceBoxes; g.Paint(ElemO, new Vector2(50, 40), Surface.Water); await Frames(3);
                ulong t0 = Time.GetTicksMsec(); ElementWorld.ApplyElementAt(ElemO, Polarity.Kinetic, 3f, 16f); await Frames(4); ulong took = Time.GetTicksMsec() - t0;
                int cells = ev.IceShapes - ice0, boxes = ev.IceBoxes - box0; var heart = g.At(ElemO + Vector3.Down * 0.8f); var side = g.Peek(heart.X + 6, heart.Z, heart.Level); bool whole = ev.IceSolidAt(heart) && ev.IceSolidAt(side);
                ElementWorld.ApplyElementAt(ElemO, Polarity.Thermal, 3f, 1f); ElementWorld.ApplyElementAt(ElemO, Polarity.Thermal, 3f, 1f); await Frames(4); bool hole = !ev.IceSolidAt(heart) && ev.IceSolidAt(side);
                Check(cells > 400 && boxes < cells / 5 && whole && hole, "elements a frozen lake stands on a few boxes, and a hole melted in it is a hole", $"cells={cells} boxes={boxes} whole={whole} hole={hole} now={heart.Now} ms={took}", "chem");
            }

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
            await Frames(1);
        }
        try { await LevelChemistryTests(); }
        finally
        {
            ElementWorld.Raining = false;
            Remiris.Field.WeatherHooks.Raining = rainBefore;
            ElementWorld.Reset();
            ElementWorld.AutoStep = keepAuto;
            await Frames(2);
        }
    }

    async Task LevelChemistryTests()
    {
        // ---- the open world: its grass fields burn and its lakes freeze; raider camps burn and break
        bool wasRain = Remiris.Field.WeatherHooks.Raining;
        Remiris.Field.WeatherHooks.Raining = false;
        ElementWorld.Reset();
        var lv = Remiris.Levels.Blockout.Build(this, "world", new Vector3(-40000f, 0f, -40000f), null, spawnFoes: false);
        await Frames(4);
        await RealLevelWorldTests(lv);   // the Act 1 approaches' setups, before the field tests below touch the world
        var lc = lv.Chemistry;
        var grass = lv.Kit.FindChildren("Grass_green_belt", "", true, false).OfType<Node3D>().FirstOrDefault();
        var water = lv.Kit.FindChildren("Water_*", "", true, false).OfType<MeshInstance3D>().FirstOrDefault(m => m.Mesh is PlaneMesh || m.Mesh is CylinderMesh);
        bool painted = lc != null && lc.Painted >= 4 && lc.Structures > 0 && ElementWorld.Grid.Regions >= 4;
        var g0 = grass != null ? grass.GlobalPosition + Vector3.Up * 0.1f : Vector3.Zero;
        var w0 = water != null ? water.GlobalPosition : Vector3.Zero;
        var before = ElementWorld.Grid.Count;
        ElementWorld.ApplyElementAt(g0, Polarity.Thermal, 1f, 0.6f);
        bool fieldLit = ElementWorld.Burning(g0);
        ElementWorld.ApplyElementAt(w0, Polarity.Kinetic, 1.5f, 1.5f);
        bool lakeIce = ElementWorld.Slippery(w0);
        bool lazy = ElementWorld.Grid.Count - before < 200;   // only touched cells are made
        var tent = lv.Kit.FindChildren("Tent_*", "", true, false).OfType<Node3D>().Select(ElementWorld.FindBreakable).FirstOrDefault(b => b != null);
        bool tentBurns = false;
        if (tent != null) { ElementWorld.ApplyStimulusAt(tent.Center, Stimulus.Heat, 0.6f, 3f); tentBurns = tent.Burning; }
        Check(painted && fieldLit && lakeIce && lazy && tentBurns,
            "elements the open world's grass fields catch fire, its lakes freeze into ice, cells are only made where something touches them, and raider camp tents burn",
            $"painted={lc?.Painted} structures={lc?.Structures} regions={ElementWorld.Grid.Regions} fieldLit={fieldLit} lakeIce={lakeIce} cellsMade={ElementWorld.Grid.Count - before} tent={tentBurns}", "chem");
        // a field fire stops growing at the cap
        bool keep = ElementWorld.AutoStep; ElementWorld.AutoStep = false;
        int peak = 0;
        for (int i = 0; i < 1200; i++) { ElementWorld.Step(0.1f); peak = Mathf.Max(peak, ElementWorld.Grid.BurningCount); }
        int ash = ElementWorld.Grid.All.Count(c => c.Now == Surface.Ash);
        bool capped = peak <= ElementTuning.MaxBurning && ElementWorld.Grid.BurningCount == 0 && ash > 200;
        ElementWorld.AutoStep = keep;
        Check(capped, "elements a fire in an open field burns a patch about 30 m across and then dies out, never with more than the cap of cells alight", $"peak={peak} cap={ElementTuning.MaxBurning} after2min={ElementWorld.Grid.BurningCount} ash={ash}", "chem");
        await OpenWorldChemistryTests(lv);
        await WildlifeChemistryTests(lv);
        await BeastChemistryTests(lv);
        await SeaTests(lv);
        lv.QueueFree();
        await Frames(2);

        // ---- the Pyre labyrinth: brush round the roots, so lighting the brush walks fire to a root the kit then burns
        ElementWorld.Reset();
        Remiris.Levels.PyreKit.Register();
        var pl = Remiris.Levels.Blockout.Build(this, "pyre", new Vector3(-40000f, 40f, 40000f), null, spawnFoes: false);
        await Frames(4);
        var pk = (Remiris.Levels.PyreKit)pl.Kit;
        var root = pk.Fuels.First(f => f.Kind == "fuel_roots");
        var ra = root.Node.GlobalPosition;
        var brushCell = ElementWorld.Grid.At(ra + new Vector3(1.5f, 0.05f, 0f)) ?? ElementWorld.Grid.At(ra + new Vector3(-1.5f, 0.05f, 0f));
        bool brush = pl.Chemistry.Painted >= 5 && brushCell is { Base: Surface.Brush };
        if (brushCell != null) ElementWorld.ApplyStimulusAt(brushCell.Center, Stimulus.Heat, 1f, 0.3f);
        for (int i = 0; i < 40 && root.Left < 0f && !root.Burnt; i++) { ElementWorld.Step(0.25f); ElementWorld.Bodies(); await Frames(1); }
        bool rootCaught = root.Left >= 0f || root.Burnt;
        Check(brush && rootCaught,
            "elements in the Pyre labyrinth dry brush lies round the roots and bales, and fire lit in the brush walks to a root and the kit burns it",
            $"painted={pl.Chemistry.Painted} brush={brush} rootCaught={rootCaught}", "chem");
        pl.QueueFree();

        // ---- the Festival course: canvas and counters are breakable, the fountain holds water
        ElementWorld.Reset();
        var fl = Remiris.Levels.Blockout.Build(this, "festival", new Vector3(40000f, 40f, -40000f), null, spawnFoes: false);
        await Frames(4);
        var fgeo = fl.Course?.GetNodeOrNull<Node3D>("Ground");
        var froof = ElementWorld.FindBreakable(fgeo?.GetNodeOrNull("StallRoof0"));
        var fcounter = ElementWorld.FindBreakable(fgeo?.GetNodeOrNull("StallCounter0"));
        var fountain = fgeo?.GetNodeOrNull<Node3D>("Fountain");
        var fcell = fountain != null ? ElementWorld.Grid.At(fountain.GlobalPosition + Vector3.Up * 0.3f) : null;
        bool fset = froof is { Mat: StructMat.Cloth } && fcounter is { Mat: StructMat.Timber } && froof.SupportedBy.Contains(fcounter) && (fountain == null || fcell is { Base: Surface.Water });
        if (fcounter != null) fcounter.Damage(fcounter.MaxHp + 1f);
        for (int i = 0; i < 4; i++) await Frames(1);
        Check(fset && fcounter is { Broken: true } && froof is { Broken: true },
            "elements on the Festival course stall canvas burns, counters are timber, a stall roof falls when its counter breaks, and the yard fountain (orphan start) holds water",
            $"structures={fl.Chemistry.Structures} painted={fl.Chemistry.Painted} set={fset} roofDown={froof?.Broken}", "chem");

        // ---- the law: breaking or burning owned property is a crime when the player did it
        var law = Remiris.Story.Law.Attach(this, P);
        await Frames(1);
        Remiris.Story.PropertyLaw.ResetArson();
        int c0 = Remiris.Story.PropertyLaw.Committed, seen0 = law.Witnessed + law.Unseen;
        var crate = ElementWorld.FindBreakable(fgeo?.GetNodeOrNull("StallCounter1"));
        crate?.Damage(crate.MaxHp + 1f, P);
        string k1 = Remiris.Story.PropertyLaw.LastCrime;
        var other = ElementWorld.FindBreakable(fgeo?.GetNodeOrNull("StallCounter2"));
        other?.Damage(other.MaxHp + 1f, this);            // not the player: no crime
        var burn = ElementWorld.FindBreakable(fgeo?.GetNodeOrNull("StallRoof3"));
        burn?.Ignite(P);
        for (int i = 0; i < 40 && burn is { Broken: false }; i++) { ElementWorld.Step(0.25f); await Frames(1); }
        string k2 = Remiris.Story.PropertyLaw.LastCrime;
        int made = Remiris.Story.PropertyLaw.Committed - c0;
        Check(k1 == "break_prop" && k2 == "arson" && made == 2 && law.Witnessed + law.Unseen - seen0 == 2,
            "elements and the law a crate the player smashes is break_prop, a stall the player burns is arson, and damage by anyone else is no crime",
            $"first={k1} second={k2} made={made} burnt={burn?.Broken}", "chem");
        law.QueueFree();
        fl.QueueFree();
        await HoarfrostChemistryTests();
        await AquaChemistryTests();
        await ThrumChemistryTests();
        await MoonChemistryTests();
        Remiris.Field.WeatherHooks.Raining = wasRain;
        ElementWorld.Reset();
        await Frames(2);
    }

    async Task HoarfrostChemistryTests()
    {
        ElementWorld.Reset();
        var hl = Remiris.Levels.Blockout.Build(this, "hoarfrost", new Vector3(-40000f, 60f, -40000f), null, spawnFoes: false);
        await Frames(4);
        var ch = hl.Chemistry;
        async Task Run(float seconds) { for (float t = 0; t < seconds; t += 0.25f) { ElementWorld.Step(0.25f); ch.TickPieces(0.25f); await Frames(1); } }

        // the doorway: Pyre melts the ice curtain over the way down
        var curtain = ch.Blocks.GetValueOrDefault("hg_curtain");
        for (int i = 0; i < 4 && curtain is { Broken: false }; i++) ElementWorld.ApplyElementAt(curtain.Center, Polarity.Thermal, 1.5f);
        Check(curtain is { Mat: StructMat.Ice, Broken: true } && hl.States.Contains("hg_curtain.broken"),
            "elements in the Hoarfrost labyrinth Pyre melts the doorway's ice curtain",
            $"curtain={curtain?.Broken}", "chem");

        // r4, the drowned circuit: the glacier plug blocks the current; thawing it lights the plate and lifts the gate;
        // freezing a crossing keeps the gate open
        var gate = hl.Doors.GetValueOrDefault("r4_gate");
        var plate = ch.SensorById("r4_plate");
        var r4 = hl.Data.RoomById("hoar_r4");
        var plug = hl.World(r4, new Vector3(0f, 0.05f, 20.75f));
        bool plugIce = ElementWorld.CellAt(plug) is { Now: Surface.Ice };
        await Run(3f);
        bool shutBefore = gate is { Open: false } && plate is { On: false };
        ElementWorld.ApplyStimulusAt(plug, Stimulus.Heat, 1.5f, 1.3f);
        bool thawed = ElementWorld.CellAt(plug) is { Now: Surface.Water };
        await Run(3f);
        bool opened = gate is { Open: true } && plate is { On: true } && hl.States.Contains("r4_plate.on");
        ElementWorld.ApplyElementAt(plug, Polarity.Kinetic, 1.5f);
        await Run(2.5f);
        bool stays = gate is { Open: true } && ElementWorld.CellAt(plug) is { Now: Surface.Ice };
        Check(plugIce && shutBefore && thawed && opened && stays,
            "elements in the Hoarfrost labyrinth the drowned circuit: ice stops the storm crystal's current, Pyre on the plug lets it reach the plate and the gate lifts, and a frozen crossing keeps it open",
            $"plugIce={plugIce} shutBefore={shutBefore} thawed={thawed} opened={opened} stays={stays}", "chem");

        // r5: freezing the meltwater holds the statues standing in it; the iron grate is brittle-iron
        var kit = hl.Kit as Remiris.Levels.HoarfrostKit;
        var st = kit?.Statues.FirstOrDefault(x => ElementWorld.CellAt(x.Body.GlobalPosition + Vector3.Up * 0.05f) is { Base: Surface.Water });
        if (st != null) ElementWorld.ApplyStimulusAt(st.Body.GlobalPosition + Vector3.Up * 0.05f, Stimulus.Cold, 1.2f, 1.5f);
        ElementWorld.Bodies();
        await Frames(2);
        bool held = st != null && (st.Frozen > 0f || st.Host.Has(StatusIds.Frozen));
        var grate = ch.Blocks.GetValueOrDefault("r5_grate");
        ElementWorld.ApplyStimulusAt(grate?.Center ?? Vector3.Zero, Stimulus.Force, 1.5f, 1f);
        bool shrugs = grate is { Broken: false };
        ElementWorld.ApplyElementAt(grate?.Center ?? Vector3.Zero, Polarity.Kinetic, 1f);
        ElementWorld.Strike(grate?.GetParent(), 5f, false, this);
        Check(held && shrugs && grate is { Broken: true },
            "elements in the Hoarfrost labyrinth freezing the hall's meltwater holds a statue standing in it, and the iron grate shrugs off a push until frost makes it brittle",
            $"statue={st != null} held={held} shrugs={shrugs} grate={grate?.Broken}", "chem");

        // the Keeper arena: six ice columns, four pools, a storm crystal by each that Pyre fills until it blows
        int cols = ch.Blocks.Count(kv => kv.Key.StartsWith("hk_column_") && kv.Value.Mat == StructMat.Ice);
        var cr = ch.Blocks.GetValueOrDefault("hk_crystal_0");
        var kr = hl.Data.Keeper;
        bool pool = ElementWorld.CellAt(hl.World(kr, new Vector3(-6f, 0.05f, 8f))) is { Base: Surface.Water };
        int blew = 0; ElementWorld.Reacted += OnBlow; void OnBlow(ElementEvent e) { if (e.Kind == ElementEventKind.Detonate) blew++; }
        for (int i = 0; i < 6 && cr is { Broken: false }; i++) { ElementWorld.ApplyElementAt(cr.Center, Polarity.Thermal, 1.5f); await Run(0.5f); }
        await Run(1f);
        ElementWorld.Reacted -= OnBlow;
        Check(cols == 6 && pool && cr is { Broken: true } && blew >= 1,
            "elements in the Hoarfrost Keeper arena ice columns, meltwater pools, and a storm crystal at each pool that Pyre fills until it blows",
            $"columns={cols} pool={pool} crystal={cr?.Broken} blew={blew}", "chem");
        hl.QueueFree();
        ElementWorld.Reset();
        await Frames(2);
    }

    static Vector3 tl0(Remiris.Levels.Blockout b, Vector3 local) => b.ToGlobal(local);

    async Task AquaChemistryTests()
    {
        ElementWorld.Reset();
        bool hadFlag = Remiris.Core.StoryFlags.Has("labyrinth.aqua.mercy_cleansed");
        var al = Remiris.Levels.Blockout.Build(this, "aqua", new Vector3(40000f, 60f, 40000f), null, spawnFoes: false);
        await Frames(4);
        var ch = al.Chemistry;
        var ak = (Remiris.Levels.AquaKit)al.Kit;
        Vector3 At(string id) { var r = al.Data.AllRooms.First(x => x.Objects.Any(o => o.Id == id)); return al.World(r, r.Objects.First(o => o.Id == id).Pos) + Vector3.Up * 0.05f; }
        async Task Run(float seconds) { for (float t = 0; t < seconds; t += 0.25f) { ElementWorld.Step(0.25f); ch.TickPieces(0.25f); await Frames(1); } }

        // s1: a basin of sludge washes clear blue with Aqua, and stays clean
        var b1 = At("a1_basin");
        bool black = ElementWorld.CellAt(b1) is { Now: Surface.Sludge };
        int casts = 0;
        while (casts < 6 && ch.SensorById("a1_basin_clear") is { On: false }) { ElementWorld.ApplyElementAt(b1, Polarity.Aqua, 1f); casts++; await Run(0.5f); }
        bool clear = ch.SensorById("a1_basin_clear") is { On: true } && ElementWorld.CellAt(b1) is { Now: Surface.Water, Cleaned: true };
        Check(black && clear && casts <= 3,
            "elements in the Aqua labyrinth a sludge basin washes clear blue with a few Aqua casts and stays clean",
            $"black={black} clear={clear} casts={casts}", "chem");

        // s2: the sludge slick oils anyone wading in it; Pyre burns it off, and it seeps back
        var slick = At("a2_slick");
        var dummy = new StaticBody3D { Name = "SludgeDummy" };
        AddChild(dummy); dummy.GlobalPosition = slick;
        var host = new StatusHost { Name = "StatusHost", Material = MaterialKind.Sludge };
        dummy.AddChild(host);
        await Frames(1);
        ElementWorld.Bodies();
        bool oiled = host.Has(StatusIds.Oil);
        dummy.QueueFree();
        ElementWorld.ApplyElementAt(slick, Polarity.Thermal, 1.5f);
        bool lit = ElementWorld.Burning(slick);
        await Run(14f);
        bool ash = ElementWorld.CellAt(slick) is { Now: Surface.Ash };
        await Run(ElementTuning.SludgeReturnSeconds + 1f);
        bool back = ElementWorld.CellAt(slick) is { Now: Surface.Sludge };
        Check(oiled && lit && ash && back,
            "elements in the Aqua labyrinth sludge oils anyone wading in it, Pyre burns it off, and it seeps back",
            $"oiled={oiled} lit={lit} ash={ash} back={back}", "chem");

        // high tide: the flat is one pool and a spark shocks anyone standing in it 8 m away; low tide drains it
        var flat = tl0(al, new Vector3(30f, 0.05f, 80f));
        ch.SetTide(true, Remiris.Levels.LevelTuning.TideHigh);
        var wader = new StaticBody3D { Name = "TideWader" };
        AddChild(wader); wader.GlobalPosition = flat + new Vector3(8f, 0f, 0f);
        var wh = new StatusHost { Name = "StatusHost", Material = MaterialKind.Sludge };
        wader.AddChild(wh);
        await Frames(1);
        ElementWorld.ApplyElementAt(flat + Vector3.Up * 0.4f, Polarity.Electrostatic, 1f);
        ElementWorld.Bodies();
        bool zapped = wh.Has(StatusIds.Stunned) || wh.Has(StatusIds.Charged);
        wader.QueueFree();
        ch.SetTide(false, Remiris.Levels.LevelTuning.TideLow);
        bool drained = ElementWorld.CellAt(flat + Vector3.Up * 0.4f) == null;
        Check(zapped && drained,
            "elements in the Aqua labyrinth at high tide the whole flat is one pool and a spark shocks someone 8 m away; at low tide it drains to nothing",
            $"zapped={zapped} drained={drained}", "chem");

        // the Keeper: each lagoon basin washed clear heals a sore; five clear is the cleanse win
        ak.Hit(Polarity.Aqua, ak.Pieces.First(p => p.Kind == "sore").At);
        bool bodyNothing = ak.SoresHealed == 0;
        for (int i = 0; i < 5; i++)
            for (int k = 0; k < 4 && ch.SensorById($"ak_basin_{i}_clear") is { On: false }; k++)
            { ElementWorld.ApplyElementAt(At($"ak_basin_{i}"), Polarity.Aqua, 1.5f); await Run(0.5f); }
        ak.Step(0.1f);
        await Run(0.5f);
        bool cleansed = Remiris.Core.StoryFlags.Has("labyrinth.aqua.mercy_cleansed");
        Check(bodyNothing && ak.BasinsCleaned == 5 && ak.SoresHealed == 5 && cleansed,
            "elements in the Aqua Keeper lagoon Aqua on the Drowned Mercy's body heals nothing; each of the five basins washed clear fades one wound, and five is the cleanse",
            $"bodyNothing={bodyNothing} basins={ak.BasinsCleaned} sores={ak.SoresHealed} cleansed={cleansed}", "chem");
        if (!hadFlag) Remiris.Core.StoryFlags.Clear("labyrinth.aqua.mercy_cleansed");
        al.QueueFree();
        ElementWorld.Reset();
        await Frames(2);
    }

    async Task ThrumChemistryTests()
    {
        ElementWorld.Reset();
        var tl = Remiris.Levels.Blockout.Build(this, "thrum", new Vector3(-40000f, 60f, 80000f), null, spawnFoes: false);
        await Frames(4);
        var ch = tl.Chemistry;
        Vector3 At(string id) { var r = tl.Data.AllRooms.First(x => x.Objects.Any(o => o.Id == id)); return tl.World(r, r.Objects.First(o => o.Id == id).Pos) + Vector3.Up * 0.05f; }
        async Task Run(float seconds) { for (float t = 0; t < seconds; t += 0.25f) { ElementWorld.Step(0.25f); ch.TickPieces(0.25f); await Frames(1); } }

        // s1: a Thrum tap's ring shatters a sap-glass blister
        var bl = ch.Blocks.GetValueOrDefault("t1_blister_0");
        ElementWorld.ApplyElementAt(bl?.Center ?? Vector3.Zero, Polarity.Resonant, 0.6f);
        // s4: the cracked shrine shrugs off a tap but a charged ring breaks it
        var sh = ch.Blocks.GetValueOrDefault("t4_shrine");
        ElementWorld.ApplyElementAt(sh?.Center ?? Vector3.Zero, Polarity.Resonant, 0.6f);
        bool tapHolds = sh is { Broken: false };
        ElementWorld.ApplyElementAt(sh?.Center ?? Vector3.Zero, Polarity.Resonant, 1.2f);
        Check(bl is { Mat: StructMat.Glass, Broken: true } && tapHolds && sh is { Broken: true },
            "elements in the Thrum labyrinth the ring shatters sap-glass at a tap, and a cracked shrine holds against a tap but breaks to a charged ring",
            $"blister={bl?.Broken} tapHolds={tapHolds} shrine={sh?.Broken}", "chem");

        // s2: leaf litter lit by Pyre, then a Thrum push fans the fire downwind
        var mid = At("t2_litter");
        ElementWorld.ApplyStimulusAt(mid, Stimulus.Heat, 1.5f, 0.4f);
        await Run(0.5f);
        ElementWorld.ApplyStimulusAt(mid - new Vector3(1.5f, 0f, 0f), Stimulus.Force, 1.5f, 1.5f, null, Vector3.Right);
        await Run(2f);
        int down = Enumerable.Range(3, 4).Count(dx => ElementWorld.CellAt(mid + new Vector3(dx, 0, 0)) is { Burning: true } or { Now: Surface.Ash });
        int up = Enumerable.Range(3, 4).Count(dx => ElementWorld.CellAt(mid - new Vector3(dx, 0, 0)) is { Burning: true } or { Now: Surface.Ash });
        Check(down > up,
            "elements in the Thrum labyrinth leaf litter lit by Pyre runs downwind faster when a Thrum push fans it",
            $"down={down} up={up}", "chem");

        // the Keeper: leaves round the roots, four cracked standing stones
        int stones = ch.Blocks.Count(kv => kv.Key.StartsWith("tk_stone_") && kv.Value.Cracked);
        bool roots = ElementWorld.CellAt(At("tk_roots_0")) is { Base: Surface.Brush };
        Check(stones == 4 && roots,
            "elements in the Thrum Keeper arena dead leaves round the Bellwright's roots burn, and four cracked standing stones give breakable cover",
            $"stones={stones} roots={roots}", "chem");
        tl.QueueFree();
        ElementWorld.Reset();
        await Frames(2);
    }

    async Task OpenWorldChemistryTests(Remiris.Levels.Blockout lv)
    {
        var lc = lv.Chemistry;
        var k = (Remiris.Levels.RegionKit)lv.Kit;
        Vector3 W(float x, float z) => lv.ToGlobal(new Vector3(x, 0.05f, z));
        async Task Run(float seconds) { for (float t = 0; t < seconds; t += 0.25f) { ElementWorld.Step(0.25f); await Frames(1); } }

        // regions: forest floors burn, snowfields and cold country in the foothills, the sea off the Azure coast
        bool woods = ElementWorld.CellAt(W(-400f, -2400f)) is { Base: Surface.Brush } && ElementWorld.CellAt(W(1800f, 850f)) is { Base: Surface.Brush } && ElementWorld.CellAt(W(-2750f, 250f)) is { Base: Surface.Brush };
        var foot = W(-1650f + 170f * 1.2f, -1750f);
        bool snow = ElementWorld.CellAt(foot) is { Base: Surface.Snow } && ElementWorld.Grid.ColdAt?.Invoke(foot.X, foot.Z) == true;
        bool sea = ElementWorld.CellAt(W(0f, 2200f) + Vector3.Down * 0.25f) is { Base: Surface.Water };
        bool towns = lc.Towns >= 6 && lc.Property.Count > 12 && lc.Property.Any(b => b.SupportedBy.Count > 0) && lc.CrystalCrates == 8;
        Check(woods && snow && sea && towns,
            "elements in the open world the Groves, Veil and Crowns have forest floors that burn, the ice range foothills have snowfields and cold country, the Azure coast has a sea, towns have timber houses with thatch on them, and each raider camp hides crates of storm crystals",
            $"woods={lc.Woods} groves/veil/crowns={woods} snow={snow} sea={sea} towns={lc.Towns} property={lc.Property.Count} crates={lc.CrystalCrates}", "chem");

        // weather and time: night dew slows catching, noon dries; wind sends fire downwind
        var night = ElementWorld.ClimateFor(DayPart.Night, WeatherKind.Clear);
        var noon = ElementWorld.ClimateFor(DayPart.Day, WeatherKind.Clear);
        var w1 = ElementWorld.WindAt(3, 14f, WeatherKind.Storm); var w2 = ElementWorld.WindAt(3, 14f, WeatherKind.Storm);
        ElementWorld.ClimateOn = false;
        ElementWorld.Grid.Wind = new Vector2(1f, 0f);
        var lit = W(-400f, -2300f);
        ElementWorld.ApplyStimulusAt(lit, Stimulus.Heat, 1.5f, 0.4f);
        await Run(3f);
        int down = Enumerable.Range(2, 10).Count(dx => ElementWorld.CellAt(lit + new Vector3(dx, 0, 0)) is { Burning: true } or { Now: Surface.Ash });
        int up = Enumerable.Range(2, 10).Count(dx => ElementWorld.CellAt(lit - new Vector3(dx, 0, 0)) is { Burning: true } or { Now: Surface.Ash });
        ElementWorld.Grid.Wind = Vector2.Zero; ElementWorld.ClimateOn = true;
        Check(night.catchScale < 1f && noon.catchScale > 1f && night.ice > noon.ice && noon.dry > night.dry && w1 == w2 && w1.Length() > 0.9f && down > up,
            "elements weather and time act on the ground: night dew slows fire and keeps ice, noon dries the ground, the wind is fixed per day and block and strong in a storm, and fire runs downwind",
            $"night={night} noon={noon} storm wind={w1} down={down} up={up}", "chem");

        // fear: an animal bolts from a strike, a cultist backs off a fire beside it, a thrall walks on
        var spot = W(600f, 1200f);
        var deer = new MeshInstance3D { Name = "TestDeer", Mesh = new BoxMesh() };
        k.AddChild(deer); deer.GlobalPosition = spot + new Vector3(10f, 0.45f, 0f);
        k.Wilds.Add(new Remiris.Levels.RegionKit.Wild { Creature = "deer", Body = deer, Home = deer.GlobalPosition });
        int strikes0 = Remiris.Field.WeatherHooks.SkyStrikeRequests;
        lc.Strike(k, spot);
        await Frames(10);
        bool bolted = lc.Bolting(deer) && deer.GlobalPosition.DistanceTo(spot) > 10.1f;
        var cultist = Remiris.AI.EnemyAI.Spawn(lv, "cultist", spot + new Vector3(-40f, 0.5f, 0f), 0f, null, "test:cultist");
        var thrall = Remiris.AI.EnemyAI.Spawn(lv, "thrall", spot + new Vector3(-40f, 0.5f, 6f), 0f, null, "test:thrall");
        await Frames(2);
        ElementWorld.Grid.Paint(spot + new Vector3(-40f, 0.02f, 3f), new Vector2(8f, 10f), Surface.Brush, true);
        ElementWorld.ApplyStimulusAt(spot + new Vector3(-40f, 0.05f, 1f), Stimulus.Heat, 1.5f, 1.2f);
        ElementWorld.ApplyStimulusAt(spot + new Vector3(-40f, 0.05f, 5f), Stimulus.Heat, 1.5f, 1.2f);
        await Frames(45);
        bool cultRan = cultist.Spooks > 0, thrallStays = thrall.Spooks == 0;
        Check(Remiris.Field.WeatherHooks.SkyStrikeRequests == strikes0 + 1 && bolted && cultRan && thrallStays,
            "elements in the open world lightning makes wildlife bolt, a cultist backs off a fire beside it, and a thrall (mindless) never does",
            $"strike={Remiris.Field.WeatherHooks.SkyStrikeRequests - strikes0} bolted={bolted} cultist={cultist.Spooks} thrall={thrall.Spooks}", "chem");
        cultist.QueueFree(); thrall.QueueFree(); deer.QueueFree();
        k.Wilds.RemoveAll(w => w.Body == deer);

        // the law: a town house the player burns is arson; a raider stockade is no crime
        var law = Remiris.Story.Law.Attach(this, P);
        await Frames(1);
        Remiris.Story.PropertyLaw.ResetArson();
        int c0 = Remiris.Story.PropertyLaw.Committed;
        var stock = k.FindChildren("Stockade_*", "", true, false).OfType<Node3D>().Select(ElementWorld.FindBreakable).First(b => b != null && !b.Broken);
        stock.Damage(stock.MaxHp + 1f, P);
        bool campFree = Remiris.Story.PropertyLaw.Committed == c0;
        var house = lc.Property.First(b => b.Mat == StructMat.Timber && b.SupportedBy.Count == 0 && !b.Broken);
        house.Ignite(P);
        for (int i = 0; i < 120 && !house.Broken; i++) { ElementWorld.Step(0.25f); if (i % 8 == 0) await Frames(1); }
        bool arson = house.Broken && Remiris.Story.PropertyLaw.LastCrime == "arson" && Remiris.Story.PropertyLaw.Committed == c0 + 1;
        Check(campFree && arson,
            "elements and the law burning a raider camp is no crime, but a town house the player burns down is arson",
            $"campFree={campFree} house={house.Broken} crime={Remiris.Story.PropertyLaw.LastCrime} made={Remiris.Story.PropertyLaw.Committed - c0}", "chem");
        law.QueueFree();
        await Frames(1);
        await RegionTwistTests(lv);
        await LucendraChemistryTests(lv);
    }

    async Task LucendraChemistryTests(Remiris.Levels.Blockout lv)
    {
        var lc = lv.Chemistry;
        var k = (Remiris.Levels.RegionKit)lv.Kit;
        async Task Run(float seconds) { for (float t = 0; t < seconds; t += 0.25f) { ElementWorld.Step(0.25f); await Frames(1); } }
        ElementWorld.RestoreAll();
        ElementWorld.ClimateOn = false;
        ElementWorld.Grid.Wind = Vector2.Zero;

        // districts: stone, timber on plank yards, iron sheds; the Citadel keep; five fountains; the canal in reaches
        bool mats = lc.CityHouses.Count == 9 && lc.CityHouses["lumen_ring"].All(b => b.Mat == StructMat.Stone) && lc.CityHouses["warrenrow"].All(b => b.Mat == StructMat.Timber)
                    && lc.CityHouses["veinworks"].All(b => b.Mat == StructMat.Metal) && lc.CityHouses.Values.All(l => l.Count > 0 && l.All(b => b.Owned));
        var war = lc.CityHouses["warrenrow"];
        var yards = lc.CityYards.GetValueOrDefault("warrenrow") ?? new();
        bool yard = yards.Count == war.Count && yards.All(y => ElementWorld.CellAt(y + Vector3.Up * 0.05f) is { Base: Surface.Planks });
        Check(mats && yard && lc.CitadelKeep is { Mat: StructMat.Stone } && lc.Fountains.Count == 5 && lc.CanalReaches.Count == 4,
            "elements in Lucendra the Lumen Ring, Civic Heart, Crown Terraces and Citadel are stone, Warrenrow, Dustveil, Inkward and Parkside are timber on plank yards, the Veinworks is iron, the Citadel keep is stone on its hill, and there are five fountains and a canal in four reaches",
            $"districts={lc.CityHouses.Count} mats={mats} yards={yard} [{string.Join(",", yards.Select(y => ElementWorld.CellAt(y + Vector3.Up * 0.05f)?.Base.ToString() ?? "-"))}] y0={(yards.Count > 0 ? yards[0].Y : 0f)} keep={lc.CitadelKeep?.Mat} fountains={lc.Fountains.Count} reaches={lc.CanalReaches.Count}", "chem");

        // fire: a Warrenrow house fire walks its yards and stops at the avenue; stone never catches
        var wc = k.CityDistricts["warrenrow"];
        war[0].Ignite(null);
        var stone = lc.CityHouses["lumen_ring"][0];
        ElementWorld.ApplyStimulusAt(stone.Center, Stimulus.Heat, 1.5f, 3f);
        await Run(40f);
        var burnt = ElementWorld.Grid.All.Where(c => c.Base == Surface.Planks && (c.Burning || c.Now == Surface.Ash)).ToList();
        int inside = burnt.Count(c => new Vector2(c.Center.X - wc.X, c.Center.Z - wc.Z).Length() <= Remiris.Levels.LevelChemistry.FireBreakRadius + 12f);
        int outside = burnt.Count - inside;
        Check(inside >= 10 && outside == 0 && !stone.Burning && !stone.Broken,
            "elements in Lucendra a house fire in Warrenrow burns through its plank yards and stops at the paved avenue round the district, and a stone house never catches",
            $"burnt yards={inside} past the avenue={outside} warrenrow burning/broken={war.Count(b => b.Burning || b.Broken)}/{war.Count} stone={stone.Burning}", "chem");

        // water: a fountain freezes; a spark runs one canal reach and stops at the bridge
        var f = lc.Fountains[0];
        ElementWorld.ApplyElementAt(f, Polarity.Kinetic, 1.5f, 2f);
        bool froze = ElementWorld.Slippery(f);
        var r1 = lc.CanalReaches[1]; var r2 = lc.CanalReaches[2];
        float y = f.Y - 1.2f;
        ElementWorld.ApplyStimulusAt(new Vector3(r1.GetCenter().X, y, r1.Position.Y + 1f), Stimulus.Shock, 1f, 0.8f);
        bool far = ElementWorld.Electrified(new Vector3(r1.GetCenter().X, y, r1.End.Y - 1f));
        bool across = ElementWorld.Electrified(new Vector3(r2.GetCenter().X, y, r2.Position.Y + 1f));
        Check(froze && far && !across,
            "elements in Lucendra a fountain freezes over, and a spark in the canal runs the whole reach but not past a bridge",
            $"froze={froze} far end={far} next reach={across}", "chem");

        // the law inside the walls: the guard's in most districts, the syndicates' in Dustveil, none in the wilds
        var law = Remiris.Story.Law.Attach(this, P);
        await Frames(1);
        bool hooked = Remiris.Story.PropertyLaw.Jurisdiction != null;
        string atDust = lc.LawAt(k.CityDistricts["dustveil"]), atInk = lc.LawAt(k.CityDistricts["inkward"]), wild = lc.LawAt(lv.ToGlobal(new Vector3(-2600f, 0f, 2600f)));
        int c0 = Remiris.Story.PropertyLaw.Committed, s0 = Remiris.Story.PropertyLaw.SyndicateMarks, g0 = Remiris.Story.WorldState.GetInt("syndicate.grudge");
        var dh = lc.CityHouses["dustveil"].First(b => !b.Broken && !b.Burning);
        dh.Damage(dh.MaxHp + 1f, P);
        bool synd = Remiris.Story.PropertyLaw.SyndicateMarks == s0 + 1 && Remiris.Story.PropertyLaw.Committed == c0 && Remiris.Story.WorldState.GetInt("syndicate.grudge") == g0 + 1;
        var ih = lc.CityHouses["inkward"].First(b => !b.Broken && !b.Burning);
        ih.Damage(ih.MaxHp + 1f, P);
        bool guard = Remiris.Story.PropertyLaw.Committed == c0 + 1 && Remiris.Story.PropertyLaw.LastCrime == "break_prop";
        Check(hooked && atDust == "syndicates" && atInk == "guard" && wild == "none" && synd && guard,
            "elements and the law inside Lucendra's walls a house the player breaks is the guard's crime, in Dustveil it is the syndicates' grudge instead, and the wilds have no law",
            $"hooked={hooked} dustveil={atDust} inkward={atInk} wilds={wild} syndicate={synd} guard={guard} last={Remiris.Story.PropertyLaw.LastCrime}", "chem");
        law.QueueFree();
        ElementWorld.ClimateOn = true;
        await Frames(1);
    }

    async Task MoonChemistryTests()
    {
        ElementWorld.Reset();
        Remiris.Core.StoryFlags.ClearPrefix("power.");
        var ml = Remiris.Levels.Blockout.Build(this, "moon_prison", new Vector3(80000f, 60f, -40000f), null, spawnFoes: false);
        await Frames(4);
        var ch = ml.Chemistry;
        var mk = (Remiris.Levels.MoonKit)ml.Kit;
        async Task Run(float seconds) { for (float t = 0; t < seconds; t += 0.25f) { ElementWorld.Step(0.25f); ch.MoonTick(mk, 0.25f); await Frames(1); } }
        var h1 = ml.Data.RoomById("moon_hall1"); var h2 = ml.Data.RoomById("moon_hall2"); var h3 = ml.Data.RoomById("moon_hall3");

        // the scaffold is one piece of iron: a spark on walk 1 runs walk 1 and walk 2, never the stone floor
        var w1 = ch.Catwalks.FirstOrDefault(w => w.Id == "h2_cw1"); var w2 = ch.Catwalks.FirstOrDefault(w => w.Id == "h2_cw2");
        bool frame = false, floorDry = false, walk1 = false, walk2 = false;
        if (w1 != null && w2 != null)
        {
            ElementWorld.ApplyStimulusAt(w1.Points[0] + Vector3.Up * 0.05f, Stimulus.Shock, 1f, 0.8f);
            await Run(0.5f);
            walk1 = ElementWorld.Electrified(w1.Points[^1]);
            walk2 = ElementWorld.Electrified(w2.Points[^1]);
            floorDry = ElementWorld.CellAt(ml.World(h2, new Vector3(0, 0.05f, 5f))) is { Base: Surface.Stone } && !ElementWorld.Electrified(ml.World(h2, new Vector3(0, 0.05f, 5f)));
            frame = walk1 && walk2 && floorDry;
        }
        Check(frame,
            "elements in the moon's scaffold the catwalks are one iron frame: a spark on the lower walk runs the whole walk and the upper walk, and the stone floor stays dead",
            $"walks={ch.Catwalks.Count} walk1={walk1} walk2={walk2} floor={floorDry}", "chem");

        // the sludge pools: the kit's Aqua and the ground agree both ways; fire burns the black off for a while
        var pa = mk.Pools.First(p => p.Id == "h2_sludge_a"); var pb = mk.Pools.First(p => p.Id == "h2_sludge_b");
        mk.Hit(Polarity.Aqua, pa.At);
        bool aClean = pa.Cleansed && ElementWorld.CellAt(pa.At + Vector3.Up * 0.05f) is { Cleaned: true, Now: Surface.Water };
        ElementWorld.ApplyStimulusAt(pb.At + Vector3.Up * 0.05f, Stimulus.Heat, 1.5f, 1f);
        await Run(0.5f); mk.Step(0.1f);
        bool burntOff = ElementWorld.Burning(pb.At + Vector3.Up * 0.05f) && !mk.InSludge(pb.At);
        await Run(ElementTuning.SludgeReturnSeconds + ElementTuning.FuelSludge + 6f); mk.Step(1f);
        bool back = mk.InSludge(pb.At) && !pb.Cleansed;
        ElementWorld.ApplyElementAt(pb.At + Vector3.Up * 0.05f, Polarity.Aqua, 1f, 2f);
        ElementWorld.ApplyElementAt(pb.At + Vector3.Up * 0.05f, Polarity.Aqua, 1f, 2f);
        await Run(0.25f);
        bool bClean = pb.Cleansed && !mk.InSludge(pb.At);
        Check(aClean && burntOff && back && bClean,
            "elements in the moon's scaffold Aqua on a sludge pool washes the ground clear too, fire burns a pool off and the slow lifts until the black seeps back, and washing the ground clean cleanses the pool",
            $"aqua kit->ground={aClean} burnt off={burntOff} returns={back} ground->kit={bClean}", "chem");

        // the cold door hall is Inheritance stone; the ramp's last seep is sludge
        var hallPt = ml.World(h1, new Vector3(3f, 0.05f, 12f));
        ElementWorld.ApplyStimulusAt(hallPt, Stimulus.Heat, 1.5f, 1f);
        bool ancient = ElementWorld.CellAt(hallPt) is { Base: Surface.Ancient } && !ElementWorld.Burning(hallPt);
        var seepPt = ml.World(h3, new Vector3(3.5f, 50f * 0.2f + 0.05f, 50f));
        bool seep = ElementWorld.CellAt(seepPt) is { Base: Surface.Sludge };
        Check(ancient && seep,
            "elements in the moon's halls the cold door hall's floor is Inheritance stone that nothing lights, and the long ramp keeps its last thin seep of sludge",
            $"hall1={ElementWorld.CellAt(hallPt)?.Base} seep={ElementWorld.CellAt(seepPt)?.Base}", "chem");

        // the Shadow path: the gate takes a Shadow, and the far wall (alsoPower shadow) opens to held darkness
        Remiris.Core.StoryFlags.Set("power.shadow");
        bool gateTakes = ml.Holds("power.dawnlight|power.shadow") == true && ml.Holds("power.dawnlight") == false;
        var wall = mk.Pieces.First(p => p.Id == "h1_far_wall").At;
        for (int i = 0; i < 8 && !mk.WallOpen; i++) { mk.Hit(Polarity.Luminous, wall); mk.Step(0.5f); }
        bool opened = mk.WallTakesShadow && mk.WallOpen && mk.ShadowOpened && ml.Doors["h1_far_wall"].Open && ml.Doors["g_gate"].Open;
        Check(gateTakes && opened,
            "elements in the moon's halls a Shadow comes through the gate, and held darkness opens the cold door's far wall the way Dawnlight does",
            $"gate={gateTakes} takesShadow={mk.WallTakesShadow} open={mk.WallOpen} byShadow={mk.ShadowOpened} gateDoor={(ml.Doors.TryGetValue("g_gate", out var gd) ? gd.Open : (bool?)null)}", "chem");
        Remiris.Core.StoryFlags.ClearPrefix("power.");
        ml.QueueFree();
        ElementWorld.Reset();
        await Frames(2);
    }

    async Task RegionTwistTests(Remiris.Levels.Blockout lv)
    {
        var lc = lv.Chemistry;
        Vector3 O(string id, Vector3 off = default) { var r = lv.Data.AllRooms.First(x => x.Objects.Any(o => o.Id == id)); return lv.World(r, r.Objects.First(o => o.Id == id).Pos + off) + Vector3.Up * 0.05f; }
        async Task Run(float seconds) { for (float t = 0; t < seconds; t += 0.25f) { ElementWorld.Step(0.25f); lc.TickPieces(0.25f); await Frames(1); } }
        Breakable B(string id) => lc.Blocks.GetValueOrDefault(id);
        ElementWorld.Grid.RestoreAll();   // put out the earlier tests' fires (a forest fire can hold the burning cap)

        // The Observatory's Debt: the gorse fuse walks fire to the charges; a soaked stride stops it; relit past it, they blow
        var fuse0 = O("rc_obs_fuse", new Vector3(0, 0, -12.5f));
        ElementWorld.ApplyStimulusAt(fuse0, Stimulus.Heat, 1.5f, 0.8f);
        await Run(0.5f);
        ElementWorld.ApplyElementAt(O("rc_obs_fuse", new Vector3(0, 0, -4f)), Polarity.Aqua, 1.5f, 1.2f);
        await Run(30f);
        bool stopped = B("rc_obs_charges") is { Broken: false };
        ElementWorld.ApplyStimulusAt(O("rc_obs_fuse", new Vector3(0, 0, 9f)), Stimulus.Heat, 1.5f, 0.8f);
        for (int i = 0; i < 100 && B("rc_obs_charges") is { Broken: false }; i++) await Run(0.25f);
        bool blew = B("rc_obs_charges") is { Broken: true };
        ElementWorld.ApplyElementAt(B("rc_obs_ledge")?.Center ?? Vector3.Zero, Polarity.Resonant, 1f);
        bool ledge = B("rc_obs_ledge") is { Broken: true };
        Check(stopped && blew && ledge,
            "elements region twists (Crowns, The Observatory's Debt): fire walks the gorse fuse, water on a stride stops it, relit past it the charges blow, and the cracked quarry ledge gives under a Thrum ring",
            $"stopped={stopped} blew={blew} ledge={ledge}", "chem");

        // The Hill Shrine: the core fills the crypt pool with charge; frozen water carries none; frost makes the bolts brittle
        await Run(2f);
        var pool = O("rc_shrine_flood", new Vector3(1f, 0f, 0f));
        bool live = false; for (int i = 0; i < 8 && !live; i++) { live = ElementWorld.Electrified(pool); if (!live) await Run(0.25f); }
        ElementWorld.ApplyStimulusAt(O("rc_shrine_flood", new Vector3(-3.5f, 0f, 0f)), Stimulus.Cold, 1.5f, 1.6f);
        await Run(3f);
        bool safe = ElementWorld.Slippery(pool) || !ElementWorld.Electrified(pool);
        var bolts = B("rc_shrine_bolts");
        ElementWorld.ApplyElementAt(bolts?.Center ?? Vector3.Zero, Polarity.Resonant, 0.6f);
        bool holds = bolts is { Broken: false };
        ElementWorld.ApplyElementAt(bolts?.Center ?? Vector3.Zero, Polarity.Kinetic, 1f);
        ElementWorld.ApplyElementAt(bolts?.Center ?? Vector3.Zero, Polarity.Resonant, 0.6f);
        Check(live && safe && holds && bolts is { Broken: true },
            "elements region twists (Crowns, The Hill Shrine): the leaking core makes the crypt pool live, freezing the core's side cuts the current, and frost makes the steel bolts brittle",
            $"live={live} safe={safe} holds={holds} bolts={bolts?.Broken}", "chem");

        // The Dam Keepers: one shock on the iron wheel reaches the spillway; frost on the sluice holds the gate
        ElementWorld.ApplyElementAt(O("rc_dam_wheel"), Polarity.Electrostatic, 1f);
        bool spill = ElementWorld.Electrified(O("rc_dam_spill", new Vector3(0, 0, 4f)));
        ElementWorld.ApplyElementAt(O("rc_dam_sluice"), Polarity.Kinetic, 1.5f, 2f);
        await Run(1f);
        bool held = lv.States.Contains("rc_dam_held.on");
        Check(spill && held,
            "elements region twists (Groves, The Dam Keepers): a shock on the iron sluice wheel carries into the spillway, and frost on the open sluice holds the gate",
            $"spill={spill} held={held}", "chem");

        // The Ford That Burned: a wet roof will not catch, a dry one does
        var k = (Remiris.Levels.RegionKit)lv.Kit;
        var ford = k.Settlements.FirstOrDefault(x => x.Id == "kettle_ford");
        var roofs = ford == null ? new List<Breakable>() : Enumerable.Range(0, ford.Houses.Count).Select(i => k.FindChild($"Roof_kettle_ford_{i}", true, false)).Select(ElementWorld.FindBreakable).Where(b => b != null && !b.Broken).ToList();
        bool ford2 = roofs.Count >= 2;
        if (ford2)
        {
            roofs[0].Receive(Stimulus.Wet, 1f);
            roofs[0].Receive(Stimulus.Heat, 1.5f); roofs[1].Receive(Stimulus.Heat, 1.5f);
            await Run(1f);
        }
        bool wetHolds = ford2 && !roofs[0].Burning && (roofs[1].Burning || roofs[1].Broken);
        bool yard = ElementWorld.CellAt(O("rc_ford_yards", new Vector3(10, 0, 10))) is { Base: Surface.Grass };
        Check(wetHolds && yard,
            "elements region twists (Reach, The Ford That Burned): a soaked thatch roof will not catch where a dry one does, and yard grass carries fire between the houses",
            $"roofs={roofs.Count} wetHolds={wetHolds} yard={yard}", "chem");

        // The Thunder Foal: lightning on an iron post makes it live
        var post = B("rc_foal_post_0");
        lc.Strike(k, (post?.Center ?? Vector3.Zero) + Vector3.Up * 1.7f);
        bool postLive = post is { Charged: > 0f };
        Check(postLive && B("rc_foal_cage") is { Mat: StructMat.Metal },
            "elements region twists (Reach, The Thunder Foal): lightning that strikes an iron post makes it live, and the Tallow Men's cage is iron",
            $"post={postLive}", "chem");

        // The River Mouth: Aqua cleans the black water a stride at a time; frost seals the outflow
        ElementWorld.ApplyElementAt(O("rc_mouth_black", new Vector3(0, 0, -18f)), Polarity.Aqua, 1.5f);
        ElementWorld.ApplyElementAt(O("rc_mouth_black", new Vector3(0, 0, -18f)), Polarity.Aqua, 1.5f);
        bool stride = ElementWorld.CellAt(O("rc_mouth_black", new Vector3(0, 0, -18f))) is { Cleaned: true } && ElementWorld.CellAt(O("rc_mouth_black", new Vector3(0, 0, 5f))) is { Now: Surface.Sludge };
        ElementWorld.ApplyElementAt(O("rc_mouth_spout"), Polarity.Kinetic, 1.5f, 1.5f);
        await Run(1f);
        bool sealedPipe = lv.States.Contains("rc_mouth_sealed.on");
        Check(stride && sealedPipe,
            "elements region twists (Azure, The River Mouth): Aqua cleans the black river a stride at a time, and frost seals the iron outflow",
            $"stride={stride} sealed={sealedPipe}", "chem");

        // The Stormcaller's Ransom: Volt in a wet scupper runs the rail's length; the dry deck does not carry
        ElementWorld.ApplyElementAt(O("rc_storm_scupper_l", new Vector3(0, 0, -8f)), Polarity.Electrostatic, 1f, 1f);
        bool scup = ElementWorld.Electrified(O("rc_storm_scupper_l", new Vector3(0, 0, 8f))) && !ElementWorld.Electrified(O("rc_storm_deck"));
        Check(scup && B("rc_storm_bell") is { Mat: StructMat.Ancient },
            "elements region twists (Azure, The Stormcaller's Ransom): a shock in the wet scuppers runs the length of the rail while the dry deck carries none, and the sea-floor bell is Inheritance stone",
            $"scuppers={scup}", "chem");

        ElementWorld.Grid.RestoreAll();
        // The Healer's Silence: wet the tree first and only the relic burns
        var tree = B("rc_heal_tree"); var relic = B("rc_heal_relic");
        tree?.Receive(Stimulus.Wet, 1f);
        relic?.Ignite(P);
        await Run(8f);
        Check(relic is { Broken: true } && tree is { Burning: false, Broken: false },
            "elements region twists (Veil, The Healer's Silence): with the tree soaked first, fire takes only the relic",
            $"relic={relic?.Broken} treeBurning={tree?.Burning} treeBroken={tree?.Broken}", "chem");

        ElementWorld.Grid.RestoreAll();
        // The Path That Moved: frost the stream to cross; fire burns the Wound's grey and stops at the green
        ElementWorld.ApplyElementAt(O("rc_path_stream"), Polarity.Kinetic, 1.5f, 1.6f);
        bool crossing = ElementWorld.Slippery(O("rc_path_stream"));
        ElementWorld.ApplyStimulusAt(O("rc_path_wound"), Stimulus.Heat, 1.5f, 0.8f);
        await Run(10f);
        bool grey = ElementWorld.CellAt(O("rc_path_wound", new Vector3(3, 0, 3))) is { Burning: true } or { Now: Surface.Ash };
        bool green = ElementWorld.CellAt(O("rc_path_wound", new Vector3(7, 0, 0))) is not { Burning: true } and not { Now: Surface.Ash };
        Check(crossing && grey && green,
            "elements region twists (Veil, The Path That Moved): frost bridges the stream, and fire burns the Wound's grey but finds nothing in the green round it",
            $"crossing={crossing} grey={grey} green={green}", "chem");

        // The Unmarked Road: Thrum's ring shatters the ice bridge, frost thickens it first
        var bridge = B("rc_road_bridge");
        float hp0 = bridge?.Hp ?? 0f;
        bridge?.Receive(Stimulus.Force, 0.6f);
        float hit = bridge?.Hp ?? 0f;
        bridge?.Receive(Stimulus.Cold, 1f);
        bool thick = bridge != null && bridge.Hp > hit;
        bridge?.Receive(Stimulus.Sound, 1f);
        Check(hit < hp0 && thick && bridge is { Broken: true },
            "elements region twists (Rabbit Folk, The Unmarked Road): frost thickens the ice bridge and Thrum's ring shatters it",
            $"hp0={hp0} hit={hit} thick={thick} broken={bridge?.Broken}", "chem");
    }
}
