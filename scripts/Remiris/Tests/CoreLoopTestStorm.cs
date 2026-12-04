using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Characters;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Storm warning (OPTION, 12/04): bolts seek the tallest iron near where they fall, iron and water hum and spark
/// for a moment before a strike (nothing is shocked yet, the AI director hears it), and a strike runs white-pink through
/// a wet crowd but stops at the dry. Tag chem.</summary>
public partial class CoreLoopTest
{
    async Task StormTests()
    {
        bool keepAuto = ElementWorld.AutoStep;
        ElementWorld.AutoStep = false;
        ElementWorld.ClimateOn = false;
        bool rainWas = Remiris.Field.WeatherHooks.Raining;
        Remiris.Field.WeatherHooks.Raining = false;
        ElementWorld.Raining = false;
        var root = new Node3D { Name = "StormRoot" };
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
            var o = new Vector3(-39000f, 0f, 39000f);
            ElementWorld.Reset();
            var g = ElementWorld.Grid;

            // ---- a bolt seeks the tallest standing iron near where it falls; with none in reach it lands where aimed
            var post = ElemPart(root, "IronPost", StructMat.Metal, new Vector3(0.4f, 6f, 0.4f), o + new Vector3(5f, 3f, 0f) - ElemO);
            var stub = ElemPart(root, "IronStub", StructMat.Metal, new Vector3(0.4f, 2f, 0.4f), o + new Vector3(-3f, 1f, 0f) - ElemO);
            var far = ElemPart(root, "FarSpire", StructMat.Metal, new Vector3(0.4f, 12f, 0.4f), o + new Vector3(30f, 6f, 0f) - ElemO);
            var wood = ElemPart(root, "TallTree", StructMat.Timber, new Vector3(0.6f, 9f, 0.6f), o + new Vector3(0f, 4.5f, 4f) - ElemO);
            await Frames(2);
            var hitAt = ElementWorld.StrikeTarget(o, 12f);
            var open = ElementWorld.StrikeTarget(o + new Vector3(0f, 0f, -60f), 12f);
            Check(new Vector2(hitAt.X - post.Center.X, hitAt.Z - post.Center.Z).Length() < 0.5f && hitAt.Y > o.Y + 5.5f && open.IsEqualApprox(o + new Vector3(0f, 0f, -60f)),
                "elements storm a bolt seeks the tallest standing iron near where it falls (not a taller tree, not a spire out of reach); with no iron near it lands where aimed",
                $"hit={hitAt - o} post={post.Center - o} open={open - o}", "chem");
            post.QueueFree(); stub.QueueFree(); far.QueueFree(); wood.QueueFree();
            await Frames(2);

            // ---- the hum: iron and water round the spot spark for a moment before the strike, nobody is shocked, the director hears it
            ElementWorld.Reset();
            g.Paint(o, new Vector2(3f, 3f), Surface.Water, true);
            g.Paint(o + new Vector3(20f, 0f, 0f), new Vector2(3f, 3f), Surface.Water, true);
            var gate = ElemPart(root, "HumGate", StructMat.Metal, new Vector3(2f, 2f, 0.2f), o + new Vector3(2f, 1f, 2f) - ElemO);
            var (wader, wHp) = Body("Wader", o + new Vector3(0.5f, 0.1f, 0f));
            await Frames(2);
            int warns = 0, hums = 0;
            void OnAlert(ElementSense.AlertInfo a) { if (a.Kind == ElementSense.AlertKind.StrikeWarning) warns++; }
            void OnEv(ElementEvent e) { if (e.Kind == ElementEventKind.Hum) hums++; }
            ElementSense.Alert += OnAlert; ElementWorld.Reacted += OnEv;
            ElementWorld.StormWarn(o + new Vector3(0f, 0.05f, 0f), 1.5f);
            ElementSense.Alert -= OnAlert; ElementWorld.Reacted -= OnEv;
            var near = ElementWorld.CellAt(o + new Vector3(0f, 0.05f, 0f)); var away = ElementWorld.CellAt(o + new Vector3(20f, 0.05f, 0f));
            bool humming = near.Hum > 0f && near.Charge <= 0f && away.Hum <= 0f && gate.Humming > 0f && gate.Charged <= 0f;
            for (int i = 0; i < 20; i++) ElementWorld.Step(0.1f);
            Check(humming && warns == 1 && hums == 1 && Mathf.IsEqualApprox(wHp.Current, wHp.MaxHealth) && !wader.Has(StatusIds.Charged) && near.Hum <= 0f && gate.Humming <= 0f,
                "elements storm before a strike the water and iron round the spot hum and spark for a moment (nobody is shocked yet), the AI director hears the warning, and the hum fades",
                $"humming={humming} warns={warns} hums={hums} wader={wHp.Current:0} charged={wader.Has(StatusIds.Charged)} after={near.Hum:0.0}/{gate.Humming:0.0}", "chem");
            wader.Body.QueueFree(); gate.QueueFree();

            // ---- the strike lands white-pink and runs through a wet crowd, but stops at a dry body
            ElementWorld.Reset();
            g.Paint(o, new Vector2(3f, 3f), Surface.Water, true);
            var crowd = new[] { Body("Wet1", o + new Vector3(0.5f, 0.1f, 0f)), Body("Wet2", o + new Vector3(3.5f, 0.1f, 0f)), Body("Wet3", o + new Vector3(6.5f, 0.1f, 0f)) };
            foreach (var (h, _) in crowd) h.SetTimed(StatusIds.Wet, 1, 20f);
            var (dry, dHp) = Body("Dry", o + new Vector3(6.5f, 0.1f, -3f));
            await Frames(1);
            Remiris.Field.WeatherHooks.RequestSkyStrike(o + new Vector3(0.5f, 0.05f, 0f), 1f);
            var cell = ElementWorld.CellAt(o + new Vector3(0.5f, 0.05f, 0f));
            bool allHit = crowd.All(c => c.hp.Current < c.hp.MaxHealth);
            Check(cell != null && cell.Volt >= 2.2f - 0.01f && allHit && Mathf.IsEqualApprox(dHp.Current, dHp.MaxHealth),
                "elements storm a strike lands white-pink (top-level arcs) and runs on through a wet crowd standing apart, but a dry body beside them is spared",
                $"volt={cell?.Volt:0.0} crowd={string.Join(",", crowd.Select(c => c.hp.Current.ToString("0")))} dry={dHp.Current:0}", "chem");

            // ---- the one weather call: retargets to the iron, hums, and lands the bolt there after the lead
            ElementWorld.Reset();
            var rod = ElemPart(root, "Rod", StructMat.Metal, new Vector3(0.3f, 5f, 0.3f), o + new Vector3(30f, 2.5f, 3f) - ElemO);
            await Frames(2);
            int req0 = Remiris.Field.WeatherHooks.SkyStrikeRequests;
            Vector3? warned = null;
            void OnWarn(Vector3 p, float lead) => warned = p;
            ElementWorld.StrikeWarned += OnWarn;
            var spot = ElementWorld.WarnedStrike(o + new Vector3(30f, 0.05f, 0f), 1f, 0.5f);
            ElementWorld.StrikeWarned -= OnWarn;
            bool waited = Remiris.Field.WeatherHooks.SkyStrikeRequests == req0 && rod.Humming > 0f;
            await Frames(60);
            Check(waited && warned == spot && Mathf.Abs(spot.Z - rod.Center.Z) < 0.3f && Remiris.Field.WeatherHooks.SkyStrikeRequests == req0 + 1,
                "elements storm the weather's one strike call retargets to the iron rod, hums it, tells the weather where, and lands the bolt there after the warning",
                $"waited={waited} warned={warned - o} spot={spot - o} strikes={Remiris.Field.WeatherHooks.SkyStrikeRequests - req0}", "chem");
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
