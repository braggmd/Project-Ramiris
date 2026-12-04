using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Heat and voltage (OPTION, 12/04, Oriid's list): fire colour by temperature, hotter fires take more,
/// wet fuel dries before it burns (strong heat boils it dry at once), wet bodies take less fire, Volt arcs change
/// colour by level. Tag chem.</summary>
public partial class CoreLoopTest
{
    async Task HeatVoltTests()
    {
        bool keepAuto = ElementWorld.AutoStep;
        ElementWorld.AutoStep = false;
        ElementWorld.ClimateOn = false;
        bool rainWas = Remiris.Field.WeatherHooks.Raining;
        Remiris.Field.WeatherHooks.Raining = false;
        ElementWorld.Raining = false;
        var root = new Node3D { Name = "HeatRoot" };
        AddChild(root);
        try
        {
            var o = new Vector3(-36000f, 0f, 36000f);
            ElementWorld.Reset();
            var g = ElementWorld.Grid;
            Vector3 P(float x, float z) => o + new Vector3(x, 0.05f, z);

            // ---- fire colour by temperature: a quick cast burns orange, a charged one yellow-white, lightning white-blue
            g.Paint(o, new Vector2(30f, 3f), Surface.Brush, true);
            ElementWorld.ApplyStimulusAt(P(-12f, 0f), Stimulus.Heat, 0.6f, 0.3f);
            ElementWorld.ApplyStimulusAt(P(0f, 0f), Stimulus.Heat, 1.5f, 0.3f);
            ElementWorld.ApplyStimulusAt(P(12f, 0f), Stimulus.Heat, 2.2f, 0.3f);
            float tq = ElementWorld.CellAt(P(-12f, 0f))?.Temp ?? 0f, tc = ElementWorld.CellAt(P(0f, 0f))?.Temp ?? 0f, tl = ElementWorld.CellAt(P(12f, 0f))?.Temp ?? 0f;
            Color cq = Stimuli.FireTint(tq), cc = Stimuli.FireTint(tc), cl = Stimuli.FireTint(tl);
            bool order = tq < tc && tc < tl && tq >= 0.75f && tq < 0.85f && tc > 1.1f && tl > 1.45f;
            bool colours = cq.R > 0.9f && cq.G < 0.6f && cq.B < 0.3f    // orange
                && cc.G > 0.85f && cc.B > 0.3f                             // yellow-white
                && cl.B > 0.85f && cl.B >= cl.R - 0.1f;                    // white going blue
            Check(order && colours,
                "elements heat a fire's colour follows its temperature: a quick Pyre burns orange, a charged one yellow-white, a lightning strike white-blue",
                $"temps={tq:0.00}/{tc:0.00}/{tl:0.00} quick={cq.ToHtml(false)} charged={cc.ToHtml(false)} strike={cl.ToHtml(false)}", "chem");

            // ---- it settles to its fuel's temperature, hotter in a wind, and sinks to red as the fuel runs out
            var hotCell = ElementWorld.CellAt(P(0f, 0f));
            for (int i = 0; i < 40; i++) ElementWorld.Step(0.1f);
            float settled = hotCell.Burning ? hotCell.Temp : -1f;
            float dying = -1f;
            for (int i = 0; i < 300 && hotCell.Burning; i++) { ElementWorld.Step(0.1f); if (hotCell.Fuel / Stimuli.Fuel(hotCell.Base) < 0.12f) { dying = hotCell.Temp; break; } }
            for (int i = 0; i < 3000 && g.BurningCount > 0; i++) ElementWorld.Step(0.1f);
            ElementWorld.Reset();
            g.Wind = new Vector2(1.5f, 0f);
            g.Paint(o, new Vector2(6f, 3f), Surface.Brush, true);
            ElementWorld.ApplyStimulusAt(P(0f, 0f), Stimulus.Heat, 0.6f, 0.3f);
            var windCell = ElementWorld.CellAt(P(0f, 0f));
            for (int i = 0; i < 20; i++) ElementWorld.Step(0.1f);
            float windy = windCell.Temp;
            Check(settled > 0f && settled < tc && Mathf.Abs(settled - Stimuli.FuelTemp(Surface.Brush)) < 0.12f && dying > 0f && dying < 0.65f && windy > Stimuli.FuelTemp(Surface.Brush) + 0.1f,
                "elements heat a fire settles to its fuel's temperature, a wind fans it hotter, and it sinks to red as its fuel runs out",
                $"settled={settled:0.00} brush={Stimuli.FuelTemp(Surface.Brush):0.00} windy={windy:0.00} dying={dying:0.00}", "chem");
            for (int i = 0; i < 3000 && g.BurningCount > 0; i++) ElementWorld.Step(0.1f);

            // ---- wet fuel must dry first: a quick or charged Pyre only dries wet brush; a lightning-hot one boils it dry and lights it
            ElementWorld.Reset();
            g.Paint(o, new Vector2(10f, 3f), Surface.Brush, true);
            ElementWorld.ApplyStimulusAt(P(-3f, 0f), Stimulus.Wet, 1f, 0.3f);
            ElementWorld.ApplyStimulusAt(P(3f, 0f), Stimulus.Wet, 1f, 0.3f);
            var wq = ElementWorld.CellAt(P(-3f, 0f)); var wc = ElementWorld.CellAt(P(3f, 0f));
            bool bothWet = wq.Wet > 0f && wc.Wet > 0f;
            ElementWorld.ApplyStimulusAt(P(-3f, 0f), Stimulus.Heat, 0.6f, 0.3f);
            ElementWorld.ApplyStimulusAt(P(3f, 0f), Stimulus.Heat, 2.2f, 0.3f);
            ElementWorld.ApplyStimulusAt(P(-3f, 0f), Stimulus.Heat, 1.5f, 0.3f);
            bool chargedDried = wq.Wet <= 0f && !wq.Burning;
            var timber = ElemPart(root, "WetBeam", StructMat.Timber, new Vector3(1f, 1f, 1f), o + new Vector3(0f, 0.5f, 8f) - ElemO);
            var beam2 = ElemPart(root, "WetBeam2", StructMat.Timber, new Vector3(1f, 1f, 1f), o + new Vector3(4f, 0.5f, 8f) - ElemO);
            await Frames(2);
            timber.Receive(Stimulus.Wet, 1f); beam2.Receive(Stimulus.Wet, 1f);
            beam2.Receive(Stimulus.Heat, 2.2f);
            bool beamDried = false;
            for (int i = 0; i < 3 && !beamDried && !timber.Burning; i++) { timber.Receive(Stimulus.Heat, 1.5f); beamDried = timber.Wet <= 0f && !timber.Burning; }
            timber.Receive(Stimulus.Heat, 1.5f);   // dry now: the next charged cast lights it
            Check(bothWet && chargedDried && wc.Burning && wc.Temp > 1.4f && beamDried && timber.Burning && beam2.Burning && beam2.Temp > 1.4f,
                "elements heat wet things dry before they burn: a Pyre cast (even charged) only dries wet brush or a wet beam and the next one lights it; a lightning-hot blast boils them dry and lights them in one go",
                $"wet={bothWet} chargedDried={chargedDried} (wet {wq.Wet:0.0}) strike={wc.Burning} t={wc.Temp:0.00} beamDried={beamDried} thenLit={timber.Burning} beamStrike={beam2.Burning} t={beam2.Temp:0.00}", "chem");
            timber.Extinguish(); beam2.Extinguish();
            for (int i = 0; i < 3000 && g.BurningCount > 0; i++) ElementWorld.Step(0.1f);

            // ---- a hot fire melts the snow and ice beside it; an ordinary one doesn't touch the snow
            ElementWorld.Reset();
            // one cell of brush beside one cell of snow (cell centres), twice: one lit white-hot, one ordinary
            g.Paint(o + new Vector3(0.5f, 0f, 0.5f), new Vector2(0.9f, 0.9f), Surface.Brush, true);
            g.Paint(o + new Vector3(1.5f, 0f, 0.5f), new Vector2(0.9f, 0.9f), Surface.Snow, true);
            g.Paint(o + new Vector3(20.5f, 0f, 0.5f), new Vector2(0.9f, 0.9f), Surface.Brush, true);
            g.Paint(o + new Vector3(21.5f, 0f, 0.5f), new Vector2(0.9f, 0.9f), Surface.Snow, true);
            ElementWorld.ApplyStimulusAt(P(0.5f, 0.5f), Stimulus.Heat, 2.2f, 0.1f);
            ElementWorld.ApplyStimulusAt(P(20.5f, 0.5f), Stimulus.Heat, 0.6f, 0.1f);
            for (int i = 0; i < 20; i++) ElementWorld.Step(0.1f);
            var snowHot = ElementWorld.CellAt(P(1.5f, 0.5f)); var snowCool = ElementWorld.CellAt(P(21.5f, 0.5f));
            Check(snowHot?.Now == Surface.Mud && snowCool?.Now == Surface.Snow,
                "elements heat a white-hot fire melts the snow beside it to mud; an ordinary orange one leaves it",
                $"hot={snowHot?.Now} cool={snowCool?.Now}", "chem");
            for (int i = 0; i < 3000 && g.BurningCount > 0; i++) ElementWorld.Step(0.1f);

            // ---- wet or steaming bodies take less fire damage
            var dry = new Node3D { Name = "DryBody" }; root.AddChild(dry);
            var dh = new StatusHost { Name = "StatusHost", Organic = true }; dry.AddChild(dh);
            var wetB = new Node3D { Name = "WetBody" }; root.AddChild(wetB);
            var wh = new StatusHost { Name = "StatusHost", Organic = true }; wetB.AddChild(wh);
            wh.SetTimed(StatusIds.Wet, 1, 10f);
            Check(Mathf.IsEqualApprox(dh.FireDamageScale, 1f) && wh.FireDamageScale <= 0.5f + 0.001f,
                "elements heat a wet body takes half fire damage (the heat goes into drying it first); a dry one takes it all",
                $"dry={dh.FireDamageScale} wet={wh.FireDamageScale}", "chem");

            // ---- Volt arcs change colour with their level: pale blue, cyan-white, violet, white-pink
            ElementWorld.Reset();
            g.Paint(o, new Vector2(3f, 3f), Surface.Water, true);
            g.Paint(o + new Vector3(10f, 0f, 0f), new Vector2(3f, 3f), Surface.Water, true);
            ElementWorld.ApplyStimulusAt(P(0f, 0f), Stimulus.Shock, 0.6f, 0.5f);
            ElementWorld.ApplyStimulusAt(P(10f, 0f), Stimulus.Shock, 1.5f, 0.5f);
            float v1 = ElementWorld.CellAt(P(0f, 0f))?.Volt ?? 0f, v2 = ElementWorld.CellAt(P(10f, 0f))?.Volt ?? 0f;
            Color a = Stimuli.VoltTint(0.6f), b = Stimuli.VoltTint(1.2f), c = Stimuli.VoltTint(1.6f), d = Stimuli.VoltTint(2.2f);
            bool tints = a.B > a.R + 0.2f && b.G > 0.6f && b.B > 0.95f && c.R > c.G && c.B > c.G && d.R > 0.95f && d.G > 0.6f && d.R > d.B - 0.1f;
            Check(Mathf.IsEqualApprox(v1, 0.6f) && Mathf.IsEqualApprox(v2, 1.5f) && tints,
                "elements volt live water remembers the level of the shock through it, and arcs change colour with level: pale blue, cyan-white, violet, white-pink",
                $"volt={v1:0.0}/{v2:0.0} tints={a.ToHtml(false)},{b.ToHtml(false)},{c.ToHtml(false)},{d.ToHtml(false)}", "chem");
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
