using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Field;
using Remiris.UI;

namespace Remiris.Tests;

/// <summary>UI rework (12/10): `tests/screenshots.tscn -- --ui-audit` saves one picture of every play-screen UI state at the
/// window size it runs at (res://screenshots/uiaudit_WxH_*.png): calm HUD, a fight (lock, prompts, hand marks), the power
/// wheel, the hotkey wheel, the inventory, the talk wheel, then every menu (MenuShots). Run it at 1280x720 and 1920x1080.</summary>
public partial class ScreenshotDirector
{
    /// <summary>The test yard with its player, for the menu and UI audit pictures (the yard load left _Ready in the 12/10 recentering).</summary>
    async Task LoadYard()
    {
        if (P != null && IsInstanceValid(P)) return;
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        Input.MouseMode = Input.MouseModeEnum.Visible;
        DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath("res://screenshots"));
        await Frames(60);
        P.HelpVisible = false;
        GameSettings.ResetDefaults();
    }

    async Task UiAuditShots()
    {
        string tag = $"{GetTree().Root.Size.X}x{GetTree().Root.Size.Y}";
        void Snap(Image img, string name) => Save(img, $"uiaudit_{tag}_{name}.png");
        DevFlag.Force(false);
        P.Movement.Teleport(new Vector3(-1.5f, 0.05f, 6.5f), 0f);
        P.AimAt(new Vector3(0, 0.6f, -3));
        await Frames(20);
        Snap(await View(), "01_hud_fresh");
        // calm: full health, no fight; the HUD should fade away
        for (int i = 0; i < 6 * 60; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Snap(await View(), "02_hud_calm");
        // a fight: a foe in front, locked on, hurt a little
        var foe = EnemyAI.Spawn(_main, "handler", P.GlobalPosition + new Vector3(0f, 0f, -4f), 0f);
        await Frames(8);
        P.Health.Damage(22f);
        P.CombatOverride = () => true;
        await Frames(30);
        Snap(await View(), "03_hud_fight");
        // the power wheel, the hotkey wheel, the inventory
        P.Hud.Picker.Open(Hand.Right); await Frames(8);
        Snap(await View(), "04_power_wheel");
        P.Hud.Picker.Close(); await Frames(3);
        P.Hud.Hotkeys.Open(); await Frames(8);
        Snap(await View(), "05_hotkey_wheel");
        P.Hud.Hotkeys.Close(); await Frames(3);
        P.Hud.Inventory.Open(); await Frames(8);
        Snap(await View(), "06_inventory");
        P.Hud.Inventory.Close(); await Frames(3);
        // menus pass 2 (12/11): the HUD layout editor, the bars moved a little
        var ed = HudLayoutEditor.Open(this); await Frames(4);
        ed.Nudge(new Vector2(120, 40)); await Frames(4);
        Snap(await View(), "07_hud_layout");
        ed.ResetAll(); ed.Done(); await Frames(3);
        P.CombatOverride = null;
        if (IsInstanceValid(foe)) foe.QueueFree();
        // the talk wheel with a made-up exchange (layout only)
        var tw = new TalkWheelUi(); AddChild(tw); await Frames(2);
        tw.Open("Kaelin", "You came back. I wasn't sure you would.", new List<Remiris.Systems.TalkWheel.Spoke>
        {
            new(0, Remiris.Systems.TalkWheel.Slot.RightUp, "kind", "Of course I came", "Of course I came back. I said I would."),
            new(1, Remiris.Systems.TalkWheel.Slot.Right, "plain", "Had nowhere else", "I had nowhere else to go."),
            new(2, Remiris.Systems.TalkWheel.Slot.RightDown, "hard", "Don't make it a thing", "Don't make it a thing."),
            new(3, Remiris.Systems.TalkWheel.Slot.LeftUp, "investigate", "Who else came?", "Who else came through here?"),
            new(4, Remiris.Systems.TalkWheel.Slot.Left, "reason", "We need a plan", "We need a plan before the bells."),
        });
        await Frames(8);
        Snap(await View(), "07_talk_wheel");
        tw.Close(); tw.QueueFree(); await Frames(3);
        await MenuShots();
        DevFlag.Force(null);
    }
}
