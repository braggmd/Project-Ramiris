using Remiris.Combat;
using Remiris.Field;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Player;

/// <summary>v9 combat pass, Oriid's card 2026-12-03 "Weave into the weapon string": a weapon in one hand, a power in the
/// other. Pressing the power hand while the weapon string runs spends WeaveEnergyCost and turns the next swing into that
/// power's weapon art (Combat/WeaveArts.cs). Outside a string the press is an ordinary cast.</summary>
public partial class PlayerController
{
    public int Weaves { get; private set; }
    public int WeaveRefusals { get; private set; }

    /// <summary>Called on the press of a hand that can cast. True = the press became a weave (no cast follows).</summary>
    bool TryWeave(Hand h)
    {
        if (Combat == null || !Combat.InString || Combat.WeavePending || CurrentGrip != Grip.Loose) return false;
        var other = h == Hand.Left ? Hand.Right : Hand.Left;
        if (!HandHasWeapon(other) || Combat.Weapon == null) return false;
        var p = Caster.SelectedFor(h);
        if (!WeaveArts.Table.ContainsKey(p)) return false;
        if (!DebugSettings.UnlimitedPowers && !Remiris.Systems.Builds.FreeWeave(this) && !Energy.TrySpendEnergy(LiveTuning.Get("combat.weave_cost", Constants.WeaveEnergyCost), p))
        { WeaveRefusals++; Refuse("Not enough energy to weave"); return false; }
        if (!Combat.QueueWeave(p)) { WeaveRefusals++; return false; }
        Weaves++;
        if (Lock.Locked) FaceNow(Lock.Target);
        return true;
    }
}

public partial class PlayerController
{
    /// <summary>Tests: set the guard state for the next synchronous TakeHit (the hand tick overwrites it next frame).</summary>
    public void DebugGuard(bool blocking, bool parryOpen, float heldFor = 0f)
    {
        IsBlocking = blocking; BlockHeldFor = heldFor;
        SinceBlockPress = parryOpen ? 0f : 99f;
    }
}
