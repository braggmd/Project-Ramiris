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
    async Task BreakBayShots()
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
        P.Hud.LeftPanelVisible = false;
        var shot = new Camera3D { Name = "BreakShot", Current = true, Fov = 55f, Far = 250f };
        _main.AddChild(shot);
        void Aim(Vector3 from, Vector3 look, float fov)
        {
            shot.Fov = fov;
            shot.GlobalPosition = from;
            shot.LookAt(look, Vector3.Up);
        }
        var wideFrom = yard.Dummy.GlobalPosition + new Vector3(4f, 7.5f, 11f);
        var wideLook = bay.GlobalPosition + new Vector3(-2f, 1.2f, 0f);
        Aim(wideFrom, wideLook, 58f);
        await Frames(3);
        SaveShot("breakbay_intact.png");
        async Task<float> Sample(int n)
        {
            float sum = 0f;
            for (int i = 0; i < n; i++)
            {
                await Frames(1);
                sum += (float)Performance.GetMonitor(Performance.Monitor.TimeProcess);
            }
            return sum / n * 1000f;
        }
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
        await Frames(4);
        float before = await Sample(15);
        var closeFrom = bay.GlobalPosition + new Vector3(-3.2f, 2.4f, 5.2f);
        var closeLook = bay.GlobalPosition + new Vector3(0f, 1.1f, 0.4f);
        Aim(closeFrom, closeLook, 42f);
        BreakPiece.Offer(bay.Left, BreakKind.HeavyMelee, bay.Left.GlobalPosition, Vector3.Up);
        await Frames(8);
        SaveShot("breakbay_sag.png");
        BreakPiece.Offer(bay.Right, BreakKind.Force, bay.Right.GlobalPosition, Vector3.Up);
        await Frames(120);
        var landed = bay.Span.Body != null ? bay.Span.Body.GlobalPosition : bay.GlobalPosition;
        var marker = new MeshInstance3D
        {
            Name = "FallenSpan",
            Mesh = new BoxMesh { Size = bay.Span.Size },
            MaterialOverride = Greybox.Climb(),
        };
        _main.AddChild(marker);
        marker.GlobalPosition = landed;
        marker.Rotation = Vector3.Zero;
        GD.Print($"[breakbay] landed={landed} stand={bay.Stand.GlobalPosition} crushed={bay.Stand.Crushed} rot={bay.Stand.Rotation}");
        Aim(landed + new Vector3(-5.5f, 3.4f, 6.5f), landed + new Vector3(0f, -0.2f, 0.5f), 42f);
        SaveShot("breakbay_fall.png");
        BreakPiece.Offer(bay.Crate, BreakKind.HeavyMelee, bay.Crate.GlobalPosition, Vector3.Forward);
        float atBreak = await Sample(8);
        await Frames(10);
        Aim(bay.Crate.GlobalPosition + new Vector3(-4.2f, 3.2f, 4.4f), bay.Crate.GlobalPosition + Vector3.Up * 0.2f, 42f);
        SaveShot("breakbay_shards.png");
        float debris = await Sample(20);
        GD.Print($"[breakbay] frame_ms before={before:0.00} at_break={atBreak:0.00} debris={debris:0.00} live={BreakDebris.LiveColliding} rejected={BreakDebris.Rejected} spanY={bay.Span.Body?.GlobalPosition.Y:0.00} crushed={bay.Stand.Crushed} supports={bay.Span.Supports}");
        GD.Print($"[breakbay] bay={bay.GlobalPosition} dummy={yard.Dummy.GlobalPosition} aside={bay.GlobalPosition.X - yard.Dummy.GlobalPosition.X:0.0}");
    }

    /// <summary>Closer stills of the fallen span and the crate shards. Does not rewrite the accepted bay shots.</summary>
    async Task BreakBayRetake()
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
        P.Hud.Visible = false;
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
        var lid = yard.GetNodeOrNull<Node3D>("YardGround");
        if (lid != null) lid.Visible = false;
        var shot = new Camera3D { Name = "BreakRetake", Current = true, Fov = 34f, Far = 80f, Near = 0.05f };
        _main.AddChild(shot);
        void Aim(Vector3 from, Vector3 look, float fov)
        {
            shot.Fov = fov;
            shot.GlobalPosition = from;
            shot.LookAt(look, Vector3.Up);
        }
        void Tell(Node root)
        {
            foreach (var mesh in root.GetChildren())
                if (mesh is MeshInstance3D m) m.MaterialOverride = BreakTell.Mark;
        }
        BreakPiece.Offer(bay.Left, BreakKind.HeavyMelee, bay.Left.GlobalPosition, Vector3.Up);
        BreakPiece.Offer(bay.Right, BreakKind.Force, bay.Right.GlobalPosition, Vector3.Up);
        await Frames(140);
        if (bay.Span.Dust != null) { bay.Span.Dust.Emitting = false; bay.Span.Dust.Visible = false; }
        bay.Left.Visible = false;
        bay.Right.Visible = false;
        foreach (var child in bay.GetChildren())
            if (child is RigidBody3D body3 && body3.Name != "SpanBody") body3.Visible = false;
        Tell(bay.Span);
        var body = bay.Span.Body;
        var landed = body != null ? body.GlobalPosition : bay.Span.GlobalPosition;
        var from = landed + new Vector3(-2.8f, 0.35f, 2.6f);
        var look = landed + new Vector3(0.6f, -0.15f, 0.15f);
        Aim(from, look, 38f);
        await Frames(2);
        SaveShot("breakbay_fall_retake.png");
        GD.Print($"[breakbay-retake] fall cam={shot.GlobalPosition} look={look} landed={landed} stand={bay.Stand.GlobalPosition} crushed={bay.Stand.Crushed} standRot={bay.Stand.Rotation}");

        var crateAt = bay.Crate.GlobalPosition;
        BreakPiece.Offer(bay.Crate, BreakKind.HeavyMelee, crateAt, Vector3.Forward);
        await Frames(50);
        Vector3 cluster = Vector3.Zero;
        int n = 0;
        foreach (var child in bay.GetChildren())
        {
            if (child is not RigidBody3D shard || child.Name == "SpanBody" || !shard.Visible) continue;
            Tell(shard);
            cluster += shard.GlobalPosition;
            n++;
        }
        if (n > 0) cluster /= n;
        else cluster = crateAt;
        var shardFrom = cluster + new Vector3(-2.4f, 1.25f, 2.6f);
        Aim(shardFrom, cluster + Vector3.Up * 0.25f, 46f);
        await Frames(2);
        SaveShot("breakbay_shards_retake.png");
        GD.Print($"[breakbay-retake] shards={n} cluster={cluster} cam={shot.GlobalPosition} kids={string.Join(",", bay.GetChildren().Select(c => c.Name.ToString()))}");
    }
}
