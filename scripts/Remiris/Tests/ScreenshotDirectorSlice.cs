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
    async Task SliceReviewShots()
    {
        DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath("res://docs/reviews/shots"));
        var player = GD.Load<PackedScene>("res://scenes/player.tscn").Instantiate<PlayerController>();
        player.Name = "Player";
        AddChild(player);
        await Frames(8);
        player.HelpVisible = false;
        Remiris.UI.RemirisHud.HideVitals = true;

        var fest = Blockout.Build(this, "festival", Vector3.Up * 80f, player, false);
        player.TeleportTo(fest.Start, fest.Course.StartYaw);
        player.AimAt(fest.Start + fest.Course.GlobalBasis.Z * -4f + Vector3.Up);
        await Frames(20);
        await SaveSliceShot("festival-flat.png");
        var street = fest.Course.W(70f, 2f, 0.2f);
        player.TeleportTo(street, 0f);
        player.AimAt(fest.Course.W(40f, 8f, 1.5f));
        await Frames(20);
        await SaveSliceShot("festival-street.png");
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

        var pyre = Blockout.Build(this, "pyre", Vector3.Up * 80f, player, false);
        var door = pyre.Entry(pyre.Data.Rooms[0].Id);
        player.TeleportTo(door, 0f);
        player.AimAt(door + new Vector3(0, 1.2f, 4f));
        await Frames(20);
        await SaveSliceShot("pyre-entry.png");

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
        var figure = echo?.Figures.FirstOrDefault();
        if (figure != null && figure.Visible)
        {
            player.AimAt(figure.GlobalPosition + Vector3.Up);
            await Frames(10);
        }
        await SaveSliceShot("pyre-echo-r6.png");
        GD.Print($"[slice-shot] echo={(echo == null ? "none" : echo.Now.ToString())} figure={(figure != null && figure.Visible)} room={r6?.Id}");

        var card = new StoryUi();
        AddChild(card);
        var draft = StoryDraft.Get("labyrinth.power");
        card.CardIconPath = Campaign.PyreCardIcon;
        card.Open(draft.Title, draft.Body + "\n\nPyre is yours. (1/7 labyrinths)", new[] { "Continue" });
        await Frames(8);
        await SaveSliceShot("pyre-power-card.png");
    }

    async Task SaveSliceShot(string name)
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var img = GetViewport().GetTexture().GetImage();
        string path = ProjectSettings.GlobalizePath("res://docs/reviews/shots/" + name);
        var err = img.SavePng(path);
        GD.Print($"[slice-shot] {name} {img.GetWidth()}x{img.GetHeight()} {err}");
    }
}
