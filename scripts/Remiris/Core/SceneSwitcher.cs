using System.Linq;
using Godot;

namespace Remiris.Core;

/// <summary>
/// Autoload: F6 loads the core-loop test yard. F5 opens the AI debug view and does not load the plaza. Command line:
/// `-- --scene=plaza` or `-- --scene=yard`. (BootMenuCastTimeStreaming: "Boot can stay 'Play from plaza'"; a full
/// menu is post-Alpha.)
/// </summary>
public partial class SceneSwitcher : Node
{
    public const string PlazaPath = "res://scenes/lumen_ring_plaza.tscn";
    public const string YardPath = "res://scenes/main.tscn";
    public const string CoopYardPath = "res://scenes/coop_yard.tscn";   // v9 co-op prototype: shared view that splits
    public const string TitlePath = "res://scenes/title.tscn";   // v5.6 main scene: title screen (Dawn of Romance)
    /// <summary>Title and pause "TEST GROUNDS". The enclosed 300 m room on the yard scene. The 40 m Muster Yard stays at DebugRoom.ScenePath for its own checks.</summary>
    public const string TestGroundsPath = YardPath;
    /// <summary>Tests: record the requested scene instead of changing it.</summary>
    public static bool DryRun;
    public static int TestGroundsRequests { get; private set; }
    public static SceneSwitcher Instance { get; private set; }
    public string LastRequested { get; private set; } = "";
    bool _menuBoot;
    bool _menuBootWatch;
    int _menuBootFrames;

    public override void _Ready()
    {
        Instance = this;
        Remiris.Diagnostics.FlightRecorder.Boot();   // 12/11: always-on run log + crash report in the game folder (logs/)
        Remiris.Diagnostics.FrameClock.Boot(GetTree());
        PadMap.Apply();   // v6 (t75u): the pad layout lives in PadMap
        InputBindings.LoadOverrides();
        InputBindings.ClearPhysicalKey(InputActions.LoadPlaza, Key.F5);
        GameSettings.Load();   // v5.1 sprint / Embodiment modes, primary hand (v5.6: + GameOptions)
        ProcessMode = ProcessModeEnum.Always;
        Remiris.UI.MenuNav.Track(GetViewport());   // 12/11: remember the last focused control for the focus guard
        if (!GcPacer.Off) AddChild(new GcPacer { Name = "GcPacer" });   // v10 clean-up: short, frequent GC pauses instead of rare long ones
        GameOptions.Apply(GetTree());
        GetTree().NodeAdded += n => { if (n is WorldEnvironment) Callable.From(() => GameOptions.ApplyBrightness(GetTree().Root)).CallDeferred(); };
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            if (a == "--scene=plaza") CallDeferred(MethodName.Load, PlazaPath);
            if (a == "--scene=yard") CallDeferred(MethodName.Load, YardPath);
            if (a == "--menu-boot") _menuBoot = true;
            if (a == "--elements") CallDeferred(MethodName.Load, Remiris.Debugging.ElementsSandbox.ScenePath);   // v9 world chemistry sandbox (OPTION)
            if (a == "--chem-bench") Callable.From(() => { GD.Print("[chem-bench] " + Remiris.World.ElementPerf.Run(GetTree().Root)); GD.Print("[chem-bench] again " + Remiris.World.ElementPerf.Run(GetTree().Root, seed: 11)); GetTree().Quit(); }).CallDeferred();   // v9 world chemistry CPU bench (OPTION)
            if (a == "--vfx-bench") Callable.From(() => GetTree().ChangeSceneToNode(new Remiris.Vfx.VfxBench { Name = "VfxBench" })).CallDeferred();   // v9 VFX budget bench (OPTION)
            if (a.StartsWith("--level=")) CallDeferred(MethodName.Load, Remiris.Levels.BlockoutScene.ScenePath);   // v9.0 M5 block-outs (OPTION)
            if (a.StartsWith("--trial=") && int.TryParse(a.Substring(8), out int trial))
            {
                Remiris.Story.Campaign.PendingTrial = trial;
                Remiris.Story.Campaign.PendingChapter = "3";
                CallDeferred(MethodName.Load, PlazaPath);
            }
            if (a.StartsWith("--road="))
            {   // 12/30: straight onto the road before a labyrinth (--road=hoarfrost; Campaign.RoadFights)
                Remiris.Story.Campaign.PendingRoad = a["--road=".Length..];
                Remiris.Story.Campaign.PendingChapter = Remiris.Story.Campaign.PendingRoad == "draw" ? "3" : "quest:q_lab_" + Remiris.Story.Campaign.PendingRoad;
                CallDeferred(MethodName.Load, PlazaPath);
            }
            if (a.StartsWith("--chapter="))
            {
                Remiris.Story.Campaign.PendingChapter = a.Substring("--chapter=".Length);
                CallDeferred(MethodName.Load, PlazaPath);
            }
            if (a == "--lockdown")
            {
                Remiris.Story.LockdownDay1.Pending = true;
                CallDeferred(MethodName.Load, PlazaPath);
            }
            if (a == "--new-game")
            {   // dev: what NEW GAME does, straight from launch (pictures of the opening; scripts/dev/shot.sh)
                Remiris.Story.Campaign.PendingChapter = Remiris.UI.TitleScreen.NewGameChapter;
                // --origin=family|orphan|escaped: the title's third New Game step (12/16), so bots can play each opening
                if (OS.GetCmdlineUserArgs().FirstOrDefault(o => o.StartsWith("--origin=")) is { } origin) Remiris.Story.Campaign.PendingOrigin = origin["--origin=".Length..];
                CallDeferred(MethodName.Load, PlazaPath);
            }
            if (a == "--coop-yard") CallDeferred(MethodName.Load, CoopYardPath);   // v9 co-op prototype (OPTION)
        }
        PlaythroughSeed.Boot();
        Remiris.Debugging.SessionLog.Boot();
        Remiris.Debugging.DevTools.Boot(GetTree());
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest) Remiris.Diagnostics.FlightRecorder.Note("exit", "window closed");
    }

    public override void _ExitTree()
    {
        Remiris.Diagnostics.FlightRecorder.Shutdown();
        Remiris.Debugging.SessionLog.Shutdown();
        base._ExitTree();
    }

    public override void _Input(InputEvent e)
    {
        InputDevice.Note(e);   // v5.6: last-used device for the HUD prompts
        Remiris.Diagnostics.FlightRecorder.OnInput(e);
        Remiris.UI.MenuNav.Feed(e);   // 12/11: held D-pad / stick for grid menus (tap = one step, hold = repeat)
        // menus overhaul 12/11 (Oriid: "the controller just stopped responding, but the keyboard and mouse did work. I changed
        // to a different menu, and then the controller controls came back"): a menu whose focused row hid itself had no focus
        // left, so D-pad and stick moved nothing. The first press now puts focus back on the nearest live control.
        if (Remiris.UI.MenuNav.Guard(GetViewport(), e)) GetViewport().SetInputAsHandled();
    }

    public override void _Process(double delta)
    {
        if (Input.IsActionJustPressed(InputActions.AiDebugView))
        {   // 12/13: F5 is quick save for a player; a --dev run (and the tests) keep it as the AI debug view
            if (DevFlag.On) Remiris.AI.AiDebugOverlay.Toggle();
            else Remiris.UI.PauseMenu.QuickSaveFromKey(GetTree());
        }
        Remiris.Diagnostics.FlightRecorder.Tick(GetTree());
        DisplayPreview.Tick((float)delta);
        Remiris.Debugging.SessionLog.Tick((float)delta);
        Remiris.Debugging.DevTools.Tick(GetTree(), (float)delta);
        if (!DisplayPreview.Active) GameOptions.FollowMonitor();
        InputDevice.Tick((float)delta);
        // 12/11: a pad that drops out (light goes dark) sets NeedsRearm, which only cleared in the player's physics tick, so a
        // drop-out on the title or under a paused menu could leave the pad muted. The autoload always runs: rearm here too.
        if (InputDevice.NeedsRearm && GetTree().Paused) InputDevice.TickRearm(!AnyPadButtonDown());   // in play the player's tick owns it
        if (_menuBoot)
        {
            _menuBootFrames++;
            var title = Remiris.UI.TitleScreen.Instance;
            if (title?.TestGrounds != null)
            {
                _menuBoot = false;
                _menuBootWatch = true;
                _menuBootFrames = 0;
                title.TestGrounds.GrabFocus();
                title.TestGrounds.EmitSignal(Godot.BaseButton.SignalName.Pressed);
            }
            else if (_menuBootFrames > 120)
            {
                _menuBoot = false;
                MenuBootReport.Write(GetTree(), "no-title", false, false, Vector3.Zero);
            }
        }
        else if (_menuBootWatch && !MenuBootReport.Reported && ++_menuBootFrames > 180)
            MenuBootReport.Write(GetTree(), GetTree().CurrentScene?.SceneFilePath ?? "timeout", false, false, Vector3.Zero);
    }

    static bool AnyPadButtonDown()
    {
        var pads = new System.Collections.Generic.HashSet<int>(Input.GetConnectedJoypads()) { 0 };
        foreach (var pad in pads)
            for (int b = 0; b < (int)JoyButton.SdlMax; b++) if (Input.IsJoyButtonPressed(pad, (JoyButton)b)) return true;
        return false;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e.IsActionPressed(InputActions.LoadTestYard)) Load(YardPath);
    }

    public static string PathFor(string action) => action == InputActions.LoadPlaza ? PlazaPath : action == InputActions.LoadTestYard ? YardPath : null;

    /// <summary>v5.6 Quit to Title.</summary>
    /// <summary>Title and pause TEST GROUNDS open the enclosed test room. They do not load the old 40 m Debug Room.</summary>
    public static void GoTestGrounds(SceneTree tree)
    {
        TestGroundsRequests++;
        if (!DryRun) Remiris.Debugging.TestRoom.GodOnArrive = true;   // 12/11: the player's test world starts in God mode
        Remiris.UI.DebugMenu.PendingCheckpoint = null;
        if (Instance != null) Instance.Load(TestGroundsPath); else if (!DryRun) tree.ChangeSceneToFile(TestGroundsPath);
    }

    public void LoadTitle() { GetTree().Paused = false; Load(TitlePath); }

    public void Load(string path)
    {
        LastRequested = path;
        GetTree().Paused = false;
        Remiris.Feedback.WorldFreeze.Reset();
        Remiris.Debugging.SessionLog.Scene(path);
        if (DryRun) return;
        Remiris.Diagnostics.FlightRecorder.SceneRequested(path);
        // festival scenes lane 12/11: a campaign start or a save load is covered until the start is built (UI/LoadVeil)
        if (path == PlazaPath && (Remiris.Story.Campaign.PendingChapter != null || SaveSystem.Pending != null)) { Remiris.UI.LoadVeil.Cover(GetTree(), "campaign"); ChangeUnderCover(path); return; }
        _covered++; GetTree().ChangeSceneToFile(path);
    }

    int _covered;
    /// <summary>01/01: the old scene stands still for two frames so that the cover is drawn, then the world is swapped. It was swapped in the
    /// frame that raised the cover, so loading a save left the last picture of the fight standing for some four seconds.</summary>
    async void ChangeUnderCover(string path)
    {
        int mine = ++_covered; var tree = GetTree();
        if (tree.CurrentScene is { } old) old.ProcessMode = ProcessModeEnum.Disabled;
        for (int i = 0; i < 2; i++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        if (mine == _covered) tree.ChangeSceneToFile(path);
    }
}

/// <summary>Used by <c>--menu-boot</c>. The project starts on the title, the real TEST GROUNDS button runs, and the loaded scene records what was built.</summary>
public static class MenuBootReport
{
    public static string Path => System.IO.Path.Combine(OS.GetUserDataDir(), "menu-boot.txt");
    public static bool Reported { get; private set; }

    public static void Write(SceneTree tree, string scene, bool shell, bool kiosk, Vector3 pos)
    {
        if (Reported) return;
        Reported = true;
        bool muster = tree.Root.FindChild("MusterYard", true, false) != null;
        bool hub = tree.Root.FindChild("HubPad", true, false) != null;
        bool ceiling = tree.Root.FindChild("RoomCeiling", true, false) != null;
        bool ok = !muster && !hub && shell && ceiling && kiosk && scene != null && scene.EndsWith("main.tscn");
        var text = $"scene={scene}\nmuster={muster}\nhub={hub}\nshell={shell && ceiling}\nkiosk={kiosk}\npos={pos.X:0.00},{pos.Y:0.00},{pos.Z:0.00}\nok={ok}\n";
        try { System.IO.File.WriteAllText(Path, text); }
        catch (System.Exception ex) { GD.PushWarning($"[menu-boot] could not write {Path}: {ex.Message}"); }
        GD.Print("[menu-boot] " + text.Replace("\n", " | "));
        tree.Quit(ok ? 0 : 1);
    }
}
