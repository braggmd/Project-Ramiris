using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>v9 art swap (DRAFT): before-and-after frames of Holm's yard, Pyre, Hoarfrost and a Keeper fight.
/// Run twice: godot --path . res://tests/screenshots.tscn -- --art-swap --art-label=after
/// and with -- --art-swap --art-label=before --greybox. Frames go to user://art_swap/&lt;label&gt;_&lt;shot&gt;.png.</summary>
public partial class ScreenshotDirector
{
    async Task ArtSwapShots()
    {
        var size = new Vector2I(1280, 720);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        var args = OS.GetCmdlineUserArgs();
        string label = System.Array.Find(args, a => a.StartsWith("--art-label="))?["--art-label=".Length..] ?? (Remiris.Art.ProxyArt.On ? "after" : "before");
        var dir = ProjectSettings.GlobalizePath("user://art_swap");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false;
        P.Health.GodMode = true;
        if (P.Hud != null) P.Hud.Visible = false;
        var cam = new Camera3D { Fov = 55f };
        _main.AddChild(cam);
        await Frames(20);
        P.Cam?.SetProcess(false);
        cam.MakeCurrent();
        async Task Shot(string name, Vector3 from, Vector3 at, int wait = 30)
        {
            for (int i = 0; i < wait; i++) { cam.MakeCurrent(); cam.GlobalPosition = from; cam.LookAt(at, Vector3.Up); await Frames(1); }
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var path = $"{dir}/{label}_{name}.png";
            GetViewport().GetTexture().GetImage().SavePng(path);
            GD.Print($"[art-swap] {path}");
        }
        void Face(Vector3 t) { var to = t - P.GlobalPosition; to.Y = 0f; P.Movement.Teleport(P.GlobalPosition, Mathf.Atan2(-to.X, -to.Z)); }

        // ---- 1. Holm's yard: the player, Sergeant Holm and the sparring knight
        var home = new Vector3(30f, 0.05f, -55f);
        P.Movement.Teleport(home + new Vector3(0f, 0f, 2.4f), 0f);
        StoryFlags.ClearPrefix("ob."); StoryFlags.ClearPrefix("prompt."); StoryFlags.ClearPrefix("scene.ob_");
        var c = Campaign.DebugIdle(_main, P);
        await Frames(3);
        c.DebugYardAt(home + new Vector3(3f, 0f, 1f));
        await Frames(2);
        var knight = EnemyAI.Spawn(_main, "cultist", home + new Vector3(-1.6f, 0f, -0.6f), 0.4f, tag: "yard");
        knight.Freeze_(true);
        await Frames(5);
        Face(knight.GlobalPosition);
        P.CombatOverride = () => true;
        P.Stamina.Refill(); P.Combat.TryAttack();
        await Shot("yard", home + new Vector3(4.5f, 2.2f, 5.5f), home + new Vector3(0.2f, 1.1f, 0.6f), 12);
        c.QueueFree(); knight.QueueFree();
        await Frames(5);

        // ---- 2. Pyre: the first rooms, with a cultist and a thrall ahead
        var pyre = Blockout.Build(_main, "pyre", new Vector3(0f, 200f, 0f), P, false);
        var r0 = pyre.Data.Rooms[0];
        var door = pyre.Entry(r0.Id);
        var fwd = pyre.World(r0, new Vector3(0f, 0f, 6f)) - pyre.World(r0, Vector3.Zero); fwd.Y = 0f; fwd = fwd.Normalized();
        P.Movement.Teleport(door + fwd * 1.5f, Mathf.Atan2(-fwd.X, -fwd.Z));
        await Frames(10);
        var right = fwd.Cross(Vector3.Up);
        var foes = new List<EnemyAI>
        {
            EnemyAI.Spawn(_main, "cultist", door + fwd * 5f + right * 1.2f, Mathf.Atan2(fwd.X, fwd.Z)),
            EnemyAI.Spawn(_main, "thrall", door + fwd * 7f - right * 1.5f, Mathf.Atan2(fwd.X, fwd.Z)),
        };
        foreach (var f in foes) f.Freeze_(true);
        await Shot("pyre", door - fwd * 1.2f + Vector3.Up * 2.6f + right * 0.6f, door + fwd * 7f + Vector3.Up * 1.0f);
        // ---- 4. a Keeper fight: the Cinder Warden in the Pyre arena
        var spot = pyre.KeeperSpot;
        foreach (var f in foes) f.QueueFree();
        var bd = BossData.Load("keeper_cinder_warden", new List<string>());
        var boss = EnemyAI.Spawn(_main, bd.Body, spot.pos, spot.yaw);
        await Frames(3);
        boss.Freeze_(true);
        var run = BossRunner.Attach(boss, bd, P, _ => true);
        run.Moves?.Calm(9999f);
        await Frames(5);
        var bfw = boss.Forward; bfw.Y = 0f; bfw = bfw.Normalized();
        P.Movement.Teleport(boss.GlobalPosition + bfw * 3.0f + Vector3.Up * 0.1f, 0f);
        await Frames(3);
        Face(boss.GlobalPosition);
        P.Stamina.Refill(); P.Combat.TryAttack();
        var side = bfw.Cross(Vector3.Up).Normalized();
        await Shot("keeper", boss.GlobalPosition + bfw * 6.5f + side * 3.0f + Vector3.Up * 3.0f, boss.GlobalPosition + bfw * 1.2f + Vector3.Up * 1.6f, 14);
        boss.QueueFree();
        pyre.QueueFree();
        await Frames(5);

        // ---- 3. Hoarfrost: the first rooms
        var hoar = Blockout.Build(_main, "hoarfrost", new Vector3(0f, 400f, 0f), P, false);
        var h0 = hoar.Data.Rooms[0];
        var hd = hoar.Entry(h0.Id);
        fwd = hoar.World(h0, new Vector3(0f, 0f, 6f)) - hoar.World(h0, Vector3.Zero); fwd.Y = 0f; fwd = fwd.Normalized();
        P.Movement.Teleport(hd + fwd * 1.5f, Mathf.Atan2(-fwd.X, -fwd.Z));
        await Frames(10);
        right = fwd.Cross(Vector3.Up);
        await Shot("hoarfrost", hd - fwd * 1.2f + Vector3.Up * 2.8f + right * 0.6f, hd + fwd * 9f + Vector3.Up * 1.2f);
    }
}
