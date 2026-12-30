using Godot;
using Remiris.Shared;

namespace Remiris.World;

/// <summary>Root script for a hand-built CSG scene (the Lumen Ring plaza): merges its still shapes once it is in the tree.
/// See StaticBatcher. Turn off with Constants.BatchCity for a before/after check.</summary>
public partial class BatchedScene : Node3D
{
    public StaticBatcher.Report Batch { get; private set; }
    public override void _Ready()
    {
        Remiris.Art.PlazaDress.Apply(this);   // v10 art: the Ring in the title's look (before the batch, which skips dressed boxes)
        if (Constants.BatchCity) CallDeferred(MethodName.BakeNow);
    }
    void BakeNow()
    {
        if (Batch != null || !IsInsideTree()) return;
        Batch = StaticBatcher.Bake(this);
        GD.Print($"[batch] {Name}: {Batch}");
        GetTree().CreateTimer(1.0).Timeout += () => { if (IsInstanceValid(this) && IsInsideTree()) Skyline.Cover(this); };   // once the dressing stands
    }
}
