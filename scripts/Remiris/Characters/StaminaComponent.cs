using Godot;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Characters;

/// <summary>PROTOTYPE stamina pool. Sprint, dodge and swings do not spend it (Oriid 11/30). Heat, sludge, carry weight and Long Breath still use it.</summary>
public partial class StaminaComponent : Node
{
    public float Max = Constants.StaminaMax;
    public float Current { get; private set; } = Constants.StaminaMax;
    float _regenDelay;

    public bool TrySpend(float cost)
    {
        if (DebugSettings.InfiniteStamina) return true;
        if (Current < cost) return false;
        Current -= cost;
        _regenDelay = LiveTuning.StaminaRegenDelay;
        return true;
    }

    public void Drain(float amount)
    {
        if (DebugSettings.InfiniteStamina) return;
        Current = Mathf.Max(0f, Current - amount);
        _regenDelay = LiveTuning.StaminaRegenDelay;
    }

    public void Refill() => Current = Max;
    public void DebugSet(float current) => Current = Mathf.Clamp(current, 0f, Max);
    public void Restore(float amount) => Current = Mathf.Min(Max, Current + amount);

    public override void _PhysicsProcess(double delta)
    {
        if (DebugSettings.InfiniteStamina) { Current = Max; return; }
        if (_regenDelay > 0f) { _regenDelay -= (float)delta; return; }
        Max = LiveTuning.StaminaMax;
        var inv = GetParent()?.GetNodeOrNull<Remiris.Inventory.InventoryComponent>("InventoryComponent");
        float carry = inv == null ? 1f : Remiris.Inventory.InventoryComponent.RegenScale(inv.TotalWeight);
        Current = Mathf.Min(Max, Current + LiveTuning.StaminaRegen * carry * (float)delta);
    }
}
