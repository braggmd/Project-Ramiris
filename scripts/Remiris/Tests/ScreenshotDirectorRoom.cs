using System.Threading.Tasks;
using Godot;
using Remiris.Debugging;
using Remiris.Player;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    async Task RoomNearShots()
    {
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var room = _main.GetNode<TestRoom>("TestRoom");
        room.Select("movement");
        await Frames(8);
        P.Cam?.Camera?.MakeCurrent();
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        SaveShot("v72_room_movement_ground.png");
        var over = new Camera3D { Current = true, Projection = Camera3D.ProjectionType.Orthogonal, Size = 36f };
        _main.AddChild(over);
        var pad = TestRoom.SetupPad;
        over.GlobalPosition = pad + new Vector3(0f, 24f, 6f);
        over.LookAt(pad + new Vector3(0f, 0f, 10f), Vector3.Back);
        await Frames(2);
        SaveShot("v72_room_movement_overhead.png");
        room.Select("teleport");
        await Frames(4);
        P.Cam?.Camera?.MakeCurrent();
        over.Current = false;
        await Frames(2);
        SaveShot("v72_room_teleport_ground.png");
        GD.Print($"[room-near] stairs={room.GetNode<Node3D>("Config_teleport/Range25").GlobalPosition} hundred={room.GetNode<Node3D>("Config_teleport/Range100").GlobalPosition}");
    }

    void SaveShot(string name)
    {
        RenderingServer.ForceDraw();
        var img = GetViewport().GetTexture().GetImage();
        img.SavePng("/opt/cursor/artifacts/" + name);
        GD.Print($"[room-near] saved {name} {img.GetWidth()}x{img.GetHeight()}");
    }
}
