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
    /// <summary>v6.2.1 (Oriid t97u / t101u) "Test Grounds" menu entry. ONE constant: DebugRoom scene, which now builds the
    /// Muster Yard districts around the phase-1 hub/duel anchors. Swap this path only if the Muster Yard ever moves scenes.</summary>
    public const string TestGroundsPath = Remiris.Debugging.DebugRoom.ScenePath;
    public const string TestGroundsCheckpoint = "Checkpoint_DbgHub";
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
    /// <summary>v6.2.1: Test Grounds (title + pause menu) = the same path as F2 -> Debug Room, landing on the hub.</summary>
    public static void GoTestGrounds(SceneTree tree)
    {
        TestGroundsRequests++;
        Remiris.UI.DebugMenu.PendingCheckpoint = TestGroundsCheckpoint;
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
