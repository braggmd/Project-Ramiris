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
    MeshInstance3D _puff;
    Vector3 _meshHome, _visorHome;
    Vector3 _meshRot;
    HealthEdge _edge;
    HealthComponent _health;
    Camera3D _cam;
    CameraAttributesPractical _dof;
    MeshInstance3D _blur;
    bool _ownsDof;
    bool _hurt, _down;
    float _posture, _drain, _breathT, _puffT;
    float _tie;

    public int Stage { get; private set; }
    public float PostureWeight => _posture;
    public float EdgeDrain => _drain;
    public float LimpWeight { get; private set; }
    /// <summary>The limp is a look. It does not scale movement.</summary>
    public bool LimpAffectsSpeed => false;
    public int OpenCount => _open.Count;
    public int BreathPuffs { get; private set; }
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
        _puff = Marker("BreathPuff", new QuadMesh { Size = new Vector2(0.62f, 0.5f) }, new Color(0.94f, 0.96f, 0.98f, 0.55f));
        if (_puff.MaterialOverride is StandardMaterial3D fog)
        {
            fog.AlbedoTexture = FogDisc();
            fog.BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled;
        }
        _puff.Visible = false;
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
            Wrap = Marker("Wrap" + slot.Slot, new CylinderMesh { TopRadius = 0.07f, BottomRadius = 0.07f, Height = 0.16f }, new Color(0.75f, 0.08f, 0.08f)),
            Rim = Marker("Rim" + slot.Slot, new CylinderMesh { TopRadius = 0.078f, BottomRadius = 0.078f, Height = 0.17f }, new Color(0.16f, 0.13f, 0.11f)),
        };
        Place(w);
        if (slot.Slot is Slot.Forearm or Slot.UpperArm or Slot.Sleeve)
        {
            w.Wrap.Rotation = new Vector3(0f, 0f, Mathf.Pi / 2f);
            w.Rim.Rotation = w.Wrap.Rotation;
        }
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
            Tint(w.Wrap, Colors.White);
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

        float interval = Stage >= 2
            ? LiveTuning.Get("health.breath_down", Constants.HealthBreathDown)
            : LiveTuning.Get("health.breath_hurt", Constants.HealthBreathHurt);
        if (Stage == 0) { _breathT = 0f; _puff.Visible = false; }
        else
        {
            _breathT += d;
            if (_breathT >= interval) { _breathT = 0f; BreathPuffs++; _puffT = 0.35f; }
            _puffT = Mathf.Max(0f, _puffT - d);
            _puff.Visible = _puffT > 0f;
            _puff.Position = new Vector3(0f, 1.48f, -0.58f) - _meshHome;
            _puff.Scale = Vector3.One * (0.85f + _puffT * 1.4f);
        }

        float grow = d / Mathf.Max(LiveTuning.Get("health.blood_grow", Constants.HealthBloodGrow), 0.05f);
        foreach (var w in _open)
        {
            if (!w.Bandaged) w.Blood = Mathf.Min(1f, w.Blood + grow);
            bool arm = w.Where is Slot.Forearm or Slot.UpperArm;
            w.Stain.Visible = !w.Bandaged && w.Blood > 0.05f;
            w.Stain.Scale = new Vector3(0.4f + w.Blood, 1f, 0.4f + w.Blood);
            bool showWrap = w.Bandaged || (arm && (_tie > 0.02f || (w.Blood > 0.4f && Stage > 0)));
            w.Wrap.Visible = showWrap;
            if (w.Rim != null) w.Rim.Visible = showWrap;
            if (!w.Bandaged && _tie > 0.02f) Tint(w.Wrap, Colors.White.Lerp(new Color(0.7f, 0.12f, 0.12f), 1f - _tie));
            w.Wrap.Scale = Vector3.One * (w.Bandaged ? 1f : Mathf.Max(_tie, w.Blood > 0.4f && Stage > 0 ? 0.85f : 0f));
        }

        float fadeStep = d / Mathf.Max(LiveTuning.Get("health.tear_fade", Constants.HealthTearFade), 0.05f);
        for (int i = _fading.Count - 1; i >= 0; i--)
        {
            var w = _fading[i];
            w.Fade += fadeStep;
            float a = 1f - Mathf.Clamp(w.Fade, 0f, 1f);
            Tint(w.Tear, new Color(0.35f, 0.22f, 0.16f, a));
            Tint(w.Stain, new Color(0.55f, 0.05f, 0.06f, a));
            Tint(w.Wrap, new Color(1f, 1f, 1f, a));
            Tint(w.Rim, new Color(0.16f, 0.13f, 0.11f, a));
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
        if (cam == null) return;
        if (_dof != null && _ownsDof && _cam != null && _cam != cam && _cam.Attributes == _dof)
            _cam.Attributes = null;
        _cam = cam;
        if (_drain <= 0.02f)
        {
            if (_ownsDof && cam.Attributes == _dof) cam.Attributes = null;
            _ownsDof = false;
            _dof = null;
            return;
        }
        if (cam.Attributes is not CameraAttributesPractical existing)
        {
            _dof = new CameraAttributesPractical();
            cam.Attributes = _dof;
            _ownsDof = true;
        }
        else _dof = existing;
        _dof.DofBlurFarEnabled = true;
        _dof.DofBlurFarDistance = Constants.HealthDofDistance;
        _dof.DofBlurFarTransition = 2f;
        _dof.DofBlurAmount = Constants.HealthDofAmount * _drain;
        DriveBlur(cam);
    }

    const string BlurCode = @"shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
uniform sampler2D screen_tex : hint_screen_texture, filter_linear;
uniform sampler2D depth_tex : hint_depth_texture, filter_linear;
uniform float drain = 0.0;
uniform float dof_distance = 6.0;
uniform float near_plane = 0.05;
uniform float far_plane = 80.0;
void fragment() {
    float raw = texture(depth_tex, SCREEN_UV).x;
    float dist = (near_plane * far_plane) / max(far_plane - raw * (far_plane - near_plane), 0.05);
    float blur = smoothstep(dof_distance, dof_distance + 3.0, dist) * drain;
    vec2 px = vec2(0.02, 0.02) * blur;
    vec3 acc = texture(screen_tex, SCREEN_UV).rgb * 0.20;
    acc += texture(screen_tex, SCREEN_UV + vec2(px.x, 0.0)).rgb * 0.10;
    acc += texture(screen_tex, SCREEN_UV + vec2(-px.x, 0.0)).rgb * 0.10;
    acc += texture(screen_tex, SCREEN_UV + vec2(0.0, px.y)).rgb * 0.10;
    acc += texture(screen_tex, SCREEN_UV + vec2(0.0, -px.y)).rgb * 0.10;
    acc += texture(screen_tex, SCREEN_UV + vec2(px.x, px.y)).rgb * 0.10;
    acc += texture(screen_tex, SCREEN_UV + vec2(-px.x, px.y)).rgb * 0.10;
    acc += texture(screen_tex, SCREEN_UV + vec2(px.x, -px.y)).rgb * 0.10;
    acc += texture(screen_tex, SCREEN_UV + vec2(-px.x, px.y)).rgb * 0.10;
    ALBEDO = acc;
    ALPHA = blur;
}
";

    void DriveBlur(Camera3D cam)
    {
        if (_drain <= 0.02f)
        {
            if (_blur != null) _blur.Visible = false;
            return;
        }
        if (_blur == null || !GodotObject.IsInstanceValid(_blur))
        {
            _blur = new MeshInstance3D
            {
                Name = "HealthBlur",
                Mesh = new QuadMesh { Size = new Vector2(2.4f, 1.5f) },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                MaterialOverride = new ShaderMaterial { Shader = new Shader { Code = BlurCode } },
            };
        }
        if (_blur.GetParent() != cam)
        {
            _blur.GetParent()?.RemoveChild(_blur);
            cam.AddChild(_blur);
        }
        _blur.Position = new Vector3(0f, 0f, -0.45f);
        _blur.Visible = true;
        if (_blur.MaterialOverride is ShaderMaterial mat)
        {
            mat.SetShaderParameter("drain", _drain);
            mat.SetShaderParameter("dof_distance", Constants.HealthDofDistance);
            mat.SetShaderParameter("near_plane", cam.Near);
            mat.SetShaderParameter("far_plane", cam.Far);
        }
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
        w.Stain.Position += Vector3.Up * 0.03f;
        w.Wrap.Position += Vector3.Up * 0.04f;
        w.Rim.Position = w.Wrap.Position;
        w.Rim.Visible = false;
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
        if (_anchor != null && name is "PostureRead" or "BreathPuff") _anchor.AddChild(m);
        else if (name is "PostureRead" or "BreathPuff" && _body != null) _body.AddChild(m);
        return m;
    }

    static void Tint(MeshInstance3D m, Color c)
    {
        if (m?.MaterialOverride is StandardMaterial3D mat) mat.AlbedoColor = c;
    }

    static Texture2D _fog;
    static Texture2D FogDisc()
    {
        if (_fog != null && GodotObject.IsInstanceValid(_fog)) return _fog;
        const int n = 64;
        var img = Image.CreateEmpty(n, n, false, Image.Format.Rgba8);
        float mid = (n - 1) * 0.5f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = new Vector2(x - mid, y - mid).Length() / mid;
                float a = d >= 1f ? 0f : Mathf.Pow(1f - d, 3.2f) * 0.65f;
                img.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        _fog = ImageTexture.CreateFromImage(img);
        return _fog;
    }

    static void FreeWound(Wound w)
    {
        w.Tear?.QueueFree();
        w.Stain?.QueueFree();
        w.Wrap?.QueueFree();
        w.Rim?.QueueFree();
    }
}
