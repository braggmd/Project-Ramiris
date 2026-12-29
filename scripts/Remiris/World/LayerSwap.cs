using Godot;

namespace Remiris.World;

/// <summary>Changes a drawn piece's layers without upsetting the renderer (found 12/29). Forward+ and Mobile (Vulkan) pair a
/// piece with the lights that reach it, by its layers. In Godot 4.7.2 changing the layers of a paired piece leaves the pair
/// behind: "BUG, indexing did not unpair geometries from light", then a crash (signal 11) when the piece or the light is freed,
/// which is what taking away a foe with a merged body did. Hiding the piece in the renderer first drops its pairs. The node's
/// own Visible does not change. Use this wherever layers change after the piece has been drawn.</summary>
public static class LayerSwap
{
    public static void Set(GeometryInstance3D g, uint layers)
    {
        if (g.Layers == layers) return;
        bool shown = g.IsInsideTree() && g.IsVisibleInTree();
        if (shown) RenderingServer.InstanceSetVisible(g.GetInstance(), false);
        g.Layers = layers;
        if (shown) RenderingServer.InstanceSetVisible(g.GetInstance(), true);
    }
}
