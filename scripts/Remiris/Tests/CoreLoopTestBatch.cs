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
            .OfType<GeometryInstance3D>().Count(g => g.IsVisibleInTree() && g is not Label3D);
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
        var hidden = plaza.GetTree().GetNodesInGroup(StaticBatcher.BakedGroup).OfType<CsgBox3D>()
            .Where(b => b.UseCollision && plaza.IsAncestorOf(b)).OrderByDescending(b => b.Size.X * b.Size.Z).FirstOrDefault();
        bool solid = false;
        string probe = hidden?.Name ?? "none";
        if (hidden != null)
        {
            await Frames(2);
            var top = hidden.GlobalPosition + Vector3.Up * (hidden.Size.Y * 0.5f + 3f);
            var hit = plaza.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(top, top + Vector3.Down * 6f));
            solid = hit.Count > 0;
        }
        plaza.QueueFree();
        Constants.BatchCity = was;
        await Frames(2);
        bool fewer = rep != null && rep.Shapes > 300 && after * 3 < before;
        Check(fewer && solid,
            "coop speed track: the plaza's still CSG bakes into merged meshes per material and ground cell, cutting drawable instances to under a third, and the hidden shapes still collide",
            $"report={rep} drawables {before} -> {after} solid={solid} (probe {probe})", "coop");
        bool dressed = !Remiris.Art.ProxyArt.On || (dress.Terraces == 47 && dress.Arches == 47 && dress.Guilds == 5 && dress.Stalls == 9 && dress.Props >= 15 && rep != null && rep.ArtMeshes > 500);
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
