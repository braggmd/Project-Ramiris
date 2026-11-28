using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Tests;

/// <summary>v6.2.6 PowersTuning — power keys in LiveTuning, F3 Powers tab, live gameplay reads.</summary>
public partial class CoreLoopTest
{
    async Task V626PowersTuningTests()
    {
        LiveTuning.ResetToDefaults("reset");
        await Frames(2);

        // T1 — every power key default equals the old Constants value
        var pairs = new (string key, float expect)[]
        {
            ("power.charge_time", Constants.PolarityChargeTime),
            ("power.tap_potency", Constants.TapPotency),
            ("power.full_potency", Constants.FullPotency),
            ("power.energy_max", Constants.EnergyMax),
            ("power.energy_regen", Constants.EnergyRegen),
            ("power.embodied_cost", Constants.EmbodiedEnergyCost),
            ("power.overload_dump_radius", Constants.OverloadDumpRadius),
            ("power.overload_dump_damage", Constants.OverloadDumpDamage),
            ("range.kinetic", Constants.KineticRange),
            ("range.thermal", Constants.ThermalRange),
            ("range.gravitic", Constants.GraviticRange),
            ("range.radiant", Constants.RadiantRange),
            ("aqua.range", Constants.AquaRange),
            ("aqua.spray_radius", Constants.AquaSprayRadius),
            ("aqua.damage_min", Constants.AquaDamageMin),
            ("aqua.damage_max", Constants.AquaDamageMax),
            ("aqua.push_min", Constants.AquaPushMin),
            ("aqua.push_max", Constants.AquaPushMax),
            ("hoarfrost.frost_dps_chilled", Constants.FrostDpsChilled),
            ("hoarfrost.frost_dps_frozen", Constants.FrostDpsFrozen),
            ("hoarfrost.thermal_steps_min", Constants.ThermalStepsMin),
            ("hoarfrost.thermal_steps_max", Constants.ThermalStepsMax),
            ("pyre.burn_duration", Constants.BurnDuration),
            ("pyre.burn_dps", Constants.BurnDamagePerSecond),
            ("pyre.burn_spread_radius", Constants.BurnSpreadRadius),
            ("pyre.heat_aura_radius", Constants.HeatAuraRadius),
            ("pyre.explosion_radius_min", Constants.ExplosionRadiusMin),
            ("pyre.explosion_radius_max", Constants.ExplosionRadiusMax),
            ("pyre.explosion_damage_min", Constants.ExplosionDamageMin),
            ("pyre.explosion_damage_max", Constants.ExplosionDamageMax),
            ("volt.shock_damage_min", Constants.ShockDamageMin),
            ("volt.shock_damage_max", Constants.ShockDamageMax),
            ("volt.charge_max_stacks", Constants.ChargeMaxStacks),
            ("volt.charged_duration", Constants.ChargedDuration),
            ("volt.spark_dps_stack", Constants.SparkDamagePerStack),
            ("volt.arc_range", Constants.ArcRange),
            ("draw.grav_mu_min", Constants.GravMuMin),
            ("draw.grav_mu_max", Constants.GravMuMax),
            ("draw.grav_radius", Constants.GravRadius),
            ("draw.grav_core_radius", Constants.GravCoreRadius),
            ("draw.collapse_radius_min", Constants.CollapseRadiusMin),
            ("draw.collapse_radius_max", Constants.CollapseRadiusMax),
            ("draw.collapse_phase_min", Constants.CollapsePhaseMin),
            ("draw.collapse_phase_max", Constants.CollapsePhaseMax),
            ("dawnlight.heal_min", Constants.HealMin),
            ("dawnlight.heal_max", Constants.HealMax),
            ("dawnlight.heal_radius", Constants.HealRadius),
            ("dawnlight.flare_radius", Constants.FlareRadius),
            ("dawnlight.light_speed_mult", Constants.LightSpeedMult),
            ("dawnlight.light_jump_mult", Constants.LightJumpMult),
            ("thrum.shroud_radius", Constants.ShroudRadius),
            ("thrum.kinetic_impulse_min", Constants.KineticImpulseMin),
            ("thrum.kinetic_impulse_max", Constants.KineticImpulseMax),
            ("thrum.blast_damage_min", Constants.BlastDamageMin),
            ("thrum.blast_damage_max", Constants.BlastDamageMax),
            ("sync.light_dual_hold", Constants.LightSyncMaxDualHold),
            ("sync.both_hands_window", Remiris.Field.PolarityCaster.DualWindow),
            ("sync.placeholder_heavy_scale", Constants.PlaceholderHeavyScale),
            ("sync.bolt_damage_min", Constants.BoltDamageMin),
            ("sync.bolt_damage_max", Constants.BoltDamageMax),
            ("sync.bolt_chain_min", Constants.BoltChainMin),
            ("sync.bolt_chain_max", Constants.BoltChainMax),
            ("sync.teleport_min", Constants.TeleportMin),
            ("sync.mist_radius_min", Constants.MistRadiusMin),
            ("sync.mist_radius_max", Constants.MistRadiusMax),
        };
        bool t1 = true; string miss = "";
        foreach (var (key, expect) in pairs)
        {
            if (!LiveTuning.Has(key)) { t1 = false; miss += $"missing:{key} "; continue; }
            if (!Mathf.IsEqualApprox(LiveTuning.DefaultOf(key), expect))
            { t1 = false; miss += $"{key} def={LiveTuning.DefaultOf(key)} expect={expect}; "; }
        }
        Check(t1, "v6.2.6 T1 every power key default equals the old Constants value", $"n={pairs.Length} {miss}", "debug");

        // T2 — slider / Set applies live to gameplay getters + clamping
        LiveTuning.Set("power.energy_regen", 12f, "menu");
        LiveTuning.Set("range.radiant", 99f, "menu"); // clamp to max 150, within range
        LiveTuning.Set("aqua.damage_max", 999f, "menu"); // clamp to max
        LiveTuning.Set("volt.charge_max_stacks", 0f, "menu"); // clamp to min 1
        bool t2 = Mathf.IsEqualApprox(LiveTuning.EnergyRegen, 12f)
               && Mathf.IsEqualApprox(LiveTuning.RadiantRange, 99f)
               && Mathf.IsEqualApprox(LiveTuning.AquaDamageMax, LiveTuning.Meta("aqua.damage_max").Max)
               && LiveTuning.ChargeMaxStacks == 1
               && Mathf.IsEqualApprox(Remiris.Field.PolarityCaster.RangeOf(Polarity.Aqua), LiveTuning.AquaRange)
               && Mathf.IsEqualApprox(Remiris.Field.PolarityCaster.Potency(1f), LiveTuning.FullPotency);
        Check(t2, "v6.2.6 T2 Set applies live to gameplay reads and clamps",
            $"regen={LiveTuning.EnergyRegen} radiant={LiveTuning.RadiantRange} aquaMax={LiveTuning.AquaDamageMax} stacks={LiveTuning.ChargeMaxStacks} aquaRange={Remiris.Field.PolarityCaster.RangeOf(Polarity.Aqua)} pot={Remiris.Field.PolarityCaster.Potency(1f)}",
            "debug");

        // T3 — reset-to-default
        LiveTuning.Reset("power.energy_regen", "menu");
        LiveTuning.Reset("aqua.damage_max", "menu");
        bool t3 = !LiveTuning.IsChanged("power.energy_regen")
               && Mathf.IsEqualApprox(LiveTuning.EnergyRegen, Constants.EnergyRegen)
               && Mathf.IsEqualApprox(LiveTuning.AquaDamageMax, Constants.AquaDamageMax);
        Check(t3, "v6.2.6 T3 Reset returns power keys to Constants defaults",
            $"regen={LiveTuning.EnergyRegen} aquaMax={LiveTuning.AquaDamageMax}", "debug");

        // T4 — export deltas include power keys
        LiveTuning.ResetToDefaults("reset");
        LiveTuning.Set("power.charge_time", 1.5f, "menu", "powers tune");
        LiveTuning.Set("dawnlight.heal_max", 40f, "menu");
        LiveTuning.Set("sync.bolt_damage_max", 70f, "world:powers");
        string export = LiveTuning.BuildExportText("DebugRoom");
        bool t4 = export.Contains("power.charge_time") && export.Contains("dawnlight.heal_max")
               && export.Contains("sync.bolt_damage_max") && export.Contains("[menu]") && export.Contains("[world:powers]");
        Check(t4, "v6.2.6 T4 Export deltas include power keys with source tags", export.Replace("\n", " | "), "debug");

        // T5 — F3 / OpenPowers shows Powers tab (only power categories)
        P.TuningUi?.Close();
        P.ToggleTuningPowers();
        await Frames(3);
        bool open = P.TuningOpen && P.TuningUi.PowersMode;
        // Simulate InputActions.TuningPowers exists and is keyboard-bound (no pad)
        bool action = InputMap.HasAction(InputActions.TuningPowers)
                   && InputMap.ActionGetEvents(InputActions.TuningPowers).OfType<InputEventKey>().Any()
                   && !InputMap.ActionGetEvents(InputActions.TuningPowers).OfType<InputEventJoypadButton>().Any()
                   && !InputMap.ActionGetEvents(InputActions.TuningPowers).OfType<InputEventJoypadMotion>().Any();
        P.TuningUi?.Close();
        Check(open && action, "v6.2.6 T5 F3 TuningPowers opens Powers tab (keyboard only, no pad)",
            $"open={open} powersMode={P.TuningUi?.PowersMode} action={action}", "debug");

        // T6 — build string
        Check(GameTitle.Build.StartsWith("WS0+") && GameTitle.Build.Length == 11, "v7.3 GameTitle.Build is v7.3", GameTitle.Build, "debug");

        // T7 — Burn / Charged Lookup live
        LiveTuning.Set("pyre.burn_duration", 3f, "menu");
        LiveTuning.Set("volt.charge_max_stacks", 5f, "menu");
        var burn = Remiris.World.StatusRules.Lookup(Remiris.World.StatusIds.Burn);
        var charged = Remiris.World.StatusRules.Lookup(Remiris.World.StatusIds.Charged);
        bool t7 = Mathf.IsEqualApprox(burn.Duration, 3f) && charged.MaxStacks == 5;
        Check(t7, "v6.2.6 T7 StatusRules.Lookup reads live Burn duration and Charge max stacks",
            $"burn={burn.Duration} stacks={charged.MaxStacks}", "debug");

        LiveTuning.ResetToDefaults("reset");
        await Frames(1);
    }
}
