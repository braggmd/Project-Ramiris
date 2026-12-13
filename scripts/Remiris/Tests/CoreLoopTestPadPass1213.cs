using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Story;
using Remiris.Systems;
using Remiris.UI;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>12/13 controller-only pass over the new screens (menus rules: focus inside on open, never lost, Circle goes
/// back one step): Pause > WAIT, the Remember / Clean load card on the Load screen, and the talk cards with the D-pad and
/// the left stick. Everything here is pressed with pad events only. Tag: padpass (also runs with menus).</summary>
public partial class CoreLoopTest
{
    async Task Stick(float y)
    {
        Input.ParseInputEvent(new InputEventJoypadMotion { Axis = Godot.JoyAxis.LeftY, AxisValue = y, Device = 0 });
        await Frames(2);
        Input.ParseInputEvent(new InputEventJoypadMotion { Axis = Godot.JoyAxis.LeftY, AxisValue = 0f, Device = 0 });
        await Frames(2);
    }

    async Task Tap(JoyButton b) { await JoyButton(b, true); await JoyButton(b, false); }

    async Task PadPass1213Tests()
    {
        const string T = "padpass";
        InputDevice.Force = InputDevice.Kind.PlayStation;
        var vp = GetViewport();
        var flags0 = StoryFlags.All.ToList();

        // ---- Pause > WAIT with the pad: Cross opens it on its first row, Cross waits, Circle comes back to WAIT
        var pause = P.PauseUi;
        bool waitOk = false; string waitInfo = "no pause menu";
        if (pause != null)
        {
            bool wt0 = WorldTime.Enabled;
            pause.Open(); await Frames(2);
            pause.WaitButton.GrabFocus(); await Frames(1);
            await Tap(Godot.JoyButton.A); await Frames(2);
            bool opened = pause.WaitUi.Visible && vp.GuiGetFocusOwner() == pause.WaitUi.Rows[0];
            await Tap(Godot.JoyButton.DpadDown);
            bool second = vp.GuiGetFocusOwner() == pause.WaitUi.Rows[1];
            int m0 = CityClock.Minutes;
            await Tap(Godot.JoyButton.A); await Frames(1);
            bool waited = CityClock.Minutes == m0 + 180 && pause.WaitUi.Visible && pause.WaitUi.Rows.Contains(vp.GuiGetFocusOwner() as Button);
            await Tap(Godot.JoyButton.B); await Frames(2);
            bool back = !pause.WaitUi.Visible && pause.IsOpen && vp.GuiGetFocusOwner() == pause.WaitButton;
            pause.Close(); await Frames(2);
            var (walked, report) = await AuditPage("WAIT", pause.WaitUi, () => { pause.Open(); pause.WaitUi.Open(P); }, () => pause.WaitUi.Visible);
            if (pause.IsOpen) pause.Close();
            await Frames(2);
            WorldTime.Enabled = wt0;
            waitOk = opened && second && waited && back && walked;
            waitInfo = $"opened={opened} second={second} waited={waited} ({m0}->{CityClock.Minutes}) back={back} audit=[{report}]";
        }
        Check(waitOk, "pad pass 12/13: Pause > WAIT works on the pad alone (Cross opens it on its first row, the D-pad walks the rows, Cross waits, Circle returns to WAIT)", waitInfo, T);

        // ---- the Remember / Clean load card: Cross on a save opens it on REMEMBER; the D-pad can't leave it; Circle backs out
        SaveSystem.DeleteAll();
        var sd = new SaveData { Slot = "slot1", Phase = "campaign", Checkpoint = "quest:q_main_ch2_safehouse", Flags = new() { StoryChapters.FlagRemember } };
        typeof(SaveSystem).GetMethod("Write", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.Invoke(null, new object[] { sd, null });
        string why = SaveSystem.Exists("slot1") ? "" : "not written";
        var slots = SaveSlotsScreen.Make(); AddChild(slots); await Frames(1);
        slots.Open(SaveSlotsScreen.Mode.Load); await Frames(2);
        int si = System.Array.IndexOf(SaveSystem.Slots, "slot1");
        slots.SlotButtons[si].GrabFocus(); await Frames(1);
        SaveSystem.DryRunLoad = true;
        await Tap(Godot.JoyButton.A); await Frames(1);
        bool card = slots.ChoiceOpen && vp.GuiGetFocusOwner() == slots.RememberButton;
        bool stays = true;
        foreach (var d in new[] { Godot.JoyButton.DpadUp, Godot.JoyButton.DpadDown, Godot.JoyButton.DpadLeft })
        {
            slots.RememberButton.GrabFocus(); await Frames(1);
            await Tap(d); await Frames(1);
            var f = vp.GuiGetFocusOwner();
            if (f != slots.RememberButton && f != slots.CleanButton) stays = false;
        }
        slots.RememberButton.GrabFocus(); await Frames(1);
        await Tap(Godot.JoyButton.DpadRight);
        bool toClean = vp.GuiGetFocusOwner() == slots.CleanButton;
        await Tap(Godot.JoyButton.A); await Frames(1);
        bool clean = SaveSystem.Pending?.Slot == "slot1" && Rewind.Pending == Rewind.Mode.Clean;
        SaveSystem.Pending = null; Rewind.Pending = Rewind.Mode.Clean;
        slots.Open(SaveSlotsScreen.Mode.Load); await Frames(2);
        slots.SlotButtons[si].GrabFocus(); await Frames(1);
        await Tap(Godot.JoyButton.A); await Frames(1);
        await Tap(Godot.JoyButton.B); await Frames(1);
        bool backOut = !slots.ChoiceOpen && slots.Visible && vp.GuiGetFocusOwner() == slots.SlotButtons[si];
        await Tap(Godot.JoyButton.B); await Frames(1);
        bool closed = !slots.Visible;
        SaveSystem.DryRunLoad = false; SaveSystem.Pending = null;
        slots.QueueFree();
        SaveSystem.DeleteAll();
        Check(why == "" && card && stays && toClean && clean && backOut && closed,
            "pad pass 12/13: the Remember / Clean load card on the pad (Cross on a save opens it on REMEMBER, the D-pad stays on its two buttons, Cross on CLEAN LOAD loads clean, Circle closes the card back onto the save, Circle again leaves)",
            $"saved='{why}' card={card} stays={stays} toClean={toClean} clean={clean} backOut={backOut} closed={closed} focus={vp.GuiGetFocusOwner()?.Name}", T);

        // ---- talk cards: the D-pad and the left stick both move the highlight, and Cross picks the highlighted reply
        var ui = new StoryUi(); AddChild(ui); await Frames(1);
        ui.Open("Nell Ambry", "The writ opens doors that want to be opened. The rest you knock on.", new[] { "Which doors?", "I'll knock.", "Not tonight." });
        await Frames(3);
        await Tap(Godot.JoyButton.DpadDown);
        int afterPad = ui.Focused;
        await Stick(1f);
        int afterStick = ui.Focused;
        await Stick(-1f);
        int backUp = ui.Focused;
        await Stick(1f);
        await Tap(Godot.JoyButton.A); await Frames(1);
        int picked = ui.Choice;
        ui.Close(); ui.QueueFree();
        Check(afterPad == 1 && afterStick == 2 && backUp == 1 && picked == 2,
            "pad pass 12/13: on a talk card the D-pad and the left stick both move the highlight one reply per tap, and Cross picks the highlighted reply",
            $"pad={afterPad} stick={afterStick} up={backUp} picked={picked}", T);

        StoryFlags.Load(flags0);
        InputDevice.Force = null;
        await Frames(2);
    }
}
