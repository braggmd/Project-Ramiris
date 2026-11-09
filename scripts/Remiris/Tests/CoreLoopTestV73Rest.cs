using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Field;
using Remiris.Shared;
using Remiris.UI;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V73Rest()
    {
        await V73Menus();
        await V73MotionAndPowers();
    }

    async Task V73Menus()
    {
        int dodges = P.Movement.Dodges;
        int casts = P.Caster.CastsFired;
        P.ToggleDebugMenu();
        await Frames(2);
        await JoyButton(Godot.JoyButton.B, true);
        await JoyButton(Godot.JoyButton.B, false);
        await Frames(2);
        bool f2Circle = !P.DebugMenuOpen && !P.PauseOpen && P.Movement.Dodges == dodges && P.Caster.CastsFired == casts;
        P.ToggleDebugMenu();
        await Frames(2);
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.ReleaseMouse, Pressed = true });
        await Frames(2);
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.ReleaseMouse, Pressed = false });
        await Frames(3);
        bool f2Esc = !P.DebugMenuOpen && !P.PauseOpen;
        P.ToggleDebugMenu();
        await Frames(3);
        var f2Rect = P.DebugUi.PanelRect;
        var inside = f2Rect.GetCenter();
        foreach (var b in P.DebugUi.Buttons.Values)
        {
            var c = b.GetGlobalRect().GetCenter();
            if (P.DebugUi.ContainsScreenPoint(c)) { inside = c; break; }
        }
        await MouseButton(inside, true);
        bool f2In = P.DebugMenuOpen;
        await MouseButton(inside, false);
        var outside = Outside(f2Rect);
        await MouseButton(outside, true);
        await MouseButton(outside, false);
        await Frames(2);
        bool f2Out = !P.DebugMenuOpen && !P.DebugUi.ContainsScreenPoint(outside) && P.Caster.CastsFired == casts && P.Movement.Dodges == dodges;

        P.ToggleTuningPowers();
        await Frames(3);
        P.TuningUi.TagNameField.GrabFocus();
        await Frames(1);
        bool text = P.GetViewport().GuiGetFocusOwner() == P.TuningUi.TagNameField;
        await JoyButton(Godot.JoyButton.B, true);
        await JoyButton(Godot.JoyButton.B, false);
        await Frames(2);
        bool f3Circle = text && !P.TuningOpen && !P.PauseOpen && P.Movement.Dodges == dodges;
        P.ToggleTuningPowers();
        await Frames(2);
        var drop = P.TuningUi.FindChild("*", true, false) as OptionButton;
        foreach (var n in P.TuningUi.FindChildren("*", "OptionButton", true, false))
            if (n is OptionButton ob) { drop = ob; break; }
        drop.ShowPopup();
        await Frames(2);
        bool popped = drop.GetPopup().Visible && P.TuningOpen;
        Input.ParseInputEvent(new InputEventAction { Action = "ui_cancel", Pressed = true });
        await Frames(2);
        bool popupFirst = P.TuningOpen && !drop.GetPopup().Visible;
        Input.ParseInputEvent(new InputEventAction { Action = "ui_cancel", Pressed = false });
        await Frames(1);
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.ReleaseMouse, Pressed = true });
        await Frames(2);
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.ReleaseMouse, Pressed = false });
        await Frames(3);
        bool f3Esc = popupFirst && !P.TuningOpen && !P.PauseOpen;
        P.ToggleTuningPowers();
        await Frames(3);
        var inF3 = P.TuningUi.TagNameField.GetGlobalRect().GetCenter();
        await MouseButton(inF3, true);
        bool f3In = P.TuningOpen;
        await MouseButton(inF3, false);
        var f3OutPoint = Outside(P.TuningUi.PanelRect);
        await MouseButton(f3OutPoint, true);
        await MouseButton(f3OutPoint, false);
        await Frames(2);
        bool f3Out = !P.TuningOpen && P.Caster.CastsFired == casts;
        if (P.DebugMenuOpen) P.ToggleDebugMenu();
        if (P.TuningOpen) P.TuningUi.Close();
        Check(f2Circle && f2Esc && f2In && f2Out && f3Circle && popped && f3Esc && f3In && f3Out,
            "v7.3 Circle, Esc, and a click outside close F2 and F3. A click inside stays. Esc closes a dropdown first. The close does not dodge, cast, or open pause",
            $"f2 {f2Circle}/{f2Esc}/{f2In}/{f2Out} f3 {f3Circle}/{popped}/{f3Esc}/{f3In}/{f3Out} dodge={P.Movement.Dodges - dodges} pause={P.PauseOpen}", "hud");
    }

    static Vector2 Outside(Rect2 r)
    {
        if (r.Position.X > 6f) return new Vector2(r.Position.X * 0.45f, r.GetCenter().Y);
        if (r.Position.Y > 6f) return new Vector2(r.GetCenter().X, r.Position.Y * 0.45f);
        return r.End + new Vector2(8f, 8f);
    }

    async Task V73MotionAndPowers()
    {
        ReleaseAll();
        await Place(new Vector3(0f, 0.05f, 2f), 0f, 8);
        await Frames(8);
        bool still = P.MotionVelocity.Length() < 0.35f && P.MotionAcceleration.Length() < 40f
                     && P.Hud.MotionText.Contains("m/s") && P.Hud.MotionText.Contains("m/s²");
        Input.ActionPress(InputActions.MoveForward);
        await Frames(20);
        var moving = P.MotionVelocity;
        Input.ActionRelease(InputActions.MoveForward);
        bool moved = new Vector3(moving.X, 0f, moving.Z).Length() > 1f;
        Input.ActionPress(InputActions.Jump);
        await Frames(6);
        bool jumped = P.MotionVelocity.Y > 1f;
        Input.ActionRelease(InputActions.Jump);
        await Frames(4);
        var before = P.GlobalPosition;
        P.Movement.Teleport(before + new Vector3(30f, 0f, 0f), 0f);
        await Frames(2);
        bool noSpike = P.MotionAcceleration.Length() < 80f && P.GlobalPosition.DistanceTo(before) > 20f;
        Check(still && moved && jumped && noSpike,
            "v7.3 The HUD shows world position, signed velocity, and acceleration. Standing is near zero, moving and jumping show up, and a teleport does not invent a huge acceleration",
            $"still={still} move={moving} jumpY={P.MotionVelocity.Y:0.00} acc={P.MotionAcceleration.Length():0.0}\n{P.Hud.MotionText}", "hud");

        var c = P.Caster;
        c.SetHands(Polarity.Kinetic, Polarity.Kinetic);
        P.Energy.DebugRefill();
        var savedLeft = c.SelectedFor(Hand.Left);
        Input.ActionPress(InputActions.Embodied);
        await Frames(2);
        Input.ActionRelease(InputActions.Embodied);
        await Frames(4);
        bool on = P.Embodied.Active;
        float remain = P.Embodied.Remaining;
        float energyAfter = P.Energy.Energy;
        var embodiedSaved = c.EmbodimentSaved(Hand.Left);
        await JoyButton(Godot.JoyButton.DpadRight, true);
        await JoyButton(Godot.JoyButton.DpadRight, false);
        await Frames(2);
        bool cycled = P.Embodied.Element == Polarity.Thermal && c.EmbodimentSaved(Hand.Left) == embodiedSaved
                      && P.Embodied.Remaining <= remain + 0.05f && P.Embodied.Remaining > 1f
                      && P.Energy.Energy >= energyAfter - 1f;
        P.Embodied.Deactivate();
        await Frames(2);
        bool restored = !P.Embodied.Active && c.SelectedFor(Hand.Left) == savedLeft;
        Check(on && cycled && restored,
            "v7.3 While embodied, D-pad right cycles that power in wheel order and does not reset the timer, spend again, or change the saved left hand",
            $"on={on} now={P.Embodied.Element} saved={c.EmbodimentSaved(Hand.Left)}/{embodiedSaved} leftNow={c.SelectedFor(Hand.Left)} restored={restored}", "input");

        c.SetHands(Polarity.Aqua, Polarity.Aqua);
        P.Energy.DebugRefill();
        Input.ActionPress(InputActions.Embodied);
        await Frames(2);
        Input.ActionRelease(InputActions.Embodied);
        await Frames(6);
        bool bubble = P.Embodied.Element == Polarity.Aqua && AquaBubble.Live != null && AquaBubble.Live.ShellUp && AquaBubble.Live.Impacts == 0;
        float dura = AquaBubble.Live.Durability;
        float hp = P.Health.Current;
        var foe = GD.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<Remiris.World.TrainingDummy>();
        foe.Position = P.GlobalPosition + new Vector3(0f, 0f, 3f);
        _main.AddChild(foe);
        await Frames(2);
        float blocked = P.Health.Damage(20f, foe);
        bool hit = blocked == 0f && Mathf.IsEqualApprox(P.Health.Current, hp, 0.01f) && AquaBubble.Live != null && AquaBubble.Live.Impacts == 1 && AquaBubble.Live.Durability < dura;
        var wall = AquaWall.Place((Node3D)_main, P, new Vector3(0f, 0f, 1f));
        float bubbleDura = AquaBubble.Live.Durability;
        float wallDura = wall.Durability;
        foe.GlobalPosition = wall.GlobalPosition + new Vector3(0f, -wall.Height * 0.5f, 0f) + (-wall.GlobalBasis.Z).Normalized() * 1.4f;
        await Frames(1);
        P.Health.Damage(15f, foe);
        bool wallFirst = wall.Durability < wallDura - 5f && AquaBubble.Live != null && Mathf.IsEqualApprox(AquaBubble.Live.Durability, bubbleDura, 0.01f);
        P.Embodied.Deactivate();
        await Frames(2);
        bool down = AquaBubble.Live == null;
        foe.QueueFree();
        foreach (var w in AquaWall.All.ToArray()) if (GodotObject.IsInstanceValid(w)) w.QueueFree();
        Check(bubble && hit && wallFirst && down,
            "v7.3 Aqua embodiment raises a bubble. A hit lands on it. A wall in front takes the hit instead, and ending embodiment clears the bubble",
            $"bubble={bubble} hit={hit} wallFirst={wallFirst} down={down}", "powers");
    }
}
