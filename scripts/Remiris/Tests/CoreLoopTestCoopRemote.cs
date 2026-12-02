using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Coop;
using Remiris.Core;

namespace Remiris.Tests;

/// <summary>v9 co-op C4 prep (OPTION): Steam Remote Play Together hands a remote friend's controller to the game as one
/// more local pad, and their keys as the host's own keyboard. So: Start on any pad player 1 is not using drops that pad in
/// as player 2, whatever its number; the keyboard stays with player 1; a pad that disconnects leaves at a safe moment.
/// Tag: coop.</summary>
public partial class CoreLoopTest
{
    async Task CoopRemotePlayTests()
    {
        if (P == null) return;
        ReleaseAll();
        bool keysWas = CoopInput.KeyboardSeat2;
        CoopInput.KeyboardSeat2 = false;
        var session = CoopSession.Make(P);
        session.GuestSavePath = "user://test_coop/guest_remote.json";
        AddChild(session);
        await Frames(2);
        void Pad(int device, Godot.JoyButton b, bool down) => Input.ParseInputEvent(new InputEventJoypadButton { Device = device, ButtonIndex = b, Pressed = down });

        // player 1 on pad 0; a remote friend's controller shows up as pad 2 and presses Start
        Pad(0, Godot.JoyButton.A, true); Pad(0, Godot.JoyButton.A, false);
        await Frames(2);
        Pad(2, Godot.JoyButton.Start, true); Pad(2, Godot.JoyButton.Start, false);
        await Frames(6);
        bool join1 = session.Joined && CoopInput.PadOf[0] == 0 && CoopInput.PadOf[1] == 2 && !(P.PauseUi?.IsOpen ?? false)
                     && InputMap.ActionGetEvents("p2_" + InputActions.Jump).OfType<InputEventJoypadButton>().All(e => e.Device == 2)
                     && CoopInput.EventFor(0, new InputEventKey { PhysicalKeycode = Key.I }) && !CoopInput.EventFor(1, new InputEventKey { PhysicalKeycode = Key.I });
        string drop1 = session.LastDropIn;
        // their controller drops (stream ended): player 2 leaves at the next safe moment
        session.DebugJoy(2, false);
        await Frames(6);
        bool gone = !session.Joined && session.Leaves == 1 && !CoopInput.Active;

        // player 1 on keyboard and mouse; the remote friend's pad is pad 0, the only pad
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.F24, PhysicalKeycode = Key.F24, Pressed = true });
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.F24, PhysicalKeycode = Key.F24, Pressed = false });
        await Frames(2);
        Pad(0, Godot.JoyButton.Start, true); Pad(0, Godot.JoyButton.Start, false);
        await Frames(6);
        bool join2 = session.Joined && CoopInput.PadOf[0] == CoopInput.NoPad && CoopInput.PadOf[1] == 0 && !(P.PauseUi?.IsOpen ?? false)
                     && !CoopInput.EventFor(0, new InputEventJoypadButton { Device = 0 }) && CoopInput.EventFor(1, new InputEventJoypadButton { Device = 0 });
        string drop2 = session.LastDropIn;
        session.RequestLeave();
        await Frames(6);
        bool gone2 = !session.Joined;
        session.QueueFree();
        await Frames(3);
        CoopInput.KeyboardSeat2 = keysWas;
        P.Cam?.Camera?.MakeCurrent();
        ReleaseAll();
        Check(join1 && gone && join2 && gone2,
            "coop C4 prep (Remote Play Together): Start on any pad player 1 is not using drops that pad in as player 2 without pausing; the keyboard stays with player 1; a controller that drops out leaves at a safe moment",
            $"join1={join1} ({drop1}) gone={gone} join2={join2} ({drop2}) gone2={gone2}", "coop");
    }
}
