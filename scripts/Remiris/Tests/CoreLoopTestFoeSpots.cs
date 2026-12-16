using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Levels;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    /// <summary>12/16 playtest bots: the fight bot swung at a thrall in the Azure Shallows' sludge channel for over a minute
    /// with no hit. The file stood it in the channel's middle, inside a sludge block the kit builds there, so no blade's line
    /// reached it. Every labyrinth foe must spawn clear of what its level builds, with ground under it.</summary>
    async Task FoeSpotTests()
    {
        const string tag = "foespots";
        var bad = new List<string>();
        int seen = 0, k = 0;
        foreach (var lab in new[] { "pyre", "hoarfrost", "volt", "aqua", "thrum", "draw", "dawnlight" })
        {
            var lv = Blockout.Build(this, lab, new Vector3(-20000f - 3000f * k++, 400f, -20000f), null, spawnFoes: false);
            await Frames(4);   // the kit's pieces and the block-out's shapes take their place
            var space = lv.GetWorld3D().DirectSpaceState;
            using var ball = new SphereShape3D { Radius = 0.3f };
            foreach (var r in lv.Data.AllRooms)
                foreach (var f in r.Foes)
                {
                    seen++;
                    var at = lv.World(r, Blockout.InsideRoom(r, f.Pos));
                    var inside = new List<string>();
                    foreach (float h in new[] { 0.45f, 0.9f })   // shin and chest: a low block holds a body as well as a wall does
                    {
                        using var q = new PhysicsShapeQueryParameters3D { Shape = ball, Transform = new Transform3D(Basis.Identity, at + Vector3.Up * h), CollideWithAreas = false };
                        foreach (var hit in space.IntersectShape(q, 4))
                            if (hit["collider"].AsGodotObject() is Node n) inside.Add(lv.GetPathTo(n).ToString());
                    }
                    if (inside.Count > 0) { bad.Add($"{lab}/{r.Id}/{f.Id} ({f.Body}) at room {Blockout.InsideRoom(r, f.Pos)} stands inside {string.Join("+", inside.Distinct())}"); continue; }
                    // a body wholly inside a solid block touches none of its faces, so also look down from head height:
                    // the first thing under the head must be the floor at its feet, not a block's top
                    using var down = PhysicsRayQueryParameters3D.Create(at + Vector3.Up * 1.9f, at + Vector3.Down * 6f);
                    var floor = space.IntersectRay(down);
                    if (floor.Count == 0) bad.Add($"{lab}/{r.Id}/{f.Id} ({f.Body}) has no ground under it");
                    else if (((Vector3)floor["position"]).Y > at.Y + 0.35f)
                        bad.Add($"{lab}/{r.Id}/{f.Id} ({f.Body}) at room {Blockout.InsideRoom(r, f.Pos)} stands in {lv.GetPathTo(floor["collider"].AsGodotObject() as Node)} (its top is {((Vector3)floor["position"]).Y - at.Y:0.0} m over the foe's feet)");
                }
            lv.QueueFree();
            await Frames(2);
        }
        Check(bad.Count == 0 && seen > 40,
            "foe spots: every labyrinth foe spawns clear of what its level builds (walls, kit blocks) with ground under it, so a blade can reach it",
            $"foes={seen} bad={bad.Count} [{string.Join("; ", bad.Take(30))}]", tag);
    }
}
