using System.Linq;
using Godot;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.World;

namespace Remiris.Field;

/// <summary>
/// v9: the four parked v4 casts, back for the first full build (Oriid's card 2026-12-03 "Bring all four back").
/// Where they live is Claude's call [DRAFT]: a single cast while crouched fires the power's second cast, so the
/// wheel and the hand slots stay as they are. Volt = Load, Dawnlight = Shroud, Thrum = Weld prop. Careless flare is a
/// passive again: a full-charge Mend dims your own sight. Numbers are the old PROTOTYPE ones (Constants).
/// </summary>
public partial class PolarityCaster
{
    /// <summary>Set by the player: true while crouched.</summary>
    public System.Func<bool> AltCastHeld;
    public int Loads { get; private set; }
    public int Shrouds { get; private set; }
    public int Welds { get; private set; }

    /// <summary>The power's second (crouched) cast, when it has one and it is unlocked.</summary>
    public AbilityDef AltCastAbility(Polarity p)
    {
        var primary = ElementAbilities.Primary(p);
        var a = ElementAbilities.Table[p].FirstOrDefault(x => x.Kind == AbilityKind.Cast && x != primary);
        return a != null && HasAbility(a.Id) ? a : null;
    }

    /// <summary>Volt Load: writes charge onto the target without hurting it. A heavy load fills every stack.</summary>
    void LoadCharge(Ctx c)
    {
        var n = c.Collider as Node;
        var h = c.Hit && n != null ? StatusHost.FindOn(n) : null;
        if (h == null) { Say($"Load: nothing to charge (cost {c.Cost:0.0})"); return; }
        int stacks = c.Charge >= 0.5f ? Constants.ChargeMaxStacks : 1;
        h.Apply(StatusIds.Charged, stacks);
        Loads++;
        if (n is Node3D n3) LastStruck.Add(n3);
        Say($"Load: {n.Name} holds {h.Stacks(StatusIds.Charged)} charge (cost {c.Cost:0.0})");
    }

    /// <summary>Dawnlight Shroud: a darkness volume at the aim point; anyone inside is shrouded (hard to see).</summary>
    void ShroudCast(Ctx c)
    {
        float r = LiveTuning.Get("power.shroud_radius", Constants.ShroudRadius) * (0.75f + 0.5f * c.Charge);
        var z = new FieldZone { Kind = FieldZoneKind.LuminousShroud, Radius = r, Lifetime = LiveTuning.Get("power.shroud_duration", Constants.ShroudDuration), Owner3D = _owner, TopLevel = true };
        z.Position = c.End;
        World.AddChild(z);
        LastZone = z;
        Shrouds++;
        Say($"Shroud: darkness {r:0.0} m wide (cost {c.Cost:0.0})");
    }

    /// <summary>Thrum Weld prop: a loose prop is bound in place; a living foe is pinned only for a moment.</summary>
    void WeldProp(Ctx c)
    {
        var n = c.Collider as Node;
        var h = c.Hit && n != null ? StatusHost.FindOn(n) : null;
        if (h == null) { Say($"Weld: nothing to hold (cost {c.Cost:0.0})"); return; }
        if (h.Living) h.SetTimed(StatusIds.Bound, 1, Constants.WeldFoeSeconds * (0.6f + 0.8f * c.Charge));
        else h.Apply(StatusIds.Bound);
        Welds++;
        if (n is Node3D n3) LastStruck.Add(n3);
        Say($"Weld: {n.Name} is held fast (cost {c.Cost:0.0})");
    }
}
