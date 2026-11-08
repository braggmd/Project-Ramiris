using Godot;

namespace Remiris.Core;

/// <summary>
/// Autoload: F5 loads the Lumen Ring plaza (Alpha 0 graybox), F6 the core-loop test yard. Command line:
/// `-- --scene=plaza` or `-- --scene=yard`. (BootMenuCastTimeStreaming: "Boot can stay 'Play from plaza'"; a full
/// menu is post-Alpha.)
/// </summary>
public partial class SceneSwitcher : Node
{
    public const string PlazaPath = "res://scenes/lumen_ring_plaza.tscn";
    public const string YardPath = "res://scenes/main.tscn";
    public const string TitlePath = "res://scenes/title.tscn";   // v5.6 main scene: title screen (Dawn of Romance)
    /// <summary>Title and pause "TEST GROUNDS". The enclosed 300 m room on the yard scene. The 40 m Muster Yard stays at DebugRoom.ScenePath for its own checks.</summary>
    public const string TestGroundsPath = YardPath;
    /// <summary>Tests: record the requested scene instead of changing it.</summary>
    public static bool DryRun;
    public static int TestGroundsRequests { get; private set; }
    public static SceneSwitcher Instance { get; private set; }
    public string LastRequested { get; private set; } = "";

    public override void _Ready()
    {
        Instance = this;
        PadMap.Apply();   // v6 (t75u): the pad layout lives in PadMap
        InputBindings.LoadOverrides();
        GameSettings.Load();   // v5.1 sprint / Embodiment modes, primary hand (v5.6: + GameOptions)
        ProcessMode = ProcessModeEnum.Always;
        GameOptions.Apply(GetTree());
        GetTree().NodeAdded += n => { if (n is WorldEnvironment) Callable.From(() => GameOptions.ApplyBrightness(GetTree().Root)).CallDeferred(); };
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            if (a == "--scene=plaza") CallDeferred(MethodName.Load, PlazaPath);
            if (a == "--scene=yard") CallDeferred(MethodName.Load, YardPath);
        }
    }

    public override void _Input(InputEvent e) => InputDevice.Note(e);   // v5.6: last-used device for the HUD prompts

    public override void _Process(double delta)
    {
        DisplayPreview.Tick((float)delta);
        if (!DisplayPreview.Active) GameOptions.FollowMonitor();
        InputDevice.Tick((float)delta);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e.IsActionPressed(InputActions.LoadPlaza)) Load(PlazaPath);
        else if (e.IsActionPressed(InputActions.LoadTestYard)) Load(YardPath);
    }

    public static string PathFor(string action) => action == InputActions.LoadPlaza ? PlazaPath : action == InputActions.LoadTestYard ? YardPath : null;

    /// <summary>v5.6 Quit to Title.</summary>
    /// <summary>Title and pause TEST GROUNDS open the enclosed test room. They do not load the old 40 m Debug Room.</summary>
    public static void GoTestGrounds(SceneTree tree)
    {
        TestGroundsRequests++;
        Remiris.UI.DebugMenu.PendingCheckpoint = null;
        if (Instance != null) Instance.Load(TestGroundsPath); else if (!DryRun) tree.ChangeSceneToFile(TestGroundsPath);
    }

    public void LoadTitle() { GetTree().Paused = false; Load(TitlePath); }

    public void Load(string path)
    {
        LastRequested = path;
        GetTree().Paused = false;
        Remiris.Feedback.Hitstop.Reset();
        if (DryRun) return;
        GetTree().ChangeSceneToFile(path);
    }
}
