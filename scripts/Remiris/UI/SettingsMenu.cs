using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Player;

namespace Remiris.UI;

/// <summary>
/// v5.6 Settings (Framer's settings UI v1): tabs CONTROLS / CAMERA / AUDIO / DISPLAY / SAVES. Opens from the title screen,
/// the pause menu, F4, or the F2 menu. Every change applies at once and saves to user://settings.cfg (GameOptions +
/// GameSettings) - key bindings to user://bindings.cfg.
///   CONTROLS  gameplay options (sprint / Embodiment / hand / difficulty / noise ring) + the rebind list
///   CAMERA    FOV 60-90 (72), mouse sensitivity, stick sensitivity, invert Y (mouse), invert Y (controller)
///   AUDIO     master / music / effects / ambience &amp; crowd
///   DISPLAY   window mode, resolution (only when windowed), V-Sync, brightness
///   SAVES     checkpoint auto save on/off, open the save slots
/// Q / E or LB / RB switch tab; Esc / Circle / B (or Start) goes back. Cross / A confirms.
/// </summary>
public partial class SettingsMenu : CanvasLayer
{
    public static readonly string[] TabNames = { "CONTROLS", "CAMERA", "AUDIO", "DISPLAY", "SAVES", "DEBUG" };
    public const string PadHint = "Q / E or LB / RB switch tab  ·  Cross / A confirms, Circle / B / Esc back  ·  display changes preview until you confirm";
    Control _root;
    Label _help;
    readonly Dictionary<string, Button[]> _rows = new();
    readonly List<Button> _tabs = new();
    readonly List<Control> _pages = new();
    public bool IsOpen => _root != null && _root.Visible;
    public IReadOnlyDictionary<string, Button[]> Rows => _rows;
    public Button CloseButton { get; private set; }
    public int TabIndex { get; private set; }
    public string Tab => TabNames[TabIndex];
    public readonly Dictionary<string, Control> Widgets = new();   // id -> slider / toggle / selector (tests)
    public readonly Dictionary<string, Button> RebindButtons = new();
    public Control ResolutionRow { get; private set; }
    public Control DisplayConfirmRow { get; private set; }
    public Button KeepDisplay { get; private set; }
    public Button RevertDisplay { get; private set; }
    public Label DisplayCountdown { get; private set; }
    public string Rebinding { get; private set; }   // action waiting for a key / button
    /// <summary>Raised by SAVES > OPEN SAVE SLOTS (the title / pause menu opens the slot screen).</summary>
    public event System.Action OpenSaveSlots;
    public event System.Action Closed;

    public override void _Ready()
    {
        Layer = 40;
        ProcessMode = ProcessModeEnum.Always;
        _root = new Control { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        _root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_root);
        _root.AddChild(UiKit.Backdrop(true));
        var panel = UiKit.Panel(new Vector2(1240, 760));
        _root.AddChild(UiKit.Center(panel));
        var vb = new VBoxContainer(); vb.AddThemeConstantOverride("separation", 12);
        panel.AddChild(vb);
        vb.AddChild(UiKit.Text("SETTINGS", 40, UiKit.Gold, true, HorizontalAlignment.Center));
        var tabs = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; tabs.AddThemeConstantOverride("separation", 6);
        vb.AddChild(tabs);
        for (int i = 0; i < TabNames.Length; i++)
        {
            int k = i; var t = UiKit.Tab(TabNames[i]);
            t.Pressed += () => ShowTab(k);
            tabs.AddChild(t); _tabs.Add(t);
        }
        var body = new Control { CustomMinimumSize = new Vector2(1160, 470), SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        vb.AddChild(body);
        foreach (var name in TabNames)
        {
            var sc = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, Visible = false };
            sc.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            var list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; list.AddThemeConstantOverride("separation", 10);
            sc.AddChild(list);
            body.AddChild(sc); _pages.Add(sc);
        }
        BuildControls(Page(0)); BuildCamera(Page(1)); BuildAudio(Page(2)); BuildDisplay(Page(3)); BuildSaves(Page(4)); BuildDebug(Page(5));
        _help = UiKit.Text("", 18, UiKit.Muted); _help.AutowrapMode = TextServer.AutowrapMode.WordSmart; _help.CustomMinimumSize = new Vector2(1160, 46);
        vb.AddChild(_help);
        var foot = new HBoxContainer(); foot.AddThemeConstantOverride("separation", 20);
        vb.AddChild(foot);
        var hint = UiKit.Text(PadHint, 18, UiKit.GoldDim);
        hint.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; hint.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(hint);
        CloseButton = UiKit.MenuButton("BACK", new Vector2(220, 60), 22);
        CloseButton.Pressed += () => Toggle();
        foot.AddChild(CloseButton);
        GameSettings.Changed += Refresh;
        GameOptions.Changed += Refresh;
        ShowTab(0);
        Refresh();
    }

    public override void _ExitTree() { GameSettings.Changed -= Refresh; GameOptions.Changed -= Refresh; }

    VBoxContainer Page(int i) => (VBoxContainer)_pages[i].GetChild(0);

    HBoxContainer Row(VBoxContainer page, string label, string help, Control w)
    {
        var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 16);
        var l = UiKit.Text(label, 24, UiKit.Ink); l.CustomMinimumSize = new Vector2(400, 0); l.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(l); row.AddChild(w);
        w.FocusEntered += () => _help.Text = help;
        w.MouseEntered += () => _help.Text = help;
        page.AddChild(row);
        return row;
    }
    void Header(VBoxContainer page, string text) => page.AddChild(UiKit.Text(text, 20, UiKit.GoldDim, true));

    UiSlider Slider(VBoxContainer page, string id, string label, string help, float min, float max, float step, System.Func<float> get, System.Action<float> set, System.Func<float, string> fmt = null)
    {
        var s = UiSlider.Make(min, max, step, get(), fmt);
        s.Changed += v => GameOptions.Set(() => set(v));
        Row(page, label, help, s);
        Widgets[id] = s;
        return s;
    }
    UiToggle Toggle_(VBoxContainer page, string id, string label, string help, System.Func<bool> get, System.Action<bool> set)
    {
        var t = UiToggle.Make(get());
        t.Toggled_ += v => GameOptions.Set(() => set(v));
        Row(page, label, help, t);
        Widgets[id] = t;
        return t;
    }

    /// <summary>v5.6: Framer's settings mock v1.1 (Controls): mouse / controller sensitivity, invert Y (mouse / controller), the
    /// stealth note; then the gameplay options and the rebind list below.</summary>
    public Label ControlsNote { get; private set; }
    public Button StanceButton { get; private set; }
    public Button GlyphButton { get; private set; }
    public Label BindingNotice { get; private set; }
    static string StanceLabel() => StanceMode.Current == StanceMode.Mode.Combat ? "Stance: Combat" : "Stance: Normal";
    static string GlyphLabel() => "Glyphs: " + InputDevice.GlyphOverride;
    void BuildControls(VBoxContainer p)
    {
        Slider(p, "mouse_sens", "Mouse sensitivity", "Mouse look speed (x0.25 - x3). Separate from the controller.", GameOptions.SensMin, GameOptions.SensMax, 0.05f, () => GameOptions.MouseSens, v => GameOptions.MouseSens = v, v => $"{v:0.00}");
        Slider(p, "stick_sens", "Controller sensitivity", "Right-stick look speed (x0.25 - x3). Separate from the mouse.", GameOptions.SensMin, GameOptions.SensMax, 0.05f, () => GameOptions.StickSens, v => GameOptions.StickSens = v, v => $"{v:0.00}");
        Toggle_(p, "invert_mouse", "Invert Y (mouse)", "Mouse up looks down.", () => GameOptions.InvertYMouse, v => GameOptions.InvertYMouse = v);
        Toggle_(p, "invert_pad", "Invert Y (controller)", "Stick up looks down.", () => GameOptions.InvertYPad, v => GameOptions.InvertYPad = v);
        ControlsNote = UiKit.Text("Crouch (C, or double tap RB (R1)) is the quiet move. In combat, Left Ctrl / RB (R1): hold = block, tap = parry. Tap while charging = cancel.", 18, UiKit.Muted);
        p.AddChild(ControlsNote);
        StanceButton = UiKit.MenuButton(StanceLabel(), new Vector2(280, 50), 16);
        StanceButton.Pressed += () => { StanceMode.Toggle(); StanceButton.Text = StanceLabel(); };
        Row(p, "Stance", StanceMode.ProposedBinding + " Normal sheaths. Combat readies the melee prototype and does not swing.", StanceButton);
        GlyphButton = UiKit.MenuButton(GlyphLabel(), new Vector2(280, 50), 16);
        GlyphButton.Pressed += () =>
        {
            var next = InputDevice.GlyphOverride switch
            {
                InputDevice.GlyphChoice.Auto => InputDevice.GlyphChoice.PlayStation,
                InputDevice.GlyphChoice.PlayStation => InputDevice.GlyphChoice.Xbox,
                InputDevice.GlyphChoice.Xbox => InputDevice.GlyphChoice.Generic,
                _ => InputDevice.GlyphChoice.Auto,
            };
            InputDevice.SetGlyphOverride(next);
            GlyphButton.Text = GlyphLabel();
        };
        Row(p, "Button glyphs", "Auto follows the last intentional device. XInput is not treated as an Xbox pad. A manual choice only changes art.", GlyphButton);
        BindingNotice = UiKit.Text(InputBindings.Notice, 16, UiKit.Muted);
        p.AddChild(BindingNotice);
        Header(p, "GAMEPLAY");
        foreach (var d in GameSettings.Defs)
        {
            var hb = new HBoxContainer(); hb.AddThemeConstantOverride("separation", 8);
            var buttons = new Button[d.Options.Length];
            for (int i = 0; i < d.Options.Length; i++)
            {
                int idx = i; var def = d;
                var b = UiKit.MenuButton(d.Options[i], new Vector2(176, 50), 16);
                b.Pressed += () => { GameSettings.SetIndex(def.Id, idx); Refresh(); };
                b.FocusEntered += () => _help.Text = def.Help;
                b.MouseEntered += () => _help.Text = def.Help;
                hb.AddChild(b); buttons[i] = b;
            }
            _rows[d.Id] = buttons;
            var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 16);
            var l = UiKit.Text(d.Label, 24, UiKit.Ink); l.CustomMinimumSize = new Vector2(400, 0); l.VerticalAlignment = VerticalAlignment.Center;
            row.AddChild(l); row.AddChild(hb);
            p.AddChild(row);
        }
        Header(p, "KEY / BUTTON BINDINGS  (select, then press the new key or button; Esc cancels)");
        foreach (var a in InputBindings.Table)
        {
            var info = a;
            var b = UiKit.MenuButton(InputBindings.Describe(a.Action), new Vector2(560, 46), 15);
            b.ClipText = true;
            b.Pressed += () => BeginRebind(info.Action);
            Row(p, a.Display, $"{a.Display} - {a.Group}. Press to rebind (keyboard / mouse replaces the keyboard binding, a pad button the pad binding).", b);
            RebindButtons[a.Action] = b;
        }
        var reset = UiKit.MenuButton("RESET BINDINGS", new Vector2(300, 52), 18);
        reset.Pressed += () => { InputBindings.ResetToDefaults(); InputBindings.Save(); Refresh(); };
        Row(p, "", "Back to the default keys and buttons.", reset);
    }

    void BuildCamera(VBoxContainer p)
    {
        Slider(p, "fov", "Field of view", "Camera field of view in degrees (60-90, default 72).", GameOptions.FovMin, GameOptions.FovMax, 1f, () => GameOptions.Fov, v => GameOptions.Fov = v, v => $"{v:0}°");
        Slider(p, "shake_amount", "Camera shake", "Scales shake. F7 still turns it on and off. 100 is the current strength.", 0f, 1f, 0.05f, () => GameOptions.ShakeAmount, v => GameOptions.ShakeAmount = v, v => $"{v * 100f:0}");
        Toggle_(p, "head_bob", "Head bob", "A small step bob. Off by default.", () => GameOptions.HeadBob, v => GameOptions.HeadBob = v);
        Toggle_(p, "motion_blur", "Motion blur", "Off by default.", () => GameOptions.MotionBlur, v => GameOptions.MotionBlur = v);
        Toggle_(p, "reduce_flashes", "Reduce flashes", "Dims the white overload flash. Off by default.", () => GameOptions.ReduceFlashes, v => GameOptions.ReduceFlashes = v);
        Toggle_(p, "hold_block", "Hold to block", "On keeps today's hold. Off is reserved for a tap toggle.", () => GameOptions.HoldBlock, v => GameOptions.HoldBlock = v);
        Toggle_(p, "hold_wheels", "Hold to open wheels", "On keeps today's hold.", () => GameOptions.HoldWheels, v => GameOptions.HoldWheels = v);
        Toggle_(p, "subtitles", "Subtitles", "On by default, including Thrall and Warden lines.", () => GameOptions.Subtitles, v => GameOptions.Subtitles = v);
        Toggle_(p, "grab_assist", "Grab-escape assist", "A separate wider escape zone. Off on Harsh and on Easier until you turn it on.", () => GameOptions.GrabAssist, v => GameOptions.GrabAssist = v);
        p.AddChild(UiKit.Text(GameOptions.DifficultyLine, 16, UiKit.Muted));
    }

    void BuildAudio(VBoxContainer p)
    {
        string Pct(float v) => $"{v * 100f:0}";
        Slider(p, "vol_master", "Master", "Everything.", 0f, 1f, 0.05f, () => GameOptions.VolMaster, v => GameOptions.VolMaster = v, Pct);
        Slider(p, "vol_music", "Music", "Festival tune, chase and search stings (placeholder tones).", 0f, 1f, 0.05f, () => GameOptions.VolMusic, v => GameOptions.VolMusic = v, Pct);
        Slider(p, "vol_effects", "Effects", "Footsteps, hits, rocks, lamps, menus.", 0f, 1f, 0.05f, () => GameOptions.VolEffects, v => GameOptions.VolEffects = v, Pct);
        Slider(p, "vol_ambience", "Ambience & crowd", "Festival chatter and distant screams.", 0f, 1f, 0.05f, () => GameOptions.VolAmbience, v => GameOptions.VolAmbience = v, Pct);
    }

    void BuildDisplay(VBoxContainer p)
    {
        var wm = UiSelector.Make(GameOptions.WindowModes, GameOptions.WindowMode);
        wm.Changed += i => DisplayPreview.Begin(i, GameOptions.ResolutionAuto, GameOptions.Resolution);
        Row(p, "Window mode", "Windowed, borderless, or exclusive fullscreen. The change previews, then reverts unless you confirm.", wm); Widgets["window_mode"] = wm;
        var labels = Enumerable.Range(0, GameOptions.ResolutionChoiceCount).Select(GameOptions.ResolutionChoiceLabel).ToArray();
        var res = UiSelector.Make(labels, GameOptions.ResolutionChoice);
        res.Changed += i =>
        {
            bool auto = i <= 0;
            DisplayPreview.Begin(GameOptions.WindowMode, auto, auto ? GameOptions.Resolution : i - 1);
        };
        ResolutionRow = Row(p, "Resolution", "Auto uses the monitor the game is fullscreen on and follows it if you move the window. A listed size is used in every window mode; one the monitor cannot do falls back.", res); Widgets["resolution"] = res;
        var confirm = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; confirm.AddThemeConstantOverride("separation", 12);
        KeepDisplay = UiKit.MenuButton("KEEP DISPLAY", new Vector2(240, 52), 18);
        RevertDisplay = UiKit.MenuButton("REVERT", new Vector2(200, 52), 18);
        DisplayCountdown = UiKit.Text("", 18, UiKit.Gold);
        KeepDisplay.Pressed += () => DisplayPreview.Confirm();
        RevertDisplay.Pressed += () => DisplayPreview.Revert();
        confirm.AddChild(DisplayCountdown); confirm.AddChild(KeepDisplay); confirm.AddChild(RevertDisplay);
        p.AddChild(confirm);
        DisplayConfirmRow = confirm;
        Toggle_(p, "vsync", "V-Sync", "Sync to the display refresh (no tearing).", () => GameOptions.VSync, v => GameOptions.VSync = v);
        Slider(p, "brightness", "Brightness", "Scene brightness (50 = neutral).", 0f, 1f, 0.05f, () => GameOptions.Brightness, v => GameOptions.Brightness = v, v => $"{v * 100f:0}");
    }

    void BuildSaves(VBoxContainer p)
    {
        Toggle_(p, "autosave", "Checkpoint auto save", "Writes the checkpoint slot at the start of the run and at every checkpoint. Manual saves: Pause > Save Game - anywhere, anytime.", () => GameOptions.AutoSave, v => GameOptions.AutoSave = v);
        var open = UiKit.MenuButton("OPEN SAVE SLOTS", new Vector2(340, 60), 20);
        open.Pressed += () => OpenSaveSlots?.Invoke();
        Row(p, "Save slots", "1 checkpoint slot (auto save, load only) + 3 manual slots.", open);
        Widgets["open_slots"] = open;
    }

    void BuildDebug(VBoxContainer p)
    {
        Header(p, "Testing");
        DebugButton(p, "Debug Godmode", "F1. God mode, unlimited powers, infinite stamina, full magazine.", () => Player()?.DebugUi.ToggleGodmode());
        DebugButton(p, "Reset player", "Health, stamina, energy, and the setup pad.", () => Player()?.DebugUi.ResetPlayer());
        DebugButton(p, "Reset bots", "Stand the roster and the dummies back up.", () => Player()?.DebugUi.ResetBots());
        DebugButton(p, "Reset world", "Empty the module and stand the bots up.", () => Player()?.DebugUi.ResetWorld());
        DebugButton(p, "Roster", "Spawn the careful, fragile, guard, and civilian set.", () => { var pl = Player(); if (pl != null) Remiris.AI.YardActor.PlaceRoster(pl.GetParent(), pl); });
        DebugButton(p, "Bandages", "Add field bandages.", () => Player()?.GiveBandages());
        DebugButton(p, "Max Ramiris Crystal", "PROTOTYPE. Sets the Ramiris pool to 5000. Does not grant powers.", () => Player()?.GiveRamirisCrystal());
        DebugButton(p, "Child Ramiris Crystal", "PROTOTYPE stand-in. A small Ramiris pool for tuning a child's abilities later. Does not grant powers.", () => Player()?.GiveRamirisCrystal(true));
        DebugButton(p, "Refill", "Health, stamina, energy, magazines.", () => Player()?.DebugRefill());
        Header(p, "Less used");
        DebugButton(p, "Open Tuning", "F3.", () => Player()?.ToggleTuningPowers());
        Header(p, "Teleports");
        DebugButton(p, "Test room 300 m", "The enclosed test map.", () => Player()?.DebugUi.TeleportTestRoom());
    }

    void DebugButton(VBoxContainer page, string label, string help, Action go)
    {
        var b = UiKit.MenuButton(label, new Vector2(420, 52), 18);
        b.Pressed += () => go();
        Row(page, label, help, b);
    }

    PlayerController Player() => GetParent() as PlayerController;

    public void ShowTab(int i)
    {
        TabIndex = (i + TabNames.Length) % TabNames.Length;
        for (int k = 0; k < _pages.Count; k++) { _pages[k].Visible = k == TabIndex; _tabs[k].SetPressedNoSignal(k == TabIndex); }
        _help.Text = TabIndex switch { 0 => GameSettings.Defs[0].Help, 1 => "Camera: FOV and look sensitivity (mouse and controller are separate).", 2 => "Volumes (0-100).", 3 => "Display options.", 4 => "Saves.", _ => "Debug: testing first. Teleports last. F2 opens the same tools as an overlay." };
        if (IsOpen) FocusFirst();
    }

    void FocusFirst()
    {
        var first = _pages[TabIndex].FindChildren("*", "", true, false).OfType<Control>().FirstOrDefault(c => c.FocusMode == Control.FocusModeEnum.All && c.IsVisibleInTree());
        first?.GrabFocus();
    }

    public void Toggle()
    {
        if (Rebinding != null) { Rebinding = null; Refresh(); }
        _root.Visible = !_root.Visible;
        if (_root.Visible) { Refresh(); ShowTab(TabIndex); AudioHookPlay("ui_confirm"); }
        else { AudioHookPlay("ui_back"); Closed?.Invoke(); }
    }
    public void Open() { if (!IsOpen) Toggle(); }
    public void Close() { if (IsOpen) Toggle(); }
    static void AudioHookPlay(string id) => Remiris.Audio.AudioHooks.Play(id);

    // ---- rebinding
    public void BeginRebind(string action) { Rebinding = action; if (RebindButtons.TryGetValue(action, out var b)) b.Text = "press a key / button...  (Esc cancels)"; }
    /// <summary>Apply one captured event to the action waiting for it (keyboard, mouse button, pad button). True if bound.</summary>
    public bool CaptureRebind(InputEvent e)
    {
        if (Rebinding == null) return false;
        if (e is InputEventKey k && k.Pressed && !k.Echo)
        {
            if (k.PhysicalKeycode == Key.Escape) { Rebinding = null; Refresh(); return true; }
            var ev = new InputEventKey { PhysicalKeycode = k.PhysicalKeycode, Location = k.Location };
            InputBindings.Rebind(Rebinding, ev);
        }
        else if (e is InputEventMouseButton mb && mb.Pressed) InputBindings.Rebind(Rebinding, new InputEventMouseButton { ButtonIndex = mb.ButtonIndex });
        else if (e is InputEventJoypadButton jb && jb.Pressed) InputBindings.Rebind(Rebinding, new InputEventJoypadButton { ButtonIndex = jb.ButtonIndex });
        else return false;
        InputBindings.Save();
        Rebinds++;
        Rebinding = null; Refresh();
        return true;
    }
    public int Rebinds { get; private set; }

    public override void _Process(double delta)
    {
        if (IsOpen && (Remiris.Tuning.TuningPanel.Instance == null || !Remiris.Tuning.TuningPanel.Instance.IsOpen)
            && TabIndex >= 0 && TabIndex < _pages.Count && _pages[TabIndex] is ScrollContainer page)
            MenuScroll.Tick(page, Input.GetJoyAxis(0, JoyAxis.RightY), (float)delta);
        if (!IsOpen || !DisplayPreview.Active || DisplayCountdown == null) return;
        DisplayCountdown.Text = $"Reverting in {Mathf.CeilToInt(DisplayPreview.Remaining)}s";
        if (DisplayConfirmRow != null) DisplayConfirmRow.Visible = true;
    }

    public override void _Input(InputEvent e)
    {
        if (!IsOpen) return;
        if (Rebinding != null) { if (CaptureRebind(e)) GetViewport().SetInputAsHandled(); return; }
        if (e is InputEventKey k && k.Pressed && !k.Echo && (k.PhysicalKeycode == Key.Q || k.PhysicalKeycode == Key.E)
            || e is InputEventJoypadButton jb && jb.Pressed && (jb.ButtonIndex == JoyButton.LeftShoulder || jb.ButtonIndex == JoyButton.RightShoulder))
        {
            bool next = e is InputEventKey kk ? kk.PhysicalKeycode == Key.E : ((InputEventJoypadButton)e).ButtonIndex == JoyButton.RightShoulder;
            ShowTab(TabIndex + (next ? 1 : -1));
            AudioHookPlay("ui_move");
            GetViewport().SetInputAsHandled();
            return;
        }
        // Back (Esc / Start / Circle / B) when the game is paused or on the title (the player script is not listening then)
        if (DisplayPreview.Active && (PadMap.IsMenuConfirm(e) || e.IsActionPressed("ui_accept") && e is InputEventJoypadButton))
        {
            DisplayPreview.Confirm();
            GetViewport().SetInputAsHandled();
            return;
        }
        bool back = e.IsActionPressed(InputActions.Pause) || PadMap.IsMenuBack(e) || e.IsActionPressed("ui_cancel");
        if (!back) return;
        if (DisplayPreview.Active) { DisplayPreview.Revert(); GetViewport().SetInputAsHandled(); return; }
        Toggle();
        GetViewport().SetInputAsHandled();
    }

    public void Refresh()
    {
        if (_help == null) return;
        foreach (var d in GameSettings.Defs)
        {
            if (!_rows.TryGetValue(d.Id, out var bs)) continue;
            int cur = d.Get();
            for (int i = 0; i < bs.Length; i++) bs[i].Modulate = i == cur ? new Color(1f, 0.85f, 0.45f) : new Color(0.75f, 0.75f, 0.75f);
        }
        foreach (var (a, b) in RebindButtons) if (a != Rebinding) b.Text = InputBindings.Describe(a);
        void S(string id, float v) { if (Widgets.TryGetValue(id, out var w) && w is UiSlider s) s.SetValue(v, false); }
        void T(string id, bool v) { if (Widgets.TryGetValue(id, out var w) && w is UiToggle t && t.On != v) t.Set(v, false); }
        S("fov", GameOptions.Fov); S("mouse_sens", GameOptions.MouseSens); S("stick_sens", GameOptions.StickSens); S("shake_amount", GameOptions.ShakeAmount);
        S("vol_master", GameOptions.VolMaster); S("vol_music", GameOptions.VolMusic); S("vol_effects", GameOptions.VolEffects); S("vol_ambience", GameOptions.VolAmbience);
        S("brightness", GameOptions.Brightness);
        T("invert_mouse", GameOptions.InvertYMouse); T("invert_pad", GameOptions.InvertYPad); T("vsync", GameOptions.VSync); T("autosave", GameOptions.AutoSave);
        T("head_bob", GameOptions.HeadBob); T("motion_blur", GameOptions.MotionBlur); T("reduce_flashes", GameOptions.ReduceFlashes);
        T("hold_block", GameOptions.HoldBlock); T("hold_wheels", GameOptions.HoldWheels); T("subtitles", GameOptions.Subtitles); T("grab_assist", GameOptions.GrabAssist);
        if (Widgets.TryGetValue("window_mode", out var wm) && wm is UiSelector ws) ws.SetIndex(GameOptions.WindowMode);
        if (Widgets.TryGetValue("resolution", out var rw) && rw is UiSelector rs) rs.SetIndex(GameOptions.ResolutionChoice);
        if (ResolutionRow != null) ResolutionRow.Visible = true;
        if (DisplayConfirmRow != null)
        {
            DisplayConfirmRow.Visible = DisplayPreview.Active;
            if (DisplayCountdown != null) DisplayCountdown.Text = DisplayPreview.Active ? $"Reverting in {Mathf.CeilToInt(DisplayPreview.Remaining)}s" : "";
        }
    }

    /// <summary>Index of the highlighted (current) option in a row, -1 if none.</summary>
    public int Highlighted(string id) => _rows.TryGetValue(id, out var bs) ? System.Array.FindIndex(bs, b => b.Modulate.G < 0.9f && b.Modulate.R > 0.95f) : -1;
    public string Summary => string.Join("  ", GameSettings.Defs.Select(d => $"{d.Label}: {d.Options[d.Get()]}"));
}
