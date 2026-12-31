using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>--chamber-shots (12/30): the Preview Chamber from the player's camera, flooding, and at its door; then Stormheart's fence with
/// its lines, and the storm ridge as a bolt is lured. user://shots_chamber.</summary>
public partial class ScreenshotDirector
{
    async Task ChamberShots()
    {
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player"); P.HelpVisible = false;
        foreach (var n in GetTree().Root.FindChildren("*", "CanvasLayer", true, false)) if (n is CanvasLayer c) c.Visible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_chamber"); DirAccess.MakeDirRecursiveAbsolute(dir);
        Remiris.World.CityClock.SkipTo(18.5f);
        var room = CrucibleChamber.Raise(_main, new Vector3(0f, 1560f, -6700f), P);
        P.DebugIFrames(600f); await Frames(10);
        if (Remiris.Debugging.TestRoom.Live is { } pad && IsInstanceValid(pad)) pad.SetPhysicsProcess(false);
        async Task Snap(string file) => (await View()).SavePng($"{dir}/{file}.png");
        async Task Quick(int n) { RenderingServer.RenderLoopEnabled = false; await Frames(n); RenderingServer.RenderLoopEnabled = true; await Frames(6); }
        P.Movement.Teleport(room.W(CrucibleChamber.TalkAt + Vector3.Up * 0.05f), 0f); await Frames(60); await Snap("1_room");
        room.Begin(); room.Take(CrucibleChamber.Sign.Warm);
        P.Movement.Teleport(room.W(new Vector3(2f, 0.05f, 7f)), 0.3f); await Quick(300); room.Take(CrucibleChamber.Sign.Warm); await Frames(6); await Snap("2_flood");
        var cam = new Camera3D { Fov = 70f }; room.AddChild(cam); cam.MakeCurrent();
        foreach (var v in room.Vents.Take(2)) room.Give(v, v.Holds);
        cam.Position = new Vector3(-9f, 5.5f, 9f); cam.LookAt(room.W(new Vector3(3f, 0.8f, -5f)), Vector3.Up); await Quick(120); await Snap("3_shut");
        room.QueueFree(); await Frames(3);
        StoryFlags.ClearPrefix("labyrinth.volt.");
        var lvl = Blockout.Build(_main, "volt", new Vector3(0f, 1560f, 4600f), P, spawnFoes: false); await Frames(10);
        var k = (VoltKit)lvl.Kit; lvl.SetState("v3_board.done"); lvl.SetState("v6_circuit.done");
        var foot = lvl.ToGlobal(lvl.RampFoot(lvl.Data.Keeper.Id) ?? Vector3.Zero); var up = lvl.World(lvl.Data.Keeper, Vector3.Zero) - foot;   // at the ramp's foot, looking up it
        P.Movement.Teleport(foot + Vector3.Up * 0.05f, Mathf.Atan2(-up.X, -up.Z)); await Frames(60); await Snap("4_fence");
        cam = new Camera3D { Fov = 65f }; lvl.AddChild(cam); cam.MakeCurrent();
        cam.GlobalPosition = lvl.World(lvl.Data.Keeper, new Vector3(-40f, 26f, -70f)); cam.LookAt(lvl.World(lvl.Data.Keeper, Vector3.Up * 4f), Vector3.Up); await Frames(6); await Snap("5_hill");
        lvl.Entered.Add("volt_r5"); k.DebugBare = true; P.Movement.Teleport(k.RidgeAt(1) + new Vector3(1.2f, 0.05f, 0f), Mathf.Pi);
        cam.GlobalPosition = k.RidgeAt(1) + new Vector3(3f, 4.4f, 11f); cam.LookAt(k.RidgeAt(1) + Vector3.Up, Vector3.Up);
        for (int i = 0; i < 200 && !k.Warned; i++) await Frames(1);
        await Frames(10); await Snap("6_warned");
    }
}
