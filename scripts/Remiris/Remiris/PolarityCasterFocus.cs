using Godot;
using Remiris.Characters;
using Remiris.Shared;
using Remiris.Tuning;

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
    public Polarity CastPower(Hand h) => EmbodimentLock is Polarity only ? only : SelectedFor(h);

    public bool ChargeBanked { get; private set; }
    Hand _storeOuter;
    bool _storeOuterKnown;
    /// <summary>Seconds left in the store. Holding R1 does not put time back on this.</summary>
    public float BankSecondsLeft { get; private set; }
    /// <summary>True after the 5s hold, while the stored Ramiri charge is decaying. Not a live focus.</summary>
    public bool RamiriDraining { get; private set; }
    float _ramiriSnapL, _ramiriSnapR, _ramiriDrainT;

    /// <summary>Seconds kept for this hand by an R1 store. 0 if that hand was not part of a full store.</summary>
    public float BankedSecondsOf(Hand h) => H(h).BankedSec;

    /// <summary>
    /// True only for a full single (that hand at 3s, the other idle) or a full dual (both hands at 4s).
    /// A shorter charge is not stored. How the store is used is not decided. It lasts <see cref="Constants.ChargeBankSeconds"/>.
    /// </summary>
    public bool ChargePoolFull
    {
        get
        {
            const float eps = 0.02f;
            bool l = _left.Charging && _left.ChargeSec > eps;
            bool r = _right.Charging && _right.ChargeSec > eps;
            // A touch that has not crossed the recognition window is not the other half of a dual.
            // It must not turn a full single into a failed bank (R1 would then clear it).
            bool lIn = l && (_dualFocus || _left.PressAge > Tap());
            bool rIn = r && (_dualFocus || _right.PressAge > Tap());
            if (lIn && rIn)
                return _left.ChargeSec >= CapDual() - eps && _right.ChargeSec >= CapDual() - eps;
            if (l && !rIn && _left.ChargeSec >= CapSingle() - eps) return true;
            if (r && !lIn && _right.ChargeSec >= CapSingle() - eps) return true;
            return false;
        }
    }

    /// <summary>
    /// Stop the live focus without casting and keep each hand's seconds.
    /// Does nothing when the pool is not full. Menus and death still use <see cref="CancelCharge"/>, which clears the store.
    /// </summary>
    public bool TryBankFullCharge()
    {
        if (!ChargePoolFull) return false;
        if (_left.ChargeStart < _right.ChargeStart - 0.0001f) { _storeOuter = Hand.Left; _storeOuterKnown = true; }
        else if (_right.ChargeStart < _left.ChargeStart - 0.0001f) { _storeOuter = Hand.Right; _storeOuterKnown = true; }
        else _storeOuterKnown = false;
        _left.BankedSec = _left.ChargeSec;
        _right.BankedSec = _right.ChargeSec;
        ChargeBanked = _left.BankedSec > 0.02f || _right.BankedSec > 0.02f;
        BankSecondsLeft = Constants.ChargeBankSeconds;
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
        LastCastNote = "full charge stored";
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
        }
        EmbodimentLock = shown;
        EmbodimentLockOnly(shown);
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
        if (!RamiriDraining)
        {
            BankSecondsLeft -= d;
            if (BankSecondsLeft > 0f) return;
            d = -BankSecondsLeft;
            BankSecondsLeft = 0f;
            RamiriDraining = true;
            _ramiriSnapL = _left.BankedSec;
            _ramiriSnapR = _right.BankedSec;
            _ramiriDrainT = 0f;
        }
        float dur = Mathf.Max(0.05f, LiveTuning.Get("cast.ramiri_drain_seconds", Constants.RamiriDrainSeconds));
        _ramiriDrainT += d;
        float remain = Mathf.Clamp(1f - _ramiriDrainT / dur, 0f, 1f);
        _left.BankedSec = _ramiriSnapL * remain;
        _right.BankedSec = _ramiriSnapR * remain;
        if (remain > 0f) return;
        _left.BankedSec = _right.BankedSec = 0f;
        ChargeBanked = false;
        RamiriDraining = false;
        _ramiriDrainT = 0f;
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
        if (both && _left.PressAge > Tap() && _right.PressAge > Tap())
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
            if (other.Falling || !other.WasDown) { CancelNoCast(); return; }
            _together -= d;
            if (_together <= 0f) ResolveDual(other);
            ClearFalls();
            TickHover(d);
            return;
        }

        if (_dualFocus && _left.Falling && _right.Falling)
        {
            CancelNoCast();
            return;
        }
        if (_dualFocus && _left.Falling != _right.Falling)
        {
            _pendingRel = _left.Falling ? _left : _right;
            if (!Other(_pendingRel).WasDown) { CancelNoCast(); return; }
            _together = Tap();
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
            else if (h.Effect) EndOwned(h);
            else if (h.PressAge <= Tap()) ResolveSingle(h, heavy: false);
            else ResolveSingle(h, heavy: h.ChargeSec > LightMax());
        }

        if (!_left.WasDown || !_right.WasDown) _dualFocus = false;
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

    void ResolveSingle(HandState h, bool heavy)
    {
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
        LastDistinctHeavyPending = heavy && effect == CastMap.Effect.ExistingSolo;
        LastCastNote = LastDistinctHeavyPending ? "distinct heavy effect pending; existing cast used" : "";
        LastDual = "";
        LastComboName = CastMap.Name(effect);
        LastSyncHeavy = heavy;
        LastSyncHeldPower = power;
        LastHand = h.Hand;
        float potency = Mathf.Clamp(h.ChargeSec / Constants.PolarityChargeTime, 0f, 1f);
        float band = Mathf.Clamp(h.ChargeSec / CapSingle(), 0f, 1f);
        h.Charge = potency;
        if (effect == CastMap.Effect.DawnlightBeam) DawnBeam(h, heavy: false, band);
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
        if (heavy && fired) held.Latched = true;
        _left.ChargeSec = _right.ChargeSec = 0f;
        _left.Charge = _right.Charge = 0f;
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
        if (heavy && fired) owner.Latched = true;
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
            if (_owner != null && LastLightstepDistance > 0.05f)
                _owner.Velocity = new Vector3(_owner.Velocity.X, Constants.DawnlightHop, _owner.Velocity.Z);
            _hoverArm = LiveTuning.Get("dawnlight.hover_delay", Constants.DawnlightHoverDelay);
            Hovering = false;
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
                LastComboName = "Mininuke";
                StartMiniNuke(c);
            }
            else
            {
                LastComboName = "Range heat";
                StartHeatWave(c);
            }
        }
        else
            OwnDual(effect, c, held);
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
        PolarityFx.Arc(World, beamFrom, c.End, beamCol, heavy ? 0.55f : 0.38f, heavy ? 10 : 7);
        PolarityFx.Burst(World, beamFrom, Polarity.Luminous, false, heavy ? 1.05f : 0.65f);
        PolarityFx.Burst(World, c.End, Polarity.Luminous, false, heavy ? 1.7f : 1.05f);
        var beamFx = PolarityFx.Pulse(World, c.End, heavy ? 0.7f : 0.45f);
        beamFx.AddChild(PolarityFx.Particles(beamAccent, heavy ? 28 : 14, 0.55f, 1.3f, Vector3.Up * 1.1f, 0.3f, true, 0f, heavy ? 0.16f : 0.1f));
        var beamLight = PolarityFx.Light(beamAccent, heavy ? 3.5f : 1.8f, heavy ? 4.2f : 2.6f);
        beamFx.AddChild(beamLight); beamFx.FadeLight = beamLight;
        var beamRing = PolarityFx.Ring(World, c.End + c.Normal * 0.05f, beamCol, heavy ? 1.15f : 0.7f, heavy ? 0.55f : 0.38f);
        beamRing.RotationDegrees = new Vector3(90, 0, 0);
        if (heavy) PolarityFx.SplitDisc(World, c.End + c.Normal * 0.15f, c.Normal, true, 0.55f);
        if (c.Hit) StampImpactSeal(c.End, c.Normal, Polarity.Luminous);
        Say(heavy
            ? $"CHARGED BEAM {dmg:0} + small burst (prototype numbers, {band * 100f:0}% of the charge cap)"
            : $"LIGHT BEAM {dmg:0} (prototype numbers, {band * 100f:0}% of the charge cap)");
        _energy?.NotifyCast(c.Cost * (1f + band));
    }

    bool Spend(Polarity p, float frac)
    {
        if (_energy == null) return false;
        float cost = BaseCost(p, Mathf.Clamp(frac, 0f, 1f));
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

    void TickHover(float d)
    {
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
