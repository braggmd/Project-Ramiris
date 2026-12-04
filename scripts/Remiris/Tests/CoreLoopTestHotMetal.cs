using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Red-hot metal (OPTION, 12/04): fire or a heavy bolt heats iron red then white; hot iron lights fuel on and
/// against it, burns whoever touches it or stands on a hot iron floor, and cracks when quenched. Tag chem.</summary>
public partial class CoreLoopTest
{
    async Task HotMetalTests()
    {
        bool keepAuto = ElementWorld.AutoStep;
        ElementWorld.AutoStep = false;
        ElementWorld.ClimateOn = false;
        bool rainWas = Remiris.Field.WeatherHooks.Raining;
        Remiris.Field.WeatherHooks.Raining = false;
        ElementWorld.Raining = false;
        var root = new Node3D { Name = "HotMetalRoot" };
        AddChild(root);
        StatusHost Body(string name, Vector3 at)
        {
            var b = new Node3D { Name = name };
            root.AddChild(b);
            b.GlobalPosition = at;
            b.AddChild(new Remiris.Characters.HealthComponent { Name = "HealthComponent", MaxHealth = 200f });
            var h = new StatusHost { Name = "StatusHost", Organic = true };
            b.AddChild(h);
            return h;
        }
        try
        {
            var o = new Vector3(-38000f, 0f, 38000f);
            ElementWorld.Reset();
            var g = ElementWorld.Grid;

            // ---- Pyre heats an iron gate red, then white; red-hot iron lights the brush under it and the crate against it,
            //      and burns the foe pressed to it
            g.Paint(o + new Vector3(0f, 0f, 0f), new Vector2(3f, 2f), Surface.Brush, true);
            var gate = ElemPart(root, "IronGate", StructMat.Metal, new Vector3(3f, 2.5f, 0.2f), o + new Vector3(0f, 1.25f, 0f) - ElemO);
            var crate = ElemPart(root, "Crate", StructMat.Timber, new Vector3(1f, 1f, 1f), o + new Vector3(0.5f, 0.5f, 0.65f) - ElemO);
            var foe = Body("PressedFoe", o + new Vector3(-1f, 0f, -0.45f));
            await Frames(2);
            gate.Receive(Stimulus.Heat, 1.5f);
            bool red = gate.Hot && !gate.WhiteHot;
            gate.Receive(Stimulus.Heat, 1.5f);
            bool white = gate.WhiteHot;
            for (int i = 0; i < 30; i++) ElementWorld.Step(0.1f);
            bool brush = ElementWorld.Grid.In(o + new Vector3(0f, 0.05f, 0f), 1f).Any(c => c.Burning || c.Now == Surface.Ash);
            Check(red && white && brush && crate.Burning && foe.TopThermal() != null,
                "elements metal a charged Pyre heats an iron gate red, a second white; hot iron lights the brush under it and the crate against it, and burns the foe pressed to it",
                $"red={red} white={white} heat={gate.Heat:0.00} brush={brush} crate={crate.Burning} foe={foe.TopThermal()}", "chem");
            crate.Extinguish();
            for (int i = 0; i < 4000 && g.BurningCount > 0; i++) ElementWorld.Step(0.1f);

            // ---- quench: Aqua on red-hot iron cracks it, leaves it brittle and bursts into steam; a heavy hit then shatters it
            float hp0 = gate.Hp;
            int q0 = Breakable.Quenches;
            gate.Receive(Stimulus.Wet, 1f);
            bool cracked = gate.Hp < hp0 - gate.MaxHp * 0.3f && gate.Brittle > 0f && !gate.Hot && Breakable.Quenches > q0 && ElementSmoke.Clouds.Any(c => c.Steam);
            gate.Receive(Stimulus.Force, 1f);
            Check(cracked && gate.Broken,
                "elements metal water on red-hot iron cracks it (a big share of its strength), leaves it brittle and bursts into steam; a heavy hit then shatters it",
                $"hp={hp0:0}->{(gate.Broken ? 0 : gate.Hp):0} brittle={gate.Brittle > 0f} steam={ElementSmoke.Clouds.Any(c => c.Steam)} broken={gate.Broken}", "chem");

            // ---- a heavy bolt heats the iron it runs through; a quick shock doesn't
            var rail = ElemPart(root, "Rail", StructMat.Metal, new Vector3(4f, 0.3f, 0.3f), o + new Vector3(0f, 1f, 8f) - ElemO);
            var rail2 = ElemPart(root, "Rail2", StructMat.Metal, new Vector3(4f, 0.3f, 0.3f), o + new Vector3(0f, 1f, 12f) - ElemO);
            await Frames(2);
            rail.Receive(Stimulus.Shock, 2.2f); rail2.Receive(Stimulus.Shock, 0.6f);
            Check(rail.Hot && !rail2.Hot, "elements metal a lightning-heavy bolt leaves the iron it runs through red-hot; a quick shock leaves it cold",
                $"heavy={rail.Heat:0.00} quick={rail2.Heat:0.00}", "chem");

            // ---- a red-hot iron floor burns whoever stands on it
            ElementWorld.Reset();
            g.Paint(o + new Vector3(0f, 0f, 20f), new Vector2(3f, 3f), Surface.Metal, true);
            var walker = Body("FloorWalker", o + new Vector3(0f, 0.05f, 20f));
            ElementWorld.ApplyStimulusAt(o + new Vector3(0f, 0.05f, 20f), Stimulus.Heat, 1.5f, 1.5f);
            for (int i = 0; i < 8; i++) ElementWorld.Step(0.1f);
            Check(walker.TopThermal() != null, "elements metal an iron floor heated red-hot by a charged Pyre burns the feet of whoever stands on it",
                $"thermal={walker.TopThermal()} cell={ElementWorld.CellAt(o + new Vector3(0f, 0.05f, 20f))?.Heat:0.00}", "chem");
        }
        finally
        {
            root.QueueFree();
            ElementWorld.Reset();
            Remiris.Field.WeatherHooks.Raining = rainWas;
            ElementWorld.ClimateOn = true;
            ElementWorld.AutoStep = keepAuto;
        }
    }
}
