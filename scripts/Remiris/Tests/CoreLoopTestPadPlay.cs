using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.Tests;

/// <summary>12/16 pad play-through fixes: the talk wheel answers the south button; the first move prompt names only
/// the device in hand. Tag: padplay.</summary>
public partial class CoreLoopTest
{
    async Task PadPlayTests()
    {
        const string T = "padplay";
        var forceWas = InputDevice.Force;
        var ui = new Remiris.UI.TalkWheelUi(); AddChild(ui); await Frames(2);
        static Dialogue.Option O(string text, string tone) { var o = new Dialogue.Option { Text = text, Tone = tone }; return o; }
        var spokes = TalkWheel.Arrange(new List<Dialogue.Option> { O("Follow them a few steps.", "investigate"), O("Stay and watch the plaza.", "reason") });
        ui.Open("Hooded child", "Still.", spokes); await Frames(3);
        Input.ParseInputEvent(new InputEventJoypadButton { Device = 0, ButtonIndex = PadMap.MenuConfirm, Pressed = true });
        await Frames(2);
        Input.ParseInputEvent(new InputEventJoypadButton { Device = 0, ButtonIndex = PadMap.MenuConfirm, Pressed = false });
        await Frames(2);
        int choice = ui.Choice, focused = ui.Focused;
        ui.QueueFree();
        InputDevice.Force = InputDevice.Kind.Xbox;
        string pad = Remiris.Levels.FestivalCourse.MovePrompt;
        InputDevice.Force = InputDevice.Kind.Keyboard;
        string keys = Remiris.Levels.FestivalCourse.MovePrompt;
        InputDevice.Force = forceWas;
        Check(choice >= 0 && choice == focused,
            "Pad play-through: the south button answers the talk wheel (the Festival's hooded child card sat unanswered on a pad)",
            $"choice={choice} focused={focused}", T);
        Check(pad.Contains("stick") && !pad.Contains("WASD") && !pad.Contains("mouse") && keys.Contains("WASD") && !keys.Contains("stick"),
            "Pad play-through: the first move prompt names only the device in hand",
            $"pad='{pad}' keys='{keys}'", T);

        // the first death locks the child, a stage beat starts under it, the death scene ends, then the stage ends:
        // the child must be free (before, the stage put back the "locked" it saved and the Festival froze)
        bool was = P.CutsceneLock;
        var stage = new Node();
        P.CutsceneLock = true; P.HoldStill(stage, true); P.CutsceneLock = false;
        bool heldByStage = P.CutsceneLock;
        P.HoldStill(stage, false);
        bool freeAfter = !P.CutsceneLock;
        // and the other order: a stage holds, the story locks and lets go, the stage ends
        P.HoldStill(stage, true); P.CutsceneLock = true; P.CutsceneLock = false; bool stillHeld = P.CutsceneLock; P.HoldStill(stage, false);
        bool freeAfter2 = !P.CutsceneLock;
        // a holder freed without letting go doesn't hold forever
        P.HoldStill(stage, true); stage.Free(); bool freedLetsGo = !P.CutsceneLock;
        P.CutsceneLock = was;
        Check(heldByStage && freeAfter && stillHeld && freeAfter2 && freedLetsGo,
            "Pad play-through: a stage beat or cutscene under the first death can't leave the child frozen",
            $"held={heldByStage} free={freeAfter} held2={stillHeld} free2={freeAfter2} freedHolder={freedLetsGo}", T);
    }
}
