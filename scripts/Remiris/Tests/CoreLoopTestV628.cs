using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v6.2.8 PowersTuning2 — remaining power keys live.</summary>
public partial class CoreLoopTest
{
    static readonly (string key, float expect)[] NewKeys =
    {
        ("power.status_tick_interval", Constants.StatusTickInterval),
        ("power.embodied_weapon_bonus", Constants.EmbodiedWeaponBonus),
        ("power.embodied_swing_knockback", Constants.EmbodiedSwingKnockback),
        ("power.sprint_barge_speed", Constants.SprintBargeSpeed),
        ("power.sprint_barge_radius", Constants.SprintBargeRadius),
        ("power.embodied_shock_damage", Constants.EmbodiedShockDamage),
        ("power.heavy_knockback_taken", Constants.HeavyKnockbackTaken),
        ("power.player_push_force", Constants.PlayerPushForce),
        ("power.heavy_push_mult", Constants.HeavyPushMult),
        ("power.oil_flash_self_damage", Constants.OilFlashSelfDamage),
        ("power.embodied_speed_mult", Constants.EmbodiedSpeedMult),
        ("power.embodied_jump_mult", Constants.EmbodiedJumpMult),
        ("power.embodied_duration", Constants.EmbodiedDuration),
        ("power.float_gravity_mult", Constants.FloatGravityMult),
        ("power.float_fall_gravity_mult", Constants.FloatFallGravityMult),
        ("power.float_jump_mult", Constants.FloatJumpMult),
        ("power.overload_dump_impulse", Constants.OverloadDumpImpulse),
        ("power.wall_climb_speed", Constants.WallClimbSpeed),
        ("power.embodied_swap_overlap", Constants.EmbodiedSwapOverlap),
        ("power.embodied_release_linger", Constants.EmbodiedReleaseLinger),
        ("aqua.wet_arc_range_mult", Constants.WetArcRangeMult),
        ("aqua.steam_veil_radius", Constants.SteamVeilRadius),
        ("aqua.steam_veil_duration", Constants.SteamVeilDuration),
        ("aqua.steam_veil_scald", Constants.SteamVeilScaldPerSec),
        ("aqua.black_ice_radius", Constants.BlackIceRadius),
        ("aqua.black_ice_duration", Constants.BlackIceDuration),
        ("aqua.black_ice_slow_mult", Constants.BlackIceSlowMult),
        ("aqua.black_ice_slip_impulse", Constants.BlackIceSlipImpulse),
        ("aqua.black_ice_slip_every", Constants.BlackIceSlipEvery),
        ("aqua.conductive_surge_chain_mult", Constants.ConductiveSurgeChainMult),
        ("aqua.prism_mist_radius", Constants.PrismMistRadius),
        ("aqua.prism_mist_duration", Constants.PrismMistDuration),
        ("aqua.maelstrom_radius", Constants.MaelstromRadius),
        ("aqua.maelstrom_duration", Constants.MaelstromDuration),
        ("aqua.maelstrom_pull", Constants.MaelstromPull),
        ("aqua.breaker_wave_radius", Constants.BreakerWaveRadius),
        ("aqua.breaker_wave_push", Constants.BreakerWavePush),
        ("aqua.breaker_wave_damage", Constants.BreakerWaveDamage),
        ("hoarfrost.heated_duration", Constants.HeatedDuration),
        ("hoarfrost.smolder_duration", Constants.SmolderDuration),
        ("hoarfrost.chilled_duration", Constants.ChilledDuration),
        ("hoarfrost.frozen_duration", Constants.FrozenDuration),
        ("hoarfrost.steam_duration", Constants.SteamDuration),
        ("hoarfrost.frozen_slow_mult", Constants.FrozenSlowMult),
        ("hoarfrost.frozen_linear_damp", Constants.FrozenLinearDamp),
        ("pyre.heat_aura_tick", Constants.HeatAuraTick),
        ("pyre.heat_trail_interval", Constants.HeatTrailInterval),
        ("pyre.heat_trail_life", Constants.HeatTrailLife),
        ("pyre.heat_aura_warm_rate", Constants.HeatAuraWarmRate),
        ("pyre.explosion_push_min", Constants.ExplosionPushMin),
        ("pyre.explosion_push_max", Constants.ExplosionPushMax),
        ("volt.arc_max_hops", Constants.ArcMaxHops),
        ("volt.stun_duration", Constants.StunDuration),
        ("draw.grav_g", Constants.GravG),
        ("draw.grav_duration", Constants.GravDuration),
        ("draw.hill_operator_tax", Constants.HillOperatorTax),
        ("dawnlight.flare_duration", Constants.FlareDuration),
        ("dawnlight.dazzled_duration", Constants.DazzledDuration),
        ("dawnlight.revealed_duration", Constants.RevealedDuration),
        ("dawnlight.careless_sight_penalty", Constants.CarelessSightPenalty),
        ("thrum.shroud_duration", Constants.ShroudDuration),
        ("thrum.shrouded_duration", Constants.ShroudedDuration),
        ("thrum.blast_push_min", Constants.BlastPushMin),
        ("thrum.blast_push_max", Constants.BlastPushMax),
        ("thrum.bound_duration", Constants.BoundDuration),
        ("thrum.detuned_duration", Constants.DetunedDuration),
        ("thrum.conduit_ring_interval", Constants.ConduitRingInterval),
        ("thrum.conduit_ring_radius", Constants.ConduitRingRadius),
        ("thrum.conduit_ring_impulse", Constants.ConduitRingImpulse),
        ("thrum.conduit_player_knockback", Constants.ConduitPlayerKnockback),
        ("thrum.conduit_ring_damage", Constants.ConduitRingDamage),
        ("sync.mist_duration_min", Constants.MistDurationMin),
        ("sync.mist_duration_max", Constants.MistDurationMax),
        ("sync.mist_visibility", Constants.MistVisibility),
        ("sync.mist_see_through", Constants.MistSeeThrough),
        ("sync.bolt_targets_min", Constants.BoltTargetsMin),
        ("sync.bolt_targets_max", Constants.BoltTargetsMax),
        ("sync.lightning_strike_damage_min", Constants.LightningStrikeDamageMin),
        ("sync.lightning_strike_damage_max", Constants.LightningStrikeDamageMax),
        ("sync.lightning_strike_splash", Constants.LightningStrikeSplash),
        ("sync.lightning_strike_splash_mult", Constants.LightningStrikeSplashMult),
        ("sync.repel_impulse_min", Constants.RepelImpulseMin),
        ("sync.repel_impulse_max", Constants.RepelImpulseMax),
    };

    async Task V628PowersTuning2Tests()
    {
        LiveTuning.ResetToDefaults("reset");
        await Frames(1);

        int miss = 0; string log = "";
        foreach (var (key, expect) in NewKeys)
        {
            if (!LiveTuning.Has(key)) { miss++; log += $"missing {key}; "; continue; }
            if (!Mathf.IsEqualApprox(LiveTuning.DefaultOf(key), expect))
            { miss++; log += $"{key} def={LiveTuning.DefaultOf(key)} expect={expect}; "; }
        }
        Check(miss == 0, "v6.2.8 T1 every new power key default equals the old Constants value",
            $"n={NewKeys.Length} miss={miss} {log}", "debug");

        // T2 live-apply a few reads
        LiveTuning.Set("pyre.explosion_push_max", 20f, "menu");
        LiveTuning.Set("sync.mist_duration_max", 14f, "menu");
        LiveTuning.Set("volt.arc_max_hops", 7f, "menu");
        LiveTuning.Set("draw.grav_g", 80f, "menu");
        LiveTuning.Set("power.embodied_weapon_bonus", 1.8f, "menu");
        LiveTuning.Set("hoarfrost.frozen_duration", 9f, "menu");
        bool t2 = Mathf.IsEqualApprox(LiveTuning.ExplosionPushMax, 20f)
                  && Mathf.IsEqualApprox(LiveTuning.MistDurationMax, 14f)
                  && LiveTuning.ArcMaxHops == 7
                  && Mathf.IsEqualApprox(LiveTuning.GravG, 80f)
                  && Mathf.IsEqualApprox(LiveTuning.EmbodiedWeaponBonus, 1.8f)
                  && Mathf.IsEqualApprox(StatusRules.Lookup(StatusIds.Frozen).Duration, 9f);
        Check(t2, "v6.2.8 T2 Set applies live to getters + StatusRules.Lookup",
            $"push={LiveTuning.ExplosionPushMax} mist={LiveTuning.MistDurationMax} hops={LiveTuning.ArcMaxHops} G={LiveTuning.GravG} weap={LiveTuning.EmbodiedWeaponBonus} frozen={StatusRules.Lookup(StatusIds.Frozen).Duration}", "debug");

        // T3 export includes new keys when changed
        string export = LiveTuning.BuildExportJson("DebugRoom");
        bool t3 = export.Contains("pyre.explosion_push_max") && export.Contains("sync.mist_duration_max")
                  && export.Contains("volt.arc_max_hops") && export.Contains("draw.grav_g")
                  && !export.Contains("lockon.range");
        Check(t3, "v6.2.8 T3 Export JSON includes changed new power keys only",
            export.Replace("\n", " | ").Substring(0, System.Math.Min(500, export.Length)), "debug");

        LiveTuning.ResetToDefaults("reset");
        Check(GameTitle.Build.StartsWith("WS0+") && GameTitle.Build.Length == 11, "v7.3 GameTitle.Build is v7.3", GameTitle.Build, "debug");
        await Frames(1);
    }
}
