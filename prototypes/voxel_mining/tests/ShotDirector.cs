#nullable enable
using System.IO;
using Godot;

namespace VoxelMining;

public partial class ShotDirector : Node
{
    GameRoot _game = null!;
    int _frame;
    string _out = "/opt/cursor/artifacts";
    string _phase = "m1";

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
        AddChild(_game);
    }

    public override void _Process(double delta)
    {
        _frame++;
        if (_phase == "m1")
        {
            if (_frame == 40)
                Save("voxel_m1_fp.png");
            if (_frame == 41)
                _game.DigInView(5);
            if (_frame == 55)
            {
                Save("voxel_m1_mining.png");
                GetTree().Quit();
            }
            return;
        }
        if (_phase == "m2")
        {
            if (_frame == 8)
                _game.FrameFractureView();
            if (_frame == 20)
                _game.SplitDemo();
            if (_frame == 48)
            {
                Save("voxel_m2_fracture.png");
                GetTree().Quit();
            }
            return;
        }
        if (_phase == "m3")
        {
            if (_frame == 12)
            {
                _game.Inventory.TryAdd(VoxelId.Rock, 14);
                _game.Inventory.TryAdd(VoxelId.Copper, 6);
                _game.Inventory.TryAdd(VoxelId.Iron, 3);
                _game.Inventory.TryAdd(VoxelId.Gold, 2);
                _game.ShowInventory(true);
            }
            if (_frame == 24)
            {
                Save("voxel_m3_inventory.png");
                GetTree().Quit();
            }
            return;
        }
        if (_phase == "m4")
        {
            if (_frame == 12)
            {
                _game.Inventory.TryAdd(VoxelId.Rock, 18);
                _game.Inventory.TryAdd(VoxelId.Copper, 8);
                _game.Inventory.TryAdd(VoxelId.Iron, 4);
                _game.ShowUpgrades(true);
            }
            if (_frame == 24)
            {
                Save("voxel_m4_upgrades.png");
                GetTree().Quit();
            }
        }
    }

    void Save(string name)
    {
        Image image = GetViewport().GetTexture().GetImage();
        string path = Path.Combine(_out, name);
        Error err = image.SavePng(path);
        GD.Print("shot ", path, " ", err, " ", image.GetWidth(), "x", image.GetHeight());
    }
}
