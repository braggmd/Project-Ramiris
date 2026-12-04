using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 living world r6 (OPTION, 12/04): the land regions' ecology (Levels/LevelChemistryEcology.cs). Own world
/// block-out. Tag eco.</summary>
public partial class CoreLoopTest
{
    async Task EcologyTests()
    {
        bool keepAuto = ElementWorld.AutoStep; ElementWorld.AutoStep = false;
        bool wasRain = Remiris.Field.WeatherHooks.Raining; Remiris.Field.WeatherHooks.Raining = false;
        var seatsWas = LevelChemistry.SeatsOverride;
        bool activeWas = Weather.Active; var forcedWas = Weather.Forced;
        ElementWorld.Reset();
        var lv = Blockout.Build(this, "world", new Vector3(-40000f, 0f, 120000f), null, spawnFoes: false);
        await Frames(4);
        var lc = lv.Chemistry;
        var k = (RegionKit)lv.Kit;
        Vector3 W(float x, float z) => lv.ToGlobal(new Vector3(x, 0.05f, z));
        var made = new List<Node3D>();
        RegionKit.Wild Beast(string creature, Vector3 at)
        {
            var b = new MeshInstance3D { Name = "EcoWild_" + creature, Mesh = new BoxMesh() };
            k.AddChild(b);
            b.GlobalPosition = at + Vector3.Up * 0.45f;
            LevelChemistry.GiveHost(b);
            made.Add(b);
            var w = new RegionKit.Wild { Creature = creature, Body = b, Home = b.GlobalPosition };
            k.Wilds.Add(w);
            return w;
        }
        void Clear() { foreach (var b in made) if (GodotObject.IsInstanceValid(b)) { k.Wilds.RemoveAll(w => w.Body == b); b.QueueFree(); } made.Clear(); }
        async Task Live(float seconds) { for (float t = 0; t < seconds; t += 1f / 60f) { ElementWorld.Step(1f / 60f); await Frames(1); } }
        var far = new Node3D { Name = "EcoFarSeat" }; AddChild(far); far.GlobalPosition = W(3000f, 3000f) + Vector3.Up * 500f;
        LevelChemistry.SeatsOverride = new List<Node3D> { far };
        LevelChemistry.HuntAnyHour = true;
        Weather.Active = false;
        try
        {
            // ---- a wolf at dusk runs a deer down and takes it, then is sated
            var s1 = W(1200f, 1700f);
            var wolf = Beast("gray_wolf", s1);
            var deer = Beast("red_deer", s1 + new Vector3(8f, 0f, 0f));
            var bison = Beast("bison", s1 + new Vector3(-30f, 0f, 0f));   // further: the nearest prey is chosen
            int h0 = lc.Hunts, k0 = lc.Kills;
            await Live(1f);
            bool chasing = lc.Chasing(wolf.Body) && lc.Bolting(deer.Body);
            await Live(10f);
            bool taken = lc.Kills > k0 && !k.Wilds.Contains(deer) && lc.Sated(wolf.Body) && k.Wilds.Contains(bison);
            int hAfter = lc.Hunts;
            await Live(2f);
            bool rests = lc.Hunts == hAfter && !lc.Chasing(wolf.Body);
            Check(chasing && taken && rests && lc.Hunts > h0,
                "ecology a grey wolf hunts at dawn, dusk and night: it runs down the nearest grazer (the deer, not the bison further off), takes it, then is sated and hunts no more for a while",
                $"chasing={chasing} taken={taken} rests={rests} hunts={lc.Hunts - h0} kills={lc.Kills - k0}", "eco");
            Clear();

            // ---- the lynx takes small game only; a player close by keeps every hunter off
            var s2 = W(1300f, 1700f);
            var lynx = Beast("lynx", s2);
            var elk = Beast("elk", s2 + new Vector3(6f, 0f, 0f));
            h0 = lc.Hunts;
            await Live(1.5f);
            bool noBig = lc.Hunts == h0;
            var rabbit = Beast("rabbit", s2 + new Vector3(0f, 0f, 7f));
            var near = new Node3D { Name = "EcoNearSeat" }; AddChild(near); near.GlobalPosition = s2 + new Vector3(10f, 1f, 0f);
            LevelChemistry.SeatsOverride = new List<Node3D> { near };
            await Live(1.5f);
            bool keptOff = lc.Hunts == h0;
            LevelChemistry.SeatsOverride = new List<Node3D> { far };
            near.QueueFree();
            await Live(1.5f);
            bool small = lc.Hunts > h0 && lc.Chasing(lynx.Body);
            Check(noBig && keptOff && small,
                "ecology the lynx hunts only small game (it leaves the elk be, goes for the rabbit), and no hunter starts a hunt with a player within 25 m",
                $"noBig={noBig} keptOff={keptOff} small={small}", "eco");
            Clear();

            // ---- no hunting in a storm
            Weather.Active = true; Weather.Forced = WeatherKind.Storm;
            var s3 = W(1400f, 1700f);
            var wolf2 = Beast("gray_wolf", s3);
            Beast("red_deer", s3 + new Vector3(8f, 0f, 0f));
            h0 = lc.Hunts;
            await Live(2f);
            bool hunker = lc.Hunts == h0 && !lc.Chasing(wolf2.Body);
            Weather.Active = false; Weather.Forced = forcedWas;
            Check(hunker, "ecology in a storm, a gale or a blizzard no hunter hunts (everything hunkers down)", $"hunts={lc.Hunts - h0}", "eco");
            Clear();

            // ---- a big wildfire empties the land round it, out past the fear reach, the hunters too; a beast tribe holds its ground
            var s4 = W(1500f, 1900f);
            ElementWorld.Grid.Paint(s4 + new Vector3(0f, -0.03f, 0f), new Vector2(12f, 12f), Surface.Brush, true);
            var farDeer = Beast("red_deer", s4 + new Vector3(50f, 0f, 0f));
            var farWolf = Beast("gray_wolf", s4 + new Vector3(0f, 0f, 60f));
            var tribe = Beast("beast_hollowhorn", s4 + new Vector3(-55f, 0f, 0f));
            var outside = Beast("bison", s4 + new Vector3(0f, 0f, -130f));
            int e0 = lc.Exoduses;
            ElementWorld.ApplyStimulusAt(s4, Stimulus.Heat, 1.5f, 3f, null);
            for (int i = 0; i < 40 && lc.Exoduses == e0; i++) await Live(0.5f);
            bool fled = lc.Exoduses > e0 && lc.Bolting(farDeer.Body) && lc.Bolting(farWolf.Body) && !lc.Bolting(tribe.Body) && !lc.Bolting(outside.Body);
            Check(fled, "ecology a big growing wildfire empties the land for 90 m round it: the deer and even the wolf run (a hunter only circles a small fire); a beast tribe holds its ground; a bison 130 m off grazes on",
                $"exodus={lc.Exoduses - e0} deer={lc.Bolting(farDeer.Body)} wolf={lc.Bolting(farWolf.Body)} tribe={lc.Bolting(tribe.Body)} outside={lc.Bolting(outside.Body)} fires={string.Join(",", ElementSense.Fires().Select(f => f.Cells))}", "eco");
            for (int i = 0; i < 3000 && ElementWorld.Grid.BurningCount > 0; i++) ElementWorld.Step(0.1f);
            Clear();

            // ---- grazers keep off a beast tribe's den; canon: the Corrupted spare cultists only through corruption, never side with them
            var s5 = W(1600f, 1700f);
            var den = Beast("beast_rimeback", s5);
            var grazer = Beast("caribou", s5 + new Vector3(12f, 0f, 0f));
            int d0 = lc.DenShy;
            await Live(1f);
            bool shy = lc.DenShy > d0 && lc.Bolting(grazer.Body);
            bool canon = Factions.Toward(WorldSide.Corrupted, WorldSide.Cult) == Regard.Ignore && Factions.Toward(WorldSide.Cult, WorldSide.Corrupted) == Regard.Ignore
                         && Factions.Toward(WorldSide.Corrupted, WorldSide.Player) == Regard.Hostile && Factions.Toward(WorldSide.Corrupted, WorldSide.Townsfolk) == Regard.Hostile;
            Check(shy && canon, "ecology grazers keep off a beast tribe's den; the Corrupted beasts let cultists be (the corruption marks them) but never side with them, and hunt every other human",
                $"shy={shy} canon={canon}", "eco");
            Clear();
        }
        finally
        {
            LevelChemistry.HuntAnyHour = false;
            LevelChemistry.SeatsOverride = seatsWas;
            Weather.Active = activeWas; Weather.Forced = forcedWas;
            far.QueueFree();
            Clear();
            lv.QueueFree();
            await Frames(2);
            ElementWorld.Reset();
            ElementWorld.AutoStep = keepAuto;
            Remiris.Field.WeatherHooks.Raining = wasRain;
        }
    }
}
