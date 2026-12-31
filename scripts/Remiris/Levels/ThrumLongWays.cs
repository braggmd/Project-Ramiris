using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Art;
using Remiris.Shared;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/31: the ways of whoever gives Ironroot's doors nothing. Each has one rule of its own.
///   The loop (first door): roots hang shut across it. A Thrum ring parts them for a while, and every hunter near hears it; whoever
///     waits sees them part by themselves each time the trees stir, and makes no sound.
///   The climb (second door): round one great tree, over the wood and down round another. Boughs are missing, and lie down the same way.
///   The longest way (third door): two hunters keep together. The last roots are deaf and part for a ring only, so the pair is
///     met there or called off first: a hollow stump rings for a knock (Use) or any cast.
/// All numbers PROTOTYPE.</summary>
public partial class ThrumKit
{
    public const float HushOpen = 8f, StirOpen = 5f, HushReach = 9f, RingLoud = 46f, LaneHalf = 6.6f, StumpLoud = 46f, StumpReach = 18f, StumpRest = 4f, TreeR = 9f, ClimbTop = 27f, WayHalf = 2f;   // PROTOTYPE: seconds, seconds, metres
    public const int TreeTurns = 9;   // half turns round each great tree
    /// <summary>The middle of each way, x and z in the level's frame.</summary>
    static readonly Vector2[] LoopLine = Pts(-42, 213.3f, -70, 213, -96, 206, -108, 186, -96, 164, -78, 148, -76, 124, -94, 108, -118, 110, -130, 130, -128, 156, -134, 182, -154, 196, -176, 186, -180, 162, -172, 138, -182, 114, -206, 106, -228, 120, -230, 146, -222, 172, -228, 200, -222, 226, -200, 238, -172, 232, -146, 226, -118, 234, -94, 232, -70, 227, -42, 226.7f);
    static readonly Vector2[] FarLine = Pts(48, 443, 78, 442, 104, 432, 112, 410, 100, 390, 84, 372, 82, 348, 98, 332, 122, 334, 134, 354, 134, 380, 142, 404, 162, 414, 182, 402, 184, 376, 174, 352, 176, 326, 196, 312, 220, 320, 228, 344, 222, 370, 226, 396, 246, 412, 260, 432, 254, 456, 232, 466, 206, 462, 180, 452, 156, 456, 142, 474, 146, 498, 166, 510, 190, 506, 214, 502, 234, 514, 236, 538, 218, 554, 192, 552, 166, 548, 140, 556, 116, 548, 106, 526, 112, 502, 108, 478, 92, 462, 74, 457.6f, 48, 457);
    public static readonly Vector2 TreeUp = new(33f, 350f), TreeDown = new(33f, 410f);

    /// <summary>Roots across a way, or a bough that lies down over a gap: open for a ring near it, or by itself when the trees stir.</summary>
    public sealed class Hush { public string Id = ""; public Vector3 At; public float Yaw, Left; public bool Deaf, Bough, Open; public StaticBody3D Body; public Node3D Look; public float Shown; }
    public readonly List<Hush> Hushes = new();
    public sealed class Stump { public Vector3 At; public float Rest; public int Rung; public Node3D Look; }
    public readonly List<Stump> Stumps = new();
    /// <summary>Tests: everything stands open.</summary>
    public bool HushAll;
    IReadOnlyList<EnemyAI> _pair; bool _hushTold, _deafTold, _huntersSet;
    public IReadOnlyList<Vector2> LoopWay { get; private set; } public IReadOnlyList<Vector2> FarWay { get; private set; }

    static Vector2[] Smooth(Vector2[] p, float step = 5f)
    {
        var o = new List<Vector2>();
        for (int i = 0; i + 1 < p.Length; i++) { int n = Mathf.Max(1, Mathf.RoundToInt(p[i].DistanceTo(p[i + 1]) / step)); for (int k = 0; k < n; k++) o.Add(p[i].CubicInterpolate(p[i + 1], p[Mathf.Max(0, i - 1)], p[Mathf.Min(p.Length - 1, i + 2)], k / (float)n)); }
        o.Add(p[^1]); return o.ToArray();
    }
    static Vector2[] Beside(Vector2[] p, float off) => Enumerable.Range(0, p.Length).Select(i => { var w = (p[Mathf.Min(i + 1, p.Length - 1)] - p[Mathf.Max(i - 1, 0)]).Normalized(); return p[i] + new Vector2(w.Y, -w.X) * off; }).ToArray();
    /// <summary>A place along a way (0 = its mouth, 1 = its end) and the way it runs there.</summary>
    public static (Vector2 At, Vector2 Dir) On(IReadOnlyList<Vector2> way, float t) { float len = GroundLook.Length(way), s = len * t; var a = GroundLook.Along(way, s); return (a, (GroundLook.Along(way, Mathf.Min(len, s + 1f)) - GroundLook.Along(way, Mathf.Max(0f, s - 1f))).Normalized()); }

    /// <summary>The two winding ways: an outer side that belongs to the wood's own edge, and an inner one that comes back to the door's wall.</summary>
    void BuildLanes(out Vector2[] west, out Vector2[] east)
    {
        var loop = Smooth(LoopLine); var far = Smooth(FarLine); LoopWay = loop; FarWay = far;
        // the loop leaves toward -x: its outer side starts at the lower z; the far way leaves toward +x and does the same
        Vector2[] Side(Vector2[] w, bool outer) { var a = Beside(w, LaneHalf + FenceThick * 0.5f); var b = Beside(w, -LaneHalf - FenceThick * 0.5f); return (a[0].Y < b[0].Y) == outer ? a : b; }
        west = Side(loop, true); east = Side(far, true);
        Wall("LoopIn", Side(loop, false).Prepend(new Vector2(-34f, 220f)).Append(new Vector2(-34f, 220f)).ToArray()); Wall("FarIn", Side(far, false).Prepend(new Vector2(40f, 450f)).Append(new Vector2(40f, 450f)).ToArray());
        foreach (var (id, w, t, deaf) in new[] { ("loop1", loop, 0.2f, false), ("loop2", loop, 0.47f, false), ("loop3", loop, 0.76f, false), ("far1", far, 0.16f, false), ("far2", far, 0.42f, false), ("far3", far, 0.84f, true) })
        {
            var (at, dir) = On(w, t); var yaw = Mathf.Atan2(dir.X, dir.Y);
            foreach (float s in new[] { -1f, 1f }) { var o = new Vector2(dir.Y, -dir.X) * s; Wall($"{id}{(s < 0f ? "L" : "R")}", new[] { at + o * (LaneHalf + 0.6f), at + o * 2.6f }, 2.2f); }
            var body = Stop("hush_" + id, new Vector3(at.X, FenceHigh * 0.5f, at.Y), new Vector3(5.4f, FenceHigh, 1.6f), yaw);
            Hush1(new Hush { Id = id, At = new Vector3(at.X, 0f, at.Y), Yaw = yaw, Deaf = deaf, Body = body });
        }
        foreach (float t in new[] { 0.62f, 0.73f, 0.829f })
        {
            var (at, dir) = On(far, t); var p = new Vector3(at.X + dir.Y * 4.4f, 0f, at.Y - dir.X * 4.4f); var s = new Stump { At = p }; Stumps.Add(s);
            var b = new StaticBody3D { Name = $"Stump{Stumps.Count}", Position = p + Vector3.Up * 0.8f }; b.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.8f, Height = 1.6f } }); GroundRoot().AddChild(b);
            Add($"stump_{Stumps.Count}", "stump", Level.ToGlobal(p), 2.6f, (_, _) => RingStump(s));
        }
    }
    void Hush1(Hush h) { Hushes.Add(h); Add("hush_" + h.Id, h.Bough ? "bough" : "hush", Level.ToGlobal(h.At), HushReach, (pol, _) => { if (pol == Polarity.Resonant) Part(h); }); }
    /// <summary>A ring parts it, and the bell that hangs in it tells every hunter near.</summary>
    void Part(Hush h) { if (h.Left <= 0f && !h.Bough) WorldNoise.Emit(GetTree(), Level.ToGlobal(h.At), RingLoud, "bell"); h.Left = HushOpen; }

    /// <summary>A knock or any cast sets it ringing: hunters within hearing go there.</summary>
    public void RingStump(Stump s)
    {
        if (s.Rest > 0f) return;
        s.Rest = StumpRest; s.Rung++; WorldNoise.Emit(GetTree(), Level.ToGlobal(s.At), StumpLoud, "bell"); foreach (var h in Hushes) if (h.At.DistanceTo(s.At) < StumpReach) h.Left = HushOpen;   // it rings loud enough for the roots too: nobody out of crystal is shut in
        if (s.Look != null) { var tw = CreateTween(); tw.TweenProperty(s.Look, "rotation:z", 0.09f, 0.07f); tw.TweenProperty(s.Look, "rotation:z", -0.06f, 0.1f); tw.TweenProperty(s.Look, "rotation:z", 0f, 0.3f); }
        if (s.Rung == 1 && Stumps.Sum(x => x.Rung) == 1) Say("The hollow stump rings, long and low. Something will come to see.");
    }

    // ---------------------------------------------------------------- the climb
    /// <summary>Round the first tree, over the wood, round the second. Gaps are left out and bridged by boughs.</summary>
    static List<Vector3[]> ClimbParts(out List<(Vector3 A, Vector3 B)> gaps)
    {
        float up = Mathf.Pi * TreeTurns; var all = new List<Vector3> { new(TreeUp.X - TreeR, -0.12f, TreeUp.Y + 7f), new(TreeUp.X - TreeR, 0.1f, TreeUp.Y + 4f) }; int n = TreeTurns * 8;
        for (int i = 0; i <= n; i++) { float a = -up + up * i / n; all.Add(new(TreeUp.X + Mathf.Cos(a) * TreeR, 0.5f + (ClimbTop - 0.5f) * i / n, TreeUp.Y + Mathf.Sin(a) * TreeR)); }
        int top = all.Count; for (float z = TreeUp.Y + 6f; z < TreeDown.Y - 1f; z += 3.6f) all.Add(new(TreeUp.X + TreeR, ClimbTop, z));
        int down = all.Count; for (int i = 0; i <= n; i++) { float a = up * i / n; all.Add(new(TreeDown.X + Mathf.Cos(a) * TreeR, ClimbTop - (ClimbTop - 0.5f) * i / n, TreeDown.Y + Mathf.Sin(a) * TreeR)); }
        all.Add(new(TreeDown.X - TreeR, 0.1f, TreeDown.Y - 4f)); all.Add(new(TreeDown.X - TreeR, -0.12f, TreeDown.Y - 7f));
        var cut = new[] { 2 + n * 4 / 9, 2 + n * 7 / 9, top + 3, top + 9, down + n / 3 }; gaps = cut.Select(c => (all[c], all[c + 2])).ToList();
        var parts = new List<Vector3[]>(); int from = 0; foreach (int c in cut) { parts.Add(all.Skip(from).Take(c - from + 1).ToArray()); from = c + 2; } parts.Add(all.Skip(from).ToArray()); return parts;
    }
    public Vector3 ClimbFoot => new(TreeUp.X - TreeR, 0f, TreeUp.Y + 7.6f); public Vector3 ClimbEnd => new(TreeDown.X - TreeR, 0f, TreeDown.Y - 7.6f);
    readonly List<List<Vector3>> _climb = new(); public IEnumerable<Vector3> ClimbWay => _climb.SelectMany(x => x);

    void BuildClimb()
    {
        var parts = ClimbParts(out var gaps); int no = 0; foreach (var p in parts) _climb.Add(Ribbon($"Canopy{no++}", p, WayHalf, 0.6f));
        foreach (var c in new[] { TreeUp, TreeDown }) { var b = new StaticBody3D { Name = "GreatTrunk", Position = new Vector3(c.X, 19f, c.Y) }; b.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = TreeR - WayHalf - 0.3f, Height = 40f } }); GroundRoot().AddChild(b); }
        no = 0; foreach (var (a, b) in gaps)
        {   // a level-ended plank as wide as the way, a hair into it at both ends
            var dir = (b - a).Normalized(); var way = Ribbon($"Bough{++no}", new[] { a - dir * 0.05f, a.Lerp(b, 0.5f), b + dir * 0.05f }, WayHalf * 0.8f, 0.5f);
            var body = OpenPlace.GetNode<StaticBody3D>($"Way_Bough{no}"); var h = new Hush { Id = $"bough{no}", At = a.Lerp(b, 0.5f), Yaw = Mathf.Atan2(dir.X, dir.Z), Bough = true, Body = body }; Hush1(h);
            if (!Drawn) continue;
            // drawn from its foot, so that it swings up from there and hangs beside the trunk while the gap stands open
            h.Look = new Node3D { Name = $"Bough{no}", Position = a, Rotation = new Vector3(0f, h.Yaw, 0f) }; GroundRoot().AddChild(h.Look); var m = new Mason(1880 + no);
            GroundLook.Bough(m, WayHalf * 0.8f, a.DistanceTo(b)); Lay(m, "Look", h.Look); h.Shown = 1f;
        }
    }

    void LanesTick(float d)
    {
        bool stir = _trees.Count > 0 && _shift < StirOpen && Rotation > 0;
        foreach (var h in Hushes)
        {
            if (h.Left > 0f) h.Left -= d;
            bool open = HushAll || h.Left > 0f || stir && !h.Deaf; var at = Level.ToGlobal(h.At);
            if (!open && h.Open && ((PlayerAt - at) with { Y = 0f }).Length() < (h.Bough ? 5.4f : 2.6f) && Mathf.Abs(PlayerAt.Y - at.Y) < 6f) open = true;   // never on a body, never from under one
            if (open != h.Open) { h.Open = open; if (h.Body.GetChild(0) is CollisionShape3D c) c.SetDeferred(CollisionShape3D.PropertyName.Disabled, h.Bough ? !open : open); }
            if (h.Look != null)
            {
                h.Shown = Mathf.MoveToward(h.Shown, open ? 0f : 1f, d * 2.5f);
                if (h.Bough) h.Look.Rotation = new Vector3(-1.35f * h.Shown, h.Yaw, 0f); else { h.Look.Scale = new Vector3(1f, Mathf.Max(0.02f, 1f - 0.82f * (1f - h.Shown)), 1f); h.Look.Position = h.At + Vector3.Up * 5.4f * 0.82f * (1f - h.Shown); }
            }
            if (!h.Open && Near(at, 7f))
            {
                if (h.Deaf && !_deafTold) { _deafTold = true; Say("These roots don't stir when the others do. Only a ring will part them. A knock on the hollow stump would do it, and carry far."); }
                else if (!h.Deaf && !_hushTold) { _hushTold = true; Say(h.Bough ? "A bough hangs where the way should be. A ring brings it down. So does waiting, when the trees stir." : "Roots, grown shut. A ring would part them, and be heard. They part by themselves when the trees stir."); }
            }
        }
        foreach (var s in Stumps) { if (s.Rest > 0f) s.Rest -= d; else if (UsePressed && Near(Level.ToGlobal(s.At), 2.4f)) RingStump(s); }
        if (_pair is { Count: > 1 } && IsInstanceValid(_pair[0]) && IsInstanceValid(_pair[1]))
        {   // they keep together: whoever is ahead on the beat goes slower
            int lead = _pair[0].LoopAt.CompareTo(_pair[1].LoopAt); if (lead == 0) { var to = _pair[0].Loop[_pair[0].LoopAt]; lead = _pair[1].GlobalPosition.DistanceTo(to).CompareTo(_pair[0].GlobalPosition.DistanceTo(to)); }
            bool apart = _pair[0].GlobalPosition.DistanceTo(_pair[1].GlobalPosition) > 3.2f; _pair[0].BeatPace = apart && lead > 0 ? 0.35f : 1f; _pair[1].BeatPace = apart && lead < 0 ? 0.35f : 1f;
        }
        if (!_huntersSet && Level.SpawnFoes && P != null && Level.FoesByRoom.TryGetValue("thrum_r3", out var first) && Level.FoesByRoom.TryGetValue("thrum_r6", out var pair)) { _huntersSet = true; SetHunters(first, pair); }
    }
    /// <summary>Their beats, along the ways: one alone behind the first roots, one behind the second, the pair before the deaf ones.</summary>
    void SetHunters(IReadOnlyList<EnemyAI> first, IReadOnlyList<EnemyAI> pair)
    {
        void Beat(EnemyAI e, IReadOnlyList<Vector2> way, float a, float b, float off)
        {
            var pts = Enumerable.Range(0, 5).Select(i => On(way, Mathf.Lerp(a, b, i / 4f))).Select(o => Level.ToGlobal(new Vector3(o.At.X + o.Dir.Y * off, 0.05f, o.At.Y - o.Dir.X * off))).ToList(); pts.AddRange(Enumerable.Reverse(pts).Skip(1).SkipLast(1).ToList());
            e.GlobalPosition = pts[0]; e.StandWatch(e.Target, pts, 0f);
        }
        if (first.Count > 0) Beat(first[0], LoopWay, 0.235f, 0.33f, 0f); if (first.Count > 1) Beat(first[1], LoopWay, 0.51f, 0.62f, 0f);
        for (int i = 0; i < pair.Count; i++) Beat(pair[i], FarWay, 0.815f, 0.72f, i == 0 ? -0.9f : 0.9f); _pair = pair;
    }

    void DrawLanes()
    {
        int no = 0; foreach (var h in Hushes.Where(h => !h.Bough))
        {
            var side = new Mason(1900 + no); side.Frame(h.At, h.Yaw, () => { GroundLook.WoodArch(side, 5f, 5f); GroundLook.Bell(side, new Vector3(1.9f, 4.3f, -1.5f), 0.3f, 1f); }); Lay(side, "HushArch" + h.Id, null, 160f);
            h.Look = new Node3D { Name = "Hush_" + h.Id, Position = h.At, Rotation = new Vector3(0f, h.Yaw, 0f) }; GroundRoot().AddChild(h.Look); var m = new Mason(1920 + no++); GroundLook.RootCurtain(m, 5.4f, 5.4f); if (h.Deaf) GroundLook.RootCurtain(m, 5.2f, 5.2f); Lay(m, "Look", h.Look, 160f); h.Shown = 1f;
        }
        foreach (var s in Stumps) { s.Look = new Node3D { Name = "StumpLook", Position = s.At }; GroundRoot().AddChild(s.Look); var m = new Mason(1940 + no++); GroundLook.HollowStump(m); Lay(m, "Look", s.Look, 140f); }
        foreach (var (c, i) in new[] { (TreeUp, 0), (TreeDown, 1) }) { var m = new Mason(1950 + i); GroundLook.Trunk(m, new Vector3(c.X, 0f, c.Y), (TreeR - WayHalf) / 1.25f, 62f, new Vector3(1.5f, 0f, i == 0 ? -2f : 2f)); Lay(m, "ClimbTree" + i, null, 500f); }
        foreach (var (way, seed) in new[] { (LoopWay, 2100), (FarWay, 2200) })
        {   // what grows along the feet of the trees, and what has fallen across
            float len = GroundLook.Length(way); int n = Mathf.RoundToInt(len / 55f);
            for (int i = 0; i < n; i++)
            {
                var m = new Mason(seed + i);
                for (float s = len * i / n + 1f; s < len * (i + 1) / n; s += m.R(0.6f, 1.5f))
                {
                    var (at, dir) = On(way, s / len); float side = m.Chance(0.5f) ? 1f : -1f, off = LaneHalf - m.R(0.4f, 3f) * m.R(0.4f, 1f); var p = new Vector3(at.X + dir.Y * side * off, 0f, at.Y - dir.X * side * off);
                    if (Stumps.Any(q => q.At.DistanceTo(p) < 2f)) continue; GroundLook.Undergrowth(m, p, Mathf.Atan2(dir.X, dir.Y));
                }
                Lay(m, $"Under{seed}_{i}", null, 90f);
            }
        }
        no = 0; foreach (var w in _climb)
        {   // in lengths, each held up from the trunk by a branch now and then
            for (int f = 0; f < w.Count - 1; f += 34)
            {
                int to = Mathf.Min(w.Count - 1, f + 34); var m = new Mason(1960 + no); GroundLook.LogWay(m, w, WayHalf, f, to);
                for (int q = f + 4; q < to; q += 8) { var p = w[q]; if (p.Y < 1.5f) continue; var c = p.Z < 380f ? TreeUp : TreeDown; var o = new Vector3(c.X, 0f, c.Y); var v = (p - o) with { Y = 0f }; if (v.Length() < TreeR + 3f) WarrenLook.RootLimb(m, new[] { o + v * 0.55f + Vector3.Up * (p.Y - 3.4f), o + v * 0.86f + Vector3.Up * (p.Y - 2.6f), p + v.Normalized() * 0.6f + Vector3.Down * 1.6f }, 0.8f, 0.42f, GroundLook.Iron, 7, 3); }
                Lay(m, $"Canopy_{no++}", null, 220f);
            }
        }
    }

    // ---------------------------------------------------------------- the small things that stood as plain blocks
    static Material _litter; static Material LeafLitter => _litter ??= Mason.Wall(new Color("#5B4A30"), Pat.Earth);
    bool _bellsDrawn;
    void DrawBlocks()
    {
        int no = 0;
        foreach (var (id, b) in Level.Chemistry.Blocks)
        {
            if (b.GetParent() is not CsgBox3D box) continue; var m = new Mason(1990 + no++);
            if (id.StartsWith("t1_blister")) GroundLook.SapGlass(m, box.Size); else if (id == "t4_shrine") GroundLook.SplitStone(m, box.Size, GroundLook.GreyStone, true); else if (id.StartsWith("tk_stone")) GroundLook.SplitStone(m, box.Size, GroundLook.GreyStone); else continue;
            NotDrawn(box); Lay(m, "Look", box, 160f);
        }
    }
    /// <summary>The Bellwright's three bells: the block still leans and is struck, the bell on it is what is seen. Their limbs reach out from the great tree.</summary>
    void SmallLooks()
    {
        if (_bellsDrawn || !Drawn || Level.Chemistry is not { Blocks.Count: > 0 } || Level.Arena is not { } arena || arena.Bells.Count == 0) return; _bellsDrawn = true; DrawBlocks();
        foreach (var (id, mark) in Level.Markers) if (id.StartsWith("tk_bells") || id.StartsWith("t1_tree")) foreach (var c in mark.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>()) NotDrawn(c);
        foreach (var su in Level.FindChildren("Plate", "MeshInstance3D", true, false).OfType<MeshInstance3D>()) if (su.GetParent() is Remiris.World.ElementSurface { Kind: Remiris.World.Surface.Brush }) su.MaterialOverride = LeafLitter;
        // the stones a player touches: the trial's, the step's, and each site's reset
        int no = 0; foreach (var c in Level.FindChildren("*", "CSGShape3D", true, false).OfType<CsgShape3D>())
            if ((c.Name == "TrialStone" || c.Name == "StepStone" || (c.GetParent().Name.ToString().StartsWith("Obj_reset_") && c.Name == "Shape")) && c.IsVisibleInTree())
            { var m = new Mason(2030 + no++); WarrenLook.OathStone(m); NotDrawn(c); Lay(m, "Look", null, 120f).Position = Level.ToLocal(c.GlobalPosition) with { Y = 0f }; }
        { var m = new Mason(2020); GroundLook.RingingTree(m); Lay(m, "RingingTree", null, 320f).Position = Level.ToLocal(ObjAt("t1_tree")); }
        var limbs = new Mason(2010); var tree = Level.Geometry?.GetNodeOrNull<Node3D>("Landmark") is { } lm ? Level.ToLocal(lm.GlobalPosition) with { Y = 0f } : new Vector3(0f, 0f, 580f);
        for (int i = 0; i < arena.Bells.Count; i++)
        {
            var b = arena.Bells[i]; var at = Level.ToLocal(b.GlobalPosition); var m = new Mason(2000 + i); GroundLook.Bell(m, Vector3.Zero, 0.78f); NotDrawn(b); Lay(m, "Look", b, 220f);
            var top = at + Vector3.Up * 6.5f; var side = new Vector3((i - 1) * 5f, 0f, 0f); WarrenLook.RootFall(limbs, top, at + Vector3.Up * 0.95f, 0.1f);
            WarrenLook.RootLimb(limbs, new[] { tree.Lerp(at with { Y = 0f }, 0.16f) + Vector3.Up * 22f, tree.Lerp(at with { Y = 0f }, 0.5f) + Vector3.Up * 21f + side, tree.Lerp(at with { Y = 0f }, 0.85f) + Vector3.Up * (top.Y + 2.5f) + side * 0.4f, top + Vector3.Up * 0.1f }, 1.5f, 0.3f, GroundLook.Iron, 9, 4);
        }
        Lay(limbs, "BellLimbs", null, 260f);
    }
}
