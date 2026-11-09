using Remiris.Shared;

namespace Remiris.Field;

/// <summary>
/// v7.0 live cast map. The power in the hand that is still held picks the dual effect.
/// The other power does not. Historical pair tables (FamilySyncs, CrossReactions, AquaReactions)
/// are not this map and are not approved as these four slots.
/// Dawnlight's older Mend heal is still in the ability list and is not one of these four casts.
/// Where it belongs is unresolved. It is not deleted and it is not wired as a fifth cast.
/// v7.1 does not add moves. Other powers stay ExistingSolo / Pending. Embodiment only gates who may cast.
/// </summary>
public static class CastMap
{
    public enum Slot { SingleLight, SingleHeavy, DualLight, DualHeavy }

    public enum Effect
    {
        /// <summary>Existing solo cast. A distinct heavy move is not approved; the heavy band still uses this cast and says so.</summary>
        ExistingSolo,
        DawnlightBeam,
        DawnlightChargedBeam,
        FlashStep,
        AimedTeleport,
        /// <summary>No approved dual effect. The cast does not spend and does not borrow an old pair reaction.</summary>
        Pending,
        /// <summary>Pyre single. A fireball that grows with charge and flies on release. Above 80% it splashes.</summary>
        PyreFireball,
        /// <summary>Pyre dual light. A heat wave. Replaces the 4.5 m fireball.</summary>
        PyreBurst,
        /// <summary>Draw single light. Pulls light objects and actors. Does not pull heavyweight props or static architecture.</summary>
        DrawPull,
        /// <summary>Draw single heavy. Lifts a lightweight object. Refuses actors.</summary>
        DrawLift,
        /// <summary>Draw dual light. Pull, then an outward blast. Radii are the Nov 8 measures.</summary>
        DrawField,
        /// <summary>Draw dual heavy. Lifts a heavy actor or a heavier object.</summary>
        DrawHeavyLift,
        /// <summary>Pyre dual heavy at full combined charge. Explode, then implode. Replaces the 9 m fireball.</summary>
        PyreMassive,
        /// <summary>Aqua light use. Close heal. Provisional slot, not a recovered SPL-versus-DPL ruling.</summary>
        AquaHeal,
        /// <summary>Aqua dual heavy. A stationary wall ahead of the aim.</summary>
        AquaWall,
        /// <summary>Hoarfrost single. An ice shard. The polar opposite of the fireball.</summary>
        IceShard,
        /// <summary>Hoarfrost dual light. A cold wave. The polar opposite of Range heat.</summary>
        FrostBurst,
        /// <summary>NEW provisional Hoarfrost dual heavy. A deeper own freeze. Not the pair explosion.</summary>
        DeepFreeze,
        /// <summary>NEW provisional Volt dual light. Own short arc. Not the Dawnlight pair chain.</summary>
        VoltArc,
        /// <summary>NEW provisional Volt dual heavy. Heavier own surge. Not Lightning Strike.</summary>
        VoltSurge,
        /// <summary>NEW provisional Thrum dual light. Own outward pulse. Not the Draw pair collapse.</summary>
        ThrumPulse,
        /// <summary>NEW provisional Thrum dual heavy. Stronger own shockwave.</summary>
        ThrumShock,
    }

    public static Effect For(Polarity power, Slot slot)
    {
        if (power == Polarity.Luminous)
        {
            return slot switch
            {
                Slot.SingleLight => Effect.DawnlightBeam,
                Slot.SingleHeavy => Effect.DawnlightChargedBeam,
                Slot.DualLight => Effect.FlashStep,
                _ => Effect.AimedTeleport,
            };
        }
        if (power == Polarity.Thermal)
        {
            return slot switch
            {
                Slot.DualLight => Effect.PyreBurst,
                Slot.DualHeavy => Effect.PyreMassive,
                _ => Effect.PyreFireball,
            };
        }
        if (power == Polarity.Gravitational)
        {
            return slot switch
            {
                Slot.SingleLight => Effect.DrawPull,
                Slot.SingleHeavy => Effect.DrawLift,
                Slot.DualLight => Effect.DrawField,
                _ => Effect.DrawHeavyLift,
            };
        }
        if (power == Polarity.Aqua)
        {
            // Single casts stay Douse, the spray already in the game.
            // Dual light is the close heal. That is a prototype slot for the confirmed light heal,
            // so a light dual is not an offensive wave. Dual heavy is the forward wall.
            return slot switch
            {
                Slot.DualLight => Effect.AquaHeal,
                Slot.DualHeavy => Effect.AquaWall,
                _ => Effect.ExistingSolo,
            };
        }
        if (power == Polarity.Kinetic)
            return slot switch
            {
                Slot.DualLight => Effect.FrostBurst,
                Slot.DualHeavy => Effect.DeepFreeze,
                _ => Effect.IceShard,
            };
        if (power == Polarity.Electrostatic)
            return slot switch
            {
                Slot.DualLight => Effect.VoltArc,
                Slot.DualHeavy => Effect.VoltSurge,
                _ => Effect.ExistingSolo,
            };
        if (power == Polarity.Resonant)
            return slot switch
            {
                Slot.DualLight => Effect.ThrumPulse,
                Slot.DualHeavy => Effect.ThrumShock,
                _ => Effect.ExistingSolo,
            };
        return slot is Slot.SingleLight or Slot.SingleHeavy ? Effect.ExistingSolo : Effect.Pending;
    }

    public static string Name(Effect effect) => effect switch
    {
        Effect.DawnlightBeam => "Light beam",
        Effect.DawnlightChargedBeam => "Charged beam",
        Effect.FlashStep => "Flash Step",
        Effect.AimedTeleport => "Aimed teleport",
        Effect.Pending => "Pending",
        Effect.PyreFireball => "Pyre fireball",
        Effect.PyreBurst => "Range heat",
        Effect.DrawPull => "Draw light pull",
        Effect.DrawLift => "Draw lift",
        Effect.DrawField => "Draw field",
        Effect.DrawHeavyLift => "Draw heavy lift",
        Effect.PyreMassive => "Mininuke",
        Effect.AquaHeal => "Close heal",
        Effect.AquaWall => "Water wall",
        Effect.IceShard => "Ice shard",
        Effect.FrostBurst => "Range cold",
        Effect.DeepFreeze => "Frost mist",
        Effect.VoltArc => "Volt arc",
        Effect.VoltSurge => "Volt surge",
        Effect.ThrumPulse => "Thrum pulse",
        Effect.ThrumShock => "Thrum shockwave",
        _ => "Existing cast",
    };

    /// <summary>Player-facing line. Does not advertise an old pair reaction as what will fire.</summary>
    public static string Summary(Polarity left, Polarity right)
        => $"{Elements.Name(left)} / {Elements.Name(right)}";
}
