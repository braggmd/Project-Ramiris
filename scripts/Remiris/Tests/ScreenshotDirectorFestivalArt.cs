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
            }),
            ("orphan", new (string, Vector3, Vector3)[] { ("5_orphan_yard", new(55f, 7f, 3.6f), new(63f, 11.5f, 0.6f)), ("6_orphan_names", new(60f, 11.5f, 1.8f), new(57.4f, 6f, 1.1f)) }),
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
                GD.Print($"[festart] {dir}/{label}_{name}.png pieces={fest.Course.RoomPieces}");
            }
            fest.QueueFree();
            await Frames(4);
        }
        Remiris.Story.WorldState.Set("origin", was);
    }
}
