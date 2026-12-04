using System.Linq;
using System.Collections.Generic;
using Godot;
using Remiris.Shared;

namespace Remiris.World;

/// <summary>v9 draw-call pass (12/04, DRAFT): shadow level of detail for foes. A foe is built from many pieces, 20 to 40,
/// and with the sun on, each piece is drawn again for every shadow cascade. In a 20-foe fight the sun's shadows were about
/// 940 of the 1,350 draw calls a view. Now only the <see cref="Constants.ShadowLodFull"/> foes nearest a player, and only
/// within <see cref="Constants.ShadowLodRange"/> m, cast their full shadow. The rest cast one simple shadow shape
/// sized to their body (a capsule, shadow only, so it is never seen itself). That is one shadow draw each. A foe's look is
/// unchanged. Players and companions keep their full shadows, less pieces under <see cref="Constants.ShadowSmallPart"/> m
/// (a hand or a knee cap is a few shadow-map texels; foes in full shadow drop them too). A foe's small pieces are also
/// drawn only within <see cref="Constants.SmallPartRange"/> m of the camera. Re-sorted four times a second. `--no-shadow-lod` turns it off.</summary>
public partial class ShadowLod : Node
{
    public static bool Off => OS.GetCmdlineUserArgs().Contains("--no-shadow-lod");
    public static ShadowLod I { get; private set; }

    sealed class Actor
    {
        public Node3D Node;
        public readonly Dictionary<GeometryInstance3D, GeometryInstance3D.ShadowCastingSetting> Was = new();
        public MeshInstance3D Proxy;
        public bool Full = true, Player;
        public readonly HashSet<GeometryInstance3D> Small = new();   // pieces too small to show in a shadow map (hands, knees, trim)
        public double Rescan;
        public float Dist;
    }

    readonly Dictionary<Node3D, Actor> _actors = new();
    readonly List<Actor> _sorted = new();
    readonly List<Node3D> _gone = new();
    double _t;
    public int FullCount { get; private set; }
    public int ProxyCount { get; private set; }

    public static void Ensure(Node host)
    {
        if (Off || I != null && IsInstanceValid(I)) return;
        host.AddChild(new ShadowLod { Name = "ShadowLod" });
    }

    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }

    public override void _Process(double delta)
    {
        _t -= delta;
        if (_t > 0) return;
        _t = 0.25;
        var tree = GetTree();
        // who is a foe now
        foreach (var n in tree.GetNodesInGroup("enemy"))
            if (n is Node3D f && f.IsInsideTree() && !_actors.ContainsKey(f)) _actors[f] = new Actor { Node = f };
        foreach (var p in Remiris.Coop.PlayableRoster.All)
            if (p?.Body != null && IsInstanceValid(p.Body) && p.Body.IsInsideTree() && !_actors.ContainsKey(p.Body)) _actors[p.Body] = new Actor { Node = p.Body, Player = true };
        _gone.Clear();
        foreach (var kv in _actors) if (!IsInstanceValid(kv.Key) || !kv.Key.IsInsideTree()) _gone.Add(kv.Key);
        foreach (var g in _gone) { if (_actors.Remove(g, out var a) && a.Proxy != null && IsInstanceValid(a.Proxy)) a.Proxy.QueueFree(); }
        // distance to the nearest player
        _sorted.Clear();
        foreach (var a in _actors.Values)
        {
            a.Dist = float.MaxValue;
            foreach (var p in Remiris.Coop.PlayableRoster.All)
                if (p?.Body != null && IsInstanceValid(p.Body)) a.Dist = Mathf.Min(a.Dist, p.Body.GlobalPosition.DistanceTo(a.Node.GlobalPosition));
            _sorted.Add(a);
        }
        _sorted.Sort((x, y) => x.Dist.CompareTo(y.Dist));
        FullCount = ProxyCount = 0;
        for (int i = 0; i < _sorted.Count; i++)
        {
            var a = _sorted[i];
            bool full = a.Player || i - Players(i) < Constants.ShadowLodFull && a.Dist <= Constants.ShadowLodRange || a.Node.IsInGroup("shadow_full");
            a.Rescan -= 0.25;
            if (a.Rescan <= 0) { a.Rescan = 2.0; Gather(a); }   // pieces come and go (a weapon drawn, a proxy body dressed)
            if (full != a.Full) Set(a, full);
            if (a.Player) continue;
            if (full) FullCount++; else ProxyCount++;
        }
    }

    int Players(int upTo) { int n = 0; for (int k = 0; k < upTo; k++) if (_sorted[k].Player) n++; return n; }

    /// <summary>Records the pieces' own shadow settings; a piece found while the foe is on its proxy shadow is switched off.</summary>
    void Gather(Actor a)
    {
        foreach (var n in a.Node.FindChildren("*", "GeometryInstance3D", true, false))
        {
            if (n is not GeometryInstance3D g || g == a.Proxy || a.Was.ContainsKey(g)) continue;
            if (g.CastShadow == GeometryInstance3D.ShadowCastingSetting.Off && g is not MeshInstance3D) continue;
            a.Was[g] = g.CastShadow;
            var sz = g.GetAabb().Size * g.GlobalBasis.Scale;
            if (Mathf.Max(sz.X, Mathf.Max(sz.Y, sz.Z)) < Constants.ShadowSmallPart && g.CastShadow != GeometryInstance3D.ShadowCastingSetting.ShadowsOnly) a.Small.Add(g);
            if (!a.Full || a.Small.Contains(g)) g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            // a foe's small pieces (hands, trim, knee caps) are drawn only up close: from 25 m the body reads without them
            if (!a.Player && a.Small.Contains(g) && g.VisibilityRangeEnd <= 0f) { g.VisibilityRangeEnd = Constants.SmallPartRange; g.VisibilityRangeEndMargin = 3f; }
        }
    }

    void Set(Actor a, bool full)
    {
        a.Full = full;
        foreach (var kv in a.Was) if (IsInstanceValid(kv.Key)) kv.Key.CastShadow = full && !a.Small.Contains(kv.Key) ? kv.Value : GeometryInstance3D.ShadowCastingSetting.Off;
        if (a.Proxy == null || !IsInstanceValid(a.Proxy)) a.Proxy = MakeProxy(a);
        if (a.Proxy != null) a.Proxy.Visible = !full;
    }

    /// <summary>A capsule the size of the foe's body, shadow only.</summary>
    static MeshInstance3D MakeProxy(Actor a)
    {
        Aabb? box = null;
        var inv = a.Node.GlobalTransform.AffineInverse();
        foreach (var g in a.Was.Keys)
        {
            if (!IsInstanceValid(g) || g is not VisualInstance3D v) continue;
            var b = inv * v.GlobalTransform * v.GetAabb();
            box = box is Aabb bb ? bb.Merge(b) : b;
        }
        var bx = box ?? new Aabb(new Vector3(-0.4f, 0f, -0.4f), new Vector3(0.8f, 1.8f, 0.8f));
        float h = Mathf.Clamp(bx.Size.Y, 0.6f, 6f), r = Mathf.Clamp(Mathf.Max(bx.Size.X, bx.Size.Z) * 0.35f, 0.2f, 1.6f);
        var mi = new MeshInstance3D
        {
            Name = "ShadowProxy", Mesh = new CapsuleMesh { Radius = r, Height = Mathf.Max(h, 2f * r + 0.01f), RadialSegments = 8, Rings = 2 },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly, Position = new Vector3(bx.GetCenter().X, bx.Position.Y + h * 0.5f, bx.GetCenter().Z),
        };
        mi.AddToGroup("no_batch");
        a.Node.AddChild(mi);
        return mi;
    }
}
