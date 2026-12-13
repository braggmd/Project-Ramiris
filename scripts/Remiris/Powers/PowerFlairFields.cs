using System;
using System.Collections.Generic;
using Godot;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Field;

/// <summary>12/13 power flair, round 2: the powers that are not thrown shots (a beam, a pull field, a push wave) get the same
/// three beats, and the world answers the powers (fire catching, frost cracking out over the ground, current racing over
/// wet ground, water hissing on flame). Same rules as round 1: mid values, only a brief core near white, counts through
/// <see cref="N"/>, short lives, no shadows. All sizes PROTOTYPE [GUESS], tuned by eye.</summary>
public static partial class PowerFlair
{
    public static int BeamsBuilt { get; private set; }
    public static int FieldsBuilt { get; private set; }
    public static int WavesBuilt { get; private set; }
    public static int PopsPlayed { get; private set; }

    // ---------------------------------------------------------------- beams (Dawnlight, Shadow's dark twin)

    static GradientTexture2D _beamTex;
    /// <summary>A soft beam across: a bright narrow core, a soft glow out to clear edges (white; tinted by the material).</summary>
    internal static GradientTexture2D BeamTexture()
    {
        if (_beamTex != null) return _beamTex;
        var g = new Gradient();
        g.SetColor(0, new Color(1, 1, 1, 0)); g.SetColor(1, new Color(1, 1, 1, 0));
        g.AddPoint(0.25f, new Color(1, 1, 1, 0.25f)); g.AddPoint(0.44f, new Color(1, 1, 1, 0.75f));
        g.AddPoint(0.5f, new Color(1, 1, 1, 1f));
        g.AddPoint(0.56f, new Color(1, 1, 1, 0.75f)); g.AddPoint(0.75f, new Color(1, 1, 1, 0.25f));
        return _beamTex = new GradientTexture2D { Gradient = g, Width = 64, Height = 4, Fill = GradientTexture2D.FillEnum.Linear, FillFrom = new Vector2(0f, 0.5f), FillTo = new Vector2(1f, 0.5f) };
    }

    /// <summary>A beam of light from a hand circle to where it lands. It snaps open (the peak), then thins and fades while
    /// motes drift off it. heavy = the charged lance (wider, longer, more motes).</summary>
    public static BeamFx Beam(Node world, Vector3 from, Vector3 to, Polarity p, bool heavy, bool dark = false)
    {
        if (world == null || from.DistanceTo(to) < 0.2f) return null;
        var b = new BeamFx { Name = "FlairBeam_" + p, TopLevel = true, From = from, To = to, Life = heavy ? 0.6f : 0.36f, Width = heavy ? 0.6f : 0.32f };
        world.AddChild(b);
        b.Build(p, heavy, dark);
        BeamsBuilt++;
        return b;
    }

    // ---------------------------------------------------------------- the Draw pull field

    /// <summary>The look of a Draw pull: a dark lens that swallows light, a violet rim, grit and dust winding in from the
    /// edge of the pull, and rings that keep closing. It shrinks away at the end and pops (implode, then a small burst).</summary>
    public static PullFx PullField(Node3D field, float radius, float life, bool blast = false)
    {
        if (field == null) return null;
        var fx = new PullFx { Name = "FlairPull", Radius = radius, Life = life, Blast = blast };
        field.AddChild(fx);
        FieldsBuilt++;
        return fx;
    }

    /// <summary>The end of a pull: the lens implodes to a point, then pops. big = the dual-cast blast.</summary>
    public static FxPulse Pop(Node world, Vector3 at, float radius, bool big)
    {
        if (world == null) return null;
        var fx = PolarityFx.Pulse(world, at, big ? 0.6f : 0.4f);
        fx.Name = "FlairPop";
        var col = Tint(Polarity.Gravitational);
        var bloom = PowerLook.Bloom(col.Lightened(0.2f), big ? 0.6f : 0.45f);
        var q = new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One * radius * 0.5f }, MaterialOverride = bloom, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        fx.AddChild(q);
        fx.FadeMaterial = bloom;
        fx.Anims.Add(new FxPulse.Anim(q, Vector3.One * 0.2f, Vector3.One * (big ? 2.6f : 1.6f), Vector3.Zero, Vector3.Zero, false));
        var ring = PowerLook.GroundRing(radius * 1.2f, col, 0.55f, out var rm);
        fx.FadeMaterials.Add(rm);
        fx.AddChild(ring);
        fx.Anims.Add(new FxPulse.Anim(ring, Vector3.One * 0.1f, Vector3.One * (big ? 1.4f : 0.9f), Vector3.Zero, Vector3.Zero, false));
        var grit = Emitter(new Color(0.42f, 0.38f, 0.42f, 0.9f), big ? 34 : 18, 0.6f, 0.04f, add: false, oneShot: true, local: false);
        var gpm = (ParticleProcessMaterial)grit.ProcessMaterial;
        gpm.InitialVelocityMin = 2f; gpm.InitialVelocityMax = big ? 7f : 4f; gpm.Gravity = Vector3.Down * 6f; gpm.DampingMin = 1f; gpm.DampingMax = 2f;
        grit.Explosiveness = 0.95f;
        fx.AddChild(grit);
        if (big)
        {
            var l = PolarityFx.Light(col.Lightened(0.3f), 2.2f, radius * 0.8f);
            fx.AddChild(l); fx.FadeLight = l;
        }
        PopsPlayed++;
        return fx;
    }

    // ---------------------------------------------------------------- the Thrum push wave

    /// <summary>The Thrum push as a wave of pressure: a clear shell that swells out along the push, a bright rim where the
    /// air is pressed hardest, and dust and grit thrown off the ground under the cone.</summary>
    public static FxPulse ThrumWave(Node world, Vector3 origin, Vector3 dir, float range)
    {
        if (world == null) return null;
        if (dir.LengthSquared() < 0.0001f) dir = Vector3.Forward;
        dir = dir.Normalized();
        var fx = PolarityFx.Pulse(world, origin, 0.55f);
        fx.Name = "FlairThrumWave";
        var col = Tint(Polarity.Resonant);
        var basis = Basis.LookingAt(dir, Mathf.Abs(dir.Y) > 0.95f ? Vector3.Right : Vector3.Up);
        // the shell: a flattened, see-through dome, bright only at its rim, flying out along the push
        var shell = new StandardMaterial3D
        {
            AlbedoColor = new Color(col, 0.09f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            RimEnabled = false,
        };
        var dome = new MeshInstance3D
        {
            Name = "Shell", Mesh = new SphereMesh { Radius = 1f, Height = 1f, IsHemisphere = true, RadialSegments = 32, Rings = 8 },
            MaterialOverride = shell, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        fx.AddChild(dome);
        // hemisphere's open side faces back toward the caster: its local +Y points along the push
        dome.Basis = basis * new Basis(Vector3.Right, -Mathf.Pi / 2f);
        fx.FadeMaterial = shell;
        fx.Anims.Add(new FxPulse.Anim(dome, new Vector3(0.3f, 0.1f, 0.3f), new Vector3(range * 0.26f, range * 0.07f, range * 0.26f), dir * 1.5f, dir * range * 0.85f, false));   // stays ahead of the caster
        // the rim: a ring travelling ahead of the shell
        var ring = PowerLook.GroundRing(2f, col.Lightened(0.15f), 0.6f, out var rm);
        fx.FadeMaterials.Add(rm);
        fx.AddChild(ring);
        ring.Basis = basis * new Basis(Vector3.Right, Mathf.Pi / 2f);
        fx.Anims.Add(new FxPulse.Anim(ring, Vector3.One * 0.3f, Vector3.One * range * 0.3f, dir * 1.6f, dir * range * 0.9f, false));
        // dust and grit off the ground under the cone, thrown away from the caster
        var flat = new Vector3(dir.X, 0f, dir.Z);
        if (flat.LengthSquared() < 0.01f) flat = Vector3.Forward;
        flat = flat.Normalized();
        var dust = PowerLook.Dust(1.2f, new Color("#8a8070"), N(30), 0.9f);
        var dpm = (ParticleProcessMaterial)dust.ProcessMaterial;
        dpm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box; dpm.EmissionBoxExtents = new Vector3(range * 0.25f, 0.05f, range * 0.25f);
        dpm.Direction = flat + Vector3.Up * 0.3f; dpm.Spread = 25f; dpm.InitialVelocityMin = 2f; dpm.InitialVelocityMax = 5f; dpm.Gravity = Vector3.Down * 5f;
        fx.AddChild(dust);
        dust.Position = flat * range * 0.4f + Vector3.Down * 0.95f;
        WavesBuilt++;
        return fx;
    }
}

/// <summary>A beam that faces the camera around its own length (so it never goes edge-on), snaps open, then thins and fades.</summary>
public partial class BeamFx : Node3D
{
    public Vector3 From, To;
    public float Life = 0.4f, Width = 0.35f;
    public float Age { get; private set; }
    /// <summary>Current width scale 0..1 (tests and dev pictures).</summary>
    public float Open { get; private set; }
    public static float? DebugHoldK;
    MeshInstance3D _shaft, _core;
    StandardMaterial3D _shaftMat, _coreMat;
    float _a0, _c0;

    public void Build(Polarity p, bool heavy, bool dark)
    {
        float len = From.DistanceTo(To);
        GlobalPosition = (From + To) * 0.5f;
        var tint = PowerFlair.Tint(p, dark);
        _shaftMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(tint, dark ? 0.7f : 0.65f), AlbedoTexture = PowerFlair.BeamTexture(), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = dark ? BaseMaterial3D.BlendModeEnum.Mix : BaseMaterial3D.BlendModeEnum.Add,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled, TextureRepeat = false,
        };
        _shaft = new MeshInstance3D { Name = "Shaft", Mesh = new QuadMesh { Size = new Vector2(1f, len) }, MaterialOverride = _shaftMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(_shaft);
        _coreMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(dark ? new Color("#120c1c") : PolarityVisuals.Core(p).Lerp(Colors.White, 0.3f), 0.9f), AlbedoTexture = PowerFlair.BeamTexture(),
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = dark ? BaseMaterial3D.BlendModeEnum.Mix : BaseMaterial3D.BlendModeEnum.Add, CullMode = BaseMaterial3D.CullModeEnum.Disabled, TextureRepeat = false,
        };
        _core = new MeshInstance3D { Name = "Core", Mesh = new QuadMesh { Size = new Vector2(0.3f, len) }, MaterialOverride = _coreMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = new Vector3(0f, 0f, 0.01f) };
        AddChild(_core);
        _a0 = _shaftMat.AlbedoColor.A; _c0 = _coreMat.AlbedoColor.A;
        // motes drifting off the length of the beam
        var motes = PowerFlair.MotesAlong(dark ? new Color(0.12f, 0.08f, 0.18f, 0.8f) : PolarityVisuals.Core(p), heavy ? 40 : 20, len, !dark);
        AddChild(motes);
        // the landing flare and its light
        var end = new Node3D { Name = "End", TopLevel = true };
        AddChild(end);
        end.GlobalPosition = To;
        if (!dark)
        {
            var flare = new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One * Width * 3f }, MaterialOverride = PowerLook.Bloom(tint.Lerp(Colors.White, 0.4f), 0.55f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            end.AddChild(flare);
            end.AddChild(new OmniLight3D { Name = "Light", LightColor = tint, LightEnergy = heavy ? 2.4f : 1.4f, OmniRange = heavy ? 4.5f : 3f, ShadowEnabled = false });
        }
        Face();
    }

    /// <summary>Turn the beam about its own length to face the camera.</summary>
    void Face()
    {
        var axis = To - From;
        if (axis.LengthSquared() < 0.0001f) return;
        axis = axis.Normalized();
        var cam = IsInsideTree() ? GetViewport()?.GetCamera3D() : null;
        var toCam = cam != null ? cam.GlobalPosition - GlobalPosition : Vector3.Up;
        var n = toCam - axis * toCam.Dot(axis);
        if (n.LengthSquared() < 0.0001f) n = axis.Cross(Vector3.Right).LengthSquared() > 0.01f ? axis.Cross(Vector3.Right) : axis.Cross(Vector3.Forward);
        n = n.Normalized();
        var x = axis.Cross(n).Normalized();
        GlobalBasis = new Basis(x, axis, n);
    }

    public override void _Process(double delta)
    {
        Age += (float)delta;
        float k = Mathf.Clamp(DebugHoldK ?? Age / Life, 0f, 1f);
        float open = Mathf.SmoothStep(0f, 0.12f, k);
        float thin = 1f - Mathf.Pow(Mathf.Clamp((k - 0.12f) / 0.88f, 0f, 1f), 0.8f);
        Open = open * (0.35f + 0.65f * thin);
        Face();
        if (_shaft != null) _shaft.Scale = new Vector3(Mathf.Max(0.001f, Width * Open), 1f, 1f);
        if (_core != null) _core.Scale = new Vector3(Mathf.Max(0.001f, Width * 0.4f * Open), 1f, 1f);
        float fade = k < 0.12f ? 1f : thin;
        if (_shaftMat != null) _shaftMat.AlbedoColor = new Color(_shaftMat.AlbedoColor, _a0 * fade);
        if (_coreMat != null) _coreMat.AlbedoColor = new Color(_coreMat.AlbedoColor, _c0 * fade * fade);
        if (GetNodeOrNull<OmniLight3D>("End/Light") is { } l) l.LightEnergy = l.LightEnergy * 0.9f;
        if (DebugHoldK == null && Age >= Life + 0.5f) QueueFree();   // the motes settle after the shaft has gone
    }
}

/// <summary>The look of a Draw pull field, as a child of the field node. It lives Life seconds, then shrinks and pops.</summary>
public partial class PullFx : Node3D
{
    public float Radius = 4f, Life = 3f;
    public bool Blast;
    public float Age { get; private set; }
    public bool Popped { get; private set; }
    MeshInstance3D _lens, _rim;
    readonly List<(MeshInstance3D Ring, StandardMaterial3D Mat, float Phase)> _rings = new();
    GpuParticles3D _grit, _motes;

    public override void _Ready()
    {
        var col = PowerFlair.Tint(Polarity.Gravitational);
        var lensMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(PolarityVisuals.GravityCore.Darkened(0.6f), 0.92f), AlbedoTexture = PowerLook.SoftDot(), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        };
        _lens = new MeshInstance3D { Name = "Lens", Mesh = new QuadMesh { Size = Vector2.One * 0.9f }, MaterialOverride = lensMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(_lens);
        _rim = new MeshInstance3D { Name = "Rim", Mesh = new QuadMesh { Size = Vector2.One * 1.5f }, MaterialOverride = PowerLook.Bloom(col, 0.45f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(_rim);
        for (int i = 0; i < 2; i++)
        {
            var ring = PowerLook.GroundRing(Radius * 2f, col, 0.4f, out var m);
            ring.Position = Vector3.Down * 0.35f;
            AddChild(ring);
            _rings.Add((ring, m, i * 0.5f));
        }
        _grit = PowerFlair.Inward(new Color(0.42f, 0.38f, 0.42f, 0.9f), 34, Radius, add: false);
        AddChild(_grit);
        _motes = PowerFlair.Inward(col.Lightened(0.35f), 18, Radius * 0.6f, add: true);
        AddChild(_motes);
        Scale = Vector3.One * 0.001f;
    }

    public override void _Process(double delta)
    {
        Age += (float)delta;
        float open = Mathf.Clamp(Age / 0.18f, 0f, 1f);
        float shut = Mathf.Clamp((Life - Age) / 0.3f, 0f, 1f);   // the last third of a second: it shrinks to a point
        float s = Mathf.Max(0.001f, (1f - Mathf.Pow(1f - open, 3f)) * (0.15f + 0.85f * shut));
        // the lens swells with a slow throb; the rings only scale with the open (they have their own sizes)
        float throb = 1f + 0.08f * Mathf.Sin(Age * 7f);
        _lens.Scale = _rim.Scale = Vector3.One * s * throb;
        Scale = Vector3.One;
        foreach (var (ring, m, ph) in _rings)
        {
            float t = (Age * 1.25f + ph) % 1f;   // each ring closes in from the edge of the pull, over and over
            ring.Scale = Vector3.One * Mathf.Max(0.001f, (1f - t) * s);
            m.AlbedoColor = new Color(m.AlbedoColor, 0.42f * Mathf.Sin(Mathf.Pi * t) * shut);
        }
        if (shut < 1f) { _grit.Emitting = false; _motes.Emitting = false; }
        if (!Popped && Age >= Life - 0.05f)
        {
            Popped = true;
            PowerFlair.Pop(GetTree()?.CurrentScene ?? GetParent()?.GetParent(), GlobalPosition, Radius, Blast);
            _lens.Visible = _rim.Visible = false;
            foreach (var (ring, _, _) in _rings) ring.Visible = false;
        }
    }
}

public static partial class PowerFlair
{
    /// <summary>Particles that wind inward from a ring of this radius (Draw's grit and motes).</summary>
    internal static GpuParticles3D Inward(Color c, int amount, float radius, bool add)
    {
        var e = Emitter(c, amount, 0.9f, add ? 0.035f : 0.05f, add, oneShot: false, local: true);
        var pm = (ParticleProcessMaterial)e.ProcessMaterial;
        pm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Ring;
        pm.EmissionRingAxis = Vector3.Up; pm.EmissionRingRadius = radius; pm.EmissionRingInnerRadius = radius * 0.7f; pm.EmissionRingHeight = 0.6f;
        pm.RadialAccelMin = -radius * 2.6f; pm.RadialAccelMax = -radius * 2f;
        pm.TangentialAccelMin = 1.5f; pm.TangentialAccelMax = 2.5f;
        pm.InitialVelocityMin = 0f; pm.InitialVelocityMax = 0.2f; pm.Gravity = Vector3.Zero;
        pm.DampingMin = 0.5f; pm.DampingMax = 1f;
        e.VisibilityAabb = new Aabb(-Vector3.One * (radius + 1f), Vector3.One * (radius + 1f) * 2f);
        e.Name = add ? "Motes" : "Grit";
        return e;
    }

    /// <summary>Motes along a beam (local space of the beam: its length lies on Y).</summary>
    internal static GpuParticles3D MotesAlong(Color c, int amount, float len, bool add)
    {
        var e = Emitter(c, amount, 0.7f, 0.035f, add, oneShot: true, local: false);
        var pm = (ParticleProcessMaterial)e.ProcessMaterial;
        pm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box; pm.EmissionBoxExtents = new Vector3(0.06f, len * 0.5f, 0.06f);
        pm.InitialVelocityMin = 0.2f; pm.InitialVelocityMax = 0.8f; pm.Gravity = Vector3.Up * 0.4f;
        pm.DampingMin = 1f; pm.DampingMax = 2f;
        e.Explosiveness = 0.7f;
        e.VisibilityAabb = new Aabb(new Vector3(-2f, -len * 0.5f - 1f, -2f), new Vector3(4f, len + 2f, 4f));
        e.Name = "Motes";
        return e;
    }
}
