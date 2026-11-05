using System;
using System.Collections.Generic;
using Godot;

namespace Remiris.UI;

/// <summary>v5.6 menu widgets from Framer's settings UI v1 (buttons, panel, tabs, toggles, selector, slider, save-slot
/// frames) + Cinzel / Cormorant Garamond (OFL). Every menu screen builds from these.</summary>
public static class UiKit
{
    public static readonly Color Gold = new("#E8C98A"), GoldDim = new("#B89A62"), Ink = new("#EDE6D6"), Muted = new("#9A968C"), Navy = new("#1B2236");
    static readonly Dictionary<string, Texture2D> _tex = new();
    static FontFile _display, _body;
    public static Texture2D Tex(string path)
    {
        if (_tex.TryGetValue(path, out var t) && t != null) return t;
        t = GD.Load<Texture2D>(path);
        _tex[path] = t;
        return t;
    }
    public static FontFile Display => _display ??= GD.Load<FontFile>("res://fonts/Cinzel.ttf");
    public static FontFile Body => _body ??= GD.Load<FontFile>("res://fonts/CormorantGaramond.ttf");

    public static StyleBoxTexture Box(string path, int margin)
    {
        var s = new StyleBoxTexture { Texture = Tex(path) };
        s.TextureMarginLeft = s.TextureMarginRight = s.TextureMarginTop = s.TextureMarginBottom = margin;
        s.SetContentMarginAll(margin * 0.7f);
        return s;
    }

    public static Label Text(string text, int size, Color c, bool display = false, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        var l = new Label { Text = text, HorizontalAlignment = align, Modulate = c };
        var f = display ? Display : Body;
        if (f != null) l.AddThemeFontOverride("font", f);
        l.AddThemeFontSizeOverride("font_size", size);
        return l;
    }

    /// <summary>A Framer menu button (normal / hover / disabled art; focus = hover art).</summary>
    public static Button MenuButton(string text, Vector2 size, int font = 26)
    {
        var b = new Button { Text = text, CustomMinimumSize = size, FocusMode = Control.FocusModeEnum.All };
        b.AddThemeStyleboxOverride("normal", Box("res://textures/ui/ui_button_normal_464x96.png", 16));
        b.AddThemeStyleboxOverride("hover", Box("res://textures/ui/ui_button_hover_464x96.png", 16));
        b.AddThemeStyleboxOverride("focus", Box("res://textures/ui/ui_button_hover_464x96.png", 16));
        b.AddThemeStyleboxOverride("pressed", Box("res://textures/ui/ui_button_hover_464x96.png", 16));
        b.AddThemeStyleboxOverride("disabled", Box("res://textures/ui/ui_button_disabled_464x96.png", 16));
        if (Display != null) b.AddThemeFontOverride("font", Display);
        b.AddThemeFontSizeOverride("font_size", font);
        b.AddThemeColorOverride("font_color", Ink);
        b.AddThemeColorOverride("font_hover_color", Gold);
        b.AddThemeColorOverride("font_focus_color", Gold);
        b.AddThemeColorOverride("font_disabled_color", Muted);
        b.MouseEntered += () => { if (!b.Disabled) b.GrabFocus(); };
        return b;
    }

    public static Button Tab(string text)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(200, 52), FocusMode = Control.FocusModeEnum.None, ToggleMode = true };
        b.AddThemeStyleboxOverride("normal", Box("res://textures/ui/ui_tab_inactive_230x60.png", 10));
        b.AddThemeStyleboxOverride("hover", Box("res://textures/ui/ui_tab_inactive_230x60.png", 10));
        b.AddThemeStyleboxOverride("pressed", Box("res://textures/ui/ui_tab_active_230x60.png", 10));
        b.AddThemeStyleboxOverride("hover_pressed", Box("res://textures/ui/ui_tab_active_230x60.png", 10));
        if (Display != null) b.AddThemeFontOverride("font", Display);
        b.AddThemeFontSizeOverride("font_size", 20);
        b.AddThemeColorOverride("font_color", Muted);
        b.AddThemeColorOverride("font_pressed_color", Gold);
        b.AddThemeColorOverride("font_hover_pressed_color", Gold);
        return b;
    }

    public static PanelContainer Panel(Vector2 size)
    {
        var p = new PanelContainer { CustomMinimumSize = size };
        p.AddThemeStyleboxOverride("panel", Box("res://textures/ui/ui_panel_1400x820.png", 28));
        return p;
    }

    /// <summary>Full-screen dim / blurred backdrop for in-game menus.</summary>
    public static Control Backdrop(bool art)
    {
        if (art && Tex("res://textures/title/menu_bg_blur.png") is { } t)
        {
            var r = new TextureRect { Texture = t, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, Modulate = new Color(1, 1, 1, 0.92f) };
            r.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            return r;
        }
        var c = new ColorRect { Color = new Color(0.03f, 0.035f, 0.06f, 0.78f) };
        c.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        return c;
    }

    public static Control Center(Control child)
    {
        var c = new CenterContainer();
        c.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        c.AddChild(child);
        return c;
    }
}

/// <summary>On / off toggle (Framer toggle art). Focusable; A / Enter / click flips it.</summary>
public partial class UiToggle : TextureButton
{
    public bool On { get; private set; }
    public event Action<bool> Toggled_;
    public static UiToggle Make(bool on)
    {
        var t = new UiToggle { FocusMode = FocusModeEnum.All, CustomMinimumSize = new Vector2(120, 52), IgnoreTextureSize = true, StretchMode = StretchModeEnum.KeepAspectCentered };
        t.Set(on, false);
        t.Pressed += () => t.Set(!t.On, true);
        return t;
    }
    public void Set(bool on, bool notify)
    {
        On = on;
        TextureNormal = UiKit.Tex(on ? "res://textures/ui/ui_toggle_on_120x52.png" : "res://textures/ui/ui_toggle_off_120x52.png");
        Modulate = HasFocus() ? new Color(1.15f, 1.1f, 1f) : Colors.White;
        if (notify) Toggled_?.Invoke(on);
    }
    public override void _Ready() { FocusEntered += () => Modulate = new Color(1.15f, 1.1f, 1f); FocusExited += () => Modulate = Colors.White; }
}

/// <summary>Left / right selector (Framer selector art): ← value →. Left / right keys or the arrows change it.</summary>
public partial class UiSelector : Control
{
    public string[] Options = Array.Empty<string>();
    public int Index { get; private set; }
    public event Action<int> Changed;
    Label _l;
    public static UiSelector Make(string[] options, int index)
    {
        var s = new UiSelector { Options = options, Index = index, FocusMode = FocusModeEnum.All, CustomMinimumSize = new Vector2(360, 52) };
        var bg = new TextureRect { Texture = UiKit.Tex("res://textures/ui/ui_selector_arrows_360x52.png"), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = MouseFilterEnum.Ignore };
        bg.SetAnchorsPreset(LayoutPreset.FullRect); s.AddChild(bg);
        s._l = UiKit.Text(options.Length > 0 ? options[index] : "", 22, UiKit.Ink, false, HorizontalAlignment.Center);
        s._l.SetAnchorsPreset(LayoutPreset.FullRect); s._l.VerticalAlignment = VerticalAlignment.Center; s._l.MouseFilter = MouseFilterEnum.Ignore;
        s.AddChild(s._l);
        return s;
    }
    public void Step(int dir)
    {
        if (Options.Length == 0) return;
        Index = (Index + dir + Options.Length) % Options.Length;
        _l.Text = Options[Index];
        Changed?.Invoke(Index);
    }
    public void SetIndex(int i) { Index = Mathf.Clamp(i, 0, Math.Max(0, Options.Length - 1)); if (_l != null && Options.Length > 0) _l.Text = Options[Index]; }
    public override void _GuiInput(InputEvent e)
    {
        if (e.IsActionPressed("ui_left")) { Step(-1); AcceptEvent(); }
        else if (e.IsActionPressed("ui_right")) { Step(1); AcceptEvent(); }
        else if (e is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left) { Step(mb.Position.X < Size.X * 0.5f ? -1 : 1); AcceptEvent(); }
    }
    public override void _Ready() { FocusEntered += () => Modulate = new Color(1.15f, 1.1f, 1f); FocusExited += () => Modulate = Colors.White; }
}

/// <summary>Slider (Framer track / gold fill / knob). Left / right step it; drag with the mouse.</summary>
public partial class UiSlider : Control
{
    public float Min, Max, Step_ = 1f, Value;
    public Func<float, string> Format = v => v.ToString("0");
    public event Action<float> Changed;
    TextureRect _fill, _knob;
    Label _val;
    public static UiSlider Make(float min, float max, float step, float value, Func<float, string> fmt = null)
    {
        var s = new UiSlider { Min = min, Max = max, Step_ = step, Value = value, FocusMode = FocusModeEnum.All, CustomMinimumSize = new Vector2(520 + 90, 44) };
        if (fmt != null) s.Format = fmt;
        var track = new TextureRect { Texture = UiKit.Tex("res://textures/ui/ui_slider_track_520x36.png"), Position = new Vector2(0, 4), Size = new Vector2(520, 36), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = MouseFilterEnum.Ignore };
        s.AddChild(track);
        s._fill = new TextureRect { Texture = UiKit.Tex("res://textures/ui/ui_slider_fill_layer_520x36.png"), Position = new Vector2(0, 4), Size = new Vector2(520, 36), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = MouseFilterEnum.Ignore, ClipContents = true };
        s.AddChild(s._fill);
        s._knob = new TextureRect { Texture = UiKit.Tex("res://textures/ui/ui_slider_knob_44.png"), Size = new Vector2(40, 40), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = MouseFilterEnum.Ignore };
        s.AddChild(s._knob);
        s._val = UiKit.Text("", 22, UiKit.Ink); s._val.Position = new Vector2(536, 4); s._val.Size = new Vector2(80, 36);
        s.AddChild(s._val);
        s.Refresh();
        return s;
    }
    public float Frac => Max > Min ? (Value - Min) / (Max - Min) : 0f;
    public void Refresh()
    {
        float f = Mathf.Clamp(Frac, 0f, 1f);
        _fill.Size = new Vector2(Mathf.Max(1f, 520 * f), 36);
        _fill.StretchMode = TextureRect.StretchModeEnum.Tile;
        _knob.Position = new Vector2(520 * f - 20, 2);
        _val.Text = Format(Value);
    }
    public void SetValue(float v, bool notify)
    {
        v = Mathf.Clamp(Mathf.Snapped(v, Step_), Min, Max);
        bool changed = !Mathf.IsEqualApprox(v, Value);
        Value = v; Refresh();
        if (notify && changed) Changed?.Invoke(v);
    }
    public override void _GuiInput(InputEvent e)
    {
        if (e.IsActionPressed("ui_left", true)) { SetValue(Value - Step_, true); AcceptEvent(); }
        else if (e.IsActionPressed("ui_right", true)) { SetValue(Value + Step_, true); AcceptEvent(); }
        else if (e is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left) { SetValue(Min + Mathf.Clamp(mb.Position.X / 520f, 0, 1) * (Max - Min), true); AcceptEvent(); }
        else if (e is InputEventMouseMotion mm && (mm.ButtonMask & MouseButtonMask.Left) != 0) { SetValue(Min + Mathf.Clamp(mm.Position.X / 520f, 0, 1) * (Max - Min), true); AcceptEvent(); }
    }
    public override void _Ready() { FocusEntered += () => Modulate = new Color(1.15f, 1.1f, 1f); FocusExited += () => Modulate = Colors.White; }
}
