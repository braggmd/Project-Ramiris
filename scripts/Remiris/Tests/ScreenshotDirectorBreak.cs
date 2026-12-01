using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Player;
using Remiris.World;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    async Task BreakBayShots() => await BreakBayStanding();
    async Task BreakBayRetake() => await BreakBayStanding();

    /// <summary>Standing eye on the walk, YardGround left visible, real materials only.</summary>
    async Task BreakBayStanding()
    {
        Engine.PhysicsTicksPerSecond = 60;
        Engine.MaxPhysicsStepsPerFrame = 1;
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        P.Hud.LeftPanelVisible = false;
        await Frames(6);
        var world = _main.GetNodeOrNull<WorldEnvironment>("WorldEnvironment");
        var env = world?.Environment;
        if (env != null)
        {
            env.TonemapMode = Environment.ToneMapper.Linear;
            env.TonemapExposure = 1f;
            env.SsaoEnabled = false;
        }
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        var yard = FeelYard.Build(_main);
        await Frames(3);
        var bay = yard.GetNode<BreakBay>("BreakBay");
        var shot = new Camera3D { Name = "BreakStand", Current = true, Fov = 48f, Far = 120f, Near = 0.05f };
        _main.AddChild(shot);
        var wideEye = bay.GlobalPosition + new Vector3(-9f, 1.65f, 16f);
        var closeEye = bay.GlobalPosition + new Vector3(-5.2f, 1.65f, 4.2f);
        void Aim(Vector3 from, Vector3 look, float fov)
        {
            shot.Fov = fov;
            shot.GlobalPosition = from;
            shot.LookAt(look, Vector3.Up);
        }
        var intactLook = bay.GlobalPosition + new Vector3(-1.5f, 1.05f, -1.2f);
        Aim(wideEye, intactLook, 58f);
        await Frames(3);
        SaveShot("breakbay_intact.png");
        DisplayServer.WindowSetSize(new Vector2I(640, 720));
        GetWindow().Size = new Vector2I(640, 720);
        await Frames(3);
        SaveShot("breakbay_640x720.png");
        DisplayServer.WindowSetSize(new Vector2I(1280, 360));
        GetWindow().Size = new Vector2I(1280, 360);
        await Frames(3);
        SaveShot("breakbay_1280x360.png");
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        await Frames(3);
        Aim(wideEye, intactLook, 48f);

        BreakPiece.Offer(bay.Left, BreakKind.HeavyMelee, bay.Left.GlobalPosition, Vector3.Up);
        for (int i = 0; i < 120 && !bay.Left.Crumbled; i++) await Frames(1);
        for (int i = 0; i < 180 && bay.GetChildren().OfType<RigidBody3D>().Any(r => r.Name == "Rubble" && !r.Freeze); i++) await Frames(1);
        Aim(bay.GlobalPosition + new Vector3(-6.8f, 1.65f, 1.1f), bay.GlobalPosition + new Vector3(0.4f, 1.05f, 0.55f), 50f);
        await Frames(2);
        SaveShot("breakbay_crumble.png");

        float homeY = bay.Span.Home.Y;
        BreakPiece.Offer(bay.Right, BreakKind.Force, bay.Right.GlobalPosition, Vector3.Up);
        var falling = bay.Span.GlobalPosition;
        bool midFall = false;
        for (int i = 0; i < 240; i++)
        {
            await Frames(1);
            var body = bay.Span.Body;
            if (body == null || body.Freeze) continue;
            if (body.GlobalPosition.Y < homeY - 0.45f && body.GlobalPosition.Y > bay.FloorTop + 0.55f)
            {
                falling = body.GlobalPosition;
                midFall = true;
                break;
            }
        }
        var fallEye = new Vector3(bay.GlobalPosition.X - 3.6f, bay.FloorTop + 1.65f, bay.GlobalPosition.Z + 3.4f);
        Aim(fallEye, falling + new Vector3(0.4f, -0.15f, 0f), 46f);
        SaveShot("breakbay_fall.png");
        var shown = bay.Span.GetChildren().OfType<MeshInstance3D>().FirstOrDefault(m => m.Visible);
        var albedo = (shown?.MaterialOverride as StandardMaterial3D)?.AlbedoColor.ToHtml(false);
        GD.Print($"[breakbay] fall mid={midFall} freeze={bay.Span.Body?.Freeze} span={falling} albedo={albedo} floor={bay.FloorTop:0.00}");

        for (int i = 0; i < 180 && (bay.Span.Body == null || !bay.Span.Body.Freeze); i++) await Frames(1);
        var settled = bay.Span.GlobalPosition;
        Aim(new Vector3(settled.X - 3.2f, bay.FloorTop + 1.65f, settled.Z + 2.3f), new Vector3(settled.X + 2.6f, settled.Y - 0.02f, settled.Z - 0.1f), 34f);
        await Frames(2);
        SaveShot("breakbay_shards.png");
        GD.Print($"[breakbay] settled span={settled} freeze={bay.Span.Body?.Freeze} albedo={albedo} stump={bay.LeftStump != null}/{bay.RightStump != null}");

        BreakPiece.Offer(bay.Crate, BreakKind.HeavyMelee, bay.Crate.GlobalPosition, Vector3.Forward);
        for (int i = 0; i < 180 && bay.GetChildren().OfType<RigidBody3D>().Any(r => r.Name == "Shard" && !r.Freeze); i++) await Frames(1);
        var crate = bay.Crate.GlobalPosition;
        Aim(crate + new Vector3(-2.2f, 2.6f, 2.4f), crate + new Vector3(0.15f, 0f, -0.1f), 38f);
        await Frames(2);
        SaveShot("breakbay_crate.png");
        GD.Print($"[breakbay] crate eye={closeEye} broken={bay.Crate.Broken}");
    }
}
