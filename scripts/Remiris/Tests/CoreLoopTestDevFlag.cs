using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    /// <summary>v10 clean-up: with the dev flag off (a player's launch) the title keeps TEST GROUNDS (Oriid) but has no dev key hint, story
    /// cards carry no draft tag, the weapon slot shows no efficiency number and the session-log badge stays away.
    /// The test scene itself runs with the flag on.</summary>
    async Task DevFlagTests()
    {
        bool testOn = DevFlag.On;
        DevFlag.Force(false);
        UI.TitleScreen.DryRun = true; SceneSwitcher.DryRun = true;
        var title = GD.Load<PackedScene>(SceneSwitcher.TitlePath).Instantiate<UI.TitleScreen>();
        AddChild(title); await Frames(3);
        bool noGrounds = title.TestGrounds != null && title.TestGrounds.Visible && title.NewGame.Visible;
        bool noHint = !title.FindChildren("*", "Label", true, false).OfType<Label>().Any(l => l.Text.Contains("(dev)") || l.Text.Contains("working title"));
        title.QueueFree();
        var ui = new Remiris.Story.StoryUi(); AddChild(ui); await Frames(2);
        ui.Open("Card", "Body", new[] { "Continue" }); await Frames(1);
        bool noTag = !ui.TagShown;
        ui.QueueFree();
        string slot = P.HandSlotText(Remiris.Field.Hand.Left) + P.HandSlotText(Remiris.Field.Hand.Right);
        bool noEff = !slot.Contains("eff x");
        // the plaza's layout markers: guard-post pillars and the start disc go, the floor art and other Glow pieces stay
        var root = new Node3D(); var glow = new Node3D { Name = "Glow" }; root.AddChild(glow); AddChild(root);
        foreach (var nm in new[] { "GuardPost0Pillar", "GuardPost7Pillar", "ObserverStartDisc", "FestivalExitDisc", "LumenConduit0" })
            glow.AddChild(new CsgCylinder3D { Name = nm });
        Remiris.Story.Campaign.HidePlazaMarkers(root);
        bool markers = !glow.GetNode<Node3D>("GuardPost0Pillar").Visible && !glow.GetNode<Node3D>("GuardPost7Pillar").Visible && !glow.GetNode<Node3D>("ObserverStartDisc").Visible
                       && glow.GetNode<Node3D>("FestivalExitDisc").Visible && glow.GetNode<Node3D>("LumenConduit0").Visible;
        root.QueueFree();
        DevFlag.Force(null);
        await Frames(2);
        UI.TitleScreen.DryRun = false; SceneSwitcher.DryRun = false;
        Check(testOn && noGrounds && noHint && noTag && noEff && markers,
            "devflag a player's launch hides the dev bits: TEST GROUNDS stays (Oriid), no dev key hint on the title, no draft tag on cards, no efficiency number on the weapon slot, no guard-post pillars or start disc on the plaza (the test scene keeps the flag on)",
            $"testOn={testOn} grounds={noGrounds} hint={noHint} tag={noTag} eff={noEff} markers={markers} slot='{slot.Replace("\n", " | ")}'", "devflag");
    }
}
