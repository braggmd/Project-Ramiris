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
    public static NavigationRegion3D Bake(Node3D root, Node parentForRegion)
    {
        var mesh = new NavigationMesh
        {
            GeometryParsedGeometryType = NavigationMesh.ParsedGeometryType.StaticColliders,
            GeometrySourceGeometryMode = NavigationMesh.SourceGeometryMode.RootNodeChildren,
            AgentRadius = AgentRadius, AgentHeight = 1.75f, AgentMaxClimb = 0.5f, CellSize = 0.25f, CellHeight = 0.25f,
        };
        var src = new NavigationMeshSourceGeometryData3D();
        NavigationServer3D.ParseSourceGeometryData(mesh, src, root);
        NavigationServer3D.BakeFromSourceGeometryData(mesh, src);
        var region = new NavigationRegion3D { Name = "AiNavRegion", NavigationMesh = mesh };
        parentForRegion.AddChild(region);
        return region;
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
}
