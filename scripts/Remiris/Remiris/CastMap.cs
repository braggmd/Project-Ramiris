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
        return slot is Slot.SingleLight or Slot.SingleHeavy ? Effect.ExistingSolo : Effect.Pending;
    }

    public static string Name(Effect effect) => effect switch
    {
        Effect.DawnlightBeam => "Light beam",
        Effect.DawnlightChargedBeam => "Charged beam",
        Effect.FlashStep => "Flash Step",
        Effect.AimedTeleport => "Aimed teleport",
        Effect.Pending => "Pending",
        _ => "Existing cast",
    };

    /// <summary>Player-facing line. Does not advertise an old pair reaction as what will fire.</summary>
    public static string Summary(Polarity left, Polarity right)
        => $"{Elements.Name(left)} / {Elements.Name(right)}";
}
