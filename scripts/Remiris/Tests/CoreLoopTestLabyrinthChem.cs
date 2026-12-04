using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>The labyrinths against the world rules (OPTION, 12/04): the overlay's pieces land in their rooms; Pyre's lamps
/// and the world talk both ways (a lit lamp lights the cobweb by it, fire lights a lamp, frost puts one out), the smoke
/// bales make real smoke that hides but never chokes, the oil spill blows the sealed store; any site kit's piece answers
/// the world (live metal wakes the Volt pylon); the storm gallery's next spot hums before a real bolt. Tag chem.</summary>
public partial class CoreLoopTest
{
    async Task LabyrinthChemTests()
    {
        bool keepAuto = ElementWorld.AutoStep;
        ElementWorld.AutoStep = false;
        ElementWorld.ClimateOn = false;
        bool rainWas = Remiris.Field.WeatherHooks.Raining;
        Remiris.Field.WeatherHooks.Raining = false;
        ElementWorld.Raining = false;
        Blockout pl = null, vl = null;
        try
        {
            ElementWorld.Reset();
            // ---- the overlay names real rooms in real labyrinths
            var bad = new System.Collections.Generic.List<string>();
            foreach (var lab in new[] { "pyre", "volt", "thrum", "draw", "dawnlight" })
            {
                var data = BlockoutData.Load(lab);
                foreach (var (room, objs) in LevelChemistry.Overlay(lab))
                {
                    if (data?.RoomById(room) == null) bad.Add($"{lab}/{room}");
                    foreach (var o in objs) if (!o.Kind.StartsWith("chem_") || o.Id == "") bad.Add($"{lab}/{room}/{o.Id}");
                }
            }
            Check(bad.Count == 0 && LevelChemistry.Overlay("pyre").Count >= 5,
                "elements labyrinths every overlay piece sits in a real room of a real labyrinth (the block-out files stay untouched)",
                $"bad=[{string.Join(",", bad)}] pyre rooms={LevelChemistry.Overlay("pyre").Count}", "chem");

            // ---- Pyre: the overlay's pieces are built; a lit sconce lights the cobweb by it; frost at a lit lamp puts it out
            pl = Blockout.Build(this, "pyre", new Vector3(-44000f, 40f, 44000f), null, spawnFoes: false);
            await Frames(4);
            var pk = (PyreKit)pl.Kit; var lc = pl.Chemistry;
            bool built = lc.OverlayPieces >= 9 && lc.Blocks.ContainsKey("p1_web") && lc.Blocks.ContainsKey("p6_crate1");
            var r3 = pl.Data.RoomById("pyre_r3");
            bool oil = ElementWorld.Grid.At(pl.World(r3, new Vector3(0f, 0.05f, 8f))) is { Base: Surface.Sludge };
            var web = lc.Blocks["p1_web"];
            var sconce = pk.Lamps.First(l => l.Id == "r1_sconce_l");
            pk.Light(sconce);
            for (int i = 0; i < 6 && !web.Burning; i++) lc.LabyrinthTick(0.5f);
            bool webLit = web.Burning;
            ElementWorld.ApplyElementAt(sconce.Node.GlobalPosition, Polarity.Kinetic, 1f, 1f);
            bool frostOut = !sconce.Lit;
            Check(built && oil && webLit && frostOut,
                "elements labyrinths Pyre: the overlay's cobweb, oil trough and crates are built; lighting a sconce lights the cobweb beside it; a Hoarfrost cast at a lit lamp puts it out (a fix without the blade)",
                $"overlay={lc.OverlayPieces} built={built} oil={oil} web={webLit} frostOut={frostOut}", "chem");

            // ---- fire reaching an unlit lamp lights it: the oil trough lit at its west end lights the niche lamp there
            var niche = pk.Lamps.First(l => l.Id == "r3_niche_W");
            ElementWorld.ApplyStimulusAt(pl.World(r3, new Vector3(-8f, 0.05f, 8f)), Stimulus.Heat, 1f, 0.6f);
            for (int i = 0; i < 6 && !niche.Lit; i++) { ElementWorld.Step(0.25f); lc.LabyrinthTick(0.5f); }
            Check(niche.Lit && pk.LineBurning,
                "elements labyrinths Pyre: fire in the oil trough reaches the niche lamp at its end and lights it, which starts the kit's oil line",
                $"niche={niche.Lit} line={pk.LineBurning}", "chem");

            // ---- the smoke bales make real smoke over the gallery: it blocks sight down the gallery and never chokes
            var bale = pk.Fuels.First(f => f.Kind == "fuel_smoke");
            int chokes = ElementSmoke.Chokes;
            pk.Ignite(bale);
            for (int i = 0; i < 20; i++) { pk.Step(0.25f); lc.LabyrinthTick(0.5f); ElementWorld.Step(0.25f); }
            var bp = bale.Node.GlobalPosition;
            bool smoky = ElementSmoke.Clouds.Any(c => c.Harmless && c.Density > 0.5f) && ElementSmoke.Blocks(bp + new Vector3(-4f, 1.5f, 0f), bp + new Vector3(4f, 1.5f, 0f));
            Check(smoky && ElementSmoke.Chokes == chokes,
                "elements labyrinths Pyre: a burning smoke bale fills the gallery with smoke that hides you from the sentries but never chokes (the room's own rule pushes you back)",
                $"smoky={smoky} chokes={ElementSmoke.Chokes - chokes}", "chem");

            // ---- the oil spill at the sealed store: lit from the ledge foot, it blows the store
            var r6 = pl.Data.RoomById("pyre_r6");
            ElementWorld.ApplyStimulusAt(pl.World(r6, new Vector3(4f, 0.05f, 1.2f)), Stimulus.Heat, 1f, 0.6f);
            for (int i = 0; i < 40 && !pk.StoreBlown; i++) { ElementWorld.Step(0.25f); lc.LabyrinthTick(0.5f); pk.Step(0.25f); }
            Check(pk.StoreBlown, "elements labyrinths Pyre: lighting the oil spill from the ledge foot burns up to the sealed store and blows it (the loud way, from a distance)",
                $"blown={pk.StoreBlown} heat={pk.StoreHeat:0.0}", "chem");
            pl.QueueFree(); pl = null;
            ElementWorld.Reset();
            await Frames(2);

            // ---- site kits answer the world: live iron by the dead pylon wakes it like a Volt cast
            vl = Blockout.Build(this, "volt", new Vector3(-46000f, 40f, 46000f), null, spawnFoes: false);
            await Frames(4);
            var vk = (VoltKit)vl.Kit; var vc = vl.Chemistry;
            var pr = vl.Data.AllRooms.First(x => x.Objects.Any(o => o.Id == "v1_pylon"));
            var pylon = vl.World(pr, pr.Objects.First(o => o.Id == "v1_pylon").Pos);
            ElementWorld.Paint(pylon + new Vector3(4f, 0.02f, 0f), new Vector2(7f, 1.2f), Surface.Metal);
            bool before = vl.States.Contains("v1_pylon.charged");
            ElementWorld.ApplyStimulusAt(pylon + new Vector3(7f, 0.05f, 0f), Stimulus.Shock, 1f, 0.5f);
            vc.LabyrinthTick(0.3f);
            Check(!before && vl.States.Contains("v1_pylon.charged") && vc.KitHits > 0,
                "elements labyrinths a site kit's piece answers the world: current run along iron to the dead pylon wakes it like a Volt cast (fire, live water, fresh ice and rung iron count the same)",
                $"before={before} after={vl.States.Contains("v1_pylon.charged")} hits={vc.KitHits}", "chem");

            // ---- the storm gallery: the next spot hums before the beat, the bolt is real and charges the puddle it hits
            vl.Entered.Add("volt_r5");
            int warns = ElementWorld.Warnings;
            var r5 = vl.Data.RoomById("volt_r5");
            var puddle = vl.World(r5, new Vector3(-3f, 0.05f, -10.29f));
            bool charged = false;
            for (int i = 0; i < 400 && !charged; i++) { vk.Step(0.05f); vc.LabyrinthTick(0.05f); charged = vk.Strike == 2 && ElementWorld.CellAt(puddle) is { Charge: > 0f }; }
            Check(ElementWorld.Warnings - warns >= 2 && charged,
                "elements labyrinths Volt: in the storm gallery the next strike spot hums half a beat early, and the bolt is real: it charges the puddle on its spot (and whoever stands in it)",
                $"hums={ElementWorld.Warnings - warns} strike={vk.Strike} puddle={charged}", "chem");
        }
        finally
        {
            if (pl != null && IsInstanceValid(pl)) pl.QueueFree();
            if (vl != null && IsInstanceValid(vl)) vl.QueueFree();
            ElementWorld.Reset();
            Remiris.Field.WeatherHooks.Raining = rainWas;
            ElementWorld.ClimateOn = true;
            ElementWorld.AutoStep = keepAuto;
        }
    }
}
