using Godot;
using Remiris.Combat;
using Remiris.Field;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Player;

/// <summary>Combat accessibility 12/04, simple controls (the lighter input mode): the last step of a running string weaves
/// the other hand's power by itself when there is energy for it, and the nearest foe is locked when a fight starts.
/// Letting go of the lock by hand keeps it off until the fight is over.</summary>
public partial class PlayerController
{
    public int AutoWeaves { get; private set; }
    public int AutoLocks { get; private set; }
    float _autoLockT;
    bool _autoLockOff;
    int _autoWovenAt = -1;
    bool _lockByHold, _wheelToggleShut, _hotkeyToggleShut;

    void SimpleControlsTick(float d, bool blocked)
    {
        if (!CombatAssists.SimpleControls) { _autoLockOff = false; return; }
        bool fight = InCombat;
        if (!fight) _autoLockOff = false;
        _autoLockT -= d;
        if (!blocked && fight && !Lock.Locked && !_autoLockOff && _autoLockT <= 0f)
        {
            _autoLockT = Constants.SimpleLockGap;
            if (Lock.Acquire()) AutoLocks++;
        }
        if (blocked || Combat == null || Caster == null || !Combat.InString || Combat.Phase == CombatPhase.Idle) return;
        if (_autoWovenAt == Combat.StringFollowUps || !Combat.WeaveOpen || !Combat.NextIsLast) return;
        float cost = LiveTuning.Get("combat.weave_cost", Constants.WeaveEnergyCost);
        if (!DebugSettings.UnlimitedPowers && Energy.Energy < cost) return;
        foreach (var h in new[] { Hand.Left, Hand.Right })
        {
            if (HandHasWeapon(h) || !WeaveArts.Table.ContainsKey(Caster.SelectedFor(h))) continue;
            if (TryWeave(h)) { AutoWeaves++; _autoWovenAt = Combat.StringFollowUps; }
            break;
        }
    }

    /// <summary>The lock was let go by hand: simple controls leave it off for the rest of this fight.</summary>
    void SimpleLockReleased() { if (CombatAssists.SimpleControls) _autoLockOff = true; }
}
