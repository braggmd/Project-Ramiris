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
    public enum Slot { SingleLight, SingleHeavy, DualLight, DualHeavy, DplCombo, DphCombo, EmbodimentUltimate }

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
        /// <summary>Aqua single. Healing water while charging. At 100% with no recent heal it becomes a stream.</summary>
        AquaStream,
        /// <summary>Aqua dual light. A personal bubble granted to the locked ally, or the caster.</summary>
        AquaHeal,
        /// <summary>Aqua dual heavy. An 8 m dome. Allies pass; enemies do not.</summary>
        AquaWall,
        /// <summary>Hoarfrost single. An ice shard. The polar opposite of the fireball.</summary>
        IceShard,
        /// <summary>Hoarfrost dual light. A cold wave. The polar opposite of Range heat.</summary>
        FrostBurst,
        /// <summary>NEW provisional Hoarfrost dual heavy. A deeper own freeze. Not the pair explosion.</summary>
        DeepFreeze,
        /// <summary>Volt single. A spark that grows with charge and bursts on release. Above 80% it splashes. At 100% it is force lightning.</summary>
        ArcFlash,
        /// <summary>Volt dual light. Pull and store magnetic objects. Lock-on is magnetic only while this is held.</summary>
        MagneticControl,
        /// <summary>Volt dual heavy. Fires stored metal. No metal, no shot.</summary>
        RailGun,
        /// <summary>NEW provisional Thrum dual light. Own outward pulse. Not the Draw pair collapse.</summary>
        ThrumPulse,
        /// <summary>Locked v7.5. Non-TC dual heavy stays ThrumShock. Non-TC dual light stays ThrumPulse. Single heavy stays the solo. Twin-Cast heavy is the ram, not this.</summary>
        ThrumShock,
    }

    public static Effect For(Polarity power, Slot slot)
    {
        // Combo and ultimate slots stay empty until a reaction table fills them. They must not fall through to DPH.
        if (slot is Slot.DplCombo or Slot.DphCombo or Slot.EmbodimentUltimate) return Effect.Pending;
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
            return slot switch
            {
                Slot.DualLight => Effect.AquaHeal,
                Slot.DualHeavy => Effect.AquaWall,
                _ => Effect.AquaStream,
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
                Slot.DualLight => Effect.MagneticControl,
                Slot.DualHeavy => Effect.RailGun,
                _ => Effect.ArcFlash,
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
        Effect.AquaStream => "Healing water",
        Effect.AquaHeal => "Water shield",
        Effect.AquaWall => "Bubble dome",
        Effect.IceShard => "Ice shard",
        Effect.FrostBurst => "Range cold",
        Effect.DeepFreeze => "Frost mist",
        Effect.ArcFlash => "Arc flash",
        Effect.MagneticControl => "Magnetic control",
        Effect.RailGun => "Rail gun",
        Effect.ThrumPulse => "Thrum pulse",
        Effect.ThrumShock => "Thrum shockwave",
        _ => "Existing cast",
    };

    /// <summary>B16. Ranged powers stop at spirit.radius. Movement and personal casts do not.</summary>
    public static bool IsRanged(Effect effect) => effect is
        Effect.PyreFireball or Effect.PyreBurst or Effect.PyreMassive
        or Effect.IceShard or Effect.FrostBurst or Effect.DeepFreeze
        or Effect.ArcFlash or Effect.MagneticControl or Effect.RailGun
        or Effect.DrawPull or Effect.DrawLift or Effect.DrawField or Effect.DrawHeavyLift
        or Effect.DawnlightBeam or Effect.DawnlightChargedBeam
        or Effect.AquaStream or Effect.AquaWall
        or Effect.ThrumPulse or Effect.ThrumShock
        or Effect.ExistingSolo;

    /// <summary>Player-facing line. Does not advertise an old pair reaction as what will fire.</summary>
    public static string Summary(Polarity left, Polarity right)
        => $"{Elements.Name(left)} / {Elements.Name(right)}";
}
