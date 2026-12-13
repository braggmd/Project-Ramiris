using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Field;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>--foe-flair (12/13 flair round 4): the Cult's creatures wearing their corruption, powering up, and the
/// telegraph glint before a blow, plus the softened Aqua film. Saves user://shots_foes/*.png (Vulkan, as --auras).</summary>
public partial class ScreenshotDirector
{
    async Task FoeFlairShots()
    {
        DisplayServer.WindowSetSize(new Vector2I(960, 600));
        GetWindow().Size = new Vector2I(960, 600);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_foes");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        P.Movement.Teleport(Remiris.Debugging.TestRoom.SetupPad, 0f);
        DebugSettings.UnlimitedPowers = true; DebugSettings.InfiniteEmbodied = true;
        await Frames(30);
        var cam = new Camera3D { Fov = 45f };
        _main.AddChild(cam);
        cam.MakeCurrent();
        P.Cam?.SetProcess(false);
        // the Aqua film
        P.Embodied.TryActivate(P.Energy, Polarity.Aqua);
        var pa = P.GlobalPosition + Vector3.Up * 1.0f;
        await Shot("5_aqua_film", pa, pa + P.GlobalBasis * new Vector3(0.9f, 0.25f, -4.4f), 75);
        P.Embodied.Deactivate();
        FoeFlair.DebugAlwaysNear = true;
        var basePos = P.GlobalPosition + P.GlobalBasis * new Vector3(0f, 0f, -7f);
        var ids = new[] { "thrall", "thrall_pack", "thrall_warden", "thrall_hulk", "binder" };
        var foes = new List<EnemyAI>();
        var side = P.GlobalBasis.X;
        for (int i = 0; i < ids.Length; i++)
        {
            var e = EnemyAI.Spawn(_main, ids[i], basePos + side * ((i - 2) * 2.4f) + Vector3.Up * 0.05f, P.Rotation.Y + Mathf.Pi);
            foes.Add(e);
        }
        async Task Shot(string name, Vector3 lookAt, Vector3 from, int frames = 40)
        {
            for (int i = 0; i < frames; i++)
            {
                cam.GlobalPosition = from; cam.LookAt(lookAt, Vector3.Up);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            RenderingServer.ForceDraw();
            GetViewport().GetTexture().GetImage().SavePng($"{dir}/{name}.png");
            GD.Print($"[foe-shot] {name}");
        }
        void Freeze(EnemyAI e) { e.ProcessMode = ProcessModeEnum.Disabled; if (e.GetNodeOrNull<FoeFlair>("FoeFlair") is { } f) f.ProcessMode = ProcessModeEnum.Always; }
        await Frames(10);
        foreach (var e in foes) Freeze(e);
        var mid = basePos + Vector3.Up * 1.1f;
        await Shot("1_corruption_line", mid, mid + P.GlobalBasis * new Vector3(0f, 0.5f, 5.2f), 60);
        // close-ups
        for (int i = 0; i < foes.Count; i++)
        {
            var at = foes[i].GlobalPosition + Vector3.Up * 1.1f;
            await Shot($"2_{i}_{ids[i]}_close", at, at + P.GlobalBasis * new Vector3(0.7f, 0.25f, 2.6f), 30);
        }
        // power up: the Warden's Rage and the Hulk off its chain
        foreach (var e in new[] { foes[2], foes[3] }) e.ProcessMode = ProcessModeEnum.Inherit;
        foes[2].DebugRage(); foes[3].SnapLeash();
        await Frames(6);
        foreach (var e in new[] { foes[2], foes[3] }) Freeze(e);
        var pm = (foes[2].GlobalPosition + foes[3].GlobalPosition) * 0.5f + Vector3.Up * 1.2f;
        await Shot("3_power_up", pm, pm + P.GlobalBasis * new Vector3(0.3f, 0.5f, 4.2f), 45);
        // the telegraph: a thrall and the Hulk winding up, caught at the glint
        foreach (var i in new[] { 0, 3 })
        {
            var e = foes[i];
            e.ProcessMode = ProcessModeEnum.Inherit;
            e.Target = P;
            P.Movement.Teleport(e.GlobalPosition + P.GlobalBasis * new Vector3(0f, 0f, 2.2f), P.Rotation.Y);
            e.DebugForceWindup();
            var fl = e.GetNodeOrNull<FoeFlair>("FoeFlair");
            for (int n = 0; n < 120 && (fl == null || fl.Glint < 0.85f); n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Freeze(e);
            var at = e.GlobalPosition + Vector3.Up * 1.2f;
            await Shot($"4_{ids[i]}_telegraph", at, at + P.GlobalBasis * new Vector3(-1.8f, 0.5f, 1.6f), 2);
            e.ProcessMode = ProcessModeEnum.Inherit;
        }
        foreach (var e in foes) e.QueueFree();
        FoeFlair.DebugAlwaysNear = false;
    }
}
