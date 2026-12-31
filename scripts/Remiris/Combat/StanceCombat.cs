using System;
using System.Collections.Generic;
using Godot;
using Remiris.Characters;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.World;

namespace Remiris.Combat;

/// <summary>
/// Phase machine Idle → Windup → Active → Recover (IMPLEMENTATION.md). Timer-driven for now: the docs say hit
/// timing should later come from AnimationPlayer method tracks (hit_window / windup_end / recover_end) — there are
/// no animations yet, so the C# timer runs, with the 2.5s watchdog kept (GODOT_TRANSFER.md).
/// Hits a HealthComponent only inside the Active window (ALPHA_SPRINT W1D3-03).
/// </summary>
public partial class StanceCombat : Node
{
    [Export] public float BaseDamage = Constants.BaseWeaponDamage;
    [Export] public string WeaponName = "Street Cleaver (Slash)";
    /// <summary>Equipped weapon modifiers (BUILD_CONTEXT §7: "StanceCombat reads equipped weapon stats"). PROTOTYPE values live in ItemDatabase.</summary>
    public float SwingTimeMult { get; private set; } = 1f;
    public float ReachMult { get; private set; } = 1f;
    public Remiris.Items.ItemDefinition Weapon { get; private set; }
    public bool Unarmed => Weapon == null;

    /// <summary>Read the equipped weapon's stats. null = unarmed (PROTOTYPE: 5 dmg, short reach).</summary>
    public void ApplyWeapon(Remiris.Items.ItemDefinition w)
    {
        if (w != Weapon) { CancelMaulCharge(); _maulBuffered = false; _lastMaulWasLight = false; _sinceMaulStrike = 99f; }
        Weapon = w;
        if (w == null) { BaseDamage = Constants.UnarmedDamage; SwingTimeMult = 0.8f; ReachMult = 0.6f; WeaponName = "Unarmed"; return; }
        BaseDamage = w.Damage * Remiris.Systems.Smith.DamageMult(w.Id); SwingTimeMult = w.SwingTimeMult * (1f - SmithHooks.Of(w, "swing")); ReachMult = w.ReachMult;   // the smith's grade (Oriid card 12/03); smith work: a lighter balance
        WeaponName = $"{w.Name} ({w.Class})";
    }

    // ---------- v5.7 (Oriid, canon): grips ----------
    /// <summary>Loose = one-handed (each hand's trigger = light only), Tight = two-handed (LT light combo, RT heavy).</summary>
    public Grip Grip { get; private set; } = Grip.Loose;
    /// <summary>Both hands hold a weapon (Loose dual wield).</summary>
    public bool DualWield { get; private set; }
    /// <summary>Current weapon efficiency (grip table x skill factor): x damage, below 1 also a slower swing.</summary>
    /// <summary>v5.7: lamps this weapon broke.</summary>
    public int LampHits { get; private set; }
    public float Efficiency => WeaponEfficiency.For(Weapon, Grip, DualWield);
    public void SetGrip(Grip g, bool dual)
    {
        if (g == Grip && dual == DualWield) return;
        if (g != Grip) { CancelMaulCharge(); _maulBuffered = false; _lastMaulWasLight = false; _sinceMaulStrike = 99f; }
        Grip = g; DualWield = dual && g == Grip.Loose;
    }
    public string GripLabel => GripNames.Describe(Grip, DualWield);

    /// <summary>v5.7 (Oriid, canon): Offense / Defense, toggled by holding LB / Left Ctrl in combat. Persists.</summary>
    public Guard Guard { get; private set; } = Guard.Offense;
    public StanceProfile Profile => StanceProfiles.Get(Guard);
    public int GuardToggles { get; private set; }
    public CombatPhase Phase { get; private set; } = CombatPhase.Idle;
    public float SwitchLock { get; private set; }
    public int HitsLanded { get; private set; }
    public int Whiffs { get; private set; }
    public int SwingsStarted { get; private set; }
    public string LastResult { get; private set; } = "";
    public float LastSwingDuration { get; private set; }
    public float LastHitImpulse { get; private set; }

    public event Action<string> OnMessage;
    public event Action<Node, float> OnHit;
    /// <summary>(target, damage, hit point, swing direction) for feedback.</summary>
    public event Action<Node, float, Vector3, Vector3> OnHitDetail;
    public event Action OnSwing;
    /// <summary>12/31: a power went into the blade in place of a cast (up close, in a string, that is what the power's button does).</summary>
    public event Action<Polarity> OnWeave;
    public void HearWeaves(Node who, Action<Polarity> heard) { OnWeave += heard; who.TreeExiting += () => OnWeave -= heard; }
    /// <summary>12/29 perks (Systems/Builds binds these): a share per target on each weapon hit, targets with no front, and
    /// every weapon hit landed (after the hit's own effects).</summary>
    public static System.Func<StanceCombat, Node, float> TargetMult;
    public static System.Func<StanceCombat, Node, bool> NoFront;
    public static event Action<StanceCombat, Node, float> Landed;
    public Node3D Wielder => _owner;
    /// <summary>The swing under way ends its string, or is a two-handed heavy.</summary>
    public bool IsFinishing => CurrentStep.Finisher || CurrentMaulSwing == MaulSwing.Heavy;

    CharacterBody3D _owner;
    Node3D _weaponPivot;
    float _phaseTime, _phaseLen, _swingTotal, _watchdog;
    StanceProfile _swingProfile;
    readonly HashSet<ulong> _hitThisSwing = new();
    SphereShape3D _hitShape = new();

    public void Setup(CharacterBody3D owner, StaminaComponent stamina, Node3D weaponPivot)
    {
        _owner = owner; _weaponPivot = weaponPivot;
        _ = stamina;   // the pool stays on the player; swings do not spend it
    }

    /// <summary>Extra outgoing damage multiplier (Kinetic Embodied weapon bonus). Read per hit.</summary>
    public System.Func<float> ExtraDamageMult;
    /// <summary>Impulse each hit gives a rigid body along the swing (Kinetic Embodied knockback). Read per hit.</summary>
    public System.Func<float> HitImpulse;

    /// <summary>Switch guard (Offense / Defense). Not mid-swing.</summary>
    public bool SetGuard(Guard g)
    {
        if (g == Guard) return false;
        if (Phase == CombatPhase.Windup || Phase == CombatPhase.Active) return false;
        Guard = g; GuardToggles++;
        SwitchLock = Constants.StanceSwitchTime;
        Say(g == Guard.Defense ? $"{GripNames.Of(Guard.Defense)}: less damage taken, slower attacks, quicker back / side steps (hold RB / Ctrl again to go back)"
                               : $"{GripNames.Of(Guard.Offense)}");
        return true;
    }
    public bool ToggleGuard() => SetGuard(Guard == Guard.Offense ? Guard.Defense : Guard.Offense);

    /// <summary>v5.7 feel pass: swings started from the recovery cancel window / from the input buffer.</summary>
    public int RecoverCancels { get; private set; }
    public int ChordCancels { get; private set; }
    public int BufferedSwings { get; private set; }
    float _bufferT;
    bool InCancelWindow => Phase == CombatPhase.Recover && _phaseTime >= _phaseLen * (1f - StanceProfiles.RecoverCancelFraction);

    /// <summary>fightfeel 12/16: presses kept from the blade or early recovery for the next step.</summary>
    public int KeptPresses { get; private set; }
    static float InputBufferNow => Remiris.Core.CombatAssists.Buffer(LiveTuning.Get("combat.input_buffer", Constants.CombatInputBuffer));
    /// <summary>How far ahead of the cancel window a press is kept (scales with Settings > Input buffer).</summary>
    static float PressKeep => LiveTuning.Get("combat.press_keep", Constants.SwingPressBuffer) * InputBufferNow / Constants.CombatInputBuffer;

    /// <summary>fightfeel 12/16: a dodge ends the swing under way (the slide never carries a live blade). The string stays
    /// open, so the next press after the slide continues it.</summary>
    public bool DropSwingForDodge()
    {
        if (Phase == CombatPhase.Idle) return false;
        if (Phase == CombatPhase.Active && _hitThisSwing.Count == 0) { Whiffs++; LastResult = "Whiff"; }
        CurrentMaulSwing = MaulSwing.None; _bufferT = 0f; _maulBuffered = false; _pendingWeave = null; _lungeLeft = 0f; _stepInLeft = 0f;
        Enter(CombatPhase.Idle, 0f);
        _sinceSwingEnd = 0f;
        DodgeDrops++;
        return true;
    }
    public int DodgeDrops { get; private set; }

    public bool TryAttack()
    {
        if (Grip == Grip.Tight) return MaulLight();
        if (Phase == CombatPhase.Recover && SwitchLock <= 0f)
        {
            if (InCancelWindow) { RecoverCancels++; return StartLooseSwing(); }
            // pressed early: keep it until the cancel window opens (fightfeel 12/16: from the blade's first frame on, was the last 0.15 s only)
            float untilWindow = _phaseLen * (1f - StanceProfiles.RecoverCancelFraction) - _phaseTime;
            if (_repeatCall) { if (untilWindow <= InputBufferNow) { _bufferT = InputBufferNow; return false; } }   // a held trigger keeps its own beat
            else if (untilWindow <= PressKeep) { _bufferT = untilWindow + InputBufferNow; KeptPresses++; return false; }
        }
        else if (Phase == CombatPhase.Active && SwitchLock <= 0f && CurrentMaulSwing == MaulSwing.None && !_repeatCall)
        {   // fightfeel 12/16: a press while the blade is out is the next step, not a lost press
            float recover = _recoverOverride >= 0f ? _recoverOverride : _swingTotal * StanceProfiles.RecoverFraction;
            float untilWindow = (_phaseLen - _phaseTime) + HitStop.Left + recover * (1f - StanceProfiles.RecoverCancelFraction);
            if (untilWindow <= PressKeep) { _bufferT = untilWindow + InputBufferNow; KeptPresses++; return false; }
        }
        if (Phase != CombatPhase.Idle || SwitchLock > 0f) return false;
        return StartLooseSwing();
    }

    /// <summary>S2. A two-hand chord during the opening of a windup cancels the swing and refunds its stamina. Active is not cancelled.</summary>
    public float PhaseLength => _phaseLen;
    public float PhaseFraction => _phaseLen <= 0.0001f ? 0f : _phaseTime / _phaseLen;

    /// <summary>S6b. Parry, block, or dodge in the first half of a windup drops the swing. The stamina stays spent.</summary>
    public bool TryCancelWindupForDefence()
    {
        if (Phase != CombatPhase.Windup) return false;
        if (PhaseFraction > LiveTuning.Get("combat.windup_cancel_frac", Constants.WindupCancelFrac)) return false;
        Enter(CombatPhase.Idle, 0f);
        DefenceCancels++;
        return true;
    }

    public int DefenceCancels { get; private set; }

    public bool TryCancelWindupForChord()
    {
        if (Phase != CombatPhase.Windup) return false;
        float window = LiveTuning.Get("twohand.chord_window", Constants.TwoHandChordWindow);
        if (_phaseTime > window) return false;
        Enter(CombatPhase.Idle, 0f);
        ChordCancels++;
        Say("Swing cancelled");
        return true;
    }

    bool StartSwing()
    {
        _bufferT = 0f;
        var p = Profile;
        _swingProfile = p;
        CurrentStep = default; CurrentWeave = null; _stepPosture = 0f; _stepPush = 0f; _lungeLeft = 0f;
        CurrentMaulSwing = MaulSwing.None; _swingDmgMult = _pendingLightMult; _pendingLightMult = 1f; _recoverOverride = -1f; _activeOverride = -1f; _arcDeg = 0f; _poseDir = 1f; _reachExtra = 1f;
        _swingTotal = p.SwingDuration * SwingTimeMult * WeaponEfficiency.TimeMult(Efficiency);
        LastSwingDuration = _swingTotal;
        _watchdog = 0f;
        _hitThisSwing.Clear();
        ResetAttackKind();   // combat overhaul: a weapon swing unless a strike sets it after
        SwingsStarted++;
        FeelTrace.Motion("swing");
        OnSwing?.Invoke();
        Enter(CombatPhase.Windup, _swingTotal * StanceProfiles.WindupFraction);
        return true;
    }

    void Enter(CombatPhase ph, float len) { Phase = ph; _phaseTime = 0f; _phaseLen = len; }

    public void Tick(float d)
    {
        if (SwitchLock > 0f) SwitchLock = Mathf.Max(0f, SwitchLock - d);
        if (_sinceMaulStrike < 99f) _sinceMaulStrike += d;
        if (MaulCharging) { MaulCharge = Mathf.Min(1f, MaulCharge + d / LiveTuning.PolarityChargeTime); PoseWeapon(0f, false); return; }
        if (LightCharging)
        {   // fightfeel 12/16: the press itself starts the wind-up (the blade draws back at once), so a tap's hold is not dead time
            LightCharge = Mathf.Min(1f, LightCharge + d / LiveTuning.PolarityChargeTime); _lightHeldT += d;
            float est = Profile.SwingDuration * SwingTimeMult * WeaponEfficiency.TimeMult(Efficiency) * StanceProfiles.WindupFraction;
            float drawn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp(Mathf.Min(_lightHeldT, TapCredit) / Mathf.Max(0.02f, est), 0f, 1f));
            PoseWeapon(-Mathf.Max(0.3f * LightCharge, drawn), true);
            return;
        }
        if (_bufferT > 0f)
        {
            _bufferT -= d;
            if ((InCancelWindow || Phase == CombatPhase.Idle) && SwitchLock <= 0f) { if (StartLooseSwing()) { BufferedSwings++; if (Phase == CombatPhase.Windup) RecoverCancels++; } _bufferT = 0f; }
        }
        if (_pendingWeave != null && SwitchLock <= 0f && (Phase == CombatPhase.Idle || InCancelWindow))
        {
            if (Phase == CombatPhase.Recover) RecoverCancels++;
            if (!StartLooseSwing()) _pendingWeave = null;
        }
        StyleTick(d);
        if (Phase == CombatPhase.Idle) { if (_sinceSwingEnd < 99f) _sinceSwingEnd += d; PoseWeapon(0f, false); return; }

        if (!(Phase == CombatPhase.Active && HitStop.Left > 0f)) _phaseTime += d;   // v9 feel pass: the blade holds on contact for the hit-stop
        else ContactHolds++;
        _watchdog += d;
        if (_watchdog > Constants.SwingWatchdog) { GD.PushWarning("StanceCombat watchdog reset"); Enter(CombatPhase.Idle, 0f); return; }

        float t = _phaseLen > 0f ? Mathf.Clamp(_phaseTime / _phaseLen, 0f, 1f) : 1f;
        switch (Phase)
        {
            case CombatPhase.Windup:
                StepInTick(d);
                PoseWeapon(-Mathf.SmoothStep(0f, 1f, t), true);   // v5.7: eased wind-up (was linear)
                if (_phaseTime >= _phaseLen) { Enter(CombatPhase.Active, _activeOverride > 0f ? _activeOverride : _swingTotal * StanceProfiles.ActiveFraction); WeaveOnWorld(); }
                break;
            case CombatPhase.Active:
                PoseWeapon(-1f + 2f * t, true);
                StepInTick(d);
                LungeTick(d);
                DoHitQuery();
                if (_phaseTime >= _phaseLen)
                {
                    if (_hitThisSwing.Count == 0) { Whiffs++; LastResult = "Whiff"; }
                    if (CurrentMaulSwing != MaulSwing.None) { _sinceMaulStrike = 0f; _lastMaulWasLight = CurrentMaulSwing == MaulSwing.Light; }   // the combo window starts at the strike's end
                    Enter(CombatPhase.Recover, _recoverOverride >= 0f ? _recoverOverride : _swingTotal * StanceProfiles.RecoverFraction);
                    LastRecoverLength = _phaseLen;
                }
                break;
            case CombatPhase.Recover:
                PoseWeapon(1f - Mathf.SmoothStep(0f, 1f, t), true);   // v5.7: eased recovery blend (was linear)
                if (_phaseTime >= _phaseLen)
                {
                    if (CurrentMaulSwing != MaulSwing.None) { LastMaulRecoverMeasured = _phaseTime; CurrentMaulSwing = MaulSwing.None; }
                    Enter(CombatPhase.Idle, 0f);
                    _sinceSwingEnd = 0f;
                    if (_maulBuffered) { _maulBuffered = false; MaulBufferedSwings++; StartMaulLight(); }
                }
                break;
        }
    }

    void DoHitQuery()
    {
        var fwd = Fwd();
        float reach = _swingProfile.Reach * ReachNow * _reachExtra;
        _hitShape.Radius = reach * 0.5f;
        var center = _owner.GlobalPosition + Vector3.Up * 1.1f + fwd * (reach * 0.6f);
        if (_arcDeg > 0f) { _hitShape.Radius = reach; center = _owner.GlobalPosition + Vector3.Up * 1.1f; }   // maul: a ring of `reach` around you, filtered by the arc
        using var q = new PhysicsShapeQueryParameters3D
        {
            Shape = _hitShape,
            Transform = new Transform3D(Basis.Identity, center),
            Exclude = new Godot.Collections.Array<Rid> { _owner.GetRid() },
        };
        foreach (var hit in _owner.GetWorld3D().DirectSpaceState.IntersectShape(q, 64))   // overhaul: 16 filled up with city props and dropped the foe
        {
            if (hit["collider"].AsGodotObject() is not Node n) continue;
            if (_swingDmgMult > 0f && Remiris.AI.BreakableLamp.HitCollider(n, _owner.GetTree(), "weapon")) { LampHits++; continue; }   // v5.7: weapons break lamps
            if (BreakPiece.Offer(n, BreakRules.FromMelee(CurrentMaulSwing, _swingDmgMult), center, fwd)) continue;
            var hp = HealthComponent.FindOn(n);
            if (hp == null && _swingDmgMult > 0f && !_hitThisSwing.Contains(n.GetInstanceId())
                && Remiris.World.ElementWorld.Strike(n, BaseNow * _swingProfile.DamageMult * _swingDmgMult * Efficiency, CurrentStep.Finisher || CurrentMaulSwing == MaulSwing.Heavy, _owner))
            { _hitThisSwing.Add(n.GetInstanceId()); WorldStrikes++; continue; }   // v9: weapons break the element sandbox's breakables
            if (hp == null || hp.IsDead) continue;
            if (_arcDeg > 0f && n is Node3D a3)
            {
                var to = a3.GlobalPosition - _owner.GlobalPosition; to.Y = 0f;
                if (to.Length() > 0.3f && Mathf.RadToDeg(fwd.AngleTo(to.Normalized())) > _arcDeg * 0.5f) continue;   // outside the swing's arc
            }
            if (!_hitThisSwing.Add(n.GetInstanceId())) continue;
            if (n is Node3D body)
            {
                var chest = _owner.GlobalPosition + Vector3.Up * 1.1f;
                var theirs = body.GlobalPosition + Vector3.Up * 1.1f;
                if (!MeleeStrike.Clear(_owner, chest, theirs, body)) continue;
            }
            if (_swingDmgMult <= 0f)
            {   // v5.7 maul heavy under 15% charge: the swing connects but deals 0
                MaulZeroHits++; LastMaulHitDamage = 0f;
                LastResult = $"Hit {n.Name} for 0 (charge under {Constants.MaulHeavyMinCharge:P0})"; Say(LastResult);
                continue;
            }
            bool back = IsBackstab(n);
            var (partDmg, partPost) = PartScale(n);   // combat overhaul: body part x damage type x material
            float broken = Remiris.AI.EnemyAI.BrokenDamageMult(n, CurrentStep.Finisher || CurrentMaulSwing == MaulSwing.Heavy);
            float dmg = BaseNow * partDmg * _swingProfile.DamageMult * _swingDmgMult * Efficiency * (ExtraDamageMult?.Invoke() ?? 1f) * (back ? WeaponMovesets.BackstabMult : 1f) * broken
                * (CurrentWeave == Polarity.Thermal ? (Remiris.World.StatusHost.FindOn(n)?.FireDamageScale ?? 1f) : 1f)   // a Flame arc does half on a wet or steaming foe (elements thread)
                * (TargetMult?.Invoke(this, n) ?? 1f)   // 12/29 perks
                * SmithMult(n)   // smith works: wet_bonus, finisher
                * Remiris.AI.EnemyAI.FodderDamageMult(n, _owner);   // v10 RAM-12: fodder drops in a few hits, elites duel
            var (ambushed, ambush) = Remiris.AI.EnemyAI.Ambush(n, _owner, dmg, hp);   // 12/29: a blow on a foe that has not seen you
            dmg = ambush;
            if (CurrentMaulSwing != MaulSwing.None) LastMaulHitDamage = dmg;
            float applied = hp.Damage(dmg, _owner);
            LastHitBackstab = back; if (back) Backstabs++;
            LastHitWasFinisher = CurrentStep.Finisher || CurrentMaulSwing == MaulSwing.Heavy;
            if (CurrentStep.Finisher) { FinishersLanded++; if (_owner is Remiris.Player.PlayerController) { Remiris.Audio.MusicLayers.Cue("finisher"); Remiris.Systems.Achievements.Note("finisher_landed"); } }   // v9 audio: downbeat slam; 12/04 fight record (RunStats)
            if (broken > 1f) BrokenHits++;
            LastHitPosture = SwingPosture() * partPost * (back ? WeaponMovesets.BackstabMult : 1f) * (StrikeSwing ? 1f : 1f + SmithHooks.Of(Weapon, "posture"));
            if (ambushed != null) LastHitPosture += ambushed.AmbushLanded(_owner);
            float poison = SmithHooks.Of(Weapon, "poison_on_hit");
            if (poison > 0f && !hp.IsDead && GD.Randf() < poison && SmithHooks.Poison(n, _owner)) SmithPoisons++;
            Remiris.AI.EnemyAI.TakePosture(n, LastHitPosture, _owner, LastHitWasFinisher, fwd * _stepPush);
            if (!hp.IsDead) PartLanded(n, CurrentMaulSwing == MaulSwing.Heavy || LastLightMult > 1.001f && !StrikeSwing);
            if (CurrentWeave is Polarity woven)
            {
                WeaveHits++; float heal = WeaveArts.Apply(woven, n, _owner); if (heal > 0f) WeaveHeal?.Invoke(heal);
                if (woven == Polarity.Thermal && SmithHooks.Of(Weapon, "pyre_long") is var pl && pl > 0f && Remiris.World.StatusHost.FindOn(n) is { } sh
                    && sh.Active.TryGetValue(Remiris.World.StatusIds.Burn, out var burn) && !burn.Permanent) burn.Remaining *= 1f + pl;   // smith work: the burn lasts longer
                if (_owner is Remiris.Player.PlayerController)   // v9 round 5: achievement.weave.<power>, achievement.finisher_weave
                {
                    Remiris.Systems.Achievements.Note("weave." + Elements.Table[woven].DisplayName.ToLowerInvariant());
                    if (CurrentStep.Finisher || hp.IsDead) Remiris.Systems.Achievements.Note("finisher_weave");
                }
            }
            LastHitImpulse = HitImpulse?.Invoke() ?? 3f;
            if (n is RigidBody3D rb) { rb.Sleeping = false; rb.ApplyCentralImpulse((fwd + Vector3.Up * 0.15f).Normalized() * LastHitImpulse); }
            HitsLanded++;
            LastResult = $"Hit {n.Name} for {applied:0} ({DamageTypes.Name(CurrentType)}, {DamageTypes.Name(LastHitPart)})";
            Say(LastResult);
            OnHit?.Invoke(n, applied);
            var tgt = n is Node3D n3 ? n3.GlobalPosition + Vector3.Up * 1.1f : center;
            OnHitDetail?.Invoke(n, applied, tgt - fwd * 0.3f, fwd);
            Landed?.Invoke(this, n, applied);
        }
    }

    public int SmithPoisons { get; private set; }
    public float DebugSmithMult(Node n) => SmithMult(n);
    float SmithMult(Node n)
    {
        if (Weapon == null) return 1f;
        float m = 1f;
        if (CurrentStep.Finisher) m *= 1f + SmithHooks.Of(Weapon, "finisher");
        if (Remiris.World.StatusHost.FindOn(n)?.Has(Remiris.World.StatusIds.Wet) == true) m *= 1f + SmithHooks.Of(Weapon, "wet_bonus");
        return m;
    }

    void PoseWeapon(float arc, bool swinging)
    {
        if (_weaponPivot == null) return;
        // arc -1..1 sweeps the placeholder blade from right to left in front of the body.
        if (MaulCharging) { float k = Mathf.Clamp(MaulCharge, 0f, 1f); _weaponPivot.Rotation = new Vector3(0.6f + 0.9f * k, (DominantRight() ? 1f : -1f) * (0.8f + 0.6f * k), 0f); return; }   // maul raised back on the dominant side
        float w = CurrentMaulSwing == MaulSwing.Heavy ? 1.7f : 1.3f;
        _weaponPivot.Rotation = swinging ? new Vector3(-0.3f, -arc * _poseDir * w, 0f) : new Vector3(0.6f, 0f, 0f);
    }

    // ---------- v5.7 (Oriid's answers): Iron Maul moveset ----------
    public enum MaulSwing { None, Light, Heavy }
    public MaulSwing CurrentMaulSwing { get; private set; }
    /// <summary>The dominant hand (= the primary hand setting): true = right-handed. Set by the player.</summary>
    public Func<bool> DominantRight = () => true;
    public int MaulComboStep { get; private set; }          // 0 = opening swing from the dominant side, 1 = the return swing
    public float LastMaulDir { get; private set; }          // +1 = right-to-left, -1 = left-to-right
    public string LastMaulDirection => LastMaulDir > 0f ? "right-to-left" : "left-to-right";
    public int MaulLightSwings { get; private set; }
    public int MaulHeavySwings { get; private set; }
    public int MaulComboFollowUps { get; private set; }
    public int MaulComboResets { get; private set; }
    public int MaulBufferedSwings { get; private set; }
    public int MaulZeroHits { get; private set; }
    public bool MaulCharging { get; private set; }
    public float MaulCharge { get; private set; }
    public float LastHeavyCharge { get; private set; }
    public float LastHeavyMult { get; private set; }
    public float LastMaulHitDamage { get; private set; }
    public float LastMaulArcDeg => _arcDeg;
    public float LastMaulReach { get; private set; }
    public float LastMaulWindup { get; private set; }
    public float LastRecoverLength { get; private set; }
    public float LastMaulRecoverMeasured { get; private set; }
    public float SinceMaulStrike => _sinceMaulStrike;
    float _swingDmgMult = 1f, _recoverOverride = -1f, _activeOverride = -1f, _arcDeg, _poseDir = 1f, _reachExtra = 1f, _sinceMaulStrike = 99f;
    bool _maulBuffered, _lastMaulWasLight;

    /// <summary>Heavy damage multiplier for a charge fraction: 0 under MaulHeavyMinCharge, then linear from
    /// MaulHeavyMultAtMin (at the threshold) to MaulHeavyMultAtFull (full charge).</summary>
    public static float HeavyMultFor(float charge)
    {
        charge = Mathf.Clamp(charge, 0f, 1f);
        if (charge < Constants.MaulHeavyMinCharge) return 0f;
        float t = (charge - Constants.MaulHeavyMinCharge) / (1f - Constants.MaulHeavyMinCharge);
        return Mathf.Lerp(Constants.MaulHeavyMultAtMin, Constants.MaulHeavyMultAtFull, t);
    }

    /// <summary>LMB / LT with the maul: a light swing. Within MaulComboWindow of the last light strike the next swing comes
    /// from the other side; a click during the 0.75 s recovery is held and swings the moment recovery ends.</summary>
    public bool MaulLight()
    {
        if (MaulCharging || SwitchLock > 0f) return false;
        if (Phase == CombatPhase.Recover && CurrentMaulSwing == MaulSwing.Light) { _maulBuffered = true; return false; }
        if (Phase != CombatPhase.Idle) return false;
        return StartMaulLight();
    }

    bool StartMaulLight()
    {
        _maulBuffered = false;
        float pend = _pendingLightMult;
        bool follow = _lastMaulWasLight && _sinceMaulStrike <= Constants.MaulComboWindow;
        int step = follow ? 1 - MaulComboStep : 0;
        if (!StartSwing()) return false;
        if (follow) MaulComboFollowUps++; else if (_sinceMaulStrike < 99f) MaulComboResets++;
        MaulComboStep = step;
        bool right = DominantRight();
        LastMaulDir = (step == 0) == right ? 1f : -1f;   // right-handed: swing 1 right-to-left, swing 2 left-to-right; left-handed mirrored
        _poseDir = LastMaulDir;
        CurrentMaulSwing = MaulSwing.Light;
        StyleMaulKind(false);
        _swingDmgMult = Constants.MaulLightDamageMult * pend;
        _recoverOverride = Constants.MaulLightRecover; _activeOverride = -1f;
        _arcDeg = Constants.MaulLightArcDeg; _reachExtra = 1f;
        LastMaulReach = _swingProfile.Reach * ReachMult;
        LastMaulWindup = _phaseLen;
        MaulLightSwings++;
        return true;
    }

    /// <summary>RMB / RT with the maul, every frame: held = charge (PolarityChargeTime to full), release = the wide heavy swing.</summary>
    public bool MaulHeavyInput(bool held)
    {
        if (held)
        {
            if (!MaulCharging && Phase == CombatPhase.Idle && SwitchLock <= 0f) { MaulCharging = true; MaulCharge = 0f; _maulBuffered = false; }
            return false;
        }
        if (!MaulCharging) return false;
        MaulCharging = false;
        float c = MaulCharge; MaulCharge = 0f;
        if (!StartSwing()) return false;
        CurrentMaulSwing = MaulSwing.Heavy;
        StyleMaulKind(true);
        LastHeavyCharge = c; LastHeavyMult = HeavyMultFor(c);
        _swingDmgMult = LastHeavyMult;
        _phaseLen = Mathf.Lerp(Constants.MaulHeavyWindupMin, Constants.MaulHeavyWindupMax, c);
        _activeOverride = Constants.MaulHeavyActive;
        _recoverOverride = Mathf.Lerp(Constants.MaulHeavyRecoverMin, Constants.MaulHeavyRecoverMax, c);
        _swingTotal = _phaseLen + _activeOverride + _recoverOverride; LastSwingDuration = _swingTotal;
        _arcDeg = Constants.MaulHeavyArcDeg; _reachExtra = Constants.MaulHeavyReachMult;
        LastMaulReach = _swingProfile.Reach * ReachMult * _reachExtra;
        LastMaulWindup = _phaseLen;
        _poseDir = DominantRight() ? 1f : -1f;
        LastMaulDir = _poseDir;
        _lastMaulWasLight = false;
        MaulHeavySwings++;
        Say(c < Constants.MaulHeavyMinCharge ? $"Heavy swing (charge {c:P0}: under {Constants.MaulHeavyMinCharge:P0}, no damage)" : $"Heavy swing (charge {c:P0}, x{LastHeavyMult:0.00})");
        return true;
    }

    public void CancelMaulCharge() { MaulCharging = false; MaulCharge = 0f; LightCharging = false; LightCharge = 0f; }
    /// <summary>The trigger was taken by another chord. Do not release it into a swing.</summary>
    public void DropTrigger() { _lightWasHeld = false; CancelMaulCharge(); }

    // ---------- v5.7 (Oriid): chargeable light (Loose triggers, Tight LT) ----------
    float _pendingLightMult = 1f;
    public bool LightCharging { get; private set; }
    public float LightCharge { get; private set; }
    public float LastLightCharge { get; private set; }
    public float LastLightMult { get; private set; } = 1f;
    public int ChargedLights { get; private set; }
    /// <summary>Light multiplier for a charge: x1.0 under LightChargeMin (a tap), then linear to LightChargeMaxMult.</summary>
    public static float LightMultFor(float c)
    {
        c = Mathf.Clamp(c, 0f, 1f);
        if (c < Constants.LightChargeMin) return 1f;
        return Mathf.Lerp(1f, Constants.LightChargeMaxMult, (c - Constants.LightChargeMin) / (1f - Constants.LightChargeMin));
    }
    /// <summary>A light trigger, every frame: tap = quick light (on release); hold = charge (shared power charge time),
    /// release = charged light. A tap during recovery goes through TryAttack (cancel window / buffer / Tight combo).</summary>
    public bool LightInput(bool held)
    {
        if (held && Remiris.Core.CombatAssists.RepeatOn)
        {   // 12/04 "Hold to continue a string" / simple controls: holding swings each beat, with no charge
            LightCharging = false; LightCharge = 0f; _lightWasHeld = false;
            _repeatCall = true; bool swung = TryAttack(); _repeatCall = false;
            if (!swung) return false;
            RepeatSwings++; return true;
        }
        if (held)
        {
            if (!LightCharging && !MaulCharging && Phase == CombatPhase.Idle && SwitchLock <= 0f) { LightCharging = true; LightCharge = 0f; _lightWasHeld = true; _lightHeldT = 0f; }
            else if (!LightCharging) _lightWasHeld = true;
            return false;
        }
        if (!_lightWasHeld) return false;
        _lightWasHeld = false;
        float c = LightCharging ? LightCharge : 0f;
        LightCharging = false; LightCharge = 0f;
        LastLightCharge = c; LastLightMult = LightMultFor(c);
        if (LastLightMult > 1f) ChargedLights++;
        _pendingLightMult = LastLightMult;
        float heldFor = _lightHeldT; _lightHeldT = 0f;
        int swingsBefore = SwingsStarted;
        bool ok = TryAttack();
        if (ok && SwingsStarted > swingsBefore && Phase == CombatPhase.Windup && heldFor > 0f)
        {   // fightfeel 12/16: the swing started at the press: the time the trigger was down counts toward the wind-up
            LastTapCredit = Mathf.Min(Mathf.Min(heldFor, TapCredit), Mathf.Max(0f, _phaseLen - 1f / 120f));
            _phaseTime = LastTapCredit; TapCredits++;
        }
        if (!ok && !_maulBuffered && _bufferT <= 0f) _pendingLightMult = 1f;
        return ok;
    }
    bool _lightWasHeld, _repeatCall;
    float _lightHeldT;
    static float TapCredit => LiveTuning.Get("combat.tap_credit", Constants.LightTapCredit);
    /// <summary>fightfeel 12/16: seconds of the last tap's hold that counted toward its wind-up, and how many swings got any.</summary>
    public float LastTapCredit { get; private set; }
    public int TapCredits { get; private set; }
    public int RepeatSwings { get; private set; }
    /// <summary>The swing under way is the last step of its string (simple controls weave here).</summary>
    public bool NextIsLast => Weapon != null && Grip == Grip.Loose && WeaponMovesets.For(Weapon).Length > 1 && (ComboStep + 1 >= WeaponMovesets.For(Weapon).Length - 1 || WeaponMovesets.Step(Weapon, ComboStep + 1).Finisher);

    // ---------- v9 combat pass [DRAFT - Claude]: per-class strings, posture, lunges, backstabs ----------
    public int ComboStep { get; private set; }
    public MoveStep CurrentStep { get; private set; }
    public string LastStepName { get; private set; } = "";
    public int StringFollowUps { get; private set; }
    public int FinishersStarted { get; private set; }
    public int FinishersLanded { get; private set; }
    public int Backstabs { get; private set; }
    public int BrokenHits { get; private set; }
    public bool LastHitBackstab { get; private set; }
    public bool LastHitWasFinisher { get; private set; }
    public float LastHitPosture { get; private set; }
    public float LastLungeDistance { get; private set; }
    /// <summary>The next Loose swing continues the string if it starts within this long of the last one ending.</summary>
    public static float ComboWindow => LiveTuning.Get("combat.string_window", Constants.StringComboWindow);
    float _sinceSwingEnd = 99f, _stepPosture, _stepPush, _lungeLeft, _lungeRate;
    public float SinceSwingEnd => _sinceSwingEnd;
    Remiris.Items.ItemDefinition _stringWeapon;
    /// <summary>Set by a weave (power hand pressed mid-string): the next swing is that power's weapon art.</summary>
    public System.Func<MoveStep, MoveStep> StepOverride;

    // ---------- weave (Oriid's card 2026-12-03) ----------
    public Polarity? CurrentWeave { get; private set; }
    public bool WeavePending => _pendingWeave != null;
    /// <summary>The player is mid-string and the next power press weaves (no weave queued yet). Energy is the caller's check.</summary>
    public bool WeaveOpen => InString && _pendingWeave == null && Phase != CombatPhase.Idle && WeaveArts.Table.Count > 0;
    public int WeavesStarted { get; private set; }
    public int WeaveHits { get; private set; }
    public event Action<float> WeaveHeal;
    Polarity? _pendingWeave;
    /// <summary>A Loose string is running: a swing is under way, or the last one ended inside the string window.</summary>
    public bool InString => Grip == Grip.Loose && CurrentMaulSwing == MaulSwing.None && !MaulCharging && !LightCharging
                            && (Phase != CombatPhase.Idle || _sinceSwingEnd <= ComboWindow);
    /// <summary>The power hand was pressed mid-string: the next swing is that power's art. False when no string is running
    /// or a weave is already queued. The caller pays the energy.</summary>
    public bool QueueWeave(Polarity p)
    {
        if (!InString || _pendingWeave != null || !WeaveArts.Table.ContainsKey(p)) return false;
        _pendingWeave = p;
        if (Phase == CombatPhase.Idle && SwitchLock <= 0f && !StartLooseSwing()) { _pendingWeave = null; return false; }
        return true;
    }

    public int WorldStrikes { get; private set; }
    public int ContactHolds { get; private set; }
    public int WeaveWorldCells { get; private set; }
    /// <summary>A weave art also lands on the world as its blade sweeps (World chemistry): Flame arc lights grass, Shatter
    /// slam freezes puddles, Lightning lunge electrifies water and metal, Undertow wets the ground, and so on.</summary>
    void WeaveOnWorld()
    {
        if (CurrentWeave is not Polarity p || _owner == null || !_owner.IsInsideTree()) return;
        var fwd = Fwd();
        float reach = _swingProfile.Reach * ReachMult * _reachExtra;
        var at = CurrentStep.ArcDeg >= 300f ? _owner.GlobalPosition : _owner.GlobalPosition + fwd * (reach * 0.6f + CurrentStep.Lunge);
        WeaveWorldCells += Remiris.World.ElementWorld.ApplyElementAt(at, p, Constants.WeaveWorldStrength, reach, _owner, fwd);
    }

    bool StartLooseSwing()
    {
        bool fromRecover = Phase == CombatPhase.Recover;
        bool cont = _stringWeapon == Weapon && CurrentMaulSwing == MaulSwing.None && (fromRecover || _sinceSwingEnd <= ComboWindow);
        int next = cont ? ComboStep + 1 : 0;
        if (cont && WeaponMovesets.Step(Weapon, ComboStep).Finisher) next = 0;   // a finisher closes the string
        if (next >= WeaponMovesets.For(Weapon).Length) next = 0;
        if (!StartSwing()) return false;
        ComboStep = next; _stringWeapon = Weapon; _sinceSwingEnd = 99f;
        if (next > 0) StringFollowUps++;
        var step = WeaponMovesets.Step(Weapon, next);
        if (StepOverride != null) step = StepOverride(step);
        step = StyleWeaponStep(step, next);   // combat overhaul: the step's damage type and aim; the primary style bends it
        if (_pendingWeave is Polarity wp) { step = WeaveArts.Merge(wp, step); CurrentWeave = wp; _pendingWeave = null; WeavesStarted++; Say($"{WeaveArts.Table[wp].Name}!"); OnWeave?.Invoke(wp); }
        CurrentStep = step; LastStepName = step.Name;
        if (step.Finisher) FinishersStarted++;
        _swingDmgMult *= step.DmgMult;
        _arcDeg = step.ArcDeg; _reachExtra = step.ReachMult;
        _stepPosture = step.Posture; _stepPush = step.Push;
        if (!Mathf.IsEqualApprox(step.TimeMult, 1f))
        {
            _swingTotal *= step.TimeMult; LastSwingDuration = _swingTotal;
            _phaseLen = _swingTotal * StanceProfiles.WindupFraction;
        }
        _lungeLeft = step.Lunge; _lungeRate = step.Lunge / Mathf.Max(0.05f, _swingTotal * StanceProfiles.ActiveFraction);
        LastLungeDistance = 0f;
        BeginStepIn(step.Lunge);
        return true;
    }

    /// <summary>The string step's lunge: the body drives forward during the strike and stops at walls and foes.</summary>
    // ---------- fightfeel 12/16: the magnet step ----------
    /// <summary>Flat distance to the surface of the foe the attack magnet picked (set with AimDir; negative = none).</summary>
    public float AimGap { get; set; } = -1f;
    public float LastStepIn { get; private set; }
    public int StepIns { get; private set; }
    float _stepInLeft;
    /// <summary>The magnet turned the swing onto a foe that is a little out of reach: the fighter steps in during the
    /// wind-up so the blade arrives, at most MagnetStepMax. Nothing happens when the foe is already in reach, or further
    /// than the magnet looks.</summary>
    void BeginStepIn(float lunge)
    {
        _stepInLeft = 0f; LastStepIn = 0f;
        if (AimDir == null || AimGap < 0f || AimGap > Constants.AttackMagnetRange) return;
        float reach = _swingProfile.Reach * ReachNow * _reachExtra;
        float need = AimGap - reach * Constants.MagnetStepReachFrac - lunge;
        if (need < 0.05f) return;
        _stepInLeft = Mathf.Min(need, LiveTuning.Get("combat.magnet_step", Constants.MagnetStepMax));
        StepIns++;
    }

    void StepInTick(float d)
    {
        if (_stepInLeft <= 0f || _owner == null || !_owner.IsInsideTree() || HitStop.Left > 0f) return;
        float step = Mathf.Min(_stepInLeft, Constants.MagnetStepSpeed * d);
        _stepInLeft -= step;
        var from = _owner.GlobalPosition;
        using (var bump = _owner.MoveAndCollide(Fwd() * step)) if (bump != null) _stepInLeft = 0f;
        LastStepIn += _owner.GlobalPosition.DistanceTo(from);
    }

    void LungeTick(float d)
    {
        if (_lungeLeft <= 0f || _owner == null || !_owner.IsInsideTree()) return;
        float step = Mathf.Min(_lungeLeft, _lungeRate * d);
        _lungeLeft -= step;
        var fwd = Fwd();
        var from = _owner.GlobalPosition;
        using (var bump = _owner.MoveAndCollide(fwd.Normalized() * step)) if (bump != null) _lungeLeft = 0f;
        LastLungeDistance += _owner.GlobalPosition.DistanceTo(from);
    }

    float SwingPosture()
    {
        if (CurrentMaulSwing == MaulSwing.Light) return WeaponMovesets.TightLightPosture;
        if (CurrentMaulSwing == MaulSwing.Heavy) return _swingDmgMult <= 0f ? 0f : Mathf.Lerp(WeaponMovesets.TightHeavyPostureMin, WeaponMovesets.TightHeavyPostureMax, LastHeavyCharge);
        return _stepPosture > 0f ? _stepPosture : WeaponMovesets.Step(Weapon, 0).Posture;
    }

    bool IsBackstab(Node n)
    {
        if (NoFront?.Invoke(this, n) == true) return true;   // 12/29: No Shadow, any weapon
        if (Weapon?.Class != Remiris.Items.WeaponClass.Jab || n is not Node3D foe || _owner == null) return false;
        var facing = foe is Remiris.AI.EnemyAI ai ? ai.Forward : -foe.GlobalBasis.Z; facing.Y = 0f;
        var to = foe.GlobalPosition - _owner.GlobalPosition; to.Y = 0f;
        if (facing.LengthSquared() < 1e-4f || to.LengthSquared() < 1e-4f) return false;
        return facing.Normalized().Dot(to.Normalized()) >= WeaponMovesets.BackstabDot;   // you stand behind it, looking the way it looks
    }

    void Say(string m) { OnMessage?.Invoke(m); GD.Print("[StanceCombat] " + m); }
}
