using System.Collections.Generic;
using Godot;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.World;

/// <summary>
/// v9 speed track step 1 (co-op plan): the city is hundreds of separate CSG boxes and cylinders, and Godot sends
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
        public int Shapes, Batches, Skipped, Triangles, ArtMeshes, ShadowCells;
        public override string ToString() => $"{Shapes} shapes + {ArtMeshes} art meshes -> {Batches} batches ({Skipped} skipped, {Triangles} triangles)";
    }

    /// <summary>CSG shapes whose drawing now lives in a batch.</summary>
    public const string BakedGroup = "batched_csg";
    /// <summary>Nodes whose still art pieces (MeshInstance3D children) merge into the batches too.</summary>
    public const string ArtGroup = "batch_art";
    /// <summary>An art mesh under an ArtGroup host that keeps drawing on its own (the stalls' two-sided awnings).</summary>
    public const string KeepGroup = "batch_keep";
    public static Report Last { get; private set; }

    public static Report Bake(Node3D root, float cell = Constants.BatchCellSize)
    {
        var rep = new Report();
        var groups = new Dictionary<(Material mat, GeometryInstance3D.ShadowCastingSetting shadow, Vector2I cell), SurfaceTool>();
        var inv = root.GlobalTransform.AffineInverse();
        var shapes = new List<CsgShape3D>();
        var shadows = NoShadowMerge ? null : new Dictionary<(Vector2I cell, bool cullOff), SurfaceTool>();
        var plain = new Dictionary<Vector2I, Skyline.Sheet>();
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
                var shadow = csg.CastShadow;
                if (shadow == GeometryInstance3D.ShadowCastingSetting.On && ShadowOnly(shadows, mat, mesh, s, xf, key2)) shadow = GeometryInstance3D.ShadowCastingSetting.Off;
                if (shadow == GeometryInstance3D.ShadowCastingSetting.Off && PlainColour(mat))
                {   // 12/30: plain colours share one surface per cell (the plaza's lights and trim were some 65 draws)
                    if (!plain.TryGetValue(key2, out var sheet)) plain[key2] = sheet = new Skyline.Sheet();
                    if (sheet.Take(mesh, s, mat, xf)) { rep.Triangles += mesh.SurfaceGetArrayLen(s) / 3; continue; }
                }
                var key = (mat, shadow, key2);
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
        // v10 art (12/04): still art pieces under nodes in the ArtGroup (the dressed plaza) merge the same way, per
        // material and cell, so the Ring's thousand kit pieces cost a few draw calls instead of a thousand.
        // keyed by vertex format too: a SurfaceTool takes its format from the first mesh it appends, so mixing a piece
        // with vertex colours (awning stripes) and one without would drop the colours
        var art = new Dictionary<(Material mat, GeometryInstance3D.ShadowCastingSetting shadow, Vector2I cell, long format), SurfaceTool>();
        var pals = new Dictionary<(GeometryInstance3D.ShadowCastingSetting, Vector2I), List<BodyMerge.ToonPalette>>();
        foreach (var host in root.GetTree()?.GetNodesInGroup(ArtGroup) ?? new Godot.Collections.Array<Node>())
        {
            if (host is not Node3D h3 || !root.IsAncestorOf(h3)) continue;
            foreach (var node in h3.FindChildren("*", "MeshInstance3D", true, false))
            {
                if (node is not MeshInstance3D mi || mi.Mesh == null || !mi.IsVisibleInTree() || mi.Layers == 0 || mi.IsInGroup(KeepGroup)) continue;
                var xf = inv * mi.GlobalTransform;
                var c = mi.GlobalPosition;
                var key2 = new Vector2I(Mathf.FloorToInt(c.X / cell), Mathf.FloorToInt(c.Z / cell));
                for (int s = 0; s < mi.Mesh.GetSurfaceCount(); s++)
                {
                    var mat = mi.MaterialOverride ?? mi.GetActiveMaterial(s) ?? Fallback;
                    var shadow = mi.CastShadow;
                    if (shadow == GeometryInstance3D.ShadowCastingSetting.On && ShadowOnly(shadows, mat, mi.Mesh, s, xf, key2)) shadow = GeometryInstance3D.ShadowCastingSetting.Off;
                    long format = mi.Mesh is ArrayMesh fm ? (long)fm.SurfaceGetFormat(s) & 0xFF : 0;
                    int slot = -1;
                    if (!WorldBatcher.NoPalette && mat is ShaderMaterial sm && BodyMerge.ToonPalette.Fits(sm))
                    {   // v10 perf (12/04): the kit's toon colours share one surface per cell (as the world batches do, 0012)
                        var pk = (shadow, key2);
                        if (!pals.TryGetValue(pk, out var list)) pals[pk] = list = new List<BodyMerge.ToonPalette>();
                        int pi = list.FindIndex(t => t.SlotIndex(sm) >= 0);
                        if (pi < 0) pi = list.FindIndex(t => !t.Full);
                        if (pi < 0) { list.Add(new BodyMerge.ToonPalette()); pi = list.Count - 1; }
                        slot = list[pi].SlotOf(sm);
                        mat = list[pi].Mat;
                        format |= 1L << 40;   // keeps palette surfaces apart from plain ones (they carry UV2)
                    }
                    var key = (mat, shadow, key2, format);
                    if (!art.TryGetValue(key, out var st))
                    {
                        st = new SurfaceTool();
                        st.Begin(Mesh.PrimitiveType.Triangles);
                        art[key] = st;
                    }
                    if (slot >= 0) WorldBatcher.Append(st, mi.Mesh, s, xf, null, slot, true);
                    else st.AppendFrom(mi.Mesh, s, xf);
                    if (mi.Mesh is ArrayMesh am) rep.Triangles += am.SurfaceGetArrayLen(s) / 3;
                }
                // hiding a parent would hide its children before they are read (the stalls' awnings hang under the frame)
                if (mi.GetChildCount() > 0) { LayerSwap.Set(mi, 0); mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }
                else mi.Visible = false;
                rep.ArtMeshes++;
            }
        }
        foreach (var list in pals.Values) foreach (var t in list) t.Finish();
        var holder = new Node3D { Name = "StaticBatches" };
        root.AddChild(holder);
        int i = 0;
        foreach (var ((mat, shadow, cellKey), st) in groups)
        {
            st.SetMaterial(mat);
            var merged = st.Built();
            holder.AddChild(new MeshInstance3D
            {
                Name = $"Batch{i++}_{cellKey.X}_{cellKey.Y}",
                Mesh = merged,
                CastShadow = shadow,
            });
            rep.Batches++;
        }
        foreach (var (cellKey, sheet) in plain)
        {
            if (sheet.Vertices == 0) continue;
            var am = new ArrayMesh(); sheet.Commit(am);
            holder.AddChild(new MeshInstance3D { Name = $"Plain{i++}_{cellKey.X}_{cellKey.Y}", Mesh = am, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            rep.Batches++;
        }
        foreach (var ((mat, shadow, cellKey, _), st) in art)
        {
            st.SetMaterial(mat);
            holder.AddChild(new MeshInstance3D { Name = $"Art{i++}_{cellKey.X}_{cellKey.Y}", Mesh = st.Built(), CastShadow = shadow });
            rep.Batches++;
        }
        if (shadows != null)
            foreach (var ((cellKey, cullOff), st) in shadows)
            {
                st.SetMaterial(cullOff ? ShadowMatTwoSided : ShadowMat);
                holder.AddChild(new MeshInstance3D { Name = $"Shadow{i++}_{cellKey.X}_{cellKey.Y}", Mesh = st.Built(), CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly });
                rep.Batches++; rep.ShadowCells++;
            }
        Last = rep;
        return rep;
    }

    static readonly StandardMaterial3D Fallback = new();

    /// <summary>One matt or glowing colour with no picture on it. Whatever a script turns up and down never gets here: Collect skips scripted things.</summary>
    static bool PlainColour(Material mat) => !Skyline.Off && mat is StandardMaterial3D { Metallic: < 0.3f } && Skyline.Fits(mat);

    // v10 perf (12/04): the sun's shadow passes drew every batch again, one call per material per cell per cascade
    // (over half the plaza's calls). A still, opaque surface casts the same shadow whatever its colour, so its shape
    // goes into one shadows-only mesh per cell instead and its coloured batch stops casting. Same shapes, same shadows.
    // Cut-out, see-through or vertex-moved materials keep casting their own. --no-shadow-merge to compare.
    public static bool NoShadowMerge => System.Linq.Enumerable.Contains(OS.GetCmdlineUserArgs(), "--no-shadow-merge");
    static readonly StandardMaterial3D ShadowMat = new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
    static readonly StandardMaterial3D ShadowMatTwoSided = new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled };

    /// <summary>Puts the surface's shape (positions and normals, for the normal bias) into its cell's shadow mesh when its
    /// material casts a plain opaque shadow; false leaves it casting on its own.</summary>
    static bool ShadowOnly(Dictionary<(Vector2I, bool), SurfaceTool> shadows, Material mat, Mesh mesh, int surface, Transform3D xf, Vector2I cell)
    {
        if (shadows == null || !PlainShadow(mat, out bool cullOff)) return false;
        var a = mesh.Arrays(surface);
        if (a[(int)Mesh.ArrayType.Normal].VariantType == Variant.Type.Nil) return false;
        var v = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var nrm = a[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var idx = a[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? null : a[(int)Mesh.ArrayType.Index].AsInt32Array(); System.GC.KeepAlive(a);
        if (!shadows.TryGetValue((cell, cullOff), out var st))
        {
            st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            shadows[(cell, cullOff)] = st;
        }
        var basis = xf.Basis.Inverse().Transposed();
        int count = idx?.Length ?? v.Length;
        for (int k = 0; k < count; k++)
        {
            int i = idx != null ? idx[k] : k;
            st.SetNormal((basis * nrm[i]).Normalized());
            st.AddVertex(xf * v[i]);
        }
        return true;
    }

    static bool PlainShadow(Material mat, out bool cullOff)
    {
        cullOff = false;
        if (mat is BaseMaterial3D b)
        {
            if (b.Transparency != BaseMaterial3D.TransparencyEnum.Disabled || b.BillboardMode != BaseMaterial3D.BillboardModeEnum.Disabled
                || b.Grow || b.CullMode == BaseMaterial3D.CullModeEnum.Front || b.NoDepthTest) return false;
            cullOff = b.CullMode == BaseMaterial3D.CullModeEnum.Disabled;
            return true;
        }
        if (mat is ShaderMaterial sm && sm.Shader is { } sh)
        {
            var code = sh.Code;
            if (sh.GetMode() != Shader.Mode.Spatial || code.Contains("void vertex(") || code.Contains("ALPHA") || code.Contains("DISCARD")
                || code.Contains("discard") || code.Contains("cull_front") || code.Contains("depth_draw_never")) return false;
            cullOff = code.Contains("cull_disabled");
            return true;
        }
        return false;
    }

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
