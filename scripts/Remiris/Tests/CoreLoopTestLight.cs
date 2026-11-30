using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;

namespace Remiris.Tests;

/// <summary>LightSystem samples lamps live. A broken or switched-off lamp leaves the sample; a relit lamp returns.
/// Darkness never creates or removes a hide.</summary>
public partial class CoreLoopTest
{
    async Task LightPocketTests()
    {
        StealthTuning.DarknessAffectsSight = true;
        if (!LightSystem.Active && _main != null) LightSystem.Build(_main);
        var root = new Node3D { Name = "LightPocketRig" };
        _main.AddChild(root);
        var at = new Vector3(180f, 0.05f, 180f);
        var head = new MeshInstance3D { Name = "Head" };
        var light = new OmniLight3D { Name = "Light" };
        root.AddChild(head); root.AddChild(light);
        head.GlobalPosition = at + Vector3.Up * 3f;
        light.GlobalPosition = head.GlobalPosition;
        var lamp = new BreakableLamp { Name = "Breakable", LampName = "LightPocket", Head = head, Light = light };
        head.AddChild(lamp);
        lamp.Setup(LampKind.Gas);
        await Frames(2);

        float lit = LightSystem.LevelAt(at);
        float litSight = LightSystem.SightRangeMult(at);
        lamp.Shatter(GetTree());
        float broken = LightSystem.LevelAt(at);
        float brokenSight = LightSystem.SightRangeMult(at);
        lamp.Repair();
        float relit = LightSystem.LevelAt(at);
        light.Visible = false;
        float off = LightSystem.LevelAt(at);
        light.Visible = true;
        float onAgain = LightSystem.LevelAt(at);
        Check(lit > broken && lit >= 0.5f && broken < 0.5f && relit >= 0.5f && off < 0.5f && onAgain >= 0.5f
              && litSight > brokenSight && Near(brokenSight, StealthTuning.DarknessSightRangeMult, 0.01f),
            "A point in a lamp's pool is lit, goes dark when the lamp breaks or is switched off, and lights again when the lamp returns",
            $"level lit={lit:0.00} broken={broken:0.00} repaired={relit:0.00} hidden={off:0.00} shown={onAgain:0.00} sight {litSight:0.00}->{brokenSight:0.00}");

        var hide = _main.FindChild("HideWestFountain", true, false) as Node3D;
        bool hideSame = false;
        string hideDetail = "no hide";
        if (hide != null)
        {
            var feet = hide.GlobalPosition + Vector3.Up * 0.05f;
            bool inSpot = HideSpot.At(feet) != null;
            float poolOn = LightSystem.LevelAt(feet);
            await Place(feet, 0f, 4);
            P.DebugCrouch(true);
            await Frames(2);
            bool hiddenOn = P.Hidden;
            light.Visible = false;
            lamp.Shatter(GetTree());
            float poolOff = LightSystem.LevelAt(feet);
            bool inSpotOff = HideSpot.At(feet) != null;
            bool hiddenOff = P.Hidden;
            light.Visible = true;
            lamp.Repair();
            P.ClearCrouch();
            hideSame = inSpot && inSpotOff && hiddenOn && hiddenOff && poolOn < 0.5f && poolOff < 0.5f;
            hideDetail = $"contains={inSpot}/{inSpotOff} hidden={hiddenOn}/{hiddenOff} pool={poolOn:0.00}/{poolOff:0.00}";
        }
        Check(hideSame,
            "A hide spot hides the same with the lamp on or off. Breaking a lamp makes dark; it does not make a hide",
            hideDetail);

        lamp.QueueFree();
        root.QueueFree();
        await Frames(2);
    }
}
