using System.Collections.Generic;
using Godot;
using Remiris.AI;
using Remiris.Shared;

namespace Remiris.Field;

/// <summary>
/// 12/13 power flair, round 4 (coordinator: foes should look vile and threatening). The Cult's corruption on the body
/// of a thrall, Pack Hunter, Warden, Hulk or Binder, as a child node of the <see cref="EnemyAI"/> (feet at the origin):
///   Miasma  a thin dark haze curling up off the shoulders (not on Deck)
///   Drip    black sludge with a violet sheen drips off the body (the Binder's is dark shiny green ichor)
///   Embers  corruption burning inside: crimson embers seep out (a Warden's rise off its shoulders like a crown; a Hulk keeps
///           its orange glow and its spiked glove smoulders). The Binder has no embers.
///   Fury    when it powers up (a Warden's Rage, a Hulk Unleashed): a burst, dark smoke pouring up, an ember ring at
///           its feet, embers at full, and a pulsing light (not on Deck)
///   Tell    the telegraph flash on the body before a blow: embers build through the wind-up, then a glint flares at the
///           striking side just before the hit (the peak) and fades. Ordinary = the player's ordinary tell colour, perilous
///           = the perilous colour, with a brief light for perilous blows. It follows the ground ring's own clock
///           (EnemyAI.TellK), so the two always agree. Reduce Flashes softens it.
/// Budget (12/10): flair only on the <see cref="MaxShown"/> foes nearest the camera within <see cref="Near"/> m; 2 draws
/// each, 3 with the miasma (4 with the glint, 6 in fury), counts through <see cref="PowerFlair.N"/>; on Deck only the drip and the glint.
/// Sizes PROTOTYPE [GUESS], by eye.
/// </summary>
public partial class FoeFlair : Node3D
{
    public static readonly List<FoeFlair> All = new();
    public static int MaxShown = Constants.FoeFlairMax;
    public static float Near = Constants.FoeFlairNear;
    /// <summary>Tests and screenshots: keep every foe's flair on, whatever its distance.</summary>
    public static bool DebugAlwaysNear;
    public static int GlintsPlayed { get; private set; }
    public static int FuriesPlayed { get; private set; }

    public EnemyAI Foe { get; private set; }
    public EnemyAI.ThrallKind Kind { get; private set; }
    public bool Binder { get; private set; }
    public bool Shown { get; private set; }
    public bool Fury { get; private set; }
    /// <summary>The glint's current strength (0 = hidden, about 1 at the peak just before the hit).</summary>
    public float Glint { get; private set; }
    public float GlintPeak { get; set; }
    public float EmberRatio => _embers?.AmountRatio ?? 0f;

    GpuParticles3D _drip, _embers, _smoke, _miasma;
    MeshInstance3D _glint, _ring;
    StandardMaterial3D _glintMat, _ringMat;
    OmniLight3D _light;
    float _h, _r, _cullT, _t, _furyT, _glintHold;
    bool _wasTell, _dead;

    /// <summary>True for the Cult's creatures: every thrall kind and the Binder. Cultists (people) and wildlife are not.</summary>
    public static bool Wants(EnemyAI e) => e?.Def != null && (e.Def.IsThrall || e.Def.Id == "binder")
        && !(e.GetNodeOrNull<Remiris.Story.BossRunner>("BossRunner") is { } r && KeeperFlair.Wants(r.Data));   // a Keeper wears its own (KeeperFlair)

    public static FoeFlair Create(EnemyAI e)
    {
        var f = new FoeFlair { Name = "FoeFlair", Foe = e, Kind = e.Kind, Binder = e.Def.Id == "binder" };
        f._r = e.Def.Radius;
        f._h = e.Def.Height + 2f * e.Def.Radius;   // the capsule's full height: feet to crown
        f.Build();
        return f;
    }

    public override void _EnterTree() { if (!All.Contains(this)) All.Add(this); }
    public override void _ExitTree() => All.Remove(this);

    bool Hulk => Kind == EnemyAI.ThrallKind.Hulk;
    bool Warden => Kind == EnemyAI.ThrallKind.Warden;
    float Chest => _h * 0.62f;

    void Build()
    {
        bool deck = Remiris.Vfx.VfxDirector.Deck;
        // drip: sludge (or ichor) seeping off the body, falling, lit (it catches the light; it does not glow)
        var dripCol = Binder ? new Color(0.1f, 0.2f, 0.09f, 0.95f) : new Color(0.07f, 0.04f, 0.09f, 0.95f);
        _drip = PowerFlair.Emitter(dripCol, Hulk ? 28 : 18, 0.8f, Hulk ? 0.075f : 0.06f, add: false, oneShot: false, local: false);
        _drip.Name = "Drip";
        var dpm = (ParticleProcessMaterial)_drip.ProcessMaterial;
        dpm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box;
        dpm.EmissionBoxExtents = new Vector3(_r * 0.8f, _h * 0.3f, _r * 0.6f);
        dpm.Gravity = Vector3.Down * 7f; dpm.InitialVelocityMin = 0f; dpm.InitialVelocityMax = 0.2f; dpm.Spread = 20f; dpm.Direction = Vector3.Down;
        dpm.ScaleMin = 0.5f; dpm.ScaleMax = 1.2f;
        if (_drip.DrawPass1 is QuadMesh dq && dq.Material is StandardMaterial3D dm)
        {
            dm.Roughness = 0.15f; dm.MetallicSpecular = 0.9f;   // wet and glossy
            dm.EmissionEnabled = true; dm.Emission = Binder ? new Color("#2F6B2A") : new Color("#4A2A6B"); dm.EmissionEnergyMultiplier = 0.6f;   // the violet (green) sheen
        }
        _drip.Position = new Vector3(0f, _h * 0.55f, 0f);
        _drip.VisibilityAabb = new Aabb(new Vector3(-2, -3, -2), new Vector3(4, 6, 4));
        AddChild(_drip);

        if (!deck && !Binder)
        {
            // embers seeping from inside: crimson (Hulk orange), Warden's rise from the shoulders like a crown
            var ec = Hulk ? new Color(1f, 0.5f, 0.16f, 1f) : Warden ? new Color(0.95f, 0.28f, 0.32f, 1f) : new Color(0.9f, 0.3f, 0.14f, 1f);
            _embers = PowerFlair.Emitter(ec, Hulk ? 48 : Warden ? 36 : 24, 1.1f, Hulk ? 0.045f : 0.035f, add: true, oneShot: false, local: false);
            _embers.Name = "Embers";
            var epm = (ParticleProcessMaterial)_embers.ProcessMaterial;
            epm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box;
            epm.EmissionBoxExtents = Warden ? new Vector3(_r * 0.9f, _h * 0.08f, _r * 0.4f) : new Vector3(_r * 0.8f, _h * 0.3f, _r * 0.6f);
            epm.Gravity = Vector3.Up * 1.4f; epm.Direction = Vector3.Up; epm.Spread = 25f; epm.InitialVelocityMin = 0.1f; epm.InitialVelocityMax = 0.5f;
            epm.TurbulenceEnabled = true; epm.TurbulenceNoiseStrength = 1f; epm.TurbulenceInfluenceMin = 0.05f; epm.TurbulenceInfluenceMax = 0.2f;
            _embers.Position = new Vector3(0f, Warden ? _h * 0.82f : Chest, 0f);
            _embers.AmountRatio = Constants.FoeFlairEmberIdle;
            _embers.VisibilityAabb = new Aabb(new Vector3(-2, -2, -2), new Vector3(4, 6, 4));
            AddChild(_embers);
        }
        else if (Binder && !deck)
        {
            // the Binder: a faint shimmer of green motes off the abdomen instead of embers
            _embers = PowerFlair.Emitter(new Color(0.45f, 0.75f, 0.35f, 0.7f), 12, 0.9f, 0.025f, add: true, oneShot: false, local: false);
            _embers.Name = "Embers";
            var epm = (ParticleProcessMaterial)_embers.ProcessMaterial;
            epm.EmissionSphereRadius = _r * 0.7f; epm.Gravity = Vector3.Down * 0.4f; epm.InitialVelocityMax = 0.3f;
            _embers.Position = new Vector3(0f, _h * 0.45f, 0f);
            _embers.AmountRatio = Constants.FoeFlairEmberIdle;
            AddChild(_embers);
        }

        if (!deck)
        {
            // miasma: a thin dark haze curling up off the shoulders, so even a still foe reads as something rotten
            var mc = Binder ? new Color(0.08f, 0.13f, 0.07f, 0.35f) : new Color(0.06f, 0.035f, 0.08f, 0.4f);
            _miasma = PowerFlair.Emitter(mc, Hulk ? 14 : 9, 1.8f, 0.28f + 0.3f * _r, add: false, oneShot: false, local: false);
            _miasma.Name = "Miasma";
            var mpm = (ParticleProcessMaterial)_miasma.ProcessMaterial;
            mpm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box; mpm.EmissionBoxExtents = new Vector3(_r * 0.9f, _h * 0.12f, _r * 0.5f);
            mpm.Gravity = Vector3.Up * 0.35f; mpm.InitialVelocityMax = 0.12f;
            mpm.TurbulenceEnabled = true; mpm.TurbulenceNoiseStrength = 0.8f; mpm.TurbulenceInfluenceMin = 0.05f; mpm.TurbulenceInfluenceMax = 0.12f;
            var grow = new Curve(); grow.AddPoint(new Vector2(0f, 0.4f)); grow.AddPoint(new Vector2(1f, 1.6f));
            mpm.ScaleCurve = new CurveTexture { Curve = grow };
            _miasma.Position = new Vector3(0f, _h * 0.78f, 0f);
            _miasma.VisibilityAabb = new Aabb(new Vector3(-2, -1, -2), new Vector3(4, 5, 4));
            AddChild(_miasma);
        }

        // the glint: a four-point star that flares at the striking side just before the hit
        _glintMat = new StandardMaterial3D
        {
            AlbedoTexture = GlintTexture(), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, NoDepthTest = true, RenderPriority = 3,
        };
        _glint = new MeshInstance3D { Name = "Glint", Mesh = new QuadMesh { Size = Vector2.One * (0.55f + 0.5f * _r) }, MaterialOverride = _glintMat, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(_glint);
        Shown = true;
    }

    void BuildFury()
    {
        if (_smoke != null) return;
        bool deck = Remiris.Vfx.VfxDirector.Deck;
        _smoke = PowerFlair.Emitter(new Color(0.06f, 0.04f, 0.07f, 0.55f), 28, 1.4f, 0.3f + 0.25f * _r, add: false, oneShot: false, local: false);
        _smoke.Name = "FurySmoke";
        var spm = (ParticleProcessMaterial)_smoke.ProcessMaterial;
        spm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box; spm.EmissionBoxExtents = new Vector3(_r, _h * 0.35f, _r * 0.7f);
        spm.Gravity = Vector3.Up * 1.1f; spm.InitialVelocityMax = 0.3f;
        var grow = new Curve(); grow.AddPoint(new Vector2(0f, 0.5f)); grow.AddPoint(new Vector2(1f, 1.5f));
        spm.ScaleCurve = new CurveTexture { Curve = grow };
        _smoke.Position = new Vector3(0f, _h * 0.5f, 0f);
        _smoke.VisibilityAabb = new Aabb(new Vector3(-3, -2, -3), new Vector3(6, 8, 6));
        AddChild(_smoke);
        var rc = Hulk ? new Color("#FF6A1E") : new Color("#D4283A");
        _ring = PowerLook.GroundRing(2.2f * (_r + 0.6f), rc, 0.6f, out _ringMat);
        _ring.Name = "FuryRing"; _ring.Position = new Vector3(0f, 0.04f, 0f);
        AddChild(_ring);
        if (!deck)
        {
            _light = new OmniLight3D { Name = "FuryLight", LightColor = rc, LightEnergy = 0f, OmniRange = 3f + 2f * _r, ShadowEnabled = false, Position = new Vector3(0f, Chest, 0f) };
            AddChild(_light);
        }
        // the peak: a burst of embers as it powers up
        var burst = PowerFlair.Emitter(rc.Lightened(0.2f), 40, 0.7f, 0.045f, add: true, oneShot: true, local: false);
        burst.Name = "FuryBurst";
        var bpm = (ParticleProcessMaterial)burst.ProcessMaterial;
        bpm.EmissionSphereRadius = _r; bpm.InitialVelocityMin = 2.5f; bpm.InitialVelocityMax = 5f; bpm.Gravity = Vector3.Down * 2f;
        burst.Position = new Vector3(0f, Chest, 0f);
        AddChild(burst);
        GetTree().CreateTimer(1.2f).Timeout += () => { if (IsInstanceValid(burst)) burst.QueueFree(); };
        FuriesPlayed++;
    }

    void DropFury()
    {
        foreach (var n in new Node[] { _smoke, _ring, _light }) if (n != null && IsInstanceValid(n)) n.QueueFree();
        _smoke = null; _ring = null; _light = null;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _t += dt;
        if (Foe == null || !IsInstanceValid(Foe)) { QueueFree(); return; }
        bool dead = Foe.State == AiState.Dead || (Foe.Health?.IsDead ?? false);
        if (dead && !_dead)
        {
            _dead = true;
            if (_embers != null) _embers.Emitting = false;
            if (_smoke != null) _smoke.Emitting = false;
            if (_miasma != null) _miasma.Emitting = false;
            _glint.Visible = false;
            if (_light != null) _light.LightEnergy = 0f;
            if (_ring != null) _ring.Visible = false;
            GetTree().CreateTimer(1.6f).Timeout += () => { if (IsInstanceValid(this) && _drip != null) _drip.Emitting = false; };   // the corpse drips a moment longer
            return;
        }
        if (_dead) return;

        _cullT -= dt;
        if (_cullT <= 0f) { _cullT = 0.4f + 0.05f * (GetInstanceId() % 5); Cull(); }
        if (!Shown) return;

        // fury: a Warden's Rage, a Hulk unleashed
        bool fury = Foe.Raging || Foe.Unleashed;
        if (fury && !Fury) { Fury = true; _furyT = 0f; BuildFury(); }
        else if (!fury && Fury) { Fury = false; DropFury(); }
        if (Fury)
        {
            _furyT += dt;
            float open = Mathf.Clamp(_furyT / 0.35f, 0f, 1f);
            if (_ringMat != null) _ringMat.AlbedoColor = new Color(_ringMat.AlbedoColor, 0.55f * open * (0.75f + 0.25f * Mathf.Sin(_t * 5f)));
            if (_ring != null) _ring.Scale = Vector3.One * (0.6f + 0.4f * open);
            if (_light != null) _light.LightEnergy = Constants.FoeFlairFuryLight * open * (0.7f + 0.3f * Mathf.Sin(_t * 7f));
        }

        // the telegraph: embers build with the wind-up; a glint flares at the striking side just before the hit
        bool tell = Foe.TellOn;
        float k = tell ? Foe.TellK : 0f;
        float idle = Fury ? 1f : Constants.FoeFlairEmberIdle;
        if (_embers != null)
        {
            float want = Mathf.Clamp(Mathf.Max(idle, tell ? Mathf.Lerp(idle, 1f, k) : idle), 0.05f, 1f);
            if (Mathf.Abs(_embers.AmountRatio - want) > 0.04f) _embers.AmountRatio = want;
        }
        if (tell && k >= Constants.FoeFlairGlintFrom)
        {
            float g = Mathf.InverseLerp(Constants.FoeFlairGlintFrom, 1f, k);
            float peak = Mathf.SmoothStep(0f, 1f, g);
            if (!_wasTell) GlintsPlayed++;
            _wasTell = true;
            Glint = peak;
            _glintHold = 0.16f;
        }
        else if (_glintHold > 0f)
        {
            _glintHold -= dt;   // the fade after the blow lands
            Glint = Mathf.Max(0f, _glintHold / 0.16f) * Mathf.Max(Glint, 0.6f);
            if (!tell) _wasTell = false;
        }
        else { Glint = 0f; if (!tell) _wasTell = false; }
        GlintPeak = Mathf.Max(GlintPeak, Glint);
        ShowGlint();
    }

    OmniLight3D _glintLight;
    OmniLight3D AddLight() { var l = new OmniLight3D { Name = "GlintLight", OmniRange = 2.5f, ShadowEnabled = false, LightEnergy = 0f }; AddChild(l); return l; }

    void ShowGlint()
    {
        _glint.Visible = Glint > 0.01f;
        if (!_glint.Visible) { if (_glintLight != null) _glintLight.LightEnergy = 0f; return; }
        bool peril = Foe.TellPeril;
        var c = peril ? Remiris.Core.CombatAssists.Perilous : Remiris.Core.CombatAssists.Ordinary;
        float soft = Remiris.Core.GameOptions.ReduceFlashes ? Constants.ReduceFlashesScale : 1f;
        _glintMat.AlbedoColor = new Color(c.Lerp(Colors.White, 0.35f * Glint), Mathf.Clamp(Glint * soft, 0f, 1f));
        // at the striking side: toward the target, else ahead, at the shoulder (the Hulk's glove on its right)
        Vector3 fwd = -Foe.GlobalBasis.Z;
        if (Foe.Target?.Body is Node3D tb && IsInstanceValid(tb)) { var d = tb.GlobalPosition - Foe.GlobalPosition; d.Y = 0f; if (d.LengthSquared() > 0.01f) fwd = d.Normalized(); }
        var right = fwd.Cross(Vector3.Up).Normalized();
        var at = Foe.GlobalPosition + fwd * (_r + 0.2f) + Vector3.Up * (_h * 0.7f) + right * (Hulk ? _r * 0.7f : _r * 0.3f);
        _glint.GlobalPosition = at;
        float s = (0.5f + 0.8f * Glint) * Remiris.Core.CombatAssists.TellScale;
        _glint.Scale = Vector3.One * Mathf.Max(0.01f, s);
        _glint.RotationDegrees = Vector3.Zero;
        // a perilous blow also throws a brief light at the peak (not on Deck)
        if (peril && !Remiris.Vfx.VfxDirector.Deck)
        {
            _glintLight ??= AddLight();
            _glintLight.LightColor = c;
            _glintLight.GlobalPosition = at;
            _glintLight.LightEnergy = Constants.FoeFlairGlintLight * soft * Mathf.Max(0f, Glint - 0.6f) / 0.4f;
        }
        else if (_glintLight != null) _glintLight.LightEnergy = 0f;
    }

    /// <summary>Only the foes nearest the camera wear the flair (the budget).</summary>
    void Cull()
    {
        bool want = true;
        if (!DebugAlwaysNear)
        {
            var cam = GetViewport()?.GetCamera3D();
            if (cam != null)
            {
                float d = cam.GlobalPosition.DistanceSquaredTo(Foe.GlobalPosition);
                if (d > Near * Near) want = false;
                else
                {
                    int nearer = 0;
                    foreach (var o in All)
                        if (o != this && IsInstanceValid(o) && o.Foe != null && IsInstanceValid(o.Foe) && !o._dead
                            && cam.GlobalPosition.DistanceSquaredTo(o.Foe.GlobalPosition) < d && ++nearer >= MaxShown) break;
                    want = nearer < MaxShown;
                }
            }
        }
        if (want == Shown) return;
        Shown = want;
        Visible = want;
        foreach (var e in new[] { _drip, _embers, _smoke, _miasma }) if (e != null) e.Emitting = want;
        if (!want) { _glint.Visible = false; Glint = 0f; }
    }

    static ImageTexture _glintTex;
    /// <summary>A four-point star with a soft core: the moment-before-the-blow glint.</summary>
    internal static ImageTexture GlintTexture()
    {
        if (_glintTex != null) return _glintTex;
        const int S = 128;
        var img = Image.CreateEmpty(S, S, false, Image.Format.Rgba8);
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
        {
            float dx = (x + 0.5f) / S * 2f - 1f, dy = (y + 0.5f) / S * 2f - 1f;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float ax = Mathf.Abs(dx), ay = Mathf.Abs(dy);
            float beams = Mathf.Max(Mathf.Clamp(1f - ay / (0.06f * (1f - ax) + 0.005f), 0f, 1f) * (1f - ax),
                                    Mathf.Clamp(1f - ax / (0.06f * (1f - ay) + 0.005f), 0f, 1f) * (1f - ay));
            float core = Mathf.Clamp(1f - r / 0.28f, 0f, 1f);
            img.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp(beams + core * core, 0f, 1f)));
        }
        return _glintTex = ImageTexture.CreateFromImage(img);
    }
}
