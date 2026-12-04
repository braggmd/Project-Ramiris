using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Levels;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>v10 first two hours (DRAFT, art thread 12/04): the Festival course's start rooms, plaza stalls and gate room
/// wear art over their boxes, and every box keeps its collision, name and logic. Tag: festart.</summary>
public partial class CoreLoopTest
{
    async Task FestivalArtTests()
    {
        const string tag = "festart";
        if (!Remiris.Art.ProxyArt.On || !Remiris.Art.ProxyArt.Has("pieces/FE_fest_stall.glb"))
        {
            Check(true, "festart (skipped: no proxy art set with the FE_ pieces; run tools/fetch_proxy_art.sh)", "", tag);
            return;
        }
        var was = WorldState.Get("origin");
        var at = new Vector3(0f, 300f, 4000f);
        var need = new System.Collections.Generic.Dictionary<string, string[]>
        {
            ["family"] = new[] { "FlatWallN", "FlatWallS_L", "FlatFloor", "FlatTable" },
            ["orphan"] = new[] { "YardWallN", "YardFloor", "Fountain", "YardStall_2", "RopePost", "NamesWall" },
            ["escaped"] = new[] { "HideWallN", "HideWallS_L", "HideFloor", "HideBedroll" },
        };
        var why = new System.Text.StringBuilder(); bool ok = true;
        foreach (var o in FestivalCourse.Origins)
        {
            WorldState.Set("origin", o);
            var lv = Blockout.Build(this, "festival", at, null, spawnFoes: false);
            await Frames(3);
            var c = lv.Course; var geo = c.GetNode<Node3D>("Ground");
            // each room box is dressed (hidden mesh) and still collides where it did
            bool dressed = need[o].All(n => geo.GetNodeOrNull<GeometryInstance3D>(n) is { Layers: 0 } g && (g is not CsgShape3D s || s.UseCollision || n is "RopePost" or "NamesWall"));
            bool hasArt = need[o].Where(n => n.Contains("Wall") && n != "NamesWall").All(n => geo.GetNode(n).GetChildren().Any(k => k.HasMeta(Remiris.Art.ProxyArt.ProxyMeta)));
            // the stall roofs: still the tag game's ledges (meta, collision, 1.1 m) and fire's targets, with the stall under them
            bool stalls = Enumerable.Range(0, 6).All(i => geo.GetNodeOrNull<CsgBox3D>($"StallRoof{i}") is { } r && r.UseCollision && r.HasMeta("stall_roof")
                && r.GetChildren().Any(k => k.HasMeta(Remiris.Art.ProxyArt.ProxyMeta)) && r.Layers == 0 && Mathf.Abs(c.ToLocal(r.GlobalPosition).Y + r.Size.Y * 0.5f - 1.1f) < 0.01f);
            bool gate = geo.GetNodeOrNull<CsgBox3D>("LockdownGate") is { Layers: 0, UseCollision: true } && geo.GetNodeOrNull<GeometryInstance3D>("GateWallN") is { Layers: 0 };
            var mark = geo.GetNodeOrNull<GeometryInstance3D>("Tally_14");
            bool tally = o != "escaped" || c.TallyMarks == 15 && mark != null && !geo.GetNode<Node>("HideWallS_R").GetChildren().Any(k => k is Node3D w && w.HasMeta(Remiris.Art.ProxyArt.ProxyMeta) && w.Scale.Z > 0.6f);   // the walls are as thin as the boxes, so the marks are not covered
            // the people: every Person has a body (Look) and its cylinder hidden but still colliding; nobody is merged as scenery
            var people = c.Pieces.Values.Where(p => p.HasMeta("kind") && (string)p.GetMeta("kind") == "npc").ToList();
            bool bodies = people.Count >= 10 && people.All(p => p.GetNodeOrNull<Node3D>("Look") != null && p.IsInGroup("no_batch") && p.GetNodeOrNull<CsgCylinder3D>("Body") is { Layers: 0, UseCollision: true });
            bool one = dressed && hasArt && stalls && gate && tally && bodies && c.RoomPieces > 40;
            why.Append($"{o}={one}(dressed {dressed}, walls {hasArt}, stalls {stalls}, gate {gate}, tally {tally}, people {people.Count}/{bodies} ({c.PeopleDressed} with actors), pieces {c.RoomPieces}) ");
            ok &= one;
            lv.QueueFree(); await Frames(2);
        }
        WorldState.Set("origin", was);
        Check(ok, "festart the Festival's start rooms (flat, shelter yard, hiding room), the six plaza stalls and the gate room wear art; every box keeps its collision and name, the stall roofs stay 1.1 m ledges, the tally still shows; every person wears a body over a hidden cylinder that still collides",
            why.ToString(), tag);
    }
}
