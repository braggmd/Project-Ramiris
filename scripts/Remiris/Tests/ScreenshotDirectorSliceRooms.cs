using System.Threading.Tasks;
using Godot;
using Remiris.Levels;

namespace Remiris.Tests;

/// <summary>v10 art (12/04): `-- --slice-rooms DIR`: one picture of each Act 1 city room (slice_spaces), from just inside
/// its door, looking down the room (and the Keeper's hall when the file has one; --rooms-file=NAME for another file). For the art sweep's before-and-after sheet (add --greybox for the before).</summary>
public partial class ScreenshotDirector
{
    async Task SliceRoomShots()
    {
        var args = OS.GetCmdlineUserArgs();
        int at = System.Array.IndexOf(args, "--slice-rooms");
        string dir = at + 1 < args.Length && !args[at + 1].StartsWith("--") ? args[at + 1] : ProjectSettings.GlobalizePath("user://slice_rooms");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        string file = System.Array.Find(args, a => a.StartsWith("--rooms-file="))?.Substring("--rooms-file=".Length) ?? "slice_spaces";
        var lv = Blockout.Build(this, file, Vector3.Up * 80f, null, false);
        if (System.Array.IndexOf(args, "--rooms-dark") < 0) AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-50f, 30f, 0f), LightEnergy = 0.8f });   // --rooms-dark: the level's own lights only
        var cam = new Camera3D { Fov = 70f, Current = true };
        AddChild(cam);
        await Frames(6);
        foreach (var r in lv.Data.AllRooms)
        {
            var from = r.IsKeeper ? lv.World(r, new Vector3(-2f, 2.2f, 2f)) : lv.World(r, new Vector3(-r.W * 0.3f, 1.7f, 1.2f));
            var to = r.IsKeeper ? lv.World(r, new Vector3(0f, 2.5f, 22f)) : lv.World(r, new Vector3(r.W * 0.15f, 1.4f, r.L * 0.7f));
            cam.GlobalPosition = from; cam.LookAt(to, Vector3.Up);
            await Frames(8);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var img = GetViewport().GetTexture().GetImage();
            GD.Print($"[slice-rooms] {r.Id} {img.SavePng($"{dir}/{r.Id}.png")} draws={Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)}");
        }
    }
}
