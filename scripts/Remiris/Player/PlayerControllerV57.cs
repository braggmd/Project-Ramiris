using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Audio;
using Remiris.Combat;
using Remiris.Core;
using Remiris.Field;
using Remiris.Inventory;
using Remiris.Items;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.UI;

namespace Remiris.Player;

/// <summary>
/// v5.7 (Oriid's final controller + combat rework). One scheme for adults and the kid:
///   LT / LMB = left hand slot, RT / RMB = right hand slot (a weapon, a power, or a usable item such as rocks)
///   LB / Left Ctrl = CONTEXT: in combat only, tap = timed
///     parry (canon windows), hold = Offense / Defense toggle (Defense: holding = guard). Cancels a rock throw while aiming.
///   B / Q: tap + direction = slide dodge (i-frames, stamina); hold + LT / RT = two-hand that hand's weapon (Tight), again = back
///   R3 / C: tap = crouch toggle, hold = prone.   RB / T lock-on.   Y / Tab inventory.   X / E use.
///   D-pad left cycles the left hand, D-pad right the right hand, D-pad down / MMB / G swaps hands, D-pad up installs a magazine.
///   1-9 hotkeys (set: hover an inventory item or a wheel power + number).
/// Grips (canon): Loose = one-handed / dual wield (each trigger = light, tap or charged); Tight = two-handed (LT light combo,
/// RT charged heavy). Every number is in Constants (v5.7 block).
/// </summary>
public partial class PlayerController
{
    // ------------------------------------------------------------------ context: combat / parry / guard / stealth
    /// <summary>Extra "in combat" source (the Prologue's blade tutorial).</summary>
    public System.Func<bool> CombatOverride;
    public bool InCombat => (Lock != null && Lock.Locked) || EnemyPursuing || (CombatOverride?.Invoke() ?? false);
    static readonly HashSet<AiState> PursueStates = new() { AiState.Chase, AiState.Circle, AiState.Approach, AiState.Windup, AiState.Strike, AiState.Recover };
    static readonly StringName EnemyGroup = "enemy";   // v10 clean-up: no new StringName per read
    public bool EnemyPursuing
    {
        get
        {
            if (!IsInsideTree()) return false;
            foreach (var n in GetTree().GetNodesInGroup(EnemyGroup))
                if (n is EnemyAI e && IsInstanceValid(e) && !e.Dormant && e.Target == (IStealthTarget)this && PursueStates.Contains(e.State)) return true;
            return false;
        }
    }
    public int ParryTaps { get; private set; }
    public int Parries { get; private set; }
    public int GuardBlocks { get; private set; }
    public float ContextHeldFor { get; private set; }
    /// <summary>Inside the canon parry window after a context tap in combat.</summary>
    public bool ParryReady => SinceBlockPress <= ParryWindowNow;
    public float GuardBrokenT { get; private set; }
    public int ParryWhiffs { get; private set; }
    public float AttackBuffer { get; private set; }
    public float DodgeBuffer { get; private set; }
    int _parryAtPress;
    bool _parryArmed;
    float _parryIdle = 99f;
    bool _ctxToggled, _ctxWasCombat;

    /// <summary>v9 round 5: the guard raised by a toggle press (Hold or toggle: Guard = Toggle).</summary>
    public bool GuardLatched { get; private set; }
    bool _dropHooked;

    public float ParryWindowNow
    {
        get
        {
            float basis = StealthTuning.ParryWindow + Remiris.Core.CombatAssists.ParryBonus;   // v9 round 5: Timing window assist
            float shrink = ParryWhiffs * LiveTuning.Get("combat.parry_spam_shrink", Constants.ParrySpamShrink);
            float floor = basis * LiveTuning.Get("combat.parry_spam_floor_frac", Constants.ParrySpamFloor);
            return Mathf.Max(floor, basis - shrink);
        }
    }

    // v9 round 5: combat achievement flags (achievement.deflect, deflect_ten, perilous)
    public int FightDeflects { get; private set; }
    bool _achHooked;
    void HookAchievements()
    {
        if (_achHooked) return;
        _achHooked = true;
        Health.OnDamaged += (amt, _) => { if (amt > 0f) FightDeflects = 0; };
        // achievement.cross_hands: a different power in each hand, and a pair reaction lands on a foe
        Remiris.World.FieldChemistry.PairReacted += (host, _) =>
        {
            if (!IsInstanceValid(this) || Caster == null || host?.Body is not Remiris.AI.EnemyAI) return;
            if (Caster.SelectedFor(Remiris.Field.Hand.Left) != Caster.SelectedFor(Remiris.Field.Hand.Right)) Remiris.Systems.Achievements.Note("cross_hands");
        };
    }

    void NoteDeflectAchievement(Peril peril)
    {
        HookAchievements();
        Remiris.Systems.Achievements.Note("deflect");
        if (peril != Peril.None) Remiris.Systems.Achievements.Note("perilous");
        if (++FightDeflects >= Constants.AchDeflectsInFight) Remiris.Systems.Achievements.Note("deflect_ten");
    }

    public void NoteParryLanded() { _parryArmed = false; ParryWhiffs = 0; Remiris.AI.EnemyWard.NoteParry(GlobalPosition); }

    void ContextTick(float d, bool menu, bool stag, bool ctxPressed, bool ctxHeld)
    {
        bool combat = InCombat;
        HookAchievements();
        if (!combat && FightDeflects > 0) FightDeflects = 0;   // a new fight starts a new count
        if (GuardBrokenT > 0f) GuardBrokenT = Mathf.Max(0f, GuardBrokenT - d);
        if (_parryIdle < 50f) _parryIdle += d;
        if (_parryIdle >= LiveTuning.Get("combat.parry_spam_reset", Constants.ParrySpamReset)) ParryWhiffs = 0;
        if (ctxPressed && !menu && combat && !stag)
        {
            SinceBlockPress = 0f; ParryTaps++; _parryArmed = true; _parryAtPress = Parries; _parryIdle = 0f;
            AudioHooks.Play("guard_up");
            if (Combat.Phase == CombatPhase.Windup) Combat.TryCancelWindupForDefence();
        }
        else SinceBlockPress += d;
        if (_parryArmed && SinceBlockPress > ParryWindowNow && Parries == _parryAtPress)
        {
            _parryArmed = false;
            ParryWhiffs++;
            _parryIdle = 0f;
        }
        if (ctxHeld && !menu) ContextHeldFor += d; else { ContextHeldFor = 0f; _ctxToggled = false; }
        bool committed = SwingActive || (CurrentGrip == Grip.Tight && Combat.Phase is CombatPhase.Windup or CombatPhase.Active);
        // v9 round 5: hold or toggle guard. A toggled guard is raised by the same press, so it parries the same way;
        // attacking, dodging, a knockdown, a grab or a cutscene drops it (CombatAssists.Drop)
        if (!_dropHooked) { _dropHooked = true; Remiris.Core.CombatAssists.DropToggles += () => { if (IsInstanceValid(this)) GuardLatched = false; }; }
        if (!Remiris.Core.CombatAssists.GuardToggle || !combat || menu) GuardLatched = false;
        else
        {
            if (ctxPressed && !stag) GuardLatched = !GuardLatched;
            if (SwingActive || Combat.Phase != CombatPhase.Idle || IFrameT > 0f || stag) GuardLatched = false;
        }
        if (Remiris.Core.CombatAssists.GuardToggle) ctxHeld = GuardLatched;
        IsBlocking = !Remiris.Systems.Builds.NoBlock(this) && GuardBrokenT <= 0f && ctxHeld && combat && !menu && !stag && !committed && !Hidden && !Aiming;
        BlockHeldFor = IsBlocking ? BlockHeldFor + d : 0f;
        float buffer = Remiris.Core.CombatAssists.Buffer(LiveTuning.Get("combat.input_buffer", Constants.CombatInputBuffer));
        if (AttackBuffer > 0f)
        {
            AttackBuffer -= d;
            if (Combat.Phase == CombatPhase.Idle && AttackBuffer > 0f && Combat.TryAttack()) AttackBuffer = 0f;
        }
        if (DodgeBuffer > 0f)
        {
            DodgeBuffer -= d;
            if (DodgeBuffer > 0f && IsOnFloor() && HitStop.Left <= 0f && TryDodge(Vector2.Zero)) DodgeBuffer = 0f;
        }
        _ = buffer;
    }

    // ------------------------------------------------------------------ v6 charge-and-cancel (Oriid A-9, t74u)
    public int ChargeCancels { get; private set; }
    /// <summary>Any weapon charge (Tight heavy / light, Loose charged light) or power charge is being held.</summary>
    public bool ChargeHeld => Combat.MaulCharging || Combat.LightCharging || Caster.IsCharging;
    /// <summary>The stealth key (RB / Left Ctrl, t75u) tapped while charging: drop the charge at no cost (no swing, no stamina, no energy). The hands stay
    /// suppressed until their trigger is released so the charge doesn't restart.</summary>
    public bool TryCancelCharge()
    {
        if (!ChargeHeld) return false;
        Combat.CancelMaulCharge();
        bool stored = Caster != null && Caster.TryBankFullCharge();
        if (!stored && Caster != null) Caster.CancelCharge();
        _handSuppressed[0] = Held(InputActions.HandLeft);
        _handSuppressed[1] = Held(InputActions.HandRight);
        _lightOwner = null;
        ChargeCancels++;
        Post(stored ? "Charge stored" : "Charge cancelled");
        AudioHooks.Play("ui_close");
        return true;
    }

    // ------------------------------------------------------------------ dodge / two-hand (B / Q)
    public float IFrameT { get; private set; }
    public bool Invulnerable => IFrameT > 0f;
    public int DodgedHits { get; private set; }
    public int DodgeRefusals { get; private set; }
    float _dodgeHold = -1f, _dodgeCd;
    /// <summary>v6 HUD: dodge cooldown left (s) for the radial mask.</summary>
    public float DodgeCooldownLeft => _dodgeCd;
    bool _dodgeUsedTrigger;
    readonly bool[] _handSuppressed = new bool[2];

    void DodgeTick(float d, bool menu, bool stag, ref bool pressL, ref bool pressR, Vector2 move)
    {
        if (IFrameT > 0f) IFrameT -= d;
        if (_dodgeCd > 0f && !Movement.IsDodging) _dodgeCd -= d;
        bool held = Held(InputActions.Dodge) && !menu;
        if (Pressed(InputActions.Dodge) && !menu) { _dodgeHold = 0f; _dodgeUsedTrigger = false; }
        if (held && _dodgeHold >= 0f)
        {
            _dodgeHold += d;
            // Keyboard Q + LMB/RMB is the twin-cast / two-hand chord. Circle + trigger is only a dodge hold.
            bool keyboard = _qDown;
            if (keyboard)
            {
                foreach (var h in new[] { Hand.Left, Hand.Right })
                {
                    bool p = h == Hand.Left ? pressL : pressR;
                    if (!p) continue;
                    _dodgeUsedTrigger = true; _handSuppressed[(int)h] = true;
                    if (h == Hand.Left) pressL = false; else pressR = false;
                    ChordHand(h);
                }
            }
        }
        else if (!held && _dodgeHold >= 0f)
        {
            if (!_dodgeUsedTrigger && _dodgeHold <= Constants.DodgeTapMax && !stag) TryDodge(move);
            _dodgeHold = -1f;
        }
    }

    public bool TwoHandToggle(Hand h)
    {
        var slot = SlotOf(h);
        bool was = Inventory.TwoHandedEquipped;
        if (!was && !HandHasWeapon(h)) { Refuse($"Nothing to two-hand in the {(h == Hand.Left ? "left" : "right")} hand"); return false; }
        if (Combat.Phase == CombatPhase.Active) return false;
        if (Combat.Phase == CombatPhase.Windup && !Combat.TryCancelWindupForChord()) return false;
        if (!Inventory.TwoHand(slot)) { Refuse(Inventory.LastFail); return false; }
        AudioHooks.Play("equip");
        Remiris.Debugging.SessionLog.TwoHand(Inventory.TwoHandedEquipped, h == Hand.Left ? "left" : "right", Inventory.LeftHand?.Def.Id ?? "");
        Post(Inventory.TwoHandedEquipped
            ? $"{Inventory.LeftHand.Def.Name}: {GripNames.Describe(Grip.Tight, false)}{(Inventory.Stashed != null ? $" - {Inventory.Stashed.Def.Name} stashed" : "")}"
            : $"{GripNames.Describe(Grip.Loose, false)} - L: {HeldIn(Hand.Left)?.Def.Name ?? "power"}  R: {HeldIn(Hand.Right)?.Def.Name ?? "power"}");
        return true;
    }

    public void QueueAttack() => AttackBuffer = Remiris.Core.CombatAssists.Buffer(LiveTuning.Get("combat.input_buffer", Constants.CombatInputBuffer));
    public void QueueDodge() => DodgeBuffer = Remiris.Core.CombatAssists.Buffer(LiveTuning.Get("combat.input_buffer", Constants.CombatInputBuffer));

    public bool TryDodge(Vector2 move)
    {
        FeelTrace.Input("dodge");
        Combat.TryCancelWindupForDefence();
        if (_dodgeCd > 0f || Movement.IsDodging) return false;
        if (!IsOnFloor()) { DodgeRefusals++; return false; }
        var local = move.LengthSquared() > 0.04f ? new Vector3(move.X, 0f, move.Y) : new Vector3(0f, 0f, 1f);   // no direction = backstep
        var world = GlobalBasis * local; world.Y = 0f;
        if (!Movement.StartDodge(world)) return false;
        Combat.DropSwingForDodge();   // fightfeel 12/16: the slide never carries a live blade
        FeelTrace.Motion("dodge");
        IFrameT = LiveTuning.DodgeIFrames + Remiris.Core.CombatAssists.DodgeBonus; _dodgeCd = Constants.DodgeCooldown;
        if (IsCrouching) { _crouchLatched = false; _prone = false; }
        AudioHooks.Play("dodge");
        return true;
    }

    // ------------------------------------------------------------------ crouch latch / prone (R3 / C)
    bool _crouchLatched, _prone;
    float _duckHold = -1f;
    int _duckFrom;   // 0 = pressed standing, 1 = pressed crouched, 2 = pressed prone
    public int ProneCount { get; private set; }
    bool IsCrouching => Movement.IsCrouching;

    /// <summary>v6: the crouch toggle a Duck tap does (standing -> crouch, crouch/prone -> stand).</summary>
    bool IsCrouchLatched => _crouchLatched;
    void GoProne() { if (!_prone) { _crouchLatched = true; _prone = true; ProneCount++; } }
    void ToggleCrouchLatch() { if (!_crouchLatched) _crouchLatched = true; else { _crouchLatched = false; _prone = false; } }

    void CrouchTick(float d, bool menu)
    {
        if (AccessOptions.ToggleCrouch)
        {   // systems 12/02 accessibility: no holds; each tap steps stand -> crouch -> prone -> stand
            if (Pressed(InputActions.Duck) && !menu)
            {
                if (!_crouchLatched) _crouchLatched = true;
                else if (!_prone) GoProne();
                else { _crouchLatched = false; _prone = false; }
            }
            _duckHold = -1f;
            return;
        }
        bool held = Held(InputActions.Duck) && !menu;
        if (Pressed(InputActions.Duck) && !menu)
        {
            _duckHold = 0f;
            if (!_crouchLatched) { _crouchLatched = true; _duckFrom = 0; }
            else if (_prone) { _crouchLatched = false; _prone = false; _duckFrom = 2; }
            else _duckFrom = 1;
        }
        if (held && _duckHold >= 0f)
        {
            _duckHold += d;
            if (_duckFrom < 2 && _crouchLatched && !_prone && _duckHold >= Constants.ProneHold) { _prone = true; ProneCount++; }
        }
        else if (!held && _duckHold >= 0f)
        {
            if (_duckFrom == 1 && _duckHold < Constants.ProneHold) { _crouchLatched = false; _prone = false; }
            _duckHold = -1f;
        }
    }
    void CrouchAfterMove()
    {   // the movement rules refused / cancelled the crouch (child: only in a hide spot, moving stands you up)
        if (_crouchLatched && !Movement.IsCrouching && Movement.CrouchCancelledNow) { _crouchLatched = false; _prone = false; }
    }
    public bool CrouchLatched => _crouchLatched;
    public bool ProneLatched => _prone;
    /// <summary>v5.7: stand up (tests, cutscenes).</summary>
    /// <summary>Tests / directors: latch the crouch on or off directly (like a tap).</summary>
    public void DebugCrouch(bool on) { _crouchLatched = on; if (!on) _prone = false; _duckHold = -1f; }
    public void ClearCrouch() { _crouchLatched = false; _prone = false; _duckHold = -1f; }
    bool IStealthTarget.SneaksUp => !ChildMode && Movement.IsCrouching;
    bool IStealthTarget.StandsTall => !ChildMode && !Movement.IsCrouching && !Movement.IsProne;
    float IStealthTarget.Visibility => Movement.IsProne ? LiveTuning.Get("stealth.prone_visibility", StealthTuning.ProneVisibility)
        : Movement.IsCrouching ? LiveTuning.Get("stealth.crouch_visibility", StealthTuning.CrouchVisibility) : 1f;

    // ------------------------------------------------------------------ hand slots
    /// <summary>Kid powers: off unless the F2 Child mode option is on.</summary>
    public bool PowersAllowed => !ChildMode || DebugSettings.KidHasPowers || SaveFlags.EarlyPowers;   // v6: cult-path EarlyPowers (save) OR the debug toggle
    public Grip CurrentGrip => Inventory != null && Inventory.TwoHandedEquipped ? Grip.Tight : Grip.Loose;
    public bool DualWielding => Inventory != null && !Inventory.TwoHandedEquipped && HandHasWeapon(Hand.Left) && HandHasWeapon(Hand.Right);
    Hand? _lightOwner;
    public int ThrowCancels { get; private set; }
    Hand _aimHand = Hand.Left;
    readonly bool[] _aimCancelled = new bool[2];

    void HandsTick(float d, bool blocked, bool pressL, bool pressR, bool heldL, bool heldR, bool ctxPressed, ref bool castL, ref bool castR)
    {
        bool intangible = Embodied.Intangible;
        Combat.SetGrip(CurrentGrip, DualWielding);
        // A loose light remembers which hand started it. Tight grip and an empty owner hand
        // never reach the line that clears it, so the other hand's trigger would stay ignored.
        if (_lightOwner is Hand own && (CurrentGrip == Grip.Tight || !HandHasWeapon(own)))
            _lightOwner = null;
        // context while aiming = cancel the throw
        if (Aiming && ctxPressed) { Aiming = false; _aimCancelled[(int)_aimHand] = true; HoldToggle.Clear("aim." + (int)_aimHand); ThrowCancels++; Post("Throw cancelled"); AudioHooks.Play("ui_close"); }
        foreach (var h in new[] { Hand.Left, Hand.Right })
        {
            bool pressed = (h == Hand.Left ? pressL : pressR) && !blocked;
            bool held = (h == Hand.Left ? heldL : heldR) && !blocked;
            if (_handSuppressed[(int)h]) { if (!held) _handSuppressed[(int)h] = false; continue; }
            var item = HeldIn(h);
            if (item == null)
            {
                if (HandCanCast(h))
                {
                    if (pressed && TryWeave(h)) { _handSuppressed[(int)h] = true; continue; }   // v9 combat: weave into the string
                    // Dawnlight embodiment still casts, including a dual that uses the other trigger. A foreign still-held power does not fire.
                    if (intangible && Caster?.EmbodimentLock != Polarity.Luminous) { if (pressed) Refuse("Intangible - you can't cast as light"); continue; }
                    if (h == Hand.Left) castL = held; else castR = held;
                }
                else if (pressed && ChildMode) ChildRefuse();
                else if (pressed && !ChildMode && !PowersAllowed) Refuse("No power in this hand");
                continue;
            }
            if (TechWeapons.Is(item.Def)) { TechHand(h, pressed, held); continue; }   // 12/11 Ramiris tech weapons
            if (item.Def.Usable) { RockHand(h, pressed, held); continue; }
            if (StanceMode.SheathedFor(Seat))
            {
                if (pressed) Post("Weapons sheathed. Combat stance in Controls.");
                continue;
            }
            if (intangible) { if (pressed) Refuse("Intangible - you can't attack as light"); continue; }
            if (ChildMode && item.Def.Id == ItemDatabase.GuardBlade && !Inventory.TwoHandedEquipped)
            {   // the kid's knight's sword keeps its canon blade rules (Warden 52 / hit, counters) - press = swing
                if (pressed) ChildBladeAttack();
                continue;
            }
            if (CurrentGrip == Grip.Tight)
            {   // two-handed: LT light combo (tap / charged), RT charged heavy
                if (Combat.Weapon != item.Def && Combat.Phase == CombatPhase.Idle && !Combat.MaulCharging && !Combat.LightCharging) Combat.ApplyWeapon(item.Def);
                if (h == Hand.Left)
                {
                    if (pressed && Lock.Locked) { FaceNow(Lock.Target); LockFacings++; }
                    if (Combat.LightInput(held)) LastSwingHand = h;
                }
                else
                {
                    // 12/04 hold or toggle: in toggle mode a press starts the charge and the next press lets it fly
                    held = Remiris.Core.HoldToggle.Resolve("heavy." + h, Remiris.Core.CombatAssists.IsToggle("heavy_charge"), pressed, held, blocked);
                    if (Combat.MaulCharging && !held && Lock.Locked) { FaceNow(Lock.Target); LockFacings++; }
                    if (Combat.MaulHeavyInput(held)) LastSwingHand = h;
                }
                continue;
            }
            // Loose (one-handed / dual wield): this hand's trigger = light (tap quick, hold charged)
            if (_lightOwner != null && _lightOwner != h) continue;
            if (pressed || held) _lightOwner = h;
            if (Combat.Weapon != item.Def && Combat.Phase == CombatPhase.Idle && !Combat.LightCharging) Combat.ApplyWeapon(item.Def);
            if (Combat.Weapon != item.Def) { if (!held) _lightOwner = null; continue; }
            if (pressed && Lock.Locked) { FaceNow(Lock.Target, SwingTracking); LockFacings++; }   // unskilled dual wield: partial tracking
            if (Combat.LightInput(held)) LastSwingHand = h;
            if (!held) _lightOwner = null;
        }
        if ((Combat.MaulCharging || Combat.LightCharging) && blocked) Combat.CancelMaulCharge();
    }

    /// <summary>Rocks (any usable stack) in a hand: hold = aim with the arc preview, release = throw, context = cancel.</summary>
    void RockHand(Hand h, bool pressed, bool held)
    {
        int i = (int)h;
        held = HoldToggle.Resolve("aim." + i, AccessOptions.ToggleAim, pressed, held);   // systems 12/02: toggle aim = tap to aim, tap again to throw
        if (held && !_aimCancelled[i])
        {
            Aiming = true; _aimHand = h;
            UpdateAim();
        }
        else if (!held)
        {
            if (Aiming && _aimHand == h && !_aimCancelled[i]) { Aiming = false; ThrowRock(); }
            _aimCancelled[i] = false;
        }
    }

    // ------------------------------------------------------------------ hotkeys 1-9
    public enum HotkeyKind { None, Power, Item }
    public readonly record struct HotkeyEntry(HotkeyKind Kind, Polarity Power, ItemInstance Item)
    {
        public string Label => Kind == HotkeyKind.Power ? Elements.Name(Power) : Kind == HotkeyKind.Item ? Item.Def.Short : "";
    }
    public readonly HotkeyEntry[] Hotkeys = new HotkeyEntry[Constants.HotkeyCount];
    public int HotkeyUses { get; private set; }
    bool _wheelHotkeyed;   // a hotkey was set while the power wheel was open: releasing R then only closes it
    public int HotkeyAssigns { get; private set; }
    public string LastHotkey { get; private set; } = "";

    /// <summary>v6.1: power hotkeys 1-7 follow the wheel's slot order (1 Hoarfrost .. 7 Aqua); 8-9 stay free.</summary>
    public void LoadDefaultPowerHotkeys() { for (int i = 0; i < Elements.WheelOrder.Length && i < Hotkeys.Length; i++) Hotkeys[i] = new HotkeyEntry(HotkeyKind.Power, Elements.WheelOrder[i], null); }
    public void AssignHotkey(int n, Polarity p) { Hotkeys[n - 1] = new HotkeyEntry(HotkeyKind.Power, p, null); HotkeyAssigns++; Post($"Hotkey {n} = {Elements.Name(p)} (power)"); AudioHooks.Play("polarity_select"); }
    public void AssignHotkey(int n, ItemInstance i) { Hotkeys[n - 1] = new HotkeyEntry(HotkeyKind.Item, default, i); HotkeyAssigns++; Post($"Hotkey {n} = {i.Def.Name}"); AudioHooks.Play("equip"); }

    /// <summary>Use hotkey n (1-9). Rule: powers and weapons go to the DOMINANT hand (the primary hand setting); usable
    /// items (rocks) go to the OFF hand, so a hotkeyed rock never drops your weapon. Consumables are used.</summary>
    public bool ActivateHotkey(int n)
    {
        if (n < 1 || n > Constants.HotkeyCount) return false;
        var e = Hotkeys[n - 1];
        var dom = Caster.PrimaryHand; var off = PolarityCaster.OtherHand(dom);
        bool ok = false;
        switch (e.Kind)
        {
            case HotkeyKind.None: Post($"Hotkey {n} is empty - hover an item / power and press {n}"); return false;
            case HotkeyKind.Power:
                if (!PowersAllowed) { ChildRefuse(); return false; }
                ok = PutPowerInHand(e.Power, dom);
                break;
            case HotkeyKind.Item:
                var i = e.Item;
                if (i == null || !Inventory.Contains(i)) { Post($"Hotkey {n}: {i?.Def.Name ?? "item"} is not carried"); return false; }
                if (i.Def.Category == ItemCategory.Consumable) { ok = Inventory.Use(i); break; }
                if (!i.Def.Holdable) { ok = Inventory.Equip(i); break; }
                ok = Inventory.EquipTo(i, SlotOf(i.Def.Usable ? off : dom));
                if (!ok) Post(Inventory.LastFail);
                break;
        }
        if (ok) { HotkeyUses++; LastHotkey = $"{n}: {e.Label}"; }
        return ok;
    }

    /// <summary>Power wheel / hotkey: put a power in a hand slot (whatever item was there is stowed in the grid).</summary>
    public bool PutPowerInHand(Polarity p, Hand h)
    {
        if (!PowersAllowed) { ChildRefuse(); return false; }
        if (Embodied != null && Embodied.Active)
        {
            // A wheel pick retargets the buff. Both hands show that power. One hand does not keep a foreign selection.
            if (!Caster.Assign(p, Caster.PrimaryHand)) return false;
            Caster.ApplyEmbodiment(Embodied.Element, end: false);
            if (Inventory.TwoHandedEquipped) Inventory.TwoHand(Inventory.TwoHandFrom ?? SlotOf(h));
            if (HeldIn(h) != null && !Inventory.Unequip(SlotOf(h))) { Post(Inventory.LastFail); }
            return Caster.SelectedFor(Hand.Left) == Embodied.Element && Caster.SelectedFor(Hand.Right) == Embodied.Element;
        }
        if (!Caster.Assign(p, h)) return false;
        if (Inventory.TwoHandedEquipped) Inventory.TwoHand(Inventory.TwoHandFrom ?? SlotOf(h));
        if (HeldIn(h) != null && !Inventory.Unequip(SlotOf(h))) { Post(Inventory.LastFail); }
        return true;
    }

    /// <summary>Number key n: with the inventory open and an item hovered, or the power wheel open on a power, set hotkey n;
    /// otherwise use it.</summary>
    void HotkeyKey(int n)
    {
        var inv = Hud?.Inventory;
        if (inv != null && inv.IsOpen) { if (inv.HoveredItem != null) AssignHotkey(n, inv.HoveredItem); return; }
        if (Hud?.Picker != null && Hud.Picker.IsOpen) { if (Hud.Picker.Hovered >= 0) { AssignHotkey(n, PolarityPicker.ElementAt(Hud.Picker.Hovered)); _wheelHotkeyed = true; } return; }
        ActivateHotkey(n);
    }

    public (string, Color) HotkeyWedge(int i)
    {
        var e = Hotkeys[i];
        return e.Kind switch
        {
            HotkeyKind.Power => (Elements.Name(e.Power), PolarityVisuals.Color(e.Power)),
            HotkeyKind.Item => (e.Item.Def.Short, Remiris.UI.InventoryPanel.TileColor(e.Item.Def)),
            _ => ("", Colors.Gray),
        };
    }

    // ------------------------------------------------------------------ HUD helpers
    /// <summary>The button glyph text for an action on the current device.</summary>
    /// <summary>The button for an action on the device in use, from the live bindings (UI rework 12/10: was a fixed table
    /// that showed "RB" on every pad and missed rebinds). Keyboard reads as before: LMB, RMB, Ctrl, Q.</summary>
    public string Prompt(string action) { var k = Remiris.UI.Keys.Chip(action); return k.Length > 0 ? k : action; }
    public Color HandSlotColor(Hand h)
    {
        var i = HeldIn(h);
        if (i == null) return HandShowsPower(h) ? PolarityVisuals.Hud(Caster.SelectedFor(h)) : new Color(0.45f, 0.45f, 0.45f);
        return Remiris.UI.InventoryPanel.TileColor(i.Def);
    }
    /// <summary>Plan phase 2 (12/10): " · Ember Fan" when a focus is held for this power.</summary>
    static string FocusTag(Remiris.Shared.Polarity p) => Remiris.Systems.Foci.Equipped(Remiris.Systems.Foci.PowerOf(p)) is { } f ? $" · {f.Name}" : "";

    /// <summary>The HUD names a power in a hand only when the player holds it (in the campaign a power arrives with its labyrinth).</summary>
    public bool HandShowsPower(Hand h) => HandCanCast(h) && Remiris.Story.Labyrinths.Holds(Caster.SelectedFor(h));
    public string HandSlotText(Hand h)
    {
        var i = HeldIn(h);
        if (i == null) return HandShowsPower(h) ? $"{Elements.Label(Caster.SelectedFor(h))}{FocusTag(Caster.SelectedFor(h))}\nhold = charge, release = cast" : "(empty)";
        if (TechIn(h) is { } tw) return $"{i.Def.Name}  cell {Mathf.FloorToInt(i.Charge)}/{tw.Cell}\n{HandActionText(h)}";
        if (i.Def.Usable) return $"{i.Def.Name} x{i.Count}\nhold = aim, release = throw ({Prompt(InputActions.Stealth)} cancels)";
        return $"{i.Def.Name}{(Inventory.TwoHandedEquipped ? " (2H)" : "")}{(Remiris.Core.DevFlag.On ? $"  eff x{WeaponEfficiency.For(i.Def, CurrentGrip, DualWielding):0.00}" : "")}\n{HandActionText(h)}";
    }
    public string HandActionText(Hand h)
    {
        var i = HeldIn(h);
        if (i == null) return HandCanCast(h) ? Elements.Label(Caster.SelectedFor(h)) : "-";
        if (TechIn(h) is { } t2) return t2.Kind == TechWeapons.Kind.Bow ? "hold: draw, release: loose" : t2.Kind == TechWeapons.Kind.Sling ? "press: throw a shard (hold repeats)" : "press: strike the bell";
        if (i.Def.Usable) return "hold aim, release throw";
        if (CurrentGrip == Grip.Tight) return h == Hand.Left ? "light combo (tap / hold)" : "hold: heavy";
        return DualWielding ? "light (dual wield)" : "light (tap / hold)";
    }

    // ------------------------------------------------------------------ rocks for everyone / kid options
    /// <summary>Give n rocks (debug): into a hand stack (off hand first), up to the carry max.</summary>
    public void GiveRocks(int n) { for (int k = 0; k < n && Rocks < StealthTuning.RockCarryMax; k++) AddRock(); }
    bool AddRock()
    {
        var hs = Inventory.HandWith(ItemDatabase.DebrisRock);
        if (hs != null && Inventory.Equipped(hs.Value).Count < Constants.RockStackMax) { Inventory.Equipped(hs.Value).Count++; Inventory.Touch(); return true; }
        var r = ItemDatabase.Create(ItemDatabase.DebrisRock);
        if (!Inventory.TryAdd(r)) return false;
        if (hs == null)
        {   // first rocks go straight into the off hand if it is free (else the grid; equip from the inventory / a hotkey)
            var off = SlotOf(PolarityCaster.OtherHand(Caster.PrimaryHand));
            var stack = Inventory.Items.FirstOrDefault(p => p.Item.Def.Id == ItemDatabase.DebrisRock)?.Item;
            if (stack != null && Inventory.Equipped(off) == null && !Inventory.TwoHandedEquipped) Inventory.EquipTo(stack, off);
        }
        return true;
    }
    public void ApplyKidParkour()
    {
        if (!ChildMode) return;
        Movement.ParkourLocked = !DebugSettings.KidAdultParkour && StealthTuning.ChildParkourLocked;
    }
}
