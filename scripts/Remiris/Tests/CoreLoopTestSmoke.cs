using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Characters;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Smoke and steam that matter (OPTION, 12/04): outdoor smoke drifts downwind and thins, indoor smoke fills
/// the room, lingers and chokes, thick smoke blocks sight, and a strong blast on water bursts into scalding steam. Tag chem.</summary>
public partial class CoreLoopTest
{
    async Task SmokeSteamTests()
    {
        bool keepAuto = ElementWorld.AutoStep;
        ElementWorld.AutoStep = false;
        ElementWorld.ClimateOn = false;
        bool rainWas = Remiris.Field.WeatherHooks.Raining;
        Remiris.Field.WeatherHooks.Raining = false;
        ElementWorld.Raining = false;
        var root = new Node3D { Name = "SmokeRoot" };
        AddChild(root);
        (StatusHost h, HealthComponent hp) Body(string name, Vector3 at)
        {
            var b = new Node3D { Name = name };
            root.AddChild(b);
            b.GlobalPosition = at;
            var hc = new HealthComponent { Name = "HealthComponent", MaxHealth = 200f };
            b.AddChild(hc);
            var h = new StatusHost { Name = "StatusHost", Organic = true };
            b.AddChild(h);
            return (h, hc);
        }
        try
        {
            var o = new Vector3(-37000f, 0f, 37000f);
            var g = ElementWorld.Grid;
            Vector3 P(float x, float z) => o + new Vector3(x, 0.05f, z);
            void BurnOut() { for (int i = 0; i < 4000 && g.BurningCount > 0; i++) ElementWorld.Step(0.1f); }

            // ---- outdoors: a fire's smoke drifts downwind and thins once it's out
            ElementWorld.Reset();
            g.Wind = new Vector2(1f, 0f);
            g.Paint(o, new Vector2(4f, 4f), Surface.Brush, true);
            ElementWorld.ApplyStimulusAt(P(0f, 0f), Stimulus.Heat, 1f, 2f);
            for (int i = 0; i < 60; i++) ElementWorld.Step(0.1f);
            float down = ElementSmoke.DensityAt(o + new Vector3(4f, 2.5f, 0f)), up = ElementSmoke.DensityAt(o + new Vector3(-4f, 2.5f, 0f));
            BurnOut();
            for (int i = 0; i < 300; i++) ElementWorld.Step(0.1f);
            float after = ElementSmoke.Clouds.Sum(c => c.Density);
            Check(down > 0.2f && down > up * 2f && after < 0.05f,
                "elements smoke a fire's smoke drifts downwind (thicker downwind than upwind) and thins away outdoors once the fire is out",
                $"down={down:0.00} up={up:0.00} after30s={after:0.00}", "chem");

            // ---- indoors: smoke fills the room, lingers and chokes whoever is in it; the same fire outdoors doesn't choke
            ElementWorld.Reset();
            var room = o + new Vector3(40f, 0f, 0f);
            g.Paint(room, new Vector2(4f, 4f), Surface.Planks, false);
            g.Paint(o + new Vector3(80f, 0f, 0f), new Vector2(4f, 4f), Surface.Planks, true);
            var (inside, inHp) = Body("Inside", room + new Vector3(3f, 0f, 0f));
            var (outside, outHp) = Body("Outside", o + new Vector3(83f, 0f, 0f));
            int alerts = 0;
            void OnAlert(ElementSense.AlertInfo a) { if (a.Kind == ElementSense.AlertKind.SmokeRoom) alerts++; }
            ElementSense.Alert += OnAlert;
            ElementWorld.ApplyStimulusAt(room + new Vector3(0f, 0.05f, 0f), Stimulus.Heat, 1.5f, 2f);
            ElementWorld.ApplyStimulusAt(o + new Vector3(80f, 0.05f, 0f), Stimulus.Heat, 1.5f, 2f);
            for (int i = 0; i < 300; i++) ElementWorld.Step(0.1f);
            ElementSense.Alert -= OnAlert;
            float choked = inHp.MaxHealth - inHp.Current, outChoked = outHp.MaxHealth - outHp.Current;
            BurnOut();
            for (int i = 0; i < 200; i++) ElementWorld.Step(0.1f);
            float lingers = ElementSmoke.DensityAt(room + Vector3.Up * 1.4f);
            Check(choked > 5f && outChoked < 0.5f && lingers > 0.4f && alerts == 1,
                "elements smoke a fire in a closed room fills it with smoke that chokes whoever is inside and lingers after the fire dies; the same fire outdoors chokes nobody; the AI director hears the room fill once",
                $"choked={choked:0.0} outside={outChoked:0.0} lingers={lingers:0.00} alerts={alerts}", "chem");
            inside.Body.QueueFree(); outside.Body.QueueFree();

            // ---- thick smoke blocks sight; a line beside the cloud sees fine
            ElementWorld.Reset();
            ElementSmoke.Clouds.Add(new ElementSmoke.Cloud { At = o + new Vector3(0f, 1.5f, 0f), Radius = 3f, Density = 1.5f });
            float through = ElementSmoke.Visibility(o + new Vector3(-6f, 1.5f, 0f), o + new Vector3(6f, 1.5f, 0f));
            float beside = ElementSmoke.Visibility(o + new Vector3(-6f, 1.5f, 6f), o + new Vector3(6f, 1.5f, 6f));
            Check(through < 0.33f && ElementSmoke.Blocks(o + new Vector3(-6f, 1.5f, 0f), o + new Vector3(6f, 1.5f, 0f)) && beside > 0.95f,
                "elements smoke thick smoke between two points blocks sight (foes lose you in it); a line beside the cloud sees clear",
                $"through={through:0.00} beside={beside:0.00}", "chem");

            // ---- steam: a charged Pyre on a pond scalds the wader and leaves them steaming; a quick one only steams the water
            ElementWorld.Reset();
            g.Paint(o, new Vector2(4f, 4f), Surface.Water, true);
            g.Paint(o + new Vector3(20f, 0f, 0f), new Vector2(4f, 4f), Surface.Water, true);
            var (wader, wHp) = Body("Wader", o + new Vector3(0.5f, 0.1f, 0f));
            var (calm, cHp) = Body("Calm", o + new Vector3(20.5f, 0.1f, 0f));
            int scalds = ElementSmoke.Scalds;
            ElementWorld.ApplyStimulusAt(P(0f, 0f), Stimulus.Heat, 1.5f, 1.5f);
            ElementWorld.ApplyStimulusAt(P(20f, 0f), Stimulus.Heat, 0.6f, 1.5f);
            Check(wHp.Current < wHp.MaxHealth && wader.Has(StatusIds.Steam) && Mathf.IsEqualApprox(cHp.Current, cHp.MaxHealth) && ElementSmoke.Scalds - scalds == 1 && ElementSmoke.Clouds.Any(c => c.Steam),
                "elements steam a charged Pyre on a pond bursts into scalding steam that hurts the wader and leaves them steaming (half fire damage while it lasts); a quick cast only steams the water",
                $"wader={wHp.Current:0}/{wHp.MaxHealth:0} steaming={wader.Has(StatusIds.Steam)} calm={cHp.Current:0} scalds={ElementSmoke.Scalds - scalds}", "chem");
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
