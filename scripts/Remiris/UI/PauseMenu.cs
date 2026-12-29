using Godot;
using Remiris.AI;
using Remiris.Core;

namespace Remiris.UI;

/// <summary>v5.6 pause menu (Framer mock): PAUSED - RESUME / SAVE GAME / LOAD / SETTINGS / QUIT TO TITLE. Esc / Start opens
/// it in game (the tree pauses); Esc / Circle / B backs out of sub-screens, then resumes. Cross / A confirms. Save Game opens the slot screen (manual
/// slots; the save rules are in SaveRules). Quit to Title asks first.</summary>
public partial class PauseMenu : CanvasLayer
{
    Control _root, _main, _confirm;
    Label _foot, _saveWhy;
    public Button Resume, SaveGame, LoadGame, Settings, QuitToTitle, ConfirmYes, ConfirmNo, ConfirmDesktop;
    public int DesktopQuits { get; private set; }
    public SaveSlotsScreen Slots { get; private set; }
    public SkillsPage SkillsUi { get; private set; }
    /// <summary>Combat overhaul (12/10): the kit of two martial styles.</summary>
    public KitPage KitUi { get; private set; }
    public Button KitButton;
    public Button JournalButton;
    /// <summary>12/13: Pause > WAIT (pass time).</summary>
    public WaitPage WaitUi { get; private set; }
    public Button WaitButton;
    public Button SkillsButton, TestGrounds, NotebookButton, MapButton, BoardButton, MerchantButton, PackButton, WorksButton;
    /// <summary>12/04: the work board (bounties), offered at a board (the Guard post by the Ring or a lit waystone).</summary>
    public WorkBoardPage BoardUi { get; private set; }
    public MerchantPage MerchantUi { get; private set; }
    /// <summary>12/04: the city's works ledger, at the Council Hall (Oriid's gold sink).</summary>
    public WorksPage WorksUi { get; private set; }
    public BlockPage BlockUi { get; private set; }   // 12/29 rebuilding districts
    public PackPage PackUi { get; private set; }
    public MapPage MapUi { get; private set; }
    public FieldBookPage NotebookUi { get; private set; }
    public Label TipLine { get; private set; }
    public SettingsMenu SettingsUi;   // the player's settings panel
    Image _thumb;
    public bool IsOpen => _root != null && _root.Visible;
    public bool ConfirmOpen => _confirm != null && _confirm.Visible;
    public int Opens { get; private set; }
    public string Footer => _foot?.Text ?? "";
    public string SaveRefusal => _saveWhy?.Text ?? "";
    public event System.Action Resumed;

    System.Func<bool> _menuCheck;
    public override void _EnterTree() { _menuCheck ??= () => IsInstanceValid(this) && (IsOpen || (PackUi?.IsOpen ?? false)); if (!UiKit.MenuChecks.Contains(_menuCheck)) UiKit.MenuChecks.Add(_menuCheck); }
    public override void _ExitTree() => UiKit.MenuChecks.Remove(_menuCheck);

    /// <summary>v10 polish: a page opened from the list (save slots, skills, notebook, map, settings) stands alone; the
    /// PAUSED list behind it steps back instead of showing through.</summary>
    public bool SubOpen => (Slots?.Visible ?? false) || (SkillsUi?.Visible ?? false) || (WaitUi?.Visible ?? false) || (KitUi?.Visible ?? false) || (NotebookUi?.Visible ?? false) || (MapUi?.Visible ?? false) || (SettingsUi?.IsOpen ?? false);
    public override void _Process(double delta)
    {
        if (_main != null && IsOpen) { bool show = !SubOpen; if (_main.Visible != show) _main.Visible = show; }
    }

    public override void _Ready()
    {
        Layer = 35;
        ProcessMode = ProcessModeEnum.Always;
        _root = new Control { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        _root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_root);
        _root.AddChild(UiKit.Backdrop(true));
        _main = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        _main.AddThemeConstantOverride("separation", UiKit.Floating ? 2 : 12);
        _root.AddChild(UiKit.Center(_main));
        _main.AddChild(UiKit.Text("PAUSED", 56, UiKit.Gold, true, HorizontalAlignment.Center));
        Resume = Add("RESUME", () => Close());
        SaveGame = Add("SAVE GAME", () => OpenSlots(SaveSlotsScreen.Mode.Save));
        _saveWhy = UiKit.Text("", 18, new Color(1f, 0.7f, 0.5f), false, HorizontalAlignment.Center);
        _main.AddChild(_saveWhy);
        LoadGame = Add("LOAD", () => OpenSlots(SaveSlotsScreen.Mode.Load));
        SkillsButton = Add("SKILLS", () => SkillsUi?.Open());   // v6 skills / attributes page
        KitButton = Add("KIT", () => KitUi?.Open());   // combat overhaul (Oriid 12/10): two martial styles, Sekiro-like loadout
        JournalButton = Add("JOURNAL", OpenJournal);   // audit 12/16: the quest list and the three meters were on the J key only
        NotebookButton = Add("NOTEBOOK", () => NotebookUi?.Open());   // v9: Field Grammar, Foe Codex, People
        MapButton = Add("MAP", () => MapUi?.Open());   // v9 world map thread 12/04: the drawn map and travel (M opens it)
        WaitButton = Add("WAIT", () => WaitUi?.Open(GetParent() as Remiris.Player.PlayerController));   // 12/13: pass time, only forward
        BoardButton = Add("WORK BOARD", OpenBoard);   // 12/04: bounties, at a board only
        PackButton = Add("PACK", OpenPack);   // 12/04: foe parts, armour to wear, trinkets
        MerchantButton = Add("TRADE", OpenMerchant);   // 12/04: the district's merchant, in a district only
        WorksButton = Add("CITY WORKS", OpenWorks);   // 12/04: fund the city's works, at the Council Hall only
        TestGrounds = Add("TEST GROUNDS", () => { _root.Visible = false; GetTree().Paused = false; SceneSwitcher.GoTestGrounds(GetTree()); });   // v6.2.1 (Oriid t97u)
        // TEST GROUNDS stays in every launch: Oriid asked for it (t97u)
        Settings = Add("SETTINGS", () => SettingsUi?.Open());
        QuitToTitle = Add("QUIT SESSION", () => OpenQuit());
        _foot = UiKit.Text("", 20, UiKit.GoldDim, false, HorizontalAlignment.Center);
        _main.AddChild(_foot);
        TipLine = UiKit.Text("", 18, UiKit.Muted, false, HorizontalAlignment.Center);
        TipLine.AutowrapMode = TextServer.AutowrapMode.WordSmart; TipLine.CustomMinimumSize = new Vector2(640, 0);
        _main.AddChild(TipLine);
        _main.AddChild(UiKit.Text("Quit Session asks first: unsaved progress since the last checkpoint is lost.", 17, UiKit.Muted, false, HorizontalAlignment.Center));
        // confirm
        _confirm = new Control { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        _confirm.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.6f) }; dim.SetAnchorsPreset(Control.LayoutPreset.FullRect); _confirm.AddChild(dim);
        var cp = UiKit.Panel(new Vector2(980, 320));
        var cv = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; cv.AddThemeConstantOverride("separation", 16);
        cp.AddChild(cv);
        cv.AddChild(UiKit.Text("QUIT SESSION?", 34, UiKit.Gold, true, HorizontalAlignment.Center));
        cv.AddChild(UiKit.Text("Unsaved progress since the last checkpoint is lost.", 22, UiKit.Ink, false, HorizontalAlignment.Center));
        var hb = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; hb.AddThemeConstantOverride("separation", 16);
        ConfirmNo = UiKit.MenuButton("STAY", new Vector2(220, 64), 20); ConfirmNo.Pressed += StayFromQuit;
        ConfirmYes = UiKit.MenuButton("QUIT TO TITLE", new Vector2(260, 64), 18); ConfirmYes.Pressed += () => DoQuitToTitle();
        ConfirmDesktop = UiKit.MenuButton("QUIT TO DESKTOP", new Vector2(280, 64), 18); ConfirmDesktop.Pressed += () => DoQuitToDesktop();
        hb.AddChild(ConfirmNo); hb.AddChild(ConfirmYes); hb.AddChild(ConfirmDesktop); cv.AddChild(hb);
        _confirm.AddChild(UiKit.Center(cp));
        _root.AddChild(_confirm);
        ConfirmNo.FocusNeighborRight = ConfirmYes.GetPath(); ConfirmNo.FocusNeighborLeft = ConfirmDesktop.GetPath();
        ConfirmYes.FocusNeighborLeft = ConfirmNo.GetPath(); ConfirmYes.FocusNeighborRight = ConfirmDesktop.GetPath();
        ConfirmDesktop.FocusNeighborLeft = ConfirmYes.GetPath(); ConfirmDesktop.FocusNeighborRight = ConfirmNo.GetPath();
        Slots = SaveSlotsScreen.Make();
        Slots.ThumbSource = () => _thumb;
        Slots.Back += () => { if (IsOpen) SaveGame.GrabFocus(); RefreshButtons(); };
        _root.AddChild(Slots);
        SkillsUi = SkillsPage.Make();
        SkillsUi.Back += () => { if (IsOpen) SkillsButton.GrabFocus(); };
        _root.AddChild(SkillsUi);
        KitUi = KitPage.Make();
        KitUi.Back += () => { if (IsOpen) KitButton.GrabFocus(); };
        _root.AddChild(KitUi);
        NotebookUi = FieldBookPage.Make();
        NotebookUi.Back += () => { if (IsOpen) NotebookButton.GrabFocus(); };
        _root.AddChild(NotebookUi);
        WaitUi = WaitPage.Make();
        WaitUi.Back += () => { if (IsOpen) WaitButton.GrabFocus(); };
        _root.AddChild(WaitUi);
        MapUi = MapPage.Make();
        MapUi.Back += () => { if (IsOpen) MapButton.GrabFocus(); };
        MapUi.Traveled += Close;
        _root.AddChild(MapUi);
        BoardUi = new WorkBoardPage { Name = "WorkBoard" };
        AddChild(BoardUi);
        MerchantUi = new MerchantPage { Name = "Merchant" };
        AddChild(MerchantUi);
        PackUi = new PackPage { Name = "Pack" };
        AddChild(PackUi);
        WorksUi = new WorksPage { Name = "Works" };
        AddChild(WorksUi);
        BlockUi = new BlockPage { Name = "BlockPage" };
        AddChild(BlockUi);
        var args = OS.GetCmdlineUserArgs();
        if (System.Array.IndexOf(args, "--open-map") >= 0)   // dev and shots: open the map once the world level has hooked it
            GetTree().CreateTimer(1.5, true, false, true).Timeout += () =>
            {
                if (System.Array.IndexOf(args, "--map-demo") >= 0) Remiris.Systems.WorldMap.Demo();
                Open(); MapUi.Open();
            };
    }

    Button Add(string text, System.Action a)
    {
        var b = UiKit.MenuButton(text, new Vector2(420, UiKit.Floating ? 50 : 72), 26);   // floating words sit closer: eleven rows fit 900 px (art 12/04)
        b.Pressed += () => { Remiris.Audio.AudioHooks.Play("ui_confirm"); a(); };
        _main.AddChild(b);
        return b;
    }

    public void Open()
    {
        if (IsOpen) return;
        _thumb = SaveSystem.GrabThumb();   // the frame before the menu covers it
        _root.Visible = true; _confirm.Visible = false; Slots.Visible = false;
        GetTree().Paused = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        Opens++;
        RefreshButtons();
        string tip = Remiris.Systems.LoadingTips.Pick();   // v9: a loading tip on every pause (the game has no loading screen)
        if (TipLine != null) TipLine.Text = string.IsNullOrEmpty(tip) ? "" : "Tip: " + tip;
        Resume.GrabFocus();
    }

    /// <summary>Close the pause and pin the board up (the board holds the player while it is open).</summary>
    public void OpenBoard()
    {
        Close();
        BoardUi?.Open(GetParent() as Remiris.Player.PlayerController);
        Remiris.Systems.Coaching.Say("work_board");   // 12/09 coaching reader: the first work-order board
    }

    public void OpenJournal()
    {
        Close();
        Remiris.Story.Campaign.Instance?.Journal?.Open();
    }

    public void OpenPack()
    {
        Close();
        PackUi?.Open(GetParent() as Remiris.Player.PlayerController);
    }

    public void OpenWorks()
    {
        Close();
        WorksUi?.Open(GetParent() as Remiris.Player.PlayerController);
    }

    public void OpenMerchant()
    {
        Close();
        MerchantUi?.Open(GetParent() as Remiris.Player.PlayerController);
    }

    public void RefreshButtons()
    {
        var why = SaveSystem.WhyNotHere();   // 12/04: the open world saves too; 12/09: and the campaign's chapters
        if (JournalButton != null) JournalButton.Visible = Remiris.Story.Campaign.Instance?.Journal != null;
        if (BoardButton != null) BoardButton.Visible = Remiris.Systems.Bounties.AtBoard?.Invoke() == true;
        if (WorksButton != null) WorksButton.Visible = Remiris.Systems.CityWorks.AtHall?.Invoke() == true;
        if (MerchantButton != null) MerchantButton.Visible = (Remiris.Systems.Merchants.Here?.Invoke() ?? "") != "";
        SaveGame.Disabled = why != SaveRules.Ok;
        _saveWhy.Text = why;
        _saveWhy.Visible = why != "";
        LoadGame.Disabled = !SaveSystem.AnyExists;
        var last = SaveSystem.Read(SaveSystem.Checkpoint);
        string ago = last == null ? "no checkpoint yet" : $"last checkpoint {Mathf.Max(0, (int)((System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() - last.SavedUnix) / 60))} min ago";
        _foot.Text = (SaveGame.Disabled ? "" : $"{Keys.North("F5")}  quick save  ·  ") + (Remiris.Levels.WorldSaves.Instance is { } wsv ? $"{wsv.LocationLine()}  ·  {ago}" : Remiris.Story.Campaign.Instance != null && IsInstanceValid(Remiris.Story.Campaign.Instance) ? $"The Lumen Ring  ·  {ago}" : Remiris.Core.DevFlag.On ? $"Core-loop test  ·  {ago}" : ago);   // v10: no test wording for a player
    }

    void OpenSlots(SaveSlotsScreen.Mode m) => Slots.Open(m);

    /// <summary>12/13 (Oriid: "quick save on one button"): F5 in play, or Triangle / Y on the PAUSED list.</summary>
    public string QuickSaveHere()
    {
        var why = SaveSystem.QuickSave();
        if (why == "") { Toasts.Show(Toasts.Kind.Saving); Remiris.Audio.AudioHooks.Play("save_done"); }
        _saveWhy.Text = why == "" ? "Quick saved" + (SaveSystem.LastNote.Length > 0 ? $"  ·  {SaveSystem.LastNote}" : "") : why;
        _saveWhy.Visible = true;
        return why;
    }
    /// <summary>F5 from play (not in a --dev run, where F5 is the AI debug view).</summary>
    public static string QuickSaveFromKey(SceneTree tree)
    {
        if (tree == null || tree.Paused || UiKit.AnyMenuOpen) return "menu";
        var why = SaveSystem.QuickSave();
        if (why == "") { Toasts.Show(Toasts.Kind.Saving); Remiris.Audio.AudioHooks.Play("save_done"); }
        else if (Remiris.Coop.PlayableRoster.Seat1(tree) is { } p) p.Post(why);
        return why;
    }

    public void Close()
    {
        if (!IsOpen) return;
        _root.Visible = false; Slots.Visible = false; _confirm.Visible = false; if (SkillsUi != null) SkillsUi.Visible = false; if (NotebookUi != null) NotebookUi.Visible = false; if (MapUi != null) MapUi.Visible = false; if (WaitUi != null) WaitUi.Visible = false;
        if (SettingsUi != null && SettingsUi.IsOpen) SettingsUi.Toggle();
        GetTree().Paused = false;
        Resumed?.Invoke();
    }

    void OpenQuit() { _confirm.Visible = true; ConfirmNo.GrabFocus(); }
    void StayFromQuit() { _confirm.Visible = false; QuitToTitle.GrabFocus(); }

    public void DoQuitToTitle()
    {
        _root.Visible = false;
        GetTree().Paused = false;
        SceneSwitcher.Instance?.LoadTitle();
    }

    /// <summary>Leaves the game. Tests set <see cref="TitleScreen.DryRun"/> so the process stays up.</summary>
    public void DoQuitToDesktop()
    {
        DesktopQuits++;
        _root.Visible = false;
        _confirm.Visible = false;
        GetTree().Paused = false;
        if (!TitleScreen.DryRun) GetTree().Quit();
    }

    public override void _Input(InputEvent e)
    {
        if (!IsOpen && MapUi != null && e.IsActionPressed(InputActions.Map) && !e.IsEcho() && Remiris.Systems.WorldMap.PlayerAt?.Invoke() != null)
        { Open(); MapUi.Open(); GetViewport().SetInputAsHandled(); return; }   // M opens the map straight from play (on the world level)
        if (!IsOpen || Slots.Visible || (SkillsUi != null && SkillsUi.Visible) || (NotebookUi != null && NotebookUi.Visible) || (MapUi != null && MapUi.Visible) || (WaitUi != null && WaitUi.Visible) || (SettingsUi != null && SettingsUi.IsOpen)) return;
        if (!_confirm.Visible && e is InputEventJoypadButton qb && qb.Pressed && qb.ButtonIndex == JoyButton.Y)
        { QuickSaveHere(); GetViewport().SetInputAsHandled(); return; }   // 12/13: Triangle / Y on the PAUSED list is quick save
        bool back = e.IsActionPressed(InputActions.Pause) || e is InputEventJoypadButton jb && jb.Pressed && jb.ButtonIndex == PadMap.MenuBack;
        if (!back) return;
        if (_confirm.Visible) StayFromQuit();
        else Close();
        GetViewport().SetInputAsHandled();
    }
}
