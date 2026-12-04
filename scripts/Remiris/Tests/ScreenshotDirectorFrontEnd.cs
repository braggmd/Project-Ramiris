using System.Threading.Tasks;
using Godot;
using Remiris.UI;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    /// <summary>Front-end art (DRAFT, art thread 12/04): the title, New Game's two picks, the save ledger, settings and pause.
    /// godot --path . res://tests/screenshots.tscn -- --front-end   -> user://front_end/&lt;name&gt;.png</summary>
    async Task FrontEndShots()
    {
        var size = new Vector2I(1600, 900);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        var dir = ProjectSettings.GlobalizePath("user://front_end");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        async Task Snap(string name)
        {
            await Frames(20);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng($"{dir}/{name}.png");
            GD.Print($"[front] {dir}/{name}.png");
        }
        TitleScreen.DryRun = true; Remiris.Core.SceneSwitcher.DryRun = true;
        var title = GD.Load<PackedScene>(Remiris.Core.SceneSwitcher.TitlePath).Instantiate<TitleScreen>();
        AddChild(title);
        await Frames(30);
        await Snap("title"); if (title.Diorama != null) { title.Menu.Visible = false; await Snap("title_scene_only"); title.Menu.Visible = true; }
        title.Difficulty.Open(); await Snap("new_game_difficulty"); title.Difficulty.Visible = false;
        title.Handed.Open(); await Snap("new_game_hand"); title.Handed.Visible = false;
        title.Slots.Open(SaveSlotsScreen.Mode.Load); await Snap("load_slots"); title.Slots.Visible = false;
        title.SettingsUi.Open(); await Snap("settings"); title.SettingsUi.Close();
        title.QueueFree(); await Frames(5);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false; P.Health.GodMode = true;
        await Frames(40);
        P.PauseUi.Open(); await Snap("pause");
        P.PauseUi.Slots?.Open(SaveSlotsScreen.Mode.Save); await Snap("save_slots");
        TitleScreen.DryRun = false; Remiris.Core.SceneSwitcher.DryRun = false;
    }
}
