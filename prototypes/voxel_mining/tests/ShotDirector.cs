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
        if (_phase != "m1")
            return;
        if (_frame == 40)
            Save("voxel_m1_fp.png");
        if (_frame == 41)
            _game.DigInView(5);
        if (_frame == 55)
        {
            Save("voxel_m1_mining.png");
            GetTree().Quit();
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
