using Godot;
using Remiris.Characters;
using Remiris.Shared;

namespace Remiris.World;

/// <summary>Upright training dummy. RigidBody3D so Kinetic can shove it; HealthComponent child takes melee damage.
/// On death (HealthComponent.OnDeath) it topples, then resets after RespawnDelay.</summary>
public partial class TrainingDummy : RigidBody3D
{
    [Export] public float RespawnDelay = 3f;
    /// <summary>v5: ally dummy (group "ally") for Dawnlight healing; never struck by Volt, never dazzled.</summary>
    [Export] public bool IsAlly;
    /// <summary>v6 debug placeholder teacher: hits on it earn Teacher XP (x1.5) instead of Dummy XP.</summary>
    [Export] public bool IsTeacher;
    /// <summary>Starting HP (0 = full). The ally starts damaged so the heal is visible.</summary>
    [Export] public float StartHealth;

    public HealthComponent Health { get; private set; }
    public int DeathsObserved { get; private set; }
    public int FlashCount { get; private set; }
    public float LastDamage { get; private set; }
    public bool Flashing => _flash > 0f;

    Label3D _label;
    StandardMaterial3D _mat;
    Color _baseColor = Remiris.Shared.PolarityVisuals.SinteredStone; // Dark Cloud palette
    Transform3D _home;
    float _homeDamp;
    float _respawnTimer = -1f;
    float _flash;
    bool _pendingReset;

    public override void _Ready()
    {
        Health = GetNode<HealthComponent>("HealthComponent");
        _label = GetNodeOrNull<Label3D>("Label3D");
        _home = GlobalTransform;
        _homeDamp = LinearDamp;
        AxisLockAngularX = true;
        AxisLockAngularZ = true;
        CanSleep = false;

        if (IsAlly)
        {
            AddToGroup("ally");
            _baseColor = PolarityVisuals.Verdigris.Lightened(0.25f);
        }
        if (StartHealth > 0f) Health.SetCurrent(StartHealth);
        _mat = new StandardMaterial3D { AlbedoColor = _baseColor };
        foreach (var c in GetChildren())
            if (c is MeshInstance3D mi) mi.MaterialOverride = _mat;

        Health.OnDamaged += (amt, src) =>
        {
            _flash = Remiris.Feedback.FeedbackCatalog.HitFlashTime;
            FlashCount++; LastDamage = amt;
            var world = GetTree().CurrentScene ?? GetParent();
            Remiris.Feedback.DamageNumber.Spawn(world, GlobalPosition + Vector3.Up * 2.2f, amt, amt >= Remiris.Feedback.FeedbackCatalog.HeavyHitDamage);
        };
        Health.OnDeath += HandleDeath;
    }

    void HandleDeath(HealthComponent h)
    {
        DeathsObserved++;
        AxisLockAngularX = false;
        AxisLockAngularZ = false;
        ApplyTorqueImpulse(new Vector3(30f, 0f, 10f));
        _respawnTimer = RespawnDelay;
        ClearOwnedEffects();
        GD.Print($"[Dummy] {Name} OnDeath");
    }

    /// <summary>Statuses, their timers, freeze, damp, and the status visuals belong to this dummy. Down and the later reset both drop them so nothing expires into a residue or keeps ticking through respawn.</summary>
    void ClearOwnedEffects()
    {
        _flash = 0f;
        StatusHost.FindOn(this)?.ClearAll();
        if (_mat != null)
        {
            _mat.AlbedoColor = Health != null && Health.IsDead ? PolarityVisuals.Basalt.Lerp(PolarityVisuals.OverloadCritical, 0.35f) : _baseColor;
            _mat.EmissionEnabled = false;
        }
        LinearDamp = _homeDamp;
        if (Freeze) { Freeze = false; Sleeping = false; }
    }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        if (_respawnTimer > 0f)
        {
            _respawnTimer -= d;
            if (_respawnTimer <= 0f) _pendingReset = true;
        }
        if (_flash > 0f) _flash -= d;
        // Hit flash: sheet white (#FFFAF0) for a beat, emissive so it reads in the dark plaza too.
        _mat.AlbedoColor = Health.IsDead ? PolarityVisuals.Basalt.Lerp(PolarityVisuals.OverloadCritical, 0.35f)
            : _flash > 0f ? Remiris.Feedback.FeedbackCatalog.HitFlash : _baseColor;
        _mat.EmissionEnabled = _flash > 0f;
        _mat.Emission = Remiris.Feedback.FeedbackCatalog.HitFlash;
        _mat.EmissionEnergyMultiplier = 1.5f;
        if (_label != null)
        {
            var host = StatusHost.FindOn(this);
            string tag = IsAlly ? "ALLY " : "";
            _label.Text = Health.IsDead ? $"{tag}{Name}\nDOWN" : $"{tag}{Name}\n{Mathf.CeilToInt(Health.Current)} / {Mathf.CeilToInt(Health.MaxHealth)}" + (host != null && host.IsStunned ? "\nSTUNNED" : "");
            _label.Modulate = host != null && host.IsStunned ? PolarityVisuals.Color(Polarity.Electrostatic).Lightened(0.4f) : IsAlly ? new Color(0.7f, 1f, 0.8f) : Colors.White;
        }
    }

    /// <summary>Stand the dummy back up on the next physics tick, even if it still reads DOWN.</summary>
    public void RestoreNow() { _respawnTimer = 0f; _pendingReset = true; }

    public override void _IntegrateForces(PhysicsDirectBodyState3D state)
    {
        if (!_pendingReset) return;
        _pendingReset = false;
        ClearOwnedEffects();
        state.Transform = _home;
        state.LinearVelocity = Vector3.Zero;
        state.AngularVelocity = Vector3.Zero;
        AxisLockAngularX = true;
        AxisLockAngularZ = true;
        Sleeping = false;
        Health.Revive();
    }
}
