using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tuning;

/// <summary>
/// v6.2.7 live-tuning panel — Framer hologram dress + Powers tab (F3).
/// Colours: Blue #40C8FF, Amber #FFB030, Red #FF4040, Gold #D6AA50. Opened from F2 / F3 / hub pillar.
/// </summary>
public partial class TuningPanel : CanvasLayer
{
    public static TuningPanel Instance { get; private set; }
    public bool IsOpen => _root != null && _root.Visible;
    public int Opens { get; private set; }

    PlayerController _p;
    PanelContainer _root;
    VBoxContainer _rowsHost;
    Label _status;
    LineEdit _presetName;
    CheckButton _onlyChanged;
    readonly Dictionary<string, RowUi> _rows = new();
    bool _syncing;
    string _filterCat = "";
    bool _powersMode;
    public bool PowersMode => _powersMode;
    /// <summary>v6.2.10: whole tuning menu, proportional to a 1024×576 frame (x 496–886, y 50–516). Not a pixel lock.</summary>
    /// <summary>v7.0: wider than the 1024×576 yellow guide so the category chips wrap inside the panel at 1080p and at 960×720.</summary>
    public const float RegionLeft = 0.30f, RegionTop = 0.05f, RegionRight = 0.97f, RegionBottom = 0.94f;
    static readonly Color ColBlue = new("40C8FF");
    static readonly Color ColAmber = new("FFB030");
    static readonly Color ColRed = new("FF4040");
    static readonly Color ColGold = new("D6AA50");
    const string PlateDir = "res://textures/ui/tuning/";
    StyleBoxTexture _rowBlue, _rowAmber, _rowRed;

    sealed class RowUi
    {
        public string Key;
        public PanelContainer Shell;
        public HBoxContainer Row;
        public HSlider Slider;
        public SpinBox Spin;
        public Label DefaultLbl;
        public LineEdit Note;
        public Button Reset;
        public Label NameLbl;
    }

    public void Setup(PlayerController p) => _p = p;

    public override void _Ready()
    {
        Instance = this;
        Layer = 31;
        ProcessMode = ProcessModeEnum.Always;
        BuildUi();
        Visible = true;
        _root.Visible = false;
        LiveTuning.Changed += OnTuningChangedDetailed;
    }

    public override void _ExitTree()
    {
        LiveTuning.Changed -= OnTuningChangedDetailed;
        if (Instance == this) Instance = null;
    }

    public override void _Process(double delta)
    {
        if (!IsOpen) return;
        LiveTuning.TickWatch();
    }

    void OnTuningChangedDetailed(string key, float oldV, float newV, string source)
    {
        if (_syncing || !IsOpen) return;
        RefreshValues();
    }

    public void Open() => OpenFiltered("");

    /// <summary>v6.2.6: open (or refocus) on the Powers tab — Shared/Ranges/elements/Syncs only.</summary>
    public void OpenPowers()
    {
        if (_root == null) return;
        _powersMode = true;
        _filterCat = "";
        _root.Visible = true;
        Opens++;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        RebuildRows();
        RefreshValues();
        _status.Text = $"Tuning  {GameTitle.Build}  ·  Powers tab  ·  {LiveTuning.ChangedKeys().Count()} changed";
        FocusFirst();
    }

    public void OpenFiltered(string wingOrCategory)
    {
        if (_root == null) return;
        _root.Visible = true;
        Opens++;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        // map wing names to categories / filters
        string mapped = WingToCategory(wingOrCategory);
        if (mapped == "Syncs" || (wingOrCategory ?? "").Equals("Powers", System.StringComparison.OrdinalIgnoreCase))
        {
            _powersMode = true;
            _filterCat = mapped == "Syncs" ? "Syncs" : "";
        }
        else
        {
            _powersMode = false;
            _filterCat = mapped;
        }
        if (_onlyChanged != null) { /* keep */ }
        RebuildRows();
        RefreshValues();
        _status.Text = $"Tuning  {GameTitle.Build}  ·  filter={(string.IsNullOrEmpty(_filterCat) ? (string.IsNullOrEmpty(wingOrCategory) ? "All" : wingOrCategory) : _filterCat)}  ·  {LiveTuning.ChangedKeys().Count()} changed";
        FocusFirst();
    }

    void FocusFirst()
    {
        var first = _root?.FindChildren("*", "Button", true, false).OfType<Button>().FirstOrDefault(b => b.IsVisibleInTree());
        first?.GrabFocus();
    }

    public override void _Input(InputEvent e)
    {
        if (!IsOpen) return;
        if (PadMap.IsMenuBack(e) || e.IsActionPressed("ui_cancel"))
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }

    static string WingToCategory(string wing)
    {
        if (string.IsNullOrEmpty(wing)) return "";
        return wing.ToLowerInvariant() switch
        {
            "fighting" or "fight" or "combat" => "Combat",
            "parkour" or "wall-run" or "wallrun" => "Wall-run",
            "powers" => "Powers",
            "syncs" => "Syncs",
            "annex" or "mud" or "environment" => "Environment",
            "hub" or "stamina" => "Stamina",
            _ => wing  // may already be a category name
        };
    }

    public void Close()
    {
        if (_root == null) return;
        _root.Visible = false;
    }

    public void Toggle()
    {
        if (IsOpen) Close(); else Open();
    }

    void BuildUi()
    {
        _rowBlue = RowStyle("f2_row_blue.png");
        _rowAmber = RowStyle("f2_row_amber.png");
        _rowRed = RowStyle("f2_row_red.png");

        _root = new PanelContainer { Visible = false, Name = "TuningPanelRoot", MouseFilter = Control.MouseFilterEnum.Stop, ClipContents = true };
        var panelTex = GD.Load<Texture2D>(PlateDir + "f2_panel_9slice_32px_margin.png");
        var sb = new StyleBoxTexture
        {
            Texture = panelTex,
            TextureMarginLeft = 32, TextureMarginRight = 32, TextureMarginTop = 32, TextureMarginBottom = 32
        };
        sb.SetContentMarginAll(18);
        // hologram 9-slice plate (transparent PNG)
        _root.AddThemeStyleboxOverride("panel", sb);
        _root.AnchorLeft = RegionLeft; _root.AnchorTop = RegionTop; _root.AnchorRight = RegionRight; _root.AnchorBottom = RegionBottom;
        _root.OffsetLeft = 6; _root.OffsetTop = 6; _root.OffsetRight = -6; _root.OffsetBottom = -6;
        AddChild(_root);

        var outer = new VBoxContainer(); outer.AddThemeConstantOverride("separation", 8);
        _root.AddChild(outer);

        var titleRow = new HBoxContainer(); titleRow.AddThemeConstantOverride("separation", 10);
        outer.AddChild(titleRow);
        var title = new Label { Text = $"LIVE TUNING  {GameTitle.Build}" };
        title.AddThemeFontSizeOverride("font_size", 20);
        title.Modulate = ColBlue;
        titleRow.AddChild(title);
        var dbg = new Label { Text = " DEBUG " };
        dbg.AddThemeFontSizeOverride("font_size", 12);
        dbg.Modulate = ColGold;
        titleRow.AddChild(dbg);

        // toolbar
        var bar = new HBoxContainer(); bar.AddThemeConstantOverride("separation", 6);
        outer.AddChild(bar);
        // v6.2.7: Save + Export changes (path toast + clipboard). No other new UI.
        Btn(bar, "Save", () => DoSave());
        Btn(bar, "Export changes", () => DoExport());
        Btn(bar, "Reset all", () => { LiveTuning.ResetToDefaults("menu"); RefreshValues(); });
        _onlyChanged = new CheckButton { Text = "Show only changed" };
        _onlyChanged.Toggled += on => { RebuildRows(); };
        bar.AddChild(_onlyChanged);
        Btn(bar, "A/B toggle", () => { LiveTuning.ToggleAb(); RefreshValues(); _status.Text = $"A/B → {(LiveTuning.AbOnB ? "B" : "A")}"; });
        Btn(bar, "Capture A", () => { LiveTuning.CaptureAb(false); _status.Text = "Captured A"; });
        Btn(bar, "Capture B", () => { LiveTuning.CaptureAb(true); _status.Text = "Captured B"; });
        Btn(bar, "Close", Close);

        var presetBar = new HBoxContainer(); presetBar.AddThemeConstantOverride("separation", 6);
        outer.AddChild(presetBar);
        presetBar.AddChild(new Label { Text = "Preset:" });
        _presetName = new LineEdit { CustomMinimumSize = new Vector2(180, 0), PlaceholderText = "name" };
        presetBar.AddChild(_presetName);
        Btn(presetBar, "Save preset", () => { LiveTuning.SavePreset(_presetName.Text); _status.Text = $"Saved preset '{_presetName.Text}'"; });
        Btn(presetBar, "Load preset", () => { if (LiveTuning.LoadPreset(_presetName.Text)) { RefreshValues(); _status.Text = $"Loaded '{_presetName.Text}'"; } else _status.Text = "Preset not found"; });

        // top tabs: All | Powers, then category chips
        var tabs = new HBoxContainer(); tabs.AddThemeConstantOverride("separation", 6);
        outer.AddChild(tabs);
        Btn(tabs, "All", () => { _powersMode = false; _filterCat = ""; RebuildRows(); });
        Btn(tabs, "Powers", () => { OpenPowers(); });
        var cats = new HFlowContainer { Name = "CatBar" }; cats.AddThemeConstantOverride("separation", 4); cats.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        outer.AddChild(cats);
        foreach (var c in LiveTuning.Categories)
        {
            var cat = c;
            Btn(cats, cat, () => {
                if (LiveTuning.IsPowerCategory(cat)) { _powersMode = true; }
                else { _powersMode = false; }
                _filterCat = cat; RebuildRows();
            });
            Btn(cats, $"Rst {cat}", () => { LiveTuning.ResetCategory(cat, "menu"); RefreshValues(); });
        }

        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        outer.AddChild(scroll);
        _rowsHost = new VBoxContainer(); _rowsHost.AddThemeConstantOverride("separation", 4);
        _rowsHost.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        scroll.AddChild(_rowsHost);

        _status = new Label { Text = "" };
        _status.AddThemeFontSizeOverride("font_size", 13);
        _status.Modulate = ColBlue;
        outer.AddChild(_status);
    }

    static StyleBoxTexture RowStyle(string file)
    {
        var tex = GD.Load<Texture2D>(PlateDir + file);
        var s = new StyleBoxTexture { Texture = tex };
        s.TextureMarginLeft = s.TextureMarginRight = 12;
        s.TextureMarginTop = s.TextureMarginBottom = 8;
        s.SetContentMarginAll(8);
        return s;
    }

    static void Btn(Control parent, string text, Action a)
    {
        var b = new Button { Text = text };
        var n = new StyleBoxFlat { BgColor = new Color(0.05f, 0.12f, 0.18f, 0.7f), BorderColor = ColBlue };
        n.SetBorderWidthAll(1); n.SetContentMarginAll(6);
        var h = (StyleBoxFlat)n.Duplicate(); h.BorderColor = ColGold; h.BgColor = new Color(0.08f, 0.16f, 0.22f, 0.85f);
        b.AddThemeStyleboxOverride("normal", n);
        b.AddThemeStyleboxOverride("hover", h);
        b.AddThemeStyleboxOverride("pressed", h);
        b.AddThemeColorOverride("font_color", ColBlue);
        b.AddThemeColorOverride("font_hover_color", ColGold);
        b.Pressed += a;
        parent.AddChild(b);
    }

    void RebuildRows()
    {
        foreach (var c in _rowsHost.GetChildren()) c.QueueFree();
        _rows.Clear();
        bool only = _onlyChanged != null && _onlyChanged.ButtonPressed;
        string lastCat = null;
        foreach (var e in LiveTuning.All)
        {
            if (_powersMode)
            {
                if (!LiveTuning.IsPowerCategory(e.Category)) continue;
                if (!string.IsNullOrEmpty(_filterCat) && e.Category != _filterCat) continue;
            }
            else if (!string.IsNullOrEmpty(_filterCat) && e.Category != _filterCat) continue;
            if (only && !LiveTuning.IsChanged(e.Key)) continue;
            if (e.Category != lastCat)
            {
                lastCat = e.Category;
                var h = new Label { Text = $"— {e.Category} —" };
                h.Modulate = ColGold;
                h.AddThemeFontSizeOverride("font_size", 14);
                _rowsHost.AddChild(h);
            }
            AddRow(e);
        }
        RefreshValues();
    }

    void AddRow(LiveTuning.Entry e)
    {
        var shell = new PanelContainer();
        shell.AddThemeStyleboxOverride("panel", _rowBlue);
        _rowsHost.AddChild(shell);
        var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 6);
        shell.AddChild(row);
        var tag = string.IsNullOrEmpty(e.WorldWing) ? "" : $"  [in world: {e.WorldWing}]";
        var name = new Label { Text = e.Label + tag, CustomMinimumSize = new Vector2(260, 0) };
        name.AddThemeFontSizeOverride("font_size", 13);
        name.Modulate = ColBlue;
        row.AddChild(name);

        var slider = new HSlider
        {
            MinValue = e.Min, MaxValue = e.Max, Step = e.Step,
            CustomMinimumSize = new Vector2(220, 0),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            Value = LiveTuning.Get(e.Key)
        };
        row.AddChild(slider);

        var spin = new SpinBox
        {
            MinValue = e.Min, MaxValue = e.Max, Step = e.Step,
            CustomMinimumSize = new Vector2(100, 0),
            Value = LiveTuning.Get(e.Key),
            AllowGreater = false, AllowLesser = false
        };
        row.AddChild(spin);

        var unit = new Label { Text = e.Unit, CustomMinimumSize = new Vector2(48, 0) };
        unit.Modulate = new Color(0.6f, 0.6f, 0.65f);
        row.AddChild(unit);

        var def = new Label { Text = $"def {Fmt(e.Default)}", CustomMinimumSize = new Vector2(90, 0) };
        def.Modulate = new Color(0.55f, 0.55f, 0.6f);
        row.AddChild(def);

        var note = new LineEdit { PlaceholderText = "note", CustomMinimumSize = new Vector2(140, 0), Text = LiveTuning.Comment(e.Key) };
        row.AddChild(note);

        var reset = new Button { Text = "Reset" };
        row.AddChild(reset);

        var ui = new RowUi { Key = e.Key, Shell = shell, Row = row, Slider = slider, Spin = spin, DefaultLbl = def, Note = note, Reset = reset, NameLbl = name };
        _rows[e.Key] = ui;

        slider.ValueChanged += v =>
        {
            if (_syncing) return;
            _syncing = true;
            LiveTuning.Set(e.Key, (float)v, "menu", note.Text);
            spin.Value = LiveTuning.Get(e.Key);
            _syncing = false;
            PaintChanged(ui);
            _status.Text = $"{e.Key} = {Fmt(LiveTuning.Get(e.Key))} {e.Unit}";
        };
        spin.ValueChanged += v =>
        {
            if (_syncing) return;
            _syncing = true;
            LiveTuning.Set(e.Key, (float)v, "menu", note.Text);
            slider.Value = LiveTuning.Get(e.Key);
            _syncing = false;
            PaintChanged(ui);
        };
        note.TextChanged += t => LiveTuning.SetComment(e.Key, t);
        reset.Pressed += () => { LiveTuning.Reset(e.Key, "menu"); note.Text = ""; RefreshValues(); };
    }

    void RefreshValues()
    {
        _syncing = true;
        foreach (var (key, ui) in _rows)
        {
            float v = LiveTuning.Get(key);
            ui.Slider.Value = v;
            ui.Spin.Value = v;
            ui.DefaultLbl.Text = $"def {Fmt(LiveTuning.DefaultOf(key))}";
            PaintChanged(ui);
        }
        _syncing = false;
        if (_status != null) _status.Text = $"Tuning  {GameTitle.Build}  ·  {LiveTuning.ChangedKeys().Count()} changed  ·  reloads {LiveTuning.Reloads}";
    }

    void PaintChanged(RowUi ui)
    {
        bool ch = LiveTuning.IsChanged(ui.Key);
        // locked keys (future) would use red; for now only changed vs default
        ui.NameLbl.Modulate = ch ? ColAmber : ColBlue;
        if (ui.Shell != null) ui.Shell.AddThemeStyleboxOverride("panel", ch ? _rowAmber : _rowBlue);
        if (ui.Slider != null)
        {
            var grab = new StyleBoxFlat { BgColor = ch ? ColAmber : ColBlue };
            grab.SetCornerRadiusAll(3); grab.SetContentMarginAll(2);
            ui.Slider.AddThemeStyleboxOverride("grabber_area", grab);
            ui.Slider.AddThemeStyleboxOverride("grabber_area_highlight", grab);
        }
    }

    void DoSave()
    {
        LiveTuning.SaveOverride();
        _status.Text = $"Saved → {LiveTuning.OverridePath}";
        _p?.Post($"Tuning saved: {LiveTuning.OverridePath}");
    }

    void DoExport()
    {
        string scene = GetTree()?.CurrentScene?.Name ?? "";
        var path = LiveTuning.ExportChanges(scene);
        _status.Text = $"Exported → {path}";
        _p?.Post($"Tuning export: {path}");
    }

    static string Fmt(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
}
