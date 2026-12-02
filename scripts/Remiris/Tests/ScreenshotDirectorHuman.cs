using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Player;

namespace Remiris.Tests;

/// <summary>--human: the low-poly human player rig in its main poses, side and three-quarter views. Saves to user://shots_human/.</summary>
public partial class ScreenshotDirector
{
    async Task HumanShots()
    {
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_human");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        P.Movement.Teleport(Remiris.Debugging.TestRoom.SetupPad, 0f);
        await Frames(30);
        var cam = new Camera3D { Fov = 50f };
        _main.AddChild(cam);
        cam.MakeCurrent();
        P.Cam?.SetProcess(false);
        async Task Shot(string name, Vector3 offset, int frames = 20)
        {
            for (int i = 0; i < frames; i++)
            {
                var at = P.GlobalPosition + new Vector3(0, P.ChildMode ? 0.6f : 0.95f, 0);
                cam.GlobalPosition = at + P.GlobalBasis * offset;
                cam.LookAt(at, Vector3.Up);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            RenderingServer.ForceDraw();
            var img = GetViewport().GetTexture().GetImage();
            img.SavePng($"{dir}/{name}.png");
            GD.Print($"[human-shot] {name} pose={P.Rig?.Pose}");
        }
        var side = new Vector3(3.2f, 0.2f, 0f);
        var quarter = new Vector3(2.2f, 0.5f, -2.4f);
        await Shot("01_idle", quarter, 40);
        await Shot("01b_face", new Vector3(0.3f, 0.75f, -1.1f), 4);
        Input.ActionPress(InputActions.MoveForward);
        await Shot("02_walk", side, 25);
        Input.ActionPress(InputActions.Sprint);
        await Shot("03_sprint", side, 45);
        Input.ActionRelease(InputActions.Sprint);
        Input.ActionRelease(InputActions.MoveForward);
        await Frames(30);
        Input.ActionPress(InputActions.Jump);
        await Shot("04_jump", side, 8);
        Input.ActionRelease(InputActions.Jump);
        await Shot("05_fall", side, 22);
        await Frames(40);
        Input.ActionPress(InputActions.Duck);
        await Shot("06_crouch", quarter, 30);
        Input.ActionRelease(InputActions.Duck);
        P.Movement.ForceStand();
        await Frames(30);
        Input.ActionPress(InputActions.Attack);
        await Frames(3);
        Input.ActionRelease(InputActions.Attack);
        await Shot("07_attack", quarter, 6);
        await Shot("07b_attack", quarter, 6);
        await Frames(60);
        P.SetChildMode(true);
        await Frames(10);
        Input.ActionPress(InputActions.MoveForward);
        await Shot("08_child_walk", quarter, 30);
        Input.ActionRelease(InputActions.MoveForward);
        P.SetChildMode(false);

        // NPC line-up: Festival looks, a King's Guard mid-swing, a scripted cultist and a fallen guard
        P.Movement.Teleport(Remiris.Debugging.TestRoom.SetupPad, 0f);
        await Frames(10);
        var root = new Node3D { Name = "NpcLineup" };
        _main.AddChild(root);
        string[] looks = { "stallholder", "father", "mother", "son", "girl", "clerk", "brin", "lamplighter" };
        var basePos = P.GlobalPosition + new Vector3(-4.2f, 0f, -4f);
        for (int i = 0; i < looks.Length; i++)
            Remiris.AI.FestivalNpc.Make(root, looks[i], basePos + new Vector3(i * 1.2f, 0f, 0f), 0f).Rotation = Vector3.Zero;
        var g = Remiris.AI.AttackGuard.Make(root, basePos + new Vector3(1.5f, 0f, -2.2f), "ShotGuard");
        var cu = Remiris.AI.ScriptedCultist.Make(root, basePos + new Vector3(3.0f, 0f, -2.6f), "ShotCultist", 50f);
        var walker = Remiris.AI.FestivalNpc.Make(root, "sweets", basePos + new Vector3(6.5f, 0f, -2.5f), 0f);
        walker.Loop.Add(walker.GlobalPosition); walker.Loop.Add(walker.GlobalPosition + new Vector3(0, 0, -8f));
        P.Visible = false;
        cam.GlobalPosition = basePos + new Vector3(4.2f, 1.6f, 4.2f);
        cam.LookAt(basePos + new Vector3(4.2f, 0.9f, -1f), Vector3.Up);
        for (int i = 0; i < 40; i++)
        {
            float d = 1f / 60f;
            g.Foe = cu; g.Tick(d); cu.Tick(d, g.GlobalPosition); walker.Tick(d);
            if (i == 22) g.Swing();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        RenderingServer.ForceDraw();
        GetViewport().GetTexture().GetImage().SavePng($"{dir}/09_npcs.png");
        GD.Print($"[human-shot] 09_npcs guard={g.Rig?.Pose} walker={walker.Rig?.Pose}");
    }
}
