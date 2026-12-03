using System.Threading.Tasks;
using Godot;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>Oriid's dialogue look (12/02): style C floats over a speaker in view, style B sits in the lower third with no
/// box; D-pad / W S moves the choice; one "go on" shows as a cue, not a list. Tag: talkui.</summary>
public partial class CoreLoopTest
{
    async Task TalkUiTests()
    {
        var ui = new StoryUi { Name = "TalkUiTest" };
        _main.AddChild(ui);
        await Frames(1);
        var cam = GetViewport().GetCamera3D();
        var speaker = new Node3D { Name = "TalkUiSpeaker" };
        _main.AddChild(speaker);
        if (cam != null) speaker.GlobalPosition = cam.GlobalPosition - cam.GlobalBasis.Z * 6f + Vector3.Down * 1.5f;
        ui.Anchor = speaker;
        ui.Open("Katrina", "\"Eyes on me.\"", new[] { "I'm all right.", "Where's Wade?", "Say nothing." });
        await Frames(2);
        bool floated = cam == null || ui.Mode == StoryUi.Look.Float;
        int f0 = ui.Focused;
        ui.Move(1); ui.Move(1); ui.Move(1);   // wraps
        bool wrapped = ui.Focused == f0 && ui.OptionCount == 3;
        ui.Move(1);
        int picked = ui.Focused;
        ui.Close();
        bool anchorCleared = ui.Anchor == null && !ui.CardOpen;

        ui.Open("The Archon speaks", "The music stops in the middle of a bar.", new[] { "Continue" });
        await Frames(2);
        bool lower = ui.Mode == StoryUi.Look.LowerThird && ui.OptionCount == 1 && ui.CardOpen;
        ui.Close();

        speaker.GlobalPosition = (cam?.GlobalPosition ?? Vector3.Zero) + (cam?.GlobalBasis.Z ?? Vector3.Back) * 8f;   // behind the camera
        ui.Anchor = speaker;
        ui.Open("Katrina", "\"...Wade?\"", new[] { "Continue" });
        await Frames(2);
        bool behindFallsBack = ui.Mode == StoryUi.Look.LowerThird;
        ui.Close();
        ui.QueueFree(); speaker.QueueFree();
        Check(floated && wrapped && picked == 1 && anchorCleared && lower && behindFallsBack,
            "dialogue: a speaker in view gets the floating line (style C); a card or a speaker out of view gets the boxless lower third (style B); D-pad moves and wraps",
            $"float={floated} wrap={wrapped} picked={picked} cleared={anchorCleared} lower={lower} behind={behindFallsBack} cam={cam != null}", "talkui");
    }
}
