using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Levels;
using Remiris.Player;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    /// <summary>v10 art: the Act 2 opening rooms (act2_spaces), one view per room (all 11) from above its entry.
    /// godot --path . res://tests/screenshots.tscn -- --act2-art --art-label=before|after [--greybox]</summary>
    async Task Act2ArtShots()
    {
        var size = new Vector2I(1600, 900);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        var args = OS.GetCmdlineUserArgs();
        string label = System.Array.Find(args, a => a.StartsWith("--art-label="))?.Substring("--art-label=".Length) ?? (Remiris.Art.ProxyArt.On ? "after" : "before");
        var dir = ProjectSettings.GlobalizePath("user://act2_art");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        var player = GD.Load<PackedScene>("res://scenes/player.tscn").Instantiate<PlayerController>();
        player.Name = "Player";
        AddChild(player);
        await Frames(8);
        player.HelpVisible = false;
        Remiris.UI.RemirisHud.HideVitals = true;
        var cam = new Camera3D { Fov = 62f, Far = 600f };
        AddChild(cam);
        var lv = Blockout.Build(this, "act2_spaces", Vector3.Up * 60f, player, spawnFoes: false);
        await Frames(10);
        player.TeleportTo(lv.ToGlobal(new Vector3(200f, 0.2f, 0f)), 0f);
        cam.MakeCurrent();
        foreach (var r in lv.Data.Rooms)
        {
            float w = r.W, l = r.L;
            cam.GlobalPosition = lv.World(r, new Vector3(w * 0.4f, Mathf.Min(r.H, 9f) * 0.75f, 1.2f));
            cam.LookAt(lv.World(r, new Vector3(0f, 0.8f, l * 0.55f)), Vector3.Up);
            await Frames(12);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng($"{dir}/{label}_{r.Id}.png");
            var draws = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
            GD.Print($"[act2art] {dir}/{label}_{r.Id}.png draws={draws}");
        }
    }
}
