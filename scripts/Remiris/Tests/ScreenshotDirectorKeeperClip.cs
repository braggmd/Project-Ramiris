using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 combat round 3: a scripted clip of Holm's yard, the Rime Bride and the Linesman.
/// Run: godot --path . --rendering-driver opengl3 res://tests/screenshots.tscn -- --keeper-clip
/// Frames go to user://clip_keepers/ (every second frame).</summary>
public partial class ScreenshotDirector
{
    async Task KeeperClip()
    {
        var size = new Vector2I(960, 540);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false;
        P.Health.GodMode = true;
        if (P.Hud != null) P.Hud.Visible = false;
        string only = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--keeper-clip="))?["--keeper-clip=".Length..] ?? "";
        bool Part(string n) => only.Length == 0 || only == n;
        var dir = ProjectSettings.GlobalizePath("user://clip_keepers");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        foreach (var f in DirAccess.GetFilesAt(dir)) DirAccess.RemoveAbsolute($"{dir}/{f}");
        var home = new Vector3(30f, 0.05f, -55f);
        P.Movement.Teleport(home + new Vector3(0f, 0f, 2.4f), 0f);
        await Frames(30);
        var cam = new Camera3D { Fov = 50f };
        _main.AddChild(cam); cam.MakeCurrent();
        P.Cam?.SetProcess(false);
        var layer = new CanvasLayer { Layer = 50 };
        var caption = new Label { Position = new Vector2(24, 470), Size = new Vector2(912, 50) };
        caption.AddThemeFontSizeOverride("font_size", 26);
        caption.AddThemeColorOverride("font_outline_color", Colors.Black);
        caption.AddThemeConstantOverride("outline_size", 8);
        var step = new Label { Position = new Vector2(24, 20), Size = new Vector2(912, 40) };
        step.AddThemeFontSizeOverride("font_size", 22);
        step.AddThemeColorOverride("font_color", new Color(0.75f, 0.9f, 1f));
        step.AddThemeColorOverride("font_outline_color", Colors.Black);
        step.AddThemeConstantOverride("outline_size", 6);
        layer.AddChild(caption); layer.AddChild(step); AddChild(layer);
        layer.Visible = !NoCaptions;   // trailer capture: -- --no-captions
        P.CombatOverride = () => true;

        Node3D focus = null; float camBack = 4.5f, camUp = 1.8f;
        int frame = 0, saved = 0;
        System.Func<string> sub = () => "";
        async Task Run(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                var mid = focus != null && IsInstanceValid(focus) ? (P.GlobalPosition + focus.GlobalPosition) * 0.5f : P.GlobalPosition;
                var at = mid + Vector3.Up * 1.0f;
                cam.GlobalPosition = at + P.GlobalBasis * new Vector3(camBack, camUp, 0.8f);
                cam.LookAt(at, Vector3.Up);
                step.Text = sub();
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                if (frame++ % 2 == 0) GetViewport().GetTexture().GetImage().SavePng($"{dir}/f{saved++:00000}.png");
            }
        }
        async Task Swing(int n)
        {
            for (int i = 0; i < n; i++)
            {
                P.Stamina.Refill();
                bool ok = false;
                for (int f = 0; f < 120 && !ok; f++) { ok = P.Combat.TryAttack(); if (!ok) await Run(1); }
                await Run(1);
            }
            for (int f = 0; f < 200 && P.Combat.Phase != CombatPhase.Idle; f++) await Run(1);
        }
        async Task Move(BossMoves m, EnemyAI body, string id) { m.DebugStart(id); int n = 0; while (m.Now != BossMoves.Step.Idle && n++ < 300) { body.Freeze_(true); await Run(1); } body.Freeze_(true); }
        void Face(Node3D t) { var to = t.GlobalPosition - P.GlobalPosition; to.Y = 0f; P.Movement.Teleport(P.GlobalPosition, Mathf.Atan2(-to.X, -to.Z)); }

        // ---- 1. Holm's yard
        if (Part("yard")) {
        StoryFlags.ClearPrefix("ob."); StoryFlags.ClearPrefix("prompt."); StoryFlags.ClearPrefix("scene.ob_"); StoryFlags.ClearPrefix("campaign.awakened");
        var c = Campaign.DebugIdle(_main, P);
        await Frames(3);
        c.DebugYardAt(home + new Vector3(4f, 0f, 2.4f));
        await Frames(2);
        focus = c.FindChild("Holm", true, false) as Node3D;
        sub = () => c.Ui.CardOpen ? c.Ui.CardBody.Split('\n')[0] : c.YardLesson.Length > 0 ? $"Lesson: {c.YardLesson}" : "";
        caption.Text = "Stone Day: Sergeant Holm waits by the gate";
        await Run(20);
        for (int i = 0; i < 120 && !c.Ui.CardOpen; i++) await Run(1);
        caption.Text = "\"Teach me.\" Holm brings out a sparring knight";
        for (int i = 0; i < 40; i++) { if (c.Ui.CardOpen) { await Run(25); c.Ui.Choice = 0; } await Run(2); }
        var k = c.YardKnight;
        if (k != null)
        {
            focus = k;
            var to = k.GlobalPosition - P.GlobalPosition; to.Y = 0f;
            P.Movement.Teleport(k.GlobalPosition - to.Normalized() * 1.4f, Mathf.Atan2(-to.X, -to.Z));
            await Run(10);
            caption.Text = "Lesson one: run a string. The prompt card shows once";
            await Swing(3);
            await Run(60);
            for (int i = 0; i < 30; i++) { if (c.Ui.CardOpen) { await Run(20); c.Ui.Choice = 0; } await Run(2); }
        }
        sub = () => "";
        c.QueueFree();
        if (k != null && IsInstanceValid(k)) k.QueueFree();
        await Run(10);
        }

        // ---- 2. the Rime Bride
        if (Part("bride")) {
        P.Movement.Teleport(home + new Vector3(0f, 0f, 2.4f), 0f);
        ElementWorld.Reset();
        ElementWorld.Paint(home + new Vector3(0f, 0f, 3f), new Vector2(10f, 12f), Surface.Water, false);
        var bd = BossData.Load("keeper_rime_bride", new List<string>());
        var bride = EnemyAI.Spawn(_main, bd.Body, home, 0f);
        await Frames(3);
        bride.Freeze_(true);
        var run = BossRunner.Attach(bride, bd, P, _ => true);
        var mv = run.Moves;
        mv.Calm(9999f);
        focus = bride; camBack = 6f; camUp = 2.6f;
        sub = () => mv.LastTell;
        Face(bride);
        caption.Text = "The Rime Bride: her lantern shows the echo of your last string";
        await Run(30);
        await Swing(3); await Run(40);
        caption.Text = "Mirror step: one string comes back blockable";
        await Move(mv, bride, "mirror_step"); await Run(20);
        P.Movement.Teleport(home + new Vector3(0f, 0f, 2.4f), 0f); Face(bride);
        await Swing(3); await Run(40);
        caption.Text = "The same string twice in a row: the echo comes back white, unblockable";
        await Move(mv, bride, "mirror_step"); await Run(20);
        P.Movement.Teleport(home + new Vector3(0f, 0f, 6f), 0f); Face(bride);
        caption.Text = "Ice lance: a crimson thrust tell, and the floor along it freezes";
        await Move(mv, bride, "ice_lance"); await Run(30);
        mv.SeeCast(Polarity.Thermal);
        caption.Text = "Copy cast: she throws your own last power back where you stood";
        P.Movement.Teleport(home + new Vector3(3f, 0f, 4f), 0f); Face(bride);
        await Move(mv, bride, "copy_cast"); await Run(30);
        caption.Text = "Frost veil: a low freezing sweep. Jump it";
        P.Movement.Teleport(home + new Vector3(0f, 0f, 3f), 0f); Face(bride);
        await Move(mv, bride, "frost_veil"); await Run(40);
        bride.QueueFree();
        await Run(5);
        }

        // ---- 3. the Linesman (a ring of six posts; the Stormheart level owns the real yard)
        var errs2 = new List<string>();
        if (!Part("linesman")) return;
        ElementWorld.Reset();
        P.Movement.Teleport(home + new Vector3(0f, 0f, 3f), 0f);
        var ld = BossData.Load("keeper_linesman", errs2);
        var lb = EnemyAI.Spawn(_main, ld.Body, home, 0f);
        await Frames(3);
        lb.Freeze_(true);
        var lr = BossRunner.Attach(lb, ld, P, _ => true);
        var lm = lr.Moves;
        lm.Calm(9999f);
        var live = new bool[] { true, true, true, true, true, true };
        Vector3 PostAt(int i) { float a = Mathf.Tau * i / 6f; return home + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 7f; }
        var tops = new List<StandardMaterial3D>();
        for (int i = 0; i < 6; i++)
        {
            var post = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.15f, BottomRadius = 0.2f, Height = 2.2f }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#8a5a2b"), Metallic = 0.7f } };
            _main.AddChild(post); post.GlobalPosition = PostAt(i) + Vector3.Up * 1.1f;
            var mat = new StandardMaterial3D { AlbedoColor = new Color("#bfe6ff"), EmissionEnabled = true, Emission = new Color("#5fb8ff"), EmissionEnergyMultiplier = 3f };
            var top = new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.25f, Height = 0.5f }, MaterialOverride = mat };
            _main.AddChild(top); top.GlobalPosition = PostAt(i) + Vector3.Up * 2.35f;
            tops.Add(mat);
        }
        var rails = new List<StandardMaterial3D>();
        for (int i = 0; i < 6; i++)
        {
            var a = PostAt(i); var b = PostAt((i + 1) % 6);
            var mat = new StandardMaterial3D { AlbedoColor = new Color("#9fd8ff"), EmissionEnabled = true, Emission = new Color("#5fb8ff"), EmissionEnergyMultiplier = 1.5f };
            var rail = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.12f, 0.06f, a.DistanceTo(b)) }, MaterialOverride = mat };
            _main.AddChild(rail);
            rail.GlobalPosition = (a + b) * 0.5f + Vector3.Up * 0.08f;
            rail.LookAt(b + Vector3.Up * 0.08f, Vector3.Up);
            rails.Add(mat);
        }
        void Rails() { for (int i = 0; i < 6; i++) { bool on = live[i] && live[(i + 1) % 6]; rails[i].EmissionEnabled = on; rails[i].AlbedoColor = on ? new Color("#9fd8ff") : new Color("#2a2a2a"); } }
        void Cut(int i) { live[i] = false; tops[i].EmissionEnabled = false; tops[i].AlbedoColor = new Color("#333"); Rails(); }
        lm.Posts = () => Enumerable.Range(0, 6).Select(i => (PostAt(i), live[i])).ToList();
        lm.MendHook = () => { int i = System.Array.IndexOf(live, false); if (i >= 0) { live[i] = true; tops[i].EmissionEnabled = true; tops[i].AlbedoColor = new Color("#bfe6ff"); Rails(); } };
        focus = lb; camBack = 9f; camUp = 4.5f;
        sub = () => lm.LastTell;
        caption.Text = "The Linesman: six live posts, rails of current between them";
        await Run(30);
        P.Movement.Teleport((PostAt(1) + PostAt(2)) * 0.5f, 0f); Face(lb);
        caption.Text = "Ring surge: unblockable along every rail between two live posts";
        await Move(lm, lb, "ring_surge"); await Run(20);
        GD.Print($"[keeper-clip] linesman p={P.GlobalPosition} lb={lb.GlobalPosition} home={home}");
        caption.Text = "Cut a post: that rail goes dead, a safe gap";
        Cut(2); await Run(30);
        await Move(lm, lb, "ring_surge"); await Run(20);
        caption.Text = "Switch flip: he reaches for a cut post and mends it";
        await Move(lm, lb, "switch_flip"); await Run(30);
        P.Movement.Teleport(PostAt(4) + (PostAt(4) - home).Normalized() * 1.5f, 0f); Face(lb);
        caption.Text = "Arc jump: he lands by the live post nearest you";
        await Move(lm, lb, "arc_jump"); await Run(40);
        GD.Print($"[keeper-clip] frames={saved} dir={dir} surge={lm.SurgeHits}/{lm.SurgeSafe} jumps={lm.Jumps} mends={lm.Mends}");
    }
}
