using Godot;
using Remiris.AI;
using Remiris.Core;

namespace Remiris.UI;

/// <summary>v5.6 pause menu (Framer mock): PAUSED - RESUME / SAVE GAME / LOAD / SETTINGS / QUIT TO TITLE. Esc / Start opens
/// it in game (the tree pauses); Esc / B backs out of sub-screens, then resumes. Save Game opens the slot screen (manual
/// slots; the save rules are in SaveRules). Quit to Title asks first.</summary>
public partial class PauseMenu : CanvasLayer
{
    Control _root, _main, _confirm;
    Label _foot, _saveWhy;
    public Button Resume, SaveGame, LoadGame, Settings, QuitToTitle, ConfirmYes, ConfirmNo;
    public SaveSlotsScreen Slots { get; private set; }
    public SkillsPage SkillsUi { get; private set; }
    public Button SkillsButton, TestGrounds;
    public SettingsMenu SettingsUi;   // the player's settings panel
    Image _thumb;
    public bool IsOpen => _root != null && _root.Visible;
    public bool ConfirmOpen => _confirm != null && _confirm.Visible;
    public int Opens { get; private set; }
    public string Footer => _foot?.Text ?? "";
    public string SaveRefusal => _saveWhy?.Text ?? "";
    public event System.Action Resumed;

    public override void _Ready()
    {
        Layer = 35;
        ProcessMode = ProcessModeEnum.Always;
        _root = new Control { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        _root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_root);
        _root.AddChild(UiKit.Backdrop(true));
        _main = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        _main.AddThemeConstantOverride("separation", 12);
        _root.AddChild(UiKit.Center(_main));
        _main.AddChild(UiKit.Text("PAUSED", 56, UiKit.Gold, true, HorizontalAlignment.Center));
        Resume = Add("RESUME", () => Close());
        SaveGame = Add("SAVE GAME", () => OpenSlots(SaveSlotsScreen.Mode.Save));
        _saveWhy = UiKit.Text("", 18, new Color(1f, 0.7f, 0.5f), false, HorizontalAlignment.Center);
        _main.AddChild(_saveWhy);
        LoadGame = Add("LOAD", () => OpenSlots(SaveSlotsScreen.Mode.Load));
        SkillsButton = Add("SKILLS", () => SkillsUi?.Open());   // v6 skills / attributes page
        TestGrounds = Add("TEST GROUNDS", () => { _root.Visible = false; GetTree().Paused = false; SceneSwitcher.GoTestGrounds(GetTree()); });   // v6.2.1 (Oriid t97u)
        Settings = Add("SETTINGS", () => SettingsUi?.Open());
        QuitToTitle = Add("QUIT TO TITLE", () => { _confirm.Visible = true; ConfirmNo.GrabFocus(); });
        _foot = UiKit.Text("", 20, UiKit.GoldDim, false, HorizontalAlignment.Center);
        _main.AddChild(_foot);
        _main.AddChild(UiKit.Text("Quit to Title asks first: unsaved progress since the last checkpoint is lost.", 17, UiKit.Muted, false, HorizontalAlignment.Center));
        // confirm
        _confirm = new Control { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        _confirm.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.6f) }; dim.SetAnchorsPreset(Control.LayoutPreset.FullRect); _confirm.AddChild(dim);
        var cp = UiKit.Panel(new Vector2(760, 300));
        var cv = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; cv.AddThemeConstantOverride("separation", 16);
        cp.AddChild(cv);
        cv.AddChild(UiKit.Text("QUIT TO TITLE?", 34, UiKit.Gold, true, HorizontalAlignment.Center));
        cv.AddChild(UiKit.Text("Unsaved progress since the last checkpoint is lost.", 22, UiKit.Ink, false, HorizontalAlignment.Center));
        var hb = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; hb.AddThemeConstantOverride("separation", 20);
        ConfirmYes = UiKit.MenuButton("QUIT", new Vector2(240, 64), 22); ConfirmYes.Pressed += () => DoQuitToTitle();
        ConfirmNo = UiKit.MenuButton("STAY", new Vector2(240, 64), 22); ConfirmNo.Pressed += () => { _confirm.Visible = false; QuitToTitle.GrabFocus(); };
        hb.AddChild(ConfirmNo); hb.AddChild(ConfirmYes); cv.AddChild(hb);
        _confirm.AddChild(UiKit.Center(cp));
        _root.AddChild(_confirm);
        Slots = SaveSlotsScreen.Make();
        Slots.ThumbSource = () => _thumb;
        Slots.Back += () => { if (IsOpen) SaveGame.GrabFocus(); RefreshButtons(); };
        _root.AddChild(Slots);
        SkillsUi = SkillsPage.Make();
        SkillsUi.Back += () => { if (IsOpen) SkillsButton.GrabFocus(); };
        _root.AddChild(SkillsUi);
    }

    Button Add(string text, System.Action a)
    {
        var b = UiKit.MenuButton(text, new Vector2(420, 72), 26);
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
        Resume.GrabFocus();
    }

    public void RefreshButtons()
    {
        var pd = PrologueDirector.Instance;
        var why = SaveRules.Why(pd);
        SaveGame.Disabled = why != SaveRules.Ok;
        _saveWhy.Text = why;
        _saveWhy.Visible = why != "";
        LoadGame.Disabled = !SaveSystem.AnyExists;
        var last = SaveSystem.Read(SaveSystem.Checkpoint);
        string ago = last == null ? "no checkpoint yet" : $"last checkpoint {Mathf.Max(0, (int)((System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() - last.SavedUnix) / 60))} min ago";
        _foot.Text = pd != null && IsInstanceValid(pd) && pd.Active ? $"{pd.LocationLine}  ·  {ago}" : $"Core-loop test  ·  {ago}";
    }

    void OpenSlots(SaveSlotsScreen.Mode m) => Slots.Open(m);

    public void Close()
    {
        if (!IsOpen) return;
        _root.Visible = false; Slots.Visible = false; _confirm.Visible = false; if (SkillsUi != null) SkillsUi.Visible = false;
        if (SettingsUi != null && SettingsUi.IsOpen) SettingsUi.Toggle();
        GetTree().Paused = false;
        Resumed?.Invoke();
    }

    public void DoQuitToTitle()
    {
        _root.Visible = false;
        GetTree().Paused = false;
        SceneSwitcher.Instance?.LoadTitle();
    }

    public override void _Input(InputEvent e)
    {
        if (!IsOpen || Slots.Visible || (SkillsUi != null && SkillsUi.Visible) || (SettingsUi != null && SettingsUi.IsOpen)) return;
        bool back = e.IsActionPressed(InputActions.Pause) || e is InputEventJoypadButton jb && jb.Pressed && jb.ButtonIndex == PadMap.MenuBack;
        if (!back) return;
        if (_confirm.Visible) { _confirm.Visible = false; QuitToTitle.GrabFocus(); }
        else Close();
        GetViewport().SetInputAsHandled();
    }
}
