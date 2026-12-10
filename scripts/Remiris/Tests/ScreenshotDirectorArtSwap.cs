using System.Linq;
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

    /// <summary>12/10 grounded look: the Hoarfrost and Volt labyrinths room by room (walled rooms from their entry door,
    /// open sites from above their edge), for the interior art pass. Shots go to user://labyrinth_art.
    /// godot --path . res://tests/screenshots.tscn -- --labyrinth-art [--art-label=before|after]</summary>
    async Task LabyrinthArtShots()
    {
        var size = new Vector2I(1280, 720);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        var args = OS.GetCmdlineUserArgs();
        string label = System.Array.Find(args, a => a.StartsWith("--art-label="))?["--art-label=".Length..] ?? "after";
        var dir = ProjectSettings.GlobalizePath("user://labyrinth_art");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false; P.Health.GodMode = true;
        if (P.Hud != null) P.Hud.Visible = false;
        var cam = new Camera3D { Fov = 60f };
        _main.AddChild(cam);
        await Frames(20);
        P.Cam?.SetProcess(false);
        async Task Shot(string name, Vector3 from, Vector3 at, int wait = 25)
        {
            for (int i = 0; i < wait; i++) { cam.MakeCurrent(); cam.GlobalPosition = from; cam.LookAt(at, Vector3.Up); await Frames(1); }
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var path = $"{dir}/{label}_{name}.png";
            GetViewport().GetTexture().GetImage().SavePng(path);
            GD.Print($"[labyrinth-art] {path}");
        }
        string only = System.Array.Find(args, a => a.StartsWith("--labyrinth="))?["--labyrinth=".Length..];   // one level per run: freeing one and building the next can crash the renderer
        foreach (var (id, y) in new[] { ("hoarfrost", 400f), ("volt", 800f) })
        {
            if (only != null && only != id) continue;
            var lv = Blockout.Build(_main, id, new Vector3(0f, y, 0f), P, false);
            await Frames(10);
            foreach (var r in lv.Data.AllRooms)
            {
                if (r.Open)
                {
                    var c = lv.World(r, Vector3.Zero);
                    float rad = Mathf.Max(r.Radius, 12f);
                    P.Movement.Teleport(c + new Vector3(rad * 0.6f, 0.5f, rad * 0.6f), 0f);
                    await Frames(4);
                    await Shot($"{id}_{r.Id}", c + new Vector3(rad * 0.9f, rad * 0.45f + 4f, rad * 0.9f), c + Vector3.Up * 2f);
                    continue;
                }
                var e = lv.Entry(r.Id);
                var fwd = lv.World(r, new Vector3(0f, 0f, 6f)) - lv.World(r, Vector3.Zero); fwd.Y = 0f; fwd = fwd.Normalized();
                P.Movement.Teleport(e + fwd * 1.5f, Mathf.Atan2(-fwd.X, -fwd.Z));
                await Frames(4);
                var right = fwd.Cross(Vector3.Up);
                float depth = r.Round ? r.Radius * 1.6f : Mathf.Min(r.L * 0.7f, 18f);
                if (r.Shaft) await Shot($"{id}_{r.Id}", e + fwd * 1f + Vector3.Up * 3f, lv.World(r, new Vector3(0f, -r.H * 0.6f, r.L * 0.5f)));
                else await Shot($"{id}_{r.Id}", e - fwd * 0.5f + Vector3.Up * 3.2f + right * 0.8f, e + fwd * depth + Vector3.Up * 1.5f);
            }
            lv.QueueFree();
            await Frames(5);
        }
    }

    /// <summary>The foe roster in game (Oriid's notes 12/03-04): every foe body in a row on open ground, frozen in its idle,
    /// spawned the way the game spawns them (beasts by eco tag, Hulk variants by tag).
    /// godot --path . res://tests/screenshots.tscn -- --foe-lineup</summary>
    async Task FoeLineup()
    {
        var size = new Vector2I(1600, 720);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        var dir = ProjectSettings.GlobalizePath("user://art_swap");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false; P.Health.GodMode = true;
        if (P.Hud != null) P.Hud.Visible = false;
        var cam = new Camera3D { Fov = 40f };
        _main.AddChild(cam);
        await Frames(20);
        P.Cam?.SetProcess(false);
        var at = new Vector3(30f, 0.05f, -40f);
        P.Movement.Teleport(at + new Vector3(0f, 0f, 30f), 0f);
        var rows = new[]
        {
            new[] { ("thrall", ""), ("thrall_pack", ""), ("skirler", ""), ("binder", ""), ("thrall_warden", ""), ("thrall_hulk", ""), ("thrall_hulk", "claw"), ("thrall_hulk", "shield") },
            new[] { ("beast", "eco:beast_hollowhorn"), ("beast", "eco:beast_stiltwing"), ("beast", "eco:beast_rimeback"), ("beast", "eco:beast_brinejaw") },
        };
        for (int r = 0; r < rows.Length; r++)
        {
            var foes = new List<EnemyAI>();
            float gap = r == 0 ? 2.6f : 3.4f;
            for (int i = 0; i < rows[r].Length; i++)
            {
                var (def, tag) = rows[r][i];
                var f = EnemyAI.Spawn(_main, def, at + new Vector3((i - (rows[r].Length - 1) / 2f) * gap, 0f, 0f), Mathf.Pi, tag: tag);
                f.Freeze_(true); foes.Add(f);
            }
            await Frames(30);
            float w = rows[r].Length * gap;
            for (int i = 0; i < 20; i++) { cam.MakeCurrent(); cam.GlobalPosition = at + new Vector3(0f, 2.2f, w * 0.62f + 2f); cam.LookAt(at + Vector3.Up * 1.2f, Vector3.Up); await Frames(1); }
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var path = $"{dir}/foe_lineup_{r + 1}.png";
            GetViewport().GetTexture().GetImage().SavePng(path);
            GD.Print($"[foe-lineup] {path}");
            foreach (var f in foes) f.QueueFree();
            await Frames(5);
        }
    }

    /// <summary>Lucendra and the open world dressed: one frame per district, a fountain, the canal, a raider camp and a town.
    /// godot --path . res://tests/screenshots.tscn -- --art-city [--art-label=after|before] [--greybox]</summary>
    async Task ArtCityShots()
    {
        var size = new Vector2I(1280, 720);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        var args = OS.GetCmdlineUserArgs();
        string label = System.Array.Find(args, a => a.StartsWith("--art-label="))?["--art-label=".Length..] ?? (Remiris.Art.ProxyArt.On ? "after" : "before");
        string only = System.Array.Find(args, a => a.StartsWith("--art-only="))?["--art-only=".Length..];
        var dir = ProjectSettings.GlobalizePath("user://art_city");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false; P.Health.GodMode = true;
        if (P.Hud != null) P.Hud.Visible = false;
        var cam = new Camera3D { Fov = 60f, Far = 2000f };
        _main.AddChild(cam);
        await Frames(10);
        P.Cam?.SetProcess(false);
        var lv = Blockout.Build(_main, "world", new Vector3(0f, 0f, 3000f), P, false);
        await Frames(10);
        var k = (RegionKit)lv.Kit;
        async Task Shot(string name, Vector3 from, Vector3 at, int wait = 20)
        {
            if (only != null && !only.Split(',').Contains(name)) return;
            P.Movement.Teleport(at + Vector3.Up * 2f, 0f);
            for (int i = 0; i < wait; i++) { cam.MakeCurrent(); cam.GlobalPosition = from; cam.LookAt(at, Vector3.Up); await Frames(1); }
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var path = $"{dir}/{label}_{name}.png";
            GetViewport().GetTexture().GetImage().SavePng(path);
            GD.Print($"[art-city] {path}");
        }
        var c = k.CityCentre;
        foreach (var (id, at) in k.CityDistricts)
        {
            var away = (at - c) with { Y = 0f };
            var dirOut = away.Length() > 1f ? away.Normalized() : Vector3.Back;
            var side = dirOut.Cross(Vector3.Up);
            float up = id == "citadel_spine" ? 60f : 38f;
            // from the city side (the Lumen Ring from the south), high enough to clear the roofs
            var from = id == "lumen_ring" ? at + new Vector3(60f, up, 80f) : at - dirOut * 85f + side * 40f + Vector3.Up * up;
            await Shot("district_" + id, from, at + Vector3.Up * 4f);
        }
        // 12/10: each district's landmark from its front (the district-centre side), a little above street height
        foreach (var (id, l) in Remiris.Art.ProxyCity.Landmarks)
        {
            if (k.FindChild("Landmark_" + id, true, false) is not Node3D lm) continue;
            var front = (lm.GlobalBasis.Z with { Y = 0f }).Normalized();
            float span = Mathf.Max(l.size.X, l.size.Z) * l.scale;
            var foot = lm.GlobalPosition + Vector3.Down * l.size.Y * 0.5f;
            await Shot("landmark_" + id, foot + front * (span * 1.25f + 10f) + front.Cross(Vector3.Up) * span * 0.45f + Vector3.Up * (6f + span * 0.18f), foot + Vector3.Up * l.size.Y * 0.45f);
        }
        if (lv.Chemistry is { } lc)
        {
            if (lc.Fountains.Count > 0) { var f = lc.Fountains[0]; await Shot("fountain", f + new Vector3(9f, 5f, 9f), f + Vector3.Up * 1.5f); }
            if (lc.CanalReaches.Count > 1)
            {
                var r = lc.CanalReaches[1];
                var m = new Vector3(r.GetCenter().X, c.Y, r.Position.Y);
                await Shot("canal", m + new Vector3(-10f, 9f, -12f), m + new Vector3(0f, 0f, 4f));
            }
        }
        foreach (var camp in k.Camps)
        {
            if (camp.Wiped) continue;
            await Shot("raider_camp", camp.At + new Vector3(38f, 18f, 30f), camp.At + Vector3.Up * 2f);
            break;
        }
        foreach (var st in k.Settlements)
        {
            if (st.State == "burned") continue;
            await Shot("town", st.At + new Vector3(30f, 14f, 34f), st.At + Vector3.Up * 3f);
            break;
        }
    }

    /// <summary>Pose sheets of the rig clips: rows of rigs, each holding one clip at a few key times.
    /// godot --path . res://tests/screenshots.tscn -- --rig-sheets [--rig-only=HR_R_slash,HR_L_slash]</summary>
    async Task RigSheets()
    {
        var size = new Vector2I(1600, 900);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        var args = OS.GetCmdlineUserArgs();
        string only = System.Array.Find(args, a => a.StartsWith("--rig-only="))?["--rig-only=".Length..];
        var dir = ProjectSettings.GlobalizePath("user://rig_sheets");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        var root = new Node3D();
        AddChild(root);
        root.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color("#1e2130"), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.6f, 0.6f, 0.65f), AmbientLightEnergy = 0.6f } });
        root.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-40f, 30f, 0f), LightEnergy = 1.1f });
        var floor = new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(80f, 80f) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#2c3044") } };
        root.AddChild(floor);
        var cam = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = 4.2f };
        root.AddChild(cam);
        var names = Remiris.Characters.HumanRig.Clips.Keys.Where(n => only == null || only.Split(',').Any(o => n.StartsWith(o))).ToList();
        const int cols = 7;
        var rigs = new List<Remiris.Characters.HumanRig>();
        var labels = new List<Label3D>();
        for (int i = 0; i < cols; i++)
        {
            var holder = new Node3D { Position = new Vector3(-5.7f + i * 1.9f, 0f, 0f) };
            root.AddChild(holder);
            var rig = Remiris.Characters.HumanRig.MakeNpc(holder, 1.83f, new Remiris.Characters.HumanRig.Look());
            rigs.Add(rig);
            var lab = new Label3D { Position = new Vector3(0f, 2.25f, 0f), FontSize = 36, PixelSize = 0.004f, Modulate = new Color("#f3e6c8") };
            holder.AddChild(lab); labels.Add(lab);
        }
        var title = new Label3D { Position = new Vector3(0f, 2.75f, 0f), FontSize = 48, PixelSize = 0.005f, Modulate = new Color("#e8b04a") };
        root.AddChild(title);
        foreach (var view in new[] { "front", "side" })
        foreach (var n in names)
        {
            var c = Remiris.Characters.HumanRig.Clips[n];
            float end = c.End;
            for (int i = 0; i < cols; i++)
            {
                float u = c.Unit == "phase" ? new[] { 0f, 0.6f, 1f, 1.5f, 2f, 2.35f, 3f }[i] : end * i / (cols - 1f) * (c.Loop ? (cols - 1f) / cols : 1f);
                rigs[i].PreviewClip = n; rigs[i].PreviewU = u;
                rigs[i].GetParent<Node3D>().Rotation = new Vector3(0f, view == "front" ? Mathf.Pi * 0.82f : Mathf.Pi * 0.5f, 0f);
                labels[i].Text = c.Unit == "phase" ? new[] { "stance", "anticipate", "windup end", "strike", "active end", "follow", "recover" }[i] : $"{u:0.00}";
                labels[i].GlobalRotation = Vector3.Zero;
            }
            title.Text = $"{n}  ({view})";
            cam.Size = 7.4f; cam.GlobalPosition = new Vector3(0f, 1.3f, 12f); cam.LookAt(new Vector3(0f, 1.3f, 0f), Vector3.Up);
            cam.MakeCurrent();
            await Frames(3);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng($"{dir}/{n}_{view}.png");
        }
        GD.Print($"[rig-sheets] {names.Count} clips -> {dir}");
    }
}
