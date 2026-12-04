using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Levels;

namespace Remiris.Tests;

/// <summary>v10 (DRAFT, art thread 12/04): the Act 2 opening rooms (act2_spaces) lose their greybox. Every listed talk spot
/// wears its person (or the ransom note's prop) over a hidden pillar, every listed obstacle wears its A2_ model over a box that
/// still collides, and the level's see-through marker boxes under them stop rendering. Tag: act2art.</summary>
public partial class CoreLoopTest
{
    async Task Act2ArtTests()
    {
        const string tag = "act2art";
        if (!Remiris.Art.ProxyArt.On || !Remiris.Art.ProxyArt.Has("pieces/A2_cell_gate.glb"))
        {
            Check(true, "act2art (skipped: no proxy art set with the A2_ pieces; run tools/fetch_proxy_art.sh)", "", tag);
            return;
        }
        var lv = Blockout.Build(this, "act2_spaces", new Vector3(0f, 300f, 4200f), null, spawnFoes: false);
        await Frames(3);
        var kit = lv.FindChildren("*", "", true, false).OfType<SliceKit>().First();
        var why = new System.Text.StringBuilder();
        bool Hidden(GeometryInstance3D g) => g != null && g.Layers == 0;
        bool MarkerHidden(string id) => lv.Markers.TryGetValue(id, out var m) && Hidden(m.GetNodeOrNull<GeometryInstance3D>("Shape"));
        // obstacles: the model under a box that keeps its collision; the level's marker hidden
        var obs = SliceKit.ObstaclePieces.Keys.Select(id => (id, box: kit.GetNodeOrNull<CsgBox3D>("Obstacle_" + id))).ToList();
        var badObs = obs.Where(o => o.box == null || !o.box.UseCollision || !Hidden(o.box) || o.box.GetNodeOrNull<Node3D>("PropLook") is not { } look
            || !look.HasMeta(Remiris.Art.ProxyArt.ProxyMeta) || !MarkerHidden(o.id)).Select(o => o.id).ToList();
        // the piece fills its box: its bounds within 30% of the box on each side
        var badFit = obs.Where(o => o.box?.GetNodeOrNull<Node3D>("PropLook") is { } look && !Fits(look, o.box)).Select(o => o.id).ToList();
        // speakers: a body (or prop) on the hidden pillar, kept out of the scenery merge; the spot list still drives them
        var spots = kit.Spots.Where(s => SliceKit.SpotLooks.ContainsKey(s.Id)).ToList();
        var badSpots = spots.Where(s => s.Body is not GeometryInstance3D g || !Hidden(g) || g.GetChildren().All(k => !k.HasMeta(Remiris.Art.ProxyArt.ProxyMeta))
            || SliceKit.SpotLooks[s.Id].kind != "piece" && !g.IsInGroup("no_batch") || !MarkerHidden(s.Id)).Select(s => s.Id).ToList();
        // hiding a speaker still hides its person
        var rhen = kit.Spots.First(s => s.Id == "a2_rhen_test");
        rhen.Body.Visible = false; bool hides = !rhen.Body.GetChildren().OfType<Node3D>().Any(k => k.IsVisibleInTree()); rhen.Body.Visible = true;
        // Rhen stands on one spot at a time: the meeting first (the test's need is not met yet)
        await ToSignal(GetTree().CreateTimer(0.8f), SceneTreeTimer.SignalName.Timeout);
        var meet = kit.Spots.First(s => s.Id == "a2_rhen_meet");
        hides &= meet.Body.Visible && !rhen.Body.Visible;
        why.Append($"obstacles {obs.Count - badObs.Count}/{obs.Count} [{string.Join(",", badObs)}] fit [{string.Join(",", badFit)}], spots {spots.Count - badSpots.Count}/{spots.Count} [{string.Join(",", badSpots)}], hides {hides}, dressed {kit.ArtDressed}");
        Check(badObs.Count == 0 && badFit.Count == 0 && spots.Count == SliceKit.SpotLooks.Count && badSpots.Count == 0 && hides && kit.ArtDressed == obs.Count + spots.Count,
            "act2art the Act 2 opening rooms: every obstacle wears its model over a box that still collides, every talk spot its person over a hidden pillar (out of the scenery merge, hidden with the spot; Rhen on one spot at a time), the level's marker boxes stop rendering",
            why.ToString(), tag);
        lv.QueueFree(); await Frames(2);
    }

    static bool Fits(Node3D look, CsgBox3D box)
    {
        var bb = new Aabb(); bool first = true;
        foreach (var mi in look.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
        {
            var a = box.GlobalTransform.AffineInverse() * mi.GlobalTransform * mi.GetAabb();
            bb = first ? a : bb.Merge(a); first = false;
        }
        var s = box.Size;
        return !first && Mathf.Abs(bb.Size.X - s.X) < s.X * 0.3f + 0.3f && Mathf.Abs(bb.Size.Y - s.Y) < s.Y * 0.3f + 0.3f && Mathf.Abs(bb.Size.Z - s.Z) < s.Z * 0.3f + 0.3f;
    }
}
