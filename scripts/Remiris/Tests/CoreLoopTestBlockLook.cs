using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Art;
using Remiris.Levels;
using Remiris.Systems;

namespace Remiris.Tests;

/// <summary>12/30: the look of rebuilt blocks and break-in buildings (Art/Mason, Art/BlockLook): what it costs, and that it never
/// covers a way in.</summary>
public partial class CoreLoopTest
{
    static (int surfaces, Aabb box, int tris) LookOf(MeshInstance3D m)
    {
        int n = m.Mesh.GetSurfaceCount(); var box = m.GetAabb();
        foreach (var g in m.GetChildren().OfType<MeshInstance3D>()) n += g.Mesh.GetSurfaceCount();
        return (n, box, m.Mesh.GetFaces().Length / 3);
    }

    void BlockLookTests()
    {
        var bad = new List<string>(); var houses = new Dictionary<string, (Aabb box, int tris)>(); int most = 0;
        foreach (string d in CityWorks.Blocks.Select(b => b.District).Distinct())
        {
            if (!BlockLook.Known.Contains(d)) { bad.Add(d + " has no style"); continue; }
            var s = BlockLook.Of(d); var hold = new Node3D(); AddChild(hold);
            MeshInstance3D Make(System.Action<Mason> build) { var m = new Mason(150); build(m); return m.Build(hold); }
            var ruin = LookOf(Make(m => BlockLook.Ruin(m, s, 150))); var clear = LookOf(Make(m => BlockLook.Cleared(m, s, 150, false)));
            var frame = LookOf(Make(m => BlockLook.Cleared(m, s, 150, true))); float tall = BlockLook.Tall(s, 150); var house = LookOf(Make(m => BlockLook.House(m, s, 150, tall)));
            foreach (var (name, l) in new[] { ("ruin", ruin), ("clear", clear), ("frame", frame), ("house", house) })
            {
                if (l.surfaces > 2) bad.Add($"{d} {name} {l.surfaces} surfaces");
                most = Mathf.Max(most, l.tris);
                if (l.box.Size.X > 17f || l.box.Size.Z > 16f || l.box.Position.Y < -2f) bad.Add($"{d} {name} spills over its plot {l.box}");
            }
            if (house.box.End.Y < frame.box.End.Y || house.box.End.Y < tall) bad.Add($"{d} house {house.box.End.Y:0.0} is no taller than its frame {frame.box.End.Y:0.0}");
            houses[d] = (house.box, house.tris);
            hold.QueueFree();
        }
        int looks = houses.Values.Select(h => (Mathf.RoundToInt(h.box.End.Y * 4f), h.tris / 20)).Distinct().Count();
        Check(bad.Count == 0 && houses.Count == 9 && looks == 9 && most < 14000, "block look: nine districts build nine different houses; ruin, cleared, promised and standing each cost two draws and keep to their plot",
            $"styles={houses.Count} different={looks} most triangles={most} bad={string.Join("; ", bad)}", "block");
    }

    /// <summary>Nothing the dressing adds stands in a hole in the walls, or over the crates that lead up to one.</summary>
    void BreakInLookTest(BreakIn b)
    {
        var bad = new List<string>(); var look = b.GetNodeOrNull<MeshInstance3D>("Merged");
        if (look != null)
        {
            var v = look.Mesh.GetFaces();
            foreach (var c in b.D.Shapes.Where(s => s.Cut).Select(s => new Aabb(s.At - s.Size * 0.5f, s.Size)).Where(a => a.Position.X < -b.D.Half.X || a.End.X > b.D.Half.X || a.Position.Z < -b.D.Half.Y || a.End.Z > b.D.Half.Y))
            {
                var hole = c.Grow(-0.12f); int inside = 0;
                for (int i = 0; i < v.Length; i += 3) if (hole.IntersectsSegment(v[i], v[i + 1]) || hole.IntersectsSegment(v[i + 1], v[i + 2]) || hole.IntersectsSegment(v[i + 2], v[i])) inside++;
                if (inside > 0) bad.Add($"{b.D.Id} covers the way at {c.GetCenter()} ({inside})");
            }
        }
        Check((look != null || b.D.Hill) && bad.Count == 0, $"breakin {b.D.Id}: it is dressed in its district's stone, and every way in stays open to see and to use", $"dressed={look != null} hill={b.D.Hill} bad={string.Join("; ", bad)}", "breakin");
    }
}
