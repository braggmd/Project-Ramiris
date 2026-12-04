using Godot;

namespace Remiris.Systems;

/// <summary>Autoload (one line in project.godot): starts the systems that listen to the world state, so they need no
/// hooks in game code. The Heart band follows every Heart change; the shelter builds its free stages as they open.</summary>
public partial class SystemsBoot : Node
{
    public override void _Ready()
    {
        HeartBands.Hook();
        Virtues.Hook();
        Shelter.AutoBuild();
        Growth.Install();   // v9 progression: level table, string growth, smith caps, trust payoffs
        NgPlus.Install();   // v9 NG+: encounter remix and the gear and map carry
    }
}
