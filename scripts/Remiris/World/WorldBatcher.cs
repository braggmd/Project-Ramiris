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
    // 12/16 (world home): sources by chunk and by far key, so a chunk's build reads its own sources, not all 15,000
    readonly Dictionary<Vector2I, List<Src>> _byChunk = new();
    readonly Dictionary<Vector3I, List<Src>> _byFar = new();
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
    /// <summary>The first merge's time (collect and build), and the vertices written by every build so far.</summary>
    public int FirstBuildMs { get; private set; }
    public long Vertices { get; private set; }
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
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Collect();
        long collectMs = sw.ElapsedMilliseconds;
        foreach (var s in _srcs) { _dirtyNear.Add(s.Chunk); if (s.Band != Never) _dirtyFar.Add(FarKey(s)); }
        Flush();
        FirstBuildMs = (int)sw.ElapsedMilliseconds;
        if (OS.GetCmdlineUserArgs().Contains("--batch-debug")) GD.Print($"[batch] {Sources} sources -> {NearMeshes} near chunks, {FarMeshes} far districts in {FirstBuildMs} ms (collect {collectMs} ms, {Vertices} vertices); skipped: " + string.Join(", ", Skipped.OrderByDescending(kv => kv.Value).Take(12).Select(kv => $"{kv.Key} {kv.Value}")));
    }

    // ------------------------------------------------------------------ what is static
    static bool Moving(Node n) => n is RigidBody3D or CharacterBody3D or AnimatableBody3D or VehicleBody3D or Skeleton3D or AnimationPlayer or PathFollow3D;

    bool Static(GeometryInstance3D g)
    {
        if (g.IsInGroup("no_batch") || !g.IsVisibleInTree()) return false;
        if (g.Layers == 0) { Why("hidden (layers 0)"); return false; }   // v10 art: a greybox box hidden under its art keeps its collision only; merging it would draw it again
        if (g.CastShadow == GeometryInstance3D.ShadowCastingSetting.ShadowsOnly) { Why("shadow only"); return false; }   // 12/31: StaticBatcher's shadow shapes were merged and drawn, as plain white walls
        if (g is CsgShape3D c && (c.GetParent() is CsgShape3D || !c.IsRootShape())) return false;
        if (g is MeshInstance3D mi && (mi.Mesh == null || mi.Skin != null || mi.GetNodeOrNull<Skeleton3D>(mi.Skeleton) != null)) return false;
        if (g is not (CsgShape3D or MeshInstance3D)) { Why(g.GetClass()); return false; }
        if (g.GetScript().VariantType != Variant.Type.Nil) { Why("own script"); return false; }
        if (g.Transparency > 0f || g.VisibilityRangeBegin > 0f) { Why("transparent or range-begin"); return false; }
        for (Node n = g; n != null && n != _root; n = n.GetParent())
            if (LightPart(n.Name)) { Why("light part"); return false; }   // 12/11: a lamp that goes out re-merged its whole 128 m chunk (0.1-0.5 s each)
        for (Node n = g.GetParent(); n != null && n != _root; n = n.GetParent())
        {
            string why = AncestorBlock(n);
            if (why.Length > 0) { Why(why); return false; }
        }
        return true;
    }

    /// <summary>Why an ancestor keeps its children out of the merge ("" = it doesn't), worked out once per node per collect.
    /// 12/16 (world home): Animated() lists a node's children, and the region kit holds about 10,000, so asking it again for
    /// each of its 15,000 sources made the open world's first merge take 7 s.</summary>
    readonly Dictionary<ulong, string> _ancestorWhy = new();
    string AncestorBlock(Node n)
    {
        ulong id = n.GetInstanceId();
        if (_ancestorWhy.TryGetValue(id, out var why)) return why;
        why = Moving(n) || n.IsInGroup("no_batch") || n.IsInGroup("player") || n.IsInGroup("enemy") ? "moving:" + n.GetClass()
            : Animated(n) ? "animated model"   // 12/11 crash bot: a posed figure (glb Root/Hips/...) moved its limbs and re-merged its chunk every frame (0.5-2 s stalls)
            : n.GetScript().VariantType != Variant.Type.Nil && !Container(n) ? "script:" + n.GetType().Name   // a scripted object (door, foe, pickup) owns its looks
            : "";
        _ancestorWhy[id] = why;
        return why;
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
        _ancestorWhy.Clear();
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
            if (!_byChunk.TryGetValue(s.Chunk, out var inChunk)) _byChunk[s.Chunk] = inChunk = new();
            inChunk.Add(s);
            LayerSwap.Set(g, 0); g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;   // the merged copy draws it now
            // 12/16: only the block itself (or a part of the level under the batcher) hidden counts. When the whole level is
            // hidden (WorldHome.SetAway while the player is in a pocket place) the merged copies hide with it; counting
            // that as lost un-merged the entire world on the first trip to the Festival or a labyrinth, for good.
            g.VisibilityChanged += () => { if (s.Gone || !HiddenOnItsOwn(g)) return; Why("lost: hidden " + DrawCensus_Stem(s.Node)); Lost(s); };
            g.TreeExiting += () => { Why("lost: freed"); Lost(s); };
        }
        _ancestorWhy.Clear();
        // 12/31: a far copy shows by the distance to the middle of its cell, a near one to the middle of its chunk. With 512 m cells the two did not meet: whatever
        // stood over 260 m off in the player's own cell had neither, so from the city's north the Citadel hung in the air. Crowded cells have a far copy per chunk
        var crowded = _srcs.GroupBy(s => s.District).Where(g => g.Count() > CrowdedCell).Select(g => g.Key).ToHashSet(); if (GapTest) crowded.Clear();
        foreach (var s in _srcs) if (crowded.Contains(s.District)) { s.District = s.Chunk + PerChunk; if (s.Band != Never) s.Band = 0; }   // one draw a chunk: the haze has the rest
        foreach (var s in _srcs) if (s.Band != Never) { var fk = FarKey(s); if (!_byFar.TryGetValue(fk, out var inFar)) _byFar[fk] = inFar = new(); inFar.Add(s); }
    }

    /// <summary>The kit fades each block out at size x 25 m (180-3000). Blocks that fade before the near range never get a
    /// far copy; the rest share far meshes per band, each fading at its band's end (0 = never fades).</summary>
    const int Never = -1;
    static int BandOf(float rangeEnd) => rangeEnd <= 0f ? 0 : rangeEnd <= NearRange ? Never : rangeEnd <= 1000f ? 1000 : 0;   // 12/30: two bands (there were four): a far copy is one draw a band now, and the haze has the rest
    const int CrowdedCell = 150; static readonly Vector2I PerChunk = new(100000, 100000);   // PROTOTYPE
    static bool GapTest => OS.GetCmdlineUserArgs().Contains("--far-gaps");
    static Vector3I FarKey(Src s) => new(s.District.X, s.District.Y, s.Band);

    bool HiddenOnItsOwn(GeometryInstance3D g) => !g.Visible || IsInsideTree() && IsVisibleInTree() && g.IsInsideTree() && !g.IsVisibleInTree();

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
        if (IsInstanceValid(s.Node) && s.Node.IsInsideTree() && !s.Node.IsQueuedForDeletion()) { LayerSwap.Set(s.Node, s.Layers); s.Node.CastShadow = s.Shadow; }   // draws itself again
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
        Acc.Cache.Clear();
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
        var groups = new Dictionary<string, (Acc st, Material mat, bool tint)>();
        Tints tints = null;
        var sheet = far && !Skyline.Off ? new Skyline.Sheet() : null;   // 12/30: a far copy is one surface, whatever it is made of
        var bucket = far ? _byFar.GetValueOrDefault(cell) : _byChunk.GetValueOrDefault(c2);
        foreach (var s in (IEnumerable<Src>)bucket ?? Array.Empty<Src>())
        {
            if (s.Gone || !IsInstanceValid(s.Node)) continue;
            if (far ? s.Band == Never || FarKey(s) != cell || s.Size < FarMinSize : s.Chunk != c2) continue;   // HLOD: small pieces vanish in the distance
            foreach (var (mesh, local, mats) in Meshes(s.Node))
            {
                var xf = s.At * local;
                for (int i = 0; i < mesh.GetSurfaceCount(); i++)
                {
                    if (far && mats[i]?.ResourceName == Skyline.MarkName) continue;
                    if (sheet != null)
                    {
                        var f = Acc.Read(mesh, i);
                        if (sheet.Take(mats[i], xf, f.V, f.N, f.C, f.I)) { Vertices += f.V.Length; continue; }
                    }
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
                        g = (new Acc(), mat, tint);
                        groups[key] = g;
                    }
                    Vertices += g.st.Append(mesh, i, xf, tint ? colour : (Color?)null, pal >= 0 ? pal : 0, pal >= 0, ov);
                }
            }
        }
        if (pals != null) { foreach (var t in pals) t.Finish(); _pals[cell] = pals; }
        if (groups.Count == 0 && (sheet?.Vertices ?? 0) == 0) return;
        var am = new ArrayMesh();
        sheet?.Commit(am);
        foreach (var g in groups.Values)
        {
            g.st.Commit(am);
            am.SurfaceSetMaterial(am.GetSurfaceCount() - 1, g.mat);
        }
        var mi = new MeshInstance3D
        {
            Name = (far ? $"Far{cell.Z}_" : "Near_") + cell.X + "_" + cell.Y, Mesh = am,
            CastShadow = far ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On,
        };
        if (far) { mi.VisibilityRangeBegin = cell.X > 50000 ? NearRange - 12f : NearRange; if (cell.Z > 0) { mi.VisibilityRangeEnd = cell.Z; mi.VisibilityRangeEndMargin = 20f; } }
        else mi.VisibilityRangeEnd = NearRange;
        AddChild(mi);
        if (far) _far[cell] = mi; else _near[c2] = mi;
        if (tints != null) { tints.Finish(); _tints[c2] = tints; }
    }

    static readonly Dictionary<string, Material> _loose = new();
    /// <summary>12/29 (rebuilding districts): merge what stands under one node now, for scenery built or changed during
    /// play. The pieces are freed; the merged mesh is added under <paramref name="root"/> with an optional overlay. Plain
    /// colours share a material as in the chunks. Keep the root in "no_batch", or the chunks would take it too.</summary>
    public static MeshInstance3D MergeUnder(Node3D root, Material overlay = null, float range = 450f)
    {
        var groups = new Dictionary<string, (Acc acc, Material mat)>(); var pals = new List<BodyMerge.ToonPalette>();
        var into = root.GlobalTransform.AffineInverse();
        foreach (var n in root.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (n is not MeshInstance3D m || m.Mesh == null || !m.IsVisibleInTree()) continue;
            for (int i = 0; i < m.Mesh.GetSurfaceCount(); i++)
            {
                var own = m.GetActiveMaterial(i) ?? NoMaterial;
                var (key, mat, tint, colour) = SharedIn(_loose, own);
                int slot = -1;
                if (!tint && BodyMerge.ToonPalette.Fits(own))
                {   // 12/30: kit pieces share a palette here too, as in the chunks: a lane's lamps, stalls and barrels were 40 colours and 40 draws
                    var sm = (ShaderMaterial)own;
                    int at = pals.FindIndex(t => t.SlotIndex(sm) >= 0);
                    if (at < 0) at = pals.FindIndex(t => !t.Full);
                    if (at < 0) { pals.Add(new BodyMerge.ToonPalette()); at = pals.Count - 1; }
                    slot = pals[at].SlotOf(sm); key = "toonpal|" + at; mat = pals[at].Mat;
                }
                if (!groups.TryGetValue(key, out var g)) groups[key] = g = (new Acc(), mat);
                g.acc.Append(m.Mesh, i, into * m.GlobalTransform, tint ? colour : null, Mathf.Max(slot, 0), slot >= 0, 0);
            }
            m.Visible = false; m.QueueFree();
        }
        Acc.Cache.Clear();
        if (groups.Count == 0) return null;
        foreach (var t in pals) t.Finish();
        var am = new ArrayMesh();
        foreach (var (acc, mat) in groups.Values) { acc.Commit(am); am.SurfaceSetMaterial(am.GetSurfaceCount() - 1, mat); }
        var one = new MeshInstance3D { Name = "Merged", Mesh = am, MaterialOverlay = overlay, VisibilityRangeEnd = range };
        root.AddChild(one);
        return one;
    }

    /// <summary>12/31: the same mesh with every plain toon colour on one palette surface, for something drawn many times over (the
    /// woods and wayside plants: a tree of four colours was four draws in every cell of the map).</summary>
    public static ArrayMesh Compact(Mesh mesh)
    {
        var groups = new Dictionary<string, (Acc acc, Material mat)>(); var pals = new List<BodyMerge.ToonPalette>();
        for (int i = 0; i < mesh.GetSurfaceCount(); i++)
        {
            var own = mesh.SurfaceGetMaterial(i); string key = "own|" + i; var mat = own; int slot = -1;
            if (own != null && BodyMerge.ToonPalette.Fits(own))
            {
                var sm = (ShaderMaterial)own; int at = pals.FindIndex(t => t.SlotIndex(sm) >= 0); if (at < 0) at = pals.FindIndex(t => !t.Full);
                if (at < 0) { pals.Add(new BodyMerge.ToonPalette()); at = pals.Count - 1; }
                slot = pals[at].SlotOf(sm); key = "toonpal|" + at; mat = pals[at].Mat;
            }
            if (!groups.TryGetValue(key, out var g)) groups[key] = g = (new Acc(), mat);
            g.acc.Append(mesh, i, Transform3D.Identity, null, Mathf.Max(slot, 0), slot >= 0, 0);
        }
        Acc.Cache.Clear(); foreach (var t in pals) t.Finish();
        var am = new ArrayMesh(); foreach (var (acc, mat) in groups.Values) { acc.Commit(am); if (mat != null) am.SurfaceSetMaterial(am.GetSurfaceCount() - 1, mat); }
        return am;
    }

    /// <summary>12/16 (world home): one merged surface built in plain arrays. The SurfaceTool took one engine call per
    /// vertex attribute and then re-indexed the lot: the open world's 7.5 million vertices took 6 s. The source surfaces'
    /// own indices are kept (offset), and a channel only some sources carry is filled with a neutral value for the rest.</summary>
    sealed class Acc
    {
        readonly List<Vector3> _v = new(), _n = new();
        readonly List<Vector2> _uv = new(), _uv2 = new();
        readonly List<Color> _c = new();
        readonly List<int> _i = new();
        bool _hasN, _hasUv, _hasUv2, _hasC;

        /// <summary>A surface's arrays, read from the engine once per flush (kit pieces share their meshes).</summary>
        public sealed record Surf(Vector3[] V, Vector3[] N, Vector2[] Uv, Color[] C, int[] I);
        public static readonly Dictionary<(ulong, int), Surf> Cache = new();
        public static Surf Read(Mesh mesh, int surface)
        {
            var key = (mesh.GetInstanceId(), surface);
            if (Cache.TryGetValue(key, out var s)) return s;
            var a = mesh.SurfaceGetArrays(surface);
            s = new Surf(a[(int)Mesh.ArrayType.Vertex].AsVector3Array(),
                a[(int)Mesh.ArrayType.Normal].VariantType == Variant.Type.Nil ? null : a[(int)Mesh.ArrayType.Normal].AsVector3Array(),
                a[(int)Mesh.ArrayType.TexUV].VariantType == Variant.Type.Nil ? null : a[(int)Mesh.ArrayType.TexUV].AsVector2Array(),
                a[(int)Mesh.ArrayType.Color].VariantType == Variant.Type.Nil ? null : a[(int)Mesh.ArrayType.Color].AsColorArray(),
                a[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? null : a[(int)Mesh.ArrayType.Index].AsInt32Array());
            System.GC.KeepAlive(a); Cache[key] = s;
            return s;
        }

        public int Append(Mesh mesh, int surface, Transform3D xf, Color? colour, int slot, bool slotAlways, int tintSlot)
        {
            var (v, nrm, uv, col, idx) = Read(mesh, surface);
            var basis = xf.Basis.Inverse().Transposed();
            bool hasN = nrm != null && nrm.Length >= v.Length, hasUv = uv != null && uv.Length >= v.Length, hasC = colour != null || col != null && col.Length >= v.Length;
            bool hasUv2 = slot > 0 || slotAlways || tintSlot > 0;
            int at = _v.Count;
            if (hasN && !_hasN) { for (int k = _n.Count; k < at; k++) _n.Add(Vector3.Up); _hasN = true; }
            if (hasUv && !_hasUv) { for (int k = _uv.Count; k < at; k++) _uv.Add(Vector2.Zero); _hasUv = true; }
            if (hasC && !_hasC) { for (int k = _c.Count; k < at; k++) _c.Add(Colors.White); _hasC = true; }
            if (hasUv2 && !_hasUv2) { for (int k = _uv2.Count; k < at; k++) _uv2.Add(Vector2.Zero); _hasUv2 = true; }
            var slots = new Vector2(slot, tintSlot);
            for (int i = 0; i < v.Length; i++)
            {
                _v.Add(xf * v[i]);
                if (_hasN) _n.Add(hasN ? (basis * nrm[i]).Normalized() : Vector3.Up);
                if (_hasUv) _uv.Add(hasUv ? uv[i] : Vector2.Zero);
                if (_hasC) _c.Add(colour is Color c ? (col != null && i < col.Length ? col[i] * c : c) : col != null && i < col.Length ? col[i] : Colors.White);
                if (_hasUv2) _uv2.Add(hasUv2 ? slots : Vector2.Zero);
            }
            int count = idx?.Length ?? v.Length;
            if (idx != null) foreach (int i in idx) _i.Add(at + i);
            else for (int k = 0; k < v.Length; k++) _i.Add(at + k);
            return count;
        }

        public void Commit(ArrayMesh am)
        {
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = _v.ToArray();
            if (_hasN) arrays[(int)Mesh.ArrayType.Normal] = _n.ToArray();
            if (_hasUv) arrays[(int)Mesh.ArrayType.TexUV] = _uv.ToArray();
            if (_hasUv2) arrays[(int)Mesh.ArrayType.TexUV2] = _uv2.ToArray();
            if (_hasC) arrays[(int)Mesh.ArrayType.Color] = _c.ToArray();
            arrays[(int)Mesh.ArrayType.Index] = _i.ToArray();
            am.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays); System.GC.KeepAlive(arrays);
        }
    }

    /// <summary>Copies one surface into the tool, moved to world space; a shared tint material gets the colour per vertex.</summary>
    static readonly StandardMaterial3D NoMaterial = new();

    internal static int Append(SurfaceTool st, Mesh mesh, int surface, Transform3D xf, Color? colour, int slot = 0, bool slotAlways = false, int tintSlot = 0)
    {
        var a = mesh.SurfaceGetArrays(surface);
        var v = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var nrm = a[(int)Mesh.ArrayType.Normal].VariantType == Variant.Type.Nil ? null : a[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var uv = a[(int)Mesh.ArrayType.TexUV].VariantType == Variant.Type.Nil ? null : a[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        var col = a[(int)Mesh.ArrayType.Color].VariantType == Variant.Type.Nil ? null : a[(int)Mesh.ArrayType.Color].AsColorArray();
        var idx = a[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? null : a[(int)Mesh.ArrayType.Index].AsInt32Array(); System.GC.KeepAlive(a);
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
        return count;
    }

    /// <summary>Plain colour StandardMaterial3Ds (no textures, opaque) with the same settings share one material that
    /// takes its albedo from the vertices; anything else keeps its own material.</summary>
    (string key, Material mat, bool tint, Color colour) Shared(Material m) => SharedIn(_shared, m);
    static (string key, Material mat, bool tint, Color colour) SharedIn(Dictionary<string, Material> shares, Material m)
    {
        if (m is StandardMaterial3D s && s.AlbedoTexture == null && s.Transparency == BaseMaterial3D.TransparencyEnum.Disabled
            && !s.VertexColorUseAsAlbedo && s.EmissionEnabled == false && s.NormalTexture == null && s.DetailEnabled == false)
        {
            string key = $"tint|{s.ShadingMode}|{s.Roughness:0.00}|{s.Metallic:0.00}|{s.CullMode}|{s.DiffuseMode}|{s.SpecularMode}|{s.Uv1Triplanar}";
            if (!shares.TryGetValue(key, out var shared))
            {
                var d = (StandardMaterial3D)s.Duplicate();
                d.AlbedoColor = Colors.White;
                d.VertexColorUseAsAlbedo = true;
                d.VertexColorIsSrgb = true;
                shares[key] = shared = d;
            }
            return (key, shared, true, s.AlbedoColor);
        }
        return ("mat|" + (m?.GetInstanceId() ?? 0), m, false, Colors.White);
    }
}
