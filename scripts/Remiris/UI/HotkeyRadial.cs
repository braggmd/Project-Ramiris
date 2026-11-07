using System;
using Godot;
using Remiris.Shared;

namespace Remiris.UI;

/// <summary>v5.7 (Oriid final): the hotkey wheel (hold Z / D-pad down). Same look as the power wheel: nine wedges for the
/// 1-9 hotkeys (powers, weapons, usable items). Point with the mouse or the right stick; releasing the button activates
/// the hovered hotkey (an empty or centre pick does nothing).</summary>
public partial class HotkeyRadial : Control
{
    public const float OuterRadius = 180f, InnerRadius = 64f, DeadZone = 24f;
    public const int N = Constants.HotkeyCount;
    public bool IsOpen { get; private set; }
    public Vector2 Pointer { get; private set; }
    public int Hovered => IndexFromVector(Pointer);
    public int Opens { get; private set; }
    /// <summary>(label, colour) for hotkey slot i (0-based); null label = empty.</summary>
    public Func<int, (string label, Color color)> Entry = _ => ("", Colors.Gray);
    readonly Label[] _labels = new Label[N];

    public static int IndexFromVector(Vector2 v)
    {
        if (v.Length() < DeadZone) return -1;
        float ang = Mathf.Atan2(v.X, -v.Y);
        float step = Mathf.Tau / N;
        int idx = Mathf.FloorToInt(ang / step);
        return ((idx % N) + N) % N;
    }
    public static Vector2 DirectionOf(int wedge)
    {
        float a = (wedge + 0.5f) * Mathf.Tau / N;
        return new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Visible = false;
        for (int i = 0; i < N; i++)
        {
            var l = new Label { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, CustomMinimumSize = new Vector2(120, 46) };
            l.AddThemeFontSizeOverride("font_size", 13);
            l.AddThemeColorOverride("font_outline_color", Colors.Black);
            l.AddThemeConstantOverride("outline_size", 5);
            AddChild(l); _labels[i] = l;
        }
    }

    public void Open() { IsOpen = true; Visible = true; Pointer = Vector2.Zero; Opens++; QueueRedraw(); }
    /// <summary>Close; returns the hovered slot (0-based) or -1.</summary>
    public int Close() { if (!IsOpen) return -1; IsOpen = false; Visible = false; return Hovered; }
    public void Feed(Vector2 rel) { if (!IsOpen) return; Pointer += rel; if (Pointer.Length() > OuterRadius) Pointer = Pointer.Normalized() * OuterRadius; QueueRedraw(); }
    public void Point(Vector2 stick) { if (!IsOpen) return; Pointer = stick.LimitLength(1f) * OuterRadius; QueueRedraw(); }

    /// <summary>v6.2.10: D-pad steps the highlighted hotkey (weapons and powers live on this wheel).</summary>
    public void Step(int dir)
    {
        if (!IsOpen || dir == 0) return;
        int cur = Hovered < 0 ? 0 : Hovered;
        int next = ((cur + dir) % N + N) % N;
        Pointer = DirectionOf(next) * (OuterRadius * 0.72f);
        QueueRedraw();
    }
    public override void _Process(double delta) { if (IsOpen) QueueRedraw(); }

    public override void _Draw()
    {
        if (!IsOpen) return;
        var c = Size / 2f;
        DrawCircle(c, OuterRadius + 26f, new Color(0, 0, 0, 0.45f));
        int hov = Hovered;
        float step = Mathf.Tau / N;
        for (int i = 0; i < N; i++)
        {
            var (label, col) = Entry(i);
            bool empty = string.IsNullOrEmpty(label);
            float a0 = -Mathf.Pi / 2f + i * step + 0.03f, a1 = -Mathf.Pi / 2f + (i + 1) * step - 0.03f;
            var pts = new Vector2[34];
            for (int k = 0; k <= 16; k++)
            {
                float a = Mathf.Lerp(a0, a1, k / 16f);
                pts[k] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * OuterRadius;
                pts[33 - k] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * InnerRadius;
            }
            DrawColoredPolygon(pts, new Color(empty ? new Color(0.3f, 0.3f, 0.3f) : col, i == hov ? 0.9f : 0.38f));
            float mid = (a0 + a1) / 2f;
            var lp = c + new Vector2(Mathf.Cos(mid), Mathf.Sin(mid)) * (OuterRadius + InnerRadius) / 2f;
            _labels[i].Position = lp - _labels[i].Size / 2f;
            _labels[i].Text = $"{i + 1}\n{(empty ? "-" : label)}";
            _labels[i].Modulate = empty ? new Color(0.6f, 0.6f, 0.6f) : Colors.White;
        }
        DrawCircle(c, InnerRadius - 6f, new Color(0, 0, 0, 0.6f));
        DrawLine(c, c + Pointer, Colors.White, 2f);
        DrawCircle(c + Pointer, 5f, Colors.White);
        var font = ThemeDB.FallbackFont;
        DrawString(font, c + new Vector2(-55, 4), hov >= 0 ? $"HOTKEY {hov + 1}" : "HOTKEYS", HorizontalAlignment.Center, 110, 14, Colors.White);
        DrawString(font, c + new Vector2(-230, OuterRadius + 52), "point at a hotkey and release Z / D-pad down to use it   ·   set: hover in inventory or power wheel + 1-9", HorizontalAlignment.Center, 460, 13, Colors.White);
    }
}
