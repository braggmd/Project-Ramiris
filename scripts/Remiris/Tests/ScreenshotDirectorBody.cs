using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Remiris.Characters;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    /// <summary>12/13 rigged player body sheets: turnaround, old pieces vs the rigged body, the three DRAFT shapes, poses
    /// (right- and left-handed), close-up. godot --path . res://tests/screenshots.tscn -- --body-sheet
    /// Frames go to user://body_sheet/.</summary>
    async Task BodySheet()
    {
        var size = new Vector2I(1600, 900);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        var dir = ProjectSettings.GlobalizePath("user://body_sheet");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        var root = new Node3D();
        AddChild(root);
        root.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color("#2a2c36"), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.62f, 0.6f, 0.62f), AmbientLightEnergy = 0.55f, TonemapMode = Godot.Environment.ToneMapper.Filmic } });
        root.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-35f, 35f, 0f), LightEnergy = 1.25f, LightColor = new Color("#ffe6c4"), ShadowEnabled = true });
        root.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-20f, 200f, 0f), LightEnergy = 0.35f, LightColor = new Color("#9fb4d8") });
        root.AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(80f, 80f) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#4a4640"), Roughness = 1f } });
        var cam = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal };
        root.AddChild(cam);

        var made = new List<Node3D>();
        HumanRig Put(float x, float yawDeg, BodyShape shape = null, bool rigged = true, string label = null)
        {
            var holder = new Node3D { Position = new Vector3(x, 0f, 0f), RotationDegrees = new Vector3(0f, yawDeg, 0f) };
            root.AddChild(holder); made.Add(holder);
            var rig = HumanRig.MakePlayerBody(holder, shape, rigged);
            if (label != null)
            {
                var lab = new Label3D { Text = label, FontSize = 40, PixelSize = 0.004f, Modulate = new Color("#f3e6c8"), Position = new Vector3(x, 2.05f, 0f) };
                root.AddChild(lab); made.Add(lab);
            }
            return rig;
        }
        void Clear() { foreach (var m in made) m.QueueFree(); made.Clear(); }
        async Task Snap(string name, float camSize, Vector3 at, float camYawDeg = 0f)
        {
            cam.Size = camSize;
            var dirv = new Basis(Vector3.Up, Mathf.DegToRad(camYawDeg)) * new Vector3(0f, 0.12f, 1f);
            cam.GlobalPosition = at + dirv * 14f; cam.LookAt(at, Vector3.Up); cam.MakeCurrent();
            await Frames(6);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng($"{dir}/{name}.png");
            GD.Print($"[body-sheet] {dir}/{name}.png");
        }

        // 1. turnaround (the facing is -Z, so yaw 180 shows the front to a camera on +Z)
        string[] views = { "front", "three-quarter", "side", "back" };
        float[] yaws = { 180f, 215f, 270f, 0f };
        for (int i = 0; i < 4; i++) Put(-2.4f + i * 1.6f, yaws[i], label: views[i]);
        await Snap("1_turnaround", 3.6f, new Vector3(0f, 1.05f, 0f));
        Clear();

        // 2. old pieces vs rigged body, and the three DRAFT shapes
        Put(-3.6f, 200f, rigged: false, label: "old pieces");
        Put(-1.8f, 200f, BodyShape.Draft, label: "rigged (draft)");
        Put(0f, 200f, BodyShape.A, label: "A lean [draft]");
        Put(1.8f, 200f, BodyShape.B, label: "B broad [draft]");
        Put(3.6f, 200f, BodyShape.C, label: "C wiry [draft]");
        await Snap("2_old_vs_rigged_shapes", 4.9f, new Vector3(0f, 1.05f, 0f));
        Clear();

        // 3. poses, right- and left-handed (side-ish view so limbs read)
        var poses = new (string clip, float u, string label)[]
        {
            ("HR_loco_walk", 0.25f, "walk"), ("HR_loco_run", 0.25f, "run"), ("HR_loco_sprint", 0.3f, "sprint"),
            ("HR_R_slash_1_rising_cut", 0.9f, "R slash windup"), ("HR_R_slash_1_rising_cut", 1.6f, "R slash strike"),
            ("HR_L_slash_1_rising_cut", 1.6f, "L slash strike"), ("HR_R_block", 1.2f, "block"), ("HR_R_power_press", 1.5f, "power press"),
        };
        for (int i = 0; i < poses.Length; i++)
        {
            var r = Put(-5.6f + i * 1.6f, 215f, label: poses[i].label);
            r.PreviewClip = HumanRig.HasClip(poses[i].clip) ? poses[i].clip : null; r.PreviewU = poses[i].u;
        }
        await Snap("3_poses_R_L", 7.0f, new Vector3(0f, 1.05f, 0f));
        Clear();

        // 4. close-up, three-quarter
        Put(0f, 215f);
        await Snap("4_closeup", 1.15f, new Vector3(0f, 1.25f, 0f));
        Clear();
        GD.Print($"[body-sheet] done -> {dir}");
    }
}
