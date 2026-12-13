using System.Collections.Generic;
using Godot;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Field;

/// <summary>12/13 power flair, round 2: the world answers the powers. The element world already draws the lasting states
/// (flames on burning cells, ice sheets, ash, wet ground; ElementView) and a few one-shots (VfxDirector: shatter, embers, a
/// body arc). This adds the MOMENTS of change, so a cast visibly does something to the place:
///   Ignite    a cell catches: a lick of flame and a spit of embers
///   Freeze    frost cracks out over the ground: a rime disc with crack lines that snaps wide, glitter, a breath of cold
///   Electrify current races over the wet ground or metal it found: low arcs hopping cell to cell, sparks where they land
///   Douse     water or frost on flame: a hiss of white steam and a splash
///   Thaw      ice melting under heat: steam off it
/// Every kind is rate-limited and only plays near the camera, so a grass fire spreading over a field can't flood the frame.</summary>
public partial class WorldFlair : Node3D
{
    public static WorldFlair Instance { get; private set; }
    public static readonly Dictionary<ElementEventKind, int> Played = new();
    /// <summary>Tests: play every event, ignoring the camera distance and the rate limit.</summary>
    public static bool DebugAll;
    public const float NearCamera = 45f;   // PROTOTYPE m
    public const int PerSecond = 10;       // PROTOTYPE per kind

    readonly Dictionary<ElementEventKind, (double Window, int Count)> _rate = new();
    double _now;

    public override void _EnterTree() { Instance = this; ElementWorld.Reacted += OnReacted; }
    public override void _ExitTree() { ElementWorld.Reacted -= OnReacted; if (Instance == this) Instance = null; }
    public override void _Process(double delta) => _now += delta;

    bool Allow(ElementEventKind k, Vector3 at)
    {
        if (DebugAll) return true;
        var cam = GetViewport()?.GetCamera3D();
        if (cam != null && cam.GlobalPosition.DistanceTo(at) > NearCamera) return false;
        _rate.TryGetValue(k, out var r);
        if (_now - r.Window >= 1.0) r = (_now, 0);
        if (r.Count >= PerSecond) return false;
        _rate[k] = (r.Window, r.Count + 1);
        return true;
    }

    void OnReacted(ElementEvent e)
    {
        if (!IsInsideTree()) return;
        var world = GetTree().CurrentScene;
        if (world == null || world is not Node3D && world.GetViewport() == null) return;
        switch (e.Kind)
        {
            case ElementEventKind.Ignite when e.Subject is ElementCell:
            case ElementEventKind.Freeze:
            case ElementEventKind.Electrify when e.Subject is ElementCell:
            case ElementEventKind.Douse:
            case ElementEventKind.Thaw:
                break;
            default: return;
        }
        if (!Allow(e.Kind, e.At)) return;
        FxPulse fx = e.Kind switch
        {
            ElementEventKind.Ignite => PowerFlair.Catch(world, e.At),
            ElementEventKind.Freeze => PowerFlair.FrostCrack(world, e.At, e.Cells),
            ElementEventKind.Electrify => PowerFlair.GroundArcs(world, e.At, e.Cells),
            ElementEventKind.Douse => PowerFlair.Hiss(world, e.At, splash: true),
            _ => PowerFlair.Hiss(world, e.At, splash: false),
        };
        if (fx == null) return;
        Played.TryGetValue(e.Kind, out int n);
        Played[e.Kind] = n + 1;
    }
}

public static partial class PowerFlair
{
    /// <summary>A cell catches fire: a short lick of flame and a spit of embers.</summary>
    public static FxPulse Catch(Node world, Vector3 at)
    {
        var fx = PolarityFx.Pulse(world, at, 0.6f);
        fx.Name = "FlairCatch";
        var place = PowerLook.At(at);
        var lick = PowerLook.Fire(0.7f, N(16), 0.45f, oneShot: true);
        ((ParticleProcessMaterial)lick.ProcessMaterial).Gravity += place.Wind * 3f;
        fx.AddChild(lick);
        var embers = PowerLook.Embers(0.8f, N(10));
        ((ParticleProcessMaterial)embers.ProcessMaterial).Gravity += place.Wind * 2.5f;
        fx.AddChild(embers);
        return fx;
    }

    /// <summary>Frost cracks out over the ground: a rime disc with crack lines snaps wide, glitter rises, a breath of cold.</summary>
    public static FxPulse FrostCrack(Node world, Vector3 at, int cells)
    {
        float r = Mathf.Clamp(0.6f * Mathf.Sqrt(Mathf.Max(1, cells)), 0.9f, 5f);
        var fx = PolarityFx.Pulse(world, at + Vector3.Up * 0.03f, 1.3f);
        fx.Name = "FlairFrostCrack";
        var mat = new StandardMaterial3D
        {
            AlbedoColor = new Color("#E4F1FA", 0.85f), AlbedoTexture = CrackTexture(), Roughness = 0.35f, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            EmissionEnabled = true, Emission = new Color("#7FB3D6"), EmissionEnergyMultiplier = 0.25f, CullMode = BaseMaterial3D.CullModeEnum.Disabled, TextureRepeat = false,
        };
        var disc = new MeshInstance3D { Name = "Cracks", Mesh = new PlaneMesh { Size = Vector2.One * r * 2f }, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        disc.Rotation = new Vector3(0f, (float)GD.RandRange(0, Mathf.Tau), 0f);
        fx.AddChild(disc);
        fx.FadeMaterials.Add(mat);
        fx.Anims.Add(new FxPulse.Anim(disc, Vector3.One * 0.15f, Vector3.One, Vector3.Zero, Vector3.Zero, true));   // snaps wide in the first sixth
        var glit = Emitter(new Color(0.88f, 0.95f, 1f, 1f), (int)Mathf.Clamp(8 + cells, 10, 30), 0.8f, 0.03f, add: true, oneShot: true, local: false);
        var gpm = (ParticleProcessMaterial)glit.ProcessMaterial;
        gpm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box; gpm.EmissionBoxExtents = new Vector3(r * 0.7f, 0.05f, r * 0.7f);
        gpm.Direction = Vector3.Up; gpm.Spread = 20f; gpm.InitialVelocityMin = 0.3f; gpm.InitialVelocityMax = 1f; gpm.Gravity = Vector3.Zero; gpm.DampingMin = 1f; gpm.DampingMax = 2f;
        glit.Explosiveness = 0.6f;
        fx.AddChild(glit);
        var breath = PowerLook.Dust(r * 0.6f, new Color("#E2EDF5"), N(10), 1.1f);
        fx.AddChild(breath);
        return fx;
    }

    /// <summary>Current racing over wet ground or metal: low arcs hopping between charged cells, sparks where they land.</summary>
    public static FxPulse GroundArcs(Node world, Vector3 at, int cells)
    {
        var grid = ElementWorld.Grid;
        var pts = new List<Vector3> { at + Vector3.Up * 0.06f };
        float reach = Mathf.Clamp(Mathf.Sqrt(Mathf.Max(1, cells)) * 0.8f, 1.5f, 7f);
        if (grid != null)
        {
            foreach (var c in grid.In(at, reach))
            {
                if (c.Charge <= 0f || c.Center.DistanceTo(at) < 0.6f) continue;
                pts.Add(c.Center + Vector3.Up * 0.06f);
                if (pts.Count >= 7) break;
            }
        }
        if (pts.Count < 3)   // nothing charged near (a test, or the event outran the grid): fan arcs out over the ground
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.Tau / 4f + 0.4f;
                pts.Add(at + new Vector3(Mathf.Cos(a), 0.06f, Mathf.Sin(a)) * reach * 0.6f);
            }
        var tint = Stimuli.VoltTint(ElementWorld.ArcLevel);
        var fx = PolarityFx.Pulse(world, at, 0.5f);
        fx.Name = "FlairGroundArcs";
        for (int i = 1; i < pts.Count; i++)
        {
            // each hop starts from the nearest point already reached: the current spreads, it does not draw a star
            var from = pts[0];
            float best = float.MaxValue;
            for (int j = 0; j < i; j++) { float d = pts[j].DistanceSquaredTo(pts[i]); if (d < best) { best = d; from = pts[j]; } }
            var arc = PolarityFx.Arc(world, from, pts[i], tint, 0.3f, 6);
            arc.Delay = 0.03f * i;
            var sp = Emitter(new Color(0.9f, 0.8f, 1f, 1f), 6, 0.25f, 0.02f, add: true, oneShot: true, local: false);
            var spm = (ParticleProcessMaterial)sp.ProcessMaterial;
            spm.InitialVelocityMin = 1.5f; spm.InitialVelocityMax = 3f; spm.Gravity = Vector3.Down * 8f; spm.Direction = Vector3.Up; spm.Spread = 70f;
            fx.AddChild(sp);
            sp.Position = pts[i] - at;
        }
        var l = PolarityFx.Light(tint, 1.6f, reach + 1f);
        fx.AddChild(l); fx.FadeLight = l;
        return fx;
    }

    /// <summary>Water or frost on flame, or heat on ice: a hiss of white steam (and a splash when it was water).</summary>
    public static FxPulse Hiss(Node world, Vector3 at, bool splash)
    {
        var fx = PolarityFx.Pulse(world, at, 1.2f);
        fx.Name = splash ? "FlairDouse" : "FlairThaw";
        var steam = PowerLook.Steam(0.8f, N(splash ? 14 : 9), 1.1f);
        fx.AddChild(steam);
        if (splash)
        {
            var drops = Emitter(new Color(0.72f, 0.82f, 0.94f, 0.85f), 12, 0.5f, 0.035f, add: false, oneShot: true, local: false);
            var dpm = (ParticleProcessMaterial)drops.ProcessMaterial;
            dpm.Direction = Vector3.Up; dpm.Spread = 35f; dpm.InitialVelocityMin = 1.5f; dpm.InitialVelocityMax = 3f; dpm.Gravity = Vector3.Down * 9f;
            drops.Explosiveness = 0.95f;
            fx.AddChild(drops);
        }
        return fx;
    }

    static ImageTexture _crack;
    /// <summary>Frost cracks: jagged lines branching out from the middle, with a soft rime haze that thins to the edge.</summary>
    internal static ImageTexture CrackTexture()
    {
        if (_crack != null && GodotObject.IsInstanceValid(_crack)) return _crack;
        var a = new float[Px * Px];
        var rng = new RandomNumberGenerator { Seed = 9133 };
        float lw = 2.2f / Px;
        void Branch(Vector2 p, float ang, float len, int depth)
        {
            int steps = 6;
            for (int i = 0; i < steps; i++)
            {
                ang += rng.RandfRange(-0.35f, 0.35f);
                var q = p + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (len / steps);
                if (q.Length() > 0.95f) return;
                Seg(a, p, q, lw * (1.6f - 0.35f * depth));
                p = q;
                if (depth < 2 && rng.Randf() < 0.28f) Branch(p, ang + rng.RandfRange(0.5f, 0.9f) * (rng.Randf() < 0.5f ? -1 : 1), len * 0.5f, depth + 1);
            }
        }
        for (int i = 0; i < 9; i++) Branch(Vector2.Zero, i * Mathf.Tau / 9f + rng.RandfRange(-0.2f, 0.2f), rng.RandfRange(0.7f, 0.95f), 0);
        var img = Image.CreateEmpty(Px, Px, false, Image.Format.Rgba8);
        for (int y = 0; y < Px; y++)
            for (int x = 0; x < Px; x++)
            {
                var q = new Vector2((x + 0.5f) / Px * 2f - 1f, (y + 0.5f) / Px * 2f - 1f);
                float haze = Mathf.Clamp(1f - q.Length(), 0f, 1f);
                float v = Mathf.Max(a[y * Px + x], haze * haze * 0.45f) * (q.Length() > 0.97f ? 0f : 1f);
                img.SetPixel(x, y, new Color(1f, 1f, 1f, v));
            }
        img.GenerateMipmaps();
        return _crack = ImageTexture.CreateFromImage(img);
    }
}
