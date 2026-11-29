#nullable enable
using System.IO;
using Godot;

namespace VoxelMining;

public partial class HeadlessRunner : Node
{
    public override void _Ready()
    {
        using var writer = new StringWriter();
        int failed = TestSuite.Run(writer);
        string text = writer.ToString();
        GD.Print(text);
        string path = ProjectSettings.GlobalizePath("res://tests/last_results.txt");
        File.WriteAllText(path, text);
        GetTree().Quit(failed == 0 ? 0 : 1);
    }
}
