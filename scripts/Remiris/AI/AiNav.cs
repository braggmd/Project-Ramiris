using System.Collections.Generic;
using Godot;

namespace Remiris.AI;

/// <summary>v9 AI r10 (OPTION, 12/04): navigation meshes for foes. A level (or a test) bakes one over its static
/// ground and walls with <see cref="Bake"/>; foes then walk the mesh's path to their goal and keep their own feeler
/// steering for the last steps and for anything that moves. With no mesh baked, nothing changes (steering only).
/// All numbers PROTOTYPE.</summary>
public static class AiNav
{
    public static bool On = true;
    public static float Repath = 0.5f, CornerReach = 0.6f, AgentRadius = 0.5f;
    public static int Paths { get; private set; }

    /// <summary>Bake a mesh over the static colliders under <paramref name="root"/> (synchronous; for small areas and
    /// tests; a level should bake once when it is built).</summary>
    public static NavigationRegion3D Bake(Node3D root, Node parentForRegion, Aabb? area = null)
    {
        var mesh = new NavigationMesh
        {
            GeometrySourceGroupName = "",
            GeometryParsedGeometryType = NavigationMesh.ParsedGeometryType.StaticColliders,
            GeometrySourceGeometryMode = NavigationMesh.SourceGeometryMode.RootNodeChildren,
            AgentRadius = AgentRadius, AgentHeight = 1.75f, AgentMaxClimb = 0.5f, CellSize = 0.25f, CellHeight = 0.25f,
        };
        if (area is { } a) mesh.FilterBakingAabb = a;
        var src = new NavigationMeshSourceGeometryData3D();
        NavigationServer3D.ParseSourceGeometryData(mesh, src, root);
        NavigationServer3D.BakeFromSourceGeometryData(mesh, src);
        var region = new NavigationRegion3D { Name = "AiNavRegion", NavigationMesh = mesh };
        parentForRegion.AddChild(region);
        return region;
    }

    /// <summary>A mesh over a square around a fight (the level's static ground and walls within <paramref name="half"/>
    /// metres), added under the level. Returns the region and how long the bake took.</summary>
    public static (NavigationRegion3D region, double ms, int polys) BakeAround(Node3D levelRoot, Vector3 centre, float half)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var local = levelRoot.ToLocal(centre);   // the parsed geometry is in the level's own frame
        var r = Bake(levelRoot, levelRoot, new Aabb(local - new Vector3(half, 20f, half), new Vector3(half * 2f, 40f, half * 2f)));
        return (r, sw.Elapsed.TotalMilliseconds, r.NavigationMesh.GetPolygonCount());
    }

    /// <summary>Is there a baked mesh in this world?</summary>
    public static bool Ready(World3D w)
    {
        if (!On || w == null) return false;
        var map = w.NavigationMap;
        return map.IsValid && NavigationServer3D.MapGetIterationId(map) > 0 && NavigationServer3D.MapGetRegions(map).Count > 0;
    }

    /// <summary>The path's corners from here to there on the mesh (empty when none).</summary>
    public static Vector3[] PathOf(World3D w, Vector3 from, Vector3 to)
    {
        Paths++;
        return NavigationServer3D.MapGetPath(w.NavigationMap, from, to, true);
    }

    // ------------------------------------------------------------------ meshes round fights in real levels
    public static float FightHalf = 40f;
    public static int Bakes { get; private set; }
    sealed class LevelNav { public NavigationMeshSourceGeometryData3D Src; public readonly List<Aabb> Done = new(); public int Pending; }
    static readonly Dictionary<ulong, LevelNav> _levels = new();

    /// <summary>Make sure a mesh covers the ground round a fight starting here (EncounterStage, cult camps). Finds the
    /// level (a Remiris.Levels.Blockout) the point is in, parses its static geometry once, and bakes the square round
    /// the fight off the main thread; the region is added when the bake is done. False when there is no level.</summary>
    public static bool EnsureAround(Node any, Vector3 centre, float half = -1f)
    {
        if (!On || any == null || !any.IsInsideTree()) return false;
        if (half <= 0f) half = FightHalf;
        var level = LevelOf(any, centre);
        if (level == null) return false;
        ulong id = level.GetInstanceId();
        if (!_levels.TryGetValue(id, out var ln))
        {
            ln = new LevelNav { Src = new NavigationMeshSourceGeometryData3D() };
            NavigationServer3D.ParseSourceGeometryData(NewMesh(), ln.Src, level);
            _levels[id] = ln;
        }
        var local = level.ToLocal(centre);
        foreach (var a in ln.Done) if (a.Grow(-half * 0.5f).HasPoint(local with { Y = a.GetCenter().Y })) return true;   // already covered
        var box = new Aabb(local - new Vector3(half, 20f, half), new Vector3(half * 2f, 40f, half * 2f));
        ln.Done.Add(box); ln.Pending++;
        var mesh = NewMesh(); mesh.FilterBakingAabb = box;
        ulong lvId = level.GetInstanceId();
        NavigationServer3D.BakeFromSourceGeometryDataAsync(mesh, ln.Src, Callable.From(() =>
        {
            ln.Pending--;
            if (GodotObject.InstanceFromId(lvId) is not Node3D lv || !GodotObject.IsInstanceValid(lv)) return;
            lv.CallDeferred(Node.MethodName.AddChild, new NavigationRegion3D { Name = "AiNavFight", NavigationMesh = mesh });
            Bakes++;
        }));
        return true;
    }

    /// <summary>Forget a level's parsed geometry (it was rebuilt or freed).</summary>
    public static void Forget(Node level) { if (level != null) _levels.Remove(level.GetInstanceId()); }
    public static int PendingBakes { get { int n = 0; foreach (var l in _levels.Values) n += l.Pending; return n; } }

    static NavigationMesh NewMesh() => new()
    {
        GeometryParsedGeometryType = NavigationMesh.ParsedGeometryType.StaticColliders,
        GeometrySourceGeometryMode = NavigationMesh.SourceGeometryMode.RootNodeChildren,
        AgentRadius = AgentRadius, AgentHeight = 1.75f, AgentMaxClimb = 0.5f, CellSize = 0.25f, CellHeight = 0.25f,
    };

    static Node3D LevelOf(Node any, Vector3 centre)
    {
        for (var n = any; n != null; n = n.GetParent()) if (n is Remiris.Levels.Blockout b) return b;
        Node3D best = null; float bd = float.MaxValue;
        void Look(Node n, int depth)
        {
            foreach (var c in n.GetChildren())
            {
                if (c is Remiris.Levels.Blockout b) { float d = b.GlobalPosition.DistanceTo(centre); if (d < bd) { bd = d; best = b; } }
                else if (depth > 0) Look(c, depth - 1);
            }
        }
        Look(any.GetTree().Root, 3);
        return bd < 5000f ? best : null;
    }
}
