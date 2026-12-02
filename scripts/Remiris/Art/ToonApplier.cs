using Godot;

namespace Remiris.Art;

/// <summary>Drop on any scene root to show it in the locked look: toon materials on ready,
/// and (optionally) the dusk Environment. Used by the kit's blend_base scenes and the art preview.</summary>
public partial class ToonApplier : Node
{
    [Export] public bool ApplyToon = true;
    [Export] public bool UseDuskEnvironment = false;

    public int Converted { get; private set; }

    public override void _Ready()
    {
        var root = GetParent() ?? this;
        if (ApplyToon) Converted = ToonKit.Apply(root);
        if (UseDuskEnvironment) ToonKit.UseDusk(root);
    }
}
