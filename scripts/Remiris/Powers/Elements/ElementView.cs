using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;

namespace Remiris.World;

/// <summary>v9 world chemistry: draws the ground layer and owns the walkable ice. Placeholder look in the
/// toon palette: flame cards on burning cells with a few lights, black ash, white ice plates (solid underfoot over
/// water), steam puffs, sparks on live water and metal, a dark sheen on wet ground, and grass tufts that brown and burn.
/// Static layers rebuild only when the grid says something changed; the live layers redraw each grid tick.</summary>
public partial class ElementView : Node3D
{
    // ------------------------------------------------------------------ fire light budget (v9 co-op split-screen polish, co-op 0016's API)
    // The lights themselves live in Vfx/VfxDirector now; these settings drive its fire pick.
    /// <summary>Who the fire lights are for: solo/shared, the player(s) on the one view; split, each player. Null = nearest
    /// the camera. Set by the co-op session.</summary>
    public static System.Func<IReadOnlyList<Vector3>> LightAnchors;
    /// <summary>Fire lights in all: the VFX spec's 6 per view; two views share 8 (4 nearest each player).</summary>
    public static int LightCap = 6;
    /// <summary>Particle amount ratio (VFX spec: 0.6 while split); VfxDirector.AmountRatio follows it.</summary>
    public static float ParticleRatio = 1f;
    /// <summary>Fire lights lit last frame (the director's count).</summary>
    public int LitFires => Remiris.Vfx.VfxDirector.Instance?.FireLightsOn ?? 0;

    public static List<Vector3> PickLights(List<Vector3> fires)
    {
        int cap = Mathf.Clamp(LightCap, 0, 8);
        var anchors = LightAnchors?.Invoke();
        if (anchors == null || anchors.Count == 0) return fires.Count <= cap ? fires : fires.GetRange(0, cap);
        var pick = new List<Vector3>();
        if (anchors.Count == 1) pick.AddRange(fires.OrderBy(f => f.DistanceSquaredTo(anchors[0])).Take(cap));
        else
        {
            int each = cap / anchors.Count;
            foreach (var a in anchors)
                foreach (var f in fires.OrderBy(f => f.DistanceSquaredTo(a)).Take(each))
                    if (!pick.Contains(f)) pick.Add(f);
            foreach (var f in fires.OrderBy(f => anchors.Min(a => f.DistanceSquaredTo(a))))
            { if (pick.Count >= cap) break; if (!pick.Contains(f)) pick.Add(f); }
        }
        return pick;
    }
    public static ElementView Instance { get; private set; }
    MultiMeshInstance3D _tufts, _ash, _ice, _mud, _flames, _steam, _sparks, _wet, _smoke;
    readonly List<RigidBody3D> _debris = new();
    readonly List<float> _debrisAge = new();
    float _t, _redraw;
    int _flashN;
    static readonly Vector3 IceCell = new(1f, 0.3f, 1f);

    public override void _EnterTree() => Instance = this;
    public override void _ExitTree() { if (Instance == this) Instance = null; }

    static GradientTexture2D _soft;
    /// <summary>A soft round blob (white middle, clear edge) for flames and steam.</summary>
    static GradientTexture2D Soft => _soft ??= new GradientTexture2D
    {
        Width = 64, Height = 64, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.62f), FillTo = new Vector2(0.5f, 0.02f),
        Gradient = new Gradient { Offsets = new[] { 0f, 0.45f, 1f }, Colors = new[] { new Color(1, 1, 1, 1), new Color(1, 1, 1, 0.75f), new Color(1, 1, 1, 0) } },
    };

    static StandardMaterial3D Mat(Color c, bool unshaded = false, bool billboard = false, float emission = 0f, bool soft = false)
    {
        var m = new StandardMaterial3D { VertexColorUseAsAlbedo = true, AlbedoColor = Colors.White, Roughness = 0.9f };
        if (soft) { m.AlbedoTexture = Soft; m.Transparency = BaseMaterial3D.TransparencyEnum.Alpha; m.DepthDrawMode = BaseMaterial3D.DepthDrawModeEnum.Disabled; }
        if (c.A < 1f) m.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        if (unshaded) m.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
        if (billboard) { m.BillboardMode = BaseMaterial3D.BillboardModeEnum.FixedY; m.CullMode = BaseMaterial3D.CullModeEnum.Disabled; }
        if (emission > 0f) { m.EmissionEnabled = true; m.Emission = c; m.EmissionEnergyMultiplier = emission; }
        return m;
    }

    MultiMeshInstance3D Layer(string name, Mesh mesh, Color c, bool unshaded = false, bool billboard = false, float emission = 0f, bool soft = false)
    {
        mesh.SurfaceSetMaterial(0, Mat(c, unshaded, billboard, emission, soft));
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh };
        var mi = new MultiMeshInstance3D { Name = name, Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(mi);
        return mi;
    }

    /// <summary>12/30: a tuft of nine thin leaning blades (0.42 m, its middle at the origin), where it was a small prism.</summary>
    static ArrayMesh Tussock()
    {
        var v = new System.Collections.Generic.List<Vector3>(); var n = new System.Collections.Generic.List<Vector3>();
        for (int i = 0; i < 9; i++)
        {
            float a = i * 2.4f, r = 0.02f + 0.013f * i, lean = 0.05f + 0.022f * i, h = 0.44f - 0.02f * i;
            Vector3 way = new(Mathf.Sin(a), 0f, Mathf.Cos(a)), side = new(way.Z * 0.02f, 0f, -way.X * 0.02f), foot = way * r + Vector3.Down * 0.21f, tip = way * (r + lean) + Vector3.Up * (h - 0.21f);
            var up = (way * 0.5f + Vector3.Up).Normalized();
            foreach (var p in new[] { foot - side, tip, foot + side, foot + side, tip, foot - side }) { v.Add(p); n.Add(up); }
        }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arr[(int)Mesh.ArrayType.Normal] = n.ToArray();
        var mesh = new ArrayMesh(); mesh.Surface(Mesh.PrimitiveType.Triangles, arr); System.GC.KeepAlive(arr); return mesh;
    }

    public override void _Ready()
    {
        _tufts = Layer("Tufts", Tussock(), Colors.White);
        _ash = Layer("Ash", new BoxMesh { Size = new Vector3(1f, 0.04f, 1f) }, Colors.White);
        _mud = Layer("Mud", new CylinderMesh { TopRadius = 0.8f, BottomRadius = 0.9f, Height = 0.04f, RadialSegments = 11, Rings = 0, CapBottom = false }, Colors.White);   // 12/31: round, a little wider than its cell, so that a puddle has a worn edge and no square corners
        _ice = Layer("Ice", new BoxMesh { Size = new Vector3(1.02f, 0.3f, 1.02f) }, new Color(1, 1, 1, 0.92f));
        _wet = Layer("Wet", new BoxMesh { Size = new Vector3(1f, 0.02f, 1f) }, new Color(1, 1, 1, 0.5f), true);
        _flames = Layer("Flames", new QuadMesh { Size = new Vector2(1.1f, 1.6f), CenterOffset = new Vector3(0, 0.7f, 0) }, new Color(1, 0.55f, 0.15f, 0.95f), true, true, 0.6f, true);   // fire refinement: low glow so the flame colours (and the red of dying embers) read, not white
        _steam = Layer("Steam", new QuadMesh { Size = new Vector2(1.4f, 1.4f) }, new Color(1, 1, 1, 0.45f), true, true, 0f, true);
        _smoke = Layer("Smoke", new SphereMesh { Radius = 1f, Height = 2f, RadialSegments = 12, Rings = 6 }, new Color(1, 1, 1, 0.5f), true, false, 0f, true);   // smoke and steam clouds
        _sparks = Layer("Sparks", new BoxMesh { Size = new Vector3(0.08f, 0.08f, 0.5f) }, new Color(0.6f, 0.95f, 1f), true, false, 3f);
    }

    public void Clear()
    {
        foreach (var (body, _) in _iceOf.Values) if (IsInstanceValid(body)) body.QueueFree();
        _iceOf.Clear();
        ClearDebris();
        foreach (var mi in new[] { _tufts, _ash, _mud, _ice, _wet, _flames, _steam, _sparks }) if (mi != null) { mi.Multimesh.InstanceCount = 0; _buf.Remove(mi); }
        foreach (var l in _chunks.Values) foreach (var mi in new[] { l.Tufts, l.Ash, l.Mud, l.Ice }) { _buf.Remove(mi); if (IsInstanceValid(mi)) mi.QueueFree(); }
        _chunks.Clear(); _todo.Clear(); _todoSet.Clear();
    }

    public void ClearDebris()
    {
        foreach (var d in _debris) if (IsInstanceValid(d)) d.QueueFree();
        _debris.Clear(); _debrisAge.Clear();
    }

    public override void _PhysicsProcess(double delta) { long fc = Remiris.Playtest.FrameCost.Begin(); Timed_PhysicsProcess(delta); Remiris.Playtest.FrameCost.End(Remiris.Playtest.FrameCost.ElementView, fc); }   // v9 perf pass: per-system meter
    void Timed_PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _t += dt;
        AgeDebris(dt);
        var g = ElementWorld.Grid;
        _redraw -= dt;
        if (g.Dirty) { g.Dirty = false; DrawStatic(g); }
        if (_redraw <= 0f) { _redraw = ElementTuning.StepSeconds; DrawLive(g); }
    }

    static Transform3D At(Vector3 p, float sy = 1f, float rot = 0f, float s = 1f) =>
        new(new Basis(Vector3.Up, rot).Scaled(new Vector3(s, sy * s, s)), p);

    // v9 perf pass (12/04): one bulk buffer write per layer instead of two engine calls per instance, into a buffer kept
    // per layer and grown in steps, so a redraw of a 160 m grass field costs a copy, not 150,000 interop calls and garbage
    readonly Dictionary<MultiMeshInstance3D, float[]> _buf = new();
    const int Stride = 16, Grow = 512;   // 12 floats of transform (3x4, rows) + 4 of colour
    void Fill(MultiMeshInstance3D mi, List<(Transform3D t, Color c)> items)
    {
        var mm = mi.Multimesh;
        int n = items.Count, cap = (n + Grow - 1) / Grow * Grow;
        _buf.TryGetValue(mi, out var b);
        int need = System.Math.Max(cap, Grow) * Stride;   // v10 clean-up: an empty layer used to fall under the shrink test and get a new buffer every frame
        if (b == null || need > b.Length || need < b.Length / 4) { b = new float[System.Math.Max(need, Grow * Stride)]; _buf[mi] = b; }
        cap = b.Length / Stride;
        for (int i = 0; i < n; i++)
        {
            var (t, c) = items[i]; int o = i * Stride; var bs = t.Basis;
            b[o] = bs.X.X; b[o + 1] = bs.Y.X; b[o + 2] = bs.Z.X; b[o + 3] = t.Origin.X;
            b[o + 4] = bs.X.Y; b[o + 5] = bs.Y.Y; b[o + 6] = bs.Z.Y; b[o + 7] = t.Origin.Y;
            b[o + 8] = bs.X.Z; b[o + 9] = bs.Y.Z; b[o + 10] = bs.Z.Z; b[o + 11] = t.Origin.Z;
            b[o + 12] = c.R; b[o + 13] = c.G; b[o + 14] = c.B; b[o + 15] = c.A;
        }
        // the unused tail is hidden by VisibleInstanceCount; zero it once so a stale instance never shows
        System.Array.Clear(b, n * Stride, b.Length - n * Stride);
        if (mm.InstanceCount != cap) mm.InstanceCount = cap;
        if (n > 0 || mm.VisibleInstanceCount != 0) mm.Buffer = b;
        mm.VisibleInstanceCount = n;
        mi.Visible = n > 0;   // an empty layer is not drawn at all (no draw call, no shadow pass)
    }

    // v10 perf: the ground's layers are written straight into the layer's buffer (no list of transforms, no Basis
    // built per tuft); a chunk redraw of a burning field was ~6 ms, most of it building and copying those
    public sealed class Lay { public float[] B = new float[Grow * Stride]; public int N; }
    readonly Lay _wTufts = new(), _wAsh = new(), _wMud = new(), _wIce = new();

    /// <summary>The same instance as <see cref="At"/>(p, sy, rot, s) with colour c.</summary>
    public static void Put(Lay w, Vector3 p, float sy, float rot, float s, Color c)
    {
        if ((w.N + 1) * Stride > w.B.Length) System.Array.Resize(ref w.B, w.B.Length + Grow * Stride);
        float cs = 1f, sn = 0f;
        if (rot != 0f) { cs = Mathf.Cos(rot); sn = Mathf.Sin(rot); }
        float yy = sy * s;
        var b = w.B; int o = w.N * Stride;
        b[o] = cs * s; b[o + 1] = 0f; b[o + 2] = sn * s; b[o + 3] = p.X;
        b[o + 4] = 0f; b[o + 5] = yy; b[o + 6] = 0f; b[o + 7] = p.Y;
        b[o + 8] = -sn * s; b[o + 9] = 0f; b[o + 10] = cs * s; b[o + 11] = p.Z;
        b[o + 12] = c.R; b[o + 13] = c.G; b[o + 14] = c.B; b[o + 15] = c.A;
        w.N++;
    }

    /// <summary>Hand a written layer to its multimesh (the padded tail zeroed and hidden, as in Fill).</summary>
    void End(Lay w, MultiMeshInstance3D mi)
    {
        var mm = mi.Multimesh;
        int n = w.N, need = System.Math.Max((n + Grow - 1) / Grow * Grow, Grow) * Stride;
        _buf.TryGetValue(mi, out var b);
        if (b == null || need > b.Length || need < b.Length / 4) { b = new float[need]; _buf[mi] = b; }
        System.Array.Copy(w.B, b, n * Stride);
        int cap = b.Length / Stride;
        System.Array.Clear(b, n * Stride, b.Length - n * Stride);
        if (mm.InstanceCount != cap) mm.InstanceCount = cap;
        if (n > 0 || mm.VisibleInstanceCount != 0) mm.Buffer = b;
        mm.VisibleInstanceCount = n;
        mi.Visible = n > 0;
    }

    /// <summary>Tests: Put writes what At and Fill would (row-major 3x4, then colour).</summary>
    // the three tuft shades of grass and of brush (Color.Darkened per tuft was most of a tuft's cost)
    static Color _shadeOf; static readonly Color[] _shades = new Color[3];
    static Color Shade(Color col, int k)
    {
        if (col != _shadeOf) { _shadeOf = col; for (int i = 0; i < 3; i++) _shades[i] = col.Darkened(0.1f * i); }
        return _shades[k];
    }

    public static float[] PutForTest(Vector3 p, float sy, float rot, float s, Color c) { var w = new Lay(); Put(w, p, sy, rot, s, c); return w.B[..Stride]; }
    public static float[] AtForTest(Vector3 p, float sy, float rot, float s, Color c)
    {
        var t = At(p, sy, rot, s); var bs = t.Basis;
        return new[] { bs.X.X, bs.Y.X, bs.Z.X, t.Origin.X, bs.X.Y, bs.Y.Y, bs.Z.Y, t.Origin.Y, bs.X.Z, bs.Y.Z, bs.Z.Z, t.Origin.Z, c.R, c.G, c.B, c.A };
    }

    /// <summary>How many instances a layer shows (the buffer is padded; tests and overlays read this).</summary>
    public static int Shown(MultiMeshInstance3D mi) => mi?.Multimesh == null ? 0 : mi.Multimesh.VisibleInstanceCount < 0 ? mi.Multimesh.InstanceCount : mi.Multimesh.VisibleInstanceCount;

    readonly List<(Transform3D, Color)> _lFlames = new(), _lSteam = new(), _lSparks = new(), _lWet = new();
    readonly HashSet<ElementCell> _keepIce = new();
    readonly List<(Vector3 at, int cells, bool sludge, ElementCell key)> _lFires = new();
    readonly List<Vector3> _lSteamAt = new(), _lLiveWater = new(), _lLiveMetal = new();


    // v9 perf pass (12/04): the ground's static look is drawn per 64-cell square (see DrawKey), each with its own four layers, and only
    // the chunks the grid marked as changed are redrawn, a few thousand cells a frame at most. A burning field used to
    // rebuild every cell of the whole field (23 ms for 160 x 160 m) each time one cell turned to ash.
    sealed class ChunkLook { public MultiMeshInstance3D Tufts, Ash, Mud, Ice; }
    readonly Dictionary<long, ChunkLook> _chunks = new();
    readonly List<long> _todo = new();
    readonly HashSet<long> _todoSet = new();
    /// <summary>Cells redrawn a frame at most (at least one chunk is always drawn).</summary>
    public const int StaticCellsPerFrame = 6000;
    public int ChunkLayers => _chunks.Count;
    public int StaticQueued => _todo.Count;

    MultiMeshInstance3D Twin(MultiMeshInstance3D proto, string name)
    {
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = proto.Multimesh.Mesh };
        var mi = new MultiMeshInstance3D { Name = name, Multimesh = mm, CastShadow = proto.CastShadow };
        if (proto == _tufts) mi.VisibilityRangeEnd = 110f;   // PROTOTYPE m to the middle of a 64-cell square: blades half a metre tall
        AddChild(mi);
        return mi;
    }

    void Queue(long k) { if (_todoSet.Add(k)) _todo.Add(k); }

    void DrawStatic(ElementGrid g)
    {
        if (g.DirtyAll)
        {
            g.DirtyAll = false;
            foreach (var k in g.Chunks) Queue(DrawKey(k));
            foreach (var k in _chunks.Keys) Queue(k);   // chunks with no cells left are taken down
        }
        foreach (var k in g.DirtyChunks) Queue(DrawKey(k));
        g.DirtyChunks.Clear();
        int cellsDone = 0;
        while (_todo.Count > 0 && (cellsDone == 0 || cellsDone < StaticCellsPerFrame))
        {
            long k = _todo[^1]; _todo.RemoveAt(_todo.Count - 1); _todoSet.Remove(k);
            cellsDone += DrawChunk(g, k) + 1;
        }
        if (_todo.Count > 0) g.Dirty = true;   // the rest next frame
    }

    /// <summary>The ground is drawn in 64-cell squares (2 x 2 of the grid's 32-cell chunks): a quarter of the draw calls,
    /// and still only the squares the grid marked as changed are redrawn.</summary>
    public static long DrawKey(long gridChunk)
    {
        int cx = (int)(gridChunk >> 32), cz = (int)(uint)gridChunk;
        return ((long)(cx >> 1) << 32) ^ (uint)(cz >> 1);
    }
    static long DrawKeyOf(ElementCell c) => DrawKey(ElementGrid.ChunkKey(c.X, c.Z));
    readonly List<ElementCell> _drawCells = new();

    /// <summary>A cell at the corner of a puddle is drawn a little way in, so the puddle is round there.</summary>
    static Vector3 Tuck(ElementGrid g, ElementCell c)
    {
        bool Same(int dx, int dz) => g.Peek(c.X + dx, c.Z + dz, c.Level) is { } o && o.Base == c.Base;
        bool e = Same(1, 0), w = Same(-1, 0), n = Same(0, 1), s = Same(0, -1); if (e == w || n == s) return Vector3.Zero;
        return new Vector3(e ? 0.32f : -0.32f, 0f, n ? 0.32f : -0.32f);
    }
    int DrawChunk(ElementGrid g, long chunk)
    {
        var cells = _drawCells; cells.Clear();
        int dx0 = (int)(chunk >> 32) * 2, dz0 = (int)(uint)chunk * 2;
        for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++)
            cells.AddRange(g.CellsInChunk(((long)(dx0 + a) << 32) ^ (uint)(dz0 + b)));
        var tufts = _wTufts; tufts.N = 0;
        var ash = _wAsh; ash.N = 0;
        var mud = _wMud; mud.N = 0;
        var ice = _wIce; ice.N = 0;
        var keepIce = _keepIce; keepIce.Clear();
        foreach (var c in cells)
        {
            var p = c.Center;
            int seed = c.X * 73856093 ^ c.Z * 19349663;
            switch (c.Now)
            {
                case Surface.Grass or Surface.Brush when !c.FromRegion:
                    var col = c.Now == Surface.Brush ? ElementPalette.Brush : ElementPalette.Grass;   // readability pass 12/04: brush paler under a red-green filter
                    for (int k = 0; k < 3; k++)
                    {
                        float ox = ((seed >> (k * 4)) & 15) / 15f - 0.5f, oz = ((seed >> (k * 4 + 12)) & 15) / 15f - 0.5f;
                        Put(tufts, p + new Vector3(ox * 0.8f, 0.2f, oz * 0.8f), 1f + 0.4f * ((seed >> k) & 3) / 3f, ox * 3f, 1f, Shade(col, k));
                    }
                    break;
                case Surface.Ash:
                    Put(ash, p + Vector3.Up * 0.03f, 1f, 0f, 1f, new Color(0.09f, 0.08f, 0.08f));
                    break;
                case Surface.Sludge:
                    Put(mud, p + Tuck(g, c) + Vector3.Up * 0.035f, 1f, seed & 7, 1f, new Color(0.05f, 0.06f, 0.05f).Lerp(new Color(0.18f, 0.3f, 0.32f), Mathf.Clamp(c.Clean, 0f, 1f)));
                    break;
                case Surface.Water when c.Cleaned:
                    Put(mud, p + Tuck(g, c) + Vector3.Up * 0.035f, 1f, seed & 7, 1f, new Color(0.25f, 0.62f, 0.95f));
                    break;
                case Surface.Mud:
                    if (c.Base != Surface.Mud) Put(mud, p + Vector3.Up * 0.03f, 1f, 0f, 1f, new Color(0.32f, 0.24f, 0.17f));
                    break;
                case Surface.Ice:
                    bool sheet = c.Base == Surface.Water;
                    Put(ice, p + Vector3.Up * (sheet ? -0.12f : 0.02f), sheet ? 1f : 0.15f, 0f, 1f, sheet ? new Color(0.82f, 0.93f, 1f, 0.92f) : new Color(0.88f, 0.96f, 1f, 0.75f));
                    if (sheet)
                    {
                        keepIce.Add(c);
                    }
                    break;
            }
        }
        LayIce(chunk, keepIce);
        if (cells.Count == 0 || tufts.N + ash.N + mud.N + ice.N == 0)
        {
            if (_chunks.Remove(chunk, out var dead)) foreach (var mi in new[] { dead.Tufts, dead.Ash, dead.Mud, dead.Ice }) { _buf.Remove(mi); mi.QueueFree(); }
            return cells.Count;
        }
        if (!_chunks.TryGetValue(chunk, out var l))
            _chunks[chunk] = l = new ChunkLook { Tufts = Twin(_tufts, "Tufts_" + chunk), Ash = Twin(_ash, "Ash_" + chunk), Mud = Twin(_mud, "Mud_" + chunk), Ice = Twin(_ice, "Ice_" + chunk) };
        End(tufts, l.Tufts); End(ash, l.Ash); End(mud, l.Mud); End(ice, l.Ice);
        return cells.Count;
    }

    /// <summary>True when walkable ice stands at this cell (tests read it).</summary>
    public bool IceSolidAt(ElementCell c) => c != null && _iceOf.TryGetValue(DrawKeyOf(c), out var l) && l.Cells.Contains(c);
    /// <summary>Cells one can walk on, and the boxes that carry them.</summary>
    public int IceShapes { get { int n = 0; foreach (var l in _iceOf.Values) n += l.Cells.Count; return n; } }
    public int IceBoxes { get { int n = 0; foreach (var l in _iceOf.Values) n += l.Body.GetChildCount(); return n; } }

    readonly Dictionary<long, (StaticBody3D Body, HashSet<ElementCell> Cells)> _iceOf = new();
    /// <summary>01/01: the walkable ice of one square, as few boxes as will do on a body of its own, which enters the world with all of them on it.
    /// It was one shape a cell on one body: a cold night froze every canal (7,000 cells) and each new shape made the physics go through all the
    /// others again, so the game stood still for eight seconds, and for seven more at the thaw.</summary>
    void LayIce(long chunk, HashSet<ElementCell> keep)
    {
        bool had = _iceOf.TryGetValue(chunk, out var old);
        if (had ? old.Cells.SetEquals(keep) : keep.Count == 0) return;
        if (keep.Count > 0)
        {
            var body = new StaticBody3D { Name = "Ice_" + chunk }; var left = new HashSet<ElementCell>(keep); var at = new Dictionary<(int, int, int), ElementCell>();
            foreach (var c in keep) at[(c.X, c.Z, c.Level)] = c;
            bool Free(int x, int z, ElementCell o) => at.TryGetValue((x, z, o.Level), out var c) && left.Contains(c) && Mathf.IsEqualApprox(c.Center.Y, o.Center.Y);
            foreach (var c in System.Linq.Enumerable.ThenBy(System.Linq.Enumerable.OrderBy(keep, c => c.Z), c => c.X))
            {   // as wide as it goes, then as deep as the whole width goes
                if (!left.Contains(c)) continue;
                int w = 1, d = 1; while (Free(c.X + w, c.Z, c)) w++;
                while (true) { bool row = true; for (int i = 0; i < w && row; i++) row = Free(c.X + i, c.Z + d, c); if (!row) break; d++; }
                for (int i = 0; i < w; i++) for (int k = 0; k < d; k++) left.Remove(at[(c.X + i, c.Z + k, c.Level)]);
                var mid = (c.Center + at[(c.X + w - 1, c.Z + d - 1, c.Level)].Center) * 0.5f;
                body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(IceCell.X + w - 1, IceCell.Y, IceCell.Z + d - 1) }, Position = mid + Vector3.Up * -0.12f });
            }
            AddChild(body); _iceOf[chunk] = (body, new HashSet<ElementCell>(keep));
        }
        else _iceOf.Remove(chunk);
        if (had && IsInstanceValid(old.Body)) old.Body.QueueFree();
    }

    static bool FarFromAll(List<Vector3> list, Vector3 p, float r)
    {
        for (int i = 0; i < list.Count; i++) if (list[i].DistanceTo(p) <= r) return false;
        return true;
    }

    void DrawLive(ElementGrid g)
    {
        var flames = _lFlames; flames.Clear();
        var steam = _lSteam; steam.Clear();
        var sparks = _lSparks; sparks.Clear();
        var wet = _lWet; wet.Clear();
        var fires = _lFires; fires.Clear();
        _fireTemp.Clear(); _liveVolt.Clear();
        var steamAt = _lSteamAt; steamAt.Clear();
        var liveWater = _lLiveWater; liveWater.Clear();
        var liveMetal = _lLiveMetal; liveMetal.Clear();
        foreach (var c in g.Active)
        {
            var p = c.Center;
            int seed = c.X * 92821 ^ c.Z * 68917;
            if (c.Burning)
            {
                var (f, hot, tip) = FlameShape(c.Fuel / Mathf.Max(0.1f, Stimuli.Fuel(c.Base)));
                (hot, tip) = HeatShade(hot, tip, c.Temp);
                for (int k = 0; k < 2; k++)
                {
                    float wob = 0.8f + 0.35f * Mathf.Sin(_t * 9f + seed * 0.37f + k * 2.1f);
                    var lean = c.PushT > 0f ? new Vector3(c.Push.X, 0, c.Push.Y) * 0.25f : Vector3.Zero;
                    flames.Add((At(p + lean + new Vector3((k - 0.5f) * 0.35f, 0, ((seed >> 3) & 7) / 14f - 0.25f), wob * (c.Base == Surface.Planks ? 1.5f : 1f), 0f, f),
                        k == 0 ? hot : tip));
                }
                // one fire per 4 m: the first burning cell starts it, the rest add to its size
                int fi = -1;
                for (int q = 0; q < fires.Count; q++) if (fires[q].at.DistanceTo(p) <= 4f) { fi = q; break; }
                if (fi < 0) { fires.Add((p, 1, c.Base == Surface.Sludge, c)); _fireTemp[c] = c.Temp; }
                else { fires[fi] = (fires[fi].at, fires[fi].cells + 1, fires[fi].sludge, fires[fi].key); _fireTemp[fires[fi].key] = Mathf.Max(_fireTemp[fires[fi].key], c.Temp); }
            }
            if (c.Steam > 0f)
            {
                float a = Mathf.Clamp(c.Steam / ElementTuning.SteamSeconds, 0.15f, 0.6f);
                float rise = 0.4f + Mathf.PosMod(_t * 0.6f + seed * 0.01f, 1.4f);
                steam.Add((At(p + Vector3.Up * rise, 1f, 0f, 0.8f + rise * 0.5f), new Color(1, 1, 1, a)));
                if (FarFromAll(steamAt, p, 2.5f)) steamAt.Add(p);
            }
            if (c.Hum > 0f && c.Charge <= 0f && ((int)(_t * 14f) + seed) % 4 == 0)   // the hum before a strike: a few violet sparks
            {
                float rot = ((seed + (int)(_t * 30f)) % 628) / 100f;
                sparks.Add((At(p + new Vector3(((seed >> 5) & 7) / 10f - 0.35f, 0.15f, ((seed >> 9) & 7) / 10f - 0.35f), 1f, rot, 0.6f), new Color(0.75f, 0.55f, 1f)));
            }
            if (c.Charge > 0f && ((int)(_t * 20f) + seed) % 3 != 0)
            {
                float rot = ((seed + (int)(_t * 30f)) % 628) / 100f;
                sparks.Add((At(p + new Vector3(((seed >> 5) & 7) / 10f - 0.35f, 0.08f, ((seed >> 9) & 7) / 10f - 0.35f), 1f, rot), Stimuli.VoltTint(c.Volt)));
            }
            if (c.Charge > 0f)
            {
                var list = c.Now == Surface.Metal ? liveMetal : liveWater;
                if (FarFromAll(list, p, 3f)) { list.Add(p); _liveVolt[p] = c.Volt; }
            }
            if (c.Wet > 0f && c.Now != Surface.Water && c.Now != Surface.Ice)
                wet.Add((At(p + Vector3.Up * 0.025f), new Color(0.05f, 0.1f, 0.18f, 0.45f)));
            if (c.Dark > 0f)   // a Shadow's pool of dark: a deep violet-black stain that fades in its last seconds
                wet.Add((At(p + Vector3.Up * 0.03f), new Color(0.03f, 0.01f, 0.06f, 0.85f * Mathf.Clamp(c.Dark / 2f, 0f, 1f))));
        }
        Fill(_flames, flames); Fill(_steam, steam); Fill(_sparks, sparks); Fill(_wet, wet);
        // smoke and steam clouds (12/04): dark and thickening indoors, grey and thinning outdoors, steam white
        var smoke = new List<(Transform3D, Color)>();
        foreach (var sc in ElementSmoke.Clouds)
        {
            // playtest r4: outdoor smoke stays thin and rides above head height (it hid the next tell in arenas); a
            // room's smoke still fills it
            float a = Mathf.Clamp(sc.Density * (sc.Steam ? 0.3f : 0.35f), 0.04f, sc.Indoor ? 0.75f : 0.3f);
            var col = sc.Steam ? new Color(0.95f, 0.97f, 1f, a) : sc.Indoor ? new Color(0.16f, 0.15f, 0.15f, a) : new Color(0.32f, 0.31f, 0.3f, a);
            var at = sc.Indoor || sc.Steam ? sc.At : sc.At + Vector3.Up * (0.6f + sc.Radius * 0.25f);
            smoke.Add((At(at, sc.Indoor || sc.Steam ? 0.7f : 0.45f, 0f, sc.Radius), col));
        }
        Fill(_smoke, smoke);
        Effects(fires, steamAt, liveWater, liveMetal);
    }

    /// <summary>Fire refinement (12/04): a burning cell's flame over its life, from the fuel left (1 = just caught):
    /// it catches small, roars at full height through the middle of its life, then sinks to a low red glow of embers.
    /// Returns the height scale and the two flame colours (body, tip).</summary>
    public static (float height, Color body, Color tip) FlameShape(float fuelLeft)
    {
        float life = 1f - Mathf.Clamp(fuelLeft, 0f, 1f);
        float h = life < 0.2f ? Mathf.Lerp(0.45f, 1f, life / 0.2f)
                : life < 0.7f ? 1f
                : Mathf.Lerp(1f, 0.3f, (life - 0.7f) / 0.3f);
        float ember = life < 0.7f ? 0f : (life - 0.7f) / 0.3f;   // 0 = flame, 1 = embers
        var body = new Color(1f, 0.38f, 0.08f, 0.9f).Lerp(new Color(0.75f, 0.12f, 0.04f, 0.85f), ember);
        var tip = new Color(1f, 0.78f, 0.3f, 0.8f).Lerp(new Color(0.95f, 0.3f, 0.08f, 0.5f), ember);
        return (h, body, tip);
    }

    /// <summary>A ground fire's size class from the burning cells in its 4 m cluster: small, medium, or a blaze (20+ cells)
    /// that gets the big roaring fire and a thick smoke column.</summary>
    public static string FireTier(int cells, bool sludge) => sludge ? "fx_sludge_burn" : cells >= BlazeCells ? "fx_fire_l" : cells >= 6 ? "fx_fire_m" : "fx_fire_s";
    public const int BlazeCells = 20;

    /// <summary>The spec's effects over the ground and the burning structures (VFX build spec v1): small and medium fire,
    /// sludge fire, smoke and embers, steam, live water and metal arcs, building fires. Every fire asks for a fire light;
    /// the director lights the nearest 6 and keeps every pool and the particle total inside the caps.</summary>
    void Effects(List<(Vector3 at, int cells, bool sludge, ElementCell key)> fires, List<Vector3> steamAt, List<Vector3> liveWater, List<Vector3> liveMetal)
    {
        var fx = Remiris.Vfx.VfxDirector.Instance;
        if (fx == null) return;
        var small = new List<Vector3>(); var medium = new List<Vector3>(); var sludge = new List<Vector3>(); var smoke = new List<Vector3>();
        var bAt = new List<Vector3>(); var bExt = new List<Vector3>();
        var smallT = new List<Color>(); var mediumT = new List<Color>(); var sludgeT = new List<Color>(); var bT = new List<Color>();
        foreach (var f in fires)
        {
            string id = FireTier(f.cells, f.sludge);
            var tint = HeatTint(_fireTemp.TryGetValue(f.key, out var ft) ? ft : 0.75f);
            if (id == "fx_fire_l")
            {   // a blaze: the big fire spread over the cluster, and a second, higher puff of smoke
                float r = Mathf.Clamp(Mathf.Sqrt(f.cells) * 0.5f, 1.5f, 4f);
                bAt.Add(f.at + Vector3.Up * 0.6f); bExt.Add(new Vector3(r, 1.2f, r)); bT.Add(tint);
                smoke.Add(f.at + Vector3.Up * 4f);
            }
            else { (f.sludge ? sludge : f.cells >= 6 ? medium : small).Add(f.at); (f.sludge ? sludgeT : f.cells >= 6 ? mediumT : smallT).Add(tint); }
            if (f.sludge || f.cells >= 6) smoke.Add(f.at + Vector3.Up * 1.5f);
            fx.FireLight($"g{f.key.X},{f.key.Z},{f.key.Level}", f.at, Remiris.Vfx.VfxSpec.Get(id), 0.35f, LightTint(_fireTemp.TryGetValue(f.key, out var lt) ? lt : 0.75f));
        }
        // burning structures: one building fire each, growing over the piece as it burns, and one light per building
        foreach (var b in Breakable.All)
        {
            if (!b.Burning || b.Broken || !IsInstanceValid(b) || !b.IsInsideTree()) continue;
            var box = b.Bounds();
            bAt.Add(box.GetCenter()); bExt.Add(box.Size * Mathf.Lerp(0.25f, 0.5f, b.BurnProgress)); bT.Add(HeatTint(b.Temp));
            smoke.Add(box.GetCenter() + Vector3.Up * (box.Size.Y * 0.5f + 1f));
            fx.FireLight("b" + b.GetInstanceId(), box.GetCenter(), Remiris.Vfx.VfxSpec.Get("fx_fire_l"), 0.35f, LightTint(b.Temp));
        }
        fx.Hold("fx_fire_s", small, null, smallT);
        fx.Hold("fx_fire_m", medium, null, mediumT);
        fx.Hold("fx_sludge_burn", sludge, null, sludgeT);
        fx.Hold("fx_fire_l", bAt, bExt, bT);
        fx.Hold("fx_embers", medium.Concat(bAt).ToList());
        fx.Hold("fx_smoke_fire", smoke);
        fx.Hold("fx_steam", steamAt);
        fx.Hold("fx_live_water", liveWater, null, liveWater.Select(p => Stimuli.VoltTint(_liveVolt.GetValueOrDefault(p, 1f))).ToList());
        fx.Hold("fx_volt_arc", liveMetal, null, liveMetal.Select(p => Stimuli.VoltTint(_liveVolt.GetValueOrDefault(p, 1f))).ToList());
        var strobe = Remiris.Vfx.VfxSpec.Get("fx_live_water");
        for (int i = 0; i < liveWater.Count; i++) fx.EffectLight($"lw{i}", liveWater[i], strobe, 1, 0.35f, Stimuli.VoltTint(_liveVolt.GetValueOrDefault(liveWater[i], 1f)));
    }

    // ------------------------------------------------------------------ heat and voltage colours (12/04)
    readonly Dictionary<ElementCell, float> _fireTemp = new();
    readonly Dictionary<Vector3, float> _liveVolt = new();

    /// <summary>A flame's body and tip shaded by its temperature: an ordinary fire (0.75) keeps its authored colours,
    /// cooler goes red, hotter goes yellow, white, then blue-white at the core. A dying flame (already red) stays red.</summary>
    public static (Color body, Color tip) HeatShade(Color body, Color tip, float temp)
    {
        float w = Mathf.Clamp(Mathf.Abs(temp - 0.75f) / 0.35f, 0f, 1f);
        var t = Stimuli.FireTint(temp);
        return (body.Lerp(t with { A = body.A }, w), tip.Lerp(t.Lerp(Colors.White, temp > 1.1f ? 0.4f : 0f) with { A = tip.A }, w * 0.8f));
    }

    /// <summary>The particle tint for a fire this hot (white = the authored orange).</summary>
    public static Color HeatTint(float temp)
    {
        float w = Mathf.Clamp(Mathf.Abs(temp - 0.75f) / 0.35f, 0f, 1f);
        var t = Stimuli.FireTint(temp) / Stimuli.FireTint(0.75f);   // relative to the authored orange
        return Colors.White.Lerp(new Color(Mathf.Min(t.R, 2f), Mathf.Min(t.G, 2f), Mathf.Min(t.B, 3f)), w);
    }

    /// <summary>A fire light's colour by temperature (null for an ordinary fire: the spec's own colour).</summary>
    public static Color? LightTint(float temp) => Mathf.Abs(temp - 0.75f) < 0.08f ? null : Stimuli.FireTint(temp);


    // ------------------------------------------------------------------ one-shot effects
    public void Flash(Vector3 at, float radius)
    {
        // the flash light is one of the 2 shared effect lights (VFX spec caps), priority 2
        Remiris.Vfx.VfxDirector.Instance?.EffectLight("blast" + _flashN++, at, new Remiris.Vfx.VfxRow { Id = "blast_flash", HasLight = true, LightColor = new Color(0.6f, 0.95f, 1f), LightEnergy = 8f, LightRange = radius * 2.5f, Flicker = "flash" }, 2, 0.45f);
        var ball = new MeshInstance3D { Mesh = new SphereMesh { Radius = radius * 0.5f, Height = radius }, MaterialOverride = Mat(new Color(0.75f, 0.97f, 1f, 0.55f), true, false, 3f) };
        ((StandardMaterial3D)ball.MaterialOverride).AlbedoColor = new Color(0.75f, 0.97f, 1f, 0.55f);
        AddChild(ball);
        ball.GlobalPosition = at;
        var tw = CreateTween();
        tw.TweenProperty(ball, "scale", Vector3.One * 2.2f, 0.35f);
        tw.TweenCallback(Callable.From(() => ball.QueueFree()));
    }

    /// <summary>Flames rising off a burning structure (its own emitter, sized to the structure).</summary>
    public static CpuParticles3D FireBurst(Node3D parent, Vector3 size)
    {
        var p = new CpuParticles3D
        {
            Name = "StructureFire", Amount = Mathf.Max(8, Mathf.RoundToInt(48 * ParticleRatio)), Lifetime = 0.9f, EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(Mathf.Max(0.3f, size.X * 0.45f), Mathf.Max(0.2f, size.Y * 0.35f), Mathf.Max(0.3f, size.Z * 0.45f)),
            Direction = Vector3.Up, Spread = 15f, Gravity = new Vector3(0, 3f, 0), InitialVelocityMin = 0.6f, InitialVelocityMax = 1.6f,
            ScaleAmountMin = 0.25f, ScaleAmountMax = 0.6f, Color = new Color(1f, 0.55f, 0.15f), Emitting = false,
        };
        var quad = new QuadMesh { Size = new Vector2(0.6f, 0.6f) };
        quad.SurfaceSetMaterial(0, Mat(new Color(1f, 0.55f, 0.15f, 0.9f), true, true, 2.5f, true));
        p.Mesh = quad;
        parent.AddChild(p);
        return p;
    }

    /// <summary>Chunks of a broken structure, coloured by material, thrown out and frozen once settled.</summary>
    public void Debris(Node parent, Aabb box, StructMat mat, bool burning)
    {
        var col = mat switch
        {
            StructMat.Timber or StructMat.Rope => new Color(0.45f, 0.3f, 0.18f),
            StructMat.Cloth => new Color(0.7f, 0.25f, 0.2f),
            StructMat.Stone => new Color(0.55f, 0.52f, 0.48f),
            StructMat.Metal => new Color(0.45f, 0.47f, 0.5f),
            StructMat.Ice => new Color(0.8f, 0.93f, 1f),
            StructMat.Crystal => new Color(0.45f, 0.95f, 1f),
            StructMat.Glass => new Color(0.8f, 0.9f, 0.95f),
            _ => new Color(0.5f, 0.5f, 0.5f),
        };
        if (burning) col = col.Darkened(0.6f);
        float vol = box.Size.X * box.Size.Y * box.Size.Z;
        int n = mat == StructMat.Rope ? 2 : Mathf.Clamp(Mathf.RoundToInt(vol * 1.5f), 3, 10);
        var c = box.GetCenter();
        var rng = new RandomNumberGenerator { Seed = (ulong)(Mathf.Abs(c.X * 1000f) + Mathf.Abs(c.Z * 7f)) };
        float piece = Mathf.Clamp(Mathf.Pow(vol / n, 1f / 3f), 0.18f, 0.9f);
        var mat3 = new StandardMaterial3D { AlbedoColor = col, Roughness = 0.9f };
        if (mat == StructMat.Crystal) { mat3.EmissionEnabled = true; mat3.Emission = col; }
        for (int i = 0; i < n; i++)
        {
            while (_debris.Count >= ElementTuning.DebrisCap) { if (IsInstanceValid(_debris[0])) _debris[0].QueueFree(); _debris.RemoveAt(0); _debrisAge.RemoveAt(0); }
            var size = new Vector3(piece * rng.RandfRange(0.6f, 1.3f), piece * rng.RandfRange(0.4f, 1f), piece * rng.RandfRange(0.6f, 1.3f));
            if (mat == StructMat.Rope) size = new Vector3(0.08f, 0.5f, 0.08f);
            var rb = new RigidBody3D { Name = "Debris", Mass = Mathf.Max(0.5f, size.X * size.Y * size.Z * 600f) };
            rb.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
            rb.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = mat3 });
            rb.CollisionLayer = ElementTuning.DebrisLayer;   // 12/31: feet pass through it. On layer 1 a broken ice curtain froze into a wall across the way it had opened
            parent.AddChild(rb);
            var at = new Vector3(rng.RandfRange(box.Position.X, box.End.X), rng.RandfRange(box.Position.Y, box.End.Y), rng.RandfRange(box.Position.Z, box.End.Z));
            rb.GlobalPosition = at;
            var outward = (at - c) with { Y = 0.5f };
            rb.LinearVelocity = outward.Normalized() * rng.RandfRange(1.5f, 4f);
            rb.AngularVelocity = new Vector3(rng.RandfRange(-4, 4), rng.RandfRange(-4, 4), rng.RandfRange(-4, 4));
            _debris.Add(rb); _debrisAge.Add(0f);
        }
    }

    public int LiveDebris => _debris.Count(d => IsInstanceValid(d));

    void AgeDebris(float dt)
    {
        for (int i = _debris.Count - 1; i >= 0; i--)
        {
            _debrisAge[i] += dt;
            var d = _debris[i];
            if (!IsInstanceValid(d)) { _debris.RemoveAt(i); _debrisAge.RemoveAt(i); continue; }
            if (_debrisAge[i] > 4f && !d.Freeze && d.LinearVelocity.Length() < 0.2f) { d.FreezeMode = RigidBody3D.FreezeModeEnum.Static; d.Freeze = true; }
            if (_debrisAge[i] > ElementTuning.DebrisLife) { d.QueueFree(); _debris.RemoveAt(i); _debrisAge.RemoveAt(i); }
        }
    }
}
