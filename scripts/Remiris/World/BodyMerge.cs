using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Remiris.World;

/// <summary>v9 draw-call pass 2 (12/04): body merge. A greybox body (the player's and the townsfolk's HumanRig,
/// a greybox foe or Thrall) is 14 to 40 rigid pieces, and every piece was its own draw call, again for each shadow
/// cascade. This draws a body as one skinned mesh per material instead: each piece becomes a bone, its vertices are
/// baked once in the body's space, and every frame the bone takes the piece's live transform. So whatever moves a piece
/// (the rig's joints, a claw swing, a hand swap, an attack pose) moves its bone, and nothing about the look changes.
/// The pieces stay in the tree for the game (tests, hit boxes, other code read them) but draw on no layer.
/// <para>Left alone, drawing themselves: skinned proxy bodies (anything under a Skeleton3D, Oriid's original models),
/// the named state nodes BeastLook and ProxyProps switch (weak_*, frost_*, dry_crust_*, broken*, rubble*, and all under
/// them), anything under a scripted node of its own (a weapon, a held prop), transparent or overlaid pieces, mirrored pieces.</para>
/// <para>A piece shown or hidden: its bone follows at once. A piece that changes material, or leaves the tree (armour
/// stripped, a weapon moved to the other hand): it draws itself again at once, and the body is rebuilt within a second.
/// New pieces (armour worn, a prop adopted) draw themselves until the next rescan, every two seconds, takes them in.
/// `--no-body-merge` turns it off.</para></summary>
public partial class BodyMerge : Node
{
    public static bool Off => OS.GetCmdlineUserArgs().Contains("--no-body-merge");
    public static BodyMerge I { get; private set; }
    static readonly bool Debug = OS.GetCmdlineUserArgs().Contains("--merge-debug");
    static readonly bool NoPalette = OS.GetCmdlineUserArgs().Contains("--no-merge-palette");

    static readonly string[] Keep = { "weak_", "frost_", "dry_crust_", "broken", "rubble" };
    const double SpawnDelay = 0.4, RebuildGap = 1.0, RescanGap = 8.0;   // v10 perf: rescan was every 2 s; new meshes now announce themselves (OnNodeAdded)
    const int PollPerFrame = 3;   // v10 perf: was 6; a 19-piece townsperson is still checked inside about 6 frames
    const double BuildBudgetMs = 1.0;

    sealed class Piece
    {
        public MeshInstance3D Mi;
        public Transform3D Unbind;           // the piece's rest transform in the body, inverted
        public Material[] Mats;
        public uint Layers;
        public GeometryInstance3D.ShadowCastingSetting Shadow;
        public bool Hidden, Out;
        public System.Action OnVis, OnExit;
        // v10 perf: a piece on a HumanRig is placed from the rig's managed joint mirror (no engine call), unless it
        // has been seen to move on its own (Live)
        public Remiris.Characters.HumanRig Rig;
        public int Joint = -1;
        public Transform3D FromJoint;        // the piece in its joint's space
        public bool Live = true;
        public int Miss;                     // times the mirror was found wrong for this piece
    }

    sealed class Body
    {
        public Node3D Root;
        public readonly List<Piece> Pieces = new();
        public readonly List<MeshInstance3D> Merged = new();
        public Rid Skel;
        public Transform3D[] Last = System.Array.Empty<Transform3D>();   // what each bone was last given
        public Palette Pal;
        public ToonPalette Toon;
        public double Due, Rescan;
        public bool Built, Dirty;
        public int Poll;
        public bool Force;
        public int Small = -1;   // v10 perf: how many pieces fit when that was too few to merge (no rebuild until it changes)
        public double BuildMs, PoseMs, PollMs;
        public readonly int Phase = System.Random.Shared.Next(8);
        public int Every = 1;   // pose and poll every Nth frame (camera distance and view, see Lod)
        public Remiris.Characters.HumanRig RigAt;   // the rig whose world transform was read this pose
        public Transform3D RigG;
        public int Check;       // which piece the next mirror check looks at
    }

    readonly Dictionary<Node3D, Body> _bodies = new();
    readonly List<Body> _list = new();
    readonly List<Node3D> _gone = new();
    double _scan;
    int _frame;
    readonly List<Vector3> _cams = new();
    readonly List<Camera3D> _camNodes = new();
    readonly HashSet<Camera3D> _allCams = new();   // v10 perf: every camera in the tree, kept by NodeAdded (was a whole-tree search twice a second)
    bool _camsSeeded;
    int _rescanAt;

    public int Bodies => _list.Count(b => b.Built);
    public int Pieces => _list.Sum(b => b.Pieces.Count(p => !p.Out));
    public int Surfaces => _list.Sum(b => b.Merged.Sum(m => m.Mesh?.GetSurfaceCount() ?? 0));
    public int Rebuilds { get; private set; }

    /// <summary>Draws <paramref name="root"/>'s rigid pieces merged, from a moment after now (builders finish first).</summary>
    public static void Track(Node3D root)
    {
        if (Off || root == null) return;
        if (!root.IsInsideTree())
        {   // a body made before it is placed (LivingBodies): from when it enters the tree
            root.Connect(Node.SignalName.TreeEntered, Callable.From(() => Track(root)), (uint)ConnectFlags.OneShot);
            return;
        }
        Ensure(root.GetTree());
        I?.Add(root);
    }

    public static void Ensure(SceneTree tree)
    {
        if (Off || I != null && IsInstanceValid(I)) return;
        I = new BodyMerge { Name = "BodyMerge", ProcessPriority = 1000 };   // after the rigs and foes have posed
        tree.Root.CallDeferred(Node.MethodName.AddChild, I);
    }

    public override void _EnterTree() { GetTree().NodeAdded += OnNodeAdded; _camsSeeded = false; }

    /// <summary>v10 perf: a mesh added under a merged body (armour worn, a prop adopted) asks for a rebuild, instead of
    /// every body searching its whole tree every two seconds.</summary>
    void OnNodeAdded(Node n)
    {
        if (n is Camera3D cam) { _allCams.Add(cam); return; }
        if (n is not MeshInstance3D || _bodies.Count == 0) return;
        for (Node a = n.GetParent(); a != null; a = a.GetParent())
            if (a is Node3D r && _bodies.TryGetValue(r, out var b))
            {
                if (b.Built && !b.Dirty) b.Rescan = Mathf.Min(b.Rescan, SpawnDelay);   // checked once its builder is done
                return;
            }
    }

    public override void _ExitTree()
    {
        if (IsInsideTree()) GetTree().NodeAdded -= OnNodeAdded;
        foreach (var b in _list) Drop(b);
        _bodies.Clear(); _list.Clear();
        if (I == this) I = null;
    }

    void Add(Node3D root)
    {
        if (_bodies.ContainsKey(root)) return;
        var b = new Body { Root = root, Due = SpawnDelay };
        _bodies[root] = b; _list.Add(b);
    }

    public bool IsMerged(Node3D root) => _bodies.TryGetValue(root, out var b) && b.Built && b.Merged.Count > 0;

    /// <summary>The merged draw count of one body (tests).</summary>
    public int SurfacesOf(Node3D root) => _bodies.TryGetValue(root, out var b) ? b.Merged.Sum(m => m.Mesh?.GetSurfaceCount() ?? 0) : 0;
    public int PiecesOf(Node3D root) => _bodies.TryGetValue(root, out var b) ? b.Pieces.Count(p => !p.Out) : 0;

    /// <summary>A merged piece's rest transform in its body (tests).</summary>
    public Transform3D? RestOf(Node3D root, MeshInstance3D piece)
    {
        if (!_bodies.TryGetValue(root, out var b)) return null;
        foreach (var p in b.Pieces) if (p.Mi == piece) return p.Unbind.AffineInverse();
        return null;
    }

    /// <summary>The bone transform drawn for <paramref name="piece"/> now, or null when it is not merged (tests).</summary>
    public Transform3D? BoneOf(Node3D root, MeshInstance3D piece)
    {
        if (!_bodies.TryGetValue(root, out var b)) return null;
        for (int i = 0; i < b.Pieces.Count && i < b.Last.Length; i++) if (b.Pieces[i].Mi == piece && !b.Pieces[i].Out) return b.Last[i];
        return null;
    }

    public Palette PaletteOf(Node3D root) => _bodies.TryGetValue(root, out var b) ? b.Pal : null;

    /// <summary>Rebuild a body now (tests, and a builder that has just changed its pieces).</summary>
    public void Refresh(Node3D root) { if (_bodies.TryGetValue(root, out var b)) { b.Dirty = true; b.Due = 0; } }

    public override void _Process(double delta) { long fc = Remiris.Playtest.FrameCost.Begin(); Step(delta); Remiris.Playtest.FrameCost.End(Remiris.Playtest.FrameCost.BodyMerge, fc); }

    void Step(double delta)
    {
        _scan -= delta;
        if (_scan <= 0)
        {   // foes come and go
            _scan = 0.5;
            FindCams();
            foreach (var n in GetTree().GetNodesInGroup("enemy")) if (n is Node3D f && f.IsInsideTree()) Add(f);
        }
        _gone.Clear();
        bool sweep = _frame % 8 == 0;   // v10 perf: freed bodies go at once; ones taken out of the tree within 8 frames
        foreach (var kv in _bodies) if (!IsInstanceValid(kv.Key) || sweep && !kv.Key.IsInsideTree()) _gone.Add(kv.Key);
        foreach (var g in _gone) { if (_bodies.Remove(g, out var b)) { Drop(b); _list.Remove(b); } }

        if (_frame % 8 == 0) Rates();
        ToonPalette.Stamp = _frame;
        bool rebuiltThisFrame = false;   // set once this frame's build budget is spent
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        for (int i = 0; i < _list.Count; i++)
        {
            var b = _list[i];
            if (!b.Root.IsInsideTree()) continue;   // 12/13: out of the tree (a scene reload) until the sweep drops it; nothing global to read
            b.Due -= delta;
            if ((!b.Built || b.Dirty) && b.Due <= 0 && !rebuiltThisFrame)
            {   // a frame builds bodies for up to about a millisecond (a fight's spawn wave settles over a few frames)
                long bt = System.Diagnostics.Stopwatch.GetTimestamp();
                Build(b);
                b.BuildMs += System.Diagnostics.Stopwatch.GetElapsedTime(bt).TotalMilliseconds;
                rebuiltThisFrame = System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds > BuildBudgetMs;
            }
            if (!b.Built) continue;
            b.Rescan -= delta;
            if (b.Rescan <= 0 && i == _rescanAt % _list.Count && !rebuiltThisFrame)
            {   // new pieces (armour worn, a prop adopted): take them in
                b.Rescan = RescanGap;
                long ht = System.Diagnostics.Stopwatch.GetTimestamp();
                if (HasNew(b)) { b.Dirty = true; b.Due = 0; if (Debug) GD.Print($"[bodymerge] {b.Root.Name}: new pieces"); }
                b.BuildMs += System.Diagnostics.Stopwatch.GetElapsedTime(ht).TotalMilliseconds;
            }
            long q0 = System.Diagnostics.Stopwatch.GetTimestamp();
            if (b.Force || (_frame + b.Phase) % System.Math.Max(2, b.Every) == 0)
            {   // v10 perf: materials are checked every 2nd frame at most, and less often far off or out of view, like the pose
                Poll(b);
                if (b.Pal != null && !b.Pal.Poll() && !b.Dirty) { b.Dirty = true; b.Due = 0; if (Debug) GD.Print($"[bodymerge] palette {b.Root.Name}"); }
                b.Toon?.Poll();   // a colour made transparent (a fade): rebuild without it
            }
            long q1 = System.Diagnostics.Stopwatch.GetTimestamp();
            Pose(b, b.Force); b.Force = false;
            if (Debug) { b.PollMs += System.Diagnostics.Stopwatch.GetElapsedTime(q0, q1).TotalMilliseconds; b.PoseMs += System.Diagnostics.Stopwatch.GetElapsedTime(q1).TotalMilliseconds; }
        }
        if (Debug && _frame % 360 == 0) foreach (var g in _list.GroupBy(x => x.Root.Name.ToString())) GD.Print($"[bodymerge]   {g.Key} x{g.Count()}: pose {g.Sum(x => x.PoseMs):0.0} ms, poll {g.Sum(x => x.PollMs):0.0} ms, every {string.Join("/", g.Select(x => x.Every))}");
        if (Debug && _frame % 120 == 0) GD.Print($"[bodymerge] frame {_frame}: rebuilds {Rebuilds}, bodies {_list.Count}, poll {_list.Sum(x => x.PollMs):0.0} ms, pose {_list.Sum(x => x.PoseMs):0.0} ms, build {_list.Sum(x => x.BuildMs):0.0} ms");
        _rescanAt++;
        _frame++;
    }

    // ---------------------------------------------------------------- per frame

    /// <summary>Each bone takes its piece's live transform. A hidden piece's bone is collapsed once, not every frame
    /// (a Thrall's upright and all-fours sets are half hidden). Bodies far from every camera pose less often:
    /// every 2nd frame past <see cref="Remiris.Shared.Constants.MergePoseNear"/> m, every 4th past MergePoseFar.</summary>
    void Pose(Body b, bool force = false)
    {
        if (b.Merged.Count == 0) return;
        if (!b.Root.IsInsideTree() || !b.Root.IsVisibleInTree()) return;   // taken out of the tree (a scene reload) before the 8-frame sweep
        if (b.Last.Length != b.Pieces.Count) { b.Last = new Transform3D[b.Pieces.Count]; force = true; }
        if (!force && b.Every > 1 && (_frame + b.Phase) % b.Every != 0) return;
        var at = b.Root.GlobalTransform;
        bool rs = b.Skel.IsValid;   // not on a headless run's dummy server
        var inv = at.AffineInverse();
        var zero = new Transform3D(new Basis(Vector3.Zero, Vector3.Zero, Vector3.Zero), Vector3.Zero);
        b.RigAt = null;
        for (int i = 0; i < b.Pieces.Count; i++)
        {
            var p = b.Pieces[i];
            Transform3D xf;
            if (p.Out || p.Hidden)
            {
                if (!force && b.Last[i].Basis.X == Vector3.Zero && b.Last[i].Basis.Y == Vector3.Zero) continue;   // already collapsed
                xf = zero;
            }
            else if (!p.Live)
            {   // v10 perf: from the rig's managed joints (one engine read a rig, not one a piece)
                if (b.RigAt != p.Rig) { b.RigAt = p.Rig; b.RigG = p.Rig.GlobalTransform; }
                xf = inv * (b.RigG * p.Rig.RigSpace(p.Joint) * p.FromJoint) * p.Unbind;
            }
            else xf = inv * p.Mi.GlobalTransform * p.Unbind;
            if (!force && xf.IsEqualApprox(b.Last[i])) continue;   // v10 perf: a still limb sends nothing to the server
            b.Last[i] = xf;
            if (rs) RenderingServer.SkeletonBoneSetTransform(b.Skel, i, xf);
        }
    }

    /// <summary>How often a body poses and checks its materials: every frame near a camera, every 2nd frame past
    /// MergePoseNear m, every 4th past MergePoseFar, and every 8th when no camera sees it and none is within
    /// MergePoseOffscreenNear m (close bodies keep posing every frame: their shadows fall into view).</summary>
    int Lod(Body b, out float d)
    {
        d = 0f;
        if (_cams.Count == 0 || !IsInstanceValid(b.Root)) return 1;
        var o = b.Root.GlobalPosition;
        d = float.MaxValue;
        foreach (var c in _cams) d = Mathf.Min(d, c.DistanceSquaredTo(o));
        float near = Remiris.Shared.Constants.MergePoseNear, far = Remiris.Shared.Constants.MergePoseFar, close = Remiris.Shared.Constants.MergePoseOffscreenNear;
        if (d > close * close)
        {
            bool seen = false;
            var head = o + Vector3.Up * 1f;
            foreach (var c in _camNodes) if (IsInstanceValid(c) && c.IsInsideTree() && c.IsPositionInFrustum(head)) { seen = true; break; }
            if (!seen) return 8;
        }
        return d > far * far ? 4 : d > near * near ? 2 : 1;
    }

    readonly List<(float d, Body b)> _full = new();

    /// <summary>Every 8th frame: each body's pose rate (see Lod). In a crowd only the nearest
    /// <see cref="Remiris.Shared.Constants.MergeFullRateMax"/> bodies pose every frame; the rest every 2nd frame, so a
    /// 20-foe brawl costs about what 8 foes do.</summary>
    void Rates()
    {
        _full.Clear();
        foreach (var b in _list)
        {
            if (!b.Built || b.Merged.Count == 0) continue;
            b.Every = Lod(b, out var d);
            if (b.Every == 1 && b.Pieces.Count(p => p.Live) > 3) _full.Add((d, b));   // a rig placed from its mirror is cheap: not counted
        }
        if (_full.Count <= Remiris.Shared.Constants.MergeFullRateMax) return;
        _full.Sort((x, y) => x.d.CompareTo(y.d));
        for (int i = Remiris.Shared.Constants.MergeFullRateMax; i < _full.Count; i++) _full[i].b.Every = 2;
    }

    /// <summary>Where the cameras are, twice a second (split screen has two).</summary>
    void FindCams()
    {
        _cams.Clear(); _camNodes.Clear();
        if (!_camsSeeded)
        {   // once: the cameras that were already there; later ones announce themselves
            _camsSeeded = true;
            foreach (var n in GetTree().Root.FindChildren("*", "Camera3D", true, false)) if (n is Camera3D c0) _allCams.Add(c0);
        }
        _allCams.RemoveWhere(c => !IsInstanceValid(c));
        foreach (var c in _allCams)
            if (c.IsInsideTree() && c.Current) { _cams.Add(c.GlobalPosition); _camNodes.Add(c); }
    }

    /// <summary>A few pieces a frame: a piece whose material changed draws itself until the rebuild.</summary>
    void Poll(Body b)
    {
        int n = b.Pieces.Count;
        if (n == 0) return;
        CheckMirror(b);
        for (int k = 0; k < PollPerFrame && k < n; k++)
        {
            b.Poll = (b.Poll + 1) % n;
            var p = b.Pieces[b.Poll];
            if (p.Out) continue;
            if (!IsInstanceValid(p.Mi)) { Out(b, p, false); continue; }
            bool changed = p.Mi.MaterialOverlay != null || p.Mi.Layers != 0;   // someone else drew on it, or showed it
            for (int s = 0; !changed && s < p.Mats.Length; s++) changed = p.Mi.GetActiveMaterial(s) != p.Mats[s];
            if (changed && Debug) GD.Print($"[bodymerge] changed {p.Mi.Name}: overlay={p.Mi.MaterialOverlay != null} layers={p.Mi.Layers} was={(p.Mats.Length > 0 ? p.Mats[0]?.ResourceName + "#" + p.Mats[0]?.GetInstanceId() : "")} now={p.Mi.GetActiveMaterial(0)?.ResourceName}#{p.Mi.GetActiveMaterial(0)?.GetInstanceId()} override={p.Mi.MaterialOverride != null}");
            if (changed) Out(b, p, p.Mi.Layers == 0);
        }
    }

    /// <summary>The piece draws itself again; the body is rebuilt soon.</summary>
    static void Out(Body b, Piece p, bool restore)
    {
        if (p.Out) return;
        if (Debug) GD.Print($"[bodymerge] out {b.Root?.Name}/{(IsInstanceValid(p.Mi) ? p.Mi.Name : "freed")} restore={restore}");
        p.Out = true; b.Force = true;   // its bone collapses this frame
        if (restore && IsInstanceValid(p.Mi)) { LayerSwap.Set(p.Mi, p.Layers); p.Mi.CastShadow = p.Shadow; }
        if (!b.Dirty) { b.Dirty = true; b.Due = Mathf.Max(b.Due, RebuildGap); }
    }

    /// <summary>v10 perf: find the piece's rig and joint, and keep the mirror only if it places the piece where the
    /// engine does now.</summary>
    static void Mirror(Piece p, Node3D root)
    {
        p.Live = true; p.Rig = null; p.Joint = -1;
        for (Node a = p.Mi.GetParent(); a != null && a != root.GetParent(); a = a.GetParent())
            if (a is Remiris.Characters.HumanRig hr) { p.Rig = hr; break; }
        if (p.Rig == null) return;
        // the nearest mirrored joint above the piece (nodes between it and the piece are taken as fixed, then checked)
        Node3D j = null;
        for (Node a = p.Mi.GetParent(); a != null && a != p.Rig; a = a.GetParent())
            if (a is Node3D n3 && p.Rig.JointIndex(n3) >= 0) { j = n3; break; }
        p.Joint = j == null ? -1 : p.Rig.JointIndex(j);
        var g = p.Mi.GlobalTransform;
        var baseG = j == null ? p.Rig.GlobalTransform : j.GlobalTransform;
        p.FromJoint = baseG.AffineInverse() * g;
        if (Near(p.Rig.GlobalTransform * p.Rig.RigSpace(p.Joint) * p.FromJoint, g)) { p.Live = false; return; }
        p.Rig.ResyncMirror();   // a joint scaled or turned outside the rig's own pose (a child's head): read them back once
        p.Live = !Near(p.Rig.GlobalTransform * p.Rig.RigSpace(p.Joint) * p.FromJoint, g);
    }

    static bool Near(Transform3D a, Transform3D c)
    {
        const float e = 2e-3f;
        return (a.Origin - c.Origin).LengthSquared() < e * e && (a.Basis.X - c.Basis.X).LengthSquared() < e * e
            && (a.Basis.Y - c.Basis.Y).LengthSquared() < e * e && (a.Basis.Z - c.Basis.Z).LengthSquared() < e * e;
    }

    /// <summary>One mirrored piece a poll is checked against the engine; one that moved on its own (a prop swung by
    /// other code) reads its own transform from then on.</summary>
    void CheckMirror(Body b)
    {
        int n = b.Pieces.Count;
        for (int k = 0; k < n; k++)
        {
            b.Check = (b.Check + 1) % n;
            var p = b.Pieces[b.Check];
            if (p.Live || p.Out || p.Hidden || !IsInstanceValid(p.Mi) || !IsInstanceValid(p.Rig)) continue;
            var want = p.Mi.GlobalTransform;
            if (Near(p.Rig.GlobalTransform * p.Rig.RigSpace(p.Joint) * p.FromJoint, want)) return;
            p.Rig.ResyncMirror();   // a joint turned or scaled outside the rig's pose: read them back
            if (++p.Miss >= 2 || !Near(p.Rig.GlobalTransform * p.Rig.RigSpace(p.Joint) * p.FromJoint, want)) { p.Live = true; LiveFallbacks++; if (Debug) GD.Print($"[bodymerge] live {b.Root.Name}/{p.Mi.Name}"); }
            b.Force = true;
            return;
        }
    }

    /// <summary>Pieces that fell back from the rig mirror to reading the engine (tests).</summary>
    public int LiveFallbacks;

    bool HasNew(Body b)
    {
        var known = new HashSet<MeshInstance3D>();
        foreach (var p in b.Pieces) if (!p.Out) known.Add(p.Mi);
        int fit = 0;
        foreach (var n in b.Root.FindChildren("*", "MeshInstance3D", true, false))
            if (n is MeshInstance3D mi && !known.Contains(mi) && Fits(mi, b.Root))
            {
                if (b.Small < 0) return true;
                fit++;
            }
        // v10 perf: a body too small to merge (a Hulk's two loose pieces) was rebuilt every rescan, forever; now only
        // when what fits has changed
        return b.Small >= 0 && fit != b.Small;
    }

    // ---------------------------------------------------------------- build

    /// <summary>A piece the merge may draw.</summary>
    static bool Fits(MeshInstance3D mi, Node3D root)
    {
        if (mi.Mesh == null || mi.Skin != null || mi.Layers == 0 || mi.MaterialOverlay != null) return false;
        if (mi.IsInGroup("no_batch") || mi.GetScript().VariantType != Variant.Type.Nil) return false;
        if (mi.VisibilityRangeBegin > 0f || mi.CastShadow == GeometryInstance3D.ShadowCastingSetting.ShadowsOnly) return false;
        if (Named(mi)) return false;
        for (Node n = mi.GetParent(); n != null && n != root; n = n.GetParent())
        {
            if (n is Skeleton3D || n is BoneAttachment3D || n is GpuParticles3D) return false;
            if (n.GetScript().VariantType != Variant.Type.Nil) return false;   // a weapon, a held prop: its own business
            if (Named(n)) return false;
            if (n.Name.ToString().Contains("Grip")) return false;   // weapons hang on the grips and swap hands with the clips
        }
        if (mi.GlobalBasis.Determinant() <= 0f) return false;   // mirrored: skinning would turn it inside out
        var m = mi.Mesh;
        for (int s = 0; s < m.GetSurfaceCount(); s++)
        {
            if (m is ArrayMesh am && am.SurfaceGetPrimitiveType(s) != Mesh.PrimitiveType.Triangles) return false;
            if (m.SurfaceGetBlendShapeArrays(s).Count > 0) return false;
            var mat = mi.GetActiveMaterial(s);
            if (mat is BaseMaterial3D bm && (bm.Transparency != BaseMaterial3D.TransparencyEnum.Disabled || bm.BillboardMode != BaseMaterial3D.BillboardModeEnum.Disabled)) return false;
            if (mat != null && mat.NextPass != null) return false;
        }
        return true;
    }

    static bool Named(Node n)
    {
        var s = n.Name.ToString();
        foreach (var k in Keep) if (s.StartsWith(k, System.StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    void Build(Body b)
    {
        b.Built = true; b.Dirty = false; b.Due = 0; b.Rescan = RescanGap;
        Unhook(b);
        Rebuilds++;
        var root = b.Root;
        var s0 = System.Diagnostics.Stopwatch.GetTimestamp();
        var inv = root.GlobalTransform.AffineInverse();
        var found = new List<MeshInstance3D>();
        foreach (var n in root.FindChildren("*", "MeshInstance3D", true, false))
            if (n is MeshInstance3D mi && Fits(mi, root)) found.Add(mi);
        if (Debug) GD.Print($"[bodymerge] scan {System.Diagnostics.Stopwatch.GetElapsedTime(s0).TotalMilliseconds:0.00} ms");
        if (Debug) GD.Print($"[bodymerge] {root.Name}: {found.Count} fit; left: " + string.Join(", ", root.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Where(m => !found.Contains(m)).Select(m => root.GetPathTo(m).ToString() + "(" + m.Mesh?.GetType().Name + " L" + m.Layers + " " + (m.GetActiveMaterial(0) is BaseMaterial3D bm ? bm.Transparency.ToString() : m.GetActiveMaterial(0)?.GetType().Name) + " ov" + (m.MaterialOverlay != null) + " det" + m.GlobalBasis.Determinant().ToString("0.00") + ")")));
        if (found.Count < 3) { b.Small = found.Count; Clear(b); return; }   // nothing worth merging
        b.Small = -1;
        var sw = Debug ? System.Diagnostics.Stopwatch.StartNew() : null; double tScan = 0, tArr = 0;
        if (sw != null) tScan = sw.Elapsed.TotalMilliseconds;

        // group the surfaces by (material, layers); one merged mesh per layer mask and shadow
        var groups = new Dictionary<(Material, uint, bool), Surf>();
        var order = new List<(Material, uint, bool)>();
        Aabb? box = null;
        for (int i = 0; i < found.Count; i++)
        {
            var mi = found[i];
            var rest = inv * mi.GlobalTransform;
            var p = new Piece { Mi = mi, Unbind = rest.AffineInverse(), Layers = mi.Layers, Shadow = mi.CastShadow, Hidden = !mi.IsVisibleInTree() };
            Mirror(p, root);
            var m = mi.Mesh;
            p.Mats = new Material[m.GetSurfaceCount()];
            bool shadow = mi.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off;
            for (int s = 0; s < p.Mats.Length; s++)
            {
                p.Mats[s] = mi.GetActiveMaterial(s);
                int slot = -1;
                Material drawn = p.Mats[s];
                if (!NoPalette && Palette.Plain(p.Mats[s]) && (b.Pal == null || !b.Pal.Full || b.Pal.SlotIndex((StandardMaterial3D)p.Mats[s]) >= 0))
                {   // plain colours share one surface: its look comes from the body's palette
                    b.Pal ??= new Palette();
                    slot = b.Pal.SlotOf((StandardMaterial3D)p.Mats[s]);
                    drawn = b.Pal.Mat;
                }
                else if (!NoPalette && ToonPalette.Fits(p.Mats[s]) && (b.Toon == null || !b.Toon.Full || b.Toon.SlotIndex((ShaderMaterial)p.Mats[s]) >= 0))
                {   // the proxies' toon band materials: one surface, the band colours from the body's toon palette
                    b.Toon ??= new ToonPalette();
                    slot = b.Toon.SlotOf((ShaderMaterial)p.Mats[s]);
                    drawn = b.Toon.Mat;
                }
                var key = (drawn, mi.Layers, shadow);
                if (!groups.TryGetValue(key, out var g)) { g = new Surf(); groups[key] = g; order.Add(key); }
                g.Add(ArraysOf(m, s, rest.Basis.Scale), rest, b.Pieces.Count, slot);
            }
            var bb = rest * m.GetAabb();
            box = box is Aabb ab ? ab.Merge(bb) : bb;
            b.Pieces.Add(p);
        }
        if (sw != null) tArr = sw.Elapsed.TotalMilliseconds;
        b.Pal?.Finish();
        b.Toon?.Finish();
        // one skeleton, a bone per piece (driven straight on the rendering server: no Skeleton3D node to update)
        if (!b.Skel.IsValid) b.Skel = RenderingServer.SkeletonCreate();
        RenderingServer.SkeletonAllocateData(b.Skel, b.Pieces.Count, false);
        // swinging limbs reach past the rest pose: pad the bounds so the body is never culled while in view
        var cull = (box ?? new Aabb()).Grow(Mathf.Max(0.8f, (box ?? new Aabb()).Size.Length() * 0.35f));
        var meshes = new Dictionary<(uint, bool), ArrayMesh>();
        foreach (var key in order)
        {
            var mk = (key.Item2, key.Item3);
            if (!meshes.TryGetValue(mk, out var am)) { am = new ArrayMesh(); meshes[mk] = am; }
            var arrays = groups[key].Arrays(); am.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays); System.GC.KeepAlive(arrays);
            am.SurfaceSetMaterial(am.GetSurfaceCount() - 1, key.Item1);
        }
        int k = 0;
        foreach (var kv in meshes)
        {
            var mi = new MeshInstance3D
            {
                Name = "MergedBody_" + k++, Mesh = kv.Value, Layers = kv.Key.Item1, CustomAabb = cull,
                CastShadow = kv.Key.Item2 ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
            };
            mi.AddToGroup("no_batch");
            mi.AddToGroup("merged_body");
            root.AddChild(mi);
            RenderingServer.InstanceAttachSkeleton(mi.GetInstance(), b.Skel);
            var self = mi;
            mi.TreeEntered += () => { if (IsInstanceValid(self) && b.Skel.IsValid) RenderingServer.InstanceAttachSkeleton(self.GetInstance(), b.Skel); };
            b.Merged.Add(mi);
        }
        // the pieces keep their place in the game but draw on no layer; watch them
        foreach (var p in b.Pieces)
        {
            var pp = p;
            LayerSwap.Set(p.Mi, 0);   // not p.Mi.Layers: that crashed Vulkan when the body was freed (12/29)
            p.Mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            p.OnVis = () => { if (IsInstanceValid(pp.Mi)) { pp.Hidden = !pp.Mi.IsVisibleInTree(); b.Force = true; } };   // shown or hidden: pose this frame
            p.OnExit = () => Out(b, pp, true);
            p.Mi.VisibilityChanged += p.OnVis;
            p.Mi.TreeExiting += p.OnExit;
        }
        Pose(b, true);
        if (Debug) GD.Print($"[bodymerge] mirror {root.Name}: {b.Pieces.Count(x => !x.Live)}/{b.Pieces.Count} from rig {b.Pieces.FirstOrDefault(x => x.Rig != null)?.Rig?.Name}");
        if (sw != null) GD.Print($"[bodymerge] build {root.Name}: arrays {tArr - tScan:0.00} ms, meshes+hook {sw.Elapsed.TotalMilliseconds - tArr:0.00} ms");
    }

    void Unhook(Body b)
    {
        foreach (var p in b.Pieces)
        {
            if (!IsInstanceValid(p.Mi)) continue;
            if (p.OnVis != null) p.Mi.VisibilityChanged -= p.OnVis;
            if (p.OnExit != null) p.Mi.TreeExiting -= p.OnExit;
            if (!p.Out) { LayerSwap.Set(p.Mi, p.Layers); p.Mi.CastShadow = p.Shadow; }
        }
        b.Pieces.Clear();
        b.Pal = null; b.Toon = null;
        foreach (var m in b.Merged) if (IsInstanceValid(m)) m.QueueFree();
        b.Merged.Clear();
    }

    void Clear(Body b) => Unhook(b);

    void Drop(Body b)
    {
        Unhook(b);
        if (b.Skel.IsValid) { RenderingServer.FreeRid(b.Skel); b.Skel = default; }
    }

    // ---------------------------------------------------------------- mesh data

    static readonly Dictionary<string, Godot.Collections.Array> _arrays = new();

    /// <summary>A surface's vertex arrays. Greybox primitives (spheres, capsules, cylinders) are made at Godot's default
    /// 64 segments round, about 2,000 vertices for a 3 cm eye; here they are remade with segments to suit their size
    /// (<see cref="Remiris.Shared.Constants.MergeSegmentsPerMetre"/>, at least 10), which a body shows no difference
    /// for at play distance and which keeps the skinning work small. Remade arrays are cached by shape, so a pack of
    /// the same foe builds its shapes once.</summary>
    static Godot.Collections.Array ArraysOf(Mesh m, int surface, Vector3 scale)
    {
        if (m is not PrimitiveMesh pm || surface != 0) return m.SurfaceGetArrays(surface);
        float k = Mathf.Max(scale.X, Mathf.Max(scale.Y, scale.Z));
        string key; PrimitiveMesh lo = null;
        int Seg(float diameter, int was) => Mathf.Clamp(Mathf.CeilToInt(diameter * k * Remiris.Shared.Constants.MergeSegmentsPerMetre), 10, Mathf.Max(10, was));
        switch (pm)
        {
            case SphereMesh sp:
            {
                int r = Seg(sp.Radius * 2f, sp.RadialSegments), g = Mathf.Clamp(r / 2, 5, Mathf.Max(5, sp.Rings));
                key = $"S{sp.Radius}|{sp.Height}|{r}|{g}|{sp.IsHemisphere}";
                if (!_arrays.ContainsKey(key)) lo = new SphereMesh { Radius = sp.Radius, Height = sp.Height, RadialSegments = r, Rings = g, IsHemisphere = sp.IsHemisphere };
                break;
            }
            case CapsuleMesh cp:
            {
                int r = Seg(cp.Radius * 2f, cp.RadialSegments), g = Mathf.Clamp(r / 4, 3, Mathf.Max(3, cp.Rings));
                key = $"C{cp.Radius}|{cp.Height}|{r}|{g}";
                if (!_arrays.ContainsKey(key)) lo = new CapsuleMesh { Radius = cp.Radius, Height = cp.Height, RadialSegments = r, Rings = g };
                break;
            }
            case CylinderMesh cy:
            {
                int r = Seg(Mathf.Max(cy.TopRadius, cy.BottomRadius) * 2f, cy.RadialSegments);
                key = $"Y{cy.TopRadius}|{cy.BottomRadius}|{cy.Height}|{r}|{cy.Rings}|{cy.CapTop}|{cy.CapBottom}";
                if (!_arrays.ContainsKey(key)) lo = new CylinderMesh { TopRadius = cy.TopRadius, BottomRadius = cy.BottomRadius, Height = cy.Height, RadialSegments = r, Rings = cy.Rings, CapTop = cy.CapTop, CapBottom = cy.CapBottom };
                break;
            }
            case BoxMesh bx:
                key = $"B{bx.Size}|{bx.SubdivideWidth}|{bx.SubdivideHeight}|{bx.SubdivideDepth}";
                if (!_arrays.ContainsKey(key)) lo = bx;
                break;
            default:
                return m.SurfaceGetArrays(surface);
        }
        if (pm.FlipFaces) return m.SurfaceGetArrays(surface);
        if (!_arrays.TryGetValue(key, out var a))
        {
            a = lo.GetMeshArrays();
            if (_arrays.Count > 512) _arrays.Clear();
            _arrays[key] = a;
        }
        return a;
    }

    /// <summary>One merged surface: the pieces' vertices in the body's rest space, each bound to its piece's bone.</summary>
    sealed class Surf
    {
        readonly List<Vector3> _v = new(), _n = new();
        readonly List<Vector2> _uv = new(), _uv2 = new();
        readonly List<Color> _c = new();
        readonly List<int> _bones = new(), _idx = new();
        bool _hasUv, _hasColor;

        public void Add(Godot.Collections.Array a, Transform3D rest, int bone, int slot)
        {
            var v = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var n = a[(int)Mesh.ArrayType.Normal].VariantType == Variant.Type.Nil ? null : a[(int)Mesh.ArrayType.Normal].AsVector3Array();
            var uv = a[(int)Mesh.ArrayType.TexUV].VariantType == Variant.Type.Nil ? null : a[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            var c = a[(int)Mesh.ArrayType.Color].VariantType == Variant.Type.Nil ? null : a[(int)Mesh.ArrayType.Color].AsColorArray();
            var ix = a[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? null : a[(int)Mesh.ArrayType.Index].AsInt32Array(); System.GC.KeepAlive(a);
            int at = _v.Count;
            var nb = rest.Basis.Inverse().Transposed();
            if (uv != null && !_hasUv) { _hasUv = true; for (int i = 0; i < at; i++) _uv.Add(Vector2.Zero); }
            if (c != null && !_hasColor) { _hasColor = true; for (int i = 0; i < at; i++) _c.Add(Colors.White); }
            for (int i = 0; i < v.Length; i++)
            {
                _v.Add(rest * v[i]);
                _n.Add(n != null && i < n.Length ? (nb * n[i]).Normalized() : Vector3.Up);
                if (_hasUv) _uv.Add(uv != null && i < uv.Length ? uv[i] : Vector2.Zero);
                if (_hasColor) _c.Add(c != null && i < c.Length ? c[i] : Colors.White);
                _bones.Add(bone);
                _uv2.Add(new Vector2(slot + 0.5f, 0f));
            }
            if (ix != null) foreach (var i in ix) _idx.Add(at + i);
            else for (int i = 0; i < v.Length; i++) _idx.Add(at + i);
        }

        public Godot.Collections.Array Arrays()
        {
            var a = new Godot.Collections.Array();
            a.Resize((int)Mesh.ArrayType.Max);
            a[(int)Mesh.ArrayType.Vertex] = _v.ToArray();
            a[(int)Mesh.ArrayType.Normal] = _n.ToArray();
            if (_hasUv) a[(int)Mesh.ArrayType.TexUV] = _uv.ToArray();
            if (_hasColor) a[(int)Mesh.ArrayType.Color] = _c.ToArray();
            if (_uv2.Count > 0 && _uv2[0].X > 0f) a[(int)Mesh.ArrayType.TexUV2] = _uv2.ToArray();   // palette slot
            var bones = new int[_bones.Count * 4];
            var weights = new float[_bones.Count * 4];
            for (int i = 0; i < _bones.Count; i++) { bones[i * 4] = _bones[i]; weights[i * 4] = 1f; }
            a[(int)Mesh.ArrayType.Bones] = bones;
            a[(int)Mesh.ArrayType.Weights] = weights;
            a[(int)Mesh.ArrayType.Index] = _idx.ToArray();
            return a;
        }
    }

    /// <summary>A body's plain colours on one surface. Each plain StandardMaterial3D (no textures, opaque, default
    /// shading, only colour, roughness, metallic, specular and emission) is a slot of the surface's uniform arrays (up
    /// to 16; more draw as their own surfaces); the merged vertices carry their slot in UV2.x. The shader writes the same ALBEDO / ROUGHNESS / METALLIC / SPECULAR / EMISSION
    /// the standard material would, so the look is unchanged. A material's colour changed at run time (a wound's glow, a
    /// condition tint) is read back a few times a second and rewritten into its row. A material that stops being plain
    /// (made transparent to fade) takes its pieces out of the merge.</summary>
    public sealed class Palette
    {
        public const int Max = 64;   // v10 perf (draw calls): was 16; a city chunk holds ~40-120 toon colours, so 16 split it into several surfaces
        static Shader _shader;
        public static Shader Shader => _shader ??= new Shader { Code = @"shader_type spatial;
uniform vec4 albedo[16] : source_color;
uniform vec4 emission[16] : source_color;
uniform vec4 params[16];   // roughness, metallic, specular, emission energy
uniform vec4 rimp[16];     // rim, rim tint (grounded look 12/09: HumanRig's faint rim)
varying flat int slot;
void vertex() { slot = int(UV2.x); }
void fragment() {
    vec4 p = params[slot];
    ALBEDO = albedo[slot].rgb;
    ROUGHNESS = p.x;
    METALLIC = p.y;
    SPECULAR = p.z;
    EMISSION = emission[slot].rgb * p.w;
    RIM = rimp[slot].x;
    RIM_TINT = rimp[slot].y;
}
" };

        public readonly ShaderMaterial Mat = new() { Shader = Shader };
        readonly List<StandardMaterial3D> _mats = new();
        readonly Color[] _alb = new Color[Max], _emi = new Color[Max];
        readonly Vector4[] _par = new Vector4[Max], _rim = new Vector4[Max];
        bool _ready;
        int _poll;

        public int Count => _mats.Count;
        public bool Full => _mats.Count >= Max;
        public int SlotIndex(StandardMaterial3D m) => _mats.IndexOf(m);
        public Color Row(int i) => i >= 0 && i < _mats.Count ? _alb[i] : default;

        public int SlotOf(StandardMaterial3D m)
        {
            int i = _mats.IndexOf(m);
            if (i >= 0) return i;
            _mats.Add(m);
            return _mats.Count - 1;
        }

        public void Finish()
        {
            for (int i = 0; i < _mats.Count; i++) Read(i);
            Push();
            _ready = true;
        }

        bool Read(int i)
        {
            var m = _mats[i];
            var a = m.AlbedoColor; var e = m.Emission;
            var p = new Vector4(m.Roughness, m.Metallic, m.MetallicSpecular, m.EmissionEnabled ? m.EmissionEnergyMultiplier : 0f);
            var rm = m.RimEnabled ? new Vector4(m.Rim, m.RimTint, 0f, 0f) : Vector4.Zero;
            bool changed = a != _alb[i] || e != _emi[i] || p != _par[i] || rm != _rim[i];
            _alb[i] = a; _emi[i] = e; _par[i] = p; _rim[i] = rm;
            return changed;
        }

        void Push()
        {
            Mat.SetShaderParameter("albedo", _alb);
            Mat.SetShaderParameter("emission", _emi);
            Mat.SetShaderParameter("params", _par);
            Mat.SetShaderParameter("rimp", _rim);
        }

        /// <summary>A couple of rows a frame: a colour changed is pushed again. Returns false when a material stopped being plain.</summary>
        public bool Poll()
        {
            if (!_ready || _mats.Count == 0) return true;
            bool dirty = false;
            for (int k = 0; k < 1 && k < _mats.Count; k++)   // v10 perf: one colour a frame (was 2)
            {
                _poll = (_poll + 1) % _mats.Count;
                var m = _mats[_poll];
                if (!IsInstanceValid(m)) continue;
                if (m.Transparency != BaseMaterial3D.TransparencyEnum.Disabled || m.ShadingMode != BaseMaterial3D.ShadingModeEnum.PerPixel || m.AlbedoTexture != null) return false;
                dirty |= Read(_poll);
            }
            if (dirty) Push();
            return true;
        }

        /// <summary>The material reads the same through the palette: opaque, lit per pixel, untextured, default modes.</summary>
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Material, object> _plain = new();
        static readonly object Yes = new(), No = new();

        /// <summary><see cref="CheckPlain"/>, remembered per material (60 property reads; the transparency switch is polled live).</summary>
        public static bool Plain(Material mat)
        {
            if (mat == null) return false;
            if (_plain.TryGetValue(mat, out var v)) return v == Yes && ((BaseMaterial3D)mat).Transparency == BaseMaterial3D.TransparencyEnum.Disabled;
            bool ok = CheckPlain(mat);
            _plain.AddOrUpdate(mat, ok ? Yes : No);
            return ok;
        }

        static bool CheckPlain(Material mat)
        {
            if (mat is not StandardMaterial3D m || mat.GetType() != typeof(StandardMaterial3D)) return false;
            if (m.NextPass != null || m.RenderPriority != 0 || m.Grow) return false;
            if (m.Transparency != BaseMaterial3D.TransparencyEnum.Disabled || m.ShadingMode != BaseMaterial3D.ShadingModeEnum.PerPixel) return false;
            if (m.CullMode != BaseMaterial3D.CullModeEnum.Back || m.DiffuseMode != BaseMaterial3D.DiffuseModeEnum.Burley || m.SpecularMode != BaseMaterial3D.SpecularModeEnum.SchlickGgx) return false;
            if (m.BillboardMode != BaseMaterial3D.BillboardModeEnum.Disabled || m.DistanceFadeMode != BaseMaterial3D.DistanceFadeModeEnum.Disabled || m.ProximityFadeEnabled) return false;
            if (m.EmissionOperator != BaseMaterial3D.EmissionOperatorEnum.Add || m.DepthDrawMode != BaseMaterial3D.DepthDrawModeEnum.OpaqueOnly) return false;
            for (int f = 0; f < (int)BaseMaterial3D.Feature.Max; f++)
                if (f != (int)BaseMaterial3D.Feature.Rim && m.GetFeature((BaseMaterial3D.Feature)f)) return false;   // rim rides the palette (12/09); emissive parts keep their own surface (art 12/04)
            for (int f = 0; f < (int)BaseMaterial3D.Flags.Max; f++)
                if (f != (int)BaseMaterial3D.Flags.UseTextureRepeat && m.GetFlag((BaseMaterial3D.Flags)f)) return false;
            for (int t = 0; t < (int)BaseMaterial3D.TextureParam.Max; t++)
                if (m.GetTexture((BaseMaterial3D.TextureParam)t) != null) return false;
            return true;
        }
    }

    /// <summary>The proxies' toon band look (art/toon/toon_band.gdshader) on one surface. The band shader is read and
    /// rewritten once: its albedo and shade colours become 16-slot arrays picked by the vertex's slot (UV2.x); its
    /// light() banding is untouched, so the dusk bands read the same. Only toon materials with no emission and the
    /// shared band settings join (emissive parts keep their own surface). Colours are re-read live.</summary>
    public sealed class ToonPalette
    {
        public const int Max = 16;
        static Shader _src, _shader;
        static bool _tried;
        static readonly string[] Shared = { "band_lit", "band_mid", "band_soft", "rim", "rim_color" };

        static Shader Make()
        {
            if (_tried) return _shader;
            _tried = true;
            var path = Remiris.Art.ProxyArt.ToonShaderPath;
            if (!ResourceLoader.Exists(path)) return null;
            _src = GD.Load<Shader>(path);
            var code = _src.Code;
            if (code.Contains("void vertex(") || !code.Contains("uniform vec4 albedo") || !code.Contains("uniform vec4 shade")) return null;   // not the shape this knows: leave the toon look alone
            var lines = code.Split('\n').ToList();
            int i = lines.FindIndex(l => l.TrimStart().StartsWith("uniform vec4 albedo"));
            int j = lines.FindIndex(l => l.TrimStart().StartsWith("uniform vec4 shade"));
            if (i < 0 || j < 0) return null;
            lines[i] = $"uniform vec4 albedo_p[{Max}] : source_color;";
            lines[j] = $"uniform vec4 shade_p[{Max}] : source_color;\nvarying flat int slot;\n#define albedo albedo_p[slot]\n#define shade shade_p[slot]\nvoid vertex() {{ slot = int(UV2.x); }}";
            _shader = new Shader { Code = string.Join("\n", lines) };
            return _shader;
        }

        /// <summary>A toon band material that can share the surface.</summary>
        public static bool Fits(Material mat)
        {
            if (mat is not ShaderMaterial sm || sm.NextPass != null || sm.RenderPriority != 0) return false;
            if (Make() == null || sm.Shader != _src) return false;
            var e = sm.GetShaderParameter("emission");
            if (e.VariantType != Variant.Type.Nil && e.AsColor() is var ec && (ec.R + ec.G + ec.B) > 0.001f) return false;
            foreach (var k in Shared) if (sm.GetShaderParameter(k).VariantType != Variant.Type.Nil) return false;   // its own band settings
            return true;
        }

        public readonly ShaderMaterial Mat = new() { Shader = Make() };
        readonly List<ShaderMaterial> _mats = new();
        readonly Color[] _alb = new Color[Max], _sh = new Color[Max];
        int _poll;
        bool _ready;

        public bool Full => _mats.Count >= Max;
        public int SlotIndex(ShaderMaterial m) => _mats.IndexOf(m);
        public int SlotOf(ShaderMaterial m) { int i = _mats.IndexOf(m); if (i >= 0) return i; _mats.Add(m); return _mats.Count - 1; }

        static Color Get(ShaderMaterial m, string k, Color dflt) { var v = m.GetShaderParameter(k); return v.VariantType == Variant.Type.Nil ? dflt : v.AsColor(); }

        // v10 perf: foes of one kind share their toon materials; read each once a frame, not once a body
        static readonly Dictionary<ShaderMaterial, (int at, Color a, Color sh)> Seen = new();
        internal static int Stamp;

        bool Read(int i)
        {
            var m = _mats[i];
            Color a, sh;
            if (Seen.TryGetValue(m, out var c0) && c0.at == Stamp) { a = c0.a; sh = c0.sh; }
            else
            {
                a = Get(m, "albedo", new Color(0.8f, 0.8f, 0.8f)); sh = Get(m, "shade", new Color(0.35f, 0.33f, 0.4f));
                if (Seen.Count > 512) Seen.Clear();
                Seen[m] = (Stamp, a, sh);
            }
            bool c = a != _alb[i] || sh != _sh[i];
            _alb[i] = a; _sh[i] = sh;
            return c;
        }

        void Push() { Mat.SetShaderParameter("albedo_p", _alb); Mat.SetShaderParameter("shade_p", _sh); }

        public void Finish() { for (int i = 0; i < _mats.Count; i++) Read(i); Push(); _ready = true; }

        public void Poll()
        {
            if (!_ready || _mats.Count == 0) return;
            bool dirty = false;
            for (int k = 0; k < 1 && k < _mats.Count; k++) { _poll = (_poll + 1) % _mats.Count; if (IsInstanceValid(_mats[_poll])) dirty |= Read(_poll); }
            if (dirty) Push();
        }
    }
}
