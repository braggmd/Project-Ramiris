using Godot;
using Remiris.Core;
using Remiris.Field;
using Remiris.Items;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Player;

public partial class PlayerController
{
    /// <summary>v7.4: D-pad Down is held. Shoulders are a two-hand chord and nothing else.</summary>
    public bool DownMod { get; private set; }
    public int HealRefusals { get; private set; }
    public int HealStarts { get; private set; }
    public int HealApplies { get; private set; }
    public int ReloadChords { get; private set; }
    public bool HealCommitting => _healT >= 0f;
    bool _downWas, _l1Was, _r1WasGrip, _swallowL1, _swallowR1;
    float _healT = -1f;
    float _healDamageMark;
    ItemInstance _healItem;

    /// <summary>Called from _Input. While Down is held, shoulder events are not also the wheel or the stealth key.</summary>
    public bool EatShoulderEvent(InputEvent e)
    {
        if (!JoyDown(JoyButton.DpadDown)) return false;
        if (MenuBlocksDown()) return false;
        bool shoulder = e.IsActionPressed(A(InputActions.PolarityRadial)) || e.IsActionReleased(A(InputActions.PolarityRadial))
                        || e.IsActionPressed(A(InputActions.Stealth)) || e.IsActionReleased(A(InputActions.Stealth))
                        || (e is InputEventJoypadButton jb && (jb.ButtonIndex == JoyButton.LeftShoulder || jb.ButtonIndex == JoyButton.RightShoulder));
        if (!shoulder) return false;
        _suppressWheelSelect = true;
        return true;
    }

    bool MenuBlocksDown()
        => MenuOpen || PauseOpen || CutsceneLock || Remiris.Tuning.TuningStation.Active != null || Remiris.Debugging.TestRoomPanel.IsOpen
           || GetViewport()?.GuiGetFocusOwner() is LineEdit or TextEdit;

    /// <summary>Physics. Down alone does nothing. Down plus a shoulder does not two-hand.</summary>
    public void GripModTick(ref bool ctxPressed, ref bool ctxHeld, ref bool completeL, ref bool completeR)
    {
        bool down = JoyDown(JoyButton.DpadDown);
        bool blocked = MenuBlocksDown();
        bool l1 = JoyDown(JoyButton.LeftShoulder);
        bool r1 = JoyDown(JoyButton.RightShoulder);
        DownMod = down && !blocked;
        if (DownMod)
        {
            completeL = false;
            completeR = false;
            ctxPressed = false;
            ctxHeld = false;
            _stealthChord = true;
            _padChordLeft = 0f;
            _suppressWheelSelect = true;
            if (Hud?.Picker != null && Hud.Picker.IsOpen) Hud.Picker.Close();
            if (Hud?.Hotkeys != null && Hud.Hotkeys.IsOpen) Hud.Hotkeys.Close();
            if (l1) _swallowL1 = true;
            if (r1) _swallowR1 = true;
        }
        else if (_swallowL1 || _swallowR1)
        {
            ctxPressed = false;
            ctxHeld = false;
            _stealthChord = true;
            _suppressWheelSelect = true;
        }
        if (!l1) _swallowL1 = false;
        if (!r1) _swallowR1 = false;
        if (!DownMod && !_swallowL1 && !_swallowR1) _suppressWheelSelect = false;
        _downWas = DownMod;
        _l1Was = l1;
        _r1WasGrip = r1;
    }

    public void HealPadTick(bool blocked)
    {
        if (_healT < 0f) return;
        if (blocked || Health.IsDead || Movement.IsDodging || Health.TotalDamageTaken > _healDamageMark + 0.01f)
        {
            _healT = -1f;
            _healItem = null;
            Condition?.SetBandageTie(0f);
            Post("Heal cancelled");
            return;
        }
        _healT += (float)GetPhysicsProcessDeltaTime();
        float need = Remiris.Tuning.LiveTuning.Get("heal.commit_seconds", Constants.HealCommitSeconds);
        Condition?.SetBandageTie(Mathf.Clamp(_healT / Mathf.Max(need, 0.05f), 0f, 1f));
        if (_healT < need) return;
        float amt = Remiris.Tuning.LiveTuning.Get("heal.commit_amount", Constants.HealCommitAmount);
        if (_healItem != null && Inventory.SpendOne(_healItem) && !Health.IsDead)
        {
            Health.Heal(amt);
            HealApplies++;
            Condition?.OnBandageCommitted();
            Remiris.Debugging.SessionLog.Heal("apply", amt, Health.Current);
            Post($"Bandage {amt:0}");
        }
        else Condition?.SetBandageTie(0f);
        _healT = -1f;
        _healItem = null;
    }

    /// <summary>One ramiri heal. Restores ramiri_heal.hp and closes the nearest open wound only. Not the bandage, and not regen.</summary>
    public float ApplyRamiriHeal(Vector3? bodyPoint = null) => Condition?.ApplyRamiriHeal(bodyPoint) ?? 0f;

    /// <summary>Screenshot and tests. Starts the same bandage commit D-pad up starts.</summary>
    public void DebugBeginBandage() => TryStartHeal();

    void TryStartHeal()
    {
        if (HealCommitting) return;
        ItemInstance found = null;
        foreach (var p in Inventory.Items)
            if (p.Item.Def.Effect == ConsumableEffect.DelayedHeal && p.Item.Count > 0) { found = p.Item; break; }
        if (found == null && EatForage()) return;
        if (found == null) { HealRefusals++; Remiris.Debugging.SessionLog.Heal("none", 0f, Health.Current); Post("No healing item"); return; }
        _healItem = found;
        _healT = 0f;
        _healDamageMark = Health.TotalDamageTaken;
        HealStarts++;
        Post("Bandage...");
    }

    /// <summary>No bandage: eat the best forage heal from the pack at once (card 12/03: herbs, berries, honey heal a little).</summary>
    public bool EatForage()
    {
        string id = Remiris.Systems.Pickups.BestHeal();
        if (id == "") return false;
        var h = Remiris.Systems.Pickups.Eat(id);
        if (h == null) return false;
        if (h.Hp > 0f) Health.Heal(h.Hp);
        if (h.Stamina > 0f) Stamina.Restore(h.Stamina);
        if (h.Energy > 0f) Energy.Restore(h.Energy);
        Post($"Ate {Remiris.Systems.Items.Get(id)?.Name ?? id} +{h.Hp:0}");
        return true;
    }

    public void GiveRamirisCrystal(bool child = false)
    {
        string id = child ? ItemDatabase.RamirisChild : ItemDatabase.RamirisMax;
        if (Inventory.CountOf(id) > 0) { Post("That Ramiris crystal is already carried"); return; }
        if (!Inventory.TryAdd(ItemDatabase.Create(id))) Post(Inventory.LastFail);
        else Post(child ? "Child Ramiris Crystal added" : "Max Ramiris Crystal added");
    }

    public void GiveBandages(int n = 3)
    {
        var stack = ItemDatabase.Create(ItemDatabase.FieldBandage, n);
        if (!Inventory.TryAdd(stack)) Post(Inventory.LastFail);
        else Post($"Field bandages x{Inventory.CountOf(ItemDatabase.FieldBandage)}");
    }
}
