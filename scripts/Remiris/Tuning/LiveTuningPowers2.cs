using Remiris.Shared;

namespace Remiris.Tuning;

/// <summary>v6.2.8 PowersTuning2 — remaining power PROTOTYPE keys (no parkour/movement).</summary>
public static partial class LiveTuning
{
    static void RegisterPowerExtras()
    {
        // Shared — status tick + embodied extras + overload impulse
        Add("power.status_tick_interval", "Shared", "Status tick interval", "s", Constants.StatusTickInterval, 0.1f, 3f, 0.05f);
        Add("power.embodied_weapon_bonus", "Shared", "Embodied weapon damage mult", "x", Constants.EmbodiedWeaponBonus, 1f, 3f, 0.05f);
        Add("power.embodied_swing_knockback", "Shared", "Embodied swing knockback", "N·s", Constants.EmbodiedSwingKnockback, 1f, 40f, 0.5f);
        Add("power.sprint_barge_speed", "Shared", "Sprint barge speed", "m/s", Constants.SprintBargeSpeed, 0.5f, 20f, 0.25f);
        Add("power.sprint_barge_radius", "Shared", "Sprint barge radius", "m", Constants.SprintBargeRadius, 0.4f, 5f, 0.05f);
        Add("power.embodied_shock_damage", "Shared", "Embodied shock damage", "", Constants.EmbodiedShockDamage, 0f, 40f, 0.5f);
        Add("power.heavy_knockback_taken", "Shared", "Heavy knockback taken", "x", Constants.HeavyKnockbackTaken, 0.05f, 1f, 0.05f);
        Add("power.player_push_force", "Shared", "Player push force", "N", Constants.PlayerPushForce, 10f, 400f, 5f);
        Add("power.heavy_push_mult", "Shared", "Heavy push mult", "x", Constants.HeavyPushMult, 1f, 10f, 0.25f);
        Add("power.oil_flash_self_damage", "Shared", "Pitch flash self damage", "", Constants.OilFlashSelfDamage, 0f, 40f, 0.5f);
        Add("power.embodied_speed_mult", "Shared", "Embodied speed mult", "x", Constants.EmbodiedSpeedMult, 1f, 3f, 0.05f);
        Add("power.embodied_jump_mult", "Shared", "Embodied jump mult", "x", Constants.EmbodiedJumpMult, 1f, 3f, 0.05f);
        Add("power.embodied_duration", "Shared", "Embodied duration", "s", Constants.EmbodiedDuration, 1f, 60f, 0.5f);
        Add("power.float_gravity_mult", "Shared", "Float gravity mult", "x", Constants.FloatGravityMult, 0.1f, 1f, 0.05f);
        Add("power.float_fall_gravity_mult", "Shared", "Float fall gravity mult", "x", Constants.FloatFallGravityMult, 0.05f, 1f, 0.05f);
        Add("power.float_jump_mult", "Shared", "Float jump mult", "x", Constants.FloatJumpMult, 0.5f, 3f, 0.05f);
        Add("power.overload_dump_impulse", "Shared", "Overload dump impulse", "N·s", Constants.OverloadDumpImpulse, 1f, 100f, 1f);
        Add("power.wall_climb_speed", "Shared", "Embodied wall climb speed", "m/s", Constants.WallClimbSpeed, 1f, 20f, 0.25f);
        Add("power.embodied_swap_overlap", "Shared", "Embodied swap overlap", "s", Constants.EmbodiedSwapOverlap, 0f, 3f, 0.05f);
        Add("power.embodied_release_linger", "Shared", "Embodied release linger", "s", Constants.EmbodiedReleaseLinger, 0f, 5f, 0.05f);

        // Aqua extras + sync placeholders
        Add("aqua.wet_arc_range_mult", "Aqua", "Wet arc range mult", "x", Constants.WetArcRangeMult, 1f, 4f, 0.05f);
        Add("aqua.steam_veil_radius", "Aqua", "Steam Veil radius", "m", Constants.SteamVeilRadius, 1f, 20f, 0.25f);
        Add("aqua.steam_veil_duration", "Aqua", "Steam Veil duration", "s", Constants.SteamVeilDuration, 1f, 30f, 0.5f);
        Add("aqua.steam_veil_scald", "Aqua", "Steam Veil scald/s", "/s", Constants.SteamVeilScaldPerSec, 0f, 20f, 0.5f);
        Add("aqua.black_ice_radius", "Aqua", "Black Ice radius", "m", Constants.BlackIceRadius, 1f, 20f, 0.25f);
        Add("aqua.black_ice_duration", "Aqua", "Black Ice duration", "s", Constants.BlackIceDuration, 1f, 30f, 0.5f);
        Add("aqua.black_ice_slow_mult", "Aqua", "Black Ice slow mult", "x", Constants.BlackIceSlowMult, 0.1f, 1f, 0.05f);
        Add("aqua.black_ice_slip_impulse", "Aqua", "Black Ice slip impulse", "m/s", Constants.BlackIceSlipImpulse, 0.5f, 15f, 0.25f);
        Add("aqua.black_ice_slip_every", "Aqua", "Black Ice slip every", "s", Constants.BlackIceSlipEvery, 0.2f, 5f, 0.05f);
        Add("aqua.conductive_surge_chain_mult", "Aqua", "Conductive Surge chain mult", "x", Constants.ConductiveSurgeChainMult, 1f, 4f, 0.05f);
        Add("aqua.prism_mist_radius", "Aqua", "Prism Mist radius", "m", Constants.PrismMistRadius, 1f, 20f, 0.25f);
        Add("aqua.prism_mist_duration", "Aqua", "Prism Mist duration", "s", Constants.PrismMistDuration, 1f, 20f, 0.5f);
        Add("aqua.maelstrom_radius", "Aqua", "Maelstrom radius", "m", Constants.MaelstromRadius, 1f, 20f, 0.25f);
        Add("aqua.maelstrom_duration", "Aqua", "Maelstrom duration", "s", Constants.MaelstromDuration, 0.5f, 15f, 0.25f);
        Add("aqua.maelstrom_pull", "Aqua", "Maelstrom pull", "m/s", Constants.MaelstromPull, 1f, 30f, 0.25f);
        Add("aqua.breaker_wave_radius", "Aqua", "Breaker Wave radius", "m", Constants.BreakerWaveRadius, 1f, 20f, 0.25f);
        Add("aqua.breaker_wave_push", "Aqua", "Breaker Wave push", "m/s", Constants.BreakerWavePush, 1f, 30f, 0.25f);
        Add("aqua.breaker_wave_damage", "Aqua", "Breaker Wave damage", "", Constants.BreakerWaveDamage, 0f, 40f, 0.5f);

        // Hoarfrost / thermal status
        Add("hoarfrost.heated_duration", "Hoarfrost", "Heated duration", "s", Constants.HeatedDuration, 1f, 60f, 0.5f);
        Add("hoarfrost.smolder_duration", "Hoarfrost", "Smolder duration", "s", Constants.SmolderDuration, 1f, 60f, 0.5f);
        Add("hoarfrost.chilled_duration", "Hoarfrost", "Chilled duration", "s", Constants.ChilledDuration, 1f, 60f, 0.5f);
        Add("hoarfrost.frozen_duration", "Hoarfrost", "Frozen duration", "s", Constants.FrozenDuration, 1f, 60f, 0.5f);
        Add("hoarfrost.steam_duration", "Hoarfrost", "Steam duration", "s", Constants.SteamDuration, 0.5f, 30f, 0.25f);
        Add("hoarfrost.frozen_slow_mult", "Hoarfrost", "Frozen slow mult", "x", Constants.FrozenSlowMult, 0.1f, 1f, 0.05f);
        Add("hoarfrost.frozen_linear_damp", "Hoarfrost", "Frozen linear damp", "", Constants.FrozenLinearDamp, 0f, 30f, 0.5f);

        // Pyre extras
        Add("pyre.heat_aura_tick", "Pyre", "Heat aura tick", "s", Constants.HeatAuraTick, 0.1f, 3f, 0.05f);
        Add("pyre.heat_trail_interval", "Pyre", "Heat trail interval", "s", Constants.HeatTrailInterval, 0.05f, 2f, 0.05f);
        Add("pyre.heat_trail_life", "Pyre", "Heat trail life", "s", Constants.HeatTrailLife, 0.2f, 10f, 0.1f);
        Add("pyre.heat_aura_warm_rate", "Pyre", "Heat aura warm rate", "°C/s", Constants.HeatAuraWarmRate, 0.2f, 10f, 0.1f);
        Add("pyre.explosion_push_min", "Pyre", "Explosion push (tap)", "m/s", Constants.ExplosionPushMin, 0f, 40f, 0.5f);
        Add("pyre.explosion_push_max", "Pyre", "Explosion push (full)", "m/s", Constants.ExplosionPushMax, 1f, 60f, 0.5f);

        // Volt extras
        Add("volt.arc_max_hops", "Volt", "Arc max hops", "", Constants.ArcMaxHops, 1f, 20f, 1f, "int");
        Add("volt.stun_duration", "Volt", "Stun duration", "s", Constants.StunDuration, 0.2f, 10f, 0.1f);

        // Draw extras
        Add("draw.grav_g", "Draw", "Grav G'", "", Constants.GravG, 5f, 200f, 1f);
        Add("draw.grav_duration", "Draw", "Grav duration", "s", Constants.GravDuration, 0.5f, 20f, 0.25f);
        Add("draw.hill_operator_tax", "Draw", "Hill operator tax", "x", Constants.HillOperatorTax, 0f, 3f, 0.05f);

        // Dawnlight extras
        Add("dawnlight.flare_duration", "Dawnlight", "Flare duration", "s", Constants.FlareDuration, 0.5f, 30f, 0.25f);
        Add("dawnlight.dazzled_duration", "Dawnlight", "Dazzled duration", "s", Constants.DazzledDuration, 0.5f, 30f, 0.25f);
        Add("dawnlight.revealed_duration", "Dawnlight", "Revealed duration", "s", Constants.RevealedDuration, 0.5f, 60f, 0.5f);
        Add("dawnlight.careless_sight_penalty", "Dawnlight", "Careless sight penalty", "s", Constants.CarelessSightPenalty, 0f, 10f, 0.1f);

        // Thrum extras + bound/detuned (Resonance)
        Add("thrum.shroud_duration", "Thrum", "Shroud field duration", "s", Constants.ShroudDuration, 0.5f, 30f, 0.25f);
        Add("thrum.shrouded_duration", "Thrum", "Shrouded status duration", "s", Constants.ShroudedDuration, 0.2f, 10f, 0.1f);
        Add("thrum.blast_push_min", "Thrum", "Blast push (tap)", "m/s", Constants.BlastPushMin, 0f, 40f, 0.5f);
        Add("thrum.blast_push_max", "Thrum", "Blast push (full)", "m/s", Constants.BlastPushMax, 1f, 60f, 0.5f);
        Add("thrum.bound_duration", "Thrum", "Bound duration", "s", Constants.BoundDuration, 1f, 60f, 0.5f);
        Add("thrum.detuned_duration", "Thrum", "Detuned duration", "s", Constants.DetunedDuration, 1f, 60f, 0.5f);
        Add("thrum.conduit_ring_interval", "Thrum", "Conduit ring interval", "s", Constants.ConduitRingInterval, 0.5f, 15f, 0.25f);
        Add("thrum.conduit_ring_radius", "Thrum", "Conduit ring radius", "m", Constants.ConduitRingRadius, 0.5f, 20f, 0.25f);
        Add("thrum.conduit_ring_impulse", "Thrum", "Conduit ring impulse", "N·s", Constants.ConduitRingImpulse, 1f, 60f, 0.5f);
        Add("thrum.conduit_player_knockback", "Thrum", "Conduit player knockback", "m/s", Constants.ConduitPlayerKnockback, 0f, 30f, 0.25f);
        Add("thrum.conduit_ring_damage", "Thrum", "Conduit ring damage", "", Constants.ConduitRingDamage, 0f, 40f, 0.5f);

        // Syncs extras
        Add("sync.mist_duration_min", "Syncs", "Mist duration (tap)", "s", Constants.MistDurationMin, 0.5f, 30f, 0.25f);
        Add("sync.mist_duration_max", "Syncs", "Mist duration (full)", "s", Constants.MistDurationMax, 1f, 60f, 0.25f);
        Add("sync.mist_visibility", "Syncs", "Mist visibility", "x", Constants.MistVisibility, 0.05f, 1f, 0.05f);
        Add("sync.mist_see_through", "Syncs", "Mist see-through", "m", Constants.MistSeeThrough, 0.5f, 15f, 0.25f);
        Add("sync.bolt_targets_min", "Syncs", "Bolt targets (tap)", "", Constants.BoltTargetsMin, 1f, 20f, 1f, "int");
        Add("sync.bolt_targets_max", "Syncs", "Bolt targets (full)", "", Constants.BoltTargetsMax, 1f, 30f, 1f, "int");
        Add("sync.lightning_strike_damage_min", "Syncs", "Lightning Strike dmg (tap)", "", Constants.LightningStrikeDamageMin, 0f, 200f, 1f);
        Add("sync.lightning_strike_damage_max", "Syncs", "Lightning Strike dmg (full)", "", Constants.LightningStrikeDamageMax, 0f, 300f, 1f);
        Add("sync.lightning_strike_splash", "Syncs", "Lightning Strike splash", "m", Constants.LightningStrikeSplash, 0.5f, 15f, 0.25f);
        Add("sync.lightning_strike_splash_mult", "Syncs", "Lightning Strike splash mult", "x", Constants.LightningStrikeSplashMult, 0.05f, 1f, 0.05f);
        Add("sync.repel_impulse_min", "Syncs", "Repel impulse (tap)", "N·s", Constants.RepelImpulseMin, 1f, 80f, 1f);
        Add("sync.repel_impulse_max", "Syncs", "Repel impulse (full)", "N·s", Constants.RepelImpulseMax, 5f, 120f, 1f);
    }
}
