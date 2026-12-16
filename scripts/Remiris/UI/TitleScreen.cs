using Godot;
using Remiris.AI;
using Remiris.Core;

namespace Remiris.UI;

/// <summary>v5.6 title screen (the main scene): the Dawn of Romance logo over Framer's festival art; NEW GAME / CONTINUE /
/// LOAD / SETTINGS / QUIT. New Game -> difficulty pick -> weapon hand pick (v9) -> the Lumen Ring plaza, Calm Festival first. Continue = the newest
/// save; Load = the slot screen. F6 still jumps to the test room (dev). F5 does nothing.</summary>
public partial class TitleScreen : Control
{
    public static TitleScreen Instance { get; private set; }
    public Button NewGame, Continue, Load, Settings, Quit, TestGrounds, NewLife;
    public DifficultyPicker Difficulty { get; private set; }
    /// <summary>v9 front end: New Game's second step (right- or left-handed).</summary>
    public HandednessPicker Handed { get; private set; }
    public OriginPicker Origin { get; private set; }
    public SettingsMenu SettingsUi { get; private set; }
    public SaveSlotsScreen Slots { get; private set; }
    public Label Footer { get; private set; }
    public Label CrashLine { get; private set; }
    /// <summary>v9 front end: what Continue will load (place, purse, date), beside the button.</summary>
    public Label ContinueLine { get; private set; }
    public Control Menu { get; private set; }
    /// <summary>v9 front-end art: the live dusk backdrop (null in greybox or with Live off).</summary>
    public TitleDiorama Diorama { get; private set; }
    /// <summary>Use the live backdrop when the art set is there (off = Framer's painted picture).</summary>
    public static bool Live = true;
    public bool Started { get; private set; }
    /// <summary>Tests: don't change scene on New Game / Continue (records the request instead).</summary>
    public static bool DryRun;
    public string LastRequest { get; private set; } = "";

    public override void _EnterTree() => Instance = this;
    public override void _ExitTree() { if (Instance == this) Instance = null; }

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        if (GetWindow() is Window w) w.Title = GameTitle.Window;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        var bg = new TextureRect { Texture = UiKit.Tex("res://textures/title/title_bg.png"), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, MouseFilter = MouseFilterEnum.Ignore };
        bg.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(bg);
        // v9 front-end art (art thread 12/04): the live dusk Ring behind the menu when the art set is there
        Diorama = Live ? TitleDiorama.Make() : null;
        if (Diorama != null)
        {
            AddChild(Diorama); bg.Visible = false;
            AddChild(UiKit.Haze(true));
        }
        var logo = new TextureRect { Texture = UiKit.Tex("res://textures/title/logo_lockup.png"), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspect, Position = new Vector2(10, 10), Size = new Vector2(680, 350), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(logo);
        var vb = new VBoxContainer { Position = new Vector2(150, 380) }; vb.AddThemeConstantOverride("separation", 10);
        Menu = vb;
        AddChild(vb);
        NewGame = Add(vb, "NEW GAME", OnNewGame);
        Continue = Add(vb, "CONTINUE", OnContinue);
        NewLife = Add(vb, "NEW LIFE", OnNewLife);   // 12/13: New Game+ from the soul a finished run left (Campaign.KeepSoul)
        ContinueLine = UiKit.Text("", 20, UiKit.Muted); ContinueLine.Position = new Vector2(420, 22); ContinueLine.MouseFilter = MouseFilterEnum.Ignore;
        Continue.AddChild(ContinueLine);
        Load = Add(vb, "LOAD", () => Slots.Open(SaveSlotsScreen.Mode.Load));
        TestGrounds = Add(vb, "TEST GROUNDS", () => { LastRequest = "testgrounds"; SceneSwitcher.GoTestGrounds(GetTree()); });   // v6.2.1 (Oriid t97u)
        // TEST GROUNDS stays on the title in every launch: Oriid asked for it (t97u). Only the F6 hint is dev-only.
        Settings = Add(vb, "SETTINGS", () => SettingsUi.Open());
        Quit = Add(vb, "QUIT", () => { LastRequest = "quit"; if (!DryRun) GetTree().Quit(); });
        Footer = UiKit.Text(Remiris.Core.DevFlag.On ? $"alpha build {GameTitle.Build}  ·  Festival Prologue  ·  working title, not final" : $"alpha build {GameTitle.Build}", 20, UiKit.Muted);
        Footer.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft); Footer.OffsetLeft = 40; Footer.OffsetTop = -50; Footer.OffsetBottom = -16; Footer.OffsetRight = 900;
        AddChild(Footer);
        if (Remiris.Diagnostics.FlightRecorder.LastCrashReport.Length > 0)
        {   // stability lane 12/11: the last run did not close cleanly; say where its report is
            CrashLine = UiKit.Text("The game closed unexpectedly last time. A crash report was saved: logs/" + System.IO.Path.GetFileName(Remiris.Diagnostics.FlightRecorder.LastCrashReport), 18, UiKit.Gold);
            CrashLine.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft); CrashLine.OffsetLeft = 40; CrashLine.OffsetTop = -80; CrashLine.OffsetBottom = -52; CrashLine.OffsetRight = 1100;
            AddChild(CrashLine);
        }
        var hint = UiKit.Text("↑ ↓ choose  ·  E / A / Enter select" + (Remiris.Core.DevFlag.On ? "  ·  F6 test room (dev)" : ""), 18, UiKit.GoldDim);
        hint.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight); hint.OffsetLeft = -720; hint.OffsetRight = -30; hint.OffsetTop = -46; hint.OffsetBottom = -16;
        hint.HorizontalAlignment = HorizontalAlignment.Right;
        AddChild(hint);
        Difficulty = DifficultyPicker.Make();
        Difficulty.Chosen += _ => Handed.Open();   // v9 front end: difficulty, then the weapon hand, then the run
        Difficulty.Cancelled += () => NewGame.GrabFocus();
        AddChild(Difficulty);
        Handed = HandednessPicker.Make();
        Handed.Chosen += _ => Origin.Open();   // Oriid's card 12/16: then where the player wakes
        Handed.Cancelled += () => Difficulty.Open();   // back goes one step back
        AddChild(Handed);
        Origin = OriginPicker.Make();
        Origin.Chosen += o => { Remiris.Story.Campaign.PendingOrigin = o; StartNewGame(); };
        Origin.Cancelled += () => Handed.Open();
        AddChild(Origin);
        Slots = SaveSlotsScreen.Make();
        Slots.Back += () => Load.GrabFocus();
        Slots.Loaded += () => { Started = true; LastRequest = "load"; };
        AddChild(Slots);
        var layer = new CanvasLayer { Layer = 40 };
        AddChild(layer);
        SettingsUi = new SettingsMenu { Name = "SettingsMenu" };
        layer.AddChild(SettingsUi);
        SettingsUi.Closed += () => Settings.GrabFocus();
        SettingsUi.OpenSaveSlots += () => { SettingsUi.Close(); Slots.Open(SaveSlotsScreen.Mode.Load); };
        RefreshButtons();
        Remiris.Audio.TitleSound.Attach(this);   // sound pass 12/10: the dusk air and the title theme
        NewGame.GrabFocus();
        _logo = logo;
        GetViewport().SizeChanged += FitToScreen;
        FitToScreen();
    }

    TextureRect _logo;

    /// <summary>The menu is laid out for 1600 x 900. On a smaller window (Steam Deck 1280 x 800, a 720p window) the
    /// buttons ran off the bottom and the footer sat on TEST GROUNDS. Scale the logo and menu down to fit, never up.</summary>
    void FitToScreen()
    {
        if (!IsInsideTree() || Menu == null) return;
        var vp = GetViewportRect().Size;
        float s = Mathf.Min(1f, Mathf.Min(vp.X / 1600f, (vp.Y - 70f) / (900f - 70f)));
        if (_logo != null) _logo.Scale = Vector2.One * s;
        Menu.Scale = Vector2.One * s;
        Menu.Position = new Vector2(150f * s, 380f * s);
    }

    Button Add(VBoxContainer vb, string text, System.Action a)
    {
        var b = UiKit.MenuButton(text, new Vector2(400, 70), 28);
        b.Pressed += () => { Remiris.Audio.AudioHooks.Play("ui_confirm"); a(); };
        b.FocusEntered += () => Remiris.Audio.AudioHooks.Play("ui_move");
        vb.AddChild(b);
        return b;
    }

    public void RefreshButtons()
    {
        var latest = SaveSystem.Latest;
        Continue.Disabled = latest == null;
        if (ContinueLine != null) ContinueLine.Text = latest == null ? "" : $"{latest.Location}{(latest.PurseMarks > 0 ? $"  ·  {latest.PurseMarks:N0} marks" : "")}  ·  {latest.DateLine}";
        Load.Disabled = !SaveSystem.AnyExists;
        if (NewLife != null) NewLife.Visible = Remiris.Levels.Rebirth.Read() != null;
    }

    void OnNewGame() { Remiris.Story.Campaign.PendingRebirth = null; Difficulty.Open(); }

    /// <summary>NEW LIFE: the next life from the soul on disk (the regression). The usual picks, then the Festival night with
    /// the soul applied before it starts (PlazaBoot), so the knowledge ledger and Remember come with it.</summary>
    void OnNewLife()
    {
        var soul = Remiris.Levels.Rebirth.Read();
        if (soul == null) return;
        Remiris.Story.Campaign.PendingRebirth = soul;
        Difficulty.Open();
    }

    /// <summary>The campaign chapter New Game starts at: the Festival prologue on the Festival course.</summary>
    public const string NewGameChapter = "festival";

    public void StartNewGame()
    {
        Started = true; LastRequest = "new";
        StoryFlags.Clear();
        if (Remiris.Story.Campaign.PendingOrigin is { Length: > 0 } origin) Remiris.Story.WorldState.Set("origin", origin);   // PlazaBoot sets it again after a rebirth's soul goes in
        // v10: New Game opens the campaign's Festival prologue (the Festival course), then Lockdown and Act 1
        Remiris.Story.Campaign.PendingChapter = NewGameChapter;
        if (DryRun) { Remiris.Story.Campaign.PendingChapter = null; return; }
        SceneSwitcher.Instance?.Load(SceneSwitcher.PlazaPath);
    }

    void OnContinue()
    {
        var s = SaveSystem.Latest;
        if (s == null) return;
        Started = true; LastRequest = "continue:" + s.Slot;
        if (DryRun) return;
        SaveSystem.Load(s.Slot, GetTree());
    }

    /// <summary>v9 front-end art: while a sub-screen (New Game's picks, the save ledger, settings) is up, the title's own
    /// words step back so they don't show through it; the live Ring keeps drifting behind.</summary>
    public bool SubOpen => Difficulty.Visible || Handed.Visible || Origin.Visible || Slots.Visible || SettingsUi.IsOpen;

    public override void _Process(double delta)
    {
        bool show = !SubOpen;
        if (Menu != null && Menu.Visible != show) { Menu.Visible = show; if (_logo != null) _logo.Visible = show; if (Footer != null) Footer.Visible = show; if (CrashLine != null) CrashLine.Visible = show; }
    }

    public override void _Input(InputEvent e)
    {
        if (Difficulty.Visible || Handed.Visible || Origin.Visible || Slots.Visible || SettingsUi.IsOpen) return;
        if (e is InputEventKey k && k.Pressed && !k.Echo && k.PhysicalKeycode == Key.E && GetViewport().GuiGetFocusOwner() is Button b && !b.Disabled)
        { b.EmitSignal(BaseButton.SignalName.Pressed); GetViewport().SetInputAsHandled(); }
    }
}
