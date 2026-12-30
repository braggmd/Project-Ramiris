using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Characters;
using Remiris.Shared;
using Remiris.World;
using Remiris.Tuning;

namespace Remiris.Field;

/// <summary>
/// Embodied Remiris (F). v5 (Oriid): the buff takes the element that is selected when you activate it, for 10 s at
/// 10 energy (both PROTOTYPE testing values; docs say 6 s). Every element keeps the documented base boost
/// (speed x1.35, jump x1.5) except where its own buff replaces it. Each of the six internal slots gets the buff Oriid
/// listed under that name:
///   Kinetic       - swings knock back, sprint barges NPCs / props aside, weapon +25%
///   Thermal       - heat trail, flammable aura (ignites flammables, oil flashes and burns you too), flame weapon
///   Electrostatic - unlimited wall-run (no timer, no falling), shock weapon that stuns, grab immunity
///   Gravitational - heavy: knockback / impulses on you x0.2, you shove props x4 harder
///   Luminous      - x3 speed, x3.5 jump (v5.1), intangible (no damage, but no attack / cast / items), run up and along
///                   walls with no speed loss
///   Resonant      - low gravity (x0.55, x0.35 while falling), jump x1.3: float further
/// The player reads the modifiers below; this node owns the timer, the aura look, the heat trail and the heat aura.
/// v5.1 swaps (Oriid): changing the power while embodied re-targets the buff without paying again.
///   One-handed power  - <see cref="SwapTo"/>(el, 0): aura and buffs switch to the new power at once.
///   Two-handed power  - the PRIMARY hand's power sets the aura; on a change <see cref="SwapTo"/>(el, 0.7): the new
///                       buff starts now and the old one keeps running for 0.7 s, both auras and both effect sets
///                       active together (numbers combine: best speed / jump / damage, lowest knockback / gravity).
/// Release-slow mode: <see cref="BeginLinger"/> cuts the time left to 1 s and fades the aura out.
/// </summary>
public partial class EmbodiedRemiris : Node
{
    public float Remaining { get; private set; }
    public float Duration { get; private set; } = Constants.EmbodiedDuration;
    public bool Active => Remaining > 0f;
    public Polarity Element { get; private set; } = Polarity.Kinetic;
    public int Activations { get; private set; }
    public float LastCost { get; private set; }

    /// <summary>v5.1 two-handed swap: the previous element keeps its buff for OverlapRemaining seconds.</summary>
    public Polarity Previous { get; private set; }
    public float OverlapRemaining { get; private set; }
    public bool Overlapping => Active && OverlapRemaining > 0f;
    public int Swaps { get; private set; }
    /// <summary>Fires when the buff ends, including the timer and an early deactivate. The player restores hand powers here.</summary>
    public event System.Action Ended;
    /// <summary>Dialogue round 9 (12/13): an embodiment began, with the power's name as the player reads it (lower case,
    /// "aqua", "draw", ...). AmbientLines answers it (emb_first_&lt;power&gt; once, a companion's first look).</summary>
    public static event System.Action<string> Began;
    /// <summary>Release-slow: lingering after the button was let go (fading out).</summary>
    public bool Lingering { get; private set; }

    bool Is(Polarity p) => Active && (Element == p || (OverlapRemaining > 0f && Previous == p));
    public bool HasBuff(Polarity p) => Is(p);
    float Best(System.Func<Polarity, float> f, bool max = true)
    {
        float a = f(Element);
        if (OverlapRemaining <= 0f) return a;
        float b = f(Previous);
        return max ? Mathf.Max(a, b) : Mathf.Min(a, b);
    }
    static float SpeedOf(Polarity p) => p == Polarity.Luminous ? LiveTuning.LightSpeedMult : p == Polarity.Aqua ? Constants.TideSpeedMult : LiveTuning.EmbodiedSpeedMult;
    static float JumpOf(Polarity p) => p switch
    {
        Polarity.Luminous => LiveTuning.LightJumpMult,
        Polarity.Resonant => LiveTuning.FloatJumpMult,
        _ => LiveTuning.EmbodiedJumpMult,
    };

    // ---- modifiers read by PlayerController / ParkourMovement / StanceCombat
    public float SpeedMult => !Active ? 1f : Best(SpeedOf);
    public float JumpMult => !Active ? 1f : Best(JumpOf);
    public float GravityMult(bool falling) => Is(Polarity.Resonant) ? (falling ? LiveTuning.FloatFallGravityMult : LiveTuning.FloatGravityMult) : 1f;
    public float WeaponDamageMult => Is(Polarity.Kinetic) ? LiveTuning.EmbodiedWeaponBonus : 1f;
    public float SwingKnockback => Is(Polarity.Kinetic) ? LiveTuning.EmbodiedSwingKnockback : 3f;
    public bool SprintBarge => Is(Polarity.Kinetic);
    public bool FlameWeapon => Is(Polarity.Thermal);
    public bool HeatAura => Is(Polarity.Thermal);
    public bool ShockWeapon => Is(Polarity.Electrostatic);
    public bool GrabImmune => Is(Polarity.Electrostatic);
    /// <summary>Incoming projectiles halt. Melee still lands, reduced by volt.embody_melee.</summary>
    public bool StopsProjectiles => Is(Polarity.Electrostatic);
    public float MeleeTakenMult => Is(Polarity.Electrostatic) ? LiveTuning.Get("volt.embody_melee", Constants.VoltEmbodyMelee) : 1f;
    public float KnockbackTakenMult => Is(Polarity.Gravitational) ? LiveTuning.HeavyKnockbackTaken : 1f;
    public float PushMult => Is(Polarity.Gravitational) ? LiveTuning.HeavyPushMult : 1f;
    public bool Intangible => Is(Polarity.Luminous);
    public bool UnlimitedWallRun => Is(Polarity.Electrostatic) || Is(Polarity.Luminous);
    public bool VerticalWallRun => Is(Polarity.Luminous);
    public bool NoWallSpeedLoss => Is(Polarity.Luminous);
    public string ActiveSet => !Active ? "" : OverlapRemaining > 0f ? $"{Elements.Name(Element)} + {Elements.Name(Previous)} ({OverlapRemaining:0.0}s)" : Elements.Name(Element);
    public string BuffName => Active ? $"{Elements.Name(Element)} - {ElementAbilities.EmbodiedOf(Element)?.Name}" : "";
    public string BuffSummary => Active ? ElementAbilities.EmbodiedOf(Element)?.Summary ?? "" : "";

    // ---- telemetry (HUD + tests)
    public int TrailEmbers { get; private set; }
    public int AuraHeatWrites { get; private set; }
    public int OilFlashes { get; private set; }
    public MeshInstance3D AuraShell { get; private set; }
    /// <summary>v5.1: the outgoing element's aura during a two-handed swap overlap (slightly larger shell, fading).</summary>
    public MeshInstance3D OldAuraShell { get; private set; }
    public bool OldAuraVisible => OldAuraShell != null && OldAuraShell.Visible;
    public Color OldAuraColor => PolarityVisuals.Color(Previous);
    public Color AuraColor => PolarityVisuals.Color(Element);
    public bool AuraVisible => AuraShell != null && AuraShell.Visible;

    CharacterBody3D _owner;
    Node3D _visual;
    StandardMaterial3D _shellMat, _oldShellMat;
    GpuParticles3D _oldMotes;
    OmniLight3D _light;
    GpuParticles3D _motes;
    MeshInstance3D _body;
    Material _bodyMat0;
    StandardMaterial3D _lightBodyMat;
    float _trailT, _auraT;
    Vector3 _lastTrail;

    // ---- 12/13 flair round 3: the body aura (PowerAura.cs)
    /// <summary>The live body aura (embodied, or the faint overflow of a deep power held in a hand); null when none.</summary>
    public BodyAura Aura => _aura != null && IsInstanceValid(_aura) && !_aura.Fading ? _aura : null;
    /// <summary>Tests and screenshots: force the overflow look (0.4 Spill .. 1.0 Brim); below 0 reads the power's depth.</summary>
    public static float LevelOverride = -1f;
    BodyAura _aura;
    bool _overflowOnly;

    /// <summary>The power's overflow look by its EmbodimentSurge depth: Spill 0.4, Run 0.6, Flood 0.8, Brim 1.0.</summary>
    public static float LevelOf(Polarity p)
    {
        if (LevelOverride >= 0f) return LevelOverride;
        foreach (var kv in Remiris.Systems.EmbodimentSurge.PolarityOf)
            if (string.Equals(kv.Value, p.ToString(), System.StringComparison.OrdinalIgnoreCase)) return Remiris.Systems.EmbodimentSurge.OverflowLook(kv.Key);
        return 0.4f;
    }

    bool DarkFor(Polarity p) => p == Polarity.Luminous && _owner != null && ElementWorld.ShadowSide(_owner);

    /// <summary>Opens (or re-targets) the body aura. peak = also play the release flash at the chest (the surge).</summary>
    void ShowAura(Polarity p, float strength, bool peak, float oldFade = 0.5f)
    {
        if (_visual == null || !IsInstanceValid(_visual)) return;
        bool dark = DarkFor(p);
        float level = LevelOf(p);
        if (_aura != null && IsInstanceValid(_aura) && !_aura.Fading && (_aura.Power != p || _aura.Dark != dark || !Mathf.IsEqualApprox(_aura.Level, level)))
        { _aura.FadeOut(oldFade); _aura = null; }
        if (_aura == null || !IsInstanceValid(_aura) || _aura.Fading)
        {
            _aura = BodyAura.Create(p, level, dark);
            _visual.AddChild(_aura);
            if (peak && _visual.IsInsideTree() && _owner?.GetParent() is { } world)
                PowerFlair.Release(world, _visual.GlobalPosition + Vector3.Up * 1.15f, Vector3.Up, p, 0.5f + 0.5f * level, dark);
        }
        _aura.Strength = strength;
    }

    void HideAura(float fade = 0.5f)
    {
        if (_aura != null && IsInstanceValid(_aura)) _aura.FadeOut(fade);
        _aura = null;
    }

    /// <summary>Not embodied: a power deepened to Flood or Brim spills a faint aura while it is charged in a hand
    /// (a stronger caster looks stronger). Spill and Run show nothing until embodied.</summary>
    public override void _Process(double delta)
    {
        if (Active || _owner is not Remiris.Player.PlayerController pc || pc.Caster == null) { _overflowOnly = false; return; }
        float best = 0f; Polarity bp = Polarity.Kinetic;
        foreach (var h in new[] { Hand.Left, Hand.Right })
        {
            if (!pc.Caster.IsChargingHand(h)) continue;
            float cap = pc.Caster.ChargeCapOf(h);
            float f = cap > 0f ? Mathf.Clamp(pc.Caster.ChargeSecondsOf(h) / cap, 0f, 1f) : 0f;
            if (f > best) { best = f; bp = pc.Caster.CastPower(h); }
        }
        bool show = best >= Constants.AuraOverflowCharge && LevelOf(bp) >= Constants.AuraOverflowLevel;
        if (show) { ShowAura(bp, Constants.AuraOverflowStrength * best, peak: false); _overflowOnly = true; }
        else if (_overflowOnly) { HideAura(0.35f); _overflowOnly = false; }
    }

    public void Setup(CharacterBody3D owner, Node3D visual)
    {
        _owner = owner; _visual = visual;
        _shellMat = PolarityFx.Glow(Colors.White, 1.6f, 0.22f, cullFront: true);
        AuraShell = new MeshInstance3D
        {
            Name = "EmbodiedAura",
            Mesh = new CapsuleMesh { Radius = Constants.CapsuleRadius * 1.45f, Height = Constants.CapsuleHeight * 1.12f },
            MaterialOverride = _shellMat,
            Position = new Vector3(0, Constants.CapsuleHeight * 0.5f, 0),
            Visible = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        visual.AddChild(AuraShell);
        _oldShellMat = PolarityFx.Glow(Colors.White, 1.6f, 0.22f, cullFront: true);
        OldAuraShell = new MeshInstance3D
        {
            Name = "EmbodiedAuraOld",
            Mesh = new CapsuleMesh { Radius = Constants.CapsuleRadius * 1.7f, Height = Constants.CapsuleHeight * 1.2f },
            MaterialOverride = _oldShellMat,
            Position = new Vector3(0, Constants.CapsuleHeight * 0.5f, 0),
            Visible = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        visual.AddChild(OldAuraShell);
        // 12/13 flair round 3: the capsule shells stay in the tree (tests and the HUD read them) but render on no
        // layer, as Visual/Body does under HumanRig: the body aura (PowerAura.cs) carries the look now
        Remiris.World.LayerSwap.Set(AuraShell, 0); Remiris.World.LayerSwap.Set(OldAuraShell, 0);
        _light = PolarityFx.Light(Colors.White, 0f, 4.5f);
        _light.Position = new Vector3(0, 1.1f, 0);
        visual.AddChild(_light);
        _body = visual.GetNodeOrNull<MeshInstance3D>("Body");
        _bodyMat0 = _body?.GetSurfaceOverrideMaterial(0);
        _lightBodyMat = PolarityFx.Glow(PolarityVisuals.Accent(Polarity.Luminous), 2.2f, 0.38f);
    }

    public bool TryActivate(RemirisEnergy energy, Polarity element)
    {
        if (Active) return false;
        float before = energy.Energy;
        if (!energy.TrySpendEnergy(LiveTuning.EmbodiedEnergyCost)) return false;
        LastCost = before - energy.Energy;
        Element = element;
        Duration = DebugSettings.EmbodiedDurationOverride > 0f ? DebugSettings.EmbodiedDurationOverride : LiveTuning.EmbodiedDuration;
        Remaining = Duration;
        Activations++;
        OverlapRemaining = 0f; Lingering = false;
        _trailT = _auraT = 0f;
        if (_owner != null) _lastTrail = _owner.GlobalPosition;
        ApplyLook();
        Remiris.Debugging.SessionLog.Embodiment("start", element.ToString());
        Began?.Invoke(Elements.Table.TryGetValue(element, out var info) ? info.DisplayName.ToLowerInvariant() : element.ToString().ToLowerInvariant());
        return true;
    }

    public void Deactivate()
    {
        bool was = Active;
        var power = Element.ToString();
        Remaining = 0f; OverlapRemaining = 0f; Lingering = false; ApplyLook();
        if (was) Remiris.Debugging.SessionLog.Embodiment("end", power);
        if (was) Ended?.Invoke();
    }

    /// <summary>v5.1: the power changed while embodied. overlap 0 = switch now (one-handed); &gt; 0 = old + new both run
    /// for that long (two-handed primary swap). Free: no new cost, the timer keeps running.</summary>
    public bool SwapTo(Polarity element, float overlap)
    {
        if (!Active || element == Element) return false;
        Previous = Element;
        Element = element;
        OverlapRemaining = overlap;
        Swaps++;
        if (overlap > 0f && GetParent() is Remiris.Player.PlayerController) Remiris.Systems.Achievements.Note("veiled_edge");   // pw_two: two Embodiments held at once
        if (_oldMotes != null) { _oldMotes.QueueFree(); _oldMotes = null; }
        if (overlap > 0f && _motes != null) { _oldMotes = _motes; _motes = null; }   // the old motes stay for the overlap
        ApplyLook();
        return true;
    }

    /// <summary>Release-slow mode: the button was let go - keep at most `linger` s, fading.</summary>
    public void BeginLinger(float linger)
    {
        if (!Active) return;
        Remaining = Mathf.Min(Remaining, linger);
        Lingering = true;
    }
    void ApplyLook()
    {
        if (AuraShell == null) return;
        bool on = Active;
        var c = PolarityVisuals.Color(Element);
        bool dark = on && DarkFor(Element);
        AuraShell.Visible = on;
        // 12/13 flair round 3: the shell is only a faint sheen now; the body aura carries the look
        _shellMat.AlbedoColor = dark ? new Color(0.08f, 0.05f, 0.12f, 0.16f) : new Color(c, Element == Polarity.Luminous ? Constants.AuraShellAlphaLight : Constants.AuraShellAlpha);
        _shellMat.Emission = dark ? new Color("#3A2E52") : c;
        _shellMat.EmissionEnergyMultiplier = Constants.AuraShellGlow;
        _light.LightColor = c;
        _light.OmniRange = Constants.AuraLightRange;
        _light.LightEnergy = on && !dark ? (Element == Polarity.Luminous ? 2f : 1f) * Constants.AuraLight * (0.6f + 0.4f * LevelOf(Element)) : 0f;   // Shadow gives no light
        if (_motes != null) { _motes.QueueFree(); _motes = null; }
        if (on) { _overflowOnly = false; ShowAura(Element, 1f, peak: Aura == null || Aura.Power != Element, LiveTuning.EmbodiedSwapOverlap); }
        else if (!_overflowOnly) HideAura();
        if (_body != null) _body.SetSurfaceOverrideMaterial(0, on && Is(Polarity.Luminous) ? _lightBodyMat : _bodyMat0);
        LookOld();
    }

    void LookOld()
    {
        bool old = Active && OverlapRemaining > 0f;
        OldAuraShell.Visible = old;
        if (!old)
        {
            if (_oldMotes != null) { _oldMotes.QueueFree(); _oldMotes = null; }
            return;
        }
        var oc = PolarityVisuals.Color(Previous);
        float k = Mathf.Clamp(OverlapRemaining / LiveTuning.EmbodiedSwapOverlap, 0f, 1f);
        _oldShellMat.AlbedoColor = new Color(oc, 0.24f * k + 0.04f);
        _oldShellMat.Emission = oc;
        _oldShellMat.EmissionEnergyMultiplier = Constants.AuraShellGlow;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Remaining <= 0f) return;
        float d = (float)delta;
        if (DebugSettings.InfiniteEmbodied && !Lingering) Remaining = Duration;
        else
        {
            Remaining = Mathf.Max(0f, Remaining - d);
            if (Remaining <= 0f) { OverlapRemaining = 0f; Lingering = false; ApplyLook(); Ended?.Invoke(); return; }
        }
        if (OverlapRemaining > 0f)
        {
            OverlapRemaining = Mathf.Max(0f, OverlapRemaining - d);
            if (OverlapRemaining <= 0f) ApplyLook(); else LookOld();
        }
        if (Lingering)
        {
            var c = PolarityVisuals.Color(Element);
            float lk = Mathf.Clamp(Remaining / LiveTuning.EmbodiedReleaseLinger, 0f, 1f);
            _shellMat.AlbedoColor = new Color(_shellMat.AlbedoColor, Constants.AuraShellAlpha * Mathf.Max(lk, 0.1f));
            _light.LightEnergy = DarkFor(Element) ? 0f : Constants.AuraLight * lk;
            if (_aura != null && IsInstanceValid(_aura)) _aura.Strength = Mathf.Max(0.05f, lk);
        }
        if (Is(Polarity.Thermal) && _owner != null && _owner.IsInsideTree()) ThermalTick(d);
        if (Is(Polarity.Aqua) && _owner != null && _owner.IsInsideTree()) TideTick(d);
    }

    /// <summary>v9 depth pass, Aqua's embodiment "Tide" (was a placeholder; numbers are guesses): a water body.
    /// It moves fast, cannot burn, soaks every foe it brushes past and puts out fire on anything it touches.</summary>
    public bool Fireproof => Is(Polarity.Aqua);
    public int TideSoaks { get; private set; }
    public int TideDoused { get; private set; }
    float _tideT;
    void TideTick(float d)
    {
        if (_owner is Remiris.Player.PlayerController pc && pc.Afflictions.Burning) { pc.Afflictions.Douse(); TideDoused++; }
        _tideT -= d;
        if (_tideT > 0f) return;
        _tideT = Constants.TideTick;
        var center = _owner.GlobalPosition + Vector3.Up * 0.9f;
        foreach (var h in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(h) || !h.IsInsideTree() || h.Body == null || h.Body == _owner) continue;
            if (h.Body.GlobalPosition.DistanceTo(center) > Constants.TideRadius) continue;
            bool burning = h.Has(StatusIds.Burn) || h.Has(StatusIds.Smolder);
            h.Apply(StatusIds.Wet);
            if (burning && !h.Has(StatusIds.Burn)) TideDoused++;
            if (h.Living && !h.IsAlly) TideSoaks++;
        }
    }

    /// <summary>Pyre: embers drop behind you as you move; the aura is itself flammable, so flammable hosts in reach catch
    /// heat every tick and an oiled host flashes (and the flash burns you if you stand close - Oriid: careful near
    /// anything explosive).</summary>
    void ThermalTick(float d)
    {
        var world = _owner.GetParent();
        _trailT -= d;
        var pos = _owner.GlobalPosition;
        if (_trailT <= 0f && pos.DistanceTo(_lastTrail) > 0.4f)
        {
            _trailT = LiveTuning.HeatTrailInterval;
            _lastTrail = pos;
            TrailEmbers++;
            var fx = PolarityFx.Pulse(world, pos + Vector3.Up * 0.05f, LiveTuning.HeatTrailLife);
            fx.AddChild(PolarityFx.Particles(PolarityVisuals.Color(Polarity.Thermal), 14, 0.9f, 0.6f, Vector3.Up * 2f, 0.25f, false, 0f, 0.12f));
            var l = PolarityFx.Light(PolarityVisuals.Status(StatusIds.Burn), 1.2f, 2f); fx.AddChild(l); fx.FadeLight = l;
        }
        _auraT -= d;
        if (_auraT > 0f) return;
        _auraT = LiveTuning.HeatAuraTick;
        var center = pos + Vector3.Up * 0.9f;
        foreach (var h in StatusHost.All.ToArray())
        {
            if (!h.IsInsideTree() || h.Body == null || h.Body == _owner || !h.Profile.Flammable) continue;
            float dist = h.Body.GlobalPosition.DistanceTo(center);
            if (dist > LiveTuning.HeatAuraRadius + 0.4f) continue;
            bool oil = h.Has(StatusIds.Oil);
            h.Apply(StatusIds.HeatWrite);
            AuraHeatWrites++;
            if (oil && !h.Has(StatusIds.Oil))
            {
                OilFlashes++;
                PolarityFx.Burst(world, h.Body.GlobalPosition + Vector3.Up * 0.4f, Polarity.Thermal, false, 1.4f);
                if (dist < 2f) HealthComponent.FindOn(_owner)?.Damage(LiveTuning.OilFlashSelfDamage, h.Body);
            }
        }
    }
}
