using Godot;
using Remiris.Characters;
using Remiris.Shared;

namespace Remiris.Combat;

/// <summary>Combat overhaul (Oriid playtest 12/10) [DRAFT - Claude, PROTOTYPE numbers in Constants]:
///   - every swing carries a damage type and a strike line (MartialStyles.WeaponStep / WeaponHeavy / the style's moves);
///   - the Strike button plays the kit's primary style (fists), slotting between weapon swings; holding it plays the
///     secondary style's art;
///   - a landed hit resolves the body part (HitZones) and scales damage and posture by type, material and part, then the
///     part's effect lands (PartEffects);
///   - the swing aims along <see cref="AimDir"/> when the player's attack magnet found a foe (the model turns to it, the
///     camera stays), so a swing a little off the foe no longer whiffs.</summary>
public partial class StanceCombat
{
    public DamageType CurrentType { get; private set; } = DamageType.Slash;
    public StrikeLine CurrentLine { get; private set; } = StrikeLine.Mid;
    public bool CurrentSpiked { get; private set; }
    /// <summary>The swing under way is a style strike (fists) or art, not the weapon.</summary>
    public bool StrikeSwing { get; private set; }
    public string ArtId { get; private set; } = "";
    public BodyPart LastHitPart { get; private set; } = BodyPart.Torso;
    public DamageType LastHitType { get; private set; } = DamageType.Slash;
    public int StyleStep { get; private set; }
    public int StrikesStarted { get; private set; }
    public int ArtsStarted { get; private set; }
    public readonly System.Collections.Generic.Dictionary<BodyPart, int> PartHits = new();
    /// <summary>The attacker's standing height, for the strike line (the player sets it: the child is shorter).</summary>
    public System.Func<float> AttackerHeight = () => 1.8f;
    /// <summary>Extra damage from the kit's passives (River Step after a dodge or parry). Read per hit.</summary>
    public System.Func<float> StyleDamageMult;
    /// <summary>The swing's aim (flat, unit) when the attack magnet picked a foe; null = the body's forward.</summary>
    public Vector3? AimDir { get; set; }

    float _strikeBase, _strikeReach = 1f, _flurryT;
    float _sinceStrikeEnd = 99f;
    bool _strikeArt;

    float BaseNow => StrikeSwing ? _strikeBase : BaseDamage;
    float ReachNow => StrikeSwing ? _strikeReach : ReachMult;

    Vector3 Fwd()
    {
        if (AimDir is Vector3 a && a.LengthSquared() > 0.5f) return a;
        var f = -_owner.GlobalBasis.Z; f.Y = 0f;
        return f.LengthSquared() < 1e-6f ? Vector3.Forward : f.Normalized();
    }

    /// <summary>Called by StartSwing: a weapon swing unless a strike sets it after.</summary>
    void ResetAttackKind()
    {
        StrikeSwing = false; _strikeArt = false; ArtId = ""; _flurryT = 0f;
        var cls = Weapon?.Class ?? Remiris.Items.WeaponClass.None;
        CurrentType = DamageTypes.Home(cls); CurrentLine = StrikeLine.Mid; CurrentSpiked = DamageTypes.Spiked(Weapon);
    }

    /// <summary>A weapon string step: its type and line (a charged light uses the weapon's heavy type), and the primary
    /// style's bend on the weapon.</summary>
    MoveStep StyleWeaponStep(MoveStep step, int index)
    {
        var cls = Weapon?.Class ?? Remiris.Items.WeaponClass.None;
        bool charged = _swingDmgMult > 1.001f;   // the light's charge multiplier is already in
        (CurrentType, CurrentLine) = charged ? MartialStyles.WeaponHeavy(cls) : MartialStyles.WeaponStep(cls, index, step.Finisher);
        var s = Kit.Primary;
        return step with
        {
            TimeMult = step.TimeMult * s.WeaponTime,
            DmgMult = step.DmgMult * s.WeaponDmg,
            Posture = step.Posture * s.WeaponPosture,
            Lunge = step.Lunge + s.WeaponLunge,
        };
    }

    void StyleMaulKind(bool heavy)
    {
        var cls = Weapon?.Class ?? Remiris.Items.WeaponClass.Blunt;
        if (heavy) (CurrentType, CurrentLine) = MartialStyles.WeaponHeavy(cls);
        else (CurrentType, CurrentLine) = (DamageTypes.Home(cls), StrikeLine.Mid);
    }

    // ---------------------------------------------------------------- the Strike button
    float _strikeHeld = -1f;
    public bool StrikeCharging => _strikeHeld >= 0f;
    public float StrikeHeldFor => Mathf.Max(0f, _strikeHeld);

    /// <summary>The Strike button, every physics frame. Tap = the primary style's next fist strike (on release); hold past
    /// Constants.StyleArtHold, then release = the secondary style's art.</summary>
    public bool StrikeInput(bool held, float d)
    {
        if (held) { _strikeHeld = _strikeHeld < 0f ? 0f : _strikeHeld + d; return false; }
        if (_strikeHeld < 0f) return false;
        bool art = _strikeHeld >= Constants.StyleArtHold;
        _strikeHeld = -1f;
        return art ? TryArt() : TryStrike();
    }

    bool CanStartNow(out bool fromRecover)
    {
        fromRecover = Phase == CombatPhase.Recover && InCancelWindow;
        if (MaulCharging || LightCharging || SwitchLock > 0f) return false;
        return Phase == CombatPhase.Idle || fromRecover;
    }

    public bool TryStrike()
    {
        if (!CanStartNow(out bool fromRecover)) return false;
        var s = Kit.Primary;
        bool cont = (StrikeSwing && Phase != CombatPhase.Idle) || fromRecover || _sinceStrikeEnd <= ComboWindow || _sinceSwingEnd <= ComboWindow;   // a finished strike no longer holds the string open forever
        int next = cont ? StyleStep + 1 : 0;
        if (next >= s.Fists.Length || (cont && StyleStep < s.Fists.Length && s.Fists[StyleStep].Step.Finisher && StrikeSwing)) next = 0;
        if (fromRecover) RecoverCancels++;
        BeginStrike(s, s.Fists[next], false);
        StyleStep = next; StrikesStarted++;
        return true;
    }

    public bool TryArt()
    {
        if (!CanStartNow(out bool fromRecover)) return false;
        var s = Kit.Secondary;
        if (fromRecover) RecoverCancels++;
        BeginStrike(s, s.Art, true);
        ArtsStarted++;
        Say($"{s.ArtName}!");
        return true;
    }

    void BeginStrike(MartialStyle s, StyleMove m, bool art)
    {
        StartSwing();
        StrikeSwing = true; _strikeArt = art; ArtId = art ? s.Id : "";
        var step = m.Step;
        CurrentStep = step; LastStepName = step.Name;
        CurrentType = m.Type; CurrentLine = m.Line;
        CurrentSpiked = false;   // studded wraps come later as a hand item
        _strikeBase = s.FistDamage * (Weapon != null ? 1.1f : 1f);   // a hand that holds a weapon strikes with the pommel or a kick: a little harder
        _strikeReach = Constants.StyleFistReach * step.ReachMult;
        _swingDmgMult = step.DmgMult;
        _arcDeg = step.ArcDeg; _reachExtra = 1f;
        _stepPosture = step.Posture; _stepPush = step.Push;
        _swingTotal = Constants.StyleStrikeTime * step.TimeMult; LastSwingDuration = _swingTotal;
        _phaseLen = _swingTotal * StanceProfiles.WindupFraction;
        _lungeLeft = step.Lunge; _lungeRate = step.Lunge / Mathf.Max(0.05f, _swingTotal * StanceProfiles.ActiveFraction);
        LastLungeDistance = 0f;
        BeginStepIn(step.Lunge);   // fightfeel 12/16: a strike steps in too
        if (step.Finisher) FinishersStarted++;
    }

    /// <summary>Per frame: the strike-string timer, and the flurry's repeated contacts (each jab can land on its own).</summary>
    void StyleTick(float d)
    {
        if (Phase == CombatPhase.Idle) { if (_sinceStrikeEnd < 99f) _sinceStrikeEnd += d; }
        if (StrikeSwing && Phase == CombatPhase.Recover && _phaseTime <= d * 1.5f) _sinceStrikeEnd = 0f;
        if (_strikeArt && ArtId == MartialStyles.Lantern.Id && Phase == CombatPhase.Active)
        {
            _flurryT += d;
            if (_flurryT >= _phaseLen / Constants.FlurryHits) { _flurryT = 0f; _hitThisSwing.Clear(); }
        }
    }

    // ---------------------------------------------------------------- landing on a part
    /// <summary>Damage and posture scale for a landed hit on <paramref name="n"/>, and the part it met.</summary>
    (float dmg, float posture) PartScale(Node n)
    {
        LastHitType = CurrentType;
        if (n is not Node3D body || _owner == null) { LastHitPart = BodyPart.Torso; return (1f, 1f); }
        var (part, _) = HitZones.Resolve(body, _owner.GlobalPosition, AttackerHeight(), CurrentLine);
        LastHitPart = part;
        PartHits[part] = PartHits.TryGetValue(part, out var c) ? c + 1 : 1;
        var mat = Remiris.World.StatusHost.FindOn(n)?.Material ?? MaterialKind.Sludge;
        // training dummies show the weapon's own number: their straw and timber take no material bonus
        float vs = n is Remiris.World.TrainingDummy ? 1f : DamageTypes.VsMaterial(CurrentType, mat, CurrentSpiked);
        float dmg = DamageTypes.PartDamage(part, CurrentType) * vs;
        float post = DamageTypes.PartPosture(part) * DamageTypes.TypePosture(CurrentType, CurrentSpiked);
        // the kit's passives
        var prim = Kit.Primary;
        if (prim.Id == MartialStyles.Lantern.Id && part == BodyPart.Head && CurrentType == DamageType.Jab) dmg *= Constants.LanternHeadJabMult;
        if (prim.Id == MartialStyles.Stone.Id) post *= Constants.StonePostureMult;
        dmg *= StyleDamageMult?.Invoke() ?? 1f;
        return (dmg, post);
    }

    /// <summary>The part's effect on the foe, after the damage landed.</summary>
    void PartLanded(Node n, bool heavy)
    {
        Remiris.AI.PartEffects.Land(n, LastHitPart, CurrentType, heavy || CurrentStep.Finisher, _owner, ArtId);
    }
}
