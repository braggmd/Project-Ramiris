using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Field;
using Remiris.Platform;
using Remiris.Shared;
using Remiris.UI;

namespace Remiris.Tests;

/// <summary>UI rework (Oriid 12/10): no three cards in play, hand marks, one prompt line, one button-name source, the HUD
/// steps back under pages and talks, the pack lists the hands' kit. Tag: uirework (also runs with hud).</summary>
public partial class CoreLoopTest
{
    async Task UiReworkTests()
    {
        if (P.ChildMode) P.DebugUi.SetChildMode(false);
        bool dbg0 = DebugSettings.DebugHud;
        DebugSettings.DebugHud = false;
        InputDevice.Force = InputDevice.Kind.Keyboard;
        await Frames(3);
        // 1. the three cards are gone from normal play; F9 brings them back; their text still tracks the hands
        bool gone = !P.Hud.CardsVisible && P.Hud.PairLine(1).Length > 0;
        DebugSettings.DebugHud = true; await Frames(2);
        bool debugBack = P.Hud.CardsVisible;
        DebugSettings.DebugHud = false; await Frames(2);
        Check(gone && debugBack && !P.Hud.CardsVisible,
            "UI rework: the LEFT / GRIP / RIGHT cards are off in normal play and on the debug HUD (F9)", $"play={gone} f9={debugBack}", "uirework");

        // 2. one source of button names: keyboard reads as it always did; each pad family gets its own names
        string kUse = Keys.Chip(InputActions.Use, InputGlyphs.Family.Keyboard), xUse = Keys.Chip(InputActions.Use, InputGlyphs.Family.Xbox), pUse = Keys.Chip(InputActions.Use, InputGlyphs.Family.PlayStation);
        string kBlock = Keys.Chip(InputActions.Stealth, InputGlyphs.Family.Keyboard), xBlock = Keys.Chip(InputActions.Stealth, InputGlyphs.Family.Xbox), pBlock = Keys.Chip(InputActions.Stealth, InputGlyphs.Family.PlayStation);
        string kLeft = Keys.Chip(InputActions.HandLeft, InputGlyphs.Family.Keyboard);
        Check(kUse == "E" && xUse == "X" && pUse == "Square" && xBlock == "RB" && pBlock == "R1" && kBlock.Length > 0 && kLeft == "LMB",
            "UI rework: Keys names each button from the live bindings per device (E / X / Square, RB / R1)", $"use={kUse}/{xUse}/{pUse} block={kBlock}/{xBlock}/{pBlock} left={kLeft}", "uirework");

        // 3. story prompts written with [E] follow the device in use; other text is left alone
        string kb = Keys.Live("[E] Ring the bell");
        InputDevice.Force = InputDevice.Kind.PlayStation; await Frames(1);
        string ps = Keys.Live("[E] Ring the bell"), ps2 = Keys.Live("E  take the fallen knight's sword"), plain = Keys.Live("Crouch to approach");
        string prompt = P.Prompt(InputActions.Stealth);
        InputDevice.Force = InputDevice.Kind.Keyboard; await Frames(1);
        Check(kb == "[E] Ring the bell" && ps == "[Square] Ring the bell" && ps2.StartsWith("Square  take") && plain == "Crouch to approach" && prompt == "R1",
            "UI rework: [E] prompts and the HUD's button names swap to the pad in use (PlayStation: Square, R1)", $"kb='{kb}' ps='{ps}' ps2='{ps2}' plain='{plain}' block='{prompt}'", "uirework");

        // 4. the fight prompt line uses the same names
        P.CombatOverride = () => true; await Frames(3);
        bool kbLine = P.Hud.ActivePrompts.Any(a => a.StartsWith("block") && a.EndsWith(":" + kBlock));
        InputDevice.Force = InputDevice.Kind.Xbox; await Frames(3);
        bool xLine = P.Hud.ActivePrompts.Any(a => a.StartsWith("block") && a.EndsWith(":RB"));
        string chip = P.Hud.HandChip(1);
        InputDevice.Force = InputDevice.Kind.Keyboard;
        P.CombatOverride = null; await Frames(3);
        Check(kbLine && xLine && chip == "RT",
            "UI rework: the prompt line and the hand marks' buttons come from the bindings and swap with the device", $"kb={kbLine} xbox={xLine} right mark='{chip}' prompts='{string.Join(",", P.Hud.ActivePrompts)}'", "uirework");

        // 5. the play HUD steps back under a page and comes back after
        P.Health.Damage(5f); await Frames(4);
        float before = P.Hud.VitalsAlpha;
        P.PauseUi.Open(); P.PauseUi.OpenPack();
        for (int i = 0; i < 40; i++) await Frames(1);
        bool quiet = P.Hud.Quiet && P.Hud.VitalsAlpha < 0.2f && P.Hud.PromptsAlpha < 0.2f;
        // 6. the pack page lists the hands' kit, so it never says it is empty while the hands hold something
        var pack = P.PauseUi.PackUi;
        bool kit = pack != null && (P.Inventory.LeftHand == null && P.Inventory.RightHand == null && P.Inventory.Items.Count == 0 || pack.KitLines.Count > 0);
        pack?.Close(); P.PauseUi.Close();
        for (int i = 0; i < 20; i++) await Frames(1);
        bool back = !P.Hud.Quiet && P.Hud.VitalsAlpha > 0.9f;
        P.Health.Heal(P.Health.MaxHealth);
        Check(before > 0.9f && quiet && back,
            "UI rework: the play HUD fades out under a page (Pack) and comes back when it closes", $"before={before:0.00} quiet={quiet} back={back} alpha={P.Hud.VitalsAlpha:0.00}", "uirework");
        Check(kit, "UI rework: the Pack page lists the hands' kit (no 'Nothing in the pack' while carrying)", $"lines={pack?.KitLines.Count} '{string.Join(" | ", pack?.KitLines ?? new())}'", "uirework");
        // 7. the Settings Controls note names the block button of the device in use, and follows a device swap
        //    (moved here from the v5.6 settings check, which left with the plaza cut 12/10)
        var sm = P.SettingsUi;
        string kbNote = "", psNote = "", backNote = "";
        if (sm != null)
        {
            sm.Open(); sm.ShowTab(0); await Frames(2);
            kbNote = sm.ControlsNote?.Text ?? "";
            InputDevice.Force = InputDevice.Kind.PlayStation; await Frames(2);
            psNote = sm.ControlsNote?.Text ?? "";
            InputDevice.Force = InputDevice.Kind.Keyboard; await Frames(2);
            backNote = sm.ControlsNote?.Text ?? "";
            sm.Close(); await Frames(2);
        }
        string kbB = Keys.Chip(InputActions.Stealth, InputGlyphs.Family.Keyboard);
        Check(sm != null && kbNote.Contains("hold = block") && kbNote.Contains(kbB) && !kbNote.Contains("RB")
              && psNote.Contains("R1: hold = block") && !psNote.Contains(kbB) && backNote == kbNote,
            "UI rework: the Settings Controls note names the block button of the device in use and follows a swap",
            $"kb='{kbNote}' ps='{psNote}' back='{backNote}'", "uirework");
        DebugSettings.DebugHud = dbg0;
        InputDevice.Force = null;
    }
}
