using System.Collections.Generic;
using Godot;
using Remiris.Shared;
using Remiris.World;
using Remiris.Tuning;

namespace Remiris.Field;

public enum FieldZoneKind { GravityWell, GravityHill, LuminousFlare, LuminousShroud, Mist }

/// <summary>
/// Short-lived field written at a point: gravitational well / hill, luminous flare / shroud.
/// Gravity follows the FIELD_GRAMMAR formula sketch: Phi_i(x) = -s G' (mu/pi) / |x - c|, F = -m grad Phi,
/// so every body accelerates the same regardless of mass (weight is bent, not added). Numbers are PROTOTYPE.
/// </summary>
public partial class FieldZone : Node3D
{
    public FieldZoneKind Kind;
    public float MuOverPi;          // gravitational magnitude (mu/pi in [0,1))
    public float Radius;
    public float Lifetime;
    public float Age { get; private set; }
    /// <summary>v6.2.10: a sustained dual keeps the field alive until the inputs release.</summary>
    public bool HeldOpen;
    public int BodiesAffected => _touched.Count;
    public Node Owner3D;            // caster body, excluded from effects
    public bool SparesAllies;       // v5 Sanctuary pulse: never pushes "ally" bodies
    public bool TaxOperator = true; // hill weighs the operator down (FIELD_GRAMMAR); off for the Sanctuary pulse

    readonly HashSet<ulong> _touched = new();
    float _statusTick;
    StandardMaterial3D _shell;
    readonly List<MeshInstance3D> _rings = new();
    float _vt;
    OmniLight3D _light;

    public static readonly List<FieldZone> Active = new();
    public override void _EnterTree() => Active.Add(this);
    public override void _ExitTree() => Active.Remove(this);

    public bool IsGravity => Kind is FieldZoneKind.GravityWell or FieldZoneKind.GravityHill;
    public float Sign => Kind == FieldZoneKind.GravityHill ? -1f : 1f;

    public override void _Ready()
    {
        // v5: the hill is Resonance's repel (Pair C side 1) and draws in Resonant teal; the shroud is parked.
        bool neg = Kind is FieldZoneKind.LuminousShroud;
        var pol = Kind == FieldZoneKind.GravityHill ? Polarity.Resonant : IsGravity ? Polarity.Gravitational : Polarity.Luminous;
        var c = PolarityVisuals.Color(pol, neg);
        switch (Kind)
        {
            case FieldZoneKind.GravityWell:
            case FieldZoneKind.GravityHill:
                // Art sheet: tightening rings around a black core; light bends at the rim.
                AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.35f, Height = 0.7f }, MaterialOverride = new StandardMaterial3D { AlbedoColor = PolarityVisuals.GravityCore, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded } });
                AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.42f, Height = 0.84f }, MaterialOverride = PolarityFx.Glow(PolarityVisuals.Accent(Polarity.Gravitational), 2f, 0.35f, cullFront: true) });
                for (int i = 0; i < 4; i++)
                {
                    var ring = new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = 0.95f, OuterRadius = 1f, Rings = 48, RingSegments = 6 }, MaterialOverride = PolarityFx.Glow(c, 3f, 0.9f) };
                    AddChild(ring); _rings.Add(ring);
                }
                _shell = PolarityFx.Glow(c, 0.6f, 0.08f, cullFront: true);
                AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = Radius, Height = Radius * 2f }, MaterialOverride = _shell });
                // Well: particles spawn on the rim and fall inward. Hill: spawn at the core and fly out.
                AddChild(Kind == FieldZoneKind.GravityWell
                    ? PolarityFx.Particles(c, 90, 1.0f, 0.5f, Vector3.Zero, Radius * 0.9f, false, -14f, 0.14f, 180f, null, 4f)
                    : PolarityFx.Particles(c, 90, 0.9f, 6f, Vector3.Zero, 0.3f, false, 8f, 0.14f));
                _light = PolarityFx.Light(c, 2.5f, Radius + 1f);
                break;
            case FieldZoneKind.LuminousFlare:
                // Art sheet: radiant star, long and short rays; bloom swells, then a clean flash.
                AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.3f, Height = 0.6f }, MaterialOverride = PolarityFx.Glow(PolarityVisuals.Accent(Polarity.Luminous), 8f) });
                PolarityFx.Star(GetParent() ?? this, Position, c, 2.2f, 1.2f);
                AddChild(PolarityFx.Particles(c, 60, 0.6f, 5f, Vector3.Zero, 0.2f, false, 0f, 0.12f));
                _light = PolarityFx.Light(c, 8f, Radius + 2f);
                break;
            case FieldZoneKind.LuminousShroud:
                _shell = new StandardMaterial3D
                {
                    AlbedoColor = new Color(c, 0.78f),
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                };
                AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = Radius, Height = Radius * 2f }, MaterialOverride = _shell });
                // Art sheet v2: "Shroud #2E2A3F with a faint gold rim" (gold at 25 %): back-face shell reads as a rim.
                var rim = PolarityFx.Glow(PolarityVisuals.SealGold, 1.2f, PolarityVisuals.ShroudRim.A);
                rim.CullMode = BaseMaterial3D.CullModeEnum.Front;
                AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = Radius * 1.03f, Height = Radius * 2.06f }, MaterialOverride = rim });
                AddChild(PolarityFx.Particles(c, 50, 1.5f, 0.6f, Vector3.Zero, Radius * 0.8f, false, -1f, 0.5f));
                // a shroud is light taken away: a negative light darkens the volume
                _light = new OmniLight3D { LightColor = Colors.White, LightEnergy = 3f, LightNegative = true, OmniRange = Radius + 1f };
                break;
        }
        if (Kind == FieldZoneKind.Mist)
        {
            // v5.1 Thermal pair combo (Hoarfrost first): a pale cloud; hides what is inside (Detection, shrouded status)
            var mc = PolarityVisuals.Status(StatusIds.Steam);
            _shell = new StandardMaterial3D
            {
                AlbedoColor = new Color(mc, 0.55f),
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            };
            AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = Radius, Height = Radius * 1.4f }, MaterialOverride = _shell, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = Radius * 0.7f, Height = Radius * 1.0f }, MaterialOverride = _shell, Position = new Vector3(Radius * 0.35f, 0.2f, 0f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = Radius * 0.65f, Height = Radius * 0.9f }, MaterialOverride = _shell, Position = new Vector3(-Radius * 0.3f, 0.1f, Radius * 0.25f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            AddChild(PolarityFx.Particles(mc, 70, 2.5f, 0.4f, Vector3.Up * 0.2f, Radius * 0.8f, false, 0.3f, 0.6f));
        }
        if (_light != null) AddChild(_light);
        if (Kind == FieldZoneKind.LuminousFlare) FlareBurst();
    }

    public override void _Process(double delta)
    {
        // Gravity rings: well = rings tighten inward toward the core; hill = rings travel outward.
        _vt += (float)delta;
        for (int i = 0; i < _rings.Count; i++)
        {
            float f = Mathf.PosMod(_vt * 0.6f + i / (float)_rings.Count, 1f);
            float k = Kind == FieldZoneKind.GravityWell ? 1f - f : f;
            float r = Mathf.Lerp(0.45f, Radius * 0.85f, k);
            _rings[i].Scale = Vector3.One * r;
            _rings[i].Rotation = new Vector3(0.25f * Mathf.Sin(i + _vt), _vt * 0.8f * Sign, 0.2f * Mathf.Cos(i));
            var m = (StandardMaterial3D)_rings[i].MaterialOverride;
            m.AlbedoColor = new Color(m.AlbedoColor, Mathf.Clamp(Kind == FieldZoneKind.GravityWell ? f * 1.5f : (1f - f) * 1.5f, 0f, 0.9f));
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        Age += d;
        if (HeldOpen) { if (Lifetime < Age + 1f) Lifetime = Age + 5f; }
        else if (Age >= Lifetime) { QueueFree(); return; }
        float fade = 1f - Mathf.Clamp((Age - Lifetime + 0.5f) / 0.5f, 0f, 1f);
        if (_light != null && Kind != FieldZoneKind.LuminousShroud) _light.LightEnergy = (Kind == FieldZoneKind.LuminousFlare ? 8f : 2.5f) * fade;

        if (IsGravity) ApplyGravity();
        else if (Kind == FieldZoneKind.LuminousShroud || Kind == FieldZoneKind.Mist)
        {
            if (Kind == FieldZoneKind.Mist && _shell != null) _shell.AlbedoColor = new Color(_shell.AlbedoColor, 0.55f * fade);
            _statusTick -= d;
            if (_statusTick <= 0f) { _statusTick = 0.25f; foreach (var h in HostsInside()) h.Apply(StatusIds.Shrouded); }
        }
    }

    void ApplyGravity()
    {
        var c = GlobalPosition;
        foreach (var hit in Query(Radius))
        {
            if (hit is not RigidBody3D rb || rb.Freeze || rb == Owner3D) continue;
            if (SparesAllies && rb.IsInGroup("ally")) continue;
            var to = c - rb.GlobalPosition;
            float r = to.Length();
            if (r > Radius) continue;
            float mul = StatusHost.FindOn(rb)?.Profile.Gravitational ?? 1f;
            _touched.Add(rb.GetInstanceId());
            rb.Sleeping = false;
            if (r < LiveTuning.GravCoreRadius && Sign > 0f)
            {
                rb.LinearVelocity *= 0.9f;   // inside the core the well holds rather than slingshots
                continue;
            }
            // |F| = m G' (mu/pi) / max(r,1)   (1/r potential gradient, softened near the core)
            float mag = rb.Mass * LiveTuning.GravG * MuOverPi * mul / Mathf.Max(r, 1f);
            rb.ApplyCentralForce(to.Normalized() * Sign * mag);
        }
    }

    /// <summary>Flare: light written into the volume dazzles and reveals every host with line of sight.</summary>
    void FlareBurst()
    {
        foreach (var h in HostsInside())
        {
            if (!LineOfSight(h.Body)) continue;
            if (!h.IsAlly) h.Apply(StatusIds.Dazzled);   // v5: the healing light never dazzles allies
            h.Apply(StatusIds.Revealed);
            _touched.Add(h.Body.GetInstanceId());
        }
    }

    public bool Contains(Vector3 p) => p.DistanceTo(GlobalPosition) <= Radius;

    IEnumerable<StatusHost> HostsInside()
    {
        foreach (var h in StatusHost.All.ToArray())
            if (h.IsInsideTree() && h.Body != null && Contains(h.Body.GlobalPosition + Vector3.Up * 0.3f)) yield return h;
    }

    bool LineOfSight(Node3D target)
    {
        using var q = PhysicsRayQueryParameters3D.Create(GlobalPosition, target.GlobalPosition + Vector3.Up * 0.8f);
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(q);
        return hit.Count == 0 || hit["collider"].AsGodotObject() == target;
    }

    IEnumerable<GodotObject> Query(float radius)
    {
        using var q = new PhysicsShapeQueryParameters3D
        {
            Shape = new SphereShape3D { Radius = radius },
            Transform = new Transform3D(Basis.Identity, GlobalPosition),
            CollideWithBodies = true,
        };
        foreach (var hit in GetWorld3D().DirectSpaceState.IntersectShape(q, 64))
            yield return hit["collider"].AsGodotObject();
    }
}
