using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Coop;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Co-op element combos (OPTION, 12/04): two friendly casters layering powers on one spot set off a combo with
/// a bonus; one caster alone doesn't. The Signals wheel's Combo call names the finisher and a companion answers. Tag chem.</summary>
public partial class CoreLoopTest
{
    async Task ComboTests()
    {
        bool keepAuto = ElementWorld.AutoStep;
        ElementWorld.AutoStep = false; ElementWorld.ClimateOn = false; ElementWorld.Raining = false;
        double clock = 1000.0;
        ElementCombos.ClockOverride = () => clock;
        var a = new Node3D { Name = "ComboA" }; var b = new Node3D { Name = "ComboB" }; var ally = new Node3D { Name = "ComboAlly" };
        a.AddToGroup("player"); b.AddToGroup("player"); ally.AddToGroup("ally"); ally.SetMeta("who", "rhen");
        AddChild(a); AddChild(b); AddChild(ally);
        try
        {
            ElementWorld.Reset();
            var o = new Vector3(52000f, 0f, -52000f);
            a.GlobalPosition = o + new Vector3(-4f, 0f, 0f); b.GlobalPosition = o + new Vector3(4f, 0f, 0f); ally.GlobalPosition = o + new Vector3(0f, 0f, 6f);
            ElementWorld.Paint(o + new Vector3(0f, 0.02f, 0f), new Vector2(6f, 6f), Surface.Stone);

            // ---- one caster alone: soak then shock is the plain reaction, no combo
            int n0 = ElementCombos.Landed;
            ElementWorld.ApplyElementAt(o, Polarity.Aqua, 1f, 1.5f, a); clock += 1;
            ElementWorld.ApplyElementAt(o, Polarity.Electrostatic, 1f, 1f, a); clock += 10;
            bool solo = ElementCombos.Landed == n0;

            // ---- two players: A soaks, B shocks within the window: Live water, and the ground goes live wider
            ElementCombos.Reset();
            ElementWorld.ApplyElementAt(o, Polarity.Aqua, 1f, 1.5f, a); clock += 1.5;
            ElementWorld.ApplyElementAt(o + new Vector3(1f, 0f, 0f), Polarity.Electrostatic, 1f, 0.6f, b);
            bool live = ElementCombos.Landed == n0 + 1 && ElementCombos.Last == "live_water" && ElementWorld.CellAt(o + new Vector3(-2.5f, 0.05f, 0f)) is { Charge: > 0f };
            Check(solo && live, "elements combos two players layering powers set off a combo: one soaks, the other shocks, and the soak goes live wider (Live water); one player alone gets only the plain reaction",
                $"solo={solo} live={live} last={ElementCombos.Last}", "chem");
            clock += 10;

            // ---- Draw balls the smoke, Pyre flashes it; fire and frost make a veil that hides and never chokes
            ElementCombos.Reset();
            ElementSmoke.Puff(o + new Vector3(0f, 1.2f, 0f), 1.5f, indoor: false);
            ElementWorld.ApplyElementAt(o, Polarity.Gravitational, 1.2f, 2f, a); clock += 1;
            int clouds = ElementSmoke.Clouds.Count;
            ElementWorld.ApplyElementAt(o + new Vector3(0.5f, 0f, 0f), Polarity.Thermal, 1f, 0.6f, b); clock += 10;
            bool flash = ElementCombos.Last == "smoke_flash" && ElementSmoke.Clouds.Count < clouds;
            ElementCombos.Reset();
            var v = o + new Vector3(0f, 0f, 20f);
            ElementWorld.ApplyElementAt(v, Polarity.Kinetic, 1f, 1f, b); clock += 1;
            ElementWorld.ApplyElementAt(v, Polarity.Thermal, 1f, 0.6f, a); clock += 10;
            bool veil = ElementCombos.Last == "steam_veil" && ElementSmoke.Clouds.Any(c => c.Steam && c.At.DistanceTo(v) < 3f);
            Check(flash && veil, "elements combos one player Draws the smoke into a ball and the other lights it (Smoke flash); fire and frost from two players make a steam veil that hides both",
                $"flash={flash} veil={veil} last={ElementCombos.Last}", "chem");

            // ---- the Signals wheel's Combo call: A soaks and calls; Rhen (Volt) answers and the combo lands
            ElementCombos.Reset();
            CoopInteract.Load();
            bool onWheel = CoopInteract.Pages["calls"].Any(c => c.Id == "combo" && c.Lines.Length > 0);
            ElementWorld.ApplyElementAt(o, Polarity.Aqua, 1f, 1.5f, a); clock += 0.5;
            string ask = ElementCombos.Call(a, out var spot);
            int before = ElementCombos.Landed;
            await ToSignal(GetTree().CreateTimer(ElementCombos.AllyAnswerDelay + 0.3f), SceneTreeTimer.SignalName.Timeout);
            bool answered = ElementCombos.Answers > 0 && ElementCombos.Landed == before + 1 && ElementCombos.Last == "live_water";
            Check(onWheel && ask == "Shock the water!" && spot.DistanceTo(o) < 0.1f && answered,
                "elements combos the Signals wheel has a Combo call: it names the finisher for the caller's last setup ('Shock the water!'), marks the spot, and a companion with that power (Rhen, Volt) answers it",
                $"wheel={onWheel} ask='{ask}' answered={answered} last={ElementCombos.Last}", "chem");
        }
        finally
        {
            ElementCombos.ClockOverride = null;
            a.QueueFree(); b.QueueFree(); ally.QueueFree();
            ElementWorld.Reset();
            ElementWorld.ClimateOn = true; ElementWorld.AutoStep = keepAuto;
        }
    }
}
