using System.Collections.Generic;
using Godot;
using Remiris.Core;
using Remiris.Field;

namespace Remiris.UI;

/// <summary>v9 front end (12/04, quests thread [DRAFT]): New Game's second step, after the difficulty. Right- or
/// left-handed: the hand that holds a one-handed weapon, so the swings play the HR_R_* or HR_L_* clip set. The other hand
/// casts. Same plates and keys as <see cref="DifficultyPicker"/>: ← → choose, E / Cross·A confirm, Esc / Circle·B back.
/// Can be changed later in Settings > CONTROLS (Weapon hand).</summary>
public partial class HandednessPicker : Control
{
    /// <summary>Menus overhaul 12/11 (Oriid: "put the right-handed option on the right side and the left-handed option on the
    /// left side ... start most people on the right hand"): left plate on the left, right plate on the right, right picked first.</summary>
    public static readonly (string title, string body, Hand hand)[] Plates =
    {
        ("LEFT-HANDED", "Blade in the left hand\nPowers from the right", Hand.Left),
        ("RIGHT-HANDED", "Blade in the right hand\nPowers from the left", Hand.Right),
    };
    public static int IndexOf(Hand h) => System.Array.FindIndex(Plates, p => p.hand == h);
    public readonly List<Button> PlateButtons = new();
    public int Selected { get; private set; }
    public event System.Action<Hand> Chosen;
    public event System.Action Cancelled;

    public static HandednessPicker Make()
    {
        var p = new HandednessPicker { Visible = false, MouseFilter = MouseFilterEnum.Stop };
        p.SetAnchorsPreset(LayoutPreset.FullRect);
        p.Build();
        return p;
    }

    void Build()
    {
        AddChild(UiKit.Backdrop(true));
        var panel = UiKit.Panel(new Vector2(1000, 700));
        AddChild(UiKit.Center(panel));
        var vb = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; vb.AddThemeConstantOverride("separation", 14);
        panel.AddChild(vb);
        vb.AddChild(UiKit.Text("WEAPON HAND", 56, UiKit.Gold, true, HorizontalAlignment.Center));
        vb.AddChild(UiKit.Text("Which hand holds the blade?", 26, UiKit.Ink, false, HorizontalAlignment.Center));
        var hb = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; hb.AddThemeConstantOverride("separation", 36);
        vb.AddChild(hb);
        for (int i = 0; i < Plates.Length; i++)
        {
            int k = i; var pl = Plates[i];
            var b = new Button { CustomMinimumSize = new Vector2(320, 300), FocusMode = FocusModeEnum.All };
            var inner = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; inner.AddThemeConstantOverride("separation", 18);
            inner.SetAnchorsPreset(LayoutPreset.FullRect); inner.OffsetTop = 40; inner.OffsetLeft = 16; inner.OffsetRight = -16;
            var t = UiKit.Text(pl.title, 36, UiKit.Gold, true, HorizontalAlignment.Center); t.MouseFilter = MouseFilterEnum.Ignore;
            var body = UiKit.Text(pl.body, 25, UiKit.Ink, false, HorizontalAlignment.Center); body.MouseFilter = MouseFilterEnum.Ignore;
            inner.AddChild(t); inner.AddChild(body);
            b.AddChild(inner);
            b.FocusEntered += () => { Selected = k; Restyle(); Remiris.Audio.AudioHooks.Play("ui_move"); };
            b.MouseEntered += () => b.GrabFocus();
            b.Pressed += () => Confirm();
            hb.AddChild(b); PlateButtons.Add(b);
        }
        vb.AddChild(UiKit.Text("Can be changed any time in Settings", 22, UiKit.Muted, false, HorizontalAlignment.Center));
        { var hl = UiKit.Text("", 20, UiKit.GoldDim, false, HorizontalAlignment.Center); Keys.Bind(hl, () => $"{Keys.NavSides}  choose    {Keys.Accept}  confirm    {Keys.Back}  back"); vb.AddChild(hl); }   // UI rework 12/10
        Restyle();
    }

    void Restyle()
    {
        for (int i = 0; i < PlateButtons.Count; i++)
        {
            var sb = UiKit.Box($"res://textures/hud/hud_difficulty_plate_blank_{(i == Selected ? "selected" : "normal")}_360x380.png", 30);
            foreach (var st in new[] { "normal", "hover", "focus", "pressed", "disabled" }) PlateButtons[i].AddThemeStyleboxOverride(st, sb);
        }
    }

    public void Open()
    {
        Visible = true;
        Selected = IndexOf(GameSettings.Handedness == Hand.Left ? Hand.Left : Hand.Right);   // right-handed first unless the player picked left before
        Restyle();
        PlateButtons[Selected].GrabFocus();
    }

    public void Move(int dir)
    {
        int n = Mathf.Clamp(Selected + dir, 0, Plates.Length - 1);
        if (n == Selected) return;
        Selected = n; Restyle(); PlateButtons[n].GrabFocus();
    }

    public void Confirm()
    {
        var h = Plates[Selected].hand;
        GameSettings.SetHandedness(h);
        Remiris.Audio.AudioHooks.Play("ui_confirm");
        Visible = false;
        Chosen?.Invoke(h);
    }

    public override void _Input(InputEvent e)
    {
        if (!Visible) return;
        bool handled = true;
        if (e.IsActionPressed("ui_left")) Move(-1);
        else if (e.IsActionPressed("ui_right")) Move(1);
        else if (e is InputEventKey k && k.Pressed && !k.Echo && k.PhysicalKeycode == Key.E || e is InputEventJoypadButton jb && jb.Pressed && jb.ButtonIndex == PadMap.MenuConfirm) Confirm();
        else if (e.IsActionPressed(InputActions.Pause) || e is InputEventJoypadButton j2 && j2.Pressed && j2.ButtonIndex == PadMap.MenuBack) { Visible = false; Cancelled?.Invoke(); }
        else handled = false;
        if (handled) GetViewport().SetInputAsHandled();
    }
}
