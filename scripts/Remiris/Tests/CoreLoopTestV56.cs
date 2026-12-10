using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Audio;
using Remiris.Core;
using Remiris.Items;
using Remiris.Player;
using Remiris.Shared;
using Remiris.UI;

namespace Remiris.Tests;

/// <summary>v5.6 Festival + menus: title, difficulty, settings, pause + saves, HUD kit v3.2, Calm Festival, lights, attack
/// crowd, attack token, threat stings, Oriid's v5.6 answers (bindings, guard engagers, save anywhere, Warden balance, the
/// edge-triggered grab check). Runs in the plaza after the v5.5 block (or alone with --v56-only).</summary>
public partial class CoreLoopTest
{
    Vector3 FwdK() { var f = -P.GlobalBasis.Z; f.Y = 0f; return f.LengthSquared() > 0.01f ? f.Normalized() : Vector3.Forward; }
    async Task JoyBtn(Godot.JoyButton b, bool pressed) { Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = b, Pressed = pressed, Device = 0 }); await Frames(1); }
    static bool PadOn(string action, Godot.JoyButton b) => InputMap.ActionGetEvents(action).OfType<InputEventJoypadButton>().Any(e => e.ButtonIndex == b);
    static bool KeyOn(string action, Key k) => InputMap.ActionGetEvents(action).OfType<InputEventKey>().Any(e => e.PhysicalKeycode == k || e.Keycode == k);


    async Task<float> StrikeV56(EnemyAI th)
    {
        float hp = th.Health.Current;
        th.GlobalPosition = P.GlobalPosition + FwdK() * 1.2f + Vector3.Up * 0.05f; th.LinearVelocity = Vector3.Zero;
        await Tap(InputActions.ChildAttack, 2); await Frames(30);
        return hp - th.Health.Current;
    }

    async Task V56Tests()
    {

        // ================================================================ bindings (Oriid v5.6)
        // v5.7 (Oriid final): LB / Left Ctrl = context (stealth out of combat); the sword = the right hand slot (RT / RMB);
        // Embodied moved off LB to D-pad right / F; the grab skill check = LB / Ctrl or F / D-pad right (only mid-grab)
        bool stealthPad = PadOn(InputActions.Stealth, Godot.JoyButton.RightShoulder) && KeyOn(InputActions.Stealth, Key.Ctrl);   // v6 t75u: RB
        bool attackPad = InputActions.ChildAttack == InputActions.HandRight && InputMap.ActionGetEvents(InputActions.HandRight).OfType<InputEventJoypadMotion>().Any(e => e.Axis == Godot.JoyAxis.TriggerRight);
        bool embodiedKey = KeyOn(InputActions.Embodied, Key.F) && !PadOn(InputActions.Embodied, Godot.JoyButton.DpadRight) && !PadOn(InputActions.Embodied, Godot.JoyButton.LeftShoulder) && !PadOn(InputActions.Embodied, Godot.JoyButton.Y);
        bool lockOnRB = PadOn(InputActions.LockOn, Godot.JoyButton.RightStick) && PadOn(InputActions.PolarityRadial, Godot.JoyButton.LeftShoulder) && !PadOn(InputActions.HotkeyWheelToggle, Godot.JoyButton.DpadUp);   // v6.2.10: D-pad up unbound
        Check(stealthPad && attackPad && embodiedKey && lockOnRB,
            "v5.6 K1 (v7.1). Pad: stealth key = RB (Left Ctrl); the sword = RT; Embodied is F on the keyboard (R1 + Triangle on a pad, not D-pad right); lock-on R3; power wheel LB; D-pad up is not the hotkey wheel",
            $"stealth RB={stealthPad} sword RT={attackPad} embodied key only={embodiedKey} R3 lock / LB wheel={lockOnRB}");

        // ================================================================ HUD kit v3.2: last-used device prompts + skill-check key layer
        var kinds = new[] { InputDevice.Kind.Keyboard, InputDevice.Kind.Xbox, InputDevice.Kind.PlayStation };
        var missing = new List<string>();
        foreach (var a in InputDevice.PromptButtons.Keys) foreach (var k in kinds) if (!ResourceLoader.Exists(InputDevice.PromptPath(a, k))) missing.Add(InputDevice.PromptId(a, k));
        foreach (var k in kinds) if (!ResourceLoader.Exists(InputDevice.SkillKeyPath(k))) missing.Add("key " + k);
        bool oldGone = !ResourceLoader.Exists("res://textures/hud/hud_prompt_stealth_R1.png") && !ResourceLoader.Exists("res://textures/hud/hud_prompt_throw_LMB.png");
        InputDevice.Note(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.A, Pressed = true, Device = 0 });
        bool toPad = InputDevice.Current != InputDevice.Kind.Keyboard;
        InputDevice.Note(new InputEventJoypadMotion { Axis = Godot.JoyAxis.LeftX, AxisValue = 0.1f, Device = 0 });
        bool noiseIgnored = InputDevice.Current != InputDevice.Kind.Keyboard;
        InputDevice.Note(new InputEventKey { Keycode = Key.W, PhysicalKeycode = Key.W, Pressed = true });
        bool toKb = InputDevice.Current == InputDevice.Kind.Keyboard;
        InputDevice.Force = InputDevice.Kind.Xbox; string kx = P.Hud.Skill.KeyLayer, px = InputDevice.PromptId("pickup");
        InputDevice.Force = InputDevice.Kind.PlayStation; string kp = P.Hud.Skill.KeyLayer, hp2 = P.Hud.Skill.HintText;
        InputDevice.Force = null;
        bool layers = kx.EndsWith("key_xbox_RB.png") && kp.EndsWith("key_ps_R1.png") && px == "pickup_xbox_X" && hp2.Contains("R1") && P.Hud.Skill.KeyLayer.EndsWith("key_kb_F.png");
        bool ps = InputDevice.IsPlayStationName("PS5 Controller") && InputDevice.IsPlayStationName("Sony DualSense") && !InputDevice.IsPlayStationName("Xbox Series Controller");
        Check(missing.Count == 0 && oldGone && toPad && noiseIgnored && toKb && ps && layers,
            "v5.6 H1. HUD kit v3.2: every prompt has kb / xbox / ps art (hud_prompt_<action>_<dev>_<button>), the skill ring key layer swaps F / RB / R1 (v6), and prompts follow the last-used device",
            $"missing=[{string.Join(", ", missing)}] ring key xbox='{kx.GetFile()}' ps='{kp.GetFile()}' pickup xbox='{px}' old v3.1 prompts removed={oldGone} pad press -> pad={toPad} stick noise ignored={noiseIgnored} key -> kb={toKb} ps names={ps}");

        // ================================================================ attack token + threat stings
        AttackToken.Reset();
        var e1 = EnemyAI.Spawn(_main, "thrall", P.GlobalPosition + new Vector3(30f, 0.05f, 30f), 0f);
        var e2 = EnemyAI.Spawn(_main, "thrall", P.GlobalPosition + new Vector3(31f, 0.05f, 30f), 0f);
        await Frames(3);
        bool t1 = AttackToken.TryTake(e1);
        e1.DebugForceWindup();
        bool t2 = AttackToken.TryTake(e2);
        AttackToken.Release(e1);
        bool t3 = AttackToken.TryTake(e2);
        e1.QueueFree(); e2.QueueFree(); AttackToken.Reset();
        Check(t1 && !t2 && t3 && AttackToken.Enabled,
            "v5.6 A1. Attack token: only one Thrall attacks the kid at a time (a second waits until the first lets go; Pack Hunter bite-holds exempt)",
            $"first={t1} second while first busy={t2} second after release={t3}");
        SaveSystem.DeleteAll(); StoryFlags.Clear();
    }
}
