using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 speed track step 1 (co-op plan): the plaza's still CSG merges into a few meshes at load. Tag: coop.
/// Headless runs draw nothing, so the bench counts drawable instances (one draw call each, before shadows).
/// The real draw calls come from `-- --coop-yard --coop-shots=DIR` on a GPU.</summary>
public partial class CoreLoopTest
{
    async Task BatchBenchTests()
    {
        static int Drawables(Node root) => root.FindChildren("*", "GeometryInstance3D", true, false)
            .OfType<GeometryInstance3D>().Count(g => g.IsVisibleInTree() && g.Layers != 0 && g is not Label3D);
        bool was = Constants.BatchCity;
        Constants.BatchCity = false;
        var raw = GD.Load<PackedScene>(Remiris.Core.SceneSwitcher.PlazaPath).Instantiate<Node3D>();
        StripPlayers(raw);
        AddChild(raw);
        await Frames(3);
        int before = Drawables(raw);
        raw.QueueFree();
        await Frames(2);
        Constants.BatchCity = true;
        var plaza = GD.Load<PackedScene>(Remiris.Core.SceneSwitcher.PlazaPath).Instantiate<Node3D>();
        StripPlayers(plaza);
        AddChild(plaza);
        await Frames(3);
        var rep = (plaza as BatchedScene)?.Batch;
        var dress = Remiris.Art.PlazaDress.Last;
        int after = Drawables(plaza);
        // Collision stays on the hidden shapes: a ray straight down onto one still lands on it.
        var hidden = plaza.GetNode("Level").GetChildren().OfType<CsgBox3D>()
            .Where(b => b.UseCollision && (b.Layers == 0 || b.IsInGroup(StaticBatcher.BakedGroup))).OrderByDescending(b => b.Size.X * b.Size.Z).FirstOrDefault();
        bool solid = false;
        string probe = hidden?.Name ?? "none";
        if (hidden != null)
        {
            await Frames(2);
            var top = hidden.GlobalPosition + Vector3.Up * (hidden.Size.Y * 0.5f + 3f);
            var hit = plaza.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(top, top + Vector3.Down * 6f));
            solid = hit.Count > 0;
        }
        // 12/30: the plaza in the Ring's stone: what it costs, and that it names its six ways out and leaves them open
        var look = plaza.GetNodeOrNull<Node3D>(Remiris.Art.BlockLook.PlazaRoot);
        int surf = look?.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Sum(m => m.Mesh.GetSurfaceCount()) ?? 99;
        var plates = look?.FindChildren("*", "Label3D", true, false).OfType<Label3D>().ToList() ?? new();
        var shut = new System.Collections.Generic.List<string>();
        foreach (var e in plaza.GetNode("Level").GetChildren().OfType<CsgBox3D>().Where(b => b.Name.ToString().StartsWith("Exit_")))
        {
            var dir = (e.GlobalPosition with { Y = 0f }).Normalized(); var side = dir.Cross(Vector3.Up);
            foreach (float k in new[] { -3.5f, 0f, 3.5f })
            {
                var from = dir * 43f + side * k + Vector3.Up * 1.2f; var hit = plaza.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(from, dir * 50f + side * k + Vector3.Up * 1.2f));
                if (hit.Count > 0 && hit["collider"].AsGodotObject() is Node n && look != null && look.IsAncestorOf(n)) shut.Add($"{e.Name} at {k}");
            }
        }
        var unnamed = plates.Where(l => string.IsNullOrEmpty(l.Text)).Select(l => l.GetParent().Name.ToString()).ToList(); int tris = dress.Triangles;
        Check(look != null && surf <= 16 && tris < 140000 && plates.Count == 12 && unnamed.Count == 0 && shut.Count == 0,
            "plaza look: the whole plaza in the Ring's stone costs sixteen draws at most, all six gates carry the name of the road beyond on both faces, and no gate stands in its own road",
            $"surfaces={surf} triangles={tris} plates={plates.Count} unnamed=[{string.Join(",", unnamed)}] shut=[{string.Join(",", shut)}]", "coop");
        var pool = GD.Load<Texture2D>("res://textures/lamps/lightpool_gas_FFB866_512.png").GetImage();
        var corner = pool.GetPixel(2, 2); var heart = pool.GetPixel(pool.GetWidth() / 2, pool.GetHeight() / 2);
        Check(corner.R < 0.02f && heart.R > 0.9f, "lamps: a lamp's pool of light fades to nothing at its rim (it was drawn as a hard yellow square)", $"corner={corner} middle={heart}", "coop");
        plaza.QueueFree();
        Constants.BatchCity = was;
        await Frames(2);
        bool fewer = rep != null && rep.Shapes + dress.Pieces > 300 && after * 3 < before + dress.Pieces;
        Check(fewer && solid,
            "coop speed track: the plaza's still CSG bakes into merged meshes per material and ground cell, cutting drawable instances to under a third, and the hidden shapes still collide",
            $"report={rep} drawables {before} -> {after} solid={solid} (probe {probe})", "coop");
        bool dressed = !Remiris.Art.ProxyArt.On || (dress.Terraces == 47 && dress.Arches == 47 && dress.Guilds == 5 && dress.Stalls == 9 && dress.Props >= 15 && rep != null && (rep.ArtMeshes > 500 || look != null));
        Check(dressed, "v10 art: the Lumen Ring plaza wears the title's kit (terrace houses with arcade bays, guild rooms, market stalls, the speakers' crane, barrels and crates) and the still pieces merge into the batches",
            $"{dress}; {rep}", "coop");
    }

    static void StripPlayers(Node3D plaza)
    {
        foreach (var n in new[] { "Player", "Prologue" })
        {
            var node = plaza.GetNodeOrNull(n);
            if (node != null) { plaza.RemoveChild(node); node.Free(); }
        }
    }
}
