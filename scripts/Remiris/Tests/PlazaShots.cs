using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;

namespace Remiris.Tests;

/// <summary>Loads the Lumen Ring plaza graybox and saves overview + Observer-start PNGs to res://screenshots/.</summary>
public partial class PlazaShots : Node
{
    public override async void _Ready()
    {
        PrologueDirector.SpeechLeadIn = false;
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
        await MainPath(plaza, p);
        if (_fail == 0) GetTree().Quit();
    }

    int _fail;

    /// <summary>The built loop: calm festival, the dais ring, then the flee toward the existing exit.</summary>
    async Task MainPath(Node3D plaza, PlayerController p)
    {
        void Pin(bool ok, string name, string detail)
        {
            GD.Print($"{(ok ? "[PASS]" : "[FAIL]")} {name} :: {detail}");
            if (!ok) _fail++;
        }
        var glow = plaza.GetNode("Glow");
        var dashes = glow.GetChildren().OfType<Node3D>().Where(n => n.Name.ToString().StartsWith("DaisTriggerDash")).ToList();
        var center = FestivalTuning.DaisTriggerCenter;
        float radius = FestivalTuning.DaisTriggerRadius;
        bool ring = dashes.Count >= 12 && dashes.All(d =>
        {
            var flat = new Vector2(d.GlobalPosition.X - center.X, d.GlobalPosition.Z - center.Z);
            return Mathf.Abs(flat.Length() - radius) < 0.25f;
        });
        Pin(ring, "The dais hook is a floor ring on the existing trigger", $"dashes={dashes.Count} r={radius:0.0} at={center}");

        var main = plaza.GetNode("Prologue/Paths/Main").GetChildren().OfType<Node3D>().ToList();
        var exit = plaza.GetNode<Node3D>("Markers/Goal_FestivalExit");
        float fromStart = main[0].GlobalPosition.DistanceTo(exit.GlobalPosition);
        float fromEnd = main[^1].GlobalPosition.DistanceTo(exit.GlobalPosition);
        int chevrons = glow.GetChildren().Count(n => n.Name.ToString().StartsWith("MainPathChevron"));
        bool path = main.Count >= 8 && fromEnd < fromStart - 5f && chevrons >= main.Count - 1
                    && plaza.FindChild("MainPathSign", true, false) != null
                    && plaza.FindChild("FestivalExitSign", true, false) != null
                    && plaza.FindChild("DaisTriggerSign", true, false) != null;
        Pin(path, "The main path runs toward the festival exit", $"marks={main.Count} chevrons={chevrons} start={fromStart:0} end={fromEnd:0}");

        var pd = PrologueDirector.Instance;
        pd.Start(intro: false, festival: true);
        await Phys(10);
        Pin(pd.Phase == RunPhase.Festival && pd.Path == RunPath.Main && pd.GoalName == "Goal_FestivalExit",
            "A new festival run is the calm walk on the main path", $"phase={pd.Phase} path={pd.Path} goal={pd.GoalName}");

        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        var env = plaza.GetNodeOrNull<WorldEnvironment>("WorldEnvironment")?.Environment;
        if (env != null) { env.TonemapMode = Environment.ToneMapper.Linear; env.TonemapExposure = 1f; }
        p.HelpVisible = false;
        p.AimAt(center + Vector3.Up * 1.2f);
        await Phys(6);
        await Art("festival_calm_start.png");

        p.Movement.Teleport(center + new Vector3(0f, 0.1f, -1f), 0f);
        for (int i = 0; i < 40 && !pd.AttackLeadIn; i++) await Phys(1);
        Pin(pd.AttackLeadIn && pd.AttackCause == "dais",
            "Standing in the dais ring starts the rite", $"lead={pd.AttackLeadIn} cause={pd.AttackCause}");
        var eye = new Camera3D { Name = "PathEye", Fov = 55f, Current = true };
        plaza.AddChild(eye);
        eye.GlobalPosition = center + new Vector3(-3.2f, 1.55f, 4.6f);
        eye.LookAt(center + new Vector3(0.4f, 0.15f, -0.6f), Vector3.Up);
        await Phys(4);
        await Art("festival_dais_hook.png");

        for (int i = 0; i < 400 && pd.Phase == RunPhase.Festival; i++) await Phys(1);
        if (pd.Phase == RunPhase.Cutscene)
        {
            Input.ActionPress(InputActions.Use);
            await Phys(2);
            Input.ActionRelease(InputActions.Use);
        }
        for (int i = 0; i < 90 && pd.Phase != RunPhase.Flee; i++) await Phys(1);
        Pin(pd.Phase == RunPhase.Flee && pd.GoalName == "Goal_FestivalExit" && pd.Path == RunPath.Main,
            "After the cut the flee still uses the main path and the festival exit", $"phase={pd.Phase} goal={pd.GoalName} path={pd.Path}");
        var from = main[^4].GlobalPosition;
        var to = exit.GlobalPosition;
        var dir = to - from; dir.Y = 0f; dir = dir.Normalized();
        var side = new Vector3(dir.Z, 0f, -dir.X);
        eye.GlobalPosition = from + Vector3.Up * 1.65f + side * 2.4f;
        eye.LookAt(to + Vector3.Up * 2.6f, Vector3.Up);
        await Phys(4);
        await Art("festival_flee_exit.png");
        eye.QueueFree();
        if (_fail > 0) { GD.Print($"PLAZA PATH: {_fail} failed"); GetTree().Quit(1); }
    }

    async Task Phys(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }

    async Task Art(string name)
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var img = GetViewport().GetTexture().GetImage();
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        string shots = ProjectSettings.GlobalizePath("res://screenshots");
        DirAccess.MakeDirRecursiveAbsolute(shots);
        img.SavePng("/opt/cursor/artifacts/" + name);
        img.SavePng(shots + "/" + name);
        GD.Print($"[plaza] {name}");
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
