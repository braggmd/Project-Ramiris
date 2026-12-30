using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.UI;

namespace Remiris.Characters;

/// <summary>
/// S4 health on the body (Oriid lock D, wounds from C). The player is a capsule with no rig, so the
/// stoop, limp and breath are parameter hooks plus placeholder meshes. They do not move the combat visual.
/// Wound looks are small meshes standing in for coat decals and wraps. One ramiri heal closes the nearest
/// wound only. The bandage stops the bleeding look and leaves the tears. Nothing here regenerates HP.
/// </summary>
public partial class BodyCondition : Node
{
    public enum Slot { Forearm, UpperArm, Sleeve, Back, Cheek, Trouser }

    public sealed class Wound
    {
        public Slot Where;
        public Vector3 LocalPoint;
        public bool HasPoint;
        public double OpenedAt;
        public float Blood;
        public bool Bandaged;
        public bool Closing;
        public float Fade;
        public MeshInstance3D Tear;
        public MeshInstance3D Stain;
        public MeshInstance3D Wrap;
        public MeshInstance3D Rim;
    }

    static readonly (Slot Slot, Vector3 At)[] Slots =
    {
        (Slot.Forearm, new Vector3(0.28f, 1.05f, -0.12f)),
        (Slot.UpperArm, new Vector3(0.22f, 1.38f, -0.02f)),
        (Slot.Sleeve, new Vector3(0.16f, 1.22f, -0.22f)),
        (Slot.Back, new Vector3(0f, 1.25f, 0.32f)),
        (Slot.Cheek, new Vector3(0.08f, 1.68f, -0.28f)),
        (Slot.Trouser, new Vector3(-0.12f, 0.48f, 0.06f)),
    };

    readonly List<Wound> _open = new();
    readonly List<Wound> _fading = new();
    Node3D _body;
    Node3D _anchor;
    Node3D _gear;
    MeshInstance3D _mesh;
    MeshInstance3D _visor;
    Vector3 _meshHome, _visorHome;
    Vector3 _meshRot;
    HealthEdge _edge;
    HealthComponent _health;
    Camera3D _cam;
    CameraAttributesPractical _dof;
    bool _ownsDof;
    bool _hurt, _down;
    float _posture, _drain, _breathT;
    bool _exhaling;
    float _exhaleAge;
    readonly List<Puff> _puffs = new();
    float _tie;

    public int Stage { get; private set; }
    public float PostureWeight => _posture;
    public float EdgeDrain => _drain;
    public float LimpWeight { get; private set; }
    /// <summary>The limp is a look. It does not scale movement.</summary>
    public bool LimpAffectsSpeed => false;
    public int OpenCount => _open.Count;
    public int BreathPuffs { get; private set; }
    public int LivePuffs => _puffs.Count;
    public int FadingCount => _fading.Count;
    public int LastPuffCount { get; private set; }
    public float LastPuffPeak { get; private set; }
    public float LastPuffEnd { get; private set; }
    public float LastPuffRise { get; private set; }
    public float LastPuffHeight { get; private set; }
    public float LastPuffForward { get; private set; }
    public float LastPuffGap { get; private set; }
    public float LastPuffStretch { get; private set; }
    public float BreathClock => _breathT;
    public int RamiriHeals { get; private set; }
    public int BandageApplies { get; private set; }
    public IReadOnlyList<Wound> Open => _open;

    public void Setup(Node3D body, HealthComponent health, Node3D visual, CanvasLayer hud)
    {
        _body = body;
        _health = health;
        _health.OnDamaged += OnHit;
        _anchor = new Node3D { Name = "WoundAnchor" };
        body.AddChild(_anchor);
        _mesh = visual?.GetNodeOrNull<MeshInstance3D>("Body");
        _visor = visual?.GetNodeOrNull<MeshInstance3D>("Visor");
        if (_mesh != null) { _meshHome = _mesh.Position; _meshRot = _mesh.Rotation; }
        if (_visor != null) _visorHome = _visor.Position;
        if (hud != null)
        {
            _edge = new HealthEdge();
            hud.AddChild(_edge);
        }
        _cam = body.GetNodeOrNull<Camera3D>("CameraRig/SpringArm3D/Camera3D");
    }

    void OnHit(float amount, Node source)
    {
        if (amount <= 0.01f) return;
        Vector3? point = source is Node3D n && GodotObject.IsInstanceValid(n) ? n.GlobalPosition : null;
        OpenWound(point == null ? null : ClosestOnBody(point.Value));
    }

    public Wound OpenWound(Vector3? worldPoint)
    {
        if (_open.Count >= Slots.Length) return null;
        var used = new HashSet<Slot>(_open.Select(w => w.Where));
        var slot = Slots.First(s => !used.Contains(s.Slot));
        var local = slot.At;
        bool has = worldPoint.HasValue;
        if (has) local = _body.ToLocal(ClosestOnBody(worldPoint.Value));
        var w = new Wound
        {
            Where = slot.Slot,
            LocalPoint = local,
            HasPoint = has,
            OpenedAt = Time.GetTicksMsec() / 1000.0 + _open.Count * 0.001,
            Tear = Marker("Tear" + slot.Slot, new BoxMesh { Size = new Vector3(0.16f, 0.07f, 0.10f) }, new Color(0.42f, 0.2f, 0.14f)),
            Stain = Marker("Blood" + slot.Slot, new BoxMesh { Size = new Vector3(0.14f, 0.035f, 0.09f) }, new Color(0.62f, 0.04f, 0.05f)),
            Wrap = Marker("Wrap" + slot.Slot, new CylinderMesh { TopRadius = 0.062f, BottomRadius = 0.062f, Height = 0.15f }, new Color(0.91f, 0.886f, 0.831f)),
            Rim = Marker("Rim" + slot.Slot, new BoxMesh { Size = new Vector3(0.148f, 0.008f, 0.016f) }, new Color(0.08f, 0.05f, 0.04f)),
        };
        if (w.Wrap.MaterialOverride is StandardMaterial3D wrapMat)
            wrapMat.Transparency = BaseMaterial3D.TransparencyEnum.Disabled;
        Place(w);
        if (slot.Slot is Slot.Forearm or Slot.UpperArm or Slot.Sleeve)
            w.Wrap.Rotation = new Vector3(0f, 0f, Mathf.Pi / 2f);
        BuildOutline(w);
        w.Stain.Visible = false;
        w.Wrap.Visible = false;
        _open.Add(w);
        return w;
    }

    public void ClearWounds()
    {
        foreach (var w in _open.Concat(_fading).ToArray()) FreeWound(w);
        _open.Clear();
        _fading.Clear();
        _tie = 0f;
    }

    /// <summary>Bandage finished. Bleeding stops, arm wraps go white, tears stay. Wound count does not change.</summary>
    public void OnBandageCommitted()
    {
        BandageApplies++;
        foreach (var w in _open)
        {
            w.Bandaged = true;
            w.Blood = Mathf.Max(w.Blood, 0.01f);
            Tint(w.Wrap, new Color("#E8E2D4"));
            w.Wrap.Visible = w.Where is Slot.Forearm or Slot.UpperArm || w.Blood > 0.2f;
            w.Rim.Visible = w.Wrap.Visible;
            w.Stain.Visible = false;
            if (w.Tear != null) w.Tear.Visible = true;
        }
        _tie = 1f;
    }

    public void SetBandageTie(float fraction)
    {
        _tie = Mathf.Clamp(fraction, 0f, 1f);
    }

    /// <summary>
    /// One ramiri heal. Restores ramiri_heal.hp and closes one wound: the nearest to the body point,
    /// or the most recent wound when there is no point. Other wounds stay.
    /// </summary>
    public float ApplyRamiriHeal(Vector3? bodyPoint)
    {
        float amt = LiveTuning.Get("ramiri_heal.hp", Constants.RamiriHealHp);
        float gained = _health.Heal(amt);
        RamiriHeals++;
        var w = PickWound(bodyPoint);
        if (w != null)
        {
            w.Closing = true;
            w.Fade = 0f;
            _open.Remove(w);
            _fading.Add(w);
        }
        return gained;
    }

    Wound PickWound(Vector3? bodyPoint)
    {
        if (_open.Count == 0) return null;
        if (bodyPoint == null) return _open.OrderByDescending(w => w.OpenedAt).First();
        var p = bodyPoint.Value;
        return _open.OrderBy(w => _body.ToGlobal(w.LocalPoint).DistanceTo(p)).ThenByDescending(w => w.OpenedAt).First();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_health == null || _body == null) return;
        float d = (float)delta;
        float frac = _health.MaxHealth <= 0f ? 1f : _health.Current / _health.MaxHealth;
        float hurtIn = LiveTuning.Get("health.hurt_enter", Constants.HealthHurtEnter);
        float hurtOut = LiveTuning.Get("health.hurt_exit", Constants.HealthHurtExit);
        float downIn = LiveTuning.Get("health.down_enter", Constants.HealthDownEnter);
        float downOut = LiveTuning.Get("health.down_exit", Constants.HealthDownExit);
        if (!_hurt && frac <= hurtIn) _hurt = true;
        else if (_hurt && frac >= hurtOut) _hurt = false;
        if (!_down && frac < downIn) _down = true;
        else if (_down && frac >= downOut) _down = false;
        Stage = _down ? 2 : _hurt ? 1 : 0;

        float postureTarget = 0f;
        if (_hurt || _down)
            postureTarget = Mathf.Clamp(Mathf.InverseLerp(hurtIn, downIn, frac), 0f, 1f);
        float edgeTarget = 0f;
        float inner = LiveTuning.Get("health.edge_inner_full", Constants.HealthEdgeInnerFull);
        if (_down)
        {
            edgeTarget = Mathf.Clamp(1f - frac / Mathf.Max(downIn, 0.01f), 0f, 1f);
            inner = Mathf.Lerp(LiveTuning.Get("health.edge_inner_full", Constants.HealthEdgeInnerFull),
                LiveTuning.Get("health.edge_inner_empty", Constants.HealthEdgeInnerEmpty), edgeTarget);
        }
        float postureStep = d / Mathf.Max(LiveTuning.Get("health.posture_blend", Constants.HealthPostureBlend), 0.05f);
        float colourStep = d / Mathf.Max(LiveTuning.Get("health.colour_restore", Constants.HealthColourRestore), 0.05f);
        _posture = Mathf.MoveToward(_posture, postureTarget, postureStep);
        _drain = Mathf.MoveToward(_drain, edgeTarget, colourStep);
        LimpWeight = Stage == 0 ? 0f : _posture;

        float side = LiveTuning.Get("health.limp_side", Constants.HealthLimpSide);
        if (_mesh != null)
        {
            _mesh.Rotation = _meshRot + new Vector3(Mathf.DegToRad(26f * _posture), 0f, Mathf.DegToRad(10f * side * LimpWeight));
            _mesh.Position = _meshHome + new Vector3(0.06f * side * LimpWeight, -0.1f * _posture, 0.1f * _posture);
            FollowStoop();
        }

        TickBreath(d, frac);

        float grow = d / Mathf.Max(LiveTuning.Get("health.blood_grow", Constants.HealthBloodGrow), 0.05f);
        foreach (var w in _open)
        {
            if (!w.Bandaged) w.Blood = Mathf.Min(1f, w.Blood + grow);
            bool arm = w.Where is Slot.Forearm or Slot.UpperArm;
            w.Stain.Visible = !w.Bandaged && w.Blood > 0.05f;
            w.Stain.Scale = new Vector3(0.55f, 1f, 0.55f);
            bool showWrap = w.Bandaged || (arm && _tie > 0.02f);
            w.Wrap.Visible = showWrap;
            if (w.Rim != null) w.Rim.Visible = showWrap;
            if (w.Bandaged) Tint(w.Wrap, new Color("#E8E2D4"));
            else if (_tie > 0.02f) Tint(w.Wrap, new Color("#E8E2D4").Lerp(new Color(0.7f, 0.12f, 0.12f), 1f - _tie));
            w.Wrap.Scale = Vector3.One * (w.Bandaged ? 1f : _tie);
        }

        float fadeStep = d / Mathf.Max(LiveTuning.Get("health.tear_fade", Constants.HealthTearFade), 0.05f);
        for (int i = _fading.Count - 1; i >= 0; i--)
        {
            var w = _fading[i];
            w.Fade += fadeStep;
            float a = 1f - Mathf.Clamp(w.Fade, 0f, 1f);
            float s = Mathf.Max(0.001f, a);
            Tint(w.Tear, new Color(0.35f, 0.22f, 0.16f, a));
            Tint(w.Stain, new Color(0.55f, 0.05f, 0.06f, a));
            Tint(w.Wrap, new Color(0.91f, 0.886f, 0.831f, a));
            Tint(w.Rim, new Color(0.10f, 0.07f, 0.05f, a));
            if (w.Tear != null) w.Tear.Scale = Vector3.One * s;
            if (w.Stain != null) w.Stain.Scale = Vector3.One * s;
            if (w.Wrap != null) w.Wrap.Scale = Vector3.One * s;
            if (w.Rim != null) w.Rim.Scale = Vector3.One * s;
            if (w.Fade >= 1f) { FreeWound(w); _fading.RemoveAt(i); }
        }

        _edge?.Drive(_drain, inner, LiveTuning.Get("health.edge_sat_min", Constants.HealthEdgeSatMin),
            Constants.HealthDofDistance, Constants.HealthDofAmount);
        DriveDof();
    }

    void FollowStoop()
    {
        var extra = _mesh.Rotation - _meshRot;
        var basis = Basis.FromEuler(extra);
        _anchor.Position = _mesh.Position;
        _anchor.Rotation = extra;
        _gear ??= _body.GetNodeOrNull<Node3D>("Visual/Gear");
        Pin(_gear, Vector3.Zero, basis);
        Pin(_visor, _visorHome, basis);
    }

    void Pin(Node3D node, Vector3 home, Basis basis)
    {
        if (node == null) return;
        node.Position = _mesh.Position + basis * (home - _meshHome);
        node.Rotation = _mesh.Rotation - _meshRot;
    }

    void DriveDof()
    {
        var cam = _body?.GetViewport()?.GetCamera3D() ?? _cam;
        if (cam != null && _ownsDof && cam.Attributes == _dof) cam.Attributes = null;
        _ownsDof = false;
        _dof = null;
    }

    Vector3 ClosestOnBody(Vector3 world)
    {
        var local = _body.ToLocal(world);
        float r = Constants.CapsuleRadius;
        float y0 = r;
        float y1 = Mathf.Max(y0 + 0.05f, Constants.CapsuleHeight - r);
        if (local.Y >= y1)
        {
            var cap = new Vector3(0f, y1, 0f);
            var d = local - cap;
            return _body.ToGlobal(cap + (d.LengthSquared() < 0.0001f ? Vector3.Forward : d.Normalized()) * r);
        }
        if (local.Y <= y0)
        {
            var cap = new Vector3(0f, y0, 0f);
            var d = local - cap;
            return _body.ToGlobal(cap + (d.LengthSquared() < 0.0001f ? Vector3.Forward : d.Normalized()) * r);
        }
        var side = new Vector3(local.X, 0f, local.Z);
        if (side.LengthSquared() < 0.0001f) side = Vector3.Forward;
        return _body.ToGlobal(new Vector3(0f, local.Y, 0f) + side.Normalized() * r);
    }

    void Place(Wound w)
    {
        var at = w.LocalPoint;
        var radial = new Vector3(at.X, 0f, at.Z);
        // A small inset keeps a side slot inside the silhouette. The outer face still clears the capsule.
        if (radial.LengthSquared() > 0.0001f) at -= radial.Normalized() * 0.045f;
        var local = at - _meshHome;
        foreach (var m in new[] { w.Tear, w.Stain, w.Wrap, w.Rim })
        {
            m.Position = local;
            _anchor.AddChild(m);
        }
        var outDir = radial.LengthSquared() > 0.0001f ? radial.Normalized() : Vector3.Forward;
        w.Tear.Position += outDir * 0.04f;
        w.Stain.Position += Vector3.Up * 0.03f;
        w.Wrap.Position += Vector3.Up * 0.04f;
        w.Rim.Visible = false;
    }

    void BuildOutline(Wound w)
    {
        if (w.Rim == null || w.Wrap == null) return;
        var radial = new Vector3(w.LocalPoint.X, 0f, w.LocalPoint.Z);
        var outDir = radial.LengthSquared() > 0.0001f ? radial.Normalized() : Vector3.Forward;
        w.Rim.Mesh = new QuadMesh { Size = new Vector2(0.15f, 0.17f) };
        w.Rim.Position = w.Wrap.Position + outDir * 0.07f;
        w.Rim.Basis = Basis.LookingAt(outDir, Vector3.Up);
        w.Wrap.Position += outDir * 0.12f;
        if (w.Rim.MaterialOverride is StandardMaterial3D rim)
        {
            rim.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
            rim.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        }
    }

    MeshInstance3D Marker(string name, Mesh mesh, Color color)
    {
        var m = new MeshInstance3D
        {
            Name = name,
            Mesh = mesh,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D { AlbedoColor = color, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
        };
        // Playtest 12/10 (Oriid): the capsule-era wound blocks (tears, red stains, wraps) floated round the real model's feet.
        // The bookkeeping stays (bandage, heal, tests); the boxes no longer render. Canon also has no blood.
        if (name.StartsWith("Tear") || name.StartsWith("Blood") || name.StartsWith("Wrap") || name.StartsWith("Rim")) Remiris.World.LayerSwap.Set(m, 0);
        if (_anchor != null && name is "PostureRead" or "BreathPuff") _anchor.AddChild(m);
        else if (name is "PostureRead" or "BreathPuff" && _body != null) _body.AddChild(m);
        return m;
    }

    static void Tint(MeshInstance3D m, Color c)
    {
        if (m?.MaterialOverride is StandardMaterial3D mat) mat.AlbedoColor = c;
    }

    /// <summary>Start one exhale now. The chest heave and the puff share this clock.</summary>
    public void DebugBeginExhale()
    {
        _breathT = 0f;
        _exhaling = true;
        _exhaleAge = 0f;
        SpawnPuff(Mathf.Clamp(_health == null || _health.MaxHealth <= 0f ? 0.2f : _health.Current / _health.MaxHealth, 0.01f, 0.35f));
    }

    public static float BreathPeriod(float frac)
    {
        float hurt = LiveTuning.Get("health.breath_hurt", Constants.HealthBreathHurt);
        float mid = LiveTuning.Get("health.breath_mid", Constants.HealthBreathMid);
        float down = LiveTuning.Get("health.breath_down", Constants.HealthBreathDown);
        if (frac >= 0.15f) return Mathf.Lerp(mid, hurt, Mathf.Clamp((frac - 0.15f) / 0.20f, 0f, 1f));
        return Mathf.Lerp(down, mid, Mathf.Clamp(frac / 0.15f, 0f, 1f));
    }

    void TickBreath(float d, float frac)
    {
        bool gate = frac <= LiveTuning.Get("health.hurt_enter", Constants.HealthHurtEnter);
        if (!gate && frac >= LiveTuning.Get("health.hurt_exit", Constants.HealthHurtExit))
        {
            _breathT = 0f;
            _exhaling = false;
        }
        else if (gate && !CastingOverHead())
        {
            float period = BreathPeriod(frac);
            if (frac < 0.15f) period += Mathf.Sin(Time.GetTicksMsec() * 0.001f) * 0.1f;
            _breathT += d;
            if (_breathT >= period)
            {
                _breathT = 0f;
                _exhaling = true;
                _exhaleAge = 0f;
                SpawnPuff(frac);
            }
        }
        if (_exhaling)
        {
            _exhaleAge += d;
            float exhale = BreathPeriod(Mathf.Clamp(frac, 0.01f, 0.35f)) * Constants.HealthBreathExhale;
            if (_exhaleAge > exhale) _exhaling = false;
            if (_mesh != null && _exhaling)
            {
                float k = Mathf.Sin(Mathf.Clamp(_exhaleAge / Mathf.Max(exhale, 0.05f), 0f, 1f) * Mathf.Pi);
                _mesh.Position += new Vector3(0f, -0.012f * k, 0.01f * k);
            }
        }
        for (int i = _puffs.Count - 1; i >= 0; i--)
        {
            var p = _puffs[i];
            p.Age += d;
            if (p.Age < 0f)
            {
                if (GodotObject.IsInstanceValid(p.Mesh)) p.Mesh.Visible = false;
                continue;
            }
            if (GodotObject.IsInstanceValid(p.Mesh)) p.Mesh.Visible = true;
            float t = p.Age / Mathf.Max(p.Life, 0.05f);
            if (t >= 1f || !GodotObject.IsInstanceValid(p.Mesh))
            {
                if (GodotObject.IsInstanceValid(p.Mesh)) p.Mesh.QueueFree();
                _puffs.RemoveAt(i);
                continue;
            }
            float grow = 1f - Mathf.Pow(1f - t, 2f);
            float size = Mathf.Lerp(p.Start, p.End, grow);
            float alpha = t < 0.12f ? Mathf.SmoothStep(0f, 0.12f, t) * p.Peak
                : t < 0.30f ? p.Peak
                : p.Peak * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.30f) / 0.70f));
            p.Vel += Vector3.Up * Constants.HealthBreathLift * d;
            if (p.Vel.Y > Constants.HealthBreathRiseCap) p.Vel = new Vector3(p.Vel.X, Constants.HealthBreathRiseCap, p.Vel.Z);
            p.Vel *= Mathf.Exp(-Constants.HealthBreathDrag * d);
            p.Mesh.GlobalPosition += p.Vel * d;
            p.Mesh.Scale = new Vector3(size, size * Constants.HealthBreathStretch, 1f);
            FacePuff(p.Mesh, p.Vel);
            if (p.Mesh.MaterialOverride is StandardMaterial3D mat)
            {
                var c = BreathTint;
                mat.AlbedoColor = new Color(c.R, c.G, c.B, alpha * p.FadeMul);
            }
        }
    }

    void SpawnPuff(float frac)
    {
        if (_body == null) return;
        BreathPuffs++;
        float end = Mathf.Lerp(LiveTuning.Get("health.breath_end", Constants.HealthBreathEnd), Constants.HealthBreathEndDown, 0f);
        float peak = BreathPeak(frac);
        float life = Mathf.Lerp(Constants.HealthBreathLife, Constants.HealthBreathLifeDown, Mathf.Clamp((0.35f - frac) / 0.34f, 0f, 1f));
        float forward = Mathf.Lerp(LiveTuning.Get("health.breath_forward", Constants.HealthBreathForward), Constants.HealthBreathForwardDown, Mathf.Clamp((0.35f - frac) / 0.34f, 0f, 1f));
        float start = LiveTuning.Get("health.breath_start", Constants.HealthBreathStart);
        int count = Mathf.RoundToInt(Constants.HealthBreathSprites);
        var fwd = -_body.GlobalBasis.Z; fwd.Y = 0f;
        if (fwd.LengthSquared() < 0.0001f) fwd = Vector3.Forward;
        fwd = fwd.Normalized();
        var side = fwd.Cross(Vector3.Up);
        float up = Constants.CapsuleHeight - Constants.HealthBreathBelowCrown;
        var mouth = _body.GlobalPosition + Vector3.Up * up + fwd * (Constants.CapsuleRadius + Constants.HealthBreathMouth);
        var toCam = TowardCamera(mouth, fwd);
        var inherit = _body is CharacterBody3D body ? body.Velocity * Constants.HealthBreathInherit : Vector3.Zero;
        var host = _body.GetParent() ?? _body;
        var rng = new RandomNumberGenerator { Seed = 14017 };
        float span = 0.25f;
        float gap = 99f;
        var placed = new System.Collections.Generic.List<Vector3>();
        for (int i = 0; i < count; i++)
        {
            float lane = (i - (count - 1) * 0.5f) * Constants.HealthBreathLane;
            float lateral = rng.RandfRange(-Constants.HealthBreathSpread, Constants.HealthBreathSpread);
            var mesh = new MeshInstance3D
            {
                Name = "BreathSprite",
                Mesh = new QuadMesh { Size = Vector2.One },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                MaterialOverride = PuffMaterial(rng.Randi() % 4, peak * (i == 0 ? 1f : i == 1 ? 0.55f : 0.32f)),
            };
            host.AddChild(mesh);
            mesh.GlobalPosition = mouth + side * (lane + lateral) + Vector3.Up * rng.RandfRange(-0.01f, 0.015f);
            var vel = toCam * forward + Vector3.Up * Constants.HealthBreathRise + side * lateral + inherit;
            mesh.Scale = new Vector3(start, start * Constants.HealthBreathStretch, 1f);
            FacePuff(mesh, vel);
            _puffs.Add(new Puff { Mesh = mesh, Vel = vel, Life = life, Start = start, End = end, Peak = peak, FadeMul = i == 0 ? 1f : i == 1 ? 0.55f : 0.32f, Spin = Mathf.DegToRad(rng.RandfRange(-25f, 25f)), Age = -i * (span / Mathf.Max(1, count)) });
            foreach (var prev in placed)
                gap = Mathf.Min(gap, mesh.GlobalPosition.DistanceTo(prev));
            placed.Add(mesh.GlobalPosition);
        }
        var fromBody = mouth - _body.GlobalPosition;
        LastPuffCount = count;
        LastPuffPeak = peak;
        LastPuffEnd = end;
        LastPuffRise = Constants.HealthBreathRise;
        LastPuffHeight = fromBody.Y;
        LastPuffForward = fromBody.Dot(fwd);
        LastPuffGap = count < 2 ? Constants.HealthBreathLane : gap;
        LastPuffStretch = Constants.HealthBreathStretch;
    }

    /// <summary>One live sprite, for the contrast read. Alpha already includes the peak.</summary>
    public struct BreathBit
    {
        public Vector3 Position;
        public Vector3 Drift;
        public float Across;
        public float Along;
        public float Alpha;
        public Color Tint;
    }

    public System.Collections.Generic.List<BreathBit> BreathBits()
    {
        var list = new System.Collections.Generic.List<BreathBit>();
        foreach (var p in _puffs)
        {
            if (p.Age < 0f || p.Mesh == null || !GodotObject.IsInstanceValid(p.Mesh)) continue;
            var tint = BreathTint;
            float alpha = p.Peak;
            if (p.Mesh.MaterialOverride is StandardMaterial3D mat)
            {
                tint = mat.AlbedoColor;
                alpha = mat.AlbedoColor.A;
            }
            list.Add(new BreathBit
            {
                Position = p.Mesh.GlobalPosition,
                Drift = p.Vel,
                Across = p.Mesh.Scale.X,
                Along = p.Mesh.Scale.Y,
                Alpha = alpha,
                Tint = tint,
            });
        }
        return list;
    }

    public static Image BreathMask() => _puffImg;

    static readonly Color BreathTint = new(0.48f, 0.58f, 0.66f);

    Vector3 TowardCamera(Vector3 from, Vector3 fwd)
    {
        var cam = _body.GetViewport()?.GetCamera3D();
        var to = fwd;
        if (cam != null)
        {
            to = cam.GlobalPosition - from;
            to.Y = 0f;
            if (to.LengthSquared() < 0.0001f) to = fwd;
            else to = to.Normalized();
        }
        var drift = to * 0.8f + fwd * 0.45f;
        return drift.LengthSquared() < 0.0001f ? fwd : drift.Normalized();
    }

    void FacePuff(MeshInstance3D mesh, Vector3 drift)
    {
        var cam = _body?.GetViewport()?.GetCamera3D();
        var view = cam != null ? cam.GlobalPosition - mesh.GlobalPosition : Vector3.Back;
        if (view.LengthSquared() < 0.0001f) view = Vector3.Back;
        view = view.Normalized();
        var along = drift - view * drift.Dot(view);
        if (along.LengthSquared() < 0.0001f) along = Vector3.Up - view * view.Dot(Vector3.Up);
        if (along.LengthSquared() < 0.0001f) along = Vector3.Right;
        along = along.Normalized();
        var across = along.Cross(view).Normalized();
        mesh.GlobalBasis = new Basis(across, along, view);
    }

    /// <summary>0.42 from 35% through 25% HP, then 0.45 at 15% and at 1 HP.</summary>
    public static float BreathPeak(float frac)
    {
        float hi = LiveTuning.Get("health.breath_peak", Constants.HealthBreathPeak);
        float lo = LiveTuning.Get("health.breath_peak_down", Constants.HealthBreathPeakDown);
        if (frac >= 0.25f) return hi;
        if (frac <= 0.15f) return lo;
        return Mathf.Lerp(lo, hi, (frac - 0.15f) / 0.10f);
    }

    bool CastingOverHead()
    {
        var caster = _body?.GetNodeOrNull<Remiris.Field.PolarityCaster>("PolarityCaster");
        if (caster == null) return false;
        var left = caster.SealOf(Remiris.Field.Hand.Left);
        var right = caster.SealOf(Remiris.Field.Hand.Right);
        return (left != null && left.Visible) || (right != null && right.Visible);
    }

    sealed class Puff
    {
        public MeshInstance3D Mesh;
        public Vector3 Vel;
        public float Age, Life, Start, End, Peak, FadeMul, Spin;
    }

    static readonly Texture2D[] _puffTex = new Texture2D[4];
    static Image _puffImg;
    static StandardMaterial3D PuffMaterial(uint variant, float peak)
    {
        int v = (int)(variant % 4);
        var tex = _puffTex[v] ?? (_puffTex[v] = PuffTexture(v + 1));
        return new StandardMaterial3D
        {
            AlbedoColor = new Color(BreathTint.R, BreathTint.G, BreathTint.B, peak),
            AlbedoTexture = tex,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Disabled,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            ProximityFadeEnabled = true,
            ProximityFadeDistance = Constants.HealthBreathFade,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps,
        };
    }

    static Texture2D PuffTexture(int seed)
    {
        const int n = 128;
        var img = Image.CreateEmpty(n, n, true, Image.Format.Rgba8);
        float mid = (n - 1) * 0.5f;
        var edge = new Color(0.42f, 0.48f, 0.54f);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float r = new Vector2(x - mid, y - mid).Length() / mid;
                float noise = ValueNoise((x / mid) * 1.5f + seed * 3f, (y / mid) * 1.5f);
                noise = noise * 0.65f + 0.35f * ValueNoise((x / mid) * 3f + seed, (y / mid) * 3f + 2f);
                float fall = r >= 1f ? 0f : Mathf.Pow(Mathf.Clamp(1f - r, 0f, 1f), 1.7f);
                float a = fall * (0.45f + 0.55f * noise);
                var col = Colors.White.Lerp(edge, Mathf.SmoothStep(0.25f, 1f, r));
                img.SetPixel(x, y, new Color(col.R, col.G, col.B, a));
            }
        img.GenerateMipmaps();
        _puffImg ??= img;
        return ImageTexture.CreateFromImage(img);
    }

    static float ValueNoise(float x, float y)
    {
        int x0 = Mathf.FloorToInt(x);
        int y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        float ux = fx * fx * (3f - 2f * fx), uy = fy * fy * (3f - 2f * fy);
        float a = Hash(x0, y0), b = Hash(x0 + 1, y0), c = Hash(x0, y0 + 1), d = Hash(x0 + 1, y0 + 1);
        return Mathf.Lerp(Mathf.Lerp(a, b, ux), Mathf.Lerp(c, d, uy), uy);
    }

    static float Hash(int x, int y)
    {
        int n = x * 374761393 + y * 668265263;
        n = (n ^ (n >> 13)) * 1274126177;
        return (n & 0x7fffffff) / (float)int.MaxValue;
    }

    static void FreeWound(Wound w)
    {
        w.Tear?.QueueFree();
        w.Stain?.QueueFree();
        w.Wrap?.QueueFree();
        w.Rim?.QueueFree();
    }
}
