using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;

namespace Remiris.UI;

/// <summary>
/// Menus overhaul (Oriid playtest 12/11: "I can't really distinguish where I'm actually selected ... I want to be able to go
/// up into the settings tabs ... apply that logic across the game"). The game is controller first; keyboard and mouse second.
/// One place for how a focused thing looks and how focus moves:
///  - <see cref="MarkRow"/>: the whole row of a focused widget lights (warm band, gold edge on the left, gold label), so the
///    eye finds it from across the room. Widgets (toggle, selector, slider) draw a gold frame of their own too.
///  - <see cref="TabRow"/>: a tab strip that takes focus. Up from a page's first row reaches the tabs, left / right walks the
///    tabs (each one shows its page as you land on it), down drops into the page. L1 / R1 still switch tabs from anywhere.
///  - <see cref="Guard"/>: never lose the pad. If the focused control is hidden or freed (a row that hides itself, a page that
///    rebuilds), the next D-pad / stick / Cross press puts focus back on the nearest live control instead of going nowhere.
///    Root cause of the 12/11 "controller stopped responding in the menu until I changed tab" bug (with long pages that did
///    not scroll to follow focus: <see cref="Follow"/>).
/// </summary>
public static class MenuNav
{
    public static readonly Color BandFill = new(1f, 0.74f, 0.36f, 0.16f);
    public static readonly Color Edge = new("#F2D08A");

    static StyleBoxFlat _band, _frame, _tabFocus;
    /// <summary>The band behind a focused row: a warm wash with a thick gold edge on the left.</summary>
    public static StyleBoxFlat Band()
    {
        if (_band != null) return _band;
        _band = new StyleBoxFlat { BgColor = BandFill, BorderColor = Edge, DrawCenter = true };
        _band.BorderWidthLeft = 6; _band.BorderWidthTop = 0; _band.BorderWidthBottom = 0; _band.BorderWidthRight = 0;
        _band.SetCornerRadiusAll(6);
        _band.ExpandMarginLeft = 14; _band.ExpandMarginRight = 10; _band.ExpandMarginTop = 3; _band.ExpandMarginBottom = 3;
        return _band;
    }

    /// <summary>A gold frame round a focused widget (and a focused tab).</summary>
    public static StyleBoxFlat Frame()
    {
        if (_frame != null) return _frame;
        _frame = new StyleBoxFlat { DrawCenter = false, BorderColor = Edge };
        _frame.SetBorderWidthAll(3);
        _frame.SetCornerRadiusAll(8);
        _frame.ExpandMarginLeft = _frame.ExpandMarginRight = 5; _frame.ExpandMarginTop = _frame.ExpandMarginBottom = 3;
        _frame.ShadowColor = new Color(1f, 0.7f, 0.3f, 0.35f); _frame.ShadowSize = 8;
        return _frame;
    }

    static StyleBoxFlat _paper;
    /// <summary>Menus pass 2 (12/11): the focused row on a paper ledger page (board, trade, works, pack, smith, trader):
    /// a dark brown wash with a thick ink-red edge on the left, so the highlight reads on cream paper from the sofa.</summary>
    public static StyleBoxFlat PaperFocus()
    {
        if (_paper != null) return _paper;
        _paper = new StyleBoxFlat { BgColor = new Color(0.55f, 0.29f, 0.07f, 0.16f), BorderColor = new Color("#8A4A12"), DrawCenter = true };
        _paper.BorderWidthLeft = 6; _paper.BorderWidthTop = _paper.BorderWidthBottom = 1; _paper.BorderWidthRight = 1;
        _paper.SetCornerRadiusAll(4);
        _paper.SetContentMarginAll(4); _paper.ContentMarginLeft = 12;
        return _paper;
    }

    /// <summary>A LEAVE button for the foot of a paper page, so a page with nothing to pick still has a highlight.</summary>
    public static Button PaperLeave(System.Action close, string text = "LEAVE")
    {
        var b = new Button { Text = text, Flat = true, FocusMode = Control.FocusModeEnum.All, Alignment = HorizontalAlignment.Left, Name = "Leave" };
        b.AddThemeFontSizeOverride("font_size", 16);
        b.AddThemeColorOverride("font_color", new Color("#6A5236"));
        b.AddThemeColorOverride("font_focus_color", new Color("#8A4A12"));
        b.AddThemeColorOverride("font_hover_color", new Color("#8A4A12"));
        b.AddThemeStyleboxOverride("focus", PaperFocus());
        b.Pressed += () => close();
        return b;
    }

    public static StyleBoxFlat TabFocus()
    {
        if (_tabFocus != null) return _tabFocus;
        _tabFocus = (StyleBoxFlat)Frame().Duplicate();
        _tabFocus.BorderWidthBottom = 5;
        return _tabFocus;
    }

    /// <summary>Draw the widget frame when the control has focus (call from a widget's _Draw).</summary>
    public static void DrawFocus(Control c)
    {
        if (c.HasFocus()) c.DrawStyleBox(Frame(), new Rect2(Vector2.Zero, c.Size));
    }

    /// <summary>How many rows are lit now (tests: exactly one while a row widget has focus).</summary>
    public static int LitRows { get; private set; }

    /// <summary>Light <paramref name="row"/> while any focusable control inside it has focus. The label (if given) turns gold.</summary>
    public static void MarkRow(Control row, Label label = null)
    {
        if (row == null) return;
        bool lit = false;
        row.SetMeta("menu_row", true);
        row.Draw += () =>
        {
            if (!lit) return;
            float w = row.Size.X;
            for (var p = row.GetParent(); p != null; p = p.GetParent())
                if (p is ScrollContainer sc) { w = Mathf.Min(w, sc.Size.X - 28f); break; }   // keep the band inside the page (wide option rows)
            row.DrawStyleBox(Band(), new Rect2(Vector2.Zero, new Vector2(Mathf.Max(40f, w), row.Size.Y)));
        };
        void Set(bool on)
        {
            if (lit == on) return;
            lit = on; LitRows += on ? 1 : -1;
            label?.AddThemeColorOverride("font_color", on ? UiKit.Gold : UiKit.Ink);
            if (row.IsInsideTree()) row.QueueRedraw();
        }
        void Hook(Control c)
        {
            if (c.FocusMode == Control.FocusModeEnum.None) return;
            c.FocusEntered += () => { Set(true); Follow(c); };
            c.FocusExited += () => Callable.From(() =>
            {
                if (!GodotObject.IsInstanceValid(row)) return;
                var owner = row.GetViewport()?.GuiGetFocusOwner();
                Set(owner != null && (owner == row || row.IsAncestorOf(owner)));
            }).CallDeferred();
        }
        if (row.FocusMode != Control.FocusModeEnum.None) Hook(row);
        foreach (var c in row.FindChildren("*", "", true, false).OfType<Control>()) Hook(c);
        row.TreeExiting += () => Set(false);
    }

    /// <summary>Scroll the nearest scroll container so a focused control is in view (with a little room round it).</summary>
    public static void Follow(Control c)
    {
        if (c == null || !c.IsInsideTree()) return;
        for (var p = c.GetParent(); p != null; p = p.GetParent())
            if (p is ScrollContainer sc) { Callable.From(() => { if (GodotObject.IsInstanceValid(c) && c.IsInsideTree()) sc.EnsureControlVisible(c); }).CallDeferred(); return; }
    }

    /// <summary>Every ScrollContainer under <paramref name="root"/> follows focus.</summary>
    public static void FollowAll(Node root)
    {
        if (root == null) return;
        if (root is ScrollContainer s) s.FollowFocus = true;
        foreach (var sc in root.FindChildren("*", nameof(ScrollContainer), true, false).OfType<ScrollContainer>()) sc.FollowFocus = true;
    }

    /// <summary>First visible focusable control under <paramref name="root"/>, top to bottom.</summary>
    public static Control FirstFocusable(Node root)
    {
        if (root == null) return null;
        return root.FindChildren("*", "", true, false).OfType<Control>()
            .FirstOrDefault(c => c.FocusMode == Control.FocusModeEnum.All && c.IsVisibleInTree() && !(c is BaseButton b && b.Disabled));
    }

    // ------------------------------------------------------------------ tab strip
    /// <summary>A tab strip whose tabs take focus. <paramref name="pageOf"/> gives the page for tab i (visible one only).
    /// <paramref name="show"/> switches to tab i (without moving focus).</summary>
    public sealed class TabRow
    {
        public readonly List<Button> Tabs;
        readonly System.Func<int, Control> _pageOf;
        readonly System.Action<int> _show;
        public TabRow(List<Button> tabs, System.Func<int, Control> pageOf, System.Action<int> show)
        {
            Tabs = tabs; _pageOf = pageOf; _show = show;
            for (int i = 0; i < tabs.Count; i++)
            {
                int k = i; var t = tabs[i];
                t.FocusMode = Control.FocusModeEnum.All;
                t.AddThemeStyleboxOverride("focus", TabFocus());
                t.AddThemeColorOverride("font_focus_color", UiKit.Gold);
                t.FocusEntered += () => { if (!_wiring) _show(k); };
                t.FocusNeighborLeft = tabs[(i - 1 + tabs.Count) % tabs.Count].GetPath();
                t.FocusNeighborRight = tabs[(i + 1) % tabs.Count].GetPath();
                t.FocusNeighborTop = t.GetPath();   // nothing above the tabs
            }
        }
        bool _wiring;
        /// <summary>True while a tab holds focus.</summary>
        public bool Focused => Tabs.Any(t => t.HasFocus());
        /// <summary>After tab <paramref name="i"/> is shown: down from any tab lands on the page's first row, and up from the
        /// page's first row lands on the tab.</summary>
        public void Wire(int i)
        {
            if (i < 0 || i >= Tabs.Count || !Tabs[i].IsInsideTree()) return;
            var first = FirstFocusable(_pageOf(i));
            _wiring = true;
            foreach (var t in Tabs)
            {
                t.FocusNeighborLeft = Tabs[(Tabs.IndexOf(t) - 1 + Tabs.Count) % Tabs.Count].GetPath();
                t.FocusNeighborRight = Tabs[(Tabs.IndexOf(t) + 1) % Tabs.Count].GetPath();
                t.FocusNeighborBottom = first != null && first.IsInsideTree() ? first.GetPath() : t.GetPath();
                t.FocusNeighborTop = t.GetPath();
            }
            if (first != null && first.IsInsideTree()) first.FocusNeighborTop = Tabs[i].GetPath();
            _wiring = false;
        }
        /// <summary>Keep focus on the tab strip after an L1 / R1 switch when it was there.</summary>
        public void Hold(int i) { if (i >= 0 && i < Tabs.Count) { _wiring = true; Tabs[i].GrabFocus(); _wiring = false; } }
    }

    // ------------------------------------------------------------------ stick and D-pad in a grid
    /// <summary>Menus overhaul 12/11 (Oriid: "the analog stick needs tap-vs-hold: one step on a tap, repeat on a hold").
    /// Feed the held direction every frame; it returns a step on the first frame, then again after
    /// <see cref="Shared.Constants.StickRepeatDelay"/> every <see cref="Shared.Constants.StickRepeatRate"/> while held.</summary>
    public sealed class Repeat
    {
        Vector2I _dir; float _t;
        public Vector2I Tick(Vector2I dir, float delta)
        {
            if (dir == Vector2I.Zero) { _dir = dir; return Vector2I.Zero; }
            if (dir != _dir) { _dir = dir; _t = Shared.Constants.StickRepeatDelay; return dir; }
            _t -= delta;
            if (_t > 0f) return Vector2I.Zero;
            _t += Shared.Constants.StickRepeatRate;
            return dir;
        }
        public void Reset() { _dir = Vector2I.Zero; _t = 0f; }
    }

    public const float StickDeadzone = 0.5f;
    static readonly HashSet<int> _pads = new() { 0 };
    /// <summary>Notes which pads sent events (parsed test events have no connected pad behind them), so <see cref="PadDir"/>
    /// polls them as well as the connected ones. State itself is read from Input, so a release eaten elsewhere cannot stick.</summary>
    public static void Feed(InputEvent e)
    {
        if (e is InputEventJoypadMotion m) _pads.Add(m.Device);
        else if (e is InputEventJoypadButton b) _pads.Add(b.Device);
    }

    /// <summary>The direction any pad's D-pad or left stick holds now (one axis: the stronger one). Tests can force it.</summary>
    public static Vector2I PadDir()
    {
        if (ForcedDir.HasValue) return ForcedDir.Value;
        Vector2 best = Vector2.Zero;
        foreach (var pad in Input.GetConnectedJoypads()) _pads.Add(pad);
        foreach (var pad in _pads)
        {
            var v = new Vector2(Input.GetJoyAxis(pad, JoyAxis.LeftX), Input.GetJoyAxis(pad, JoyAxis.LeftY));
            if (Input.IsJoyButtonPressed(pad, JoyButton.DpadLeft)) v.X = -1f;
            if (Input.IsJoyButtonPressed(pad, JoyButton.DpadRight)) v.X = 1f;
            if (Input.IsJoyButtonPressed(pad, JoyButton.DpadUp)) v.Y = -1f;
            if (Input.IsJoyButtonPressed(pad, JoyButton.DpadDown)) v.Y = 1f;
            if (v.LengthSquared() > best.LengthSquared()) best = v;
        }
        if (best.Length() < StickDeadzone) return Vector2I.Zero;
        return Mathf.Abs(best.X) >= Mathf.Abs(best.Y) ? new Vector2I(Mathf.Sign(best.X), 0) : new Vector2I(0, Mathf.Sign(best.Y));
    }
    public static Vector2I? ForcedDir;

    /// <summary>A pad direction event (D-pad button or stick motion) that a grid reads through <see cref="PadDir"/> instead.</summary>
    public static bool IsPadDirEvent(InputEvent e) =>
        e is InputEventJoypadMotion || e is InputEventJoypadButton jb && jb.ButtonIndex is JoyButton.DpadLeft or JoyButton.DpadRight or JoyButton.DpadUp or JoyButton.DpadDown;

    // ------------------------------------------------------------------ guard
    static Control _last;
    public static int Recovered { get; private set; }
    /// <summary>Hooked to the root viewport by the SceneSwitcher autoload.</summary>
    public static void Track(Viewport vp)
    {
        vp.GuiFocusChanged += c => { _last = c; KeepInTrap(c); Remiris.Audio.SoundFeel.MenuFocus(c, MenuUp(vp.GetTree())); };   // sound feel 12/16: one tick per highlight move, every page
    }

    // ---- menus pass 2 (12/11): pages that sit on top of another page (skill tree, foci, collector over SKILLS) keep the
    // highlight: the D-pad cannot walk off them onto the page underneath.
    static readonly List<Control> _traps = new();
    static readonly Dictionary<Control, Control> _lastIn = new();
    public static void Trap(Control page)
    {
        if (!_traps.Contains(page)) _traps.Add(page);
        page.TreeExiting += () => { _traps.Remove(page); _lastIn.Remove(page); };
    }
    static Control TopTrap()
    {
        Control top = null;
        foreach (var t in _traps)
            if (GodotObject.IsInstanceValid(t) && t.IsVisibleInTree() && (top == null || top.IsAncestorOf(t))) top = t;
        return top;
    }
    static void KeepInTrap(Control c)
    {
        var top = TopTrap();
        if (top == null || c == null) return;
        if (top == c || top.IsAncestorOf(c)) { _lastIn[top] = c; return; }
        var back = _lastIn.TryGetValue(top, out var l) && GodotObject.IsInstanceValid(l) && l.IsVisibleInTree() && top.IsAncestorOf(l) ? l : FirstFocusable(top);
        if (back != null) back.CallDeferred(Control.MethodName.GrabFocus);
    }

    static bool IsNav(InputEvent e) =>
        !e.IsEcho() && (e.IsActionPressed("ui_up") || e.IsActionPressed("ui_down") || e.IsActionPressed("ui_left") || e.IsActionPressed("ui_right")
        || e.IsActionPressed("ui_accept") || e.IsActionPressed("ui_focus_next") || e.IsActionPressed("ui_focus_prev"));

    /// <summary>A menu is up and should own the pad (pause / title / any registered menu).</summary>
    static bool MenuUp(SceneTree tree) => tree.Paused || UiKit.AnyMenuOpen || (TitleScreen.Instance != null && GodotObject.IsInstanceValid(TitleScreen.Instance) && TitleScreen.Instance.IsVisibleInTree());

    /// <summary>Called from the autoload's _Input before any menu sees the event. Returns true when it put focus back
    /// (the press is eaten so it does not also move one step).</summary>
    public static bool Guard(Viewport vp, InputEvent e)
    {
        if (vp == null || !IsNav(e)) return false;
        var owner = vp.GuiGetFocusOwner();
        if (owner != null && owner.IsVisibleInTree()) return false;
        if (!MenuUp(vp.GetTree())) return false;
        var target = Recover(owner ?? _last);
        if (target == null) return false;
        target.GrabFocus();
        Recovered++;
        return true;
    }

    /// <summary>The live control nearest to <paramref name="lost"/>: itself if it is back, else the first focusable control
    /// in its closest visible ancestor.</summary>
    public static Control Recover(Control lost)
    {
        if (lost == null || !GodotObject.IsInstanceValid(lost) || !lost.IsInsideTree()) return null;
        if (lost.IsVisibleInTree() && lost.FocusMode != Control.FocusModeEnum.None) return lost;
        for (Node p = lost.GetParent(); p != null; p = p.GetParent())
        {
            if (p is CanvasItem ci && !ci.IsVisibleInTree()) continue;
            if (p is Control pc && FirstFocusable(pc) is { } f) return f;
            if (p is CanvasLayer or Window) break;
        }
        return null;
    }
}
