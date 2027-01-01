using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.UI;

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
    Button _saveBtn, _exportBtn, _resetAllBtn, _abBtn, _capABtn, _capBBtn, _closeBtn, _logBtn;
    Button _saveTagBtn, _saveTuningBtn, _allBtn, _clearBtn, _powersBtn;
    ScrollContainer _scroll;
    enum PadZone { Header, List }
    enum CellKind { Slider, Number, Note, Reset }
    PadZone _zone = PadZone.Header;
    CellKind _cell;
    bool _engaged;
    bool _applying;
    int _headerIndex, _rowIndex;
    readonly List<string> _chipOrder = new();
    readonly List<string> _groupLabels = new();
    readonly List<Control> _header = new();
    readonly List<string> _rowOrder = new();
    bool _l1Down, _l1Chord, _squareDown, _r1Down;
    readonly Remiris.UI.MenuNav.Repeat _padRepeat = new();   // menus overhaul 12/11: D-pad / stick tap = one step, hold = repeat
    bool _xHeld, _yHeld;
    float _xWait, _xGap, _yWait, _yGap;
    // PROTOTYPE stick feel. A tap steps once. Holding the value axis repeats, then speeds up.
    const float StickDead = 0.55f;
    const float ValueHold = 0.28f;
    const float ValueGap = 0.12f;
    const float ValueGapMin = 0.04f;
    VBoxContainer _tagHost;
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
        public PanelContainer SliderCell, NumberCell, NoteCell, ResetCell;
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
        PollPad((float)delta);
    }

    public override void _Input(InputEvent e)
    {
        if (!IsOpen || e == null || PopupOpen()) return;
        if (_engaged && _cell == CellKind.Note)
        {
            if (IsBack(e) || e.IsActionPressed("ui_accept") || PadMap.IsMenuConfirm(e))
            {
                Disengage();
                GetViewport().SetInputAsHandled();
            }
            return;
        }
        if (_engaged && _zone == PadZone.List)
        {
            if (_cell == CellKind.Slider)
            {
                if (e.IsActionPressed("ui_left")) { StepFocusedRow(-1); GetViewport().SetInputAsHandled(); return; }
                if (e.IsActionPressed("ui_right")) { StepFocusedRow(1); GetViewport().SetInputAsHandled(); return; }
                if (e.IsActionPressed("ui_up") || e.IsActionPressed("ui_down")) { GetViewport().SetInputAsHandled(); return; }
            }
            else if (_cell == CellKind.Number)
            {
                if (e.IsActionPressed("ui_up")) { StepFocusedRow(1); GetViewport().SetInputAsHandled(); return; }
                if (e.IsActionPressed("ui_down")) { StepFocusedRow(-1); GetViewport().SetInputAsHandled(); return; }
                if (e.IsActionPressed("ui_left") || e.IsActionPressed("ui_right")) { GetViewport().SetInputAsHandled(); return; }
            }
            if (e.IsActionPressed("ui_accept") || PadMap.IsMenuConfirm(e))
            {
                Disengage();
                GetViewport().SetInputAsHandled();
            }
            return;
        }
        if (e.IsActionPressed("ui_accept") || PadMap.IsMenuConfirm(e))
        {
            if (_zone == PadZone.List)
            {
                Engage();
                GetViewport().SetInputAsHandled();
            }
            return;
        }
        Remiris.UI.MenuNav.Feed(e);
        bool padDir = Remiris.UI.MenuNav.IsPadDirEvent(e) && (e.IsActionPressed("ui_up") || e.IsActionPressed("ui_down") || e.IsActionPressed("ui_left") || e.IsActionPressed("ui_right"));
        if (padDir) { GetViewport().SetInputAsHandled(); return; }   // 12/11: read in PollPad with tap / hold repeat
        if (e.IsActionPressed("ui_up")) { MoveFocus(0, -1); GetViewport().SetInputAsHandled(); return; }
        if (e.IsActionPressed("ui_down")) { MoveFocus(0, 1); GetViewport().SetInputAsHandled(); return; }
        if (Typing()) return;
        if (e.IsActionPressed("ui_left")) { MoveFocus(-1, 0); GetViewport().SetInputAsHandled(); }
        else if (e.IsActionPressed("ui_right")) { MoveFocus(1, 0); GetViewport().SetInputAsHandled(); }
    }

    static bool IsBack(InputEvent e) =>
        PadMap.IsMenuBack(e) || e.IsActionPressed("ui_cancel") || e.IsActionPressed(InputActions.ReleaseMouse);

    /// <summary>Circle, B, or Esc. A popup closes first, then an engaged cell, and only then the panel.</summary>
    public bool HandleBack()
    {
        if (!IsOpen) return false;
        if (CloseFrontPopup()) return true;
        return Disengage();
    }

    void OnTuningChangedDetailed(string key, float oldV, float newV, string source)
    {
        if (_syncing || !IsOpen) return;
        RefreshValues();
    }

    public void Open() => OpenFiltered("");

    void RefreshLogButton()
    {
        if (_logBtn == null) return;
        bool on = Remiris.Debugging.SessionLog.Enabled;
        _logBtn.Text = on ? "Session log: on" : "Session log: off";
        _logBtn.Modulate = on ? ColAmber : Colors.White;
    }

    void ToggleSessionLog()
    {
        bool on = !Remiris.Debugging.SessionLog.Enabled;
        Remiris.Debugging.SessionLog.SetEnabled(on, persist: true);
        RefreshLogButton();
        if (_status != null)
            _status.Text = on ? "Session log on. A LOG mark stays on screen. Open logs shows the folder." : "Session log off.";
    }

    /// <summary>v6.2.6: open (or refocus) on the Powers tab — Shared/Ranges/elements/Syncs only.</summary>
    public void OpenPowers()
    {
        if (_root == null) return;
        ShowPanel();
        _powersMode = true;
        _filterCat = "";
        SelectOnly(LiveTuning.PowerCategories);
        _status.Text = TagStatus();
        BeginPadFocus();
    }

    public void OpenFiltered(string wingOrCategory)
    {
        if (_root == null) return;
        ShowPanel();
        RefreshLogButton();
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
        BeginPadFocus();
    }

    void ShowPanel()
    {
        LiveTuning.EnsurePresetFolders();
        var (tuning, tags) = ("", (List<string>)null);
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

    /// <summary>Scroll a tuning row to the top of the list. Screenshots use this.</summary>
    public void RevealRow(string key)
    {
        if (_scroll == null || !_rows.TryGetValue(key, out var ui) || ui.Shell == null) return;
        _scroll.ScrollVertical = Mathf.Max(0, (int)ui.Shell.Position.Y - 8);
    }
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
        PaintHeaderChrome();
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
        _chipOrder.Clear();
        _groupLabels.Clear();
        var cats = LiveTuning.Categories.ToList();
        foreach (var kind in TagGroups.Order)
        {
            var names = TagGroups.InGroup(kind, cats).ToList();
            if (names.Count == 0) continue;
            var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            row.AddThemeConstantOverride("separation", 6);
            var label = new Label { Text = TagGroups.Label(kind), CustomMinimumSize = new Vector2(92, 0), VerticalAlignment = VerticalAlignment.Center };
            label.Modulate = ColGold;
            label.AddThemeFontSizeOverride("font_size", 13);
            row.AddChild(label);
            _groupLabels.Add(TagGroups.Label(kind));
            var flow = new HFlowContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            flow.AddThemeConstantOverride("h_separation", 6);
            flow.AddThemeConstantOverride("v_separation", 4);
            row.AddChild(flow);
            foreach (var cat in names)
            {
                var name = cat;
                var b = Btn(flow, name, () => { });
                b.ToggleMode = true;
                b.Toggled += on => { if (!_syncing) ToggleTag(name, on); };
                _tagButtons[name] = b;
                _chipOrder.Add(name);
            }
            _tagHost.AddChild(row);
        }
        SyncTagButtons();
        CollectHeader();
        if (IsOpen && _zone == PadZone.Header) ApplyFocus();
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

    void BeginPadFocus()
    {
        _zone = PadZone.Header;
        _headerIndex = 0;
        _xHeld = _yHeld = false;
        _engaged = false;
        _cell = CellKind.Slider;
        _l1Down = Input.IsJoyButtonPressed(0, JoyButton.LeftShoulder);
        _l1Chord = _l1Down;
        _squareDown = Input.IsJoyButtonPressed(0, PadMap.TuningRowReset);
        CollectHeader();
        ApplyFocus();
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
        _xHeld = _yHeld = _l1Down = _squareDown = false;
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
        var panelTex = EngineCalls.Load<Texture2D>(PlateDir + "f2_panel_9slice_32px_margin.png");
        var sb = new StyleBoxTexture
        {
            Texture = panelTex,
            TextureMarginLeft = 32,
            TextureMarginRight = 32,
            TextureMarginTop = 32,
            TextureMarginBottom = 32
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
        _saveBtn = Btn(bar, "Save", () => DoSave());
        _exportBtn = Btn(bar, "Export changes", () => DoExport());
        _resetAllBtn = Btn(bar, "Reset all", () => { LiveTuning.ResetToDefaults("menu"); RefreshValues(); });
        _onlyChanged = new CheckButton { Text = "Show only changed" };
        _onlyChanged.Toggled += on => { RebuildRows(); };
        bar.AddChild(_onlyChanged);
        _abBtn = Btn(bar, "A/B toggle", () => { LiveTuning.ToggleAb(); RefreshValues(); _status.Text = $"A/B → {(LiveTuning.AbOnB ? "B" : "A")}"; });
        _abBtn.TooltipText = "Switch the live values to the other captured set. The first use stores the current values as A, then as B, and does not switch yet. Both sets stay in this session only and are not written to a file.";
        _capABtn = Btn(bar, "Capture A", () => { LiveTuning.CaptureAb(false); _status.Text = "Captured A"; });
        _capABtn.TooltipText = "Store every current tuning value as A. Does not change the live values and does not write a file.";
        _capBBtn = Btn(bar, "Capture B", () => { LiveTuning.CaptureAb(true); _status.Text = "Captured B"; });
        _capBBtn.TooltipText = "Store every current tuning value as B. Does not change the live values and does not write a file.";
        _closeBtn = Btn(bar, "Close", Close);
        _logBtn = Btn(bar, "Session log: off", ToggleSessionLog);
        _logBtn.TooltipText = "Write a JSONL file for this playtest. Stays on across launches until you turn it off. Off by default, and it does nothing while off.";
        var logs = Btn(bar, "Open logs", () => Remiris.Debugging.SessionLog.RevealFolder());
        logs.TooltipText = "Show the folder that holds session_*.jsonl.";
        var seedBox = new LineEdit { CustomMinimumSize = new Vector2(150, 0), PlaceholderText = "playthrough seed" };
        bar.AddChild(seedBox);
        var seedBtn = Btn(bar, "Apply seed", () =>
        {
            if (!Remiris.Core.PlaythroughSeed.TrySetMaster(seedBox.Text, "f3"))
            {
                if (_status != null) _status.Text = "Seed needs 1 to 16 hex digits";
                return;
            }
            if (_status != null) _status.Text = "Seed " + Remiris.Core.PlaythroughSeed.Hex;
        });
        seedBtn.TooltipText = "Re-pick the four authored ids from this hex seed. Saved games keep the picks they were written with.";
        RefreshLogButton();

        var tagBar = new HFlowContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        tagBar.AddThemeConstantOverride("h_separation", 6);
        tagBar.AddThemeConstantOverride("v_separation", 4);
        outer.AddChild(tagBar);
        tagBar.AddChild(new Label { Text = "Tag group" });
        _tagName = new LineEdit { CustomMinimumSize = new Vector2(120, 0), PlaceholderText = "name", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        tagBar.AddChild(_tagName);
        _saveTagBtn = Btn(tagBar, "Save as New Preset", SaveTagGroup);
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
        _saveTuningBtn = Btn(presetBar, "Save as New Preset", SaveTuningPreset);
        _tuningList = new OptionButton { CustomMinimumSize = new Vector2(140, 0), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _tuningList.ItemSelected += i => { if (_syncing || i <= 0) return; LoadTuningFromList(_tuningList.GetItemText((int)i)); };
        presetBar.AddChild(_tuningList);

        var tabs = new HBoxContainer(); tabs.AddThemeConstantOverride("separation", 6);
        outer.AddChild(tabs);
        _allBtn = _allTags = Btn(tabs, "All", () => { _powersMode = false; SelectAllTags(); _status.Text = TagStatus(); });
        _clearBtn = Btn(tabs, "Clear all tags", () => ClearAllTags());
        _powersBtn = Btn(tabs, "Powers", () => OpenPowers());
        var tagScroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(0, 156),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        outer.AddChild(tagScroll);
        _tagHost = new VBoxContainer { Name = "CatBar", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _tagHost.AddThemeConstantOverride("separation", 4);
        tagScroll.AddChild(_tagHost);
        RebuildTagStrip();

        _scroll = new ScrollContainer
        {
            Name = "RowScroll",
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            FollowFocus = true,
        };
        outer.AddChild(_scroll);
        _rowsHost = new VBoxContainer(); _rowsHost.AddThemeConstantOverride("separation", 4);
        _rowsHost.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _scroll.AddChild(_rowsHost);

        _status = new Label { Text = "" };
        _status.AddThemeFontSizeOverride("font_size", 13);
        _status.Modulate = ColBlue;
        outer.AddChild(_status);
        CollectHeader();
    }

    static StyleBoxTexture RowStyle(string file)
    {
        var tex = EngineCalls.Load<Texture2D>(PlateDir + file);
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
        _rowOrder.Clear();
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
        if (_rowIndex >= _rowOrder.Count) _rowIndex = Math.Max(0, _rowOrder.Count - 1);
        RefreshValues();
        if (IsOpen && _zone == PadZone.List) ApplyFocus();
    }

    void AddRow(LiveTuning.Entry e)
    {
        var shell = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, FocusMode = Control.FocusModeEnum.All, MouseFilter = Control.MouseFilterEnum.Stop };
        shell.AddThemeStyleboxOverride("panel", _rowBlue);
        shell.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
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
        var def = new Label { Text = $"def {Fmt(e.Default)}", CustomMinimumSize = new Vector2(64, 0) };
        def.Modulate = new Color(0.55f, 0.55f, 0.6f);
        title.AddChild(def);

        var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddThemeConstantOverride("separation", 6);
        col.AddChild(row);
        var slider = new HSlider
        {
            MinValue = e.Min,
            MaxValue = e.Max,
            Step = e.Step,
            CustomMinimumSize = new Vector2(80, 0),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            Value = LiveTuning.Get(e.Key)
        };
        var sliderCell = CellBox(slider, true);
        row.AddChild(sliderCell);

        var spin = new SpinBox
        {
            MinValue = e.Min,
            MaxValue = e.Max,
            Step = e.Step,
            CustomMinimumSize = new Vector2(78, 0),
            Value = LiveTuning.Get(e.Key),
            AllowGreater = false,
            AllowLesser = false
        };
        var numberCell = CellBox(spin, false);
        row.AddChild(numberCell);

        var unit = new Label { Text = string.IsNullOrEmpty(e.Unit) ? "" : e.Unit, CustomMinimumSize = new Vector2(28, 0) };
        unit.Modulate = new Color(0.6f, 0.6f, 0.65f);
        row.AddChild(unit);

        var note = new LineEdit { PlaceholderText = "note", CustomMinimumSize = new Vector2(72, 0), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Text = LiveTuning.Comment(e.Key) };
        var noteCell = CellBox(note, true);
        row.AddChild(noteCell);
        var reset = new Button { Text = "Reset" };
        var resetCell = CellBox(reset, false);
        row.AddChild(resetCell);

        var ui = new RowUi
        {
            Key = e.Key,
            Shell = shell,
            Row = row,
            Slider = slider,
            Spin = spin,
            DefaultLbl = def,
            Note = note,
            Reset = reset,
            NameLbl = name,
            SliderCell = sliderCell,
            NumberCell = numberCell,
            NoteCell = noteCell,
            ResetCell = resetCell,
        };
        _rows[e.Key] = ui;
        _rowOrder.Add(e.Key);
        void Point(CellKind cell, bool engageNote = false)
        {
            if (_applying) return;
            int i = _rowOrder.IndexOf(e.Key);
            if (i < 0) return;
            _zone = PadZone.List;
            _rowIndex = i;
            _cell = cell;
            if (engageNote) _engaged = true;
            PaintRows();
            PaintHeaderChrome();
            RevealFocused();
        }
        slider.FocusEntered += () => Point(CellKind.Slider);
        spin.FocusEntered += () => Point(CellKind.Number);
        reset.FocusEntered += () => Point(CellKind.Reset);
        note.FocusEntered += () => Point(CellKind.Note, true);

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
        bool focus = _zone == PadZone.List && _rowOrder.Count > 0 && _rowIndex >= 0 && _rowIndex < _rowOrder.Count && ui.Key == _rowOrder[_rowIndex];
        ui.NameLbl.Modulate = focus ? ColGold : ch ? ColAmber : ColBlue;
        if (ui.Shell != null) ui.Shell.AddThemeStyleboxOverride("panel", ch ? _rowAmber : _rowBlue);
        if (ui.Slider != null)
        {
            var grab = new StyleBoxFlat { BgColor = ch ? ColAmber : ColBlue };
            grab.SetCornerRadiusAll(3); grab.SetContentMarginAll(2);
            ui.Slider.AddThemeStyleboxOverride("grabber_area", grab);
            ui.Slider.AddThemeStyleboxOverride("grabber_area_highlight", grab);
        }
        bool here = _zone == PadZone.List && _rowOrder.Count > 0 && ui.Key == _rowOrder[Mathf.Clamp(_rowIndex, 0, _rowOrder.Count - 1)];
        PaintCell(ui.SliderCell, here && _cell == CellKind.Slider);
        PaintCell(ui.NumberCell, here && _cell == CellKind.Number);
        PaintCell(ui.NoteCell, here && _cell == CellKind.Note);
        PaintCell(ui.ResetCell, here && _cell == CellKind.Reset);
    }

    static PanelContainer CellBox(Control inner, bool expand)
    {
        var box = new PanelContainer
        {
            MouseFilter = Control.MouseFilterEnum.Stop,
            SizeFlagsHorizontal = expand ? Control.SizeFlags.ExpandFill : Control.SizeFlags.ShrinkBegin,
        };
        box.AddChild(inner);
        return box;
    }

    void PaintCell(PanelContainer box, bool selected)
    {
        if (box == null) return;
        bool engaged = selected && _engaged;
        var style = new StyleBoxFlat
        {
            BgColor = engaged ? new Color(0.62f, 0.38f, 0.04f, 0.98f) : selected ? new Color(0.28f, 0.18f, 0.04f, 0.92f) : new Color(0f, 0f, 0f, 0.15f),
            BorderColor = engaged || selected ? ColGold : new Color(0.25f, 0.4f, 0.5f, 0.45f),
        };
        style.SetBorderWidthAll(engaged ? 4 : selected ? 2 : 1);
        style.SetContentMarginAll(3);
        box.AddThemeStyleboxOverride("panel", style);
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

    public bool PadInHeader => IsOpen && _zone == PadZone.Header;
    public bool PadInList => IsOpen && _zone == PadZone.List;
    public int PadHeaderIndex => _headerIndex;
    public int PadHeaderCount => _header.Count;
    public int PadRowIndex => _rowIndex;
    public int PadRowCount => _rowOrder.Count;
    public string PadRowKey => PadInList && _rowOrder.Count > 0 ? _rowOrder[Mathf.Clamp(_rowIndex, 0, _rowOrder.Count - 1)] : "";
    public string PadCell => _cell.ToString();
    public bool PadEngaged => IsOpen && _engaged;
    public bool PadNoteEditing => PadEngaged && _cell == CellKind.Note && GetViewport()?.GuiGetFocusOwner() == (_rows.TryGetValue(PadRowKey, out var ui) ? ui.Note : null);
    public string PadNoteText => _rows.TryGetValue(PadRowKey, out var row) && row.Note != null ? row.Note.Text : "";
    public IReadOnlyList<string> TagGroupLabels => _groupLabels;
    public IReadOnlyList<string> TagChipOrder => _chipOrder;
    public int PadListScroll => _scroll?.ScrollVertical ?? 0;
    public string PadHeaderText
    {
        get
        {
            if (!PadInHeader || _header.Count == 0) return "";
            var c = _header[Mathf.Clamp(_headerIndex, 0, _header.Count - 1)];
            return c is Button b ? b.Text : c is CheckButton cb ? cb.Text : c?.Name.ToString() ?? "";
        }
    }
    public bool PadRowInView
    {
        get
        {
            if (!PadInList || _scroll == null || _rowOrder.Count == 0) return false;
            if (!_rows.TryGetValue(PadRowKey, out var ui) || ui.Shell == null) return false;
            float localTop = ui.Shell.Position.Y;
            float localH = ui.Shell.Size.Y;
            if (localH < 2f) return false;
            float viewH = _scroll.Size.Y;
            float s = _scroll.ScrollVertical;
            bool tracked = s <= localTop + localH + 2f && s + Mathf.Max(viewH, 0f) >= localTop - 2f;
            if (viewH < 8f) return tracked;
            var view = _scroll.GetGlobalRect();
            var row = ui.Shell.GetGlobalRect();
            float overlap = Mathf.Min(row.End.Y, view.End.Y) - Mathf.Max(row.Position.Y, view.Position.Y);
            return tracked && overlap >= Mathf.Min(row.Size.Y, viewH) * 0.45f;
        }
    }

    bool Typing() => GetViewport()?.GuiGetFocusOwner() is LineEdit;
    bool PopupOpen()
    {
        foreach (var node in FindChildren("*", "OptionButton", true, false))
        {
            if (node is OptionButton ob && ob.GetPopup()?.Visible == true) return true;
        }
        return false;
    }

    void CollectHeader()
    {
        if (_saveBtn == null) return;
        _header.Clear();
        void Add(Control c)
        {
            if (c == null || !GodotObject.IsInstanceValid(c)) return;
            _header.Add(c);
            if (c.HasMeta("pad_watch")) return;
            c.SetMeta("pad_watch", true);
            c.FocusEntered += () =>
            {
                int i = _header.IndexOf(c);
                if (i < 0) return;
                _zone = PadZone.Header;
                _headerIndex = i;
                PaintHeaderChrome();
                PaintRows();
            };
        }
        Add(_saveBtn); Add(_exportBtn); Add(_resetAllBtn); Add(_onlyChanged);
        Add(_abBtn); Add(_capABtn); Add(_capBBtn); Add(_closeBtn);
        Add(_tagName); Add(_saveTagBtn); Add(_tagList);
        Add(_presetName); Add(_saveTuningBtn); Add(_tuningList);
        Add(_allBtn); Add(_clearBtn); Add(_powersBtn);
        foreach (var cat in _chipOrder)
            if (_tagButtons.TryGetValue(cat, out var b)) Add(b);
        if (_header.Count == 0) _headerIndex = 0;
        else if (_headerIndex >= _header.Count) _headerIndex = _header.Count - 1;
        if (IsOpen) PaintHeaderChrome();
    }

    void PollPad(float d)
    {
        bool l1 = Input.IsJoyButtonPressed(0, JoyButton.LeftShoulder);
        bool chord = Input.IsJoyButtonPressed(0, JoyButton.RightShoulder) || Input.IsJoyButtonPressed(0, JoyButton.RightStick);
        if (l1 && !_l1Down) _l1Chord = chord;
        if (l1 && chord) _l1Chord = true;
        if (!l1 && _l1Down && !_l1Chord) ToggleZone();
        _l1Down = l1;

        // menus overhaul 12/11 (Oriid: "rewire F2 and F3 for controller, D-pad skips and cycles"): the D-pad and left stick move
        // with tap / hold repeat and wrap round; R1 alone skips a page of rows down (with L1 held it stays the close chord)
        if (!_engaged)
        {
            var step = _padRepeat.Tick(Remiris.UI.MenuNav.PadDir(), d);
            if (step != Vector2I.Zero) MoveFocus(step.X, step.Y);
        }
        else _padRepeat.Reset();
        bool r1 = Input.IsJoyButtonPressed(0, JoyButton.RightShoulder);
        if (r1 && !_r1Down && !l1 && !_engaged && _zone == PadZone.List && _rowOrder.Count > 0) SkipRows(SkipPage);
        _r1Down = r1;
        bool square = Input.IsJoyButtonPressed(0, PadMap.TuningRowReset);
        if (square && !_squareDown && _zone == PadZone.List && !(_engaged && _cell == CellKind.Note)) ResetFocusedRow();
        _squareDown = square;

        float x = Input.GetJoyAxis(0, JoyAxis.RightX);
        float y = Input.GetJoyAxis(0, JoyAxis.RightY);
        if (!_engaged || _zone != PadZone.List)
        {
            _xHeld = _yHeld = false;
            MenuScroll.Tick(_scroll, y, d);
            return;
        }
        if (_cell == CellKind.Slider)
        {
            _yHeld = false;
            TickAxis(Mathf.Abs(x) > StickDead, x, ref _xHeld, ref _xWait, ref _xGap, d, true);
        }
        else if (_cell == CellKind.Number)
        {
            _xHeld = false;
            float up = -y;
            TickAxis(Mathf.Abs(y) > StickDead, up, ref _yHeld, ref _yWait, ref _yGap, d, false);
        }
        else _xHeld = _yHeld = false;
    }

    void TickAxis(bool on, float v, ref bool held, ref float wait, ref float gap, float d, bool horizontal)
    {
        if (!on) { held = false; return; }
        int dir = v > 0f ? 1 : -1;
        if (!held)
        {
            held = true;
            StepFocusedRow(dir);
            wait = ValueHold;
            gap = ValueGap;
            return;
        }
        wait -= d;
        if (wait > 0f) return;
        StepFocusedRow(dir);
        if (horizontal) gap = Mathf.Max(ValueGapMin, gap * 0.75f);
        wait = gap;
    }

    void ToggleZone()
    {
        if (_zone == PadZone.Header) EnterList(0);
        else EnterHeader(_headerIndex);
    }

    void EnterHeader(int index)
    {
        if (_header.Count == 0) return;
        _zone = PadZone.Header;
        _engaged = false;
        _headerIndex = Mathf.Clamp(index, 0, _header.Count - 1);
        ApplyFocus();
    }

    void EnterList(int index)
    {
        if (_rowOrder.Count == 0)
        {
            _status.Text = "No rows in this tag. Pick a tag in the header.";
            return;
        }
        _zone = PadZone.List;
        _rowIndex = Mathf.Clamp(index, 0, _rowOrder.Count - 1);
        _cell = CellKind.Slider;
        _engaged = false;
        ApplyFocus();
    }

    void MoveFocus(int dCol, int dRow)
    {
        if (_engaged) return;
        if (_zone == PadZone.Header)
        {
            if (dRow != 0) HeaderStep(dRow);
            else if (dCol != 0) HeaderStep(dCol);
            return;
        }
        if (dCol != 0)
        {
            int n = Mathf.PosMod((int)_cell + dCol, (int)CellKind.Reset + 1);   // 12/11: cycles round the row's cells
            _cell = (CellKind)n;
            ApplyFocus();
        }
        if (dRow != 0) HeaderOrRow(dRow);
    }

    /// <summary>R1 in the list: jump this many rows (wraps to the top from the end).</summary>
    public const int SkipPage = 8;
    public void SkipRows(int n)
    {
        if (_rowOrder.Count == 0) return;
        _rowIndex = _rowIndex >= _rowOrder.Count - 1 ? 0 : Math.Min(_rowOrder.Count - 1, _rowIndex + n);
        ApplyFocus();
    }

    void HeaderStep(int dir)
    {
        if (_header.Count == 0) { EnterList(0); return; }
        if (dir > 0 && _headerIndex >= _header.Count - 1) { EnterList(0); return; }
        if (dir < 0 && _headerIndex <= 0) { _headerIndex = _header.Count - 1; ApplyFocus(); return; }   // 12/11: cycles
        _headerIndex += dir;
        ApplyFocus();
    }

    void HeaderOrRow(int dir)
    {
        if (_zone == PadZone.Header)
        {
            if (_header.Count == 0) { EnterList(0); return; }
            if (dir > 0 && _headerIndex >= _header.Count - 1) { EnterList(0); return; }
            if (dir < 0 && _headerIndex <= 0) return;
            _headerIndex += dir;
            ApplyFocus();
            return;
        }
        if (_rowOrder.Count == 0) { EnterHeader(Mathf.Max(0, _header.Count - 1)); return; }
        if (dir < 0 && _rowIndex <= 0) { EnterHeader(Mathf.Max(0, _header.Count - 1)); return; }
        if (dir > 0 && _rowIndex >= _rowOrder.Count - 1) { EnterHeader(0); return; }   // 12/11: off the bottom cycles to the top
        _rowIndex += dir;
        ApplyFocus();
    }

    void Engage()
    {
        if (_zone != PadZone.List || _rowOrder.Count == 0) return;
        if (_cell == CellKind.Reset)
        {
            ResetFocusedRow();
            return;
        }
        _engaged = true;
        if (_cell == CellKind.Note && _rows.TryGetValue(PadRowKey, out var ui) && ui.Note != null)
        {
            _applying = true;
            ui.Note.GrabFocus();
            ui.Note.CaretColumn = ui.Note.Text.Length;
            _applying = false;
        }
        PaintRows();
        _status.Text = _cell switch
        {
            CellKind.Slider => "Slider. Right stick or D-pad left and right change it. Back leaves it.",
            CellKind.Number => "Number. Right stick or D-pad up and down change it. Back leaves it.",
            _ => "Note. Type, then Back or Cross leaves the cursor.",
        };
    }

    bool Disengage()
    {
        if (!_engaged) return false;
        _engaged = false;
        _xHeld = _yHeld = false;
        if (_rows.TryGetValue(PadRowKey, out var ui) && ui.Note != null && GetViewport()?.GuiGetFocusOwner() == ui.Note)
            ui.Note.ReleaseFocus();
        PaintRows();
        return true;
    }

    void StepFocusedRow(int dir)
    {
        if (_rowOrder.Count == 0) return;
        string key = _rowOrder[_rowIndex];
        if (!LiveTuning.Has(key) || !_rows.TryGetValue(key, out var ui)) return;
        var e = LiveTuning.Meta(key);
        float cur = LiveTuning.Get(key);
        float next = Mathf.Clamp(cur + dir * e.Step, e.Min, e.Max);
        if (Mathf.IsEqualApprox(next, cur)) return;
        LiveTuning.Set(key, next, "menu", ui.Note?.Text);
    }

    void ResetFocusedRow()
    {
        if (_rowOrder.Count == 0) return;
        string key = _rowOrder[_rowIndex];
        if (!LiveTuning.Has(key)) return;
        if (_rows.TryGetValue(key, out var ui) && ui.Note != null) ui.Note.Text = "";
        LiveTuning.Reset(key, "menu");
        RefreshValues();
        _status.Text = $"{key} reset";
    }

    void ApplyFocus()
    {
        if (!IsOpen) return;
        if (_zone == PadZone.Header)
        {
            if (_header.Count == 0) return;
            _headerIndex = Mathf.Clamp(_headerIndex, 0, _header.Count - 1);
            var c = _header[_headerIndex];
            if (GodotObject.IsInstanceValid(c)) c.GrabFocus();
        }
        else if (_rowOrder.Count > 0 && _rows.TryGetValue(_rowOrder[_rowIndex], out var ui) && ui.Shell != null)
            ui.Shell.GrabFocus();
        PaintHeaderChrome();
        PaintRows();
        Callable.From(RevealFocused).CallDeferred();
    }

    void PaintRows()
    {
        foreach (var ui in _rows.Values) PaintChanged(ui);
    }

    void RevealFocused()
    {
        if (!IsOpen || _zone != PadZone.List || _scroll == null || _rowOrder.Count == 0) return;
        if (!_rows.TryGetValue(_rowOrder[_rowIndex], out var ui) || ui.Shell == null) return;
        if (ui.Shell.Size.Y < 1f || _scroll.Size.Y < 1f) return;
        _scroll.EnsureControlVisible(ui.Shell);
    }

    void PaintHeaderChrome()
    {
        for (int i = 0; i < _header.Count; i++)
        {
            var c = _header[i];
            if (!GodotObject.IsInstanceValid(c)) continue;
            bool on = IsOpen && _zone == PadZone.Header && i == _headerIndex;
            if (c is Button b && _tagButtons.ContainsValue(b))
            {
                if (!on)
                {
                    string cat = _tagButtons.FirstOrDefault(kv => kv.Value == b).Key;
                    PaintTag(b, _selectedTags.Contains(cat));
                    continue;
                }
            }
            if (c is BaseButton btn)
            {
                var box = new StyleBoxFlat
                {
                    BgColor = on ? new Color(0.45f, 0.28f, 0.04f, 0.96f) : new Color(0.05f, 0.12f, 0.18f, 0.7f),
                    BorderColor = on ? ColGold : ColBlue,
                };
                box.SetBorderWidthAll(on ? 3 : 1);
                box.SetContentMarginAll(6);
                btn.AddThemeStyleboxOverride("normal", box);
                btn.AddThemeStyleboxOverride("hover", box);
                btn.AddThemeStyleboxOverride("pressed", box);
                btn.AddThemeStyleboxOverride("focus", box);
                btn.AddThemeColorOverride("font_color", on ? ColGold : ColBlue);
                btn.AddThemeColorOverride("font_focus_color", ColGold);
            }
            else c.Modulate = on ? new Color(1f, 0.86f, 0.4f) : Colors.White;
        }
    }
}
