using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;
using Remiris.Levels;

namespace Remiris.Art;

/// <summary>v9 regional art (art thread 12/04): dresses the open world by climate zone with the RG_ region pieces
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
        // v2 (art 12/04, region_models2.py): the zones and regions the road events lean on
        ["Crowns"] = new("#5A6E3C", new Item[] {   // the Verdant Crowns: wooded hills, quarries, the survey line, the Cult's wrong lamps
            new("RG_crowns_beech", 22, 0.8f, 1.3f, true), new("RG_ice_fir_bare", 6, 0.9f, 1.3f, true), new("RG_crowns_bracken", 30, 0.8f, 1.6f),
            new("RG_crowns_quarry_face", 0.6f, 0.9f, 1.4f, OnHills: true), new("RG_crowns_cut_blocks", 1, 1f, 1.2f), new("RG_crowns_survey_post", 1, 1f, 1f),
            new("RG_crowns_wrong_lamp", 0.5f, 1f, 1f), new("RG_crowns_beech", 10, 0.9f, 1.4f, OnHills: true) }),
        ["Canopy"] = new("#2E3A28", new Item[] {   // the Verdant Veil: twilight under the giants, walking trees, glowcaps, sick springs
            new("RG_veil_giant", 20, 1.1f, 1.7f, true), new("RG_veil_walker", 0.8f, 0.9f, 1.2f), new("RG_veil_root_arch", 2, 0.8f, 1.3f),
            new("RG_veil_glowcap", 10, 0.8f, 1.4f), new("RG_veil_fern_bed", 36, 0.8f, 1.6f), new("RG_veil_moss_log", 5, 0.8f, 1.2f), new("RG_veil_sick_spring", 0.4f, 1f, 1.2f) }),
        ["Groves"] = new("#6E7A5C", new Item[] {   // the Whispering Groves (a region look inside NorthLakes): pale bark, chimes, the grey ring
            new("RG_groves_pale_tree", 26, 0.8f, 1.3f, true), new("RG_groves_chime_tree", 4, 0.9f, 1.2f, true), new("RG_groves_dead_tree", 4, 0.8f, 1.3f, true),
            new("RG_groves_fern", 30, 0.8f, 1.6f), new("RG_groves_road_stone", 0.6f, 1f, 1.2f) }),
        ["Tomb"] = new("#C8CCC4", new Item[] {   // the First King's tomb (a region look inside the ice range): the temple grounds, the pilgrim road
            new("RG_tomb_yew", 10, 0.8f, 1.3f, true), new("RG_ice_fir_snow", 6, 0.8f, 1.2f, true), new("RG_tomb_hand_stone", 3, 0.9f, 1.1f),
            new("RG_tomb_votive_lamp", 5, 1f, 1.2f), new("RG_tomb_old_column", 2, 0.9f, 1.3f), new("RG_tomb_path_slabs", 6, 1f, 1.4f),
            new("RG_tomb_offering_cairn", 3, 0.9f, 1.2f), new("RG_ice_drift", 6, 1f, 2f) }),
        ["Farms"] = new("#667A3C", new Item[] {   // the farms outside the gate (a region look over the Heartland and Reach edge)
            new("RG_farms_orchard_tree", 14, 0.8f, 1.2f, true), new("RG_farms_crop_rows", 14, 1f, 1.6f), new("RG_farms_stone_wall", 10, 1f, 1.4f),
            new("RG_farms_aqueduct", 0.3f, 1f, 1f), new("RG_farms_scarecrow", 1.5f, 1f, 1.1f), new("RG_farms_ditch", 4, 1f, 1.5f), new("RG_reach_haystack", 1, 1f, 1.2f) }),
    };

    /// <summary>Region looks that override the climate zone's dress inside a map region (map metres, x east, z south): the
    /// Whispering Groves inside the NorthLakes zone (but not over the Twin Mirrors' shores), the farms outside the gate.
    /// From data/world/map.json regions. PROTOTYPE radii.</summary>
    public static readonly (string look, Vector2 at, float r)[] RegionLooks =
    {
        ("", new Vector2(50f, -1500f), 650f),          // twin_mirrors: keep the lake and mire dress
        ("Tomb", new Vector2(-1700f, -2100f), 300f),   // kings_tomb: the temple grounds inside the ice range
        ("Groves", new Vector2(-300f, -2600f), 1100f), // whispering_groves
        ("Farms", new Vector2(1300f, 200f), 600f),     // east_farms
    };

    /// <summary>The look that dresses a map point: the first region look whose circle holds it ("" keeps the zone), else the zone.</summary>
    public static string LookOf(float x, float z)
    {
        var p = new Vector2(x, z);
        foreach (var (look, at, r) in RegionLooks) if (p.DistanceTo(at) <= r) return look.Length > 0 ? look : ZoneOf(x, z);
        return ZoneOf(x, z);
    }

    /// <summary>The zone tree a RegionKit woods cell should wear instead of its cone, or null to keep the cone.</summary>
    public static (Mesh mesh, float scale)? WoodsLook(Vector2 mapXZ)
    {
        if (!ProxyArt.On) return null;
        var z = LookOf(mapXZ.X, mapXZ.Y);
        if (!Zones.TryGetValue(z, out var look)) return null;   // v2: the Canopy dresses its woods with the Veil giants too
        var tree = look.Items.FirstOrDefault(i => i.Tree);
        if (tree == null || MeshOf(tree.Piece) is not Mesh m) return null;
        return (m, z == "Crowns" ? 1.6f : z == "Canopy" ? 1.4f : 1.3f);
    }

    public const float Cell = 200f;
    public float Radius = 700f;
    public RegionKit Kit;
    /// <summary>One look for the whole place, whatever its map point says (a look nobody knows dresses nothing: the place dresses itself).</summary>
    public string Only = "";
    string Look2(float x, float z) => Only.Length > 0 ? Only : LookOf(x, z);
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
                st.BuiltInto(am);
                am.SurfaceSetMaterial(am.GetSurfaceCount() - 1, mat is StandardMaterial3D sm && ToonKit.Convertible(sm) ? ToonKit.From(sm) : mat);
            }
            root.Free();
            if (am.GetSurfaceCount() > 0) outMesh = am.GetSurfaceCount() > 1 ? Remiris.World.WorldBatcher.Compact(am) : am;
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
        if (Kit?.Level == null || Only.Length > 0) return;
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
        var zone = Look2(mid.X, mid.Y);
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
                if (Look2(p.X, p.Y) != zone) continue;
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
