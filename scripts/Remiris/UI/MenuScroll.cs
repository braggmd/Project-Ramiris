using Godot;

namespace Remiris.UI;

/// <summary>
/// Right-stick page scroll for a menu that has a scrollbar.
/// While a control is engaged, the menu does not call this.
/// PROTOTYPE speed. Positive stick Y scrolls down.
/// </summary>
public static class MenuScroll
{
    public const float Deadzone = 0.35f;
    public const float PixelsPerSecond = 720f;

    public static void Tick(ScrollContainer scroll, float stickY, float delta)
    {
        if (scroll == null || Mathf.Abs(stickY) < Deadzone) return;
        int content = 0;
        if (scroll.GetChildCount() > 0 && scroll.GetChild(0) is Control child)
            content = Mathf.CeilToInt(child.Size.Y);
        int view = Mathf.CeilToInt(scroll.Size.Y);
        int max = Mathf.Max(0, content - Mathf.Max(view, 0));
        var bar = scroll.GetVScrollBar();
        if (bar != null) max = Mathf.Max(max, Mathf.RoundToInt((float)bar.MaxValue));
        int next = scroll.ScrollVertical + Mathf.RoundToInt(stickY * PixelsPerSecond * delta);
        scroll.ScrollVertical = Mathf.Clamp(next, 0, max);
    }
}
