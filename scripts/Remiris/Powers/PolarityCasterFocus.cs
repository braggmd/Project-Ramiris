using Godot;
using Remiris.Characters;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.World;

namespace Remiris.Field;

/// <summary>
/// v7.0 focus. Each hand keeps its own seconds. Solo cap is 2s (was 3). Once both hands have been held
/// past the tap window, the cap becomes 3s (was 4) and the seconds already stored stay.
/// Nothing fires at the cap. A quick tap is its own single light cast, including both hands at once
/// before dual focus exists. Both-release cancels only after dual focus is already established.
/// Releasing one hand fires the power
/// that is still held. There is no primary-hand tie break and no latch that blocks that hand.
/// </summary>
public partial class PolarityCaster
{
    bool _dualFocus;
    float _together;
    HandState _pendingRel;
    float _hoverArm;
    CastMap.Slot _effectSlot;
    public bool Hovering { get; private set; }
    public int PendingCasts { get; private set; }
    public int ComboReleases { get; private set; }
    public int UltimateCasts { get; private set; }
    public int FlavorCasts { get; private set; }
    public Polarity LastFlavor { get; private set; }
    public float FlavorUntil { get; private set; }
    public Vector3 LastConverge { get; private set; }
    public bool FlavorActive => _clock < FlavorUntil;
    bool _ultimateFired;
    public bool LastDistinctHeavyPending { get; private set; }
    public bool LastDualFull { get; private set; }
    public float LastPooledSeconds { get; private set; }
    public string LastCastNote { get; private set; } = "";

    public bool DualFocusActive => _dualFocus;
    public float ChargeSecondsOf(Hand h) => H(h).ChargeSec;
    public float ChargeCapOf(Hand h) => _dualFocus ? CapDual() : CapSingle();
    public float PooledSeconds => _left.ChargeSec + _right.ChargeSec;

    static float Tap() => LiveTuning.Get("cast.tap_window", Constants.CastTapWindow);
    static float LightMax() => LiveTuning.Get("cast.single_light_max", Constants.SingleLightMax);
    static float CapSingle() => LiveTuning.Get("cast.single_cap", Constants.SingleChargeCap);
    static float CapDual() => LiveTuning.Get("cast.dual_cap", Constants.DualChargeCap);
    static float DualRecharge() => LiveTuning.Get("cast.dual_recharge_delay", Constants.DualRechargeDelay);
    static float HeavyPool() => LiveTuning.Get("cast.dual_heavy_pool", Constants.DualHeavyPool);

    /// <summary>0 idle, 1 tap, 2 single hold, 3 dual light (pooled &lt;= 3s), 4 dual heavy (pooled &gt; 3s).</summary>
    public int FocusStateFor(Hand hand)
    {
        var h = H(hand);
        if (!h.WasDown && !h.Charging) return 0;
        if (!h.WasDown) return 0;
        if (_dualFocus)
            return PooledSeconds > HeavyPool() ? 4 : 3;
        return h.PressAge <= Tap() ? 1 : 2;
    }

    public void AbortCast() => CancelCharge();

    /// <summary>While set, only this power can fire. Null when not embodied. Hand selection is left alone.</summary>
    public Polarity? EmbodimentLock { get; private set; }
    Polarity _embSavedLeft, _embSavedRight;
    bool _embSavedHands;
    public bool EmbodimentAllows(Hand h) => EmbodimentLock is not Polarity only || SelectedFor(h) == only;
    /// <summary>While embodied, both triggers cast and display this power. The hand's saved selection is left in place.</summary>
    public Polarity CastPower(Hand h)
    {
        if (EmbodimentLock is Polarity only) return only;
        if (PowerDualActive) return TwinCastPower;
        return SelectedFor(h);
    }

    public bool ChargeBanked { get; private set; }
    Hand _storeOuter;
    bool _storeOuterKnown;
    /// <summary>Seconds left in the store. Holding R1 does not put time back on this.</summary>
    public float BankSecondsLeft { get; private set; }
    /// <summary>True while a stored charge is on the v7.5 decay curve.</summary>
    public bool RamiriDraining { get; private set; }
    float _ramiriSnapL, _ramiriSnapR, _ramiriDrainT;
    /// <summary>1 at the moment of the store, 0.75 after the slow drain, 0 at about 3.5 s.</summary>
    public float StoreFraction { get; private set; } = 1f;

    /// <summary>Seconds kept for this hand by an R1 store. 0 if that hand was not part of a full store.</summary>
    public float BankedSecondsOf(Hand h) => H(h).BankedSec;

    /// <summary>
    /// True only for a full single (that hand at 3s, the other idle) or a full dual (both hands at 4s).
    /// A shorter charge is not stored. How the store is used is not decided. It lasts <see cref="Constants.ChargeBankSeconds"/>.
    /// </summary>
    float StoreThreshold() => LiveTuning.Get("cast.store_threshold", Constants.StoreThreshold);

    bool OverStore(HandState h)
    {
        if (h.ChargeSec <= 0.02f) return false;
        float cap = _dualFocus ? CapDual() : CapSingle();
        if (cap <= 0.01f) return false;
        return h.ChargeSec / cap > StoreThreshold() + 0.001f;
    }

    /// <summary>True when a live hand is over the store threshold. At or below 50% does not store.</summary>
    public bool ChargePoolFull => OverStore(_left) || OverStore(_right);

    /// <summary>1 at the store, then the slow 25% loss, then the fast curve to 0.</summary>
    public static float StoreRemain(float age)
    {
        float slow = Mathf.Max(0.05f, LiveTuning.Get("cast.store_slow_seconds", Constants.StoreSlowSeconds));
        float fast = Mathf.Max(0.05f, LiveTuning.Get("cast.store_fast_seconds", Constants.StoreFastSeconds));
        float loss = Mathf.Clamp(LiveTuning.Get("cast.store_slow_loss", Constants.StoreSlowLoss), 0.05f, 0.95f);
        if (age <= 0f) return 1f;
        if (age < slow) return 1f - loss * (age / slow);
        float u = Mathf.Clamp((age - slow) / fast, 0f, 1f);
        return Mathf.Lerp(1f - loss, 0f, u * u);
    }

    /// <summary>
    /// Each hand over 50% is stored. A hand at or below 50% is dropped. Nothing is stored when every live hand is at or below 50%.
    /// </summary>
    public bool TryBankFullCharge()
    {
        bool l = OverStore(_left), r = OverStore(_right);
        if (!l && !r) return false;
        if (_left.ChargeStart < _right.ChargeStart - 0.0001f) { _storeOuter = Hand.Left; _storeOuterKnown = true; }
        else if (_right.ChargeStart < _left.ChargeStart - 0.0001f) { _storeOuter = Hand.Right; _storeOuterKnown = true; }
        else _storeOuterKnown = false;
        _ramiriSnapL = l ? _left.ChargeSec : 0f;
        _ramiriSnapR = r ? _right.ChargeSec : 0f;
        _left.BankedSec = _ramiriSnapL;
        _right.BankedSec = _ramiriSnapR;
        ChargeBanked = true;
        RamiriDraining = true;
        _ramiriDrainT = 0f;
        StoreFraction = 1f;
        BankSecondsLeft = LiveTuning.Get("cast.store_slow_seconds", Constants.StoreSlowSeconds)
                          + LiveTuning.Get("cast.store_fast_seconds", Constants.StoreFastSeconds);
        FocusAbort();
        EndChannel();
        _sustainLatched = false;
        _left.Pending = _right.Pending = false;
        _left.Charging = _right.Charging = false;
        _left.WasDown = _right.WasDown = false;
        _left.Latched = _right.Latched = false;
        _left.Charge = _right.Charge = 0f;
        _left.ChargeSec = _right.ChargeSec = 0f;
        _left.PressAge = _right.PressAge = 0f;
        LastCastNote = "charge stored";
        LastComboName = "";
        return true;
    }

    bool DualStore() => ChargeBanked && _left.BankedSec > 0.02f && _right.BankedSec > 0.02f;

    void ResumeStoredDual()
    {
        _left.ChargeSec = _left.BankedSec;
        _right.ChargeSec = _right.BankedSec;
        _left.BankedSec = _right.BankedSec = 0f;
        ChargeBanked = false;
        BankSecondsLeft = 0f;
        RamiriDraining = false;
        _ramiriDrainT = 0f;
        _dualFocus = true;
        _left.Charging = _right.Charging = true;
        float cap = CapDual();
        _left.Charge = cap <= 0f ? 0f : _left.ChargeSec / cap;
        _right.Charge = cap <= 0f ? 0f : _right.ChargeSec / cap;
        LastCastNote = "stored dual resumed";
    }

    /// <summary>
    /// While embodied, both hands are equipped with this power, so the slots, circles, and casts match.
    /// The pair from before entry is put back on exit. A wheel change still retargets the buff, and both hands follow it.
    /// Enter and exit clear a store. Exit also drops a live focus without casting.
    /// </summary>
    public void ApplyEmbodiment(Polarity? element, bool end)
    {
        if (end || element is not Polarity shown)
        {
            EmbodimentLock = null;
            DropLive(_left);
            DropLive(_right);
            if (_tcEmbodied)
            {
                _tcEmbodied = false;
                PowerDualActive = _tcBeforeEmbodiment;
            }
            if (_embSavedHands)
            {
                _embSavedHands = false;
                SetHands(_embSavedLeft, _embSavedRight);
            }
            ClearStoredCharge();
            return;
        }
        if (!_embSavedHands)
        {
            _embSavedLeft = SelectedFor(Hand.Left);
            _embSavedRight = SelectedFor(Hand.Right);
            _embSavedHands = true;
            _tcBeforeEmbodiment = PowerDualActive;
        }
        EmbodimentLock = shown;
        EmbodimentLockOnly(shown);
        TwinCastPower = shown;
        PowerDualHand = Hand.Right;
        PowerDualActive = true;
        _tcEmbodied = true;
    }

    /// <summary>The hand's power from before embodiment. Unchanged when the embodied power is cycled.</summary>
    public Polarity EmbodimentSaved(Hand h)
        => _embSavedHands ? (h == Hand.Left ? _embSavedLeft : _embSavedRight) : SelectedFor(h);

    void EmbodimentLockOnly(Polarity shown)
    {
        if (_hands.Left != shown || _hands.Right != shown)
        {
            _hands = new PowerSet(shown, shown);
            Changed();
        }
        ClearStoredCharge();
    }

    void DropLive(HandState h)
    {
        if (h == null) return;
        if (h.Effect) EndOwned(h);
        h.Falling = false;
        h.WasDown = false;
        h.Charging = false;
        h.Pending = false;
        h.Recover = 0f;
        h.Charge = 0f;
        h.ChargeSec = 0f;
        h.PressAge = 0f;
    }

    /// <summary>Aimed-teleport preview. Shown only while a heavy dual would fire Dawnlight's teleport if that hand stays held.</summary>
    public bool AimPreviewRelevant()
    {
        if (EmbodimentLock is Polarity only && only != Polarity.Luminous) return false;
        if (PooledSeconds <= HeavyPool() + 0.001f) return false;
        if (_together > 0f)
        {
            var held = Other(_pendingRel);
            return held != null && held.WasDown && CastPower(held.Hand) == Polarity.Luminous;
        }
        if (!_dualFocus) return false;
        bool l = _left.WasDown && CastPower(Hand.Left) == Polarity.Luminous;
        bool r = _right.WasDown && CastPower(Hand.Right) == Polarity.Luminous;
        return l || r;
    }

    void ClearStoredCharge()
    {
        if (!ChargeBanked && _left.BankedSec <= 0.02f && _right.BankedSec <= 0.02f) return;
        _left.BankedSec = _right.BankedSec = 0f;
        ChargeBanked = false;
        BankSecondsLeft = 0f;
        RamiriDraining = false;
        _ramiriDrainT = 0f;
        _storeOuterKnown = false;
        LastCastNote = "stored charge cleared";
        Say("Charge cleared");
    }

    void TickBank(float d)
    {
        if (!ChargeBanked) return;
        _ramiriDrainT += d;
        StoreFraction = StoreRemain(_ramiriDrainT);
        _left.BankedSec = _ramiriSnapL * StoreFraction;
        _right.BankedSec = _ramiriSnapR * StoreFraction;
        float total = LiveTuning.Get("cast.store_slow_seconds", Constants.StoreSlowSeconds)
                      + LiveTuning.Get("cast.store_fast_seconds", Constants.StoreFastSeconds);
        BankSecondsLeft = Mathf.Max(0f, total - _ramiriDrainT);
        if (StoreFraction > 0.001f) return;
        _left.BankedSec = _right.BankedSec = 0f;
        ChargeBanked = false;
        RamiriDraining = false;
        _ramiriDrainT = 0f;
        StoreFraction = 0f;
        _storeOuterKnown = false;
        LastCastNote = "Ramiri charge drained";
        Say("Charge drained");
    }

    void FocusAbort()
    {
        _dualFocus = false;
        _together = 0f;
        _pendingRel = null;
        Hovering = false;
        _hoverArm = 0f;
        _effectSlot = default;
        if (_left != null) { _left.Effect = false; _left.Falling = false; }
        if (_right != null) { _right.Effect = false; _right.Falling = false; }
    }

    /// <summary>Screenshot / test hook. Shows a charge on the existing circles without waiting out the cap.</summary>
    public void DebugPresentCharge(float leftSeconds, float rightSeconds, bool dual)
    {
        _dualFocus = dual;
        Present(_left, leftSeconds);
        Present(_right, rightSeconds);
    }

    void Present(HandState h, float seconds)
    {
        float cap = _dualFocus ? CapDual() : CapSingle();
        h.WasDown = seconds > 0f;
        h.Charging = seconds > 0f;
        h.PressAge = seconds;
        h.ChargeSec = Mathf.Min(cap, seconds);
        h.Charge = cap <= 0f ? 0f : h.ChargeSec / cap;
        h.ChargeStart = _clock - seconds;
    }

    void FocusTick(float d, bool leftHeld, bool rightHeld)
    {
        Consider(_left, leftHeld, d);
        Consider(_right, rightHeld, d);

        bool both = _left.WasDown && _right.WasDown;
        if (DualStore() && both && _left.PressAge > Tap() && _right.PressAge > Tap())
            ResumeStoredDual();
        if (both && _left.PressAge > Tap() && _right.PressAge > Tap() && !_flameOn)
            _dualFocus = true;

        // The release frame does not add time. A hand let go as it crosses the recognition window
        // used to solo the released power. If the other hand is already past that window, this is a dual
        // of the hand that is still held. A real tap (still under the window even with this frame) stays a solo.
        // Both hands falling in the same frame is not a dual. A stored dual waiting to rejoin is not this path.
        if (!_dualFocus && !DualStore() && _left.Falling != _right.Falling)
        {
            var falling = _left.Falling ? _left : _right;
            var held = _left.Falling ? _right : _left;
            if (held.WasDown && held.PressAge > Tap() && falling.PressAge + d > Tap())
            {
                _dualFocus = true;
                _pendingRel = falling;
                if (!held.WasDown) { CancelNoCast(); return; }
                _together = Tap();
                ClearFalls();
                TickHover(d);
                return;
            }
        }

        if (_together > 0f)
        {
            var other = Other(_pendingRel);
            if (other.Falling || !other.WasDown) { FireComboRelease(); return; }
            _together -= d;
            if (_together <= 0f) ResolveDual(other);
            ClearFalls();
            TickHover(d);
            return;
        }

        if (_dualFocus && _left.Falling && _right.Falling)
        {
            FireComboRelease();
            return;
        }
        if (EmbodimentLock != null && !_ultimateFired && _left.WasDown && _right.WasDown
            && _left.Charge >= 0.99f && _right.Charge >= 0.99f)
        {
            _ultimateFired = true;
            _castLabel = "Ultimate";
            _castMode = "TC";
            FireHeldDual(_right, heavy: true, PooledSeconds, full: true);
            _castLabel = null;
            _castMode = null;
            LastComboName = "Ultimate";
            UltimateCasts++;
            _left.Latched = _right.Latched = true;
            _left.ChargeSec = _right.ChargeSec = 0f;
            _left.Charge = _right.Charge = 0f;
        }
        if (_dualFocus && _left.Falling != _right.Falling)
        {
            _pendingRel = _left.Falling ? _left : _right;
            if (!Other(_pendingRel).WasDown) { FireComboRelease(); return; }
            _together = LiveTuning.Get("cast.combo_release_window", Constants.ComboReleaseWindow);
            ClearFalls();
            TickHover(d);
            return;
        }

        foreach (var h in new[] { _left, _right })
        {
            if (!h.Falling) continue;
            if (DualStore() && h.BankedSec > 0.02f)
            {
                h.ChargeSec = 0f;
                h.Charge = 0f;
                h.Charging = false;
                continue;
            }
            var other = Other(h);
            if (other.Effect && other.WasDown) ResolveAuxiliary(other);
            else if (h.Effect)
            {
                // Playtest 12/10: a hand that kept its trigger down after its dual recharged from 0. Letting go casts what it holds now.
                float sec = h.ChargeSec;
                EndOwned(h);
                if (sec > Tap()) { h.ChargeSec = sec; ResolveSingle(h, heavy: sec > LightMax()); }
            }
            else if (h.PressAge <= Tap()) ResolveSingle(h, heavy: false);
            else ResolveSingle(h, heavy: h.ChargeSec > LightMax());
        }

        if (!_left.WasDown || !_right.WasDown) _dualFocus = false;
        if (!_left.WasDown && !_right.WasDown) _ultimateFired = false;
        ClearFalls();
        TickHover(d);
    }

    void Consider(HandState h, bool down, float d)
    {
        if (!HandCanCast(h.Hand) || !Unlocked.Contains(SelectedFor(h.Hand)))
        {
            if (h.Effect) EndOwned(h);
            h.Falling = false;
            h.WasDown = false;
            h.Charging = false;
            h.Charge = 0f;
            h.ChargeSec = 0f;
            h.Latched = false;
            return;
        }
        // After a dual heavy, the trigger that is still down must not start the next charge.
        if (h.Latched)
        {
            if (!down)
            {
                h.Latched = false;
                if (h.Effect) EndOwned(h);
                h.Falling = false;
                h.WasDown = false;
                h.Charging = false;
                h.Charge = 0f;
                h.ChargeSec = 0f;
                h.PressAge = 0f;
                return;
            }
            h.Falling = false;
            h.WasDown = true;
            h.Charging = false;
            h.Charge = 0f;
            h.ChargeSec = 0f;
            return;
        }
        bool was = h.WasDown;
        h.Falling = was && !down;
        bool dualStore = DualStore();
        bool rejoin = dualStore && h.BankedSec > 0.02f;
        if (down && !was)
        {
            h.PressAge = 0f;
            if (!h.Effect && !rejoin) h.ChargeSec = 0f;
            h.VisualAge = rejoin ? h.ChargeSec : 0f;
            if (!rejoin && h.BankedSec > 0.02f && !dualStore)
            {
                h.ChargeSec = h.BankedSec;
                h.PressAge = h.BankedSec;
                h.BankedSec = 0f;
                if (_left.BankedSec <= 0.02f && _right.BankedSec <= 0.02f)
                {
                    ChargeBanked = false;
                    BankSecondsLeft = 0f;
                    RamiriDraining = false;
                    _ramiriDrainT = 0f;
                }
                LastCastNote = "stored charge resumed";
            }
        }
        if (down && h.Recover > 0f)
        {
            // Playtest 12/10: the hand that fired the dual stays up. Its circle shows empty for a beat, then fills from 0.
            h.PressAge += d;
            h.Recover = Mathf.Max(0f, h.Recover - d);
            h.ChargeSec = 0f;
            h.Charge = 0f;
            h.Charging = true;
            h.VisualAge = 0f;
            h.ChargeStart = _clock;
            h.WasDown = true;
            h.Falling = false;
            return;
        }
        if (!down) h.Recover = 0f;
        if (down)
        {
            h.PressAge += d;
            if (rejoin)
            {
                h.ChargeSec = 0f;
                h.Charge = 0f;
                h.Charging = false;
            }
            else
            {
                float cap = _dualFocus ? CapDual() : CapSingle();
                h.ChargeSec = Mathf.Min(cap, h.ChargeSec + d);
                h.Charging = true;
                h.Charge = cap <= 0f ? 0f : h.ChargeSec / cap;
                h.VisualAge += d;
                HoldReach(h, d);
            }
            if (!was) h.ChargeStart = _clock;
        }
        h.WasDown = down;
        if (!down && !h.Effect) h.Charging = false;
    }

    void ClearFalls() { _left.Falling = false; _right.Falling = false; }

    void CancelNoCast()
    {
        EndOwned(_left);
        EndOwned(_right);
        _dualFocus = false;
        _together = 0f;
        _pendingRel = null;
        _left.ChargeSec = _right.ChargeSec = 0f;
        _left.Charge = _right.Charge = 0f;
        _left.Charging = _left.WasDown;
        _right.Charging = _right.WasDown;
        LastDual = "";
        LastComboName = "";
        LastCastNote = "dual release cancelled";
        ClearFalls();
        Hovering = false;
    }

    void FireComboRelease()
    {
        bool heavy = (_left.ChargeSec + _right.ChargeSec) > HeavyPool();
        ComboReleases++;
        LastDual = heavy ? "dph-combo" : "dpl-combo";
        LastComboName = heavy ? "Combo heavy" : "Combo release";
        if (PowerDualActive && TwinCastPower == Polarity.Thermal && heavy) LastComboName = "Dragon's Breath";
        var leftAim = BeamLine(Hand.Left, 12f);
        var rightAim = BeamLine(Hand.Right, 12f);
        LastConverge = (leftAim.To + rightAim.To) * 0.5f;
        _dualFocus = false;
        _together = 0f;
        _pendingRel = null;
        _left.Falling = _right.Falling = false;
        bool voltAqua = (CastPower(Hand.Left) == Polarity.Electrostatic && CastPower(Hand.Right) == Polarity.Aqua)
                        || (CastPower(Hand.Right) == Polarity.Electrostatic && CastPower(Hand.Left) == Polarity.Aqua);
        float leftSec = _left.ChargeSec, rightSec = _right.ChargeSec;
        _castMode = "DC";
        ResolveSingle(_left, leftSec > LightMax());
        ResolveSingle(_right, rightSec > LightMax());
        _castMode = null;
        LastDual = heavy ? "dph-combo" : "dpl-combo";
        LastComboName = heavy ? "Combo heavy" : "Combo release";
        if (PowerDualActive && TwinCastPower == Polarity.Thermal && heavy) LastComboName = "Dragon's Breath";
        if (voltAqua) LastComboName = "Combo release";
        var self = _owner?.GetNodeOrNull<Remiris.Characters.HealthComponent>("HealthComponent");
        float scale = LiveTuning.Get("reaction.self_hit_scale", Constants.SelfHitScale);
        self?.Damage(12f * scale, _owner, Remiris.Characters.DamageKind.Force);
        _left.ChargeSec = _right.ChargeSec = 0f;
        _left.Charge = _right.Charge = 0f;
        Hovering = false;
    }

    void ResolveSingle(HandState h, bool heavy)
    {
        int firedBefore = CastsFired;
        _castLogged = false;
        if (_flameOn && h.Hand != _flameHand)
        {
            float cap = CapSingle();
            float frac = cap <= 0.01f ? 0f : h.ChargeSec / cap;
            if (frac > LiveTuning.Get("cast.join_threshold", Constants.JoinThreshold))
            {
                LastFlavor = CastPower(h.Hand);
                FlavorUntil = _clock + LiveTuning.Get("reaction.linger_seconds", Constants.FlavorLinger);
                FlavorCasts++;
                LastComboName = "Flavor";
                _castLogged = false;
                LogCast(h.Hand, frac, false, "flavor");
                h.ChargeSec = 0f;
                h.Charge = 0f;
                h.Charging = false;
                h.PressAge = 0f;
                return;
            }
        }
        var power = CastPower(h.Hand);
        if (!MeetsPool(power))
        {
            h.ChargeSec = 0f;
            h.Charge = 0f;
            h.Charging = false;
            h.PressAge = 0f;
            return;
        }
        var slot = heavy ? CastMap.Slot.SingleHeavy : CastMap.Slot.SingleLight;
        var effect = CastMap.For(power, slot);
        if (AltCastHeld?.Invoke() == true && AltCastAbility(power) != null) effect = CastMap.Effect.ExistingSolo;   // v9: crouched = Load / Shroud / Weld prop
        float potency = Mathf.Clamp(h.ChargeSec / Constants.PolarityChargeTime, 0f, 1f);
        float band = Mathf.Clamp(h.ChargeSec / CapSingle(), 0f, 1f);
        if (QuietSpirit(effect, potency, power))
        {
            h.ChargeSec = 0f;
            h.Charge = 0f;
            h.Charging = false;
            h.PressAge = 0f;
            return;
        }
        LastDistinctHeavyPending = heavy && effect == CastMap.Effect.ExistingSolo;
        LastCastNote = LastDistinctHeavyPending ? "distinct heavy effect pending; existing cast used" : "";
        LastDual = "";
        LastComboName = CastMap.Name(effect);
        LastSyncHeavy = heavy;
        LastSyncHeldPower = power;
        LastHand = h.Hand;
        h.Charge = potency;
        bool altCast = AltCastHeld?.Invoke() == true && AltCastAbility(power) != null;
        bool shapeable = !_flameOn && band < 0.995f && !altCast && (!heavy || effect is CastMap.Effect.PyreFireball or CastMap.Effect.IceShard or CastMap.Effect.ArcFlash);
        if (shapeable && FocusShape(h, potency, power)) { }   // plan phase 2 (12/10): a held focus shapes the single cast
        else if (effect == CastMap.Effect.DawnlightBeam) DawnBeam(h, heavy: false, band);
        else if (effect == CastMap.Effect.DawnlightChargedBeam) DawnBeam(h, heavy: true, band);
        else if (effect == CastMap.Effect.DrawPull) DrawPull(h, potency);
        else if (effect == CastMap.Effect.DrawLift) DrawLift(h, strong: false, potency);
        else if (effect == CastMap.Effect.AquaHeal) AquaCloseHeal(h, potency);
        else if (effect == CastMap.Effect.AquaStream)
        {
            if (_flameOn && _flameWater)
            {
                CastsFired++;
                CastsByPolarity[Polarity.Aqua]++;
                LastHand = h.Hand;
            }
            StopFlame();
            LastComboName = "Healing water";
        }
        else if (effect == CastMap.Effect.PyreFireball || effect == CastMap.Effect.IceShard || effect == CastMap.Effect.ArcFlash)
        {
            bool cold = effect == CastMap.Effect.IceShard;
            bool volt = effect == CastMap.Effect.ArcFlash;
            if (_flameOn || band >= 0.995f)
            {
                if (_flameOn)
                {
                    CastsFired++;
                    CastsByPolarity[volt ? Polarity.Electrostatic : cold ? Polarity.Kinetic : Polarity.Thermal]++;
                    LastHand = h.Hand;
                }
                StopFlame();
            }
            else LaunchEssence(h, potency, band, cold, volt);
        }
        else FireSingle(h);
        if (!_castLogged && CastsFired > firedBefore)
            LogCast(h.Hand, band, heavy, _castMode ?? (PowerDualActive ? "TC" : heavy ? "SPH" : "SPL"));
        _castLogged = false;
        LastComboName = CastMap.Name(effect);
        LastDual = "";
        if (LastDistinctHeavyPending) OnMessage?.Invoke("Heavy focus: a distinct heavy effect is not approved yet. The existing cast was used.");
        h.ChargeSec = 0f;
        h.Charge = 0f;
        h.Charging = false;
        h.PressAge = 0f;
    }

    void ResolveDual(HandState held)
    {
        float pool = _left.ChargeSec + _right.ChargeSec;
        bool heavy = pool > HeavyPool();
        bool full = _left.ChargeSec >= CapDual() - 0.02f && _right.ChargeSec >= CapDual() - 0.02f;
        var released = Other(held);
        if (released.Effect) EndOwned(released);
        bool fired = FireHeldDual(held, heavy, pool, full);
        if (fired && held.WasDown) held.Recover = DualRecharge();
        _left.ChargeSec = _right.ChargeSec = 0f;
        _left.Charge = _right.Charge = 0f;
        released.Charging = false;
        _dualFocus = false;
        _together = 0f;
        _pendingRel = null;
        DualReleaseSyncs++;
        LastSyncFiredBy = held.Hand;
        LastSyncHeldPower = CastPower(held.Hand);
        LastSyncHeavy = heavy;
        LastSyncSameFrame = false;
        LastSyncPlaceholderHeavy = false;
        LastDualHold = pool;
        LastPooledSeconds = pool;
        LastDualFull = full;
    }

    void ResolveAuxiliary(HandState owner)
    {
        float pool = _left.ChargeSec + _right.ChargeSec;
        bool heavy = pool > HeavyPool();
        bool full = _left.ChargeSec >= CapDual() - 0.02f && _right.ChargeSec >= CapDual() - 0.02f;
        bool fired = FireHeldDual(owner, heavy, pool, full);
        if (fired && owner.WasDown) owner.Recover = DualRecharge();
        _left.ChargeSec = _right.ChargeSec = 0f;
        _left.Charge = _right.Charge = 0f;
        LastPooledSeconds = pool;
        LastDualFull = full;
        LastSyncHeavy = heavy;
        LastSyncHeldPower = CastPower(owner.Hand);
        LastSyncFiredBy = owner.Hand;
        LastDualHold = pool;
        DualReleaseSyncs++;
    }

    bool FireHeldDual(HandState held, bool heavy, float pool, bool full)
    {
        if (!MeetsPool(CastPower(Hand.Left)) || !MeetsPool(CastPower(Hand.Right))) return false;
        var power = CastPower(held.Hand);
        var slot = heavy ? CastMap.Slot.DualHeavy : CastMap.Slot.DualLight;
        var effect = CastMap.For(power, slot);
        LastComboName = CastMap.Name(effect);
        LastDual = effect == CastMap.Effect.Pending ? "pending" : "dual";
        LastHand = held.Hand;
        LastDistinctHeavyPending = false;
        held.Effect = true;
        _effectSlot = slot;
        float scale = heavy
            ? Mathf.Clamp((pool - HeavyPool()) / Mathf.Max(0.01f, CapDual() * 2f - HeavyPool()), 0f, 1f)
            : Mathf.Clamp(pool / Mathf.Max(0.01f, HeavyPool()), 0f, 1f);
        if (effect == CastMap.Effect.Pending)
        {
            PendingCasts++;
            LastCastNote = $"{Elements.Name(power)} dual {(heavy ? "heavy" : "light")} is pending. No pair reaction was used.";
            OnMessage?.Invoke(LastCastNote);
            Hovering = false;
            return true;
        }
        LastCastNote = full ? "full dual" : "partial dual";
        if (!Spend(power, scale)) { held.Effect = false; return false; }
        float reach = effect == CastMap.Effect.DeepFreeze
            ? LiveTuning.Get("hoarfrost.heavy_range", Constants.HoarfrostHeavyRange)
            : RangeOf(power);
        var c = Aim(scale, reach);
        c.Charge = scale;
        CastsFired++;
        CastsByPolarity[power]++;
        LastCost = c.Cost;
        DualCasts++;
        if (effect == CastMap.Effect.FlashStep)
        {
            Hovering = false;
            _hoverArm = 0f;
            ComboLightstep(c, radiant: false);
        }
        else if (effect == CastMap.Effect.AimedTeleport)
        {
            ComboLightstep(c, radiant: true);
            // Playtest 12/10 (Oriid): the teleport tells air from ground. Into open air it hovers on its own (a toggle:
            // letting go does not drop you). Onto ground it just lands. Holding the trigger still hovers as before.
            if (_owner != null && LastLightstepDistance > 0.05f && LastLightstepAirborne)
            {
                _owner.Velocity = new Vector3(_owner.Velocity.X, 0f, _owner.Velocity.Z);
                _hoverLatched = true;
                _hoverLatchT = 0f;
                _hoverArm = 0f;
                Hovering = true;
                HoverLatches++;
            }
            else
            {
                _hoverArm = LiveTuning.Get("dawnlight.hover_delay", Constants.DawnlightHoverDelay);
                Hovering = false;
            }
        }
        else if (effect == CastMap.Effect.PyreBurst)
        {
            LastComboName = "Range heat";
            StartHeatWave(c);
        }
        else if (effect == CastMap.Effect.PyreMassive)
        {
            if (full)
            {
                LastComboName = PowerDualActive ? "Dragon's Breath" : "Mininuke";
                StartMiniNuke(c);
            }
            else
            {
                LastComboName = "Range heat";
                StartHeatWave(c);
            }
        }
        else if (PowerDualActive && power == Polarity.Resonant && heavy)
            ThrumRam(c);
        else if (PowerDualActive && power == Polarity.Gravitational && heavy)
            DrawWell(c);
        else if (PowerDualActive && power == Polarity.Gravitational && !heavy)
            DrawTwinPull(c);
        else
            OwnDual(effect, c, held);
        if (power != Polarity.Luminous) Reach(power, c);   // (two hands of Dawnlight move the body, they shine on nothing)
        _castLogged = false;
        LogCast(held.Hand, scale, heavy, _castMode ?? (PowerDualActive ? "TC" : "DC"));
        OnMessage?.Invoke($"DUAL: {LastComboName}");
        return true;
    }

    void DawnBeam(HandState h, bool heavy, float band)
    {
        var c = Aim(band, RangeOf(Polarity.Luminous));
        if (!Spend(Polarity.Luminous, band)) return;
        c.Cost = LastCost;
        CastsFired++;
        CastsByPolarity[Polarity.Luminous]++;
        LastCost = c.Cost;
        LastTarget = c.Collider as Node3D;
        LastHitPoint = c.End;
        LastHand = h.Hand;
        LastStruck.Clear();
        float dmg = (heavy
            ? LiveTuning.Get("dawnlight.beam_heavy", Constants.DawnlightBeamHeavy)
            : LiveTuning.Get("dawnlight.beam_light", Constants.DawnlightBeamLight)) * Mathf.Lerp(0.65f, 1f, band);
        var host = c.Host;
        if (host != null && !host.IsAlly)
        {
            HealthComponent.FindOn(host.Body)?.Damage(ScalePower(dmg), _owner);
            LastStruck.Add(host.Body);
        }
        if (heavy) DawnLance(c, CircleCenter(h.Hand), dmg, host?.Body);
        if (heavy)
        {
            float r = LiveTuning.Get("dawnlight.explosion_radius", Constants.DawnlightExplosionRadius);
            float ed = LiveTuning.Get("dawnlight.explosion_damage", Constants.DawnlightExplosionDamage) * Mathf.Lerp(0.65f, 1f, band);
            LastComboRadius = r;
            Blast(c.End, r, 2f, ed, heat: false);
        }
        var beamCol = PolarityVisuals.Color(Polarity.Luminous);
        var beamAccent = PolarityVisuals.Accent(Polarity.Luminous);
        var beamFrom = CircleCenter(h.Hand);
        LastCastFrom = beamFrom;
        ShowStreak(beamFrom, c.End, beamCol);
        PowerFlair.Beam(World, beamFrom, c.End, Polarity.Luminous, heavy, ElementWorld.ShadowSide(_owner));   // 12/13 flair: a clean shaft of light (Shadow: its dark twin)
        PolarityFx.Burst(World, beamFrom, Polarity.Luminous, false, heavy ? 1.05f : 0.65f);
        PolarityFx.Burst(World, c.End, Polarity.Luminous, false, heavy ? 1.7f : 1.05f);
        var beamFx = PolarityFx.Pulse(World, c.End, heavy ? 0.7f : 0.45f);
        beamFx.AddChild(PolarityFx.Particles(beamAccent, heavy ? 28 : 14, 0.55f, 1.3f, Vector3.Up * 1.1f, 0.3f, true, 0f, heavy ? 0.16f : 0.1f));
        var beamLight = PolarityFx.Light(beamAccent, heavy ? 3.5f : 1.8f, heavy ? 4.2f : 2.6f);
        beamFx.AddChild(beamLight); beamFx.FadeLight = beamLight;
        var beamRing = PolarityFx.Ring(World, c.End + c.Normal * 0.05f, beamCol, heavy ? 1.15f : 0.7f, heavy ? 0.55f : 0.38f);
        beamRing.RotationDegrees = new Vector3(90, 0, 0);
        // playtest 12/10 (Oriid): the red/white split disc at impacts is gone
        if (c.Hit) StampImpactSeal(c.End, c.Normal, Polarity.Luminous);
        Say(heavy
            ? $"CHARGED BEAM {dmg:0} + small burst (prototype numbers, {band * 100f:0}% of the charge cap)"
            : $"LIGHT BEAM {dmg:0} (prototype numbers, {band * 100f:0}% of the charge cap)");
        Reach(Polarity.Luminous, c);
        _energy?.NotifyCast(c.Cost * (1f + band));
    }

    /// <summary>Bodies the last charged beam ran through after the first.</summary>
    public int LastLancePierced { get; private set; }

    /// <summary>
    /// Playtest 12/10 (Oriid: the one-hand heavy Dawnlight was underwhelming; Kizaru and Naruto's light form are the touchstones):
    /// the charged beam is a lance of light. It runs the whole line, hits every body near it (less after the first), dazzles them,
    /// shoves them a little, and leaves a thick white-gold column that hangs for a moment.
    /// </summary>
    void DawnLance(Ctx c, Vector3 from, float firstDmg, Node3D first)
    {
        LastLancePierced = 0;
        var to = c.End;
        if (first != null)
        {
            // the lance does not stop at the first body: it runs on until something that is not a body (a wall) stops it
            var dirL = c.Dir.LengthSquared() > 0.001f ? c.Dir.Normalized() : (c.End - from).Normalized();
            var far = c.End + dirL * LiveTuning.Get("dawnlight.lance_reach", Constants.DawnlightLanceReach);
            var space = _owner.GetWorld3D().DirectSpaceState;
            var ex = new Godot.Collections.Array<Rid> { _owner.GetRid() };
            if (first is CollisionObject3D fco) ex.Add(fco.GetRid());
            var start = c.End;
            to = far;
            for (int i = 0; i < 6; i++)
            {
                using var q = PhysicsRayQueryParameters3D.Create(start, far);
                q.Exclude = ex;
                var hit = space.IntersectRay(q);
                if (hit.Count == 0) break;
                var col = hit["collider"].AsGodotObject();
                if (col is CollisionObject3D co && HealthComponent.FindOn(co) != null) { ex.Add(co.GetRid()); start = (Vector3)hit["position"]; continue; }
                to = (Vector3)hit["position"];
                break;
            }
        }
        float share = Constants.DawnlightLancePierceShare;
        foreach (var host in StatusHost.All.ToArray())
        {
            if (!IsInstanceValid(host) || host.Body == null || host.Body == _owner || host.Body == first || !host.IsInsideTree()) continue;
            if (!FriendlyFire.Hurts(host)) continue;
            var p = LockOn.AimPoint(host.Body);
            if (DistanceToSegment(p, c.From, to) > Constants.DawnlightLanceWidth) continue;   // the aim line (eye to end), not the hand's offset
            if (HealthComponent.FindOn(host.Body) is not { IsDead: false } hp) continue;
            hp.Damage(ScalePower(firstDmg * share) * FriendlyFire.Scale(host), _owner);
            host.Apply(StatusIds.Dazzled);
            if (host.Body is RigidBody3D rb && !rb.Freeze) rb.ApplyCentralImpulse((to - from).Normalized() * rb.Mass * 2.5f);
            LastStruck.Add(host.Body);
            LastLancePierced++;
        }
        if (first != null && StatusHost.FindOn(first) is StatusHost fh && FriendlyFire.Hurts(fh)) fh.Apply(StatusIds.Dazzled);
        // the lance itself: a thick soft column, a bright core, and a bloom of light at both ends
        var lcol = PolarityVisuals.Color(Polarity.Luminous);
        float len = from.DistanceTo(to);
        if (len < 0.2f) return;
        var dir = (to - from) / len;
        var fx = PolarityFx.Pulse(World, from, 0.45f);
        var soft = PolarityFx.Glow(lcol, 3f, 0.35f, add: true);
        var core = PolarityFx.Glow(new Color(1f, 0.97f, 0.88f), 9f, 1f, add: true);
        fx.FadeMaterial = soft;
        foreach (var (thick, mat) in new[] { (0.42f, soft), (0.11f, core) })
        {
            var m = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.5f, BottomRadius = 0.5f, Height = 1f, RadialSegments = 12 }, MaterialOverride = mat, TopLevel = true, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            fx.AddChild(m);
            var x = dir.Cross(Mathf.Abs(dir.Y) > 0.95f ? Vector3.Right : Vector3.Up).Normalized();
            var b = new Basis(x * thick, dir * len, x.Cross(dir).Normalized() * thick);
            m.GlobalTransform = new Transform3D(b, from + dir * (len * 0.5f));
        }
        PolarityFx.Burst(World, from + dir * 0.3f, Polarity.Luminous, false, 1.2f);
        PolarityFx.Ring(World, to, lcol, 2.2f, 0.5f);
    }

    bool Spend(Polarity p, float frac)
    {
        if (_energy == null) return false;
        if (!Remiris.Story.Labyrinths.Allow(p, out string sealedWhy)) { Say(sealedWhy); OnCastRefused?.Invoke(sealedWhy); return false; }
        float cost = BaseCost(p, Mathf.Clamp(frac, 0f, 1f));
        if (PowerFinishers.TryFinish(_owner as Remiris.Player.PlayerController, p)) { LastCost = 0f; return true; }   // v9: the cast after a sync strike is the finisher
        if (Remiris.AI.EnemyWard.TakeFreeCast()) { Say("Parry cast: free"); LastCost = 0f; return true; }   // v9 trial: a clean parry pays for the next cast
        if (!_energy.TrySpend(p, cost))
        {
            Say(_energy.LastFail);
            OnCastRefused?.Invoke(_energy.LastFail);
            return false;
        }
        LastCost = DebugSettings.UnlimitedPowers ? 0f : cost;
        return true;
    }

    void EndOwned(HandState h)
    {
        if (h == null || !h.Effect) return;
        h.Effect = false;
        h.ChargeSec = 0f;
        h.Charge = 0f;
        h.Charging = false;
        Hovering = false;
        _hoverArm = 0f;
    }

    void RefreshCircleFill()
    {
        float cap = _dualFocus ? CapDual() : CapSingle();
        foreach (var h in new[] { _left, _right })
        {
            if (!h.WasDown) continue;
            h.Charge = cap <= 0f ? 0f : Mathf.Clamp(h.ChargeSec / cap, 0f, 1f);
        }
    }

    bool _hoverLatched;
    float _hoverLatchT;
    /// <summary>Teleports into air that switched hover on by themselves.</summary>
    public int HoverLatches { get; private set; }
    public bool HoverLatched => _hoverLatched;

    /// <summary>Drop out of a toggled hover (Crouch, a landing, or the cap).</summary>
    public void EndHover()
    {
        _hoverLatched = false;
        _hoverLatchT = 0f;
        Hovering = false;
    }

    void TickHover(float d)
    {
        if (_hoverLatched)
        {
            _hoverLatchT += d;
            bool floor = _owner != null && _owner.IsOnFloor();
            if ((floor && _hoverLatchT > 0.25f) || _hoverLatchT > LiveTuning.Get("dawnlight.hover_max", Constants.DawnlightHoverMax)) EndHover();
            else { Hovering = true; return; }
        }
        bool dawnHeld = false;
        foreach (var h in new[] { _left, _right })
        {
            if (!h.Effect || !h.WasDown) continue;
            if (CastPower(h.Hand) != Polarity.Luminous) continue;
            if (_effectSlot != CastMap.Slot.DualHeavy) continue;
            dawnHeld = true;
            if (_hoverArm > 0f) _hoverArm -= d;
            Hovering = _hoverArm <= 0f;
        }
        if (!dawnHeld) Hovering = false;
    }
}
