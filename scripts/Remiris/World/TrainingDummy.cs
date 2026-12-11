using System.Collections.Generic;
using System.Linq;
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
    /// <summary>Test-room practice target. Untouched dummies never idle-reset. A hit or heal starts a 60 s clock.</summary>
    public bool PracticeMode;
    public float PracticeIdleLimit = TestRoomIdle;
    public string PracticeGroup = "";
    public bool PracticeTouched { get; private set; }
    public float PracticeIdle { get; private set; }
    public int PracticeResets { get; private set; }
    public bool HasArmor { get; private set; }
    public bool HasWeapon { get; private set; }
    public void AttachGear(bool armor) { if (armor) HasArmor = true; else HasWeapon = true; }
    public void StripGear(bool armor) { if (armor) HasArmor = false; else HasWeapon = false; }
    public const float TestRoomIdle = 60f;
    public static readonly List<TrainingDummy> PracticeAll = new();

    System.Collections.Generic.List<MeshInstance3D> _parts = new();
    StandardMaterial3D _flashOverlay, _downOverlay;
    /// <summary>The detailed figure's meshes (combat overhaul).</summary>
    public int ModelParts => _parts.Count;
    Label3D _label;
    StandardMaterial3D _mat;
    Color _baseColor = Remiris.Shared.PolarityVisuals.SinteredStone; // Dark Cloud palette
    Transform3D _home;
    float _homeDamp;
    float _respawnTimer = -1f;
    float _flash;
    bool _pendingReset;
    float _homeHealth;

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
        _homeHealth = Health.Current;
        if (PracticeMode) PracticeAll.Add(this);
        Health.OnDamaged += (_, _) => NotePracticeTouch();
        Health.OnHealed += _ => NotePracticeTouch();
        _mat = new StandardMaterial3D { AlbedoColor = _baseColor };
        foreach (var c in GetChildren())
            if (c is MeshInstance3D mi) mi.MaterialOverride = _mat;
        // combat overhaul (Oriid 12/10): a detailed straw-and-timber practice man instead of the pill
        _parts = DummyLook.Dress(this, IsAlly ? PolarityVisuals.Verdigris : IsTeacher ? new Color(0.75f, 0.6f, 0.2f) : null);
        _flashOverlay = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoColor = new Color(Remiris.Feedback.FeedbackCatalog.HitFlash, 0.65f) };
        _downOverlay = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoColor = new Color(0.05f, 0.04f, 0.04f, 0.45f) };

        Health.OnDamaged += (amt, src) =>
        {
            _flash = Remiris.Feedback.FeedbackCatalog.HitFlashTime;
            FlashCount++; LastDamage = amt;
            var world = GetTree().CurrentScene ?? GetParent();
            Remiris.Feedback.DamageNumber.Spawn(world, GlobalPosition + Vector3.Up * 2.2f, amt, amt >= Remiris.Feedback.FeedbackCatalog.HeavyHitDamage);
        };
        Health.OnDeath += HandleDeath;
    }

    public override void _ExitTree()
    {
        PracticeAll.Remove(this);
    }

    public void NotePracticeTouch()
    {
        if (!PracticeMode) return;
        if (!string.IsNullOrEmpty(PracticeGroup))
        {
            foreach (var other in PracticeAll)
                if (other.PracticeGroup == PracticeGroup) other.MarkPracticeTouched();
        }
        else MarkPracticeTouched();
    }

    void MarkPracticeTouched()
    {
        PracticeTouched = true;
        PracticeIdle = PracticeIdleLimit;
    }

    /// <summary>Tests skip the real minute. Untouched targets ignore the advance.</summary>
    public void AdvancePractice(float seconds) => TickPractice(seconds);

    void TickPractice(float d)
    {
        if (!PracticeMode || !PracticeTouched || Health == null || Health.IsDead) return;
        var host = StatusHost.FindOn(this);
        if (host != null && host.Active.Count > 0) MarkPracticeTouched();
        PracticeIdle -= d;
        if (PracticeIdle > 0f) return;
        if (!string.IsNullOrEmpty(PracticeGroup))
        {
            foreach (var other in PracticeAll.ToArray())
                if (other.PracticeGroup == PracticeGroup) other.QueuePracticeReset();
        }
        else QueuePracticeReset();
    }

    void QueuePracticeReset()
    {
        PracticeTouched = false;
        PracticeIdle = 0f;
        RestoreNow();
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
            if (_respawnTimer <= 0f)
            {
                _pendingReset = true;
                Sleeping = false;
                CanSleep = false;
                if (Health != null && Health.IsDead) Health.Revive();
            }
        }
        if (_flash > 0f) _flash -= d;
        TickPractice(d);
        // Hit flash: sheet white (#FFFAF0) for a beat, emissive so it reads in the dark plaza too.
        _mat.AlbedoColor = Health.IsDead ? PolarityVisuals.Basalt.Lerp(PolarityVisuals.OverloadCritical, 0.35f)
            : _flash > 0f ? Remiris.Feedback.FeedbackCatalog.HitFlash : _baseColor;
        _mat.EmissionEnabled = _flash > 0f;
        _mat.Emission = Remiris.Feedback.FeedbackCatalog.HitFlash;
        _mat.EmissionEnergyMultiplier = 1.5f;
        DummyLook.Tint(_parts, Health.IsDead ? _downOverlay : _flash > 0f ? _flashOverlay : null);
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
        if (PracticeMode && _homeHealth > 0f && _homeHealth < Health.MaxHealth - 0.01f) Health.SetCurrent(_homeHealth);
        PracticeTouched = false;
        PracticeIdle = 0f;
        PracticeResets++;
    }
}
