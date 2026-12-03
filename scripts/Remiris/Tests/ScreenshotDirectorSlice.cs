using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Levels;
using Remiris.Player;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>Frames for the slice review. Launch: godot res://tests/screenshots.tscn -- --slice-review</summary>
public partial class ScreenshotDirector
{
    /// <summary>The Lockdown gate on the festival course. The harness is 1280x720, the same as the slice frames.</summary>
    async Task GateWalkShots()
    {
        DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath("res://docs/reviews/shots"));
        var player = GD.Load<PackedScene>("res://scenes/player.tscn").Instantiate<PlayerController>();
        player.Name = "Player";
        AddChild(player);
        await Frames(8);
        player.HelpVisible = false;
        Remiris.UI.RemirisHud.HideVitals = true;
        var fest = Blockout.Build(this, "festival", Vector3.Up * 80f, player, false);
        player.DismissPost();
        player.TeleportTo(fest.Course.W(220f, -75f, 0.2f), 0f);
        player.AimAt(fest.Course.W(236f, -75f, 2.6f));
        await Frames(20);
        await SaveSliceShot("gate-approach.png");
        player.TeleportTo(fest.Course.W(234f, -75f, 2.3f), 0f);
        player.AimAt(fest.Course.W(242.5f, -75f, 3.4f));
        await Frames(15);
        await SaveSliceShot("gate-room.png");
        player.TeleportTo(fest.Course.W(238f, -76.5f, 2.3f), 0f);
        player.AimAt(fest.Course.W(240.5f, -74f, 3.2f));
        await Frames(15);
        await SaveSliceShot("gate-guard.png");
    }

    async Task SliceReviewShots()
    {
        DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath("res://docs/reviews/shots"));
        var player = GD.Load<PackedScene>("res://scenes/player.tscn").Instantiate<PlayerController>();
        player.Name = "Player";
        AddChild(player);
        await Frames(8);
        player.HelpVisible = false;
        Remiris.UI.RemirisHud.HideVitals = true;

        bool two = System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--slice-two") >= 0;
        var fest = Blockout.Build(this, "festival", Vector3.Up * 80f, player, false);
        player.TeleportTo(fest.Start, fest.Course.StartYaw);
        player.AimAt(fest.Start + fest.Course.GlobalBasis.Z * -4f + Vector3.Up);
        await PhysicsFrames(210);
        if (!two) await SaveSliceShot("festival-flat.png");
        player.DismissPost();
        var street = fest.Course.W(70f, 2f, 0.2f);
        player.TeleportTo(street, 0f);
        player.AimAt(fest.Course.W(48f, 6f, 2.8f));
        await Frames(20);
        await SaveSliceShot("festival-street.png");
        bool three = System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--slice-three") >= 0;
        if (two || three)
        {
            fest.QueueFree();
            await Frames(4);
            await SlicePyreEntry(player);
            return;
        }
        player.TeleportTo(fest.Course.W(225f, -75f, 0.2f), 0f);
        var stairPlay = Cutscene.Play(this, player, "cs_p_citadel_stair");
        await Frames(20);
        await SaveSliceShot("festival-stair.png");
        Cutscene.Instance?.DebugSkip();
        await stairPlay;

        var dress = new Node3D { Name = "ShopBoards" };
        AddChild(dress);
        FestivalDressing.Build(dress);
        var shopCam = new Camera3D { Current = true, Fov = 35f };
        AddChild(shopCam);
        float shopA = Mathf.DegToRad(45f);
        var shop = new Vector3(46.75f * Mathf.Cos(shopA), 0f, -46.75f * Mathf.Sin(shopA));
        shopCam.GlobalPosition = shop.Normalized() * (shop.Length() - 11f) + Vector3.Up * 2.6f;
        shopCam.LookAt(shop + Vector3.Up * 2.7f, Vector3.Up);
        await Frames(8);
        await SaveSliceShot("festival-shop-boards.png");
        shopCam.QueueFree();

        var ui = new StoryUi();
        AddChild(ui);
        ui.ObjectiveText = QuestText.Goal("q_main_sc_p_01");
        await Frames(5);
        await SaveSliceShot("hud-vitals-hidden.png");

        fest.QueueFree();
        ui.QueueFree();
        await Frames(4);

        var pyre = await SlicePyreEntry(player);

        var r6 = pyre.Data.RoomById("pyre_r6");
        var entry = pyre.Entry("pyre_r6");
        player.TeleportTo(entry, 0f);
        await Frames(30);
        player.TeleportTo(entry + new Vector3(0, 0, -8f), 0f);
        EchoWalker echo = null;
        for (int i = 0; i < 400 && (echo == null || echo.Now == EchoWalker.State.Waiting); i++)
        {
            echo = pyre.Echoes.FirstOrDefault(e => e.Room.Id == "pyre_r6");
            await Frames(1);
        }
        if (echo != null && echo.Now == EchoWalker.State.Waiting) echo.Begin();
        var figure = echo?.Figures.FirstOrDefault();
        Camera3D echoCam = null;
        if (figure != null)
        {
            figure.Visible = true;
            echoCam = new Camera3D { Current = true, Fov = 50f };
            AddChild(echoCam);
            echoCam.GlobalPosition = figure.GlobalPosition + new Vector3(-2.6f, 1.6f, -2.4f);
            echoCam.LookAt(figure.GlobalPosition + Vector3.Up * 0.9f, Vector3.Up);
            await Frames(8);
        }
        await SaveSliceShot("pyre-echo-r6.png");
        GD.Print($"[slice-shot] echo={(echo == null ? "none" : echo.Now.ToString())} figure={(figure != null && figure.Visible)} at={(figure == null ? "-" : figure.GlobalPosition.ToString())} room={r6?.Id}");
        echoCam?.QueueFree();

        var card = new StoryUi();
        AddChild(card);
        var draft = StoryDraft.Get("labyrinth.power");
        card.CardIconPath = Campaign.PyreCardIcon;
        card.Open(draft.Title, draft.Body + "\n\nPyre is yours. (1/7 labyrinths)", new[] { "Continue" });
        await Frames(8);
        await SaveSliceShot("pyre-power-card.png");
    }

    async Task<Blockout> SlicePyreEntry(PlayerController player)
    {
        var pyre = Blockout.Build(this, "pyre", Vector3.Up * 80f, player, false);
        var door = pyre.Entry(pyre.Data.Rooms[0].Id);
        player.TeleportTo(door, 0f);
        player.AimAt(door + new Vector3(0, 1.2f, 4f));
        await Frames(20);
        await SaveSliceShot("pyre-entry.png");
        return pyre;
    }

    async Task PhysicsFrames(int n)
    {
        for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    async Task SaveSliceShot(string name)
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var img = GetViewport().GetTexture().GetImage();
        string path = ProjectSettings.GlobalizePath("res://docs/reviews/shots/" + name);
        var err = img.SavePng(path);
        GD.Print($"[slice-shot] {name} {img.GetWidth()}x{img.GetHeight()} {err}");
        int w = img.GetWidth(), h = img.GetHeight();
        string Hex(int x, int y)
        {
            var c = img.GetPixel(Mathf.Clamp(x, 0, w - 1), Mathf.Clamp(y, 0, h - 1));
            return $"#{c.R8:X2}{c.G8:X2}{c.B8:X2}";
        }
        Color best = default; int bx = 0, by = 0; float lum = -1f;
        Color dark = Colors.White; int dx = 0, dy = 0; float dlum = 99f;
        for (int y = 8; y < h; y += 6)
            for (int x = 8; x < w; x += 6)
            {
                var c = img.GetPixel(x, y);
                float L = c.R * 0.3f + c.G * 0.5f + c.B * 0.2f;
                if (L > lum) { lum = L; best = c; bx = x; by = y; }
                if (L < dlum) { dlum = L; dark = c; dx = x; dy = y; }
            }
        GD.Print($"[pixel] {name} top={Hex(w / 2, 8)} mid={Hex(w / 2, h / 2)} low={Hex(w / 2, h - 24)} ground={Hex(w / 2, h - 8)} bright={Hex(bx, by)}@{bx},{by} dark={Hex(dx, dy)}@{dx},{dy}");
    }
}
