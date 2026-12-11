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
///   INTERFACE (menus overhaul 12/11) HUD size and which HUD pieces show, text size, subtitles and captions
///   SAVES     checkpoint auto save on/off, open the save slots
///   ACCESS    accessibility (systems 12/02): seeing, hearing, moving and timing, thinking and reading (AccessOptions)
/// Q / E or LB / RB switch tab; Esc / Circle / B (or Start) goes back. Cross / A confirms. Menus overhaul 12/11: up from a
/// page's first row reaches the tab strip; left / right there walks the tabs; down drops back into the page (MenuNav).
/// </summary>
public partial class SettingsMenu : CanvasLayer
{
    public static readonly string[] TabNames = { "CONTROLS", "CAMERA", "AUDIO", "DISPLAY", "INTERFACE", "SAVES", "ACCESS", "COMBAT", "DEBUG" };
    public const string PadHint = "Q / E or LB / RB switch tab  ·  Cross / A confirms, Circle / B / Esc back  ·  display changes preview until you confirm";
    Control _root;
    Label _help;
    readonly Dictionary<string, Button[]> _rows = new();
    readonly List<Button> _tabs = new();
    readonly List<Control> _pages = new();
    MenuNav.TabRow _tabRow;
    /// <summary>The tab strip (focusable since 12/11).</summary>
    public MenuNav.TabRow TabStrip => _tabRow;
    /// <summary>The row holding the tab buttons (tests).</summary>
    public Node TabBar => _tabs.Count > 0 ? _tabs[0].GetParent() : null;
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
        UiKit.FitTabs(tabs, 1180);   // 12/09: eight tabs no longer run past the panel
        var body = new Control { CustomMinimumSize = new Vector2(1160, 470), SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        vb.AddChild(body);
        foreach (var name in TabNames)
        {
            var sc = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, VerticalScrollMode = ScrollContainer.ScrollMode.ShowAlways, Visible = false, FollowFocus = true };   // 12/11: a long page scrolls to the row the pad is on
            sc.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            var list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; list.AddThemeConstantOverride("separation", 10);
            sc.AddChild(list);
            body.AddChild(sc); _pages.Add(sc);
        }
        BuildControls(Page(0)); BuildCamera(Page(1)); BuildAudio(Page(2)); BuildDisplay(Page(3)); BuildInterface(Page(4)); BuildSaves(Page(5)); BuildAccess(Page(6)); BuildCombat(Page(7)); BuildDebug(Page(8));
        _tabRow = new MenuNav.TabRow(_tabs, i => _pages[i], ShowTabOnly);
        _help = UiKit.Text("", 18, UiKit.Muted); _help.AutowrapMode = TextServer.AutowrapMode.WordSmart; _help.CustomMinimumSize = new Vector2(1160, 46);
        vb.AddChild(_help);
        var foot = new HBoxContainer(); foot.AddThemeConstantOverride("separation", 20);
        vb.AddChild(foot);
        var hint = UiKit.Text(PadHint, 18, UiKit.GoldDim);
        Keys.Bind(hint, () => $"{Keys.Either("Q / E", Keys.Chip(InputActions.PolarityRadial) + " / " + Keys.Chip(InputActions.Stealth))}  switch tab    {Keys.Either("Up", "D-pad up")}  to the tabs    {Keys.Accept}  confirm    {Keys.Back}  back");   // UI rework 12/10; 12/11 tab strip
        hint.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; hint.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(hint);
        CloseButton = UiKit.MenuButton("BACK", new Vector2(220, 60), 22);
        CloseButton.Pressed += () => Toggle();
        foot.AddChild(CloseButton);
        GameSettings.Changed += Refresh;
        GameOptions.Changed += Refresh;
        AccessOptions.Changed += Refresh;
        ShowTab(0);
        Refresh();
    }

    public override void _ExitTree() { GameSettings.Changed -= Refresh; GameOptions.Changed -= Refresh; AccessOptions.Changed -= Refresh; }

    VBoxContainer Page(int i) => (VBoxContainer)_pages[i].GetChild(0);

    HBoxContainer Row(VBoxContainer page, string label, string help, Control w)
    {
        var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 16);
        var l = UiKit.Text(label, 24, UiKit.Ink); l.CustomMinimumSize = new Vector2(400, 0); l.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(l); row.AddChild(w);
        w.FocusEntered += () => _help.Text = help;
        w.MouseEntered += () => _help.Text = help;
        page.AddChild(row);
        MenuNav.MarkRow(row, l);   // menus overhaul 12/11: the whole row lights where the pad is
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
    string StanceLabel() => StanceMode.For(Player()?.Seat ?? 0) == StanceMode.Mode.Combat ? "Stance: Combat" : "Stance: Normal";
    static string GlyphLabel() => "Glyphs: " + InputDevice.GlyphOverride;
    void BuildControls(VBoxContainer p)
    {
        Slider(p, "mouse_sens", "Mouse sensitivity", "Mouse look speed (x0.25 - x3). Separate from the controller.", GameOptions.SensMin, GameOptions.SensMax, 0.05f, () => GameOptions.MouseSens, v => GameOptions.MouseSens = v, v => $"{v:0.00}");
        Slider(p, "stick_sens", "Controller sensitivity", "Right-stick look speed (x0.25 - x3). Separate from the mouse.", GameOptions.SensMin, GameOptions.SensMax, 0.05f, () => GameOptions.StickSens, v => GameOptions.StickSens = v, v => $"{v:0.00}");
        Toggle_(p, "invert_mouse", "Invert Y (mouse)", "Mouse up looks down.", () => GameOptions.InvertYMouse, v => GameOptions.InvertYMouse = v);
        Toggle_(p, "invert_pad", "Invert Y (controller)", "Stick up looks down.", () => GameOptions.InvertYPad, v => GameOptions.InvertYPad = v);
        Toggle_(p, "rumble", "Controller rumble", "A pulse on hits, parries, breaks and finishers.", () => Remiris.Feedback.FeedbackSettings.RumbleEnabled, v => Remiris.Feedback.FeedbackSettings.RumbleEnabled = v);
        ControlsNote = UiKit.Text("Crouch (C, or double tap RB (R1)) is the quiet move. In combat, Left Ctrl / RB (R1): hold = block, tap = parry. Tap while charging = cancel.", 18, UiKit.Muted);
        Keys.Bind(ControlsNote, () => { var b = Keys.Chip(InputActions.Stealth); return Keys.Pad   // UI rework 12/10: the device in use only
            ? $"Crouch (double tap {b}) is the quiet move. In combat, {b}: hold = block, tap = parry. Tap while charging = cancel."
            : $"Crouch ({(Keys.Chip(InputActions.Duck).Length > 0 ? Keys.Chip(InputActions.Duck) : "C")}) is the quiet move. In combat, {b}: hold = block, tap = parry. Tap while charging = cancel."; });
        p.AddChild(ControlsNote);
        StanceButton = UiKit.MenuButton(StanceLabel(), new Vector2(280, 50), 16);
        StanceButton.Pressed += () => { StanceMode.Toggle(Player()?.Seat ?? 0); StanceButton.Text = StanceLabel(); };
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
            MenuNav.MarkRow(row, l);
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
        Toggle_(p, "motion_blur", "Motion blur", "Off by default.", () => GameOptions.MotionBlur, v => GameOptions.MotionBlur = v);
        Toggle_(p, "hold_wheels", "Hold to open wheels", "On keeps today's hold.", () => GameOptions.HoldWheels, v => GameOptions.HoldWheels = v);
        Toggle_(p, "coaching", "Coaching lines", "People and your own thoughts point things out the first time. Off: nobody does.", () => GameOptions.Coaching, v => GameOptions.Coaching = v);
        Toggle_(p, "grab_assist", "Grab-escape assist", "A separate wider escape zone. Off on Harsh and on Easier until you turn it on.", () => GameOptions.GrabAssist, v => GameOptions.GrabAssist = v);
        Toggle_(p, "direct_hints", "Direct hints when stuck", "Off (Gentle): a stuck run only gets a light over the goal. On: it also tells you where to go.", () => GameOptions.DirectHints, v => GameOptions.DirectHints = v);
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

    /// <summary>Menus overhaul 12/11 (Oriid: "adjust the HUD size ... personalize their HUD, activate or deactivate elements ...
    /// the text for me on my monitor is really small ... subtitle text, but I don't think we have a menu for that").
    /// One tab for how the screen reads: HUD size and pieces, text size, subtitles. One setting, one place: text size and the
    /// subtitle rows moved here from ACCESS and CAMERA (same ids, same saved keys).</summary>
    void BuildInterface(VBoxContainer p)
    {
        string Pct(float v) => $"{v * 100f:0}";
        Header(p, "TEXT");
        Choice(p, "acc_text_size", "Text size", "Every menu, the HUD and notes grow together. Pick Large or Largest on a small screen or from across the room.", AccessOptions.TextSizes, () => AccessOptions.TextSize, i => AccessOptions.TextSize = i);
        Header(p, "HUD");
        Slider(p, "hud_size", "HUD size", "The play HUD only (bars, hand marks, prompts), on top of text size. 100 = as built.", AccessOptions.HudSizeMin, AccessOptions.HudSizeMax, 0.05f, () => AccessOptions.HudSize, v => AccessOptions.HudSize = v, Pct);
        Toggle_(p, "hud_vitals", "Health and Ramiri bars", "The two slim bars, top left.", () => AccessOptions.HudVitals, v => AccessOptions.HudVitals = v);
        Toggle_(p, "hud_bars_stay", "Keep bars on screen", "Off: the bars fade out when you are calm and full. On: they stay.", () => AccessOptions.HudBarsStay, v => AccessOptions.HudBarsStay = v);
        Toggle_(p, "hud_hands", "Hand marks", "The two round seals, bottom right: the power in each hand.", () => AccessOptions.HudHands, v => AccessOptions.HudHands = v);
        Toggle_(p, "hud_prompts", "Button prompts", "The line low in the middle: which button does what here.", () => AccessOptions.HudPrompts, v => AccessOptions.HudPrompts = v);
        Toggle_(p, "hud_messages", "Notices", "Short notices at the top (picked up, saved, locked).", () => AccessOptions.HudMessages, v => AccessOptions.HudMessages = v);
        Toggle_(p, "acc_quest_pin", "Always show the pinned quest", "Keeps the current step on screen.", () => AccessOptions.QuestPinAlways, v => AccessOptions.QuestPinAlways = v);
        var moveHud = UiKit.MenuButton("MOVE HUD PIECES", new Vector2(300, 52), 18);
        moveHud.Pressed += OpenHudLayout;
        Row(p, "Layout", "Move the bars, hand marks, prompts, notices and quest step anywhere on screen.", moveHud);
        Widgets["hud_move"] = moveHud;
        var resetHud = UiKit.MenuButton("RESET HUD", new Vector2(300, 52), 18);
        resetHud.Pressed += () => GameOptions.Set(() => AccessOptions.ResetHud());
        Row(p, "", "HUD size 100, every piece back on and back in its place.", resetHud);
        Header(p, "SUBTITLES AND CAPTIONS");
        Toggle_(p, "subtitles", "Subtitles", "On by default, including Thrall and Warden lines.", () => GameOptions.Subtitles, v => GameOptions.Subtitles = v);
        Choice(p, "acc_subtitle_size", "Subtitle size", "How big spoken lines print.", AccessOptions.SubtitleSizes, () => AccessOptions.SubtitleSize, i => AccessOptions.SubtitleSize = i);
        Slider(p, "acc_subtitle_bg", "Subtitle background", "0 = none, 100 = solid.", 0f, 1f, 0.05f, () => AccessOptions.SubtitleBackground, v => AccessOptions.SubtitleBackground = v, Pct);
        Toggle_(p, "acc_speaker_names", "Speaker names", "Who is talking, before each line.", () => AccessOptions.SpeakerNames, v => AccessOptions.SpeakerNames = v);
        Toggle_(p, "acc_sound_captions", "Sound captions", "Important sounds as text: [growl, left], [bells: warrant 2].", () => AccessOptions.SoundCaptions, v => AccessOptions.SoundCaptions = v);
    }

    /// <summary>MOVE HUD PIECES: this page steps aside for the layout editor and takes focus back on its button after.</summary>
    public void OpenHudLayout()
    {
        HudLayoutEditor.Open(this, () =>
        {
            if (IsInstanceValid(this) && Widgets.TryGetValue("hud_move", out var b) && b.IsVisibleInTree()) b.CallDeferred(Control.MethodName.GrabFocus);
        });
    }

    void BuildSaves(VBoxContainer p)
    {
        Toggle_(p, "autosave", "Checkpoint auto save", "Writes the checkpoint slot at the start of the run and at every checkpoint. Manual saves: Pause > Save Game - anywhere, anytime.", () => GameOptions.AutoSave, v => GameOptions.AutoSave = v);
        var open = UiKit.MenuButton("OPEN SAVE SLOTS", new Vector2(340, 60), 20);
        open.Pressed += () => OpenSaveSlots?.Invoke();
        Row(p, "Save slots", "1 checkpoint slot (auto save, load only) + 3 manual slots.", open);
        Widgets["open_slots"] = open;
    }

    UiSelector Choice(VBoxContainer page, string id, string label, string help, string[] options, System.Func<int> get, System.Action<int> set)
    {
        var s = UiSelector.Make(options, get());
        s.Changed += i => GameOptions.Set(() => set(i));
        Row(page, label, help, s);
        Widgets[id] = s;
        return s;
    }

    /// <summary>Systems 12/02: the ACCESS tab, grouped as the Difficulty and accessibility doc groups them. Every row writes
    /// AccessOptions (user://settings.cfg, section "access"); defaults keep today's game exactly as it plays.</summary>
    /// <summary>v9 combat assists page (options_combat.json text; CombatAssists holds the values and GameOptions saves them).
    /// Only the rows whose logic is built are shown; the rest of the 44 wait for their systems.</summary>
    void BuildCombat(VBoxContainer p)
    {
        var text = CombatOptionText.Load();
        (string label, string desc, string[] values) T(string key, string label, params string[] values)
        {
            if (text.TryGetValue(key, out var t)) return (t.label, t.desc, t.values.Length == values.Length ? t.values : values);
            return (label, "", values);
        }
        void C(string id, string key, string label, string[] values, Func<int> get, Action<int> set)
        {
            var t = T(key, label, values);
            Choice(p, id, t.label, t.desc, t.values, get, set);
        }
        string step(int n) => (Shared.Constants.AssistTimingStep * n).ToString("0.00");
        // the Fights rows follow the chosen difficulty (read-only here; the assists below add to them)
        Header(p, "FIGHTS");
        void Info(string key, string label, string value)
        {
            var t = T(key, label);
            p.AddChild(UiKit.Text($"{t.label}: {value}", 18, UiKit.Ink));
            if (t.desc != "") p.AddChild(UiKit.Text(t.desc, 16, UiKit.Muted));
        }
        Info("parry_window", "Parry window", $"{AI.StealthTuning.HarshParryWindow:0.00} s on Harsh, {AI.StealthTuning.EasierParryWindow:0.00} s on Easier");
        Info("break_time", "Break time", $"{Shared.Constants.PostureBreakTime:0.0} s on both");
        Info("same_tells", "Tells", "the same on both");
        Header(p, "COMBAT ASSISTS");
        C("cb_timing_window", "timing_window", "Timing window", new[] { "Normal", $"Wider (+{step(1)} s)", $"Widest (+{step(2)} s)" }, () => CombatAssists.TimingWindow, v => CombatAssists.TimingWindow = v);
        C("cb_tell_lead", "tell_lead", "Tell lead time", new[] { "Normal", "Longer", "Longest" }, () => CombatAssists.TellLead, v => CombatAssists.TellLead = v);
        C("cb_slow_perilous", "slow_on_perilous", "Slow on perilous", new[] { "Off", "On" }, () => CombatAssists.SlowOnPerilous ? 1 : 0, v => CombatAssists.SlowOnPerilous = v == 1);
        C("cb_input_buffer", "input_buffer", "Input buffer", new[] { "Short", "Normal", "Long" }, () => CombatAssists.InputBuffer, v => CombatAssists.InputBuffer = v);
        C("cb_repeat_string", "repeat_string", "Hold to continue a string", new[] { "Off", "On" }, () => CombatAssists.RepeatString ? 1 : 0, v => CombatAssists.RepeatString = v == 1);
        C("cb_simple_controls", "simple_controls", "Simple controls", new[] { "Off", "On" }, () => CombatAssists.SimpleControls ? 1 : 0, v => CombatAssists.SimpleControls = v == 1);
        C("cb_power_aim", "power_aim", "Power aim assist", CombatAssists.PowerAimLevels, () => CombatAssists.PowerAim, v => CombatAssists.PowerAim = v);
        C("cb_friendly_fire", "friendly_fire", "Friendly fire", new[] { "Off", "On" }, () => Remiris.Field.FriendlyFire.On ? 1 : 0, v => Remiris.Field.FriendlyFire.On = v == 1);
        Header(p, "TELLS");
        C("cb_tell_colours", "tell_colours", "Tell colours", CombatAssists.ColourSets, () => CombatAssists.ColourSet, v => CombatAssists.ColourSet = v);
        C("cb_tell_size", "tell_size", "Tell size", new[] { "Normal", "Large", "Largest" }, () => CombatAssists.TellSize, v => CombatAssists.TellSize = v);
        C("cb_offscreen_tells", "offscreen_tells", "Off-screen tells", new[] { "Off", "Perilous only", "All" }, () => CombatAssists.OffscreenTells, v => CombatAssists.OffscreenTells = v);
        C("cb_tell_rumble", "tell_rumble", "Tell rumble", new[] { "Off", "On" }, () => CombatAssists.TellRumble ? 1 : 0, v => CombatAssists.TellRumble = v == 1);
        { var t = T("tell_sounds", "Tell sounds"); Slider(p, "cb_tell_sounds", t.label, t.desc, 0f, 1.5f, 0.05f, () => CombatAssists.TellSounds, v => CombatAssists.TellSounds = v, v => $"{v * 100f:0}"); }
        C("cb_reduce_flashes", "reduce_flashes", "Reduce flashes", new[] { "Off", "On" }, () => GameOptions.ReduceFlashes ? 1 : 0, v => GameOptions.ReduceFlashes = v == 1);
        Header(p, "CAMERA AND TALK");
        C("cb_camera_follow", "camera_follow", "Camera follow", new[] { "Off", "Gentle", "Strong" }, () => CombatAssists.CameraFollow, v => CombatAssists.CameraFollow = v);
        C("cb_fight_chatter", "fight_chatter", "Talk in fights", new[] { "All", "Fewer", "Story only" }, () => CombatAssists.FightChatter, v => CombatAssists.FightChatter = v);
        Header(p, "HOLD OR TOGGLE");
        string[] ht = { "Hold", "Toggle" };
        C("cb_guard", "guard", "Guard", ht, () => GameOptions.HoldBlock ? 0 : 1, v => GameOptions.HoldBlock = v == 0);
        C("cb_embodiment", "embody", "Embodiment", ht, () => GameSettings.EmbodiedMode == ActivationMode.Toggle ? 1 : 0, v => GameSettings.EmbodiedMode = v == 1 ? ActivationMode.Toggle : ActivationMode.Hold);   // 12/04: was a dead row
        C("cb_power_wheel", "power_wheel", "Power wheel", ht, () => GameOptions.HoldWheels ? 0 : 1, v => GameOptions.HoldWheels = v == 0);
        foreach (var (id, key, label) in new[] { ("heavy_charge", "heavy_charge", "Heavy charge"), ("lock_on", "lock_on", "Lock on") })
            C("cb_" + id, key, label, ht, () => CombatAssists.Toggles[id] ? 1 : 0, v => CombatAssists.Toggles[id] = v == 1);
        if (text.TryGetValue("$tip", out var tip)) p.AddChild(UiKit.Text(tip.desc, 18, UiKit.Muted));
    }

    void BuildAccess(VBoxContainer p)
    {
        string Pct(float v) => $"{v * 100f:0}";
        Header(p, "SEEING");
        Choice(p, "acc_colour_mode", "Colour filter", "Shifts element and ward colours for colour blindness. Shapes stay on top.", AccessOptions.ColourModes, () => AccessOptions.ColourMode, i => AccessOptions.ColourMode = i);
        Toggle_(p, "acc_high_contrast", "High-contrast tells", "Outlines attacks and wards in a strong edge.", () => AccessOptions.HighContrastTells, v => AccessOptions.HighContrastTells = v);
        Toggle_(p, "acc_element_shapes", "Element shapes", "Shapes as well as colours (Volt jagged, Draw spiral). On by default.", () => AccessOptions.ElementShapes, v => AccessOptions.ElementShapes = v);
        p.AddChild(UiKit.Text("Text size, HUD size, subtitles and sound captions are on the INTERFACE tab.", 16, UiKit.Muted));
        Header(p, "HEARING");
        Toggle_(p, "acc_beat_ring", "Visual beat ring", "Shows a rhythm as a ring (the Bellwright's fight).", () => AccessOptions.VisualBeatRing, v => AccessOptions.VisualBeatRing = v);
        Slider(p, "vol_voice", "Voice volume", "Spoken lines and barks.", 0f, 1f, 0.05f, () => AccessOptions.VolVoice, v => AccessOptions.VolVoice = v, Pct);
        Slider(p, "vol_interface", "Interface volume", "Menu moves, confirms, saves and quest stings.", 0f, 1f, 0.05f, () => AccessOptions.VolInterface, v => AccessOptions.VolInterface = v, Pct);
        Header(p, "MOVING AND TIMING");
        Toggle_(p, "acc_toggle_sprint", "Toggle sprint", "Press once to sprint; it stops when you stop moving or press again.", () => AccessOptions.ToggleSprint, v => { AccessOptions.ToggleSprint = v; HoldToggle.ClearAll(); });
        Toggle_(p, "acc_toggle_aim", "Toggle aim", "Press once to aim a throw, press again to throw. The context button still cancels.", () => AccessOptions.ToggleAim, v => { AccessOptions.ToggleAim = v; HoldToggle.ClearAll(); });
        Toggle_(p, "acc_toggle_crouch", "Toggle crouch (no holds)", "Each tap steps stand, crouch, prone, stand. No hold for prone.", () => AccessOptions.ToggleCrouch, v => AccessOptions.ToggleCrouch = v);
        Toggle_(p, "acc_slow_parry", "Slow on perfect parry", "A short slow-down after a clean parry.", () => AccessOptions.SlowOnPerfectParry, v => AccessOptions.SlowOnPerfectParry = v);
        Toggle_(p, "acc_aim_help", "Aim help", "Throws and casts bend a little toward the target.", () => AccessOptions.AimHelp, v => AccessOptions.AimHelp = v);
        Toggle_(p, "acc_auto_pickup", "Auto pick-up", "Walk over loot to take it.", () => AccessOptions.AutoPickUp, v => AccessOptions.AutoPickUp = v);
        Toggle_(p, "acc_puzzle_timing", "Puzzle timing assist", "Timing rooms run slower. Same answer.", () => AccessOptions.PuzzleTimingAssist, v => AccessOptions.PuzzleTimingAssist = v);
        Toggle_(p, "acc_card_timers_off", "No timers in card and dice games", "Tavern games wait for you.", () => AccessOptions.CardDiceTimersOff, v => AccessOptions.CardDiceTimersOff = v);
        Toggle_(p, "acc_fishing_hold", "Fishing: hold only", "No button mashing when reeling.", () => AccessOptions.FishingHoldOnly, v => AccessOptions.FishingHoldOnly = v);
        p.AddChild(UiKit.Text("Pad triggers can be rebound on the CONTROLS tab: select an action, then pull the trigger.", 16, UiKit.Muted));
        var reset = UiKit.MenuButton("RESET ACCESSIBILITY", new Vector2(340, 52), 18);
        reset.Pressed += () => GameOptions.Set(() => { AccessOptions.ResetDefaults(); HoldToggle.ClearAll(); });
        Row(p, "", "Back to the defaults (today's game).", reset);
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
        DebugButton(p, "Max Ramiri Crystal", "PROTOTYPE. Sets the Ramiri pool to 5000. Does not grant powers.", () => Player()?.GiveRamirisCrystal());
        DebugButton(p, "Child Ramiri Crystal", "PROTOTYPE stand-in. A small Ramiri pool for tuning a child's abilities later. Does not grant powers.", () => Player()?.GiveRamirisCrystal(true));
        DebugButton(p, "Refill", "Health, stamina, energy, magazines.", () => Player()?.DebugRefill());
        Header(p, "Logs and crash reports");
        Toggle_(p, "frame_clock", "Frame clock", "Run clock, frame number and frame time at the bottom of the screen (Home key). Read a time off it when you note something; the run log in the game's logs folder uses the same clock.",
            () => Remiris.Diagnostics.FrameClock.Shown, Remiris.Diagnostics.FrameClock.Set);
        DebugButton(p, "Drop a mark", "Writes a numbered MARK line in the run log (also Insert, or both sticks clicked together).", () => Remiris.Diagnostics.FlightRecorder.Mark());
        DebugButton(p, "Open logs folder", "Every run writes logs/run_<date>_<time>.log next to the game; a run that crashed gets a CRASH_<date>.txt at the next start. Send those files.",
            () => { if (Remiris.Diagnostics.FlightRecorder.Folder.Length > 0) OS.ShellShowInFileManager(Remiris.Diagnostics.FlightRecorder.Folder); });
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

    /// <summary>Switch tab. Focus stays on the tab strip when it was there (L1 / R1 from the strip), else lands on the page's
    /// first row.</summary>
    public void ShowTab(int i)
    {
        bool onStrip = _tabRow?.Focused ?? false;
        ShowTabOnly(i);
        if (!IsOpen) return;
        if (onStrip) _tabRow.Hold(TabIndex); else FocusFirst();
    }

    /// <summary>Show tab i without moving focus (the tab strip calls this as focus lands on a tab).</summary>
    public void ShowTabOnly(int i)
    {
        TabIndex = (i + TabNames.Length) % TabNames.Length;
        for (int k = 0; k < _pages.Count; k++) { _pages[k].Visible = k == TabIndex; _tabs[k].SetPressedNoSignal(k == TabIndex); }
        _help.Text = TabNames[TabIndex] switch { "CONTROLS" => GameSettings.Defs[0].Help, "CAMERA" => "Camera: FOV and look sensitivity (mouse and controller are separate).", "AUDIO" => "Volumes (0-100).", "DISPLAY" => "Display options.", "INTERFACE" => "How the screen reads: text size, HUD size and pieces, subtitles.", "SAVES" => "Saves.", "ACCESS" => "Accessibility: nothing here changes a ward rule, a puzzle answer or an ending.", "COMBAT" => "Combat assists.", _ => "Debug: testing first. Teleports last. F2 opens the same tools as an overlay." };
        if (_tabRow != null) Callable.From(() => _tabRow.Wire(TabIndex)).CallDeferred();
    }

    /// <summary>Scroll the shown page; tests and screenshots use it to reach the bottom rows.</summary>
    public void ScrollPage(int px) { if (_pages[TabIndex] is ScrollContainer sc) sc.ScrollVertical = px; }
    public (float content, float view) PageExtent() { var sc = _pages[TabIndex]; return (Page(TabIndex).Size.Y, sc.Size.Y); }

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
    public void BeginRebind(string action) { Rebinding = action; if (RebindButtons.TryGetValue(action, out var b)) b.Text = "press a key, button or trigger...  (Esc cancels)"; }
    /// <summary>Apply one captured event to the action waiting for it (keyboard, mouse button, pad button). True if bound.</summary>
    public bool CaptureRebind(InputEvent e)
    {
        if (Rebinding == null) return false;
        if (e is InputEventKey k && k.Pressed && !k.Echo && k.PhysicalKeycode == Key.Escape) { Rebinding = null; Refresh(); return true; }
        var ev = InputBindings.FromCapture(e);   // keys, mouse, pad buttons, and (systems 12/02) pad triggers and sticks
        if (ev == null) return false;
        var shared = InputBindings.SharedWith(Rebinding, ev);   // v9 front end: say when the new key is on another action too
        InputBindings.Rebind(Rebinding, ev);
        InputBindings.Save();
        Rebinds++;
        Rebinding = null; Refresh();
        LastShared = shared.Count == 0 ? "" : $"That is also bound to {string.Join(", ", shared)}. Both will act on it.";
        if (BindingNotice != null) BindingNotice.Text = LastShared != "" ? LastShared : InputBindings.Notice;
        return true;
    }
    public int Rebinds { get; private set; }
    /// <summary>The warning after the last rebind ("" when the binding was free).</summary>
    public string LastShared { get; private set; } = "";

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
        S("vol_voice", AccessOptions.VolVoice); S("vol_interface", AccessOptions.VolInterface); S("acc_subtitle_bg", AccessOptions.SubtitleBackground);
        foreach (var (id, v) in new[] { ("acc_high_contrast", AccessOptions.HighContrastTells), ("acc_element_shapes", AccessOptions.ElementShapes), ("acc_speaker_names", AccessOptions.SpeakerNames),
            ("acc_sound_captions", AccessOptions.SoundCaptions), ("acc_beat_ring", AccessOptions.VisualBeatRing),
            ("acc_toggle_sprint", AccessOptions.ToggleSprint), ("acc_toggle_aim", AccessOptions.ToggleAim), ("acc_toggle_crouch", AccessOptions.ToggleCrouch),
            ("acc_slow_parry", AccessOptions.SlowOnPerfectParry), ("acc_aim_help", AccessOptions.AimHelp), ("acc_auto_pickup", AccessOptions.AutoPickUp),
            ("acc_puzzle_timing", AccessOptions.PuzzleTimingAssist), ("acc_card_timers_off", AccessOptions.CardDiceTimersOff),
            ("acc_fishing_hold", AccessOptions.FishingHoldOnly), ("acc_quest_pin", AccessOptions.QuestPinAlways) }) T(id, v);
        void C(string id, int i) { if (Widgets.TryGetValue(id, out var w) && w is UiSelector s) s.SetIndex(i); }
        C("cb_timing_window", CombatAssists.TimingWindow); C("cb_tell_lead", CombatAssists.TellLead); C("cb_slow_perilous", CombatAssists.SlowOnPerilous ? 1 : 0);
        C("cb_input_buffer", CombatAssists.InputBuffer); C("cb_repeat_string", CombatAssists.RepeatString ? 1 : 0); C("cb_simple_controls", CombatAssists.SimpleControls ? 1 : 0); C("cb_power_aim", CombatAssists.PowerAim); C("cb_friendly_fire", Remiris.Field.FriendlyFire.On ? 1 : 0); C("cb_tell_colours", CombatAssists.ColourSet);
        C("cb_tell_size", CombatAssists.TellSize); C("cb_offscreen_tells", CombatAssists.OffscreenTells); C("cb_tell_rumble", CombatAssists.TellRumble ? 1 : 0);
        C("cb_guard", GameOptions.HoldBlock ? 0 : 1);
        foreach (var k in CombatAssists.Toggles.Keys) if (k != "embodiment") C("cb_" + k, CombatAssists.Toggles[k] ? 1 : 0);
        C("cb_embodiment", GameSettings.EmbodiedMode == ActivationMode.Toggle ? 1 : 0); C("cb_power_wheel", GameOptions.HoldWheels ? 0 : 1);
        C("acc_colour_mode", AccessOptions.ColourMode); C("acc_text_size", AccessOptions.TextSize); C("acc_subtitle_size", AccessOptions.SubtitleSize);
        T("invert_mouse", GameOptions.InvertYMouse); T("invert_pad", GameOptions.InvertYPad); T("vsync", GameOptions.VSync); T("autosave", GameOptions.AutoSave);
        T("motion_blur", GameOptions.MotionBlur);
        S("hud_size", AccessOptions.HudSize);
        foreach (var (id, v) in new[] { ("hud_vitals", AccessOptions.HudVitals), ("hud_bars_stay", AccessOptions.HudBarsStay), ("hud_hands", AccessOptions.HudHands), ("hud_prompts", AccessOptions.HudPrompts), ("hud_messages", AccessOptions.HudMessages) }) T(id, v);
        T("hold_wheels", GameOptions.HoldWheels); T("subtitles", GameOptions.Subtitles); T("coaching", GameOptions.Coaching); T("grab_assist", GameOptions.GrabAssist); T("direct_hints", GameOptions.DirectHints);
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

/// <summary>Labels, help lines and value names for the combat page, from data/text/options_combat.json.</summary>
public static class CombatOptionText
{
    public const string Path = "res://data/text/options_combat.json";
    /// <summary>The options_combat.json rows the COMBAT tab shows (its logic is built).</summary>
    public static readonly string[] Shown =
    {
        "parry_window", "break_time", "same_tells", "timing_window", "tell_lead", "slow_on_perilous", "input_buffer", "repeat_string", "simple_controls", "power_aim", "friendly_fire",
        "tell_colours", "tell_size", "offscreen_tells", "tell_rumble", "tell_sounds", "reduce_flashes", "guard", "heavy_charge", "embody",
        "lock_on", "camera_follow", "fight_chatter",
    };
    /// <summary>Rows the COMBAT tab leaves out: built on another tab (one setting, one place), or not built yet (with whose it is).</summary>
    public static readonly Dictionary<string, string> Elsewhere = new()
    {
        ["slow_on_perfect_parry"] = "ACCESS tab", ["aim_help"] = "ACCESS tab", ["high_contrast_tells"] = "ACCESS tab",
        ["sprint"] = "ACCESS tab", ["aim"] = "ACCESS tab", ["crouch"] = "ACCESS tab", ["text_size"] = "ACCESS tab",
        ["caption_background"] = "ACCESS tab", ["speaker_names"] = "ACCESS tab", ["sound_captions"] = "ACCESS tab",
        ["one_hand_layout"] = "ACCESS tab", ["power_wheel"] = "CAMERA tab (hold to open wheels)", ["subtitles"] = "CAMERA tab",
        ["grab_escape"] = "CAMERA tab (grab-escape assist)", ["rebind"] = "CONTROLS tab", ["restore_controls"] = "CONTROLS tab",
        ["floating_talk"] = "not built: subtitles and floating talk", ["name_tints"] = "not built: subtitles and floating talk",
        ["speaker_arrows"] = "not built: subtitles and floating talk", ["reading_time"] = "not built: subtitles and floating talk",
        ["distance_fade"] = "not built: subtitles and floating talk", ["swap_sticks"] = "not built: controls",
        ["stick_deadzone"] = "not built: controls", ["trigger_point"] = "not built: controls",
    };
    /// <summary>Every row key in options_combat.json, in file order.</summary>
    public static List<string> AllKeys()
    {
        var res = new List<string>();
        if (!Godot.FileAccess.FileExists(Path)) return res;
        string text = string.Join("\n", Godot.FileAccess.GetFileAsString(Path).Split('\n').Where(l => !l.TrimStart().StartsWith("//")));
        var root = Json.ParseString(text);
        if (root.VariantType != Variant.Type.Dictionary || !root.AsGodotDictionary().ContainsKey("sections")) return res;
        foreach (var sec in root.AsGodotDictionary()["sections"].AsGodotArray())
            foreach (var o in sec.AsGodotDictionary()["options"].AsGodotArray())
                res.Add(o.AsGodotDictionary()["key"].AsString());
        return res;
    }
    public static Dictionary<string, (string label, string desc, string[] values)> Load()
    {
        var res = new Dictionary<string, (string, string, string[])>();
        if (!Godot.FileAccess.FileExists(Path)) return res;
        string text = string.Join("\n", Godot.FileAccess.GetFileAsString(Path).Split('\n').Where(l => !l.TrimStart().StartsWith("//")));
        var root = Json.ParseString(text);
        if (root.VariantType != Variant.Type.Dictionary) return res;
        var d = root.AsGodotDictionary();
        if (d.ContainsKey("sections"))
            foreach (var sec in d["sections"].AsGodotArray())
                foreach (var o in sec.AsGodotDictionary()["options"].AsGodotArray())
                {
                    var od = o.AsGodotDictionary();
                    string S(string k) => od.ContainsKey(k) ? od[k].AsString() : "";
                    var vals = od.ContainsKey("values") ? od["values"].AsGodotArray().Select(v => v.AsString()).ToArray() : Array.Empty<string>();
                    if (vals.Any(v => v.Contains('{'))) vals = Array.Empty<string>();   // placeholders: the page fills its own
                    res[S("key")] = (S("label"), S("desc"), vals);
                }
        if (d.ContainsKey("tips") && d["tips"].AsGodotArray().Count > 0) res["$tip"] = ("", d["tips"].AsGodotArray()[^1].AsString(), Array.Empty<string>());
        return res;
    }
}
