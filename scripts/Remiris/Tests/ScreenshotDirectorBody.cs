using System.Linq;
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
        root.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-35f, 35f, 0f), LightEnergy = 1.0f, LightColor = new Color("#ffe6c4"), ShadowEnabled = true });
        root.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-20f, 200f, 0f), LightEnergy = 0.35f, LightColor = new Color("#9fb4d8") });
        root.AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(80f, 80f) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#4a4640"), Roughness = 1f } });
        var cam = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal };
        root.AddChild(cam);

        var made = new List<Node3D>();
        HumanRig Put(float x, float yawDeg, BodyShape shape = null, bool rigged = true, string label = null, string flame = null)
        {
            var holder = new Node3D { Position = new Vector3(x, 0f, 0f), RotationDegrees = new Vector3(0f, yawDeg, 0f) };
            root.AddChild(holder); made.Add(holder);
            var rig = HumanRig.MakePlayerBody(holder, shape, rigged, flame);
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

        // 2. the 12/13 rethink: the thin first draft vs three proportion sets, colour then black shape, then 3/4 and a stride
        var ink0 = new StandardMaterial3D { AlbedoColor = new Color("#141414"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        var sets = new (BodyShape shape, string name)[] { (BodyShape.Draft, "first draft (thin)"), (BodyShape.Sturdy, "1 Sturdy"), (BodyShape.Heavy, "2 Heavy"), (BodyShape.Athletic, "3 Athletic") };
        async Task Row(string name, float yaw, bool black, string clip = null, float u = 0f)
        {
            for (int i = 0; i < sets.Length; i++)
            {
                var r = Put(-2.85f + i * 1.9f, yaw, sets[i].shape, label: sets[i].name);
                if (clip != null) { r.PreviewClip = clip; r.PreviewU = u; }
                if (black)
                {
                    await Frames(1);
                    foreach (var n in r.FindChildren("*", "MeshInstance3D", true, false)) ((MeshInstance3D)n).MaterialOverride = ink0;
                }
            }
            await Snap(name, 4.0f, new Vector3(0f, 1.0f, 0f));
            Clear();
        }
        await Row("2a_proportions_front", 180f, false);
        await Row("2b_proportions_black", 180f, true);
        await Row("2c_proportions_threequarter", 215f, false);
        await Row("2d_proportions_strike", 215f, false, "HR_R_slash_1_rising_cut", 1.6f);
        await Row("2e_proportions_run_black", 250f, true, "HR_loco_run", 0.25f);

        // 3. poses, right- and left-handed (side-ish view so limbs read)
        var poses = new (string clip, float u, string label)[]
        {
            ("HR_loco_walk", 0.25f, "walk"), ("HR_loco_run", 0.25f, "run"), ("HR_loco_sprint", 0.3f, "sprint"),
            ("HR_R_slash_1_rising_cut", 0.9f, "R slash windup"), ("HR_R_slash_1_rising_cut", 1.6f, "R slash strike"),
            ("HR_L_slash_1_rising_cut", 1.6f, "L slash strike"), ("HR_loco_jump_rise", 0.22f, "jump tuck"), ("HR_loco_jump_fall", 0.1f, "fall"), ("HR_loco_land", 0.12f, "land"),
        };
        for (int i = 0; i < poses.Length; i++)
        {
            var r = Put(-6.4f + i * 1.6f, 215f, BodyShape.Sturdy, label: poses[i].label);
            r.PreviewClip = HumanRig.HasClip(poses[i].clip) ? poses[i].clip : null; r.PreviewU = poses[i].u;
        }
        await Snap("3_poses_R_L", 7.6f, new Vector3(0f, 1.05f, 0f));
        Clear();

        // 3b/3c. clip set 2 (12/13): impact, dodge, hits, stagger, sneak, the stone; then ledges and walls
        var set2 = new (string clip, float u, string label)[]
        {
            ("HR_loco_land_hard", 0.16f, "hard landing"), ("HR_mv_dodge_F", 0.12f, "dodge fwd"), ("HR_mv_dodge_R", 0.12f, "dodge right"),
            ("HR_hit_F", 0.08f, "hit front"), ("HR_hit_R", 0.08f, "hit right"), ("HR_hit_stagger", 0.2f, "stagger"),
            ("HR_loco_crouch", 0f, "crouch"), ("HR_loco_crouch_walk", 0.25f, "sneak"), ("HR_ST_petrify", 0.25f, "stone flash"),
        };
        var set3 = new (string clip, float u, string label)[]
        {
            ("HR_tr_hang", 0f, "hang"), ("HR_tr_shimmy", 0.2f, "shimmy"), ("HR_tr_climb_up", 0.35f, "climb up 1"), ("HR_tr_climb_up", 0.7f, "climb up 2"),
            ("HR_tr_climb", 0.2f, "wall climb"), ("HR_tr_mantle", 0.45f, "mantle"), ("HR_hit_B", 0.08f, "hit back"), ("HR_mv_dodge_B", 0.12f, "dodge back"), ("HR_hit_L", 0.08f, "hit left"),
        };
        // 3d. the Flame armor on the player's own body (12/13): each proportion set, then the suits in motion
        var fit = new (BodyShape shape, string suit, string clip, float u, string label)[]
        {
            (BodyShape.Sturdy, "vale", null, 0f, "Sturdy"), (BodyShape.Heavy, "vale", null, 0f, "Heavy"), (BodyShape.Athletic, "vale", null, 0f, "Athletic"),
            (BodyShape.Sturdy, "scout", "HR_R_slash_1_rising_cut", 1.6f, "scout strike"), (BodyShape.Sturdy, "bulwark", "HR_R_block", 0.2f, "bulwark block"),
            (BodyShape.Sturdy, "vale", "HR_loco_crouch_walk", 0.25f, "sneak"), (BodyShape.Sturdy, "scout", "HR_mv_dodge_R", 0.12f, "dodge"),
            (BodyShape.Sturdy, "vale", "HR_tr_climb", 0.2f, "climb"), (BodyShape.Sturdy, "bulwark", "HR_loco_land_hard", 0.16f, "hard landing"),
        };
        for (int i = 0; i < fit.Length; i++)
        {
            var r = Put(-6.4f + i * 1.6f, 215f, fit[i].shape, label: fit[i].label, flame: fit[i].suit);
            if (fit[i].clip != null && HumanRig.HasClip(fit[i].clip)) { r.PreviewClip = fit[i].clip; r.PreviewU = fit[i].u; }
        }
        await Snap("3d_flame_fit", 7.6f, new Vector3(0f, 1.05f, 0f));
        Clear();

        foreach (var (sheet, set) in new[] { ("3b_poses_set2", set2), ("3c_poses_set2_climb", set3) })
        {
            for (int i = 0; i < set.Length; i++)
            {
                var r = Put(-6.4f + i * 1.6f, 215f, BodyShape.Sturdy, label: set[i].label);
                r.PreviewClip = HumanRig.HasClip(set[i].clip) ? set[i].clip : null; r.PreviewU = set[i].u;
            }
            await Snap(sheet, 7.6f, new Vector3(0f, 1.05f, 0f));
            Clear();
        }

        // 5. the 12/13 silhouette sheet on the real model: colour and black shape, front; then three-quarter and back
        var ink = new StandardMaterial3D { AlbedoColor = new Color("#141414"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        var opts = new (BodyShape shape, string name)[] { (BodyShape.A, "A coat and ring"), (BodyShape.B, "B scout"), (BodyShape.C, "C half-cape runner") };
        for (int i = 0; i < 3; i++)
        {
            float x0 = -4.6f + i * 3.4f;
            Put(x0, 180f, opts[i].shape, label: opts[i].name);
            var black = Put(x0 + 1.25f, 180f, opts[i].shape);
            await Frames(1);
            foreach (var n in black.FindChildren("*", "MeshInstance3D", true, false)) ((MeshInstance3D)n).MaterialOverlay = null;
            foreach (var n in black.FindChildren("*", "MeshInstance3D", true, false)) ((MeshInstance3D)n).MaterialOverride = ink;
        }
        await Snap("5_silhouettes_front", 5.3f, new Vector3(-0.6f, 1.0f, 0f));
        Clear();
        for (int i = 0; i < 3; i++)
        {
            float x0 = -4.6f + i * 3.4f;
            Put(x0, 215f, opts[i].shape, label: opts[i].name);
            Put(x0 + 1.25f, 20f, opts[i].shape);
        }
        await Snap("6_silhouettes_back", 5.3f, new Vector3(-0.6f, 1.0f, 0f));
        Clear();
        // the same three in motion: run and a right-hand strike
        for (int i = 0; i < 3; i++)
        {
            float x0 = -4.6f + i * 3.4f;
            var a1 = Put(x0, 240f, opts[i].shape, label: opts[i].name);
            a1.PreviewClip = "HR_loco_run"; a1.PreviewU = 0.25f;
            var a2 = Put(x0 + 1.4f, 215f, opts[i].shape);
            a2.PreviewClip = "HR_R_slash_1_rising_cut"; a2.PreviewU = 1.6f;
        }
        await Snap("7_silhouettes_motion", 5.3f, new Vector3(-0.6f, 1.0f, 0f));
        Clear();

        // 4. close-up, three-quarter
        Put(0f, 215f);
        await Snap("4_closeup", 1.15f, new Vector3(0f, 1.25f, 0f));
        Clear();

        // 8. detail pass (12/13), on Sturdy: full body front / three-quarter / back, then face and hands up close
        Put(-1.15f, 180f, BodyShape.Sturdy); Put(0f, 215f, BodyShape.Sturdy); Put(1.15f, 0f, BodyShape.Sturdy);
        await Snap("8a_detail_body", 2.5f, new Vector3(0f, 1.0f, 0f));
        Clear();
        var f1 = Put(-0.22f, 180f, BodyShape.Sturdy); var f2 = Put(0.22f, 215f, BodyShape.Sturdy);
        await Frames(2);
        float headY = f1.Head.GlobalPosition.Y + 0.11f;
        await Snap("8b_detail_face", 0.5f, new Vector3(0f, headY, 0f));
        Clear();
        var h1 = Put(-0.12f, 270f, BodyShape.Sturdy); var h2 = Put(0.3f, 180f, BodyShape.Sturdy);
        await Frames(2);
        await Snap("8c_detail_hands", 0.45f, new Vector3(h1.HandR.GlobalPosition.X * 0f + 0.1f, h1.HandR.GlobalPosition.Y - 0.06f, 0f));
        Clear();
        GD.Print($"[body-sheet] done -> {dir}");
    }

    /// <summary>12/13 lane C: the Veiled Flame armor on the rigged body (concept v1): Vale in the city (hood up), cloak
    /// thrown back, helm up, the scout and bulwark suits, and Vale's back and close-up.
    /// godot --path . res://tests/screenshots.tscn -- --flame-sheet. Frames go to user://flame_sheet/.</summary>
    async Task FlameSheet()
    {
        var size = new Vector2I(1600, 900);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        var dir = ProjectSettings.GlobalizePath("user://flame_sheet");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        var root = new Node3D();
        AddChild(root);
        root.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color("#2a2c36"), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.62f, 0.6f, 0.62f), AmbientLightEnergy = 0.55f, TonemapMode = Godot.Environment.ToneMapper.Filmic, GlowEnabled = true, GlowIntensity = 0.6f } });
        root.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-35f, 35f, 0f), LightEnergy = 1.25f, LightColor = new Color("#ffe6c4"), ShadowEnabled = true });
        root.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-20f, 200f, 0f), LightEnergy = 0.35f, LightColor = new Color("#9fb4d8") });
        root.AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(80f, 80f) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#4a4640"), Roughness = 1f } });
        var cam = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal };
        root.AddChild(cam);
        var made = new List<Node3D>();
        void Put(float x, float yawDeg, HumanRig.Look look, string label)
        {
            var holder = new Node3D { Position = new Vector3(x, 0f, 0f), RotationDegrees = new Vector3(0f, yawDeg, 0f) };
            root.AddChild(holder); made.Add(holder);
            var rig = HumanRig.MakeNpc(holder, 1.76f, look);
            GD.Print($"[flame-sheet] {label}: flame={look.Flame} skinned={rig.Skinned != null} verts={rig.Skinned?.VertexCount} glow={rig.Skinned?.GlowSurface}");
            var lab = new Label3D { Text = label, FontSize = 40, PixelSize = 0.004f, Modulate = new Color("#f3e6c8"), Position = new Vector3(x, 2.15f, 0f) };
            root.AddChild(lab); made.Add(lab);
        }
        void Clear() { foreach (var m in made) m.QueueFree(); made.Clear(); }
        async Task Snap(string name, float camSize, Vector3 at)
        {
            cam.Size = camSize;
            cam.GlobalPosition = at + new Vector3(0f, 0.12f, 1f) * 14f; cam.LookAt(at, Vector3.Up); cam.MakeCurrent();
            await Frames(8);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng($"{dir}/{name}.png");
            GD.Print($"[flame-sheet] {dir}/{name}.png");
        }
        Put(-3.6f, 200f, HumanRig.CastLook("Veiled knight"), "1 in the city");
        Put(-1.8f, 200f, HumanRig.CastLook("Dame Ysra Vale"), "2 Vale, cloak back");
        var helm = HumanRig.FlameLook("vale", 0, true);
        Put(0f, 200f, helm, "3 helm up");
        Put(1.8f, 200f, HumanRig.CastLook("Flame scout"), "4 scout");
        Put(3.6f, 200f, HumanRig.CastLook("Flame bulwark"), "5 bulwark");
        await Snap("1_lineup", 4.9f, new Vector3(0f, 1.05f, 0f));
        Clear();
        // 12/13: the player's own suit, three DRAFT options on the player's rigged body (front, then back)
        foreach (var (yaw, file) in new[] { (200f, "3_player_suits"), (20f, "4_player_suits_back") })
        {
            float px = -3.6f;
            foreach (var suit in new[] { "", "lantern", "mantle", "runner" })
            {
                var holder = new Node3D { Position = new Vector3(px, 0f, 0f), RotationDegrees = new Vector3(0f, yaw, 0f) };
                root.AddChild(holder); made.Add(holder);
                HumanRig.MakePlayerBody(holder, null, true, suit.Length > 0 ? suit : null);
                var lab = new Label3D { Text = suit.Length > 0 ? $"{"ABC"[System.Array.IndexOf(HumanRig.PlayerSuits, suit)]} {suit}" : "before the oath", FontSize = 40, PixelSize = 0.004f, Modulate = new Color("#f3e6c8"), Position = new Vector3(px, 2.15f, 0f) };
                root.AddChild(lab); made.Add(lab);
                px += 2.4f;
            }
            await Snap(file, 4.9f, new Vector3(0f, 1.05f, 0f));
            Clear();
        }
        Put(-0.9f, 0f, HumanRig.CastLook("Dame Ysra Vale"), "back");
        Put(0.9f, 215f, HumanRig.CastLook("Dame Ysra Vale"), "three-quarter");
        await Snap("2_vale_back_34", 2.6f, new Vector3(0f, 1.05f, 0f));
        Clear();
        GD.Print($"[flame-sheet] done -> {dir}");
    }

    /// <summary>12/13: the companions and key NPCs on the rigged body (before/after). Lineups front and back, faces, a shared clip.
    /// godot --path . res://tests/screenshots.tscn -- --cast-sheet. Frames go to user://cast_sheet/.</summary>
    async Task CastSheet()
    {
        var size = new Vector2I(1600, 900);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        var dir = ProjectSettings.GlobalizePath("user://cast_sheet");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        var root = new Node3D();
        AddChild(root);
        root.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color("#2a2c36"), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.62f, 0.6f, 0.62f), AmbientLightEnergy = 0.55f, TonemapMode = Godot.Environment.ToneMapper.Filmic, GlowEnabled = true, GlowIntensity = 0.6f } });
        root.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-35f, 35f, 0f), LightEnergy = 1.1f, LightColor = new Color("#ffe6c4"), ShadowEnabled = true });
        root.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-20f, 200f, 0f), LightEnergy = 0.35f, LightColor = new Color("#9fb4d8") });
        root.AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(80f, 80f) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#4a4640"), Roughness = 1f } });
        var cam = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal };
        root.AddChild(cam);
        var made = new List<Node3D>();
        var cast = new (string id, string label)[]
        {
            ("Wade", "Wade"), ("Katrina", "Katrina"), ("Saiya", "Saiya"), ("Kaelin", "Kaelin"), ("Rhen", "Rhen"),
            ("Lirael", "Lirael"), ("Irena", "Irena"), ("Sergeant Holm", "Holm"), ("Dame Ysra Vale", "Dame Vale"), ("Aldric", "Aldric"),
        };
        HumanRig Put(float x, float yawDeg, string id, string label)
        {
            var holder = new Node3D { Position = new Vector3(x, 0f, 0f), RotationDegrees = new Vector3(0f, yawDeg, 0f) };
            root.AddChild(holder); made.Add(holder);
            var rig = HumanRig.MakeNpc(holder, HumanRig.CastHeight(id, 1.76f), HumanRig.CastLook(id) ?? new HumanRig.Look());
            GD.Print($"[cast-sheet] {label}: skinned={rig.Skinned != null} shape={rig.Skinned?.Shape.Id} verts={rig.Skinned?.VertexCount}");
            if (label.Length > 0)
            {
                var lab = new Label3D { Text = label, FontSize = 40, PixelSize = 0.004f, Modulate = new Color("#f3e6c8"), Position = new Vector3(x, 2.2f, 0f) };
                root.AddChild(lab); made.Add(lab);
            }
            return rig;
        }
        void Clear() { foreach (var m in made) m.QueueFree(); made.Clear(); }
        async Task Snap(string name, float camSize, Vector3 at, float back = 0f)
        {
            cam.Size = camSize;
            cam.GlobalPosition = at + new Vector3(0f, 0.12f, 1f) * 14f; cam.LookAt(at, Vector3.Up); cam.MakeCurrent();
            await Frames(8);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng($"{dir}/{name}.png");
            GD.Print($"[cast-sheet] {dir}/{name}.png");
        }
        // 1. two lineups of five, three-quarter front, then the back
        for (int half = 0; half < 2; half++)
            foreach (var (yaw, tag) in new[] { (205f, "front"), (25f, "back") })
            {
                for (int i = 0; i < 5; i++) { var c = cast[half * 5 + i]; Put(-3.2f + i * 1.6f, yaw, c.id, c.label); }
                await Snap($"1{(char)('a' + half)}_lineup_{tag}", 4.6f, new Vector3(0f, 1.05f, 0f));
                Clear();
            }
        // 2. black shapes, all ten (the silhouettes must read apart)
        var ink = new StandardMaterial3D { AlbedoColor = new Color("#141414"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        for (int i = 0; i < cast.Length; i++)
        {
            var r = Put(-6.3f + i * 1.4f, 205f, cast[i].id, cast[i].label);
            await Frames(1);
            foreach (var n in r.FindChildren("*", "MeshInstance3D", true, false)) ((MeshInstance3D)n).MaterialOverride = ink;
        }
        await Snap("2_silhouettes", 8.2f, new Vector3(0f, 1.1f, 0f));
        Clear();
        // 3. faces: one close-up each
        for (int i = 0; i < cast.Length; i++)
        {
            var r = Put(0f, 200f, cast[i].id, "");
            await Frames(2);
            var head = r.Head != null ? r.Head.GlobalPosition + Vector3.Up * 0.1f * r.Scale.Y : new Vector3(0f, 1.6f, 0f);
            await Snap($"3_face_{i}_{cast[i].label.Replace(' ', '_')}", 0.62f * r.Scale.Y, head);
            Clear();
        }
        // 4. the shared clip sets: everyone in the same strike and dodge
        foreach (var (clip, u, tag) in new[] { ("HR_R_slash_1_rising_cut", 1.6f, "strike"), ("HR_mv_dodge_R", 0.12f, "dodge") })
        {
            for (int i = 0; i < 5; i++)
            {
                var r = Put(-3.2f + i * 1.6f, 235f, cast[i * 2].id, cast[i * 2].label);
                r.PreviewClip = HumanRig.HasClip(clip) ? clip : null; r.PreviewU = u;
            }
            await Snap($"4_clip_{tag}", 4.6f, new Vector3(0f, 1.05f, 0f));
            Clear();
        }
        GD.Print($"[cast-sheet] done -> {dir}");
    }

    /// <summary>12/29 body variety: the player's range (nimble, sturdy, heavy) and the townsfolk types, in colour and as
    /// black shapes, plus one job's six people. godot --path . res://tests/screenshots.tscn -- --build-sheet. Frames go to
    /// user://build_sheet/.</summary>
    async Task BuildSheet()
    {
        var size = new Vector2I(1600, 900);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        var dir = ProjectSettings.GlobalizePath("user://build_sheet");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        Remiris.Art.LivingBodies.Immediate = true;
        var root = new Node3D(); AddChild(root);
        root.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color("#8a8f9a"), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.62f, 0.6f, 0.62f), AmbientLightEnergy = 0.55f, TonemapMode = Godot.Environment.ToneMapper.Filmic } });
        root.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-35f, 35f, 0f), LightEnergy = 1.0f, LightColor = new Color("#ffe6c4"), ShadowEnabled = true });
        root.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-20f, 200f, 0f), LightEnergy = 0.35f, LightColor = new Color("#9fb4d8") });
        root.AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(80f, 80f) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#5a564e"), Roughness = 1f } });
        var cam = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal }; root.AddChild(cam);
        var ink = new StandardMaterial3D { AlbedoColor = new Color("#141414"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        var made = new List<Node3D>();
        async Task Row(string name, int n, float gap, bool black, System.Func<int, Node3D, string> put, float yaw)
        {
            for (int i = 0; i < n; i++)
            {
                var h = new Node3D { Position = new Vector3((i - (n - 1) * 0.5f) * gap, 0f, 0f), RotationDegrees = new Vector3(0f, yaw, 0f) };
                root.AddChild(h); made.Add(h);
                var lab = new Label3D { Text = put(i, h), FontSize = 36, PixelSize = 0.004f, Modulate = new Color("#f3e6c8"), OutlineSize = 10, Position = h.Position + Vector3.Up * 2.25f };
                root.AddChild(lab); made.Add(lab);
            }
            cam.Size = Mathf.Max(3.0f, n * gap * 9f / 16f + 0.1f);
            cam.GlobalPosition = new Vector3(0f, 2.8f, 14f); cam.LookAt(new Vector3(0f, 1.1f, 0f), Vector3.Up); cam.MakeCurrent();
            await Frames(8);
            if (black) foreach (var m in made) foreach (var x in m.FindChildren("*", "MeshInstance3D", true, false)) ((MeshInstance3D)x).MaterialOverride = ink;
            await Frames(3);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng($"{dir}/{name}.png");
            foreach (var m in made) m.QueueFree(); made.Clear();
        }
        var masses = new[] { -1f, -0.5f, 0f, 0.5f, 1f };
        string Player(int i, Node3D h) { HumanRig.MakePlayerBody(h, PlayerBuild.ShapeFor(masses[i])); return PlayerBuild.Name(masses[i]); }
        await Row("1_player_front", 5, 1.1f, false, Player, 200f);
        await Row("1_player_side", 5, 1.1f, false, Player, 270f);
        await Row("1_player_black", 5, 1.1f, true, Player, 180f);
        System.Func<int, Node3D, string> Town(string job, string district, bool woman, string word) => (i, h) =>
        {
            var p = CrowdLooks.For(job, district, i, woman);
            var rig = HumanRig.MakeCrowd(h, p.Height, p.Look, p.Shape);
            rig.NpcStride = p.Stride; rig.NpcHunch = p.Hunch; rig.NpcSway = p.Sway; rig.NpcCarry = p.Carry; rig.NpcGaitSpeed = word == "walk" ? p.Speed : 0f;
            return $"{p.Shape.Id.Split('~')[0]} {p.Speed * p.Height / 1.83f:0.0} m/s";
        };
        foreach (var (job, dis) in new[] { ("clerk", "civic_heart"), ("stall_keeper", "lumen_ring"), ("dock_porter", "veinworks"), ("noble", "crown_terraces"), ("guard", "citadel_spine") })
            foreach (var woman in new[] { false, true })
            {
                string nm = $"2_{job}_{(woman ? "women" : "men")}";
                await Row(nm, 6, 1.1f, false, Town(job, dis, woman, "idle"), 25f + 180f);
                if (job is "stall_keeper" or "noble") { await Row(nm + "_side", 6, 1.1f, false, Town(job, dis, woman, "walk"), 270f); await Row(nm + "_black", 6, 1.1f, true, Town(job, dis, woman, "idle"), 205f); }
            }
        GD.Print($"[build-sheet] done -> {dir}");
    }

    /// <summary>12/13: the crowd (tier 1) on a street, by district and class: before/after sheet and draw/frame numbers.
    /// godot --path . res://tests/screenshots.tscn -- --street-sheet [--old-folk]. Frames go to user://street_sheet/.</summary>
    async Task StreetSheet()
    {
        bool headless = DisplayServer.GetName() == "headless";   // CPU numbers: no pictures
        var size = new Vector2I(1600, 900);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        var dir = ProjectSettings.GlobalizePath("user://street_sheet");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        Remiris.Art.LivingBodies.Immediate = true;
        var root = new Node3D();
        AddChild(root);
        root.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color("#8a8f9a"), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.62f, 0.6f, 0.62f), AmbientLightEnergy = 0.55f, TonemapMode = Godot.Environment.ToneMapper.Filmic, GlowEnabled = true, GlowIntensity = 0.5f } });
        root.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-38f, 30f, 0f), LightEnergy = 1.1f, LightColor = new Color("#ffe6c4"), ShadowEnabled = true });
        root.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-20f, 200f, 0f), LightEnergy = 0.3f, LightColor = new Color("#9fb4d8") });
        // a street: paving, kerbs and two rows of plain house fronts
        var stone = new StandardMaterial3D { AlbedoColor = new Color("#6e6a62"), Roughness = 1f };
        var wall = new StandardMaterial3D { AlbedoColor = new Color("#a89a84"), Roughness = 1f };
        var wall2 = new StandardMaterial3D { AlbedoColor = new Color("#8c7f6e"), Roughness = 1f };
        root.AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(120f, 120f) }, MaterialOverride = stone });
        for (int i = 0; i < 9; i++)
        {
            float x = -18f + i * 4.5f, h = 6f + (i * 37 % 5);
            root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(4.3f, h, 3f) }, MaterialOverride = i % 2 == 0 ? wall : wall2, Position = new Vector3(x, h * 0.5f, -7.5f) });
        }
        var cam = new Camera3D { Fov = 40f };
        root.AddChild(cam);
        var made = new List<Node3D>();
        void Clear() { foreach (var m in made) m.QueueFree(); made.Clear(); }
        // district groups: (label, district, jobs)
        var groups = new (string label, string district, string[] jobs)[]
        {
            ("Inkward", "inkward", new[] { "scholar", "letter_runner", "lamp_trimmer", "scholar", "sweeper" }),
            ("Veinworks", "veinworks", new[] { "crane_worker", "dock_porter", "smith", "dock_porter", "sweeper" }),
            ("Crown terraces", "crown_terraces", new[] { "noble", "noble", "house_servant", "gardener", "noble" }),
            ("Dustveil", "dustveil", new[] { "stall_keeper", "beggar", "busker", "fence", "dock_porter" }),
            ("Guard", "citadel_spine", new[] { "guard", "guard", "guard", "guard", "guard" }),
            ("Veiled Flame", "civic_heart", new[] { "flame", "flame", "flame", "flame", "flame" }),
        };
        int people = 0;
        Node3D Person(string job, string district, int seed, Vector3 at, float yawDeg, string word)
        {
            var n = Remiris.Art.LivingBodies.Folk(job, district, seed);
            if (n == null && job == "flame")
            {   // before the crowd system: the cast's hooded knight stands in
                n = new Node3D { Name = Remiris.Art.ProxyArt.LookName };
                var inner = new Node3D { Rotation = new Vector3(0f, Mathf.Pi, 0f) }; n.AddChild(inner);
                HumanRig.MakeNpc(inner, 1.76f, HumanRig.CastLook("Veiled knight"));
            }
            if (n == null) return null;
            var holder = new Node3D { Position = at, RotationDegrees = new Vector3(0f, yawDeg, 0f) };
            root.AddChild(holder); made.Add(holder); holder.AddChild(n);
            Remiris.Art.LivingBodies.Play(n, word);
            people++;
            return n;
        }
        string[] words = { "walk", "idle", "work", "walk", "idle" };
        // 1. lineups: each district's five, front-ish, in an ortho strip (two shots of three groups)
        var ortho = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = 4.4f };
        root.AddChild(ortho);
        for (int half = 0; half < 2; half++)
        {
            for (int g = 0; g < 3; g++)
            {
                var gr = groups[half * 3 + g];
                for (int i = 0; i < 5; i++)
                    Person(gr.jobs[i], gr.district, 11 + i * 7 + g * 3, new Vector3(-6.6f + g * 4.9f + i * 0.82f, 0f, 0f), 20f, i % 2 == 0 ? "idle" : "walk");
                var lab = new Label3D { Text = gr.label, FontSize = 44, PixelSize = 0.004f, Modulate = new Color("#f3e6c8"), OutlineSize = 10, Position = new Vector3(-4.95f + g * 4.9f, 2.25f, 0f) };
                root.AddChild(lab); made.Add(lab);
            }
            ortho.GlobalPosition = new Vector3(0f, 2.6f, 14f); ortho.LookAt(new Vector3(0f, 1.6f, 0f), Vector3.Up); ortho.Size = 8.6f; ortho.MakeCurrent();
            await Frames(10);
            if (!headless) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            if (!headless) GetViewport().GetTexture().GetImage().SavePng($"{dir}/1{(char)('a' + half)}_districts.png");
            Clear();
        }
        // 2. the street: 36 people, mixed, walking both ways and standing
        people = 0;
        var rng = new RandomNumberGenerator { Seed = 1213 };
        for (int k = 0; k < 36; k++)
        {
            var gr = groups[k % groups.Length];
            string job = gr.jobs[rng.RandiRange(0, 4)];
            var at = new Vector3(rng.RandfRange(-12f, 12f), 0f, rng.RandfRange(-4.5f, 4.5f));
            string w = words[rng.RandiRange(0, words.Length - 1)];
            Person(job, gr.district, 100 + k * 13, at, w == "walk" ? (k % 2 == 0 ? 90f : 270f) : rng.RandfRange(0f, 360f), w);
        }
        cam.GlobalPosition = new Vector3(4f, 4.2f, 15f); cam.LookAt(new Vector3(0f, 0.9f, -1f), Vector3.Up); cam.MakeCurrent();
        await Frames(12);
        // numbers: draws in this frame, and the process time with the crowd walking
        double proc = 0; int nf = 90;
        HumanRig.CrowdTicks = 0;
        for (int f = 0; f < nf; f++) { await Frames(1); proc += Performance.GetMonitor(Performance.Monitor.TimeProcess); }
        double crowdMs = HumanRig.CrowdTicks * 1000.0 / System.Diagnostics.Stopwatch.Frequency / nf;
        var draws = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
        var prims = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame);
        if (!headless) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        if (!headless) GetViewport().GetTexture().GetImage().SavePng($"{dir}/2_street.png");
        GD.Print($"[street-sheet] people={people} draws={draws} prims={prims} process_ms={proc / nf * 1000.0:0.00} old_folk={System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--old-folk") >= 0} crowd_meshes={SkinnedBody.CrowdMeshesCached} builds={SkinnedBody.CrowdMeshBuilds} hits={SkinnedBody.CrowdMeshHits} mean_verts={SkinnedBody.CrowdMeshVertsMean} lods={SkinnedBody.CrowdLodMeshes} crowd_pose_ms_per_frame={crowdMs:0.000}");
        // the empty street, for the crowd's share of the draws
        Clear();
        await Frames(6);
        double proc0 = 0;
        for (int f = 0; f < 30; f++) { await Frames(1); proc0 += Performance.GetMonitor(Performance.Monitor.TimeProcess); }
        GD.Print($"[street-sheet] empty street draws={RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} process_ms={proc0 / 30 * 1000.0:0.00}");
        // 3. close: a few faces in the street
        GD.Print($"[street-sheet] done -> {dir}");
    }

    /// <summary>12/30: the Warrenkin (at home, their faces from the side and the front, and the one who hides in the city) and the
    /// street crowd's people up close. godot --path . res://tests/screenshots.tscn -- --kin-sheet[=DIR].</summary>
    async System.Threading.Tasks.Task KinSheet()
    {
        var arg = System.Array.Find(OS.GetCmdlineUserArgs(), a => a.StartsWith("--kin-sheet="));
        var dir = arg != null ? arg[12..] : ProjectSettings.GlobalizePath("user://kin_sheet");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        var size = new Vector2I(1600, 900); DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        Remiris.Art.LivingBodies.Immediate = true;
        var root = new Node3D(); AddChild(root);
        root.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color("#8a8f9a"), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color("#a8b0c0"), AmbientLightEnergy = 0.6f, TonemapMode = Godot.Environment.ToneMapper.Aces } });
        root.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-38f, 30f, 0f), LightEnergy = 1.1f, LightColor = new Color("#ffe6c4"), ShadowEnabled = true });
        root.AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(80f, 80f) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#6e6a62"), Roughness = 1f } });
        var cam = new Camera3D { Fov = 30f }; root.AddChild(cam); cam.MakeCurrent();
        async System.Threading.Tasks.Task Shot(string name, Vector3 eye, Vector3 look)
        {
            cam.LookAtFromPosition(eye, look); await Frames(4);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng($"{dir}/{name}.png"); GD.Print($"[kin-sheet] {name} draws={RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}");
        }
        for (int i = 0; i < 8; i++)
        {   // six of them, one hidden in the city's clothes, and an ordinary neighbour to measure by
            var n = i == 6 ? Remiris.Art.LivingBodies.Folk("warrenkin_hidden", "lumen_ring", 3) : i == 7 ? Remiris.Art.LivingBodies.Folk("settler", "outskirts", 2) : Remiris.Art.LivingBodies.Folk("warrenkin", "outskirts", i);
            root.AddChild(n); n.Position = new Vector3(-3.5f + i, 0f, 0f); n.RotationDegrees = new Vector3(0f, i % 3 == 1 ? 55f : i % 3 == 2 ? -35f : 8f, 0f);
            Remiris.Art.LivingBodies.Play(n, i == 3 ? "walk" : "idle");
        }
        await Frames(30);
        await Shot("1_kin", new(0f, 1.5f, 9.5f), new(0f, 0.95f, 0f));
        await Shot("2_faces", new(-2.5f, 1.62f, 2.6f), new(-2.5f, 1.42f, 0f));
        await Shot("3_faces", new(1.6f, 1.62f, 3.2f), new(1.6f, 1.4f, 0f));
        await Shot("4_back", new(-2.4f, 1.8f, -3.2f), new(-2.4f, 1.35f, 0f));
        // the street crowd: the same people posed on the GPU, near and far bodies side by side
        var kinds = new[] { "letter_runner", "bread_seller", "clerk", "dock_porter", "house_servant", "guard" }.Select((j, i) => Remiris.Art.StreetCrowd.KindFor(j, "lumen_ring", i)).ToList();
        var crowd = Remiris.Art.StreetCrowd.Make(kinds, 40); root.AddChild(crowd);
        var rng = new System.Random(4); var ws = new List<(Remiris.Art.StreetCrowd.Walker w, Vector3 at, float v)>();
        for (int i = 0; i < 18; i++) ws.Add((Remiris.Art.StreetCrowd.Person(kinds[i % 6], rng), new Vector3(16f + (i % 6) * 1.1f, 0f, -(i / 6) * 9f), i % 3 == 0 ? 1.3f : i % 3 == 1 ? 0f : 3.4f));
        async System.Threading.Tasks.Task Run(int frames)
        {
            for (int f = 0; f < frames; f++)
            {
                crowd.Begin();
                for (int i = 0; i < ws.Count; i++) { var (w, at, v) = ws[i]; Remiris.Art.StreetCrowd.Advance(ref w, 1f / 60f, v, new Vector3(0.35f, 0f, 1f)); crowd.Put(w, at); ws[i] = (w, at, v); }
                crowd.End(); await Frames(1);
            }
        }
        cam.LookAtFromPosition(new(18.8f, 1.7f, 7f), new(18.8f, 0.9f, 0f));
        await Run(80); await Shot("5_crowd", new(18.8f, 1.7f, 7f), new(18.8f, 0.9f, 0f));
        await Run(9); await Shot("6_crowd", new(18.8f, 1.7f, 7f), new(18.8f, 0.9f, 0f));
        root.QueueFree(); await Frames(2);
        // and the Deep Warren with its people in it
        var lv = Remiris.Levels.Blockout.Build(this, "rabbit_valley", Vector3.Zero, null, spawnFoes: false);
        await Frames(3);
        var wk = (Remiris.Levels.WarrenKit)lv.Kit; wk.Feet = lv.ToGlobal(new Vector3(60f, 0f, -200f));
        var c2 = new Camera3D { Fov = 50f, Far = 3000f }; AddChild(c2); c2.MakeCurrent(); cam = c2;
        for (int i = 0; i < 200; i++) { wk.Step(1f / 60f); await Frames(1); }
        cam = c2; c2.MakeCurrent();
        await Shot("7_warren", lv.ToGlobal(new Vector3(22f, 2.6f, -214f)), lv.ToGlobal(new Vector3(2f, 2.6f, -262f)));
        await Shot("8_gate", lv.ToGlobal(new Vector3(6f, 2.2f, -14f)), lv.ToGlobal(new Vector3(-8f, 1.4f, -2f)));
        GD.Print($"[kin-sheet] done -> {dir}");
    }
}
