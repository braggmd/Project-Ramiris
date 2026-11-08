using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Field;
using Remiris.Player;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    async Task RoomNearShots()
    {
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var room = _main.GetNode<TestRoom>("TestRoom");
        room.Select("movement");
        await Frames(8);
        P.Cam?.Camera?.MakeCurrent();
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        SaveShot("v72_room_movement_ground.png");
        var over = new Camera3D { Current = true, Projection = Camera3D.ProjectionType.Orthogonal, Size = 36f };
        _main.AddChild(over);
        var pad = TestRoom.SetupPad;
        over.GlobalPosition = pad + new Vector3(0f, 24f, 6f);
        over.LookAt(pad + new Vector3(0f, 0f, 10f), Vector3.Back);
        await Frames(2);
        SaveShot("v72_room_movement_overhead.png");
        room.Select("teleport");
        await Frames(4);
        P.Cam?.Camera?.MakeCurrent();
        over.Current = false;
        await Frames(2);
        SaveShot("v72_room_teleport_ground.png");
        GD.Print($"[room-near] stairs={room.GetNode<Node3D>("Config_teleport/Range25").GlobalPosition} hundred={room.GetNode<Node3D>("Config_teleport/Range100").GlobalPosition}");
    }

    async Task F3PanelShots()
    {
        Remiris.Tuning.LiveTuning.DocumentsRootOverride = "/tmp/remiris-f3-shots";
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        int bad = 0;
        foreach (var (w, h, name) in new (int w, int h, string name)[] { (1280, 720, "v72_f3_panel_1280.png"), (960, 540, "v72_f3_panel_960.png") })
        {
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
            DisplayServer.WindowSetSize(new Vector2I(w, h));
            GetWindow().Size = new Vector2I(w, h);
            P.TuningUi.Open();
            P.TuningUi.ClearAllTags();
            P.TuningUi.ToggleTag("Combat", true);
            P.TuningUi.ToggleTag("Movement", true);
            P.TuningUi.TagNameField.Text = "Course tags";
            P.TuningUi.TuningNameField.Text = "Yard values";
            var tags = Remiris.Tuning.LiveTuning.SaveTagGroupNew("Course tags", new[] { "Combat", "Movement" });
            var values = Remiris.Tuning.LiveTuning.SaveTuningPresetNew("Yard values");
            P.TuningUi.ShowSavedPreset("Course tags", true);
            P.TuningUi.ShowSavedPreset("Yard values", false);
            await Frames(6);
            SaveShot(name);
            var size = new Vector2(GetViewport().GetVisibleRect().Size.X, GetViewport().GetVisibleRect().Size.Y);
            GD.Print($"[f3-panel] {name} viewport={size} save={tags}/{values} tagDrop={P.TuningUi.TagNameField.Text} rows-follow");
            bad += Fit(P.TuningUi.GetNode<Control>("TuningPanelRoot"), size, name, "panel");
            bad += Fit(P.TuningUi.TagNameField, size, name, "tag name");
            bad += Fit(P.TuningUi.TuningNameField, size, name, "tuning name");
            foreach (var text in new[] { "A/B toggle", "Capture A", "Capture B", "Close", "All", "Clear all tags", "Save as New Preset" })
            {
                int n = 0;
                foreach (var node in P.TuningUi.FindChildren("*", "Button", true, false))
                {
                    if (node is Button b && b.Text == text) { bad += Fit(b, size, name, text + " " + n); n++; }
                }
                if (n == 0) { GD.Print($"[f3-geom] MISSING {text}"); bad++; }
            }
            foreach (var node in P.TuningUi.FindChildren("*", "OptionButton", true, false))
                if (node is OptionButton ob) bad += Fit(ob, size, name, "dropdown " + ob.Text);
            foreach (var node in P.TuningUi.FindChildren("*", "SpinBox", true, false))
                if (node is SpinBox spin) { bad += Fit(spin, size, name, "value"); break; }
            P.TuningUi.Close();
        }
        if (bad > 0) { GD.Print($"[f3-geom] OUTSIDE {bad}"); GetTree().Quit(1); }
    }

    int Fit(Control c, Vector2 size, string shot, string label)
    {
        if (c == null || !c.IsVisibleInTree()) { GD.Print($"[f3-geom] {shot} hidden {label}"); return 1; }
        var r = c.GetGlobalRect();
        bool ok = r.Position.X >= -1f && r.Position.Y >= -1f && r.End.X <= size.X + 1f && r.End.Y <= size.Y + 1f && r.Size.X >= 8f && r.Size.Y >= 8f;
        GD.Print($"[f3-geom] {shot} {label} x={r.Position.X:0} y={r.Position.Y:0} r={r.End.X:0} b={r.End.Y:0} ok={ok}");
        return ok ? 0 : 1;
    }

    async Task V73Shots()
    {
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        DebugSettings.UnlimitedPowers = true;
        P.Energy.DebugRefill();
        P.Movement.Teleport(new Vector3(0f, 0.05f, 0f), 0f);
        P.AimAt(new Vector3(0f, 1f, 6f));
        P.Health.SetCurrent(40f);
        var ally = GD.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<TrainingDummy>();
        ally.Name = "HealAlly";
        ally.IsAlly = true;
        ally.Position = new Vector3(1.2f, 0f, 0.4f);
        _main.AddChild(ally);
        await Frames(2);
        ally.AddToGroup("ally");
        ally.Health.SetCurrent(40f);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        P.Caster.SetHands(Polarity.Aqua, Polarity.Aqua);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(24);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(12);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        var cam = new Camera3D { Current = true };
        _main.AddChild(cam);
        cam.GlobalPosition = new Vector3(4.5f, 2.2f, 1.5f);
        cam.LookAt(new Vector3(0.4f, 1f, 0.4f), Vector3.Up);
        await Frames(3);
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        SaveShot("v73_aqua_heal.png");
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(110);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(14);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        var wall = AquaWall.ForOwner(P);
        if (wall != null)
        {
            cam.GlobalPosition = wall.GlobalPosition + new Vector3(3.2f, 1.4f, 2.4f);
            cam.LookAt(wall.GlobalPosition, Vector3.Up);
        }
        await Frames(3);
        SaveShot("v73_aqua_wall.png");
        P.Cam?.Camera?.MakeCurrent();
        cam.Current = false;
        P.TuningUi?.OpenFiltered("Aqua");
        await Frames(4);
        SaveShot("v73_f3_aqua.png");
        GD.Print($"[v73] heal={P.Health.Current:0} ally={ally.Health.Current:0} wall={(wall != null)} build={GameTitle.Build}");
    }

    void SaveShot(string name)
    {
        RenderingServer.ForceDraw();
        var img = GetViewport().GetTexture().GetImage();
        img.SavePng("/opt/cursor/artifacts/" + name);
        GD.Print($"[room-near] saved {name} {img.GetWidth()}x{img.GetHeight()}");
    }
}
