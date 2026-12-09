using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 world chemistry (OPTION, 12/04): what the AI reads from the elements (Powers/Elements/ElementSense.cs). Tag chem.</summary>
public partial class CoreLoopTest
{
    async Task ElementSenseTests()
    {
        bool keepAuto = ElementWorld.AutoStep;
        ElementWorld.AutoStep = false;
        ElementWorld.ClimateOn = false;
        ElementWorld.Reset();
        var root = new Node3D { Name = "SenseRoot" };
        AddChild(root);
        var alerts = new List<ElementSense.AlertInfo>();
        void OnAlert(ElementSense.AlertInfo a) => alerts.Add(a);
        ElementSense.Alert += OnAlert;
        try
        {
            var o = new Vector3(-32000f, 0f, 32000f);
            var g = ElementWorld.Grid;
            g.Paint(o, new Vector2(40f, 40f), Surface.Grass, true);
            g.Paint(o + new Vector3(12f, 0f, 0f), new Vector2(10f, 10f), Surface.Water, true);
            g.Paint(o + new Vector3(-12f, 0f, 10f), new Vector2(4f, 4f), Surface.Ice, true);
            var crystal = ElemPart(root, "SenseCrystal", StructMat.Crystal, new Vector3(0.6f, 0.8f, 0.6f), o + new Vector3(0f, 0.4f, -14f) - ElemO);
            await Frames(2);

            // ---- hazards: what is where, the nearest, and the way out
            ElementWorld.ApplyStimulusAt(o + new Vector3(-12f, 0.05f, -10f), Stimulus.Heat, 1.5f, 1f);
            bool flags = ElementSense.HazardsAt(o + new Vector3(-12f, 0.05f, -10f)).HasFlag(ElementSense.Hazards.Fire)
                && ElementSense.HazardsAt(o + new Vector3(12f, 0.05f, 0f)).HasFlag(ElementSense.Hazards.DeepWater)
                && ElementSense.HazardsAt(o + new Vector3(-12f, 0.05f, 10f)).HasFlag(ElementSense.Hazards.Ice)
                && ElementSense.HazardsAt(o + new Vector3(0f, 0.05f, 0f)) == ElementSense.Hazards.None;
            var near = ElementSense.Nearest(o + new Vector3(-12f, 0.05f, -6f), 6f);
            var away = ElementSense.AwayFrom(o + new Vector3(-12f, 0.05f, -7f), 6f);
            Check(flags && near is { kind: ElementSense.Hazards.Fire } && away.Z > 0.7f,
                "elements AI sense: the AI reads fire, deep water and ice at a spot, finds the nearest fire, and gets the way out (away from it)",
                $"flags={flags} near={near?.kind} {near?.dist:0.0} away={away}", "chem");

            // ---- exploits round a target
            var wet = ElementSense.Exploits(o + new Vector3(12f, 0.05f, 0f)).Select(x => x.Kind).ToList();
            var dry = ElementSense.Exploits(o + new Vector3(0f, 0.05f, -12f)).Select(x => x.Kind).ToList();
            Check(wet.Contains("shock_water") && wet.Contains("freeze_wet") && dry.Contains("ignite_fuel") && dry.Contains("detonate_crystal"),
                "elements AI sense: a target in water can be shocked or frozen; one on dry grass beside storm crystals can be burned or blown up",
                $"wet=[{string.Join(",", wet)}] dry=[{string.Join(",", dry)}]", "chem");

            // ---- alerts for the director: a fire starts (by the player) and becomes a blaze; a pool goes live; a strike; no spam
            alerts.Clear();
            ElementWorld.ApplyStimulusAt(o + new Vector3(0f, 0.05f, 8f), Stimulus.Heat, 1.5f, 1.5f, P);
            for (int i = 0; i < 200; i++) ElementWorld.Step(0.1f);
            var started = alerts.FirstOrDefault(a => a.Kind == ElementSense.AlertKind.FireStarted && a.At.DistanceTo(o + new Vector3(0f, 0f, 8f)) < 6f);
            bool blaze = alerts.Any(a => a.Kind == ElementSense.AlertKind.Blaze);
            ElementWorld.ApplyStimulusAt(o + new Vector3(12f, 0.05f, 0f), Stimulus.Shock, 1.5f, 1f);
            ElementWorld.ApplyStimulusAt(o + new Vector3(13f, 0.05f, 1f), Stimulus.Shock, 1.5f, 1f);
            ElementWorld.Step(0.1f);
            int live = alerts.Count(a => a.Kind == ElementSense.AlertKind.PoolLive);
            Remiris.Field.WeatherHooks.RequestSkyStrike(o + new Vector3(-15f, 0.05f, 15f), 1f);
            ElementWorld.Step(0.1f);
            bool strike = alerts.Any(a => a.Kind == ElementSense.AlertKind.Strike);
            int fireAlerts = alerts.Count(a => a.Kind is ElementSense.AlertKind.FireStarted);
            Check(started.Cause == P && blaze && live == 1 && strike && fireAlerts <= 4,
                "elements AI sense: the director hears a player-lit fire start and grow into a blaze, a pool going live (once, not per cell) and a lightning strike",
                $"started={started.Kind}/{started.Cause?.Name} blaze={blaze} poolLive={live} strike={strike} fireStarted={fireAlerts} total={alerts.Count}", "chem");
        }
        finally
        {
            ElementSense.Alert -= OnAlert;
            root.QueueFree();
            ElementWorld.Reset();
            ElementWorld.ClimateOn = true;
            ElementWorld.AutoStep = keepAuto;
        }
    }
}
