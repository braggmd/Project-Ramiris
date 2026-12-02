using System.Collections.Generic;
using Godot;
using Remiris.Shared;

namespace Remiris.World;

/// <summary>
/// v9 speed track step 1 (co-op plan, OPTION): the city is hundreds of separate CSG boxes and cylinders, and Godot sends
/// one draw call for each (plus one more for each shadow). At load this bakes every still CSG shape into a few merged
/// meshes: one per material, per shadow setting, per ground cell. The cells keep frustum culling working, so a view that
/// faces away from a block still skips it. The CSG nodes stay in the tree with their collision; only their own drawing
/// is turned off (hidden), so scripts and paths that look them up still work.
/// Skipped: anything under a node with a script (it may move or change), and anything with the "no_batch" group.
/// </summary>
public static class StaticBatcher
{
    public sealed class Report
    {
        public int Shapes, Batches, Skipped, Triangles;
        public override string ToString() => $"{Shapes} shapes -> {Batches} batches ({Skipped} skipped, {Triangles} triangles)";
    }

    /// <summary>CSG shapes whose drawing now lives in a batch.</summary>
    public const string BakedGroup = "batched_csg";
    public static Report Last { get; private set; }

    public static Report Bake(Node3D root, float cell = Constants.BatchCellSize)
    {
        var rep = new Report();
        var groups = new Dictionary<(Material mat, GeometryInstance3D.ShadowCastingSetting shadow, Vector2I cell), SurfaceTool>();
        var inv = root.GlobalTransform.AffineInverse();
        var shapes = new List<CsgShape3D>();
        Collect(root, root, shapes, rep);
        foreach (var csg in shapes)
        {
            var mesh = csg.BakeStaticMesh();
            if (mesh == null || mesh.GetSurfaceCount() == 0) { rep.Skipped++; continue; }
            var xf = inv * csg.GlobalTransform;
            var c = csg.GlobalPosition;
            var key2 = new Vector2I(Mathf.FloorToInt(c.X / cell), Mathf.FloorToInt(c.Z / cell));
            for (int s = 0; s < mesh.GetSurfaceCount(); s++)
            {
                var mat = csg.MaterialOverride ?? mesh.SurfaceGetMaterial(s) ?? Fallback;
                var key = (mat, csg.CastShadow, key2);
                if (!groups.TryGetValue(key, out var st))
                {
                    st = new SurfaceTool();
                    st.Begin(Mesh.PrimitiveType.Triangles);
                    groups[key] = st;
                }
                st.AppendFrom(mesh, s, xf);
                rep.Triangles += mesh.SurfaceGetArrayLen(s) / 3;
            }
            // Keep the node (paths, collision); stop it drawing. A hidden root CSG keeps its collision (checked in the suite).
            csg.Visible = false;
            csg.AddToGroup(BakedGroup);
            rep.Shapes++;
        }
        var holder = new Node3D { Name = "StaticBatches" };
        root.AddChild(holder);
        int i = 0;
        foreach (var ((mat, shadow, cellKey), st) in groups)
        {
            st.SetMaterial(mat);
            var merged = st.Commit();
            holder.AddChild(new MeshInstance3D
            {
                Name = $"Batch{i++}_{cellKey.X}_{cellKey.Y}",
                Mesh = merged,
                CastShadow = shadow,
            });
            rep.Batches++;
        }
        Last = rep;
        return rep;
    }

    static readonly StandardMaterial3D Fallback = new();

    static void Collect(Node root, Node n, List<CsgShape3D> into, Report rep)
    {
        foreach (var child in n.GetChildren())
        {
            if (child.IsInGroup("no_batch")) { rep.Skipped++; continue; }
            if (child != root && child.GetScript().VariantType != Variant.Type.Nil) { rep.Skipped++; continue; }
            if (child is CsgShape3D csg)
            {
                if (csg.IsRootShape() && csg.IsVisibleInTree()) into.Add(csg);
                continue;   // a root shape's children are its own operands, already inside its baked mesh
            }
            Collect(root, child, into, rep);
        }
    }
}
