using System.Linq;
using Godot;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>v9 world chemistry (OPTION, 12/03): puts the element sandbox into the real block-outs, read from what the
/// level already builds (no level file changes):
/// - the open world (world_blockout): its grass fields burn (made cell by cell only where something touches them, and a
///   single fire stops growing past ElementTuning.MaxBurning cells), its lakes and ponds freeze, soak and carry shock,
///   and each raider camp's tents (cloth) and stockade (timber) burn and break;
/// - the Pyre labyrinth: dry brush round every root and smoke bale, so a cast lights the brush and the fire walks to the
///   fuel by itself (the kit's roots and bales already burn from the heat status the burning ground gives them).
/// Puzzle pieces stay the kits' own; this only adds ground and structures around them. Attached by Blockout._Ready.</summary>
public partial class LevelChemistry : Node
{
    public Blockout Level;
    public int Painted { get; private set; }
    public int Structures { get; private set; }
    int _frames;

    public static LevelChemistry Attach(Blockout b)
    {
        var lc = new LevelChemistry { Name = "LevelChemistry", Level = b };
        b.AddChild(lc);
        return lc;
    }

    // wait two physics frames so the block-out's CSG collision exists for the floor rays
    public override void _PhysicsProcess(double delta)
    {
        if (_frames < 2) { if (++_frames == 2) Apply(); return; }
        // the Pyre kit's burning roots and bales light the brush round them (the brush already lights them through heat)
        if (Level?.Kit is PyreKit pk && (_tick += (float)delta) >= 0.5f)
        {
            _tick = 0f;
            foreach (var f in pk.Fuels)
            {
                if (f.Burnt || f.Node == null || !IsInstanceValid(f.Node)) continue;
                if (f.Left > 0f) ElementWorld.ApplyStimulusAt(f.Node.GlobalPosition, Stimulus.Heat, 1f, 1.2f, Level);
                // burning brush at a root's foot heats the root (its status host sits up in the root's shape, off the ground)
                else if (f.Host != null && !f.Cut && ElementWorld.Grid.In(f.Node.GlobalPosition, 1f).Any(c => c.Burning)) f.Host.Apply(StatusIds.HeatWrite, 1);
            }
        }
    }
    float _tick;

    public void Apply()
    {
        if (Level == null || !IsInstanceValid(Level)) return;
        if (Level.Kit is RegionKit world) World(world);
        if (Level.Kit is PyreKit pyre) Pyre(pyre);
    }

    void World(RegionKit k)
    {
        // grass fields: the kit draws them as "Grass_<id>" flat blocks; the beach is sand
        foreach (var g in k.FindChildren("Grass_*", "", true, false).OfType<Node3D>())
        {
            if (g.Name.ToString().Contains("beach")) continue;
            if (RectOf(g) is not { } r) continue;
            ElementWorld.Grid.PaintRegion(r.rect, r.top, g.Name.ToString().Contains("reach") ? Surface.Brush : Surface.Grass);
            Painted++;
        }
        // standing water drawn as planes and discs ("Water_<id>"); rivers and the sea are left out for now
        foreach (var w in k.FindChildren("Water_*", "", true, false).OfType<MeshInstance3D>())
        {
            if (RectOf(w) is not { } r) continue;
            var rect = r.rect;
            if (w.Mesh is CylinderMesh)   // a disc: the square inside it
            {
                var c = rect.GetCenter(); var half = rect.Size * 0.5f * 0.7071f;
                rect = new Rect2(c - half, half * 2f);
            }
            ElementWorld.Grid.PaintRegion(rect, r.top, Surface.Water);
            Painted++;
        }
        foreach (var t in k.FindChildren("Tent_*", "", true, false).OfType<Node3D>()) { Add(t, StructMat.Cloth); }
        foreach (var s in k.FindChildren("Stockade_*", "", true, false).OfType<Node3D>()) { Add(s, StructMat.Timber); }
    }

    void Pyre(PyreKit k)
    {
        var space = Level.GetWorld3D().DirectSpaceState;
        foreach (var f in k.Fuels)
        {
            if (f.Node == null || !IsInstanceValid(f.Node)) continue;
            var at = f.Node.GlobalPosition;
            var q = PhysicsRayQueryParameters3D.Create(at + Vector3.Up * 0.05f, at + Vector3.Down * 12f);
            var hit = space.IntersectRay(q);
            float floor = hit.Count > 0 ? ((Vector3)hit["position"]).Y : at.Y;
            ElementWorld.Paint(new Vector3(at.X, floor + 0.02f, at.Z), new Vector2(4f, 4f), Surface.Brush, outdoors: false);
            Painted++;
        }
    }

    void Add(Node3D n, StructMat m)
    {
        if (ElementWorld.FindBreakable(n) != null) return;
        n.AddChild(new Breakable { Name = "Breakable", Mat = m, Owned = true });
        Structures++;
    }

    /// <summary>World-space flat rectangle and top height of a flat block or plane.</summary>
    static (Rect2 rect, float top)? RectOf(Node3D n)
    {
        if (n is not VisualInstance3D v) return null;
        var b = n.GlobalTransform * v.GetAabb();
        if (b.Size.X * b.Size.Z < 1f) return null;
        return (new Rect2(b.Position.X, b.Position.Z, b.Size.X, b.Size.Z), b.End.Y);
    }
}
