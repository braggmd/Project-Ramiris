using System;
using System.Collections.Generic;
using Godot;
using Remiris.Core;

namespace Remiris.UI;

/// <summary>v5.6 menu widgets from Framer's settings UI v1 (buttons, panel, tabs, toggles, selector, slider, save-slot
/// frames) + Cinzel / Cormorant Garamond (OFL). Every menu screen builds from these.</summary>
public static class UiKit
{
    public static readonly Color Gold = new("#E8C98A"), GoldDim = new("#B89A62"), Ink = new("#EDE6D6"), Muted = new("#9A968C"), Navy = new("#1B2236");
    static readonly Dictionary<string, Texture2D> _tex = new();
    static FontFile _display, _body;
    /// <summary>v9 UI art pass (art thread): the Workshop look (Oriid 12/02: floaty, part of the world, not a computer
    /// interface). On, every texture asked for by path loads its Workshop twin from textures/ui/workshop/ when one with the same
    /// file name exists (same size and 9-slice margins), so Framer's art stays as the fallback and nothing else changes.</summary>
    public static bool Workshop = true;
    public const string WorkshopDir = "res://textures/ui/workshop/";
    public static string Skin(string path)
    {
        if (!Workshop || path == null || path.StartsWith(WorkshopDir)) return path;
        var twin = WorkshopDir + path.GetFile();
        return ResourceLoader.Exists(twin) ? twin : path;
    }
    public static Texture2D Tex(string path)
    {
        path = Skin(path);
        if (_tex.TryGetValue(path, out var t) && t != null) return t;
        t = ResourceLoader.Exists(path) ? EngineCalls.Load<Texture2D>(path) : null;
        _tex[path] = t;
        return t;
    }

    // ---- ledger pages (smith, trader, work board, skills): one place to skin them
    public static readonly Color LedgerPaper = new("#E9DFC8"), LedgerBrass = new("#967848"), LedgerHead = new("#3A2A1A"), LedgerNote = new("#6A5236"), LedgerSay = new("#7A3A1A");
    /// <summary>The paper sheet: the Workshop ledger texture (brass head rule, three soft paper bands), else the flat page the
    /// quest thread's pages drew before.</summary>
    public static StyleBox Ledger(int margin = 28)
    {
        if (Workshop && Tex(WorkshopDir + "ui_ledger_paper_860x540.png") is { } t)
        {
            var s = new StyleBoxTexture { Texture = t };
            s.TextureMarginLeft = s.TextureMarginRight = s.TextureMarginBottom = 24; s.TextureMarginTop = 24;
            s.SetContentMarginAll(margin);
            return s;
        }
        var f = new StyleBoxFlat { BgColor = LedgerPaper, BorderColor = LedgerBrass };
        f.SetBorderWidthAll(0); f.BorderWidthTop = 6; f.SetContentMarginAll(margin); f.SetCornerRadiusAll(2);
        return f;
    }
    /// <summary>Ink on the ledger: Cormorant (Cinzel for heads), in the page's ink colour.</summary>
    public static Label LedgerInk(int size, string hex, bool head = false)
    {
        var l = new Label();
        var f = head ? Display : Body;
        if (f != null) l.AddThemeFontOverride("font", f);
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", new Color(hex));
        return l;
    }

    // ---- icons: every item, skill, weave, power and co-op Signal (data/ui/icons.json, ids "item:<id>", "skill:<id>",
    // "weave:<id>", "power:<name>", "signal:<id>"); plaque shape says the kind: square item, shield skill, round power, diamond Signal
    public const string IconsPath = "res://data/ui/icons.json";
    static Dictionary<string, (string sheet, int x, int y)> _icons;
    static Dictionary<string, string> _sheets;
    static int _cell = 128;
    static readonly Dictionary<string, AtlasTexture> _iconTex = new();
    static void LoadIcons()
    {
        if (_icons != null) return;
        _icons = new(); _sheets = new();
        if (!FileAccess.FileExists(IconsPath)) return;
        using var doc = System.Text.Json.JsonDocument.Parse(FileAccess.GetFileAsString(IconsPath));
        var root = doc.RootElement;
        _cell = root.GetProperty("cell").GetInt32();
        foreach (var s in root.GetProperty("sheets").EnumerateObject()) _sheets[s.Name] = s.Value.GetString();
        foreach (var i in root.GetProperty("icons").EnumerateObject())
        {
            var a = i.Value.EnumerateArray().GetEnumerator();
            a.MoveNext(); var sh = a.Current.GetString(); a.MoveNext(); int x = a.Current.GetInt32(); a.MoveNext(); int y = a.Current.GetInt32();
            _icons[i.Name] = (sh, x, y);
        }
    }
    public static bool HasIcon(string id) { LoadIcons(); return id != null && _icons.ContainsKey(id); }
    public static int IconCount { get { LoadIcons(); return _icons.Count; } }
    /// <summary>The icon for an id such as "item:herbal_salve" (a bare item id works too); null when there is none.</summary>
    public static Texture2D Icon(string id)
    {
        LoadIcons();
        if (id == null) return null;
        if (!_icons.ContainsKey(id))
        {
            var l = Legacy(id.StartsWith("item:") ? id.Substring(5) : id);
            if (l != null && _icons.ContainsKey("item:" + l)) id = "item:" + l;
        }
        if (_iconTex.TryGetValue(id, out var cached)) return cached;
        if (!_icons.TryGetValue(id, out var c) || Tex(_sheets[c.sheet]) is not { } sheet) return null;
        var t = new AtlasTexture { Atlas = sheet, Region = new Rect2(c.x * _cell, c.y * _cell, _cell, _cell) };
        _iconTex[id] = t;
        return t;
    }
    /// <summary>The older ItemDatabase ids (weapon_*, consumable_*, crystal_*) onto the items.json ids that have icons.</summary>
    static string Legacy(string id)
    {
        if (_icons.ContainsKey("item:" + id)) return id;
        foreach (var pre in new[] { "weapon_", "consumable_" }) if (id.StartsWith(pre) && _icons.ContainsKey("item:" + id[pre.Length..])) return id[pre.Length..];
        if (id.StartsWith("crystal_ramiris_")) return id.EndsWith("max") ? "luminous_shard_flawless" : "luminous_shard_chip";
        if (id.StartsWith("crystal_"))
        {
            var p = id.Split('_');   // crystal_<power>_<basic|refined|...>
            if (p.Length >= 3) return p[1] + "_shard_" + (p[2] == "refined" ? "cut" : p[2] == "flawless" ? "flawless" : "chip");
        }
        return id switch { "weapon_kingsguard_shortblade" => "knights_sword", "debris_rock" => "ore_scrap", "plate_vest" => "warden_hide_coat", _ => null };
    }
    /// <summary>An icon at a size; grade (the smith's gradeNames: Plain, Honed, Tempered, Balanced, Masterwork, Storied, or "relic" for the
    /// labyrinth and captain uniques) lays that grade's rim over it.</summary>
    public static TextureRect IconRect(string id, float size, string grade = null)
    {
        var r = new TextureRect { Texture = Icon(id), CustomMinimumSize = new Vector2(size, size), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = Control.MouseFilterEnum.Ignore };
        if (GradeRim(grade) is { } rim)
        {
            var o = new TextureRect { Name = "GradeRim", Texture = rim, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = Control.MouseFilterEnum.Ignore };
            o.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            r.AddChild(o);
        }
        return r;
    }
    public static readonly string[] Grades = { "plain", "honed", "tempered", "balanced", "masterwork", "storied", "relic" };
    public static Texture2D GradeRim(string grade) => string.IsNullOrEmpty(grade) ? null : Tex(WorkshopDir + $"icon_rim_{grade.ToLowerInvariant()}_128.png");

    // ---- HUD bars: Workshop brass rim and light bands laid over a ProgressBar (fill colours stay the HUD's own)
    public const string BarOverlay = WorkshopDir + "hud_bar_overlay_400x28.png";
    public static void DressBar(ProgressBar bar)
    {
        if (!Workshop || Tex(BarOverlay) is not { } t || bar.GetNodeOrNull("WorkshopRim") != null) return;
        var n = new NinePatchRect { Name = "WorkshopRim", Texture = t, PatchMarginLeft = 8, PatchMarginRight = 8, PatchMarginTop = 8, PatchMarginBottom = 8, MouseFilter = Control.MouseFilterEnum.Ignore };
        n.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        n.OffsetLeft = n.OffsetTop = -2; n.OffsetRight = n.OffsetBottom = 2;
        bar.AddChild(n);
        if (bar.GetThemeStylebox("background") is StyleBoxFlat bg) bg.BgColor = new Color(0.07f, 0.06f, 0.05f, 0.85f);
    }

    // ---- foe tells and the posture bar (world-space art; the AI and combat threads own the meshes)
    public static Texture2D TellRing(bool perilous) => Tex(WorkshopDir + (perilous ? "tell_ring_perilous_256.png" : "tell_ring_ordinary_256.png"));
    public static Texture2D TellMark(bool perilous) => Tex(WorkshopDir + (perilous ? "tell_mark_perilous_64.png" : "tell_mark_ordinary_64.png"));
    public static Texture2D PostureBack => Workshop ? Tex(WorkshopDir + "hud_posture_back_256x32.png") : null;
    public static Texture2D PostureFill => Workshop ? Tex(WorkshopDir + "hud_posture_fill_256x16.png") : null;
    public static FontFile Display => _display ??= EngineCalls.Load<FontFile>("res://fonts/Cinzel.ttf");
    public static FontFile Body => _body ??= EngineCalls.Load<FontFile>("res://fonts/CormorantGaramond.ttf");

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

    /// <summary>v9 front-end art (art thread 12/04): menu words float on the scene with no box (Oriid 12/02: floaty,
    /// part of the world, not a computer interface). The chosen word gets a warm glow behind it and a brass diamond at its
    /// left. Off = Framer's boxed buttons.</summary>
    public static bool Floating = true;
    /// <summary>v10 polish: open menus register a check here; the story card steps back while any is open, so a card's
    /// words never print over the pause list, a page or the inventory (Oriid 12/02: readable, nothing fills the screen twice).</summary>
    public static readonly System.Collections.Generic.List<System.Func<bool>> MenuChecks = new();
    public static bool AnyMenuOpen { get { for (int i = MenuChecks.Count - 1; i >= 0; i--) if (MenuChecks[i]()) return true; return false; } }
    static StyleBoxTexture _glow;
    /// <summary>The warm glow behind the chosen menu word: a soft horizontal ellipse, no edges.</summary>
    public static StyleBoxTexture Glow()
    {
        if (_glow != null) return _glow;
        var g = new Gradient();
        g.SetColor(0, new Color(1f, 0.72f, 0.36f, 0.52f));   // menus overhaul 12/11: was 0.34, too faint to find on a TV
        g.SetColor(1, new Color(1f, 0.6f, 0.3f, 0f));
        g.AddPoint(0.45f, new Color(1f, 0.66f, 0.32f, 0.26f));
        var t = new GradientTexture2D { Gradient = g, Width = 256, Height = 64, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f) };
        _glow = new StyleBoxTexture { Texture = t };
        _glow.SetContentMarginAll(8);
        return _glow;
    }

    /// <summary>UI rework 12/10: the one key chip every prompt uses (HUD prompt line, hand marks, onboarding cards): the
    /// button's name on a small warm bone plate, dark ink. Text comes from <see cref="Keys"/>, so it follows device and rebinds.</summary>
    public static Label KeyChip(string text, int size = 20)
    {
        var l = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        if (Body != null) l.AddThemeFontOverride("font", Body);
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", text == "+" ? new Color(1f, 0.93f, 0.78f) : new Color(0.08f, 0.07f, 0.06f));
        if (text != "+")
        {
            var sb = new StyleBoxFlat { BgColor = new Color(1f, 0.93f, 0.78f, 0.92f), ContentMarginLeft = size * 0.45f, ContentMarginRight = size * 0.45f, ContentMarginTop = 1, ContentMarginBottom = 1 };
            sb.SetCornerRadiusAll(Mathf.Max(3, size / 4));
            sb.ShadowColor = new Color(0, 0, 0, 0.35f); sb.ShadowSize = 2;
            l.AddThemeStyleboxOverride("normal", sb);
        }
        return l;
    }

    static StyleBoxTexture _feather;
    /// <summary>v10 polish: a soft dark feather behind HUD readouts in place of a hard black box (Oriid 12/02: floaty, not a
    /// computer interface). The edges fade out; the middle is dark enough to keep the numbers readable.</summary>
    public static StyleBoxTexture Feather()
    {
        if (_feather != null) return _feather;
        var g = new Gradient();
        g.SetColor(0, new Color(0.035f, 0.03f, 0.06f, 0.62f));
        g.SetColor(1, new Color(0.035f, 0.03f, 0.06f, 0f));
        g.AddPoint(0.55f, new Color(0.035f, 0.03f, 0.06f, 0.45f));
        var t = new GradientTexture2D { Gradient = g, Width = 256, Height = 128, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1.02f, 0.5f) };
        _feather = new StyleBoxTexture { Texture = t };
        _feather.SetContentMarginAll(14);
        return _feather;
    }

    /// <summary>A menu button: floating words (Floating on) or a Framer button (normal / hover / disabled art).</summary>
    public static Button MenuButton(string text, Vector2 size, int font = 26)
    {
        var b = new Button { Text = text, CustomMinimumSize = size, FocusMode = Control.FocusModeEnum.All };
        if (Floating)
        {
            var none = new StyleBoxEmpty(); none.SetContentMarginAll(8);
            foreach (var st in new[] { "normal", "disabled" }) b.AddThemeStyleboxOverride(st, none);
            foreach (var st in new[] { "hover", "focus", "pressed" }) b.AddThemeStyleboxOverride(st, Glow());
            var mark = Text("◆", Mathf.Max(12, font / 2), Gold, true); mark.Name = "Choice"; mark.Visible = false;
            mark.MouseFilter = Control.MouseFilterEnum.Ignore;
            b.AddChild(mark);
            void Place() { var w = b.GetThemeFont("font")?.GetStringSize(b.Text, HorizontalAlignment.Left, -1, font).X ?? b.Text.Length * font * 0.6f; mark.Position = new Vector2(Mathf.Max(0f, b.Size.X * 0.5f - w * 0.5f - font * 1.1f), b.Size.Y * 0.5f - font * 0.42f); }
            b.FocusEntered += () => { Place(); mark.Visible = true; };
            b.FocusExited += () => mark.Visible = false;
            b.Resized += Place;
        }
        else
        {
            b.AddThemeStyleboxOverride("normal", Box("res://textures/ui/ui_button_normal_464x96.png", 16));
            b.AddThemeStyleboxOverride("hover", Box("res://textures/ui/ui_button_hover_464x96.png", 16));
            b.AddThemeStyleboxOverride("focus", Box("res://textures/ui/ui_button_hover_464x96.png", 16));
            b.AddThemeStyleboxOverride("pressed", Box("res://textures/ui/ui_button_hover_464x96.png", 16));
            b.AddThemeStyleboxOverride("disabled", Box("res://textures/ui/ui_button_disabled_464x96.png", 16));
        }
        if (Display != null) b.AddThemeFontOverride("font", Display);
        b.AddThemeFontSizeOverride("font_size", font);
        b.AddThemeColorOverride("font_color", Ink);
        b.AddThemeColorOverride("font_hover_color", Gold);
        b.AddThemeColorOverride("font_focus_color", Gold);
        b.AddThemeColorOverride("font_disabled_color", Muted);
        b.MouseEntered += () => { if (!b.Disabled) b.GrabFocus(); };
        return b;
    }

    /// <summary>12/09 clean-up: a tab row that fits its panel. Tabs share the width (200 px each at most); when a name
    /// still won't fit at 20 px, the row's text steps down to 16 px.</summary>
    public static void FitTabs(HBoxContainer row, float width, int sep = 6)
    {
        int n = row.GetChildCount(); if (n == 0) return;
        float each = Mathf.Min(200f, (width - sep * (n - 1)) / n);
        bool small = each < 170f;
        foreach (var c in row.GetChildren())
            if (c is Button b) { b.CustomMinimumSize = new Vector2(each, b.CustomMinimumSize.Y); if (small) b.AddThemeFontSizeOverride("font_size", 16); }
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
        if (art && Floating)   // v9 front-end art: the scene stays visible, dimmed under a dusk vignette (no painted blur)
        {
            var dim = new ColorRect { Color = new Color(0.025f, 0.022f, 0.045f, 0.62f), MouseFilter = Control.MouseFilterEnum.Ignore, Name = "Dim" };
            dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            dim.AddChild(Haze(false));
            return dim;
        }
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

    /// <summary>v9 front-end art (12/04): a feathered dusk haze behind floating menu text, never a box (Oriid 12/02: floaty,
    /// part of the world). left = darkens the left third for the title's menu column; else a soft vignette all round.</summary>
    public static Control Haze(bool left)
    {
        var g = new Gradient();
        g.SetColor(0, new Color(0.035f, 0.03f, 0.06f, left ? 0.82f : 0.72f));
        g.SetColor(1, new Color(0.035f, 0.03f, 0.06f, 0f));
        if (left) g.AddPoint(0.4f, new Color(0.035f, 0.03f, 0.06f, 0.6f));
        var tex = new GradientTexture2D { Gradient = g, Width = 256, Height = 256, Fill = left ? GradientTexture2D.FillEnum.Linear : GradientTexture2D.FillEnum.Radial };
        if (left) { tex.FillFrom = new Vector2(0f, 0.5f); tex.FillTo = new Vector2(0.62f, 0.5f); }
        else { tex.FillFrom = new Vector2(0.5f, 0.5f); tex.FillTo = new Vector2(1.15f, 1.15f); g.Reverse(); }
        var r = new TextureRect { Texture = tex, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = Control.MouseFilterEnum.Ignore, Name = "Haze" };
        r.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        return r;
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
    public override void _Ready() { FocusEntered += () => { Modulate = new Color(1.15f, 1.1f, 1f); QueueRedraw(); }; FocusExited += () => { Modulate = Colors.White; QueueRedraw(); }; }
    public override void _Draw() => MenuNav.DrawFocus(this);   // menus overhaul 12/11: a gold frame you can see from the couch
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
    public override void _Ready() { FocusEntered += () => { Modulate = new Color(1.15f, 1.1f, 1f); QueueRedraw(); }; FocusExited += () => { Modulate = Colors.White; QueueRedraw(); }; }
    public override void _Draw() => MenuNav.DrawFocus(this);   // menus overhaul 12/11: a gold frame you can see from the couch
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
    public override void _Ready() { FocusEntered += () => { Modulate = new Color(1.15f, 1.1f, 1f); QueueRedraw(); }; FocusExited += () => { Modulate = Colors.White; QueueRedraw(); }; }
    public override void _Draw() => MenuNav.DrawFocus(this);   // menus overhaul 12/11: a gold frame you can see from the couch
}
