using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.UI;

namespace Remiris.Tests;

/// <summary>
/// Systems 12/02: the ACCESS tab end to end, headless. Run: godot --headless --path . -- --access-test
/// Builds a Settings menu, flips the ACCESS rows through their widgets, checks the Voice and Interface buses move,
/// menu tones go to Interface, a pad trigger rebinds through the real capture path, and the toggle modes hold.
/// Restores options and bindings, prints "[access] OK" or the problems, and quits 0 or 1.
/// </summary>
public partial class AccessibilityTest : Node
{
    public static void Start(SceneTree tree) => tree.Root.CallDeferred(Node.MethodName.AddChild, new AccessibilityTest { Name = "AccessibilityTest" });

    public override async void _Ready()
    {
        var errs = new List<string>();
        var liveCfg = new ConfigFile(); GameOptions.Write(liveCfg);
        string act = InputActions.Sprint;
        var liveBinds = InputMap.HasAction(act) ? InputMap.ActionGetEvents(act).ToList() : new List<InputEvent>();
        var sm = new SettingsMenu();
        AddChild(sm);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        try
        {
            int idx = System.Array.IndexOf(SettingsMenu.TabNames, "ACCESS");
            if (idx < 0) errs.Add("no ACCESS tab");
            if (SettingsMenu.TabNames[^1] != "DEBUG") errs.Add("DEBUG is no longer the last tab");
            sm.Open(); sm.ShowTab(idx);
            if (sm.Tab != "ACCESS") errs.Add("ShowTab did not open ACCESS");
            foreach (var id in new[] { "acc_colour_mode", "acc_text_size", "acc_subtitle_size", "vol_voice", "vol_interface", "acc_toggle_sprint", "acc_toggle_aim", "acc_toggle_crouch", "acc_quest_pin" })
                if (!sm.Widgets.ContainsKey(id)) errs.Add("ACCESS tab has no row " + id);

            // toggles and selectors write AccessOptions
            if (sm.Widgets.TryGetValue("acc_toggle_sprint", out var ts) && ts is UiToggle t) { t.Set(true, true); if (!AccessOptions.ToggleSprint) errs.Add("the Toggle sprint row did not set the option"); }
            if (sm.Widgets.TryGetValue("acc_colour_mode", out var cm) && cm is UiSelector cs) { cs.Step(1); if (AccessOptions.ColourMode != 1) errs.Add($"the colour filter row did not step ({AccessOptions.ColourMode})"); }

            // Voice / Interface buses
            if (AudioServer.GetBusIndex("Voice") < 0 || AudioServer.GetBusIndex("Interface") < 0) errs.Add("the Voice or Interface bus is missing");
            if (sm.Widgets.TryGetValue("vol_voice", out var vv) && vv is UiSlider vs)
            {
                vs.SetValue(0.25f, true);
                if (Mathf.Abs(GameOptions.BusDb("Voice") - Mathf.LinearToDb(0.25f)) > 0.1f) errs.Add($"the Voice slider did not move the bus ({GameOptions.BusDb("Voice"):0.0} dB)");
            }
            if (sm.Widgets.TryGetValue("vol_interface", out var vi) && vi is UiSlider isl)
            {
                isl.SetValue(0f, true);
                if (GameOptions.BusDb("Interface") > -79f) errs.Add("Interface at 0 is not silent");
            }
            Remiris.Audio.AudioHooks.Play("ui_confirm");
            if (Remiris.Audio.AudioHooks.LastBus != "Interface") errs.Add($"menu tones play on {Remiris.Audio.AudioHooks.LastBus}, not Interface");
            Remiris.Audio.AudioHooks.Play("swing");
            if (Remiris.Audio.AudioHooks.LastBus != "Effects") errs.Add("a swing left the Effects bus");

            // trigger rebinding through the menu's capture path
            sm.BeginRebind(act);
            bool light = sm.CaptureRebind(new InputEventJoypadMotion { Axis = JoyAxis.TriggerLeft, AxisValue = 0.2f });
            bool bound = sm.CaptureRebind(new InputEventJoypadMotion { Axis = JoyAxis.TriggerLeft, AxisValue = 0.9f });
            if (light) errs.Add("a light trigger touch was taken as a binding");
            if (!bound || !InputMap.ActionGetEvents(act).Any(e => e is InputEventJoypadMotion m && m.Axis == JoyAxis.TriggerLeft)) errs.Add("pulling the left trigger did not rebind Sprint");
            if (!InputMap.ActionGetEvents(act).Any(e => e is InputEventKey)) errs.Add("a trigger rebind dropped the keyboard key");
            if (!sm.RebindButtons[act].Text.Contains("Trigger") && !sm.RebindButtons[act].Text.Contains("Axis")) errs.Add($"the rebind row reads '{sm.RebindButtons[act].Text}'");

            // toggle mode over frames: press, release, still on; stop ends it
            HoldToggle.ClearAll();
            bool a1 = HoldToggle.Resolve("t", true, true, true);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            bool a2 = HoldToggle.Resolve("t", true, false, false);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            bool a3 = HoldToggle.Resolve("t", true, false, false, stop: true);
            if (!a1 || !a2 || a3) errs.Add($"toggle over frames: {a1} {a2} {a3}");

            // reset row
            sm.Widgets.TryGetValue("acc_toggle_sprint", out _);
            GameOptions.Set(() => AccessOptions.ResetDefaults());
            if (AccessOptions.ToggleSprint || AccessOptions.ColourMode != 0 || (sm.Widgets["acc_toggle_sprint"] as UiToggle).On) errs.Add("reset did not clear the ACCESS rows");
        }
        catch (System.Exception ex) { errs.Add("exception: " + ex.Message); }
        finally
        {
            GameOptions.Set(() => GameOptions.Read(liveCfg));
            if (InputMap.HasAction(act)) { InputMap.ActionEraseEvents(act); foreach (var e in liveBinds) InputMap.ActionAddEvent(act, e); InputBindings.Save(); }
            HoldToggle.ClearAll();
        }
        foreach (var e in errs) GD.PrintErr("[access] " + e);
        GD.Print(errs.Count == 0 ? "[access] OK" : $"[access] {errs.Count} problem(s)");
        GetTree().Quit(errs.Count == 0 ? 0 : 1);
    }
}
