using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    async Task AiMenuShots()
    {
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var room = _main.GetNode<Remiris.Debugging.TestRoom>("TestRoom");
        room.EnsureShell();
        room.Select("bay");
        var light = new DirectionalLight3D { RotationDegrees = new Vector3(-50f, 20f, 0f), LightEnergy = 1.4f };
        _main.AddChild(light);
        var feet = Remiris.Debugging.TestRoom.BayOrigin + new Vector3(62f, 0.4f, 24f);
        P.Movement.Teleport(feet + new Vector3(0f, 0f, 8f), Mathf.Pi);
        for (int i = 0; i < 8; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        P.DebugUi.Toggle();
        for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        SaveBay("n7_f2_ai.png");

        P.DebugUi.Toggle();
        var foe = EnemyAI.Spawn(_main, "handler", feet, Mathf.Pi);
        DebugSettings.AiFocusId = (ulong)foe.GetInstanceId();
        AiDebugOverlay.SetShown(true);
        LiveBrain.SetScare(foe, 0.7f, 1f, 0f);
        LiveBrain.Command(foe, "duel");
        for (int i = 0; i < 8; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        var cam = new Camera3D { Current = true, Fov = 42f };
        _main.AddChild(cam);
        cam.GlobalPosition = feet + new Vector3(0.4f, 2.4f, 5.2f);
        cam.LookAt(feet + new Vector3(0f, 1.2f, 0f), Vector3.Up);
        for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        SaveBay("n7_f5_selected.png");
        GD.Print($"[ai-shot] cone={foe.ConeDrawn} tag={LiveBrain.TagOf(foe)} overlay={AiDebugOverlay.IsShown}");
    }
}
