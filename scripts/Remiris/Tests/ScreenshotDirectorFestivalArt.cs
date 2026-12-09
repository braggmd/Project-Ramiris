using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Levels;
using Remiris.Player;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    /// <summary>v10 Festival course art (DRAFT, art thread 12/04): fixed views down the opening's streets for a before and after.
    /// godot --path . res://tests/screenshots.tscn -- --festival-art [--art-label=after|before] [--greybox]
    /// -> user://festival_art/&lt;label&gt;_&lt;view&gt;.png. Views are in the course file's frame (x toward the Citadel, z north, y up).</summary>
    async Task FestivalArtShots()
    {
        var size = new Vector2I(1600, 900);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        var args = OS.GetCmdlineUserArgs();
        string label = System.Array.Find(args, a => a.StartsWith("--art-label="))?.Substring("--art-label=".Length) ?? (Remiris.Art.ProxyArt.On ? "after" : "before");
        var dir = ProjectSettings.GlobalizePath("user://festival_art");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        var player = GD.Load<PackedScene>("res://scenes/player.tscn").Instantiate<PlayerController>();
        player.Name = "Player";
        AddChild(player);
        await Frames(8);
        player.HelpVisible = false;
        Remiris.UI.RemirisHud.HideVitals = true;
        var cam = new Camera3D { Fov = 60f, Far = 1500f };
        AddChild(cam);
        var was = Remiris.Story.WorldState.Get("origin");
        var plan = new (string origin, (string name, Vector3 eye, Vector3 look)[] views)[]
        {
            ("family", new (string, Vector3, Vector3)[]
            {
                ("1_family_flat_inside", new(63.4f, 11.4f, 2.3f), new(57.5f, 6.5f, 0.6f)),
                ("2_family_flat_door", new(60.8f, -2.5f, 1.4f), new(60f, 8f, 2.6f)),
                ("3_plaza_stalls", new(5f, -16.5f, 2.1f), new(-4.5f, -23f, 0.8f)),
                ("4_gate_room", new(231f, -77f, 4.4f), new(243f, -74f, 3.6f)),
                ("p1_parent", new(62.5f, 10.5f, 1.7f), new(59f, 7.2f, 1.1f)),
                ("p2_bell_game", new(9f, -6.5f, 1.7f), new(13f, -13f, 1.1f)),
                ("p3_lamp_tender", new(17f, 19.5f, 1.6f), new(21f, 25f, 1.2f)),
                ("p4_tag_children", new(-6f, -14.5f, 1.9f), new(-3.5f, -22f, 0.9f)),
                ("p5_speech_balcony", new(-12f, 7f, 3.2f), new(-22.5f, 3f, 4.8f)),
                ("p6_spare_runner", new(123.5f, -27f, 1.5f), new(120.2f, -30.6f, 0.3f)),
                ("q1_bell_game_props", new(9.5f, -8.5f, 2.2f), new(9f, -12.2f, 1.2f)),
                ("q2_speech_gallery", new(-14f, -9f, 2.4f), new(-22.5f, 2f, 3.6f)),
                ("q3_lamp_row_bell", new(98f, 1.5f, 2.2f), new(103f, -3f, 2f)),
                ("p9_hooded_alley_cart", new(30.2f, -19.6f, 1.7f), new(35f, -20.2f, 0.6f)),
                ("p7_gate_katrina", new(232.5f, -73f, 3.9f), new(237f, -77.5f, 3.1f)),
                ("s1_spine_stair", new(216f, -68f, 2.6f), new(228f, -76f, 1.2f)),   // 12/09 stair check (no steps sinking into the street)
                ("s2_halo_stair_foot", new(14.5f, 21.5f, 1.8f), new(20f, 27.75f, 0.4f)),
                ("h1_spoke_houses", new(60f, -2f, 2.2f), new(90f, -2f, 4f)),   // 12/09 house silhouettes along the east spoke
                ("s3_spine_street", new(170f, -47f, 1.9f), new(200f, -63f, 0.6f)),   // 12/09 the Spine street's setts, gutter and kerbs
                ("c1_cascade_grates", new(14f, 7f, 2.4f), new(22f, 4f, 0f)),   // 12/09 the Cascade's grates (shut before the Cascade)
            }),
            ("orphan", new (string, Vector3, Vector3)[] { ("5_orphan_yard", new(55f, 7f, 3.6f), new(63f, 11.5f, 0.6f)), ("6_orphan_names", new(60f, 11.5f, 1.8f), new(57.4f, 6f, 1.1f)), ("p8_shelter_kid", new(59.5f, 11.5f, 1.4f), new(61f, 8f, 0.8f)) }),
            ("escaped", new (string, Vector3, Vector3)[] { ("7_escaped_room", new(62.2f, 11.2f, 2.0f), new(59f, 6f, 0.7f)), ("8_escaped_tally", new(60.5f, 9f, 1.5f), new(61.6f, 6f, 1.15f)) }),
        };
        foreach (var (origin, views) in plan)
        {
            Remiris.Story.WorldState.Set("origin", origin);
            var fest = Blockout.Build(this, "festival", Vector3.Up * 80f, player, false);
            player.DismissPost();
            player.TeleportTo(fest.Course.W(-40f, 40f, 0.2f), 0f);
            await Frames(10);
            cam.MakeCurrent();
            foreach (var (name, eye, look) in views)
            {
                cam.GlobalPosition = fest.Course.W(eye.X, eye.Y, eye.Z);
                cam.LookAt(fest.Course.W(look.X, look.Y, look.Z), Vector3.Up);
                await Frames(12);
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                GetViewport().GetTexture().GetImage().SavePng($"{dir}/{label}_{name}.png");
                GD.Print($"[festart] {dir}/{label}_{name}.png ");
            }
            fest.QueueFree();
            await Frames(4);
        }
        Remiris.Story.WorldState.Set("origin", was);
        // Act 1 people: the Pyre echo figure, and cutscene Thralls beside it
        var pyre = Blockout.Build(this, "pyre", new Vector3(4000f, 80f, 0f), player, false);
        await Frames(10);
        var echo = pyre.Echoes.FirstOrDefault(e => e.Room.Id == "pyre_r6") ?? pyre.Echoes.FirstOrDefault();
        if (echo != null)
        {
            echo.Begin(); echo.Step(1.2f);
            var fig = echo.Figures[0];
            player.TeleportTo(fig.GlobalPosition + new Vector3(30f, 0f, 30f), 0f);
            var fwd = fig.GlobalBasis.Z; fwd.Y = 0f; fwd = fwd.Normalized();
            var side = fwd.Cross(Vector3.Up);
            cam.MakeCurrent();
            cam.GlobalPosition = fig.GlobalPosition + fwd * 3.2f + side * 1.2f + Vector3.Up * 1.6f;
            cam.LookAt(fig.GlobalPosition + Vector3.Up * 1f, Vector3.Up);
            await Frames(12);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng($"{dir}/{label}_a1_pyre_echo.png");
            foreach (var f in echo.Figures) f.Visible = false;
            for (int i = 0; i < 3; i++)
            {
                var t = new Node3D { Name = "ThrallShot" + i };
                pyre.AddChild(t);
                t.GlobalPosition = fig.GlobalPosition + side * (i - 1) * 1.3f - fwd * (i == 1 ? 0.6f : 0f);
                t.LookAt(cam.GlobalPosition with { Y = t.GlobalPosition.Y }, Vector3.Up);
                Remiris.Story.Cutscene.BuildThrall(t, false);
            }
            await Frames(12);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng($"{dir}/{label}_a1_cutscene_thralls.png");
            GD.Print($"[festart] {dir}/{label}_a1_*.png");
        }
        pyre.QueueFree();
    }
}
