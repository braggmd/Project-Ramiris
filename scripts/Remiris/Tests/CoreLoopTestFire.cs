using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Fire refinement (OPTION, 12/04): wind-blown embers jump firebreaks downwind only; a fire dries, warms and thaws
/// the bodies beside it. Tag chem.</summary>
public partial class CoreLoopTest
{
    async Task FireRefineTests()
    {
        bool keepAuto = ElementWorld.AutoStep;
        ElementWorld.AutoStep = false;
        ElementWorld.ClimateOn = false;
        bool rainWas = Remiris.Field.WeatherHooks.Raining;
        Remiris.Field.WeatherHooks.Raining = false;
        ElementWorld.Raining = false;
        var root = new Node3D { Name = "FireRefineRoot" };
        AddChild(root);
        try
        {
            // ---- embers: grass, a 3 m road across it, then grass again; the fire is lit 10 m before the road
            int Across(Vector3 o, Vector2 wind)
            {
                ElementWorld.Reset();
                ElementWorld.Grid.Wind = wind;
                ElementWorld.Grid.Paint(o, new Vector2(30f, 10f), Surface.Grass, true);
                ElementWorld.Grid.Paint(o, new Vector2(3f, 10f), Surface.Stone, true);
                ElementWorld.ApplyStimulusAt(o + new Vector3(-10f, 0.05f, 0f), Stimulus.Heat, 1.5f, 1.5f);
                // count every cell beyond the road that ever caught (a fast fire's ash can regrow before the end)
                var caught = new System.Collections.Generic.HashSet<ElementCell>();
                for (int i = 0; i < 900; i++)
                {
                    ElementWorld.Step(0.1f);
                    if (i % 5 != 0) continue;
                    for (int x = 3; x <= 14; x++) for (int z = -4; z <= 4; z++)
                        if (ElementWorld.CellAt(o + new Vector3(x, 0.05f, z)) is { } c && (c.Burning || c.Now == Surface.Ash)) caught.Add(c);
                }
                return caught.Count;
            }
            var o = new Vector3(-30000f, 0f, 30000f);
            int e0 = ElementWorld.Grid.Embered;
            int downwind = Across(o, new Vector2(1.5f, 0f));
            int embers = ElementWorld.Grid.Embered;
            int upwind = Across(o + new Vector3(0, 0, 40f), new Vector2(-1.5f, 0f));
            int still = Across(o + new Vector3(0, 0, 80f), Vector2.Zero);
            Check(downwind > 20 && embers > 0 && upwind == 0 && still == 0,
                "elements fire in a strong wind throws embers downwind that jump a 3 m road and light the grass beyond; upwind or in still air the road holds",
                $"downwind={downwind} embers={embers} upwind={upwind} still={still}", "chem");

            // ---- slopes: a fire lit at the foot of a slope climbs it faster than it crosses the flat or runs down
            ElementWorld.Reset();
            ElementWorld.Grid.Wind = Vector2.Zero;
            var hs = new Vector3(-30000f, 0f, 30400f);
            for (int x = -12; x <= 12; x++)   // flat to the west, a 0.4 m-a-metre slope to the east
                ElementWorld.Grid.Paint(hs + new Vector3(x, x > 0 ? x * 0.4f : 0f, 0f), new Vector2(1f, 5f), Surface.Grass, true);
            ElementWorld.ApplyStimulusAt(hs + new Vector3(0f, 0.05f, 0f), Stimulus.Heat, 1.5f, 0.6f);
            float upT = -1f, flatT = -1f;
            for (int i = 0; i < 600 && (upT < 0f || flatT < 0f); i++)
            {
                ElementWorld.Step(0.1f);
                if (upT < 0f && ElementWorld.Grid.All.Any(c => c.X == ElementWorld.CellAt(hs + new Vector3(8f, 3.25f, 0f))?.X && (c.Burning || c.Now == Surface.Ash))) upT = i * 0.1f;
                if (flatT < 0f && ElementWorld.CellAt(hs + new Vector3(-8f, 0.05f, 0f)) is { Burning: true } or { Now: Surface.Ash }) flatT = i * 0.1f;
            }
            Check(upT > 0f && flatT > 0f && upT < flatT * 0.8f,
                "elements fire runs uphill faster than it crosses flat ground",
                $"8 m uphill={upT:0.0}s 8 m flat={flatT:0.0}s", "chem");

            // ---- v10 perf: the ground layers' direct writer places a tuft exactly as the old transform list did
            float putErr = 0f;
            foreach (var (pp, sy, rot, sc) in new[] { (new Vector3(1.5f, 0.2f, -3f), 1.27f, 0.9f, 1f), (new Vector3(-7f, -0.12f, 2f), 0.15f, 0f, 1f), (new Vector3(0f, 0f, 0f), 1f, -1.4f, 0.8f) })
            {
                var w1 = ElementView.PutForTest(pp, sy, rot, sc, new Color(0.2f, 0.5f, 0.1f, 0.9f));
                var w0 = ElementView.AtForTest(pp, sy, rot, sc, new Color(0.2f, 0.5f, 0.1f, 0.9f));
                for (int q = 0; q < w0.Length; q++) putErr = Mathf.Max(putErr, Mathf.Abs(w1[q] - w0[q]));
            }
            Check(putErr < 1e-4f, "elements ground layers: the direct buffer writer matches the transform it replaced", $"max error {putErr:0.000000}", "chem");

            // ---- the look and sound over a fire's life
            var (h0, b0, _) = ElementView.FlameShape(1f);
            var (h1, b1, _) = ElementView.FlameShape(0.5f);
            var (h2, b2, _) = ElementView.FlameShape(0.05f);
            bool life = h0 < h1 && h2 < h1 && b2.G < b1.G && b2.R < b1.R;
            bool tiers = ElementView.FireTier(3, false) == "fx_fire_s" && ElementView.FireTier(8, false) == "fx_fire_m" && ElementView.FireTier(40, false) == "fx_fire_l" && ElementView.FireTier(40, true) == "fx_sludge_burn";
            var t0 = Breakable.BurnTint(0f); var t1 = Breakable.BurnTint(1f);
            bool chars = t1.R + t1.G + t1.B < (t0.R + t0.G + t0.B) * 0.5f && t1.A > t0.A;
            bool roar = ElementAudio.FirePitch(2) > 1f && ElementAudio.FirePitch(200) < 0.8f;
            Check(life && tiers && chars && roar,
                "elements fire looks and sounds its age and size: a cell's flame catches small, roars tall, then sinks to red embers; 20+ cells make a blaze with a big fire and a smoke column; burning wood chars black; a blaze roars lower than a crackle",
                $"flame h={h0:0.00}/{h1:0.00}/{h2:0.00} tiers={tiers} chars={chars} pitch={ElementAudio.FirePitch(2):0.00}/{ElementAudio.FirePitch(200):0.00}", "chem");

            // ---- a fire dries, warms and thaws whoever stands beside it
            ElementWorld.Reset();
            ElementWorld.Grid.Wind = Vector2.Zero;
            var f = new Vector3(-30000f, 0f, 30200f);
            ElementWorld.Grid.Paint(f, new Vector2(10f, 10f), Surface.Stone, true);
            ElementWorld.Grid.Paint(f + new Vector3(-2f, 0f, 0f), new Vector2(2f, 2f), Surface.Brush, true);
            var body = new Node3D { Name = "FireWarmBody" };
            root.AddChild(body);
            body.GlobalPosition = f + new Vector3(0f, 0.1f, 0f);
            var host = new StatusHost { Name = "StatusHost", Organic = true };
            body.AddChild(host);
            await Frames(2);
            host.SetTimed(StatusIds.Wet, 1, 30f);
            host.SetTimed(StatusIds.Frozen, 1, 30f);
            bool before = host.Has(StatusIds.Wet) && host.Has(StatusIds.Frozen);
            ElementWorld.ApplyStimulusAt(f + new Vector3(-2f, 0.05f, 0f), Stimulus.Heat, 1.5f, 1f);
            for (int i = 0; i < 20; i++) ElementWorld.Step(0.1f);
            bool warmed = !host.Has(StatusIds.Wet) && !host.Has(StatusIds.Frozen) && !host.Has(StatusIds.Burn);
            Check(before && warmed,
                "elements standing beside a fire dries a wet body and thaws a frozen one (without setting it alight)",
                $"before={before} statuses={string.Join(",", host.Active.Keys)}", "chem");
        }
        finally
        {
            root.QueueFree();
            ElementWorld.Grid.Wind = Vector2.Zero;
            ElementWorld.Reset();
            ElementWorld.ClimateOn = true;
            Remiris.Field.WeatherHooks.Raining = rainWas;
            ElementWorld.AutoStep = keepAuto;
        }
    }
}
