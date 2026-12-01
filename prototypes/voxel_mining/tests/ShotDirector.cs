#nullable enable
using System.IO;
using Godot;

namespace VoxelMining;

public partial class ShotDirector : Node
{
    GameRoot _game = null!;
    int _frame;
    string _out = "/opt/cursor/artifacts";
    string _phase = "fp";

    public override void _Ready()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg.StartsWith("--out="))
                _out = arg.Substring("--out=".Length);
            if (arg.StartsWith("--phase="))
                _phase = arg.Substring("--phase=".Length);
        }
        Directory.CreateDirectory(_out);
        _game = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<GameRoot>();
        _game.Automation = true;
        _game.ShowTitle = _phase == "title";
        AddChild(_game);
    }

    public override void _Process(double delta)
    {
        _frame++;
        switch (_phase)
        {
            case "title":
                if (_frame == 8)
                    Finish("voxel_title.png");
                break;
            case "fp":
            case "m1":
                if (_frame == 30)
                    Finish(_phase == "m1" ? "voxel_m1_fp.png" : "voxel_fp_lit.png");
                break;
            case "mine":
                if (_frame == 12)
                    _game.DigInView(4);
                if (_frame == 28)
                    Finish("voxel_mining.png");
                break;
            case "fracture":
            case "m2":
                if (_frame == 6)
                    _game.FrameFractureView();
                if (_frame == 12)
                    _game.SplitDemo();
                if (_frame == 32)
                    Finish(_phase == "m2" ? "voxel_m2_fracture.png" : "voxel_fracture.png");
                break;
            case "pack":
            case "m3":
                if (_frame == 8)
                {
                    _game.Inventory.TryAdd(VoxelId.Rock, 14);
                    _game.Inventory.TryAdd(VoxelId.Copper, 6);
                    _game.Inventory.TryAdd(VoxelId.Iron, 3);
                    _game.Inventory.TryAdd(VoxelId.Gold, 2);
                    _game.ShowInventory(true);
                }
                if (_frame == 16)
                    Finish(_phase == "m3" ? "voxel_m3_inventory.png" : "voxel_pack.png");
                break;
            case "upgrades":
            case "m4":
                if (_frame == 8)
                {
                    _game.Inventory.TryAdd(VoxelId.Rock, 18);
                    _game.Inventory.TryAdd(VoxelId.Copper, 8);
                    _game.Inventory.TryAdd(VoxelId.Iron, 4);
                    _game.ShowUpgrades(true);
                }
                if (_frame == 16)
                    Finish(_phase == "m4" ? "voxel_m4_upgrades.png" : "voxel_upgrades.png");
                break;
            case "deposit":
                if (_frame == 8)
                {
                    _game.Inventory.TryAdd(VoxelId.Rock, 10);
                    _game.Inventory.TryAdd(VoxelId.Copper, 4);
                    _game.Inventory.TryAdd(VoxelId.Gold, 1);
                    _game.DepositOre();
                    _game.ShowUpgrades(true);
                }
                if (_frame == 16)
                    Finish("voxel_deposit.png");
                break;
            case "asteroid2":
                if (_frame == 8)
                    _game.FrameRichAsteroid();
                if (_frame == 20)
                    Finish("voxel_asteroid2.png");
                break;
            case "hang":
                if (_frame == 6)
                    _game.FrameFractureView();
                if (_frame == 10)
                    _game.SplitDemo();
                if (_frame == 22)
                    Finish("voxel_fracture_hang.png");
                break;
            case "f9":
                if (_frame == 6)
                    _game.FrameFractureView();
                if (_frame == 10)
                    _game.SplitDemo();
                if (_frame == 48)
                {
                    Save("voxel_f9_before.png");
                    _game.SaveNow();
                    _game.LoadNow();
                }
                if (_frame == 56)
                    Finish("voxel_f9_after.png");
                break;
            case "hud":
                if (_frame == 16)
                {
                    Vector2 size = GetViewport().GetVisibleRect().Size;
                    Finish("voxel_hud_" + (int)size.X + "x" + (int)size.Y + ".png");
                }
                break;
            case "perf":
                if (_frame == 180)
                {
                    GD.Print("perf_avg_ms ", _game.AverageFrameMs.ToString("0.00"),
                        " debris_cap ", Tuning.MaxDebris);
                    GetTree().Quit();
                }
                break;
        }
    }

    void Finish(string name)
    {
        Save(name);
        GetTree().Quit();
    }

    void Save(string name)
    {
        Image image = GetViewport().GetTexture().GetImage();
        string path = Path.Combine(_out, name);
        Error err = image.SavePng(path);
        GD.Print("shot ", path, " ", err, " ", image.GetWidth(), "x", image.GetHeight());
    }
}
