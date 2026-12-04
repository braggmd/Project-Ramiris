using System;
using Godot;
using Remiris.Characters;
using Remiris.Field;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.World;

/// <summary>
/// Crystal conduit prop for the Resonant verbs resonant_weld / resonant_unbind (BUILD_CONTEXT.md §7 world skills,
/// ALPHA_SPRINT W2D3-01: "Resonant Fire() calls existing world verbs on traced conduit"; "Conduit is a toy and a threat").
/// Bound = stable and quiet. Unbound = ringing: every ConduitRingInterval it throws a resonant pulse that nudges
/// loose props and hurts anything alive nearby (the pulse numbers and the ringing behaviour are PROTOTYPE).
/// </summary>
public partial class Conduit : StaticBody3D
{
    [Export] public bool StartBound = true;

    public bool IsBound { get; private set; }
    public int RingCount { get; private set; }
    public int WeldCount { get; private set; }
    public int UnbindCount { get; private set; }
    public event Action<Conduit> OnStateChanged;

    StandardMaterial3D _mat;
    OmniLight3D _light;
    Label3D _label;
    float _ringTimer;
    float _t;

    public override void _Ready()
    {
        AddToGroup("conduit");
        _mat = PolarityFx.Glow(PolarityVisuals.ConduitBound, 1.5f, 0.85f);
        foreach (var c in GetChildren()) if (c is MeshInstance3D mi) mi.MaterialOverride = _mat;
        _light = GetNodeOrNull<OmniLight3D>("Light") ?? new OmniLight3D { OmniRange = 5f, Position = new Vector3(0, 1.2f, 0) };
        if (_light.GetParent() == null) AddChild(_light);
        _label = GetNodeOrNull<Label3D>("Label3D");
        SetBound(StartBound, silent: true);
    }

    public int KnockCount { get; private set; }
    public void Weld() { WeldCount++; SetBound(true); }
    /// <summary>PROTOTYPE Kinetic interaction: knocking the conduit makes it throw one pulse; bound/unbound state unchanged.</summary>
    public void Knock() { KnockCount++; Ring(); }
    public void Unbind() { UnbindCount++; SetBound(false); }

    void SetBound(bool bound, bool silent = false)
    {
        IsBound = bound;
        _ringTimer = LiveTuning.ConduitRingInterval;
        var c = bound ? PolarityVisuals.ConduitBound : PolarityVisuals.ConduitRinging;
        _mat.AlbedoColor = new Color(c, 0.85f); _mat.Emission = c;
        _light.LightColor = c;
        _light.LightEnergy = bound ? 1.5f : 3f;
        if (_label != null) _label.Text = bound ? "Conduit\nBOUND" : "Conduit\nRINGING";
        if (!silent) OnStateChanged?.Invoke(this);
    }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        _t += d;
        if (IsBound) { _light.LightEnergy = 1.5f + 0.3f * Mathf.Sin(_t * 2f); return; }
        _light.LightEnergy = 2.5f + 1.5f * Mathf.Abs(Mathf.Sin(_t * 9f)); // ringing flicker
        _ringTimer -= d;
        if (_ringTimer <= 0f) { _ringTimer = LiveTuning.ConduitRingInterval; Ring(); }
    }

    /// <summary>Unbound conduit throws a resonant pulse into the local volume.</summary>
    public void Ring()
    {
        RingCount++;
        var center = GlobalPosition + Vector3.Up * 1.0f;
        Remiris.Audio.AudioHooks.Play("conduit_ring", center);
        PolarityFx.Ring(GetTree().CurrentScene ?? GetParent(), center, PolarityVisuals.ConduitRinging, LiveTuning.ConduitRingRadius, 0.7f)
            .RotationDegrees = new Vector3(90, 0, 0);
        using var q = new PhysicsShapeQueryParameters3D
        {
            Shape = new SphereShape3D { Radius = LiveTuning.ConduitRingRadius },
            Transform = new Transform3D(Basis.Identity, center),
            CollideWithBodies = true,
        };
        q.Exclude = new Godot.Collections.Array<Rid> { GetRid() };
        foreach (var hit in GetWorld3D().DirectSpaceState.IntersectShape(q, 32))
        {
            var col = hit["collider"].AsGodotObject();
            if (col is RigidBody3D rb && !rb.Freeze)
            {
                var dir = rb.GlobalPosition - center; dir.Y = Mathf.Max(dir.Y, 0.3f);
                rb.Sleeping = false;
                rb.ApplyCentralImpulse(dir.Normalized() * LiveTuning.ConduitRingImpulse);
            }
            else if (col is Remiris.Shared.IKnockbackable k && col is Node3D kn)
            {
                var dir = kn.GlobalPosition - center; dir.Y = 0f;
                k.ApplyKnockback(dir.Normalized() * LiveTuning.ConduitPlayerKnockback + Vector3.Up * 2f);   // v5: the ring shoves the player too
            }
            if (col is Node n) HealthComponent.FindOn(n)?.Damage(LiveTuning.ConduitRingDamage, this);
        }
    }
}
