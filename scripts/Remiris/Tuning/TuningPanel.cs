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
    LineEdit _tagName;
    OptionButton _tuningList;
    OptionButton _tagList;
    CheckButton _onlyChanged;
    Button _allTags;
    HFlowContainer _tagHost;
    readonly Dictionary<string, Button> _tagButtons = new();
    readonly HashSet<string> _selectedTags = new();
    readonly Dictionary<string, RowUi> _rows = new();
    bool _syncing;
    string _filterCat = "";
    bool _powersMode;
    public bool PowersMode => _powersMode;
    /// <summary>Inset from every edge so the panel stays inside 1280×720 and 960×540. Content wraps inside this box.</summary>
    public const float RegionLeft = 0.02f, RegionTop = 0.03f, RegionRight = 0.98f, RegionBottom = 0.97f;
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
        ShowPanel();
        _powersMode = true;
        _filterCat = "";
        SelectOnly(LiveTuning.PowerCategories);
        _status.Text = TagStatus();
        FocusFirst();
    }

    public void OpenFiltered(string wingOrCategory)
    {
        if (_root == null) return;
        ShowPanel();
        string mapped = WingToCategory(wingOrCategory);
        if (mapped == "Syncs" || (wingOrCategory ?? "").Equals("Powers", System.StringComparison.OrdinalIgnoreCase))
        {
            _powersMode = true;
            SelectOnly(mapped == "Syncs" ? new[] { "Syncs" } : LiveTuning.PowerCategories);
        }
        else if (string.IsNullOrEmpty(mapped))
        {
            _powersMode = false;
            SelectAllTags();
        }
        else
        {
            _powersMode = false;
            SelectOnly(new[] { mapped });
        }
        _status.Text = TagStatus();
        FocusFirst();
    }

    void ShowPanel()
    {
        LiveTuning.EnsurePresetFolders();
        var (tuning, tags) = ( "", (List<string>)null );
        LiveTuning.RestoreSavedChoices(out tuning, out tags);
        _root.Visible = true;
        Opens++;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        RebuildTagStrip();
        if (tags != null) SelectOnly(tags);
        RefreshPresetLists();
        if (!string.IsNullOrEmpty(tuning)) SelectDropdown(_tuningList, tuning);
    }

    public IReadOnlyCollection<string> SelectedTags => _selectedTags;
    public bool TagHighlighted(string category) => _selectedTags.Contains(category);
    public IEnumerable<string> VisibleRowKeys => _rows.Keys;
    public LineEdit TagNameField => _tagName;
    public LineEdit TuningNameField => _presetName;

    public void ShowSavedPreset(string name, bool tags)
    {
        var list = tags ? _tagList : _tuningList;
        bool found = false;
        if (list != null)
            for (int i = 0; i < list.ItemCount; i++)
                if (list.GetItemText(i) == name) found = true;
        if (!found) RefreshPresetLists();
        SelectDropdown(list, name);
    }

    public bool ListsPreset(string name, bool tags)
    {
        var list = tags ? _tagList : _tuningList;
        if (list == null || string.IsNullOrEmpty(name)) return false;
        for (int i = 0; i < list.ItemCount; i++)
            if (list.GetItemText(i) == name) return true;
        return false;
    }

    public void SelectAllTags() => SelectOnly(LiveTuning.Categories);

    public void ClearAllTags()
    {
        _selectedTags.Clear();
        SyncTagButtons();
        RebuildRows();
        _status.Text = TagStatus();
    }

    public void ToggleTag(string category, bool on)
    {
        if (on) _selectedTags.Add(category); else _selectedTags.Remove(category);
        _powersMode = false;
        SyncTagButtons();
        RebuildRows();
        _status.Text = TagStatus();
    }

    void SelectOnly(IEnumerable<string> cats)
    {
        _selectedTags.Clear();
        foreach (var c in cats) if (!string.IsNullOrEmpty(c)) _selectedTags.Add(c);
        SyncTagButtons();
        RebuildRows();
    }

    void SyncTagButtons()
    {
        _syncing = true;
        foreach (var (cat, b) in _tagButtons) b.ButtonPressed = _selectedTags.Contains(cat);
        _syncing = false;
        foreach (var (cat, b) in _tagButtons) PaintTag(b, _selectedTags.Contains(cat));
        if (_allTags != null) PaintTag(_allTags, AllTagsSelected());
    }

    bool AllTagsSelected()
    {
        int n = 0;
        foreach (var _ in LiveTuning.Categories) n++;
        return n > 0 && _selectedTags.Count >= n && LiveTuning.Categories.All(_selectedTags.Contains);
    }

    string TagStatus()
    {
        if (_selectedTags.Count == 0) return "No tags selected. Choose one or more tags, or All.";
        if (AllTagsSelected()) return $"All tags  ·  {LiveTuning.ChangedKeys().Count()} changed";
        return "Tags: " + string.Join(", ", _selectedTags.OrderBy(s => s)) + $"  ·  {LiveTuning.ChangedKeys().Count()} changed";
    }

    void RebuildTagStrip()
    {
        if (_tagHost == null) return;
        foreach (var c in _tagHost.GetChildren()) c.QueueFree();
        _tagButtons.Clear();
        foreach (var c in LiveTuning.Categories)
        {
            var cat = c;
            var b = Btn(_tagHost, cat, () => { });
            b.ToggleMode = true;
            b.Toggled += on => { if (!_syncing) ToggleTag(cat, on); };
            _tagButtons[cat] = b;
        }
        SyncTagButtons();
    }

    public void RefreshPresetLists()
    {
        FillPresetList(_tuningList, LiveTuning.ListTuningPresets());
        FillPresetList(_tagList, LiveTuning.ListTagGroups());
    }

    void FillPresetList(OptionButton list, List<string> names)
    {
        if (list == null) return;
        _syncing = true;
        list.Clear();
        list.AddItem("(none)");
        foreach (var n in names) list.AddItem(n);
        list.Selected = 0;
        _syncing = false;
    }

    void SelectDropdown(OptionButton list, string name)
    {
        if (list == null || string.IsNullOrEmpty(name)) return;
        for (int i = 0; i < list.ItemCount; i++)
            if (list.GetItemText(i) == name) { list.Selected = i; return; }
    }

    void LoadTuningFromList(string name)
    {
        if (string.IsNullOrEmpty(name)) return;
        if (LiveTuning.LoadTuningPreset(name)) { RefreshValues(); _status.Text = $"Loaded tuning preset '{name}'"; }
        else _status.Text = LiveTuning.LastPresetError;
    }

    void LoadTagsFromList(string name)
    {
        if (string.IsNullOrEmpty(name)) return;
        if (!LiveTuning.LoadTagGroup(name, out var tags)) { _status.Text = LiveTuning.LastPresetError; return; }
        _powersMode = false;
        SelectOnly(tags);
        _status.Text = $"Loaded tag group '{name}'";
    }

    static void PaintTag(Button b, bool on)
    {
        var box = new StyleBoxFlat { BgColor = on ? new Color(0.16f, 0.22f, 0.1f, 0.92f) : new Color(0.05f, 0.12f, 0.18f, 0.7f), BorderColor = on ? ColGold : ColBlue };
        box.SetBorderWidthAll(on ? 2 : 1); box.SetContentMarginAll(6);
        b.AddThemeStyleboxOverride("normal", box);
        b.AddThemeStyleboxOverride("hover", box);
        b.AddThemeStyleboxOverride("pressed", box);
        b.AddThemeColorOverride("font_color", on ? ColGold : ColBlue);
    }

    void FocusFirst()
    {
        var first = _root?.FindChildren("*", "Button", true, false).OfType<Button>().FirstOrDefault(b => b.IsVisibleInTree());
        first?.GrabFocus();
    }

    public Rect2 PanelRect => _root?.GetGlobalRect() ?? new Rect2();

    public bool ContainsScreenPoint(Vector2 p)
    {
        if (!IsOpen) return false;
        if (PanelRect.Grow(2f).HasPoint(p)) return true;
        foreach (var node in FindChildren("*", "OptionButton", true, false))
        {
            if (node is not OptionButton ob) continue;
            var pop = ob.GetPopup();
            if (pop == null || !pop.Visible) continue;
            if (new Rect2(pop.Position, pop.Size).HasPoint(p)) return true;
        }
        return false;
    }

    /// <summary>Closes an open preset list and leaves the panel up. Returns true when it did.</summary>
    public bool CloseFrontPopup()
    {
        if (!IsOpen) return false;
        foreach (var node in FindChildren("*", "OptionButton", true, false))
        {
            if (node is not OptionButton ob) continue;
            var pop = ob.GetPopup();
            if (pop == null || !pop.Visible) continue;
            pop.Hide();
            return true;
        }
        return false;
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
        _root.OffsetLeft = _root.OffsetTop = _root.OffsetRight = _root.OffsetBottom = 0;
        _root.CustomMinimumSize = Vector2.Zero;
        AddChild(_root);

        var outer = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        outer.AddThemeConstantOverride("separation", 6);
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

        var bar = new HFlowContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        bar.AddThemeConstantOverride("h_separation", 6);
        bar.AddThemeConstantOverride("v_separation", 4);
        outer.AddChild(bar);
        // v6.2.7: Save + Export changes (path toast + clipboard). No other new UI.
        Btn(bar, "Save", () => DoSave());
        Btn(bar, "Export changes", () => DoExport());
        Btn(bar, "Reset all", () => { LiveTuning.ResetToDefaults("menu"); RefreshValues(); });
        _onlyChanged = new CheckButton { Text = "Show only changed" };
        _onlyChanged.Toggled += on => { RebuildRows(); };
        bar.AddChild(_onlyChanged);
        Btn(bar, "A/B toggle", () => { LiveTuning.ToggleAb(); RefreshValues(); _status.Text = $"A/B → {(LiveTuning.AbOnB ? "B" : "A")}"; })
            .TooltipText = "Switch the live values to the other captured set. The first use stores the current values as A, then as B, and does not switch yet. Both sets stay in this session only and are not written to a file.";
        Btn(bar, "Capture A", () => { LiveTuning.CaptureAb(false); _status.Text = "Captured A"; })
            .TooltipText = "Store every current tuning value as A. Does not change the live values and does not write a file.";
        Btn(bar, "Capture B", () => { LiveTuning.CaptureAb(true); _status.Text = "Captured B"; })
            .TooltipText = "Store every current tuning value as B. Does not change the live values and does not write a file.";
        Btn(bar, "Close", Close);

        var tagBar = new HFlowContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        tagBar.AddThemeConstantOverride("h_separation", 6);
        tagBar.AddThemeConstantOverride("v_separation", 4);
        outer.AddChild(tagBar);
        tagBar.AddChild(new Label { Text = "Tag group" });
        _tagName = new LineEdit { CustomMinimumSize = new Vector2(120, 0), PlaceholderText = "name", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        tagBar.AddChild(_tagName);
        Btn(tagBar, "Save as New Preset", SaveTagGroup);
        _tagList = new OptionButton { CustomMinimumSize = new Vector2(140, 0), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _tagList.ItemSelected += i => { if (_syncing || i <= 0) return; LoadTagsFromList(_tagList.GetItemText((int)i)); };
        tagBar.AddChild(_tagList);

        var presetBar = new HFlowContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        presetBar.AddThemeConstantOverride("h_separation", 6);
        presetBar.AddThemeConstantOverride("v_separation", 4);
        outer.AddChild(presetBar);
        presetBar.AddChild(new Label { Text = "Tuning Preset" });
        _presetName = new LineEdit { CustomMinimumSize = new Vector2(120, 0), PlaceholderText = "name", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        presetBar.AddChild(_presetName);
        Btn(presetBar, "Save as New Preset", SaveTuningPreset);
        _tuningList = new OptionButton { CustomMinimumSize = new Vector2(140, 0), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _tuningList.ItemSelected += i => { if (_syncing || i <= 0) return; LoadTuningFromList(_tuningList.GetItemText((int)i)); };
        presetBar.AddChild(_tuningList);

        var tabs = new HBoxContainer(); tabs.AddThemeConstantOverride("separation", 6);
        outer.AddChild(tabs);
        _allTags = Btn(tabs, "All", () => { _powersMode = false; SelectAllTags(); _status.Text = TagStatus(); });
        Btn(tabs, "Clear all tags", () => ClearAllTags());
        Btn(tabs, "Powers", () => OpenPowers());
        var tagScroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(0, 72),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        outer.AddChild(tagScroll);
        _tagHost = new HFlowContainer { Name = "CatBar", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _tagHost.AddThemeConstantOverride("h_separation", 6);
        _tagHost.AddThemeConstantOverride("v_separation", 4);
        tagScroll.AddChild(_tagHost);
        RebuildTagStrip();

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

    static Button Btn(Control parent, string text, Action a)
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
        return b;
    }

    void SaveTagGroup()
    {
        var result = LiveTuning.SaveTagGroupNew(_tagName.Text, _selectedTags.ToList());
        _status.Text = result == LiveTuning.PresetSaveResult.Saved ? $"Saved tag group '{_tagName.Text.Trim()}'" : LiveTuning.LastPresetError;
        if (result == LiveTuning.PresetSaveResult.Saved) RefreshPresetLists();
    }

    void SaveTuningPreset()
    {
        var result = LiveTuning.SaveTuningPresetNew(_presetName.Text);
        _status.Text = result == LiveTuning.PresetSaveResult.Saved ? $"Saved tuning preset '{_presetName.Text.Trim()}'" : LiveTuning.LastPresetError;
        if (result == LiveTuning.PresetSaveResult.Saved) RefreshPresetLists();
    }

    void RebuildRows()
    {
        foreach (var c in _rowsHost.GetChildren()) c.QueueFree();
        _rows.Clear();
        bool only = _onlyChanged != null && _onlyChanged.ButtonPressed;
        string lastCat = null;
        foreach (var e in LiveTuning.All)
        {
            if (_selectedTags.Count == 0 || !_selectedTags.Contains(e.Category)) continue;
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
        var shell = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        shell.AddThemeStyleboxOverride("panel", _rowBlue);
        _rowsHost.AddChild(shell);
        var col = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        col.AddThemeConstantOverride("separation", 2);
        shell.AddChild(col);
        var title = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        col.AddChild(title);
        var tag = string.IsNullOrEmpty(e.WorldWing) ? "" : $"  [in world: {e.WorldWing}]";
        var name = new Label
        {
            Text = e.Label + tag,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        name.AddThemeFontSizeOverride("font_size", 13);
        name.Modulate = ColBlue;
        title.AddChild(name);
        var reset = new Button { Text = "Reset" };
        title.AddChild(reset);

        var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddThemeConstantOverride("separation", 6);
        col.AddChild(row);
        var slider = new HSlider
        {
            MinValue = e.Min, MaxValue = e.Max, Step = e.Step,
            CustomMinimumSize = new Vector2(80, 0),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            Value = LiveTuning.Get(e.Key)
        };
        row.AddChild(slider);

        var spin = new SpinBox
        {
            MinValue = e.Min, MaxValue = e.Max, Step = e.Step,
            CustomMinimumSize = new Vector2(78, 0),
            Value = LiveTuning.Get(e.Key),
            AllowGreater = false, AllowLesser = false
        };
        row.AddChild(spin);

        var unit = new Label { Text = string.IsNullOrEmpty(e.Unit) ? "" : e.Unit, CustomMinimumSize = new Vector2(28, 0) };
        unit.Modulate = new Color(0.6f, 0.6f, 0.65f);
        row.AddChild(unit);

        var def = new Label { Text = $"def {Fmt(e.Default)}", CustomMinimumSize = new Vector2(64, 0) };
        def.Modulate = new Color(0.55f, 0.55f, 0.6f);
        row.AddChild(def);

        var note = new LineEdit { PlaceholderText = "note", CustomMinimumSize = new Vector2(72, 0), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Text = LiveTuning.Comment(e.Key) };
        row.AddChild(note);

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
