namespace Remiris.Tuning;

/// <summary>Tier 1 chemistry and morale. Every value is PROVISIONAL until Moddz locks it.</summary>
public static partial class LiveTuning
{
    static void RegisterTier1()
    {
        Add("status.wet_open_s", "Status", "Wet dries in the open", "s", 20f, 1f, 120f, 1f, "PROVISIONAL. Wet until dried.");
        Add("status.wet_noise", "Status", "Wet footstep noise", "x", 1.2f, 1f, 3f, 0.05f, "PROVISIONAL.");
        Add("status.frozen_move", "Status", "Frozen move", "x", 0.5f, 0.1f, 1f, 0.05f, "PROVISIONAL.");
        Add("status.frozen_windup", "Status", "Frozen attack windup", "x", 1.5f, 1f, 3f, 0.05f, "PROVISIONAL.");
        Add("status.frozen_shatter_damage", "Status", "Frozen shatter damage", "x", 1.5f, 1f, 3f, 0.05f, "PROVISIONAL. Heavy hit.");
        Add("status.frozen_shatter_posture", "Status", "Frozen shatter posture", "x", 2f, 1f, 4f, 0.1f, "PROVISIONAL.");
        Add("status.shock_per_stack", "Status", "Shock damage per charge", "x", 0.10f, 0f, 1f, 0.01f, "PROVISIONAL.");
        Add("status.conduct_radius", "Status", "Wet conduct radius", "m", 3f, 0.5f, 12f, 0.25f, "PROVISIONAL.");
        Add("status.conduct_hosts", "Status", "Wet conduct hosts", "", 4f, 1f, 8f, 1f, "PROVISIONAL. One pass per hit.");
        Add("status.pair_stun_s", "Status", "Pair stun", "s", 1.5f, 0.2f, 5f, 0.1f, "PROVISIONAL.");
        Add("field.lamp_fuse_s", "Field", "Lamp fuse", "s", 3f, 0.2f, 10f, 0.1f, "PROVISIONAL. Pyre relight.");
        Add("field.vfx_cap", "Field", "Status VFX cap", "", 12f, 1f, 32f, 1f, "PROVISIONAL.");
        Add("field.steam_cap", "Field", "Steam volume cap", "", 4f, 1f, 12f, 1f, "PROVISIONAL.");
        Add("morale.step", "Morale", "Numbers step", "", 0f, 0f, 20f, 0.5f, "PROVISIONAL. Default 0 so the ratio term is off. Proposed 5 is not enabled.");
        Add("morale.tick_hz", "Morale", "Morale tick", "Hz", 4f, 1f, 10f, 1f, "PROVISIONAL.");
        Add("morale.shaken_spacing", "Morale", "Shaken attack spacing", "x", Remiris.Shared.Constants.MoraleShakenSpacing, 1f, 3f, 0.05f, "PROTOTYPE [GUESS]. Cooldown multiplier while Shaken.");
        Add("morale.ally_death", "Morale", "Ally death penalty", "", Remiris.Shared.Constants.MoraleAllyDeathPenalty, 0f, 60f, 1f, "PROTOTYPE [GUESS]. Not for a Warden (its own event).");
        Add("morale.ally_death_radius", "Morale", "Ally death radius", "m", Remiris.Shared.Constants.MoraleAllyDeathRadius, 2f, 30f, 0.5f, "PROTOTYPE [GUESS].");
        Add("morale.burn_per_s", "Morale", "Burning drain", "/s", Remiris.Shared.Constants.MoraleBurnPerSecond, 0f, 30f, 0.5f, "PROTOTYPE [GUESS].");
        Add("morale.recover_delay", "Morale", "Recovery delay", "s", Remiris.Shared.Constants.MoraleRecoverDelay, 0f, 30f, 0.5f, "PROTOTYPE [GUESS]. Nobody within 12 m for this long.");
        Add("morale.recover_per_s", "Morale", "Recovery rate", "/s", Remiris.Shared.Constants.MoraleRecoverPerSecond, 0f, 20f, 0.5f, "PROTOTYPE [GUESS].");
        Add("hints.fails", "Hints", "Stuck after game overs", "", Remiris.Shared.Constants.StuckHintFails, 1f, 10f, 1f, "PROTOTYPE [GUESS] (offload 8.10). Game overs since the last checkpoint.");
        Add("hints.minutes", "Hints", "Stuck after minutes", "min", Remiris.Shared.Constants.StuckHintMinutes, 0.5f, 20f, 0.5f, "PROTOTYPE [GUESS] (offload 8.10). Minutes since the last checkpoint.");
    }
}
