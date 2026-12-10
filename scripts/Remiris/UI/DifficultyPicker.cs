using System.Collections.Generic;
using Godot;
using Remiris.AI;
using Remiris.Core;

namespace Remiris.UI;

/// <summary>v5.6 New Game difficulty pick on Framer's three-plate panel: HARSH (default) / EASIER / RESERVED (disabled, held
/// for a third setting). ← → choose, E / Cross·A confirm, Esc / Circle·B back (v7.1 Oriid). Can be changed any time in Settings.</summary>
public partial class DifficultyPicker : Control
{
    public static readonly (string title, string body, Difficulty? diff)[] Plates =
    {
        ("HARSH", "Three hits\nNarrow escape window\nThe intended fight", Difficulty.Harsh),
        ("EASIER", "Four hits\nWider escape window\nHulks still deadly", Difficulty.Easier),
        ("RESERVED", "Slot held for\na third setting", null),
    };
    public readonly List<Button> PlateButtons = new();
    public int Selected { get; private set; }
    public event System.Action<Difficulty> Chosen;
    public event System.Action Cancelled;

    public static DifficultyPicker Make()
    {
        var p = new DifficultyPicker { Visible = false, MouseFilter = MouseFilterEnum.Stop };
        p.SetAnchorsPreset(LayoutPreset.FullRect);
        p.Build();
        return p;
    }

    void Build()
    {
        AddChild(UiKit.Backdrop(true));
        var panel = UiKit.Panel(new Vector2(1240, 760));
        AddChild(UiKit.Center(panel));
        var vb = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; vb.AddThemeConstantOverride("separation", 14);
        panel.AddChild(vb);
        vb.AddChild(UiKit.Text("DIFFICULTY", 56, UiKit.Gold, true, HorizontalAlignment.Center));
        vb.AddChild(UiKit.Text("The Festival does not wait. Choose how hard it hunts you.", 26, UiKit.Ink, false, HorizontalAlignment.Center));
        var hb = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; hb.AddThemeConstantOverride("separation", 36);
        vb.AddChild(hb);
        for (int i = 0; i < Plates.Length; i++)
        {
            int k = i; var pl = Plates[i];
            var b = new Button { CustomMinimumSize = new Vector2(320, 338), FocusMode = pl.diff == null ? FocusModeEnum.None : FocusModeEnum.All, Disabled = pl.diff == null };
            var inner = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; inner.AddThemeConstantOverride("separation", 18);
            inner.SetAnchorsPreset(LayoutPreset.FullRect); inner.OffsetTop = 34; inner.OffsetLeft = 16; inner.OffsetRight = -16;
            var t = UiKit.Text(pl.title, 40, pl.diff == null ? UiKit.Muted : UiKit.Gold, true, HorizontalAlignment.Center); t.MouseFilter = MouseFilterEnum.Ignore;
            var body = UiKit.Text(pl.body, 25, pl.diff == null ? UiKit.Muted : UiKit.Ink, false, HorizontalAlignment.Center); body.MouseFilter = MouseFilterEnum.Ignore;
            inner.AddChild(t); inner.AddChild(body);
            if (pl.diff == Difficulty.Harsh) { var def = UiKit.Text("DEFAULT", 18, UiKit.GoldDim, true, HorizontalAlignment.Center); def.MouseFilter = MouseFilterEnum.Ignore; inner.AddChild(new Control { CustomMinimumSize = new Vector2(0, 40), MouseFilter = MouseFilterEnum.Ignore }); inner.AddChild(def); }
            b.AddChild(inner);
            b.FocusEntered += () => { Selected = k; Restyle(); Remiris.Audio.AudioHooks.Play("ui_move"); };
            b.MouseEntered += () => { if (!b.Disabled) b.GrabFocus(); };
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
            string art = Plates[i].diff == null ? "locked" : i == Selected ? "selected" : "normal";
            var sb = UiKit.Box($"res://textures/hud/hud_difficulty_plate_blank_{art}_360x380.png", 30);
            foreach (var st in new[] { "normal", "hover", "focus", "pressed", "disabled" }) PlateButtons[i].AddThemeStyleboxOverride(st, sb);
        }
    }

    public void Open()
    {
        Visible = true;
        Selected = System.Array.FindIndex(Plates, p => p.diff == StealthTuning.Mode);
        if (Selected < 0) Selected = 0;
        Restyle();
        PlateButtons[Selected].GrabFocus();
    }

    public void Move(int dir)
    {
        int n = Selected;
        do { n += dir; } while (n >= 0 && n < Plates.Length && Plates[n].diff == null);
        if (n < 0 || n >= Plates.Length) return;
        Selected = n; Restyle(); PlateButtons[n].GrabFocus();
    }

    public void Confirm()
    {
        var d = Plates[Selected].diff;
        if (d == null) return;
        StealthTuning.Mode = d.Value;
        GameSettings.Save();
        Remiris.Audio.AudioHooks.Play("ui_confirm");
        Visible = false;
        Chosen?.Invoke(d.Value);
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
