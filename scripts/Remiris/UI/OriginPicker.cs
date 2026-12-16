using System.Collections.Generic;
using Godot;
using Remiris.Core;
using Remiris.Field;

namespace Remiris.UI;

/// <summary>New Game's third step (Oriid's card 12/16, option A): where the player wakes on the morning of the Festival.
/// The pick is the origin (WorldState "origin": family, orphan, escaped) that the Festival course starts from, the
/// opening talk plays, and the first death answers to. Same plates and keys as <see cref="HandednessPicker"/>.</summary>
public partial class OriginPicker : Control
{
    /// <summary>[DRAFT - Claude] plate words; the origin names are Oriid's (card 12/16).</summary>
    public static readonly (string title, string body, string origin)[] Plates =
    {
        ("FAMILY FLAT", "A home on the Ring\nand people who wait up for you", "family"),
        ("ORPHAN HALL", "The shelter's long room\nand the kids you grew up with", "orphan"),
        ("ESCAPED", "A door you were never\nmeant to open", "escaped"),
    };
    public static int IndexOf(string o) => System.Array.FindIndex(Plates, p => p.origin == o);
    public readonly List<Button> PlateButtons = new();
    public int Selected { get; private set; }
    public event System.Action<string> Chosen;
    public event System.Action Cancelled;

    public static OriginPicker Make()
    {
        var p = new OriginPicker { Visible = false, MouseFilter = MouseFilterEnum.Stop };
        p.SetAnchorsPreset(LayoutPreset.FullRect);
        p.Build();
        return p;
    }

    void Build()
    {
        AddChild(UiKit.Backdrop(true));
        var panel = UiKit.Panel(new Vector2(1180, 700));
        AddChild(UiKit.Center(panel));
        var vb = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; vb.AddThemeConstantOverride("separation", 14);
        panel.AddChild(vb);
        vb.AddChild(UiKit.Text("ORIGIN", 56, UiKit.Gold, true, HorizontalAlignment.Center));
        vb.AddChild(UiKit.Text("Where do you wake on the morning of the Festival?", 26, UiKit.Ink, false, HorizontalAlignment.Center));
        var hb = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; hb.AddThemeConstantOverride("separation", 24);
        vb.AddChild(hb);
        for (int i = 0; i < Plates.Length; i++)
        {
            int k = i; var pl = Plates[i];
            var b = new Button { CustomMinimumSize = new Vector2(330, 300), FocusMode = FocusModeEnum.All };
            var inner = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; inner.AddThemeConstantOverride("separation", 18);
            inner.SetAnchorsPreset(LayoutPreset.FullRect); inner.OffsetTop = 40; inner.OffsetLeft = 16; inner.OffsetRight = -16;
            var t = UiKit.Text(pl.title, 32, UiKit.Gold, true, HorizontalAlignment.Center); t.MouseFilter = MouseFilterEnum.Ignore;
            var body = UiKit.Text(pl.body, 23, UiKit.Ink, false, HorizontalAlignment.Center); body.MouseFilter = MouseFilterEnum.Ignore;
            inner.AddChild(t); inner.AddChild(body);
            b.AddChild(inner);
            b.FocusEntered += () => { Selected = k; Restyle(); Remiris.Audio.AudioHooks.Play("ui_move"); };
            b.MouseEntered += () => b.GrabFocus();
            b.Pressed += () => Confirm();
            hb.AddChild(b); PlateButtons.Add(b);
        }
        vb.AddChild(UiKit.Text("It changes how the night begins", 22, UiKit.Muted, false, HorizontalAlignment.Center));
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
        Selected = 0;   // the family flat first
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
        var o = Plates[Selected].origin;
        Remiris.Audio.AudioHooks.Play("ui_confirm");
        Visible = false;
        Chosen?.Invoke(o);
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
