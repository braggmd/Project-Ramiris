using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>All seven powers in the world (OPTION, 12/04): Dawnlight sears sludge, relights lamps and wakes crystals;
/// Shadow snuffs small flames and lamps and leaves a pool of dark; Draw gathers smoke, draws flames in and tears down
/// cracked and roped pieces; Thrum blows smoke away, rings iron for the guards and detunes crystals; frost condenses
/// steam and Aqua knocks smoke down. Tag chem.</summary>
public partial class CoreLoopTest
{
    async Task SevenPowersTests()
    {
        bool keepAuto = ElementWorld.AutoStep;
        ElementWorld.AutoStep = false;
        ElementWorld.ClimateOn = false;
        bool rainWas = Remiris.Field.WeatherHooks.Raining;
        Remiris.Field.WeatherHooks.Raining = false;
        ElementWorld.Raining = false;
        bool hadShadow = Remiris.Core.StoryFlags.Has("power.shadow");
        Remiris.Core.StoryFlags.Clear("power.shadow");
        var root = new Node3D { Name = "SevenRoot" };
        AddChild(root);
        Remiris.AI.BreakableLamp Lamp(string name, Vector3 at, bool doused)
        {
            var l = new Remiris.AI.BreakableLamp { Name = name };
            root.AddChild(l);
            l.GlobalPosition = at;
            if (doused) l.Douse();
            return l;
        }
        try
        {
            var o = new Vector3(-41000f, 0f, 41000f);
            Vector3 P(float x, float z) => o + new Vector3(x, 0.05f, z);
            ElementWorld.Reset();
            var g = ElementWorld.Grid;
            void BurnOut() { for (int i = 0; i < 3000 && g.BurningCount > 0; i++) ElementWorld.Step(0.1f); }

            // ---- Dawnlight: a charged cast sears black sludge to mud (a quick one doesn't), relights a doused lamp, wakes a crystal
            g.Paint(o, new Vector2(2f, 2f), Surface.Sludge, true);
            g.Paint(o + new Vector3(10f, 0f, 0f), new Vector2(2f, 2f), Surface.Sludge, true);
            var lampOut = Lamp("DarkLamp", o + new Vector3(0f, 2f, 3f), true);
            var crystal = ElemPart(root, "LightCrystal", StructMat.Crystal, new Vector3(0.6f, 1.2f, 0.6f), o + new Vector3(0.8f, 0.6f, -0.8f) - ElemO);
            await Frames(2);
            ElementWorld.ApplyElementAt(P(0f, 0f), Polarity.Luminous, 1.5f, 1.5f);
            ElementWorld.ApplyElementAt(P(10f, 0f), Polarity.Luminous, 0.6f, 1.5f);
            bool seared = ElementWorld.CellAt(P(0f, 0f))?.Now == Surface.Mud && ElementWorld.CellAt(P(10f, 0f))?.Now == Surface.Sludge;
            Check(seared && !lampOut.Doused && crystal.Glow > 0f && crystal.Overcharge > 0f,
                "elements seven Dawnlight: a charged cast sears the Cult's black sludge to dry mud (a quick one doesn't), relights a doused lamp and wakes a crystal",
                $"seared={seared} lamp={(lampOut.Doused ? "dark" : "lit")} crystal glow={crystal.Glow:0.0} charge={crystal.Overcharge:0.00}", "chem");

            // ---- Shadow (after the sacrifice): the same cast snuffs an ordinary fire and a lamp, leaves a pool of dark, but a
            //      white-hot blaze shrugs it off; Dawnlight's light clears the dark again
            ElementWorld.Reset();
            g.Paint(o, new Vector2(2f, 2f), Surface.Brush, true);
            g.Paint(o + new Vector3(10f, 0f, 0f), new Vector2(2f, 2f), Surface.Brush, true);
            ElementWorld.ApplyStimulusAt(P(0f, 0f), Stimulus.Heat, 0.6f, 0.4f);
            ElementWorld.ApplyStimulusAt(P(10f, 0f), Stimulus.Heat, 2.2f, 0.4f);
            var lampOn = Lamp("LitLamp", o + new Vector3(0f, 2f, 3f), false);
            var small = ElementWorld.CellAt(P(0f, 0f)); var blaze = ElementWorld.CellAt(P(10f, 0f));
            bool lit = small.Burning && blaze.Burning;
            Remiris.Core.StoryFlags.Set("power.shadow");
            ElementWorld.ApplyElementAt(P(0f, 0f), Polarity.Luminous, 1f, 0.6f);
            ElementWorld.ApplyElementAt(P(10f, 0f), Polarity.Luminous, 1f, 0.6f);
            bool snuffed = !small.Burning && blaze.Burning && lampOn.Doused;
            bool dark = ElementWorld.InDark(P(0f, 0f)) && !ElementWorld.InDark(P(0f, 6f));
            Remiris.Core.StoryFlags.Clear("power.shadow");
            ElementWorld.ApplyElementAt(P(0f, 0f), Polarity.Luminous, 0.6f, 0.6f);
            bool cleared = !ElementWorld.InDark(P(0f, 0f)) && !lampOn.Doused;
            Check(lit && snuffed && dark && cleared,
                "elements seven Shadow: a Shadow wielder's cast puts out an ordinary fire and snuffs a lamp, leaving a pool of dark to hide in, but a white-hot blaze shrugs it off; Dawnlight clears the dark and relights the lamp",
                $"lit={lit} snuffed={snuffed} (small {small.Burning} blaze {blaze.Burning} lamp {lampOn.Doused}) dark={dark} cleared={cleared}", "chem");
            BurnOut();

            // ---- the dark fades on its own
            Remiris.Core.StoryFlags.Set("power.shadow");
            ElementWorld.ApplyElementAt(P(20f, 0f), Polarity.Luminous, 1f, 0.6f);
            Remiris.Core.StoryFlags.Clear("power.shadow");
            g.Paint(o + new Vector3(20f, 0f, 0f), new Vector2(2f, 2f), Surface.Stone, true);
            ElementWorld.ApplyElementAt(P(20f, 0f), Polarity.Kinetic, 0.6f, 0.1f);   // touch the stone so a cell exists, then darken it
            Remiris.Core.StoryFlags.Set("power.shadow");
            ElementWorld.ApplyElementAt(P(20f, 0f), Polarity.Luminous, 1f, 0.6f);
            Remiris.Core.StoryFlags.Clear("power.shadow");
            bool pooled = ElementWorld.InDark(P(20f, 0f));
            for (int i = 0; i < 120; i++) ElementWorld.Step(0.1f);
            Check(pooled && !ElementWorld.InDark(P(20f, 0f)),
                "elements seven Shadow's pool of dark lasts about ten seconds, then fades",
                $"pooled={pooled} after12s={ElementWorld.InDark(P(20f, 0f))}", "chem");

            // ---- Draw: the well gathers a room's smoke into a tight ball, draws flames toward it, and tears down a cracked
            //      lintel and a rope (a sound beam only feels a tug)
            ElementWorld.Reset();
            ElementSmoke.Clouds.Add(new ElementSmoke.Cloud { At = o + new Vector3(3f, 1.5f, 0f), Radius = 5f, Density = 1.2f, Indoor = true });
            g.Paint(o + new Vector3(0f, 0f, 10f), new Vector2(6f, 2f), Surface.Brush, true);
            ElementWorld.ApplyStimulusAt(P(-2f, 10f), Stimulus.Heat, 1f, 0.3f);
            var lintel = ElemPart(root, "CrackedLintel", StructMat.Stone, new Vector3(2f, 0.4f, 0.4f), o + new Vector3(-6f, 2.2f, 0f) - ElemO, cracked: true);
            var rope = ElemPart(root, "Rope", StructMat.Rope, new Vector3(0.1f, 2f, 0.1f), o + new Vector3(-6f, 1f, 3f) - ElemO);
            var beam = ElemPart(root, "SoundBeam", StructMat.Timber, new Vector3(2f, 0.4f, 0.4f), o + new Vector3(-6f, 2.2f, -3f) - ElemO);
            await Frames(2);
            ElementWorld.ApplyElementAt(o + new Vector3(0f, 1.5f, 0f), Polarity.Gravitational, 1.5f, 2f);
            var cl = ElementSmoke.Clouds.FirstOrDefault();
            bool gathered = cl != null && cl.Radius < 2f && cl.At.DistanceTo(o + new Vector3(0f, 2.5f, 0f)) < 1.5f;
            ElementWorld.ApplyElementAt(P(0f, 10f), Polarity.Gravitational, 1f, 1f);
            var flame = ElementWorld.CellAt(P(-2f, 10f));
            bool leans = flame.Burning && flame.PushT > 0f && flame.Push.X > 0.9f;
            ElementWorld.ApplyElementAt(o + new Vector3(-6f, 1.5f, 1.5f), Polarity.Gravitational, 1.5f, 4f);
            await Frames(2);
            Check(gathered && leans && lintel.Broken && rope.Broken && !beam.Broken,
                "elements seven Draw: the well gathers a room's smoke into a tight ball, draws flames toward it, and tears down a cracked lintel and a rope; a sound beam only feels the tug",
                $"gathered={gathered} (r {cl?.Radius:0.0}) leans={leans} lintel={lintel.Broken} rope={rope.Broken} beam={beam.Broken}", "chem");
            BurnOut();

            // ---- Thrum: the push blows a smoky room clear, its ring on iron calls the guards, and it detunes an overcharged crystal
            ElementWorld.Reset();
            var room = o + new Vector3(0f, 1.5f, 30f);
            ElementSmoke.Clouds.Add(new ElementSmoke.Cloud { At = room, Radius = 4f, Density = 1.2f, Indoor = true });
            float before = ElementSmoke.DensityAt(room);
            ElementWorld.ApplyElementAt(room + new Vector3(-2f, 0f, 0f), Polarity.Resonant, 1f, 2f, null, Vector3.Right);
            float after = ElementSmoke.DensityAt(room);
            var gate = ElemPart(root, "RingGate", StructMat.Metal, new Vector3(2f, 2f, 0.2f), o + new Vector3(10f, 1f, 30f) - ElemO);
            var tuned = ElemPart(root, "HotCrystal", StructMat.Crystal, new Vector3(0.6f, 1.2f, 0.6f), o + new Vector3(20f, 0.6f, 30f) - ElemO);
            await Frames(2);
            tuned.Receive(Stimulus.Shock, 1.2f);
            float charged = tuned.Overcharge;
            int rings = 0;
            void OnAlert(ElementSense.AlertInfo a) { if (a.Kind == ElementSense.AlertKind.Ring) rings++; }
            ElementSense.Alert += OnAlert;
            ElementWorld.ApplyElementAt(o + new Vector3(10f, 1f, 29.5f), Polarity.Resonant, 1f, 1f);
            ElementSense.Alert -= OnAlert;
            ElementWorld.ApplyElementAt(o + new Vector3(20f, 0.6f, 29.5f), Polarity.Resonant, 1f, 1f);
            Check(before > 0.8f && after < before * 0.3f && rings == 1 && charged > 0f && Mathf.IsZeroApprox(tuned.Overcharge) && !tuned.Broken,
                "elements seven Thrum: the push blows a smoky room clear, its ring on iron calls the guards in earshot (a lure), and it detunes an overcharged crystal safely",
                $"smoke {before:0.00}->{after:0.00} rings={rings} crystal {charged:0.00}->{tuned.Overcharge:0.00}", "chem");

            // ---- Hoarfrost condenses a steam cloud out of the air; Aqua's spray knocks smoke down
            ElementWorld.Reset();
            ElementSmoke.SteamPuff(o + new Vector3(0f, 0f, 40f), 1.5f);
            ElementSmoke.Clouds.Add(new ElementSmoke.Cloud { At = o + new Vector3(10f, 1.5f, 40f), Radius = 3f, Density = 1.2f });
            ElementWorld.ApplyElementAt(P(0f, 40f), Polarity.Kinetic, 1f, 1f);
            ElementWorld.ApplyElementAt(P(10f, 40f), Polarity.Aqua, 1f, 1f);
            var smoke = ElementSmoke.Clouds.FirstOrDefault(c => !c.Steam);
            Check(!ElementSmoke.Clouds.Any(c => c.Steam) && smoke != null && smoke.Density < 0.6f,
                "elements seven Hoarfrost condenses a steam cloud out of the air; Aqua's spray knocks smoke down",
                $"steam={ElementSmoke.Clouds.Count(c => c.Steam)} smoke={smoke?.Density:0.00}", "chem");
        }
        finally
        {
            root.QueueFree();
            ElementWorld.Reset();
            if (hadShadow) Remiris.Core.StoryFlags.Set("power.shadow"); else Remiris.Core.StoryFlags.Clear("power.shadow");
            Remiris.Field.WeatherHooks.Raining = rainWas;
            ElementWorld.ClimateOn = true;
            ElementWorld.AutoStep = keepAuto;
        }
    }
}
