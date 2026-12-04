using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Remiris.Combat;

/// <summary>[DRAFT - Claude, combat 12/04] Left-handed coverage for every player weapon move (Oriid 12/03: "animations for
/// the left and right handed"). The art set ships one hand (PL_*). Until a hand-made &lt;clip&gt;_L lands, each PL_ clip's
/// left-hand twin is built at load by mirroring it across the body's middle (the model's X axis): Left* bones take the
/// Right* bones' motion and the other way round, the hips' travel flips sideways, and events (method and value tracks)
/// are kept. Mirroring is done in model space and corrected per bone for its rest frame, so a rig whose left and right
/// bones don't share axes still mirrors cleanly. A real _L clip from the art thread always wins (it is never replaced).
/// CombatAnim.Handed then finds &lt;clip&gt;_L for a left-hand swing.</summary>
public static class ClipMirror
{
    public static int Built { get; private set; }

    /// <summary>The mirror bone's name: Left/Right, _L/_R, .L/.R, l_/r_ swapped; a middle bone is itself.</summary>
    public static string MirrorName(string n)
    {
        if (n.Contains("Left")) return n.Replace("Left", "Right");
        if (n.Contains("Right")) return n.Replace("Right", "Left");
        foreach (var (a, b) in new[] { ("_L", "_R"), (".L", ".R"), ("_l", "_r"), (".l", ".r") })
        {
            if (n.EndsWith(a)) return n[..^a.Length] + b;
            if (n.EndsWith(b)) return n[..^b.Length] + a;
        }
        if (n.StartsWith("l_")) return "r_" + n[2..];
        if (n.StartsWith("r_")) return "l_" + n[2..];
        return n;
    }

    static Quaternion M(Quaternion q) => new(q.X, -q.Y, -q.Z, q.W);   // reflect across the YZ plane (X is the body's side)
    static Vector3 M(Vector3 v) => new(-v.X, v.Y, v.Z);

    /// <summary>A rig: a Skeleton3D's bones, or (the art set's proxy rig) plain Node3D joints under the player's root.</summary>
    public sealed class Rig
    {
        public string[] Names; public int[] Parent; public Quaternion[] RestQ; public Vector3[] RestP; public string[] Paths;
        public int Find(string trackPath) => System.Array.IndexOf(Paths, trackPath);
        public int Count => Names.Length;

        public static Rig Of(Skeleton3D skel, string prefix)
        {
            int n = skel.GetBoneCount();
            return new Rig
            {
                Names = Enumerable.Range(0, n).Select(i => skel.GetBoneName(i)).ToArray(),
                Parent = Enumerable.Range(0, n).Select(skel.GetBoneParent).ToArray(),
                RestQ = Enumerable.Range(0, n).Select(i => skel.GetBoneRest(i).Basis.GetRotationQuaternion()).ToArray(),
                RestP = Enumerable.Range(0, n).Select(i => skel.GetBoneRest(i).Origin).ToArray(),
                Paths = Enumerable.Range(0, n).Select(i => prefix + skel.GetBoneName(i)).ToArray(),
            };
        }

        /// <summary>Joints: every Node3D under the player's root that a clip's track names, plus their Node3D ancestors.</summary>
        public static Rig Of(Node root, IEnumerable<string> trackPaths)
        {
            var nodes = new List<Node3D>();
            void AddUp(Node3D n) { while (n != null && !nodes.Contains(n)) { nodes.Add(n); n = n.GetParent() as Node3D; if (n == root) break; } }
            foreach (var tp in trackPaths) if (root.GetNodeOrNull(tp) is Node3D j) AddUp(j);
            // twins too, so a clip that moves only the right arm still has a left arm to write to
            foreach (var j in nodes.ToList()) if (j.GetParent()?.FindChild(MirrorName(j.Name), false, false) is Node3D tw) AddUp(tw);
            foreach (var j in nodes.ToList())
                if (MirrorName(j.Name) != j.Name && root.FindChild(MirrorName(j.Name), true, false) is Node3D tw2) AddUp(tw2);
            // parents first
            nodes = nodes.OrderBy(n => root.GetPathTo(n).GetNameCount()).ToList();
            return new Rig
            {
                Names = nodes.Select(n => n.Name.ToString()).ToArray(),
                Parent = nodes.Select(n => nodes.IndexOf(n.GetParent() as Node3D)).ToArray(),
                RestQ = nodes.Select(n => n.Quaternion).ToArray(),
                RestP = nodes.Select(n => n.Position).ToArray(),
                Paths = nodes.Select(n => root.GetPathTo(n).ToString()).ToArray(),
            };
        }

        public int ByName(string name) => System.Array.IndexOf(Names, name);
    }

    /// <summary>The rig a player model's clips drive: its Skeleton3D, else its joints.</summary>
    public static Rig RigFor(AnimationPlayer ap, Skeleton3D skel, Animation sample)
    {
        if (skel != null && skel.GetBoneCount() > 0)
        {
            string prefix = null;
            for (int t = 0; t < sample.GetTrackCount() && prefix == null; t++) { var p = sample.TrackGetPath(t).ToString(); int c = p.LastIndexOf(':'); if (c >= 0) prefix = p[..(c + 1)]; }
            if (prefix != null) return Rig.Of(skel, prefix);
        }
        var root = ap.GetNode(ap.RootNode);
        var paths = new List<string>();
        foreach (var name in ap.GetAnimationList())
        {
            var a = ap.GetAnimation(name);
            for (int t = 0; t < a.GetTrackCount(); t++) if (a.TrackGetType(t) is Animation.TrackType.Rotation3D or Animation.TrackType.Position3D or Animation.TrackType.Scale3D) paths.Add(a.TrackGetPath(t).ToString());
        }
        return Rig.Of(root, paths.Distinct());
    }

    /// <summary>Add &lt;clip&gt;_L for every PL_ clip on this player model that has none. Returns how many it added.</summary>
    public static int CoverLeft(AnimationPlayer ap, Skeleton3D skel)
    {
        if (ap == null) return 0;
        int added = 0;
        Rig rig = null;
        foreach (var libName in ap.GetAnimationLibraryList())
        {
            var lib = ap.GetAnimationLibrary(libName);
            foreach (var name in lib.GetAnimationList().Select(s => s.ToString()).Where(s => s.StartsWith("PL_") && !s.EndsWith("_L") && !s.EndsWith("_R")).ToList())
            {
                string left = name + "_L";
                if (lib.HasAnimation(left)) continue;
                rig ??= RigFor(ap, skel, lib.GetAnimation(name));
                var m = Mirror(lib.GetAnimation(name), rig);
                if (m == null) continue;
                lib.AddAnimation(left, m);
                added++; Built++;
                if (!CombatAnim.Clips.ContainsKey(left) && CombatAnim.Clips.TryGetValue(name, out var c))
                    CombatAnim.Clips[left] = c with { Name = left };
            }
        }
        return added;
    }

    /// <summary>The mirrored twin of a clip on a rig.</summary>
    public static Animation Mirror(Animation src, Rig rig)
    {
        if (src == null || rig == null || rig.Count == 0) return null;
        int n = rig.Count;
        var mirror = new int[n];
        for (int i = 0; i < n; i++) { int j = rig.ByName(MirrorName(rig.Names[i])); mirror[i] = j >= 0 ? j : i; }
        var parent = rig.Parent;
        var restQ = rig.RestQ;
        var restG = new Quaternion[n];
        for (int i = 0; i < n; i++) restG[i] = Global(i, restQ, parent, restG);
        var corr = new Quaternion[n];
        for (int i = 0; i < n; i++) corr[i] = (M(restG[i]).Inverse() * restG[mirror[i]]).Normalized();

        var dst = new Animation { Length = src.Length, LoopMode = src.LoopMode, Step = src.Step };
        var rotTrack = new Dictionary<int, int>(); var posTrack = new Dictionary<int, int>(); var sclTrack = new Dictionary<int, int>();
        var times = new SortedSet<double>();
        for (int t = 0; t < src.GetTrackCount(); t++)
        {
            var type = src.TrackGetType(t);
            int bone = rig.Find(src.TrackGetPath(t).ToString());
            if (bone < 0 || type is not (Animation.TrackType.Rotation3D or Animation.TrackType.Position3D or Animation.TrackType.Scale3D))
            { src.CopyTrack(t, dst); continue; }   // events and anything not on a joint stay as they are
            if (type == Animation.TrackType.Rotation3D) rotTrack[bone] = t;
            else if (type == Animation.TrackType.Position3D) posTrack[bone] = t;
            else sclTrack[bone] = t;
            for (int k = 0; k < src.TrackGetKeyCount(t); k++) times.Add(src.TrackGetKeyTime(t, k));
        }
        if (rotTrack.Count + posTrack.Count == 0) return null;
        times.Add(0.0); times.Add(src.Length);

        var outRot = new Dictionary<int, int>();
        foreach (var i in rotTrack.Keys.Concat(rotTrack.Keys.Select(i => mirror[i])).Distinct())
        {
            int t = dst.AddTrack(Animation.TrackType.Rotation3D);
            dst.TrackSetPath(t, rig.Paths[i]);
            outRot[i] = t;
        }
        var q = new Quaternion[n]; var g = new Quaternion[n]; var gm = new Quaternion[n];
        foreach (var time in times)
        {
            for (int i = 0; i < n; i++) q[i] = rotTrack.TryGetValue(i, out var t) ? src.RotationTrackInterpolate(t, time) : restQ[i];
            for (int i = 0; i < n; i++) g[i] = Global(i, q, parent, g, true);
            for (int i = 0; i < n; i++) gm[mirror[i]] = (M(g[i]) * corr[i]).Normalized();
            foreach (var (j, t) in outRot)
            {
                var pg = parent[j] >= 0 ? gm[parent[j]] : Quaternion.Identity;
                dst.RotationTrackInsertKey(t, time, (pg.Inverse() * gm[j]).Normalized());
            }
        }
        // positions (the hips' travel): into model space at that moment, across, and into the twin's parent space
        foreach (var (i, s) in posTrack)
        {
            int t = dst.AddTrack(Animation.TrackType.Position3D);
            dst.TrackSetPath(t, rig.Paths[mirror[i]]);
            for (int k = 0; k < src.TrackGetKeyCount(s); k++)
            {
                double time = src.TrackGetKeyTime(s, k);
                for (int b = 0; b < n; b++) q[b] = rotTrack.TryGetValue(b, out var rt) ? src.RotationTrackInterpolate(rt, time) : restQ[b];
                for (int b = 0; b < n; b++) g[b] = Global(b, q, parent, g, true);
                for (int b = 0; b < n; b++) gm[mirror[b]] = (M(g[b]) * corr[b]).Normalized();
                var v = (Vector3)src.TrackGetKeyValue(s, k);
                var pi = parent[i] >= 0 ? g[parent[i]] : Quaternion.Identity;
                var pm = parent[mirror[i]] >= 0 ? gm[parent[mirror[i]]] : Quaternion.Identity;
                dst.PositionTrackInsertKey(t, time, pm.Inverse() * M(pi * v));
            }
        }
        foreach (var (i, s) in sclTrack)
        {
            int t = dst.AddTrack(Animation.TrackType.Scale3D);
            dst.TrackSetPath(t, rig.Paths[mirror[i]]);
            for (int k = 0; k < src.TrackGetKeyCount(s); k++) dst.ScaleTrackInsertKey(t, src.TrackGetKeyTime(s, k), (Vector3)src.TrackGetKeyValue(s, k));
        }
        return dst;
    }

    static Quaternion Global(int i, Quaternion[] local, int[] parent, Quaternion[] done, bool ordered = false)
    {
        if (parent[i] < 0) return local[i];
        var p = ordered && parent[i] < i ? done[parent[i]] : Global(parent[i], local, parent, done);
        return (p * local[i]).Normalized();
    }

    /// <summary>Tests: model-space position of a joint at a time in a clip (rest positions where the clip has none).</summary>
    public static Vector3 BoneAt(Animation a, Rig rig, string bone, double time) => BoneXf(a, rig, bone, time).Origin;

    /// <summary>The bone's model-space transform at a time (rest pose where the clip has no track).</summary>
    public static Transform3D BoneXf(Animation a, Rig rig, string bone, double time)
    {
        var rot = new Dictionary<int, int>(); var pos = new Dictionary<int, int>();
        for (int t = 0; t < a.GetTrackCount(); t++)
        {
            int b = rig.Find(a.TrackGetPath(t).ToString()); if (b < 0) continue;
            if (a.TrackGetType(t) == Animation.TrackType.Rotation3D) rot[b] = t;
            if (a.TrackGetType(t) == Animation.TrackType.Position3D) pos[b] = t;
        }
        var chain = new List<int>();
        for (int i = rig.ByName(bone); i >= 0; i = rig.Parent[i]) chain.Insert(0, i);
        var xf = Transform3D.Identity;
        foreach (var i in chain)
        {
            var o = pos.TryGetValue(i, out var pt) ? a.PositionTrackInterpolate(pt, time) : rig.RestP[i];
            var qq = rot.TryGetValue(i, out var rt) ? a.RotationTrackInterpolate(rt, time) : rig.RestQ[i];
            xf = xf * new Transform3D(new Basis(qq), o);
        }
        return xf;
    }
}
