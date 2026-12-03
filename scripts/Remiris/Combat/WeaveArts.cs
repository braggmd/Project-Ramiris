using System.Collections.Generic;
using Godot;
using Remiris.Characters;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Combat;

/// <summary>
/// v9 combat pass, Oriid's card 2026-12-03 "Weave into the weapon string": with a weapon in one hand and a power in the
/// other, a press of the power hand mid-string turns the next swing into that power's weapon art. It costs energy
/// (WeaveEnergyCost) and replaces the string's next step; a weave on the finisher step keeps the finisher's weight.
/// Every art, name and number is [DRAFT - Claude] / PROTOTYPE, for Oriid to replace. Shadow has no weave yet: it is
/// Dawnlight's dark twin and its sheet is still an OPTION.
/// </summary>
public static class WeaveArts
{
    public sealed record Art(Polarity Power, string Name, string Does, MoveStep Step, float SelfHeal);

    public static readonly Dictionary<Polarity, Art> Table = new()
    {
        [Polarity.Thermal] = new(Polarity.Thermal, "Flame arc", "a wide burning sweep: every foe in the arc catches fire",
            new("Flame arc", 1.40f, 190f, 1.15f, 1.10f, 14f, 2f, 0.3f, false), 0f),
        [Polarity.Kinetic] = new(Polarity.Kinetic, "Shatter slam", "the blade hits the ground and frost bursts all round you: foes are chilled, chilled foes take a posture crack",
            new("Shatter slam", 1.30f, 360f, 1.20f, 1.20f, 20f, 3f, 0f, false), 0f),
        [Polarity.Electrostatic] = new(Polarity.Electrostatic, "Lightning lunge", "you cross the gap in a flash and the hit leaves the foe charged and stunned",
            new("Lightning lunge", 1.50f, 30f, 1.60f, 0.90f, 12f, 2f, 3.5f, false), 0f),
        [Polarity.Aqua] = new(Polarity.Aqua, "Undertow", "a flowing cut that soaks every foe it touches and draws a little health back to you (Aqua stays a mender, no extra damage)",
            new("Undertow", 1.00f, 160f, 1.10f, 1.00f, 12f, 4f, 0.2f, false), 6f),
        [Polarity.Resonant] = new(Polarity.Resonant, "Ringing blow", "a heavy note through the steel: huge posture damage and the foe is rattled",
            new("Ringing blow", 1.20f, 60f, 1.00f, 1.15f, 38f, 5f, 0.2f, false), 0f),
        [Polarity.Gravitational] = new(Polarity.Gravitational, "Reeling hook", "a long hooking cut that drags the foe in to you and holds it in Draw's grip",
            new("Reeling hook", 1.10f, 70f, 2.20f, 1.00f, 12f, -7f, 0f, false), 0f),
        [Polarity.Luminous] = new(Polarity.Luminous, "Dawn cut", "a cut of light: foes in the arc are dazzled and revealed, and you mend a little",
            new("Dawn cut", 1.30f, 140f, 1.10f, 1.00f, 14f, 2f, 0.3f, false), 4f),
    };

    /// <summary>The art replaces the string's next step. On the finisher step it keeps the finisher flag and takes the
    /// larger damage and posture of the two.</summary>
    public static MoveStep Merge(Polarity p, MoveStep baseStep)
    {
        var s = Table[p].Step;
        if (!baseStep.Finisher) return s;
        return s with { DmgMult = Mathf.Max(s.DmgMult, baseStep.DmgMult) * 1.1f, Posture = Mathf.Max(s.Posture, baseStep.Posture) * 1.2f, Finisher = true, Name = s.Name + " (finisher)" };
    }

    public static int EffectsApplied { get; private set; }
    public static readonly Dictionary<Polarity, int> Counts = new();
    public static void Reset() { EffectsApplied = 0; Counts.Clear(); }

    /// <summary>The art's mark on a foe it hit. Returns health to give back to the weaver.</summary>
    public static float Apply(Polarity p, Node target, Node3D weaver)
    {
        var host = StatusHost.FindOn(target);
        if (host == null || !host.Living || host.IsAlly) return 0f;
        EffectsApplied++; Counts[p] = Counts.TryGetValue(p, out var n) ? n + 1 : 1;
        switch (p)
        {
            case Polarity.Thermal: host.Apply(StatusIds.HeatWrite); host.SetTimed(StatusIds.Burn, 1, Constants.WeaveBurnSeconds); break;
            case Polarity.Kinetic:
                if (host.Has(StatusIds.Chilled)) Remiris.AI.EnemyAI.TakePosture(target, Constants.WeaveFrostCrackPosture, weaver, false, Vector3.Zero);
                host.SetTimed(StatusIds.Chilled, 1, Constants.WeaveChillSeconds); break;
            case Polarity.Electrostatic: host.Apply(StatusIds.Charged, 2); host.EnsureStun(Constants.WeaveStunSeconds); break;
            case Polarity.Aqua: host.SetTimed(StatusIds.Wet, 1, Constants.WeaveWetSeconds); break;
            case Polarity.Resonant: Remiris.Field.PowerSync.Rattle(host); break;
            case Polarity.Gravitational: Remiris.Field.PowerSync.Grip(host); break;
            case Polarity.Luminous: host.SetTimed(StatusIds.Dazzled, 1, Constants.WeaveDazzleSeconds); host.SetTimed(StatusIds.Revealed, 1, 5f); break;
        }
        if (weaver is Remiris.Player.PlayerController) Remiris.Coop.TandemArts.Note(p, target, weaver);   // v9 co-op: two players' arts meet (solo never fires)
        return Table[p].SelfHeal;
    }
}
