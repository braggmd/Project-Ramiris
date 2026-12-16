using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Levels;
using Remiris.Player;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    /// <summary>12/16 playtest bots: the plaza's exit roads ended in the open and the fight bot ran off the Warrenrow road three
    /// times in one chapter. Unseen walls close the rim and each road (PlazaEdge). Tag: plazaedge.</summary>
    async Task PlazaEdgeTests()
    {
        const string tag = "plazaedge";
        var holder = GD.Load<PackedScene>("res://scenes/lumen_ring_plaza.tscn").Instantiate<Node3D>();
        AddChild(holder);
        await Frames(12);
        var edge = holder.GetNodeOrNull<Node3D>(PlazaEdge.RootName);
        var level = holder.GetNodeOrNull("Level");
        var floor = level?.GetNodeOrNull<CsgCylinder3D>("Floor");
        var exits = level?.GetChildren().OfType<CsgBox3D>().Where(b => b.Name.ToString().StartsWith("Exit_")).ToList() ?? new List<CsgBox3D>();
        bool built = edge != null && floor != null && exits.Count == 6 && edge.GetChildCount() >= exits.Count * 3 + 20;
        var open = new List<string>();
        if (built)
        {
            var space = holder.GetWorld3D().DirectSpaceState;
            var centre = floor.GlobalPosition with { Y = 0f };
            // every way out from the middle meets one of the walls: at head height on the floor and above the terraces' roofs
            foreach (float y in new[] { 1.2f, 9f })
                for (int deg = 0; deg < 360; deg += 3)
                {
                    float a = Mathf.DegToRad(deg);
                    var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    if (!HitsEdge(space, edge, centre + dir * 40f + Vector3.Up * y, centre + dir * 82f + Vector3.Up * y)) open.Add($"{deg} deg at {y} m");
                }
            // each road: its far end and both sides are closed where a walker's body is
            foreach (var e in exits)
            {
                var x = e.GlobalTransform;
                float halfL = e.Size.Z * 0.5f, halfW = e.Size.X * 0.5f;
                float sign = (x * new Vector3(0, 0, halfL) - centre).Length() > (x * new Vector3(0, 0, -halfL) - centre).Length() ? 1f : -1f;
                var onRoad = x * new Vector3(0f, e.Size.Y * 0.5f + 1.1f, sign * (halfL - 3f));
                if (!HitsEdge(space, edge, onRoad, x * new Vector3(0f, e.Size.Y * 0.5f + 1.1f, sign * (halfL + 3f)))) open.Add($"{e.Name} end");
                foreach (float side in new[] { -1f, 1f })
                    if (!HitsEdge(space, edge, onRoad, x * new Vector3(side * (halfW + 3f), e.Size.Y * 0.5f + 1.1f, sign * (halfL - 3f)))) open.Add($"{e.Name} side {side}");
            }
        }
        // a body walking out the level road is stopped before the end
        bool stopped = false; string walk = "";
        var kid = holder.GetNodeOrNull<PlayerController>("Player");
        var road = exits.FirstOrDefault(e => e.Name == "Exit_Warrenrow");
        if (built && kid != null && road != null)
        {
            var x = road.GlobalTransform;
            float halfL = road.Size.Z * 0.5f;
            var c0 = floor.GlobalPosition with { Y = 0f };
            float sign = (x * new Vector3(0, 0, halfL) - c0).Length() > (x * new Vector3(0, 0, -halfL) - c0).Length() ? 1f : -1f;
            var from = x * new Vector3(0f, road.Size.Y * 0.5f + 0.1f, sign * (halfL - 2f));
            var outward = (x.Basis * new Vector3(0f, 0f, sign)).Normalized();
            kid.GlobalPosition = from; kid.Velocity = Vector3.Zero;
            await Frames(2);
            var hit = kid.MoveAndCollide(outward * 6f, testOnly: true);
            stopped = hit != null && hit.GetTravel().Length() < 3f;
            walk = hit == null ? "nothing in the way" : $"stopped after {hit.GetTravel().Length():0.0} m by {(hit.GetCollider() as Node)?.Name}";
        }
        Check(built && open.Count == 0 && stopped,
            "plaza edge: unseen walls close the plaza's rim and its six exit roads (sides and far end), on the floor and above the terrace roofs, and a body walking out the Warrenrow road is stopped before its end",
            $"built={built} (walls {edge?.GetChildCount()}, exits {exits.Count}) open=[{string.Join("; ", open.Take(12))}] walk={walk}", tag);
        holder.QueueFree();
        await Frames(3);
    }

    static bool HitsEdge(PhysicsDirectSpaceState3D space, Node edge, Vector3 from, Vector3 to)
    {
        var exclude = new Godot.Collections.Array<Rid>();
        for (int i = 0; i < 12; i++)
        {
            using var q = PhysicsRayQueryParameters3D.Create(from, to);
            q.Exclude = exclude;
            var hit = space.IntersectRay(q);
            if (hit.Count == 0) return false;
            if (hit["collider"].AsGodotObject() is Node n && n.GetParent() == edge) return true;
            exclude.Add((Rid)hit["rid"]);
        }
        return false;
    }
}
