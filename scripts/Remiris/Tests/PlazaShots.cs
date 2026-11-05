using System.Threading.Tasks;
using Godot;
using Remiris.Player;

namespace Remiris.Tests;

/// <summary>Loads the Lumen Ring plaza graybox and saves overview + Observer-start PNGs to res://screenshots/.</summary>
public partial class PlazaShots : Node
{
    public override async void _Ready()
    {
        var plaza = GD.Load<PackedScene>("res://scenes/lumen_ring_plaza.tscn").Instantiate<Node3D>();
        AddChild(plaza);
        var p = plaza.GetNode<PlayerController>("Player");
        Input.MouseMode = Input.MouseModeEnum.Visible;
        await Frames(60);
        // Observer start: from the foot of the processional stair you see the dais and the crane.
        p.AimAt(new Vector3(0, 2.5f, 0)); await Frames(3); p.AimAt(new Vector3(0, 2.5f, 0));
        await Frames(30);
        await Shot("22_plaza_observer_start.png");
        p.Hud.Visible = false;
        var cam = new Camera3D { Fov = 55f, Far = 400f };
        plaza.AddChild(cam);
        cam.GlobalPosition = new Vector3(0, 125, 0.01f); cam.LookAt(Vector3.Zero, Vector3.Forward); cam.MakeCurrent();
        await Frames(8); await Shot("23_plaza_top_down.png");
        cam.GlobalPosition = new Vector3(38, 30, 48); cam.LookAt(new Vector3(0, 0, 0), Vector3.Up);
        await Frames(8); await Shot("24_plaza_three_quarter.png");
        cam.GlobalPosition = new Vector3(20, 3.5f, 22); cam.LookAt(new Vector3(8.5f, 0.5f, 1.5f), Vector3.Up);
        await Frames(8); await Shot("25_plaza_cascade_breach_crack.png");
        // Combat feedback in the plaza: Offensive hit on a dummy (hit flash, sparks, damage number, hitstop)
        cam.QueueFree(); p.Cam.Camera.MakeCurrent(); p.Hud.Visible = true;
        p.Movement.Teleport(new Vector3(-3f, 0.05f, 17.45f), 0.35f); p.Cam.SetPitch(-0.25f);
        await Frames(30);
        Input.ActionPress(Remiris.Core.InputActions.Attack); await Frames(2); Input.ActionRelease(Remiris.Core.InputActions.Attack);
        for (int i = 0; i < 24; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        await Shot("26_plaza_combat_feedback_hit.png");
        GetTree().Quit();
    }

    async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }

    async Task Shot(string name)
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var img = GetViewport().GetTexture().GetImage();
        string path = ProjectSettings.GlobalizePath("res://screenshots/" + name);
        GD.Print($"[Screenshot] {path} {img.SavePng(path)}");
    }
}
