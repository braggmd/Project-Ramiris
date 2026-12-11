using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Remiris.World;

/// <summary>v9 draw-call pass (12/04): merges a level's static scenery after it is built, so the open world draws in
/// a few hundred calls instead of one or two per block. Nothing is deleted or moved: each source keeps its node,
/// collision, name and visibility for gameplay, and only stops drawing itself (render layers 0, no shadow). The merged copy:
/// <list type="bullet">
/// <item>Near: one mesh per 128 m chunk, one surface per material, with shadows, drawn out to <see cref="NearRange"/>.
/// Blocks the kit already fades out sooner (its size x 25 m) now fade with their chunk at the near range.</item>
/// <item>Far (HLOD): one mesh per 512 m district, small pieces (under <see cref="FarMinSize"/> m) left out, no shadows,
/// drawn from <see cref="NearRange"/> on.</item>
/// </list>
/// Materials that are plain StandardMaterial3D colours with the same settings share one material, with the colour
/// moved into the vertices, so a district of differently coloured houses is still one draw.
/// What counts as static: root CSG shapes and plain MeshInstance3Ds (no skeleton) whose ancestors up to the level root
/// carry no script and no moving body, outside the groups "no_batch", "player" and "enemy". If a source is hidden, freed or
/// moved later (a wall breaks, a door opens), or a Breakable's damage tint starts to show, its chunk and district are rebuilt without it on the next frame, and its own
/// drawing comes back if it is still in the tree and visible. `--no-batch` turns it off.</summary>
public partial class WorldBatcher : Node3D
{
    public const float ChunkSize = 128f, DistrictSize = 512f, NearRange = 260f, FarMinSize = 3f;
    public static bool Off => OS.GetCmdlineUserArgs().Contains("--no-batch");

    sealed class Src
    {
        public GeometryInstance3D Node;
        public uint Layers;
        public GeometryInstance3D.ShadowCastingSetting Shadow;
        public Transform3D At;
        public Vector2I Chunk, District;
        public int Band;   // the kit's own fade distance, rounded up to a far band (0 = never fades)
        public float Size;
        public bool Gone;
        public BaseMaterial3D Overlay;   // a Breakable's state tint (wet, burning, frost...): the merged chunk draws it per piece
    }

    readonly List<Src> _srcs = new();
    readonly Dictionary<Vector2I, MeshInstance3D> _near = new();
    readonly Dictionary<Vector3I, MeshInstance3D> _far = new();
    readonly HashSet<Vector2I> _dirtyNear = new();
    readonly HashSet<Vector3I> _dirtyFar = new();
    readonly Dictionary<string, Material> _shared = new();
    // v10 (12/04): toon kit pieces (Workshop art) share one surface per chunk through a 16-colour toon palette, the slot in
    // UV2.x (BodyMerge.ToonPalette). The Festival street houses had ~20 kit materials per chunk, so +450 draws. --no-batch-palette.
    readonly Dictionary<Vector3I, List<BodyMerge.ToonPalette>> _pals = new();
    public static bool NoPalette => OS.GetCmdlineUserArgs().Contains("--no-batch-palette");
    int _palPoll;
    int _checkAt;
    Node _root;

    public int Sources => _srcs.Count(s => !s.Gone);
    public int NearMeshes => _near.Count;
    public int FarMeshes => _far.Count;
    public int Rebuilds { get; private set; }
    public static WorldBatcher Last { get; private set; }

    /// <summary>Batch a level's static scenery. Call once its builders are done; it waits two frames for CSG to bake.</summary>
    public static WorldBatcher Attach(Node levelRoot)
    {
        if (Off || levelRoot == null) return null;
        var b = new WorldBatcher { Name = "WorldBatcher", _root = levelRoot };
        levelRoot.AddChild(b);
        Last = b;
        return b;
    }

    /// <summary>The open world's sun: two shadow cascades over 90 m instead of four over 100 m. Every shadow caster is
    /// drawn once per cascade, so this halves the shadow draws (the player alone is 35 pieces) while the near cascade,
    /// where shadows read, keeps its detail. PROTOTYPE numbers.</summary>
    public static void TuneSun(Node levelRoot)
    {
        foreach (var n in levelRoot.FindChildren("*", "DirectionalLight3D", true, false))
            if (n is DirectionalLight3D l) TuneSun(l);   // shadows may be switched on later (the sky driver, the day clock): tune it anyway
    }

    /// <summary>One sun: two cascades over <see cref="Remiris.Shared.Constants.WorldSunShadowDistance"/> m. The sky driver
    /// calls this for every scene's sun (the Lumen Ring plaza's had four cascades: 517 of a fight's 1,565 draws).</summary>
    public static void TuneSun(DirectionalLight3D l)
    {
        if (l == null) return;
        l.DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel2Splits;
        l.DirectionalShadowMaxDistance = Remiris.Shared.Constants.WorldSunShadowDistance;
        l.DirectionalShadowSplit1 = 0.25f;
        l.DirectionalShadowBlendSplits = true;
    }

    public override async void _Ready()
    {
        TopLevel = true; GlobalTransform = Transform3D.Identity;
        Node top = _root;   // the sun hangs off the scene, beside the level kit (CurrentScene is not set yet while the main scene readies)
        while (top.GetParent() != null && top.GetParent() != GetTree().Root) top = top.GetParent();
        TuneSun(top);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (!IsInsideTree()) return;
        Collect();
        foreach (var s in _srcs) { _dirtyNear.Add(s.Chunk); if (s.Band != Never) _dirtyFar.Add(FarKey(s)); }
        Flush();
        if (OS.GetCmdlineUserArgs().Contains("--batch-debug")) GD.Print($"[batch] {Sources} sources -> {NearMeshes} near chunks, {FarMeshes} far districts; skipped: " + string.Join(", ", Skipped.OrderByDescending(kv => kv.Value).Take(12).Select(kv => $"{kv.Key} {kv.Value}")));
    }

    // ------------------------------------------------------------------ what is static
    static bool Moving(Node n) => n is RigidBody3D or CharacterBody3D or AnimatableBody3D or VehicleBody3D or Skeleton3D or AnimationPlayer or PathFollow3D;

    bool Static(GeometryInstance3D g)
    {
        if (g.IsInGroup("no_batch") || !g.IsVisibleInTree()) return false;
        if (g.Layers == 0) { Why("hidden (layers 0)"); return false; }   // v10 art: a greybox box hidden under its art keeps its collision only; merging it would draw it again
        if (g is CsgShape3D c && (c.GetParent() is CsgShape3D || !c.IsRootShape())) return false;
        if (g is MeshInstance3D mi && (mi.Mesh == null || mi.Skin != null || mi.GetNodeOrNull<Skeleton3D>(mi.Skeleton) != null)) return false;
        if (g is not (CsgShape3D or MeshInstance3D)) { Why(g.GetClass()); return false; }
        if (g.GetScript().VariantType != Variant.Type.Nil) { Why("own script"); return false; }
        if (g.Transparency > 0f || g.VisibilityRangeBegin > 0f) { Why("transparent or range-begin"); return false; }
        for (Node n = g; n != null && n != _root; n = n.GetParent())
            if (LightPart(n.Name)) { Why("light part"); return false; }   // 12/11: a lamp that goes out re-merged its whole 128 m chunk (0.1-0.5 s each)
        for (Node n = g.GetParent(); n != null && n != _root; n = n.GetParent())
        {
            if (Moving(n) || n.IsInGroup("no_batch") || n.IsInGroup("player") || n.IsInGroup("enemy")) { Why("moving:" + n.GetClass()); return false; }
            if (Animated(n)) { Why("animated model"); return false; }   // 12/11 crash bot: a posed figure (glb Root/Hips/...) moved its limbs and re-merged its chunk every frame (0.5-2 s stalls)
            if (n.GetScript().VariantType != Variant.Type.Nil && !Container(n)) { Why("script:" + n.GetType().Name); return false; }   // a scripted object (door, foe, pickup) owns its looks
        }
        return true;
    }

    /// <summary>Why sources were left out (dev: printed with --batch-debug).</summary>
    public readonly Dictionary<string, int> Skipped = new();
    void Why(string k)
    {
        Skipped[k] = Skipped.GetValueOrDefault(k) + 1;
        if (k.StartsWith("lost:") && _notedFrame != Engine.GetProcessFrames() && IsInsideTree() && !GetTree().Root.IsQueuedForDeletion())
        {   // 12/11: each one re-merges a whole chunk; one line a frame
            _notedFrame = Engine.GetProcessFrames();
            Remiris.Diagnostics.FlightRecorder.Note("batch", "merged scenery rebuilt: " + k);
        }
    }
    ulong _notedFrame = ulong.MaxValue;
    /// <summary>Level-building scripts that only hold scenery (the kits) do not make their children dynamic.</summary>
    /// <summary>A node with an animation player or tree under it moves its own children (node-animated glb figures have
    /// no Skeleton3D, so Moving() alone missed them).</summary>
    internal static bool Animated(Node n)
    {
        foreach (var ch in n.GetChildren()) if (ch is AnimationMixer) return true;
        return false;
    }

    internal static bool Container(Node n) => n is not (PhysicsBody3D or Area3D or Remiris.Levels.Pickup) && n.GetType().Namespace == "Remiris.Levels";   // 12/11: pickups bob and spin

    /// <summary>The parts ProxyProps.SetState switches on and off as lights change (a lamp goes out, a flame catches, a
    /// sigil glows). They stay out of the merge and draw themselves, so a lamp row going dark one lamp at a time does not
    /// rebuild the chunk ten times (the Festival lamp row: a 0.4 s stall per lamp on the cloud box).</summary>
    static readonly HashSet<string> LightParts = new() { "lamp", "flame", "fire", "glow", "lit", "dark", "hum", "surge", "arc", "smoke", "heat", "sigil", "rings" };
    internal static bool LightPart(StringName name) => LightParts.Contains(name.ToString());

    void Collect()
    {
        foreach (var n in _root.FindChildren("*", "GeometryInstance3D", true, false))
        {
            if (n is not GeometryInstance3D g || IsAncestorOf(g) || !Static(g)) continue;
            if (Meshes(g).Count == 0) continue;
            var at = g.GlobalTransform;
            var aabb = at * g.GetAabb();
            var s = new Src
            {
                Node = g, Overlay = g.MaterialOverlay as BaseMaterial3D, Layers = g.Layers, Shadow = g.CastShadow, At = at, Size = aabb.Size.Length(),
                Chunk = Cell(aabb.GetCenter(), ChunkSize), District = Cell(aabb.GetCenter(), DistrictSize), Band = BandOf(g.VisibilityRangeEnd),
            };
            _srcs.Add(s);
            g.Layers = 0; g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;   // the merged copy draws it now
            g.VisibilityChanged += () => { Why("lost: hidden " + DrawCensus_Stem(s.Node)); Lost(s); };
            g.TreeExiting += () => { Why("lost: freed"); Lost(s); };
        }
    }

    /// <summary>The kit fades each block out at size x 25 m (180-3000). Blocks that fade before the near range never get a
    /// far copy; the rest share far meshes per band, each fading at its band's end (0 = never fades).</summary>
    const int Never = -1;
    static int BandOf(float rangeEnd) => rangeEnd <= 0f ? 0 : rangeEnd <= NearRange ? Never : rangeEnd <= 1000f ? 1000 : rangeEnd <= 2000f ? 2000 : 3000;
    static Vector3I FarKey(Src s) => new(s.District.X, s.District.Y, s.Band);

    static string DrawCensus_Stem(Node n) => IsInstanceValid(n) ? Remiris.Playtest.DrawCensus.Stem(n) : "?";

    static Vector2I Cell(Vector3 p, float size) => new(Mathf.FloorToInt(p.X / size), Mathf.FloorToInt(p.Z / size));

    /// <summary>(mesh, transform relative to the node, material per surface) for a source.</summary>
    static List<(Mesh mesh, Transform3D local, Material[] mats)> Meshes(GeometryInstance3D g)
    {
        var o = new List<(Mesh, Transform3D, Material[])>();
        if (g is CsgShape3D c)
        {
            var arr = c.GetMeshes();
            if (arr.Count < 2 || arr[1].AsGodotObject() is not Mesh m || m.GetSurfaceCount() == 0) return o;
            var mats = new Material[m.GetSurfaceCount()];
            for (int i = 0; i < mats.Length; i++) mats[i] = c.MaterialOverride ?? m.SurfaceGetMaterial(i) ?? (c is CsgPrimitive3D p ? MaterialOf(p) : null);
            o.Add((m, Transform3D.Identity, mats));   // the baked mesh is in the node's own space (arr[0] is its local transform)
        }
        else if (g is MeshInstance3D mi && mi.Mesh != null)
        {
            var m = mi.Mesh;
            var mats = new Material[m.GetSurfaceCount()];
            for (int i = 0; i < mats.Length; i++) mats[i] = mi.MaterialOverride ?? mi.GetSurfaceOverrideMaterial(i) ?? m.SurfaceGetMaterial(i);
            o.Add((m, Transform3D.Identity, mats));
        }
        return o;
    }

    static Material MaterialOf(CsgPrimitive3D p) => p switch
    {
        CsgBox3D b => b.Material, CsgCylinder3D cy => cy.Material, CsgSphere3D sp => sp.Material, CsgTorus3D t => t.Material,
        CsgPolygon3D pg => pg.Material, CsgMesh3D cm => cm.Material, _ => null,
    };

    // ------------------------------------------------------------------ Breakable tints
    /// <summary>One chunk's Breakable tints: each piece's overlay colour in one pixel of a small texture, drawn by one
    /// shared pass over the chunk (wet sheen, frost, burning glow, char), so tinted pieces stay merged.</summary>
    sealed class Tints
    {
        const string Code = @"shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_back, shadows_disabled;
uniform sampler2D tints : source_color, filter_nearest;
void fragment() {
    vec4 t = texelFetch(tints, ivec2(int(UV2.y + 0.5), 0), 0);   // v10 perf: the tint slot rides in UV2.y (UV2.x is the palette slot)
    if (t.a < 0.004) { discard; }
    ALBEDO = t.rgb;
    ALPHA = t.a;
}";
        static Shader _shader;
        public readonly ShaderMaterial Pass = new() { RenderPriority = 1 };
        readonly List<BaseMaterial3D> _ovs = new() { null };
        readonly Dictionary<BaseMaterial3D, int> _slot = new();
        Color[] _last;
        Image _img;
        ImageTexture _tex;

        public Tints() { Pass.Shader = _shader ??= new Shader { Code = Code }; }
        public int Slot(BaseMaterial3D ov)
        {
            if (_slot.TryGetValue(ov, out int i)) return i;
            _ovs.Add(ov);
            return _slot[ov] = _ovs.Count - 1;
        }
        public void Finish()
        {
            _img = Image.CreateEmpty(_ovs.Count, 1, false, Image.Format.Rgba8);
            _last = new Color[_ovs.Count];
            for (int i = 1; i < _ovs.Count; i++) { _last[i] = IsInstanceValid(_ovs[i]) ? _ovs[i].AlbedoColor : new Color(0, 0, 0, 0); _img.SetPixel(i, 0, _last[i]); }
            _tex = ImageTexture.CreateFromImage(_img);
            Pass.SetShaderParameter("tints", _tex);
        }
        public void Sync()
        {
            bool any = false;
            for (int i = 1; i < _ovs.Count; i++)
            {
                var c = IsInstanceValid(_ovs[i]) ? _ovs[i].AlbedoColor : new Color(0, 0, 0, 0);
                if (c == _last[i]) continue;
                _last[i] = c; _img.SetPixel(i, 0, c); any = true;
            }
            if (any) _tex.Update(_img);
        }
        /// <summary>Tests: the colour a piece's tint slot shows now.</summary>
        public Color ColourOf(BaseMaterial3D ov) => _slot.TryGetValue(ov, out int i) ? _img.GetPixel(i, 0) : default;
    }

    readonly Dictionary<Vector2I, Tints> _tints = new();
    int _tintFrame;

    /// <summary>Tests: the tint the merged copy shows for a source with this overlay (alpha 0 when it shows none).</summary>
    public Color TintShown(BaseMaterial3D overlay)
    {
        foreach (var t in _tints.Values) { var c = t.ColourOf(overlay); if (c.A > 0f || c != default) return c; }
        return default;
    }

    // ------------------------------------------------------------------ changes after the build
    void Lost(Src s)
    {
        if (s.Gone) return;
        s.Gone = true;
        _dirtyNear.Add(s.Chunk); if (s.Band != Never) _dirtyFar.Add(FarKey(s));
        if (IsInstanceValid(s.Node) && s.Node.IsInsideTree() && !s.Node.IsQueuedForDeletion()) { s.Node.Layers = s.Layers; s.Node.CastShadow = s.Shadow; }   // draws itself again
        SetProcess(true);
    }

    public override void _Process(double delta)
    {
        // a slice of sources a frame: one that moved (a wall slid, a crate pushed) goes back to drawing itself
        int n = _srcs.Count;
        for (int k = 0; k < Math.Min(64, n); k++)
        {
            _checkAt = (_checkAt + 1) % n;
            var s = _srcs[_checkAt];
            if (s.Gone || !IsInstanceValid(s.Node)) continue;
            if (!s.Node.GlobalTransform.IsEqualApprox(s.At)) { Why("lost: moved " + DrawCensus_Stem(s.Node)); Lost(s); }
        }
        if (_dirtyNear.Count > 0 || _dirtyFar.Count > 0) Flush();
        if (++_tintFrame % 3 == 0) foreach (var t in _tints.Values) t.Sync();
        if (_pals.Count > 0 && _tintFrame % 5 == 0)
        {   // a kit colour that changes (a lamp goes dark) reaches its palette: one chunk's palettes every few frames
            _palPoll = (_palPoll + 1) % _pals.Count;
            foreach (var t in System.Linq.Enumerable.ElementAt(_pals.Values, _palPoll)) t.Poll();
        }
    }

    // ------------------------------------------------------------------ building the merged meshes
    void Flush()
    {
        foreach (var c in _dirtyNear) Build(new Vector3I(c.X, c.Y, 0), false);
        foreach (var d in _dirtyFar) Build(d, true);
        _dirtyNear.Clear(); _dirtyFar.Clear();
    }

    void Build(Vector3I cell, bool far)
    {
        var c2 = new Vector2I(cell.X, cell.Y);
        MeshInstance3D old;
        if ((far ? _far.Remove(cell, out old) : _near.Remove(c2, out old)) && IsInstanceValid(old)) old.QueueFree();
        if (!far) _tints.Remove(c2);
        _pals.Remove(cell);
        Rebuilds++;
        List<BodyMerge.ToonPalette> pals = null;
        var palOv = new HashSet<BodyMerge.ToonPalette>();   // v10 perf: palettes of burnable pieces (they carry the tint pass)
        var groups = new Dictionary<string, (SurfaceTool st, Material mat, bool tint)>();
        Tints tints = null;
        foreach (var s in _srcs)
        {
            if (s.Gone || !IsInstanceValid(s.Node)) continue;
            if (far ? s.Band == Never || FarKey(s) != cell || s.Size < FarMinSize : s.Chunk != c2) continue;   // HLOD: small pieces vanish in the distance
            foreach (var (mesh, local, mats) in Meshes(s.Node))
            {
                var xf = s.At * local;
                for (int i = 0; i < mesh.GetSurfaceCount(); i++)
                {
                    var (key, mat, tint, colour) = Shared(mats[i]);
                    mat ??= NoMaterial;   // a surface with no material at all draws with Godot's default; the overlay path duplicates it
                    int ov = 0, pal = -1;
                    if (!tint && !NoPalette && BodyMerge.ToonPalette.Fits(mats[i]))
                    {   // v10 perf (draw calls): burnable pieces (a Breakable's tint pass) share palettes too, their own ones
                        // with the chunk's tint pass; they used to draw every colour as its own surface (city: ~20 a chunk)
                        var sm = (ShaderMaterial)mats[i];
                        bool burn = !far && s.Overlay != null;
                        if (burn) { tints ??= new Tints(); ov = tints.Slot(s.Overlay); }
                        pals ??= new();
                        int pi = pals.FindIndex(t => palOv.Contains(t) == burn && t.SlotIndex(sm) >= 0);
                        if (pi < 0) pi = pals.FindIndex(t => palOv.Contains(t) == burn && !t.Full);
                        if (pi < 0)
                        {
                            var np = new BodyMerge.ToonPalette();
                            if (burn) { palOv.Add(np); np.Mat.NextPass = tints.Pass; }
                            pals.Add(np); pi = pals.Count - 1;
                        }
                        pal = pals[pi].SlotOf(sm);
                        key = "toonpal|" + pi; mat = pals[pi].Mat;
                    }
                    else if (!far && s.Overlay != null)
                    {   // a Breakable: same material, plus the chunk's tint pass, with the piece's tint slot in UV2.y
                        tints ??= new Tints();
                        ov = tints.Slot(s.Overlay);
                        key += "|ov";
                    }
                    if (!groups.TryGetValue(key, out var g))
                    {
                        if (ov > 0 && pal < 0) { mat = (Material)mat.Duplicate(); mat.NextPass = tints.Pass; }
                        g = (new SurfaceTool(), mat, tint);
                        g.st.Begin(Mesh.PrimitiveType.Triangles);
                        groups[key] = g;
                    }
                    Append(g.st, mesh, i, xf, tint ? colour : (Color?)null, pal >= 0 ? pal : 0, pal >= 0, ov);
                }
            }
        }
        if (pals != null) { foreach (var t in pals) t.Finish(); _pals[cell] = pals; }
        if (groups.Count == 0) return;
        var am = new ArrayMesh();
        foreach (var g in groups.Values)
        {
            g.st.Index();
            g.st.Commit(am);
            am.SurfaceSetMaterial(am.GetSurfaceCount() - 1, g.mat);
        }
        var mi = new MeshInstance3D
        {
            Name = (far ? $"Far{cell.Z}_" : "Near_") + cell.X + "_" + cell.Y, Mesh = am,
            CastShadow = far ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On,
        };
        if (far) { mi.VisibilityRangeBegin = NearRange; if (cell.Z > 0) { mi.VisibilityRangeEnd = cell.Z; mi.VisibilityRangeEndMargin = 20f; } }
        else mi.VisibilityRangeEnd = NearRange;
        AddChild(mi);
        if (far) _far[cell] = mi; else _near[c2] = mi;
        if (tints != null) { tints.Finish(); _tints[c2] = tints; }
    }

    /// <summary>Copies one surface into the tool, moved to world space; a shared tint material gets the colour per vertex.</summary>
    static readonly StandardMaterial3D NoMaterial = new();

    internal static void Append(SurfaceTool st, Mesh mesh, int surface, Transform3D xf, Color? colour, int slot = 0, bool slotAlways = false, int tintSlot = 0)
    {
        var a = mesh.SurfaceGetArrays(surface);
        var v = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var nrm = a[(int)Mesh.ArrayType.Normal].VariantType == Variant.Type.Nil ? null : a[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var uv = a[(int)Mesh.ArrayType.TexUV].VariantType == Variant.Type.Nil ? null : a[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        var col = a[(int)Mesh.ArrayType.Color].VariantType == Variant.Type.Nil ? null : a[(int)Mesh.ArrayType.Color].AsColorArray();
        var idx = a[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? null : a[(int)Mesh.ArrayType.Index].AsInt32Array();
        var basis = xf.Basis.Inverse().Transposed();
        int count = idx?.Length ?? v.Length;
        for (int k = 0; k < count; k++)
        {
            int i = idx != null ? idx[k] : k;
            if (nrm != null && i < nrm.Length) st.SetNormal((basis * nrm[i]).Normalized());
            if (uv != null && i < uv.Length) st.SetUV(uv[i]);
            if (colour is Color c) st.SetColor(col != null && i < col.Length ? col[i] * c : c);
            else if (col != null && i < col.Length) st.SetColor(col[i]);
            if (slot > 0 || slotAlways || tintSlot > 0) st.SetUV2(new Vector2(slot, tintSlot));
            st.AddVertex(xf * v[i]);
        }
    }

    /// <summary>Plain colour StandardMaterial3Ds (no textures, opaque) with the same settings share one material that
    /// takes its albedo from the vertices; anything else keeps its own material.</summary>
    (string key, Material mat, bool tint, Color colour) Shared(Material m)
    {
        if (m is StandardMaterial3D s && s.AlbedoTexture == null && s.Transparency == BaseMaterial3D.TransparencyEnum.Disabled
            && !s.VertexColorUseAsAlbedo && s.EmissionEnabled == false && s.NormalTexture == null && s.DetailEnabled == false)
        {
            string key = $"tint|{s.ShadingMode}|{s.Roughness:0.00}|{s.Metallic:0.00}|{s.CullMode}|{s.DiffuseMode}|{s.SpecularMode}|{s.Uv1Triplanar}";
            if (!_shared.TryGetValue(key, out var shared))
            {
                var d = (StandardMaterial3D)s.Duplicate();
                d.AlbedoColor = Colors.White;
                d.VertexColorUseAsAlbedo = true;
                d.VertexColorIsSrgb = true;
                _shared[key] = shared = d;
            }
            return (key, shared, true, s.AlbedoColor);
        }
        return ("mat|" + (m?.GetInstanceId() ?? 0), m, false, Colors.White);
    }
}
