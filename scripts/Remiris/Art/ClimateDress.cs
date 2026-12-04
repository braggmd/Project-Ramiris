using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Levels;

namespace Remiris.Art;

/// <summary>v9 regional art (DRAFT, art thread 12/04): dresses the open world by climate zone with the RG_ region pieces
/// (Claude/art/tools/models/region_models.py). The weather thread owns the zones (Climate.ZoneOnMap).
/// What it does, all streamed around the camera in 200 m cells (map metres, x east, z south):
///   * a ground wash per zone (snow, sand, moss, field green, chalk) over the greybox ground and grass patches;
///   * trees and props from the zone's set, one MultiMesh per cell and piece, kept off roads, water, sites and hills;
///   * the RegionKit woods (tree cones) take the zone's tree instead (<see cref="WoodsLook"/>).
/// Nothing here has collision: props are look only (the greybox keeps the walkable shapes). Off with the proxy art.</summary>
public partial class ClimateDress : Node3D
{
    /// <summary>Zone name at a map point: the weather thread's Climate.ZoneOnMap.</summary>
    public static Func<float, float, string> ZoneOf = (x, z) => Remiris.World.Climate.ZoneOnMap(x, z).ToString();

    /// <summary>OnHills: placed on the greybox hill cones too (standing on the slope) instead of kept off them.</summary>
    public sealed record Item(string Piece, float PerCell, float MinScale, float MaxScale, bool Tree = false, bool OnHills = false);
    public sealed record Look(string Ground, Item[] Items);

    /// <summary>What each zone wears. Counts are per 200 m cell. PROTOTYPE numbers.</summary>
    public static readonly Dictionary<string, Look> Zones = new()
    {
        ["IceRange"] = new("#E6ECF2", new Item[] {
            new("RG_ice_fir_snow", 26, 0.8f, 1.3f, true), new("RG_ice_fir_bare", 10, 0.8f, 1.2f, true), new("RG_ice_boulder_snow", 10, 0.8f, 2.2f),
            new("RG_ice_spire", 5, 0.8f, 1.6f), new("RG_ice_drift", 16, 1f, 2.5f), new("RG_ice_cairn", 0.6f, 1f, 1f) }),
        ["Frostshatter"] = new("#E4E2EA", new Item[] {
            new("RG_fs_calcified_tree", 12, 0.8f, 1.4f, true), new("RG_fs_shard_cluster", 12, 0.8f, 2.4f), new("RG_fs_white_slab", 3, 0.8f, 1.8f),
            new("RG_fs_floe", 10, 1f, 2f), new("RG_ice_drift", 8, 1f, 2f),
            // the peaks themselves: shard spires and wall slabs break out of the slopes, stone trees climb them
            new("RG_fs_shard_cluster", 30, 4f, 11f, OnHills: true), new("RG_fs_white_slab", 6, 2.5f, 5.5f, OnHills: true),
            new("RG_fs_calcified_tree", 10, 0.9f, 1.5f, OnHills: true), new("RG_ice_boulder_snow", 10, 1.5f, 3.5f, OnHills: true) }),
        ["NorthLakes"] = new("#46603E", new Item[] {
            new("RG_mire_willow", 12, 0.8f, 1.2f, true), new("RG_mire_snag", 10, 0.8f, 1.3f, true), new("RG_ice_fir_bare", 6, 0.9f, 1.2f, true),
            new("RG_mire_reeds", 40, 0.8f, 1.5f), new("RG_mire_hummock", 18, 0.8f, 1.6f) }),
        ["AzureCoast"] = new("#C4AE84", new Item[] {
            new("RG_coast_pine", 10, 0.8f, 1.3f, true), new("RG_coast_dune_grass", 40, 0.8f, 1.8f), new("RG_coast_driftwood", 8, 0.8f, 1.4f),
            new("RG_coast_tide_rocks", 10, 0.8f, 2f), new("RG_coast_kelp_line", 10, 1f, 1.5f), new("RG_coast_sea_stack", 0.8f, 0.8f, 1.5f) }),
        ["Reach"] = new("#7C7C3E", new Item[] {
            new("RG_reach_oak", 5, 0.8f, 1.3f, true), new("RG_reach_shrub", 22, 0.8f, 1.6f), new("RG_reach_grass_tuft", 60, 0.9f, 1.8f),
            new("RG_reach_haystack", 1.5f, 1f, 1.2f), new("RG_reach_wheat", 10, 1f, 2f), new("RG_reach_standing_stone", 0.5f, 1f, 1.3f) }),
        ["Heartland"] = new("#5C7040", new Item[] {
            new("RG_reach_oak", 3, 0.8f, 1.2f, true), new("RG_reach_shrub", 10, 0.8f, 1.4f), new("RG_reach_grass_tuft", 30, 0.9f, 1.6f) }),
        ["Crowns"] = new("", new Item[] { new("RG_ice_fir_bare", 8, 0.9f, 1.3f, true), new("RG_ice_boulder_snow", 3, 0.6f, 1.4f) }),
    };

    /// <summary>The zone tree a RegionKit woods cell should wear instead of its cone, or null to keep the cone.</summary>
    public static (Mesh mesh, float scale)? WoodsLook(Vector2 mapXZ)
    {
        if (!ProxyArt.On) return null;
        var z = ZoneOf(mapXZ.X, mapXZ.Y);
        if (z == "Canopy" || !Zones.TryGetValue(z, out var look)) return null;
        var tree = look.Items.FirstOrDefault(i => i.Tree);
        if (tree == null || MeshOf(tree.Piece) is not Mesh m) return null;
        return (m, z == "Crowns" ? 1.6f : 1.3f);
    }

    public const float Cell = 200f;
    public float Radius = 700f;
    public RegionKit Kit;
    readonly Dictionary<Vector2I, Node3D> _loaded = new();
    readonly List<(Vector2 at, float r, float h)> _hills = new();
    float _t;
    public int Cells => _loaded.Count;
    public int Instances { get; private set; }

    static readonly Dictionary<string, Mesh> Meshes = new();
    /// <summary>One merged mesh (one surface per material, toon) of res://art/proxy/pieces/&lt;id&gt;.glb, cached.</summary>
    public static Mesh MeshOf(string id)
    {
        if (Meshes.TryGetValue(id, out var hit)) return hit;
        Mesh outMesh = null;
        if (ProxyArt.Make($"pieces/{id}.glb") is Node3D root)
        {
            var am = new ArrayMesh();
            var byMat = new Dictionary<Material, SurfaceTool>();
            void Walk(Node n, Transform3D x)
            {
                if (n is Node3D n3) x = x * n3.Transform;
                if (n is MeshInstance3D mi && mi.Mesh != null)
                    for (int s = 0; s < mi.Mesh.GetSurfaceCount(); s++)
                    {
                        var mat = mi.GetActiveMaterial(s) ?? mi.Mesh.SurfaceGetMaterial(s);
                        if (!byMat.TryGetValue(mat, out var st)) { st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); byMat[mat] = st; }
                        st.AppendFrom(mi.Mesh, s, x);
                    }
                foreach (var c in n.GetChildren()) Walk(c, x);
            }
            Walk(root, Transform3D.Identity * root.Transform.AffineInverse());
            foreach (var (mat, st) in byMat)
            {
                st.Commit(am);
                am.SurfaceSetMaterial(am.GetSurfaceCount() - 1, mat is StandardMaterial3D sm && ToonKit.Convertible(sm) ? ToonKit.From(sm) : mat);
            }
            root.Free();
            if (am.GetSurfaceCount() > 0) outMesh = am;
        }
        Meshes[id] = outMesh;
        return outMesh;
    }

    public override void _Ready()
    {
        Name = "ClimateDress";
        ReadHills();
        TintPeaks();
    }

    void ReadHills()
    {
        if (Kit?.Level == null) return;
        string path = BlockoutData.Folder + Kit.Level.Data.Name + "_blockout.json";
        if (!FileAccess.FileExists(path)) return;
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        if (!doc.RootElement.TryGetProperty("region", out var g) || !g.TryGetProperty("hills", out var hs)) return;
        foreach (var h in hs.EnumerateArray())
            _hills.Add((new Vector2(h.GetProperty("at")[0].GetSingle(), h.GetProperty("at")[1].GetSingle()), h.TryGetProperty("r", out var r) ? r.GetSingle() : 200f,
                        h.TryGetProperty("h", out var hh) ? hh.GetSingle() : 150f));
    }

    bool Free(Vector2 p)
    {
        foreach (var (at, r, _) in _hills) if (at.DistanceSquaredTo(p) < r * r) return false;
        return Kit == null || Kit.TreeFree(p);
    }

    /// <summary>The height of the hill cone surface at a map point, or null off every hill (cones: h at the top, 0 at r).</summary>
    public float? HillY(Vector2 p)
    {
        float? best = null;
        foreach (var (at, r, h) in _hills)
        {
            float d = at.DistanceTo(p);
            if (d < r * 0.9f) { float y = h * (1f - d / r); if (best == null || y > best) best = y; }
        }
        return best;
    }

    /// <summary>Frostshatter's peaks in shatter-glass colours instead of greybox rock (the cones keep their collision).</summary>
    static readonly Color PeakGlass = new("#AEB4C8"), PeakCap = new("#F2F0F8");
    void TintPeaks()
    {
        if (Kit?.Level == null) return;
        foreach (var c in Kit.GetChildren().OfType<CsgCylinder3D>())
        {
            if (!c.Name.ToString().StartsWith("Hill_")) continue;
            var m = Kit.Level.ToLocal(c.GlobalPosition);
            if (ZoneOf(m.X, m.Z) != "Frostshatter") continue;
            c.Material = ToonKit.Make(PeakGlass);
            if (c.GetNodeOrNull<CsgCylinder3D>("Snow") is { } cap) cap.Material = ToonKit.Make(PeakCap, new Color("#9a88ff"), 0.08f);
            Peaks++;
        }
    }
    public int Peaks { get; private set; }

    public override void _Process(double delta)
    {
        _t -= (float)delta;
        if (_t > 0f || Kit?.Level == null) return;
        _t = 0.5f;
        var cam = GetViewport()?.GetCamera3D();
        if (cam == null) return;
        StreamAt(Kit.Level.ToLocal(cam.GlobalPosition));
    }

    /// <summary>Build the cells within <see cref="Radius"/> of a map point and free the far ones.</summary>
    public void StreamAt(Vector3 map)
    {
        var here = new Vector2I(Mathf.FloorToInt(map.X / Cell), Mathf.FloorToInt(map.Z / Cell));
        int reach = Mathf.CeilToInt(Radius / Cell);
        var want = new HashSet<Vector2I>();
        for (int dx = -reach; dx <= reach; dx++)
            for (int dz = -reach; dz <= reach; dz++)
            {
                var c = new Vector2I(here.X + dx, here.Y + dz);
                var mid = new Vector2((c.X + 0.5f) * Cell, (c.Y + 0.5f) * Cell);
                if (mid.DistanceTo(new Vector2(map.X, map.Z)) <= Radius + Cell * 0.71f && InGround(mid)) want.Add(c);
            }
        foreach (var c in _loaded.Keys.Where(c => !want.Contains(c)).ToList()) { _loaded[c].QueueFree(); _loaded.Remove(c); }
        foreach (var c in want) if (!_loaded.ContainsKey(c)) _loaded[c] = BuildCell(c);
    }

    bool InGround(Vector2 p) => Kit?.Level == null || Kit.Level.OpenGround.Size == Vector2.Zero || Kit.Level.OpenGround.HasPoint(p);

    static readonly Dictionary<string, Material> Washes = new();
    Node3D BuildCell(Vector2I c)
    {
        var node = new Node3D { Name = $"Dress_{c.X}_{c.Y}" };
        Kit.Level.AddChild(node);
        node.Position = new Vector3(c.X * Cell, 0f, c.Y * Cell);
        var mid = new Vector2((c.X + 0.5f) * Cell, (c.Y + 0.5f) * Cell);
        var zone = ZoneOf(mid.X, mid.Y);
        if (!Zones.TryGetValue(zone, out var look)) return node;
        if (look.Ground.Length > 0)
        {
            if (!Washes.TryGetValue(look.Ground, out var wm)) Washes[look.Ground] = wm = ToonKit.Make(new Color(look.Ground));
            var plane = new MeshInstance3D { Name = "Wash", Mesh = new PlaneMesh { Size = new Vector2(Cell, Cell) }, MaterialOverride = wm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            node.AddChild(plane);
            plane.Position = new Vector3(Cell * 0.5f, 0.17f, Cell * 0.5f);   // over the greybox grass patches, under roads (top 0.2)
        }
        var rng = new RandomNumberGenerator { Seed = (ulong)(uint)(c.X * 73856093 ^ c.Y * 19349663 ^ 0x5bd1e995) };
        foreach (var it in look.Items)
        {
            var mesh = MeshOf(it.Piece);
            if (mesh == null) continue;
            int n = (int)it.PerCell + (rng.Randf() < it.PerCell % 1f ? 1 : 0);
            var xs = new List<Transform3D>();
            for (int i = 0, tries = 0; i < n && tries < n * 3; tries++)
            {
                var p = new Vector2(c.X * Cell + rng.Randf() * Cell, c.Y * Cell + rng.Randf() * Cell);
                if (ZoneOf(p.X, p.Y) != zone) continue;
                float y = 0f;
                if (it.OnHills) { if (HillY(p) is not float hy || Kit != null && !Kit.TreeFree(p)) continue; y = hy - 0.6f; }
                else if (!Free(p)) continue;
                float s = rng.RandfRange(it.MinScale, it.MaxScale);
                xs.Add(new Transform3D(Basis.FromEuler(new Vector3(0f, rng.Randf() * Mathf.Tau, 0f)).Scaled(Vector3.One * s), new Vector3(p.X - c.X * Cell, y, p.Y - c.Y * Cell)));
                i++;
            }
            if (xs.Count == 0) continue;
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = xs.Count };
            for (int i = 0; i < xs.Count; i++) mm.SetInstanceTransform(i, xs[i]);
            node.AddChild(new MultiMeshInstance3D { Name = it.Piece, Multimesh = mm, CastShadow = it.Tree ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off });
            Instances += xs.Count;
        }
        return node;
    }
}
