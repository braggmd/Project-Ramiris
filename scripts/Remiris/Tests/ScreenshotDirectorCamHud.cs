using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Field;

namespace Remiris.Tests;

/// <summary>Camera and HUD lane (12/16): three pictures of the new cues from the player's own camera.
/// Run: godot --path . --rendering-driver vulkan res://tests/screenshots.tscn -- --no-capture --camhud
/// Writes user://shots_camhud/1_lock_mark_hurt_arc.png, 2_threat_arc.png, 3_wall_body_fade.png.</summary>
public partial class ScreenshotDirector
{
    async Task CamHudShots()
    {
        var size = new Vector2I(1280, 720);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_camhud");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        var home = new Vector3(-60f, 0.05f, 62f);
        P.Movement.Teleport(home, 0f);
        P.Cam?.SetPitch(-0.15f);
        await Frames(30);
        var foe = EnemyAI.Spawn(_main, "thrall", home + new Vector3(0.5f, 0f, -6f), Mathf.Pi);
        foe.Freeze_(true);
        var back = EnemyAI.Spawn(_main, "thrall", home + new Vector3(-2.5f, 0f, 6f), 0f);
        back.Freeze_(true);
        await Frames(10);
        P.AimAt(LockOn.AimPoint(foe));
        await Frames(3);
        P.Lock.Acquire();
        await Frames(25);
        P.Health.GodMode = false;
        var inv = P.Health.Invulnerable; P.Health.Invulnerable = null;
        float took = P.Health.Damage(14f, back);
        P.Health.Invulnerable = inv;
        GD.Print($"[camhud shots] took={took:0.0}");
        await Frames(4);
        GD.Print($"[camhud shots] hurt arcs={P.Hud?.Arcs?.HurtsNow} angle={P.Hud?.Arcs?.LastHurtAngle:0.00} size={P.Hud?.Arcs?.Size}");
        GetViewport().GetTexture().GetImage().SavePng($"{dir}/1_lock_mark_hurt_arc.png");
        // back to a wall: the body thins out
        P.Lock.Release("shots");
        foe.QueueFree(); back.QueueFree();
        var wall = new StaticBody3D();
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(8f, 6f, 0.4f) } });
        var mesh = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(8f, 6f, 0.4f) } };
        wall.AddChild(mesh);
        _main.AddChild(wall);
        wall.GlobalPosition = home + new Vector3(0f, 2f, 0.75f);
        await Frames(40);
        GetViewport().GetTexture().GetImage().SavePng($"{dir}/3_wall_body_fade.png");
        GD.Print($"[camhud shots] bodyFade={P.Cam.BodyFade:0.00} boom={P.Cam.ShownBoom:0.00} -> {dir}");
    }
}
