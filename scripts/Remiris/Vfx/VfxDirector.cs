using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Godot;
using Remiris.Core;

namespace Remiris.Vfx;

/// <summary>v9 VFX (12/03): builds the art thread's effects from the spec (VfxSpec, the three toon-band shaders in
/// res://vfx/) and keeps them inside the spec's caps:
/// - Pools: each effect has at most "Max live" emitters (Inst, doubled in a boss arena). A one-shot past the cap reuses the
///   oldest; a running effect (fire, steam, live water) is given to the sources nearest the camera, the rest get none.
/// - Lights: the nearest 6 fires in view get a light (fire rows: ground fires, burning buildings, burning bodies); every
///   other effect light (Volt strobes, flashes, Dawnlight) shares 2 more, by priority and then distance. No effect light
///   casts shadows.
/// - Particles: amount_ratio 1.0 on PC, 0.6 split screen, 0.5 on a Deck; the live total stays under the preset's cap
///   (3000 / 1800 / 1500) by stopping the farthest running emitters.
/// The 1.5 ms GPU budget is measured by --vfx-bench on a real GPU (VfxBench); the caps above are what hold it.</summary>
public partial class VfxDirector : Node3D
{
    public static VfxDirector Instance { get; private set; }
    public static bool SplitScreen, BossArena;
    static bool? _deck;
    /// <summary>The Deck preset (asked once; tests may set it).</summary>
    public static bool Deck { get => _deck ??= Remiris.Platform.DeckSupport.IsDeck(); set => _deck = value; }
    public static float AmountRatio => Deck ? 0.5f : SplitScreen ? 0.6f : Mathf.Clamp(Remiris.World.ElementView.ParticleRatio, 0.1f, 1f);
    public static int LiveCap => Deck ? VfxSpec.LiveDeck : SplitScreen || Remiris.World.ElementView.ParticleRatio < 1f ? VfxSpec.LiveSplit : VfxSpec.LivePc;
    /// <summary>Fire light nodes made: the co-op split view shares 8 (4 nearest each player); solo uses ElementView.LightCap (6).</summary>
    public const int FireLightPool = 8;

    public sealed class Slot { public GpuParticles3D P; public VfxRow Row; public float Age; public bool Busy; public bool Capped; }
    readonly Dictionary<string, List<Slot>> _pools = new();
    readonly Dictionary<string, Material> _mats = new();

    sealed class LightAsk { public Vector3 At; public VfxRow Row; public float Until; public int Priority; public Color? Tint; }
    readonly Dictionary<string, LightAsk> _fireAsks = new(), _otherAsks = new();
    readonly List<OmniLight3D> _fireLights = new(), _otherLights = new();
    float _t, _clock;
    int _asked;

    public int FireLightsOn => _fireLights.Count(l => l.Visible);
    public int OtherLightsOn => _otherLights.Count(l => l.Visible);
    public IEnumerable<Vector3> FireLightSpots => _fireLights.Where(l => l.Visible).Select(l => l.GlobalPosition);
    public int Played { get; private set; }

    /// <summary>12/13 flair round 5 (Oriid 12/04: wind carries fire): flame, smoke, embers and steam lean and drift
    /// downwind. Adds the wind sideways onto each pooled emitter's gravity (its own up/down pull is kept). Returns how
    /// many emitters it bent.</summary>
    public int Lean(Vector2 wind)
    {
        int n = 0;
        foreach (var (id, slots) in _pools)
        {
            float k = id.Contains("embers") ? 3f : id.Contains("smoke") ? 2.2f : id.Contains("fire") || id.Contains("burn") ? 1.6f : id.Contains("steam") ? 1.8f : 0f;
            if (k <= 0f) continue;
            foreach (var sl in slots)
            {
                if (sl.P?.ProcessMaterial is not ParticleProcessMaterial pm) continue;
                pm.Gravity = new Vector3(wind.X * k, pm.Gravity.Y, wind.Y * k);
                n++;
            }
        }
        LeanedWind = wind;
        return n;
    }
    public Vector2 LeanedWind { get; private set; }

    public override void _EnterTree() => Instance = this;
    public override void _ExitTree() { if (Instance == this) Instance = null; }

    public override void _Ready()
    {
        if (!VfxSpec.Loaded) VfxSpec.Load();
        for (int i = 0; i < FireLightPool; i++) _fireLights.Add(NewLight("FireLight" + i));
        for (int i = 0; i < VfxSpec.OtherLights; i++) _otherLights.Add(NewLight("EffectLight" + i));
        Remiris.World.ElementWorld.Reacted += OnReacted;
    }

    OmniLight3D NewLight(string name)
    {
        var l = new OmniLight3D { Name = name, ShadowEnabled = false, Visible = false };
        AddChild(l);
        return l;
    }

    // ------------------------------------------------------------------ the camera
    Vector3? _viewOverride;
    /// <summary>Where distances are measured from: the current 3D camera (tests may pin it).</summary>
    public Vector3 ViewAt
    {
        get => _viewOverride ?? GetViewport()?.GetCamera3D()?.GlobalPosition ?? Vector3.Zero;
        set => _viewOverride = value;
    }
    public void ClearViewOverride() => _viewOverride = null;

    // ------------------------------------------------------------------ building an effect
    public Material MaterialFor(VfxRow r)
    {
        if (_mats.TryGetValue(r.Id, out var m)) return m;
        var sm = new ShaderMaterial { Shader = EngineCalls.Load<Shader>($"res://vfx/vfx_band_{r.Shader}.gdshader") };
        sm.SetShaderParameter("core_color", r.Ramp[0]);
        sm.SetShaderParameter("mid_color", r.Ramp[1]);
        sm.SetShaderParameter("edge_color", r.Ramp[2]);
        sm.SetShaderParameter("glow_boost", r.Shader == "add" ? 1.6f : 1f);
        sm.SetShaderParameter("shape_tex", VfxMasks.Get(r.Shape));
        return _mats[r.Id] = sm;
    }

    static float Num(string s, string pattern, float or)
    {
        var m = Regex.Match(s, pattern);
        return m.Success && float.TryParse(m.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : or;
    }

    /// <summary>A fresh emitter for a row (not yet in the tree).</summary>
    public GpuParticles3D Make(VfxRow r)
    {
        var pm = new ParticleProcessMaterial { Gravity = Vector3.Zero, ScaleMin = r.SizeMin, ScaleMax = r.SizeMax, Color = Colors.White };
        // where: sphere rN, box AxBxC, surface patch AxB, ring rN, cylinder rN hM, point; anything on a piece's mesh is a box
        // the caller sizes (Play's extents)
        string e = r.Emit;
        if (e.StartsWith("sphere") || e.StartsWith("above the fire")) { pm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere; pm.EmissionSphereRadius = Num(e, @"r([\d.]+)", 0.3f); }
        else if (Regex.Match(e, @"([\d.]+)x([\d.]+)x([\d.]+)") is { Success: true } b)
        { pm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box; pm.EmissionBoxExtents = new Vector3(F(b.Groups[1].Value), F(b.Groups[2].Value), F(b.Groups[3].Value)) * 0.5f; }
        else if (Regex.Match(e, @"patch ([\d.]+)x([\d.]+)") is { Success: true } pa)
        { pm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box; pm.EmissionBoxExtents = new Vector3(F(pa.Groups[1].Value) * 0.5f, 0.05f, F(pa.Groups[2].Value) * 0.5f); }
        else if (e.StartsWith("ring r")) { pm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Ring; pm.EmissionRingRadius = Num(e, @"r([\d.]+)", 1f); pm.EmissionRingInnerRadius = pm.EmissionRingRadius * 0.9f; pm.EmissionRingHeight = 0.1f; pm.EmissionRingAxis = Vector3.Up; }
        else if (e.StartsWith("cylinder")) { pm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box; float cr = Num(e, @"r([\d.]+)", 1f); pm.EmissionBoxExtents = new Vector3(cr, Num(e, @"h([\d.]+)", 2f) * 0.5f, cr); }
        else if (e is "point" or "contact point" or "from the fire emitter") pm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Point;
        else { pm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box; pm.EmissionBoxExtents = new Vector3(0.5f, 0.3f, 0.5f); }

        // how it moves
        string mo = r.Motion;
        float speed = Num(mo, @"([\d.]+) m/s", 0f);
        if (mo.StartsWith("up") || mo.StartsWith("grow")) { pm.Direction = Vector3.Up; pm.Spread = 12f; }
        else if (mo.StartsWith("fall") || mo.StartsWith("drift down") || mo.StartsWith("drip") || mo.StartsWith("hang")) { pm.Direction = Vector3.Down; pm.Spread = 8f; if (speed == 0f) pm.Gravity = new Vector3(0, -2f, 0); }
        else if (mo.StartsWith("burst") || mo.StartsWith("out") || mo.StartsWith("fan")) { pm.Direction = Vector3.Up; pm.Spread = mo.StartsWith("fan") ? Num(mo, @"fan ([\d.]+)", 90f) * 0.5f : 180f; }
        else if (mo.StartsWith("to the") || e.Contains("inward")) { pm.RadialAccelMin = pm.RadialAccelMax = -Mathf.Max(1.5f, speed) * 2f; }
        if (speed > 0f) { pm.InitialVelocityMin = speed * 0.8f; pm.InitialVelocityMax = speed * 1.2f; }
        if (mo.Contains("gravity")) pm.Gravity = new Vector3(0, Num(mo, @"gravity (-?[\d.]+)", -9.8f), 0);
        else if (mo.StartsWith("burst") || mo.Contains(", gravity")) pm.Gravity = new Vector3(0, -9.8f, 0);
        if (mo.Contains("turbulence")) { pm.TurbulenceEnabled = true; float tb = Num(mo, @"turbulence ([\d.]+)", 0.5f); pm.TurbulenceInfluenceMin = tb * 0.15f; pm.TurbulenceInfluenceMax = tb * 0.3f; pm.TurbulenceNoiseStrength = 1f + tb; }
        if (mo.Contains("drag")) pm.DampingMin = pm.DampingMax = Num(mo, @"drag ([\d.]+)", 1f);
        if (mo.Contains("spin") || r.Shape is "shard" or "flake") { pm.AngleMin = -180f; pm.AngleMax = 180f; pm.AngularVelocityMin = -240f; pm.AngularVelocityMax = 240f; }
        float grow = Num(mo, @"grows x([\d.]+)", 1f);
        if (grow > 1f)
        {
            var c = new Curve { MaxValue = grow };
            c.AddPoint(new Vector2(0f, 1f)); c.AddPoint(new Vector2(1f, grow));
            pm.ScaleCurve = new CurveTexture { Curve = c };
        }
        // alpha over life: 0 to 1 in the first 10 %, held, 1 to 0 over the last 40 % (the shader reads it as life)
        var ac = new Curve();
        ac.AddPoint(new Vector2(0f, 0f)); ac.AddPoint(new Vector2(0.1f, 1f)); ac.AddPoint(new Vector2(0.6f, 1f)); ac.AddPoint(new Vector2(1f, 0f));
        pm.AlphaCurve = new CurveTexture { Curve = ac };

        var quad = new QuadMesh { Size = Vector2.One };
        quad.SurfaceSetMaterial(0, MaterialFor(r));
        var p = new GpuParticles3D
        {
            Name = "Fx_" + r.Id, Amount = Mathf.Max(1, r.Amount), Lifetime = Mathf.Max(0.05f, r.Life), ProcessMaterial = pm, DrawPass1 = quad,
            OneShot = r.OneShot, Explosiveness = r.OneShot ? 0.9f : 0f, LocalCoords = false, AmountRatio = AmountRatio, Emitting = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityAabb = new Aabb(new Vector3(-8, -4, -8), new Vector3(16, 16, 16)),
        };
        return p;

        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    }

    List<Slot> Pool(VfxRow r) => _pools.TryGetValue(r.Id, out var l) ? l : _pools[r.Id] = new List<Slot>();
    public int Cap(VfxRow r) => Mathf.Max(1, r.Inst) * (BossArena ? 2 : 1);

    Slot Take(VfxRow r, bool recycle)
    {
        var pool = Pool(r);
        var free = pool.FirstOrDefault(s => !s.Busy);
        if (free == null && pool.Count < Cap(r))
        {
            free = new Slot { P = Make(r), Row = r };
            AddChild(free.P);
            pool.Add(free);
        }
        if (free == null && recycle) free = pool.OrderByDescending(s => s.Age).First();   // the oldest goes
        return free;
    }

    static void Shape(GpuParticles3D p, Vector3? extents)
    {
        if (extents is not { } x || p.ProcessMaterial is not ParticleProcessMaterial pm || pm.EmissionShape != ParticleProcessMaterial.EmissionShapeEnum.Box) return;
        pm.EmissionBoxExtents = new Vector3(Mathf.Max(0.1f, x.X), Mathf.Max(0.05f, x.Y), Mathf.Max(0.1f, x.Z));
    }

    /// <summary>Play a one-shot effect here (recycles the oldest of its kind past the cap). Its light, if any, asks for
    /// one of the shared lights (fire rows ask for a fire light) for its flash time.</summary>
    public GpuParticles3D Play(string id, Vector3 at, Vector3? extents = null, int lightPriority = 1, Color? tint = null)
    {
        var r = VfxSpec.Get(id);
        if (r == null) return null;
        var s = Take(r, recycle: true);
        s.Busy = true; s.Age = 0f; s.Capped = false;
        s.P.GlobalPosition = at;
        Shape(s.P, extents);
        Tint(s.P, tint);
        s.P.AmountRatio = AmountRatio;
        s.P.Restart();
        s.P.Emitting = true;
        Played++;
        if (r.HasLight)
        {
            float secs = r.FlashSeconds > 0f ? r.FlashSeconds : Mathf.Max(0.2f, r.Life);
            if (r.FireLight) FireLight("play:" + s.GetHashCode(), at, r, secs, tint);
            else EffectLight("play:" + s.GetHashCode(), at, r, lightPriority, secs, tint);
        }
        return s.P;
    }

    /// <summary>A running effect on these spots (nearest the camera first, up to the cap; the rest get none). Call it
    /// whenever the sources change; spots that drop out stop emitting. Returns how many got an emitter.</summary>
    public int Hold(string id, IReadOnlyList<Vector3> spots, IReadOnlyList<Vector3> extents = null, IReadOnlyList<Color> tints = null)
    {
        var r = VfxSpec.Get(id);
        if (r == null) return 0;
        var pool = Pool(r);
        var view = ViewAt;
        var order = Enumerable.Range(0, spots.Count).OrderBy(i => spots[i].DistanceSquaredTo(view)).Take(Cap(r)).ToList();
        // keep an emitter on a spot it already covers (no restart flicker); hand the rest out
        var used = new HashSet<Slot>();
        var left = new List<int>();
        foreach (var i in order)
        {
            var near = pool.Where(s => s.Busy && !used.Contains(s) && s.P.GlobalPosition.DistanceTo(spots[i]) < 1.5f).FirstOrDefault();
            if (near != null) { used.Add(near); near.P.GlobalPosition = spots[i]; Shape(near.P, extents?[i]); Tint(near.P, tints?[i]); continue; }
            left.Add(i);
        }
        foreach (var s in pool.Where(s => s.Busy && !used.Contains(s)).ToList()) { s.Busy = false; s.P.Emitting = false; }
        foreach (var i in left)
        {
            var s = Take(r, recycle: false);
            if (s == null) break;
            s.Busy = true; s.Age = 0f; s.Capped = false; used.Add(s);
            s.P.GlobalPosition = spots[i];
            Shape(s.P, extents?[i]);
            Tint(s.P, tints?[i]);
            s.P.AmountRatio = AmountRatio;
            s.P.Emitting = true;
        }
        return used.Count;
    }

    /// <summary>Heat and voltage (12/04): tint an emitter (fire by temperature, arcs by level); null = as authored.</summary>
    static void Tint(GpuParticles3D p, Color? tint)
    {
        if (p.ProcessMaterial is ParticleProcessMaterial pm) pm.Color = tint ?? Colors.White;
    }

    public int Active(string id) => _pools.TryGetValue(id, out var l) ? l.Count(s => s.Busy && s.P.Emitting) : 0;
    /// <summary>The effects the element world plays by itself (ground and building fires, steam, live water and metal,
    /// shatters, blasts and the destruction stages).</summary>
    public static readonly string[] WorldIds =
    {
        "fx_fire_s", "fx_fire_m", "fx_fire_l", "fx_sludge_burn", "fx_embers", "fx_smoke_fire", "fx_steam", "fx_live_water", "fx_volt_arc",
        "fx_ice_shatter", "fx_crystal_blow", "fx_ash_fall", "ds_wood_burnt", "ds_wood_broken", "ds_rope_cut", "ds_glass", "ds_fence_shatter", "ds_stone_break",
    };
    public int Prewarmed { get; private set; }

    /// <summary>Level load: build one emitter (process material, ramp, mask, mesh) for each effect now, so the first fire
    /// or break in play does not stall the frame building it (a one-off 30 ms hitch before this).</summary>
    public int Prewarm(IEnumerable<string> ids = null)
    {
        if (!VfxSpec.Loaded) VfxSpec.Load();
        int made = 0;
        foreach (var id in ids ?? WorldIds)
        {
            var r = VfxSpec.Get(id);
            if (r == null || Pool(r).Count > 0) continue;
            var s = new Slot { P = Make(r), Row = r };
            AddChild(s.P);
            s.P.GlobalPosition = new Vector3(0, -10000f, 0);
            Pool(r).Add(s);
            made++;
        }
        Prewarmed += made;
        return made;
    }

    public int PoolSize(string id) => _pools.TryGetValue(id, out var l) ? l.Count : 0;

    /// <summary>Live particles now: every emitting emitter's amount at the preset's ratio.</summary>
    public int LiveParticles => _pools.Values.SelectMany(l => l).Where(s => s.Busy && s.P.Emitting).Sum(s => Mathf.CeilToInt(s.P.Amount * s.P.AmountRatio));

    // ------------------------------------------------------------------ lights
    /// <summary>Ask for a fire light at this spot for a while (keyed, so asking again moves it). The 6 nearest asks get one.</summary>
    public void FireLight(string key, Vector3 at, VfxRow row, float seconds = 0.3f, Color? tint = null)
    {
        _fireAsks[key] = new LightAsk { At = at, Row = row, Until = _clock + seconds, Tint = tint };
        _asked++;
    }

    /// <summary>Ask for one of the 2 shared effect lights (Volt strobes, flashes, Dawnlight, hand lights): higher priority
    /// first (the player's hands 3, a flash 2, the rest 1), then the nearest.</summary>
    public void EffectLight(string key, Vector3 at, VfxRow row, int priority, float seconds = 0.3f, Color? tint = null)
    {
        _otherAsks[key] = new LightAsk { At = at, Row = row, Until = _clock + seconds, Priority = priority, Tint = tint };
    }

    public override void _Process(double delta) => Tick((float)delta);

    /// <summary>One frame: age the pools, hand out lights, keep the particle total under the cap (tests call it).</summary>
    public void Tick(float d)
    {
        _t += d; _clock += d;
        foreach (var pool in _pools.Values)
            foreach (var s in pool)
            {
                if (!s.Busy) continue;
                s.Age += d;
                if (s.Row.OneShot && s.Age > s.Row.Life * 1.6f + 0.1f) { s.Busy = false; s.P.Emitting = false; }
            }
        var view = ViewAt;
        Assign(_fireAsks, _fireLights, view, fire: true);
        Assign(_otherAsks, _otherLights, view, fire: false);
        // particle cap: the nearest running emitters keep going; past the cap the farthest stop
        int cap = LiveCap, total = 0;
        foreach (var s in _pools.Values.SelectMany(l => l).Where(s => s.Busy).OrderBy(s => s.P.GlobalPosition.DistanceSquaredTo(view)))
        {
            int n = Mathf.CeilToInt(s.P.Amount * AmountRatio);
            bool fits = total + n <= cap;
            if (fits) total += n;
            if (!s.Row.OneShot) { s.Capped = !fits; s.P.Emitting = fits; }
        }
    }

    void Assign(Dictionary<string, LightAsk> asks, List<OmniLight3D> lights, Vector3 view, bool fire)
    {
        foreach (var k in asks.Where(kv => kv.Value.Until < _clock).Select(kv => kv.Key).ToList()) asks.Remove(k);
        List<LightAsk> pick;
        if (fire)
        {
            // co-op: ElementView's anchors (each player) and cap (6 solo, 8 split) pick the fires; else the nearest to the view
            int cap = Mathf.Clamp(Remiris.World.ElementView.LightCap, 0, lights.Count);
            var byView = asks.Values.OrderBy(a => a.At.DistanceSquaredTo(view)).ToList();
            if (Remiris.World.ElementView.LightAnchors?.Invoke() is { Count: > 0 })
            {
                var spots = Remiris.World.ElementView.PickLights(byView.Select(a => a.At).ToList());
                pick = spots.Select(sp => byView.First(a => a.At == sp)).Distinct().Take(cap).ToList();
            }
            else pick = byView.Take(cap).ToList();
        }
        else pick = asks.Values.OrderByDescending(a => a.Priority).ThenBy(a => a.At.DistanceSquaredTo(view)).Take(lights.Count).ToList();
        for (int i = 0; i < lights.Count; i++)
        {
            var l = lights[i];
            if (i >= pick.Count) { l.Visible = false; continue; }
            var a = pick[i]; var r = a.Row;
            l.Visible = true;
            l.GlobalPosition = a.At + Vector3.Up * (fire ? 1.0f : 0.5f);
            l.LightColor = a.Tint ?? r.LightColor;   // heat and voltage: a fire's light takes its temperature's colour, an arc's its level's
            l.OmniRange = r.LightRange;
            float energy = r.LightEnergy;
            if (r.Flicker == "fire") energy *= 0.85f + 0.15f * Mathf.Sin(_t * 11f + i * 1.7f) * Mathf.Sin(_t * 7.3f + i);
            else if (r.Flicker == "strobe") energy *= Mathf.PosMod(_t * 14f + i, 1f) < 0.5f ? 1f : 0.15f;
            l.LightEnergy = energy;
            l.ShadowEnabled = false;
        }
    }

    // ------------------------------------------------------------------ world events
    void OnReacted(Remiris.World.ElementEvent e)
    {
        if (!IsInsideTree()) return;
        switch (e.Kind)
        {
            case Remiris.World.ElementEventKind.Shatter: Play("fx_ice_shatter", e.At); break;
            // fire refinement: a wind-blown ember lands; a body steams dry beside a fire
            case Remiris.World.ElementEventKind.Ember: Play("fx_embers", e.At); break;
            // structure and lightning refinement: a body-to-body arc, a falling piece landing (dust and stone)
            case Remiris.World.ElementEventKind.Electrify when e.Subject is Remiris.World.StatusHost: Play("fx_volt_arc", e.At, null, 1, Remiris.World.Stimuli.VoltTint(Remiris.World.ElementWorld.ArcLevel)); break;
            case Remiris.World.ElementEventKind.Crush: Play("ds_stone_break", e.At); break;
            // readability pass (12/04): a power that did nothing shows a small puff of its own kind, so it never reads as a missed button
            case Remiris.World.ElementEventKind.Fizzle when Remiris.World.ElementReadability.Shows(e) && Remiris.World.ElementReadability.FizzleFx(e.With) is { } fz: Play(fz, e.At + Vector3.Up * 0.2f, new Vector3(0.3f, 0.1f, 0.3f), 0); break;
            case Remiris.World.ElementEventKind.Hum: Play("fx_volt_arc", e.At + Vector3.Up * 0.3f, null, 0, Remiris.World.ElementPalette.Hum); break;
            case Remiris.World.ElementEventKind.Steam when e.Subject is Remiris.World.StatusHost: Play("fx_steam", e.At + Vector3.Up * 0.8f); break;
            case Remiris.World.ElementEventKind.Detonate:
                Play("fx_crystal_blow", e.At, null, 2);
                Play("fx_ice_shatter", e.At);
                break;
            case Remiris.World.ElementEventKind.StructureBreak when e.Subject is Remiris.World.Breakable b:
                Broke(b, e.At);
                break;
        }
    }

    /// <summary>The destruction stage effect for a piece that just broke, sized to it.</summary>
    public void Broke(Remiris.World.Breakable b, Vector3 at)
    {
        var size = (GodotObject.IsInstanceValid(b) && b.IsInsideTree() ? b.Bounds().Size : Vector3.One) * 0.5f;
        string id = b.Mat switch
        {
            Remiris.World.StructMat.Timber or Remiris.World.StructMat.Cloth => b.BurnedDown ? "ds_wood_burnt" : "ds_wood_broken",
            Remiris.World.StructMat.Rope => "ds_rope_cut",
            Remiris.World.StructMat.Glass => "ds_glass",
            Remiris.World.StructMat.Ice => "fx_ice_shatter",
            Remiris.World.StructMat.Metal => "ds_fence_shatter",
            Remiris.World.StructMat.Crystal => "",
            _ => "ds_stone_break",
        };
        if (id != "") Play(id, at, size);
        if (b.BurnedDown) Play("fx_ash_fall", at, size);
    }

    public void Clear()
    {
        foreach (var s in _pools.Values.SelectMany(l => l)) { s.Busy = false; s.P.Emitting = false; }
        _fireAsks.Clear(); _otherAsks.Clear();
        foreach (var l in _fireLights.Concat(_otherLights)) l.Visible = false;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationPredelete) Remiris.World.ElementWorld.Reacted -= OnReacted;
    }
}
