using Remiris.Shared;

namespace Remiris.Tuning;

/// <summary>v6.2.6/6.2.8 PowersTuning — power / range / sync keys registered into LiveTuning.</summary>
public static partial class LiveTuning
{
    static void RegisterPowerBuiltins()
    {
        // Shared
        Add("power.charge_time", "Shared", "Polarity charge time", "s", Constants.PolarityChargeTime, 0.2f, 3.0f, 0.05f);
        Add("power.tap_potency", "Shared", "Tap potency", "x", Constants.TapPotency, 0.1f, 1.0f, 0.05f);
        Add("power.full_potency", "Shared", "Full-charge potency", "x", Constants.FullPotency, 0.5f, 2.5f, 0.05f);
        Add("power.energy_max", "Shared", "Energy max", "", Constants.EnergyMax, 20f, 300f, 5f);
        Add("power.energy_regen", "Shared", "Energy regen", "/s", Constants.EnergyRegen, 0f, 30f, 0.5f, "Dead slider. Live regen is ramiris.regen_percent.", hidden: true);
        Add("power.embodied_cost", "Shared", "Embodied energy cost", "", Constants.EmbodiedEnergyCost, 0f, 50f, 1f);
        Add("power.overload_dump_radius", "Shared", "Overload dump radius", "m", Constants.OverloadDumpRadius, 1f, 20f, 0.5f);
        Add("power.overload_dump_damage", "Shared", "Overload dump damage", "", Constants.OverloadDumpDamage, 0f, 100f, 1f);
        Add("power.dual_damage", "Dual power", "Same-power damage", "x", Constants.DualPowerDamage, 1f, 2f, 0.01f, "PROTOTYPE. +10% when both hands have the same power equipped, including a normal equip and the dual-wield toggle. Two different powers stay at 1.");

        // Ranges
        Add("range.kinetic", "Ranges", "Kinetic range", "m", Constants.KineticRange, 5f, 80f, 1f);
        Add("range.thermal", "Ranges", "Thermal range", "m", Constants.ThermalRange, 5f, 80f, 1f);
        Add("range.gravitic", "Ranges", "Gravitic range", "m", Constants.GraviticRange, 5f, 100f, 1f);
        Add("range.radiant", "Ranges", "Radiant range", "m", Constants.RadiantRange, 10f, 150f, 1f);

        // Aqua
        Add("aqua.range", "Aqua", "Aqua range", "m", Constants.AquaRange, 3f, 40f, 0.5f);
        Add("aqua.spray_radius", "Aqua", "Aqua spray radius", "m", Constants.AquaSprayRadius, 0.4f, 8f, 0.1f);
        Add("aqua.damage_min", "Aqua", "Aqua damage (tap)", "", Constants.AquaDamageMin, 0f, 40f, 0.5f);
        Add("aqua.damage_max", "Aqua", "Aqua damage (full)", "", Constants.AquaDamageMax, 0f, 80f, 0.5f);
        Add("aqua.push_min", "Aqua", "Aqua push (tap)", "m/s", Constants.AquaPushMin, 0f, 20f, 0.25f);
        Add("aqua.push_max", "Aqua", "Aqua push (full)", "m/s", Constants.AquaPushMax, 0f, 30f, 0.25f);

        // Hoarfrost
        Add("hoarfrost.shard_speed", "Hoarfrost", "Ice shard speed", "m/s", Constants.HoarfrostShardSpeed, 10f, 160f, 1f, "PROTOTYPE. Mirrors the fireball.");
        Add("hoarfrost.impact_min", "Hoarfrost", "Shard hit (tap)", "", Constants.HoarfrostImpactMin, 0f, 80f, 1f, "PROTOTYPE.");
        Add("hoarfrost.impact_max", "Hoarfrost", "Shard hit (full)", "", Constants.HoarfrostImpactMax, 0f, 120f, 1f, "PROTOTYPE.");
        Add("hoarfrost.splash_charge", "Hoarfrost", "Shard splash above", "", Constants.HoarfrostSplashCharge, 0.5f, 0.99f, 0.01f, "PROTOTYPE. Charge fraction.");
        Add("hoarfrost.splash_radius", "Hoarfrost", "Shard splash radius", "m", Constants.HoarfrostSplashRadius, 0.5f, 6f, 0.1f, "PROTOTYPE.");
        Add("hoarfrost.splash_damage", "Hoarfrost", "Shard splash damage", "", Constants.HoarfrostSplashDamage, 0f, 40f, 1f, "PROTOTYPE.");
        Add("hoarfrost.flame_seconds", "Hoarfrost", "Frost thrower", "s", Constants.HoarfrostFlameSeconds, 0.5f, 12f, 0.1f, "PROTOTYPE. Stops here even if held.");
        Add("hoarfrost.flame_range", "Hoarfrost", "Frost thrower range", "m", Constants.HoarfrostFlameRange, 2f, 24f, 0.5f, "PROTOTYPE.");
        Add("hoarfrost.flame_pool_percent", "Hoarfrost", "Frost thrower cost", "%/s", Constants.HoarfrostFlamePoolPercent, 0f, 40f, 0.5f, "PROTOTYPE. Percent of the Ramiris pool per second.");
        Add("hoarfrost.flame_tick", "Hoarfrost", "Frost thrower tick", "s", Constants.HoarfrostFlameTick, 0.05f, 1f, 0.05f, "PROTOTYPE.");
        Add("hoarfrost.flame_damage", "Hoarfrost", "Frost thrower damage", "", Constants.HoarfrostFlameDamage, 0f, 30f, 0.5f, "PROTOTYPE per tick.");
        Add("hoarfrost.cold_radius", "Hoarfrost", "Cold wave radius", "m", Constants.HoarfrostColdRadius, 2f, 24f, 0.5f, "PROTOTYPE. Mirrors the heat wave.");
        Add("hoarfrost.cold_life", "Hoarfrost", "Cold wave life", "s", Constants.HoarfrostColdLife, 0.5f, 20f, 0.1f, "PROTOTYPE.");
        Add("hoarfrost.cold_rate", "Hoarfrost", "Cold wave rate", "", Constants.HoarfrostColdRate, 0.05f, 2f, 0.05f, "PROTOTYPE. Times conductivity / capacity, toward cold.");
        Add("hoarfrost.freeze_at", "Hoarfrost", "Freeze at", "", Constants.HoarfrostFreezeAt, 0.1f, 1f, 0.05f, "PROTOTYPE. Signed heat. Wet freezes at half of this.");
        Add("hoarfrost.frost_dps_chilled", "Hoarfrost", "Frost DPS (chilled)", "/s", Constants.FrostDpsChilled, 0f, 30f, 0.5f);
        Add("hoarfrost.frost_dps_frozen", "Hoarfrost", "Frost DPS (frozen)", "/s", Constants.FrostDpsFrozen, 0f, 40f, 0.5f);
        Add("hoarfrost.thermal_steps_min", "Hoarfrost", "Thermal steps (tap)", "", Constants.ThermalStepsMin, 1f, 5f, 1f, "int");
        Add("hoarfrost.thermal_steps_max", "Hoarfrost", "Thermal steps (full)", "", Constants.ThermalStepsMax, 1f, 8f, 1f, "int");

        // Pyre
        Add("pyre.burn_duration", "Pyre", "Burn duration", "s", Constants.BurnDuration, 0.1f, 30f, 0.1f);
        Add("pyre.burn_dps", "Pyre", "Burn damage/s", "/s", Constants.BurnDamagePerSecond, 0f, 40f, 0.5f);
        Add("pyre.direct_share", "Pyre", "Direct share", "", Constants.PyreDirectShare, 0.1f, 0.9f, 0.05f, "PROTOTYPE. Direct portion of a burning hit.");
        Add("pyre.burn_share", "Pyre", "Burn share", "", Constants.PyreBurnShare, 0.1f, 0.9f, 0.05f, "PROTOTYPE. Burn portion over the burn duration.");
        Add("pyre.burn_max_stacks", "Pyre", "Burn stacks", "", Constants.BurnMaxStacks, 1f, 6f, 1f, "PROTOTYPE. Each hit adds one and refreshes.");
        Add("pyre.charred_cooldown", "Pyre", "Charred cooldown", "s", Constants.CharredCooldown, 0.1f, 20f, 0.1f, "PROTOTYPE. Re-ignite wait. Not permanent.");
        Add("pyre.scorch_ratio", "Pyre", "Scorch ratio", "", Constants.ScorchRatio, 0.1f, 1f, 0.05f, "PROTOTYPE. Non-flammable Scorch DPS over burn DPS.");
        Add("pyre.burn_spread_radius", "Pyre", "Burn spread radius", "m", Constants.BurnSpreadRadius, 0.2f, 6f, 0.1f);
        Add("pyre.heat_aura_radius", "Pyre", "Heat aura radius", "m", Constants.HeatAuraRadius, 0.4f, 8f, 0.1f);
        Add("pyre.explosion_radius_min", "Pyre", "Explosion radius (tap)", "m", Constants.ExplosionRadiusMin, 0.5f, 12f, 0.1f);
        Add("pyre.explosion_radius_max", "Pyre", "Explosion radius (full)", "m", Constants.ExplosionRadiusMax, 1f, 20f, 0.1f);
        Add("pyre.explosion_damage_min", "Pyre", "Explosion damage (tap)", "", Constants.ExplosionDamageMin, 0f, 80f, 1f);
        Add("pyre.explosion_damage_max", "Pyre", "Explosion damage (full)", "", Constants.ExplosionDamageMax, 0f, 150f, 1f);
        Add("pyre.impact_min", "Pyre", "Direct hit (tap)", "", Constants.PyreImpactMin, 0f, 80f, 1f, "PROTOTYPE. No approved magnitude was recovered. Separate from burn damage/s.");
        Add("pyre.impact_max", "Pyre", "Direct hit (full)", "", Constants.PyreImpactMax, 0f, 120f, 1f, "PROTOTYPE. Not the burn tick.");
        Add("pyre.burst_radius", "Pyre", "Retired burst radius", "m", Constants.PyreBurstRadius, 1f, 12f, 0.1f, "Replaced by the heat wave.");
        Add("pyre.fireball_speed", "Pyre", "Fireball speed", "m/s", Constants.PyreFireballSpeed, 10f, 160f, 1f, "PROTOTYPE.");
        Add("pyre.splash_charge", "Pyre", "Splash above", "", Constants.PyreSplashCharge, 0.5f, 0.99f, 0.01f, "PROTOTYPE. Charge fraction.");
        Add("pyre.splash_radius", "Pyre", "Splash radius", "m", Constants.PyreSplashRadius, 0.5f, 6f, 0.1f, "PROTOTYPE.");
        Add("pyre.splash_damage", "Pyre", "Splash damage", "", Constants.PyreSplashDamage, 0f, 40f, 1f, "PROTOTYPE.");
        Add("pyre.flame_seconds", "Pyre", "Flamethrower", "s", Constants.PyreFlameSeconds, 0.5f, 12f, 0.1f, "PROTOTYPE. Stops here even if held.");
        Add("pyre.flame_range", "Pyre", "Flamethrower range", "m", Constants.PyreFlameRange, 2f, 24f, 0.5f, "PROTOTYPE.");
        Add("pyre.flame_pool_percent", "Pyre", "Flamethrower cost", "%/s", Constants.PyreFlamePoolPercent, 0f, 40f, 0.5f, "PROTOTYPE. Percent of the Ramiris pool per second.");
        Add("pyre.flame_tick", "Pyre", "Flamethrower tick", "s", Constants.PyreFlameTick, 0.05f, 1f, 0.05f, "PROTOTYPE.");
        Add("pyre.flame_damage", "Pyre", "Flamethrower damage", "", Constants.PyreFlameDamage, 0f, 30f, 0.5f, "PROTOTYPE per tick.");
        Add("pyre.heat_radius", "Pyre", "Heat wave radius", "m", Constants.PyreHeatRadius, 2f, 24f, 0.5f, "PROTOTYPE. Replaces the 4.5 m fireball.");
        Add("pyre.heat_life", "Pyre", "Heat wave life", "s", Constants.PyreHeatLife, 0.5f, 20f, 0.1f, "PROTOTYPE.");
        Add("pyre.heat_rate", "Pyre", "Heat wave rate", "", Constants.PyreHeatRate, 0.05f, 2f, 0.05f, "PROTOTYPE. Times conductivity / capacity.");
        Add("pyre.nuke_radius", "Pyre", "Mininuke radius", "m", Constants.PyreNukeRadius, 2f, 30f, 0.5f, "PROTOTYPE. Replaces the 9 m fireball.");
        Add("pyre.nuke_damage", "Pyre", "Mininuke damage", "", Constants.PyreNukeDamage, 0f, 120f, 1f, "PROTOTYPE.");
        Add("pyre.nuke_push", "Pyre", "Mininuke push", "", Constants.PyreNukePush, 1f, 40f, 0.5f, "PROTOTYPE. Out and then in.");
        Add("pyre.nuke_explode", "Pyre", "Mininuke explode", "s", Constants.PyreNukeExplode, 0.05f, 2f, 0.05f, "PROTOTYPE.");
        Add("pyre.nuke_implode", "Pyre", "Mininuke implode", "s", Constants.PyreNukeImplode, 0.05f, 2f, 0.05f, "PROTOTYPE.");
        Add("pyre.nuke_implode_scale", "Pyre", "Mininuke inward scale", "x", Constants.PyreNukeImplodeScale, 1f, 6f, 0.1f, "PROTOTYPE. Inward impulse over the outward push.");

        // Volt
        Add("volt.shock_damage_min", "Volt", "Shock damage (tap)", "", Constants.ShockDamageMin, 0f, 80f, 1f);
        Add("volt.shock_damage_max", "Volt", "Shock damage (full)", "", Constants.ShockDamageMax, 0f, 120f, 1f);
        Add("volt.charge_max_stacks", "Volt", "Charge max stacks", "", Constants.ChargeMaxStacks, 1f, 10f, 1f, "int");
        Add("volt.charged_duration", "Volt", "Charged duration", "s", Constants.ChargedDuration, 1f, 60f, 0.5f);
        Add("volt.spark_dps_stack", "Volt", "Spark damage / stack", "", Constants.SparkDamagePerStack, 0f, 80f, 1f);
        Add("volt.arc_range", "Volt", "Arc range", "m", Constants.ArcRange, 1f, 20f, 0.25f);

        // Draw
        Add("draw.grav_mu_min", "Draw", "Grav mu (tap)", "", Constants.GravMuMin, 0.05f, 0.95f, 0.05f);
        Add("draw.grav_mu_max", "Draw", "Grav mu (full)", "", Constants.GravMuMax, 0.1f, 0.97f, 0.05f);
        Add("draw.grav_radius", "Draw", "Grav field radius", "m", Constants.GravRadius, 1f, 20f, 0.25f);
        Add("draw.grav_core_radius", "Draw", "Grav core radius", "m", Constants.GravCoreRadius, 0.1f, 5f, 0.05f);
        Add("draw.collapse_radius_min", "Draw", "Collapse radius (tap)", "m", Constants.CollapseRadiusMin, 1f, 20f, 0.25f);
        Add("draw.collapse_radius_max", "Draw", "Collapse radius (full)", "m", Constants.CollapseRadiusMax, 2f, 30f, 0.25f);
        Add("draw.collapse_phase_min", "Draw", "Collapse phase (tap)", "s", Constants.CollapsePhaseMin, 0.1f, 3f, 0.05f);
        Add("draw.collapse_phase_max", "Draw", "Collapse phase (full)", "s", Constants.CollapsePhaseMax, 0.2f, 5f, 0.05f);

        // Dawnlight
        Add("dawnlight.heal_min", "Dawnlight", "Heal (tap)", "", Constants.HealMin, 0f, 80f, 1f);
        Add("dawnlight.heal_max", "Dawnlight", "Heal (full)", "", Constants.HealMax, 0f, 120f, 1f);
        Add("dawnlight.heal_radius", "Dawnlight", "Heal radius", "m", Constants.HealRadius, 1f, 20f, 0.25f);
        Add("dawnlight.flare_radius", "Dawnlight", "Flare radius", "m", Constants.FlareRadius, 1f, 30f, 0.25f);
        Add("dawnlight.light_speed_mult", "Dawnlight", "Light speed mult", "x", Constants.LightSpeedMult, 1f, 6f, 0.1f);
        Add("dawnlight.light_jump_mult", "Dawnlight", "Light jump mult", "x", Constants.LightJumpMult, 1f, 6f, 0.1f);

        // Thrum (KineticImpulse = Resonance / Repel push numbers)
        Add("thrum.shroud_radius", "Thrum", "Shroud radius", "m", Constants.ShroudRadius, 1f, 20f, 0.25f);
        Add("thrum.kinetic_impulse_min", "Thrum", "Kinetic / repel impulse (tap)", "N·s", Constants.KineticImpulseMin, 1f, 80f, 1f);
        Add("thrum.kinetic_impulse_max", "Thrum", "Kinetic / repel impulse (full)", "N·s", Constants.KineticImpulseMax, 5f, 120f, 1f);
        Add("thrum.blast_damage_min", "Thrum", "Blast damage (tap)", "", Constants.BlastDamageMin, 0f, 80f, 1f);
        Add("thrum.blast_damage_max", "Thrum", "Blast damage (full)", "", Constants.BlastDamageMax, 0f, 120f, 1f);

        // Syncs (extras beyond the existing light/heavy/window/placeholder keys)
        Add("sync.bolt_damage_min", "Syncs", "Bolt damage (tap)", "", Constants.BoltDamageMin, 0f, 120f, 1f);
        Add("sync.bolt_damage_max", "Syncs", "Bolt damage (full)", "", Constants.BoltDamageMax, 0f, 200f, 1f);
        Add("sync.bolt_chain_min", "Syncs", "Bolt chain (tap)", "m", Constants.BoltChainMin, 1f, 30f, 0.5f);
        Add("sync.bolt_chain_max", "Syncs", "Bolt chain (full)", "m", Constants.BoltChainMax, 2f, 40f, 0.5f);
        Add("sync.teleport_min", "Syncs", "Lightstep teleport min (legacy)", "m", Constants.TeleportMin, 2f, 80f, 1f);
        Add("lightstep.dash_min", "Syncs", "Lightstep dash (tap)", "m", Constants.TeleportMin, 2f, 80f, 1f);
        Add("lightstep.dash_max", "Syncs", "Lightstep dash (full)", "m", Constants.RadiantRange, 5f, 150f, 1f);
        Add("sync.mist_radius_min", "Syncs", "Mist radius (tap)", "m", Constants.MistRadiusMin, 0.5f, 20f, 0.25f);
        Add("sync.mist_radius_max", "Syncs", "Mist radius (full)", "m", Constants.MistRadiusMax, 1f, 30f, 0.25f);
        RegisterPowerExtras();
        RegisterCastV7();
        RegisterV74();
        RegisterCrouchSneak();
        RegisterMaterials();
    }

    static void RegisterMaterials()
    {
        void Heat(string id, string label, float cap, float cond, float cool)
        {
            Add($"mat.{id}.heat_capacity", "Materials", $"{label} heat capacity", "", cap, 0.05f, 4f, 0.05f, "PROTOTYPE. Higher capacity heats and cools more slowly.");
            Add($"mat.{id}.heat_conductivity", "Materials", $"{label} heat conductivity", "", cond, 0.05f, 4f, 0.05f, "PROTOTYPE. Higher conductivity heats and cools faster.");
            Add($"mat.{id}.heat_cool", "Materials", $"{label} cool rate", "/s", cool, 0f, 4f, 0.05f, "PROTOTYPE. Signed heat returns toward neutral at this rate.");
            float elec = id switch
            {
                "metal" => Constants.ElecMetal,
                "sludge" => Constants.ElecSludge,
                "crystal" => Constants.ElecCrystal,
                "debris" => Constants.ElecDebris,
                "timber" => Constants.ElecTimber,
                "stone" => Constants.ElecStone,
                _ => 0.1f,
            };
            Add($"mat.{id}.elec", "Materials", $"{label} electrical conductivity", "", elec, 0f, 1f, 0.05f, "PROTOTYPE. Volt passes onward when this clears volt.conduct_min. Wet can raise it.");
        }
        Heat("metal", "Metal", 0.35f, 2.4f, 1.6f);
        Heat("stone", "Stone", 1.8f, 0.30f, 0.12f);
        Heat("timber", "Wood", 1.0f, 0.80f, 0.35f);
        Heat("debris", "Debris", 0.9f, 0.9f, 0.4f);
        Heat("sludge", "Sludge", 0.8f, 1.0f, 0.45f);
        Heat("crystal", "Crystal", 1.4f, 0.4f, 0.2f);
    }

    static void RegisterCastV7()
    {
        Add("cast.tap_window", "Cast", "Tap / together window", "s", Constants.CastTapWindow, 0.05f, 0.40f, 0.01f);
        Add("cast.flash_step_max", "Cast", "Flash Step max travel", "m", Constants.FlashStepMax, 0.5f, 40f, 0.1f);
        Add("cast.ramiri_drain_seconds", "Cast", "Ramiri charge drain", "s", Constants.RamiriDrainSeconds, 0.5f, 12f, 0.1f);
        Add("cast.store_threshold", "Cast", "Store threshold", "", Constants.StoreThreshold, 0.05f, 0.95f, 0.05f, "PROTOTYPE. Above this, R1 stores. At or below, R1 cancels.");
        Add("cast.store_slow_seconds", "Cast", "Store slow drain", "s", Constants.StoreSlowSeconds, 0.2f, 6f, 0.1f, "PROTOTYPE.");
        Add("cast.store_slow_loss", "Cast", "Store slow loss", "", Constants.StoreSlowLoss, 0.05f, 0.9f, 0.05f, "PROTOTYPE fraction lost in the slow drain.");
        Add("cast.store_fast_seconds", "Cast", "Store fast drain", "s", Constants.StoreFastSeconds, 0.2f, 6f, 0.1f, "PROTOTYPE. Empty at slow plus fast.");
        Add("cast.combo_release_window", "Cast", "Combo release window", "s", Constants.ComboReleaseWindow, 0.05f, 0.4f, 0.01f, "PROTOTYPE. Both triggers inside this fire the combo slot.");
        Add("cast.join_threshold", "Cast", "Heavy join threshold", "", Constants.JoinThreshold, 0.05f, 0.9f, 0.05f, "PROTOTYPE. At or below, the other hand fires its own light.");
        Add("reaction.linger_seconds", "Cast", "Flavor linger", "s", Constants.FlavorLinger, 0.1f, 3f, 0.05f, "PROTOTYPE.");
        Add("reaction.self_hit_scale", "Cast", "Self-hit scale", "", Constants.SelfHitScale, 0f, 1f, 0.05f, "PROTOTYPE. Combined casts hit the caster at this fraction.");
        Add("reaction.synergy_bonus", "Cast", "Synergy bonus", "", Constants.SynergyBonus, 0f, 2f, 0.05f, "PROTOTYPE. Skipped when resistance is 0.");
        Add("twohand.chord_window", "Cast", "Two-hand chord window", "s", Constants.TwoHandChordWindow, 0.05f, 0.4f, 0.01f, "PROTOTYPE.");
        Add("thrum.tc_ram", "Thrum", "Twin-Cast ram", "m", Constants.ThrumTcRam, 2f, 20f, 0.5f, "PROTOTYPE. TC heavy only. Own DPH stays the shockwave.");
        Add("draw.tc_pull", "Draw", "Twin-Cast pull", "m", Constants.DrawTcPull, 2f, 20f, 0.5f, "PROTOTYPE. TC light only.");
        Add("draw.tc_well_seconds", "Draw", "Twin-Cast well", "s", Constants.DrawTcWellSeconds, 0.3f, 6f, 0.1f, "PROTOTYPE. TC heavy. Own DPH stays the heavy lift.");
        Add("cast.single_light_max", "Cast", "Single light max", "s", Constants.SingleLightMax, 0.2f, 2.5f, 0.05f);
        Add("cast.single_cap", "Cast", "Single charge cap", "s", Constants.SingleChargeCap, 1f, 6f, 0.05f);
        Add("cast.dual_cap", "Cast", "Dual charge cap", "s", Constants.DualChargeCap, 1f, 8f, 0.05f);
        Add("cast.dual_heavy_pool", "Cast", "Dual heavy pooled seconds", "s", Constants.DualHeavyPool, 0.5f, 8f, 0.05f);
        Add("dawnlight.beam_light", "Dawnlight", "Light beam damage", "", Constants.DawnlightBeamLight, 0f, 80f, 1f);
        Add("dawnlight.beam_heavy", "Dawnlight", "Charged beam damage", "", Constants.DawnlightBeamHeavy, 0f, 120f, 1f);
        Add("dawnlight.explosion_radius", "Dawnlight", "Charged beam burst radius", "m", Constants.DawnlightExplosionRadius, 0.3f, 6f, 0.1f);
        Add("dawnlight.explosion_damage", "Dawnlight", "Charged beam burst damage", "", Constants.DawnlightExplosionDamage, 0f, 60f, 1f);
        Add("dawnlight.hover_delay", "Dawnlight", "Teleport air time", "s", Constants.DawnlightHoverDelay, 0f, 2f, 0.05f);
        Add("dawnlight.hover_gravity", "Dawnlight", "Hover gravity", "x", Constants.DawnlightHoverGravity, 0.02f, 1f, 0.02f);
        Add("dawnlight.glide_speed", "Dawnlight", "Glide speed", "m/s", Constants.DawnlightGlideSpeed, 0f, 16f, 0.25f);

        Add("draw.pull_radius", "Draw", "Dual light pull radius", "m", Constants.DrawPullRadius, 1f, 20f, 0.25f, "Nov 8.");
        Add("draw.blast_radius", "Draw", "Dual light blast radius", "m", Constants.DrawBlastRadius, 1f, 30f, 0.25f, "Nov 8. Outward blast after the pull.");
        Add("draw.light_object_mass", "Draw", "Lightweight object mass", "kg", Constants.DrawLightObjectMass, 0.5f, 80f, 0.5f, "Yard light crate. Not a new mass ruling.");
        Add("draw.heavy_actor_mass", "Draw", "Heavy actor mass", "kg", Constants.DrawHeavyActorMass, 40f, 1000f, 5f, "Hulk mass. Actors at or above this are the heavy class.");
        Add("draw.pull_time", "Draw", "Dual light pull time", "s", Constants.CollapsePhaseMax, 0.2f, 3f, 0.05f, "Existing gravitic pull phase. Not a new duration.");
        Add("draw.hold_seconds", "Draw", "Lift hold", "s", Constants.GravDuration, 0.2f, 8f, 0.1f, "Existing well duration, used as the lift hold.");
        Add("pyre.massive_radius", "Pyre", "Dual heavy fireball radius", "m", Constants.PyreMassiveRadius, 2f, 20f, 0.1f, "PROTOTYPE. Not a recovered massive-fireball number.");
        Add("aqua.heal_min", "Aqua", "Close heal (tap)", "", Constants.AquaHealMin, 0f, 80f, 1f, "PROTOTYPE. Not a recovered heal amount.");
        Add("aqua.heal_max", "Aqua", "Close heal (full)", "", Constants.AquaHealMax, 0f, 120f, 1f, "PROTOTYPE.");
        Add("aqua.heal_reach", "Aqua", "Healing water reach", "m", Constants.AquaHealReach, 0.5f, 8f, 0.1f, "PROTOTYPE. Heal while this close.");
        Add("aqua.heal_rate", "Aqua", "Healing water rate", "/s", Constants.AquaHealRate, 0f, 40f, 0.5f, "PROTOTYPE HP per second.");
        Add("aqua.magnet_range", "Aqua", "Pull toward ally", "m", Constants.AquaMagnetRange, 1f, 16f, 0.1f, "PROTOTYPE. The player moves. The ally stays put.");
        Add("aqua.magnet_strength", "Aqua", "Player pull", "m/s", Constants.AquaMagnetStrength, 0f, 20f, 0.5f, "PROTOTYPE. Light magnet on the player, toward the locked or nearest ally.");
        Add("aqua.npc_magnet", "Aqua", "NPC magnet", "x", Constants.AquaNpcMagnet, 0.05f, 1f, 0.05f, "PROTOTYPE. Weaker lock pull on non-allies.");
        Add("aqua.hose_gate", "Aqua", "Hose after no heal", "s", Constants.AquaHoseGate, 0.2f, 6f, 0.1f, "PROTOTYPE. No ally heal for this long, then the stream.");
        Add("aqua.hose_seconds", "Aqua", "Water stream", "s", Constants.AquaHoseSeconds, 0.5f, 12f, 0.1f, "PROTOTYPE. Same cap shape as the flamethrower.");
        Add("aqua.hose_range", "Aqua", "Water stream range", "m", Constants.AquaHoseRange, 2f, 24f, 0.5f, "PROTOTYPE.");
        Add("aqua.hose_push", "Aqua", "Water stream push", "m/s", Constants.AquaHosePush, 0f, 30f, 0.5f, "PROTOTYPE.");
        Add("aqua.hose_pool_percent", "Aqua", "Water stream cost", "%/s", Constants.AquaHosePoolPercent, 0f, 40f, 0.5f, "PROTOTYPE.");
        Add("aqua.ward_send_range", "Aqua", "Shield send range", "m", Constants.AquaWardSendRange, 2f, 40f, 0.5f, "PROTOTYPE. Full dual-light release.");
        Add("aqua.ward_targets", "Aqua", "Shields per release", "", Constants.AquaWardTargets, 1f, 6f, 1f, "PROTOTYPE. One release, this many people.");
        Add("aqua.held_shield", "Aqua", "Held shield HP", "", Constants.AquaHeldShield, 1f, 200f, 1f, "PROTOTYPE. On the caster while the dual light is held.");
        Add("aqua.rank.spl", "Aqua", "Rank, healing water", "", Constants.AquaRankSpl, 1f, 9f, 1f, "PROTOTYPE. Greater overwrites lesser.");
        Add("aqua.rank.sph", "Aqua", "Rank, water stream", "", Constants.AquaRankSph, 1f, 9f, 1f, "PROTOTYPE.");
        Add("aqua.rank.dpl", "Aqua", "Rank, water shield", "", Constants.AquaRankDpl, 1f, 9f, 1f, "PROTOTYPE.");
        Add("aqua.rank.dph", "Aqua", "Rank, bubble dome", "", Constants.AquaRankDph, 1f, 9f, 1f, "PROTOTYPE.");
        Add("aqua.ward_life", "Aqua", "Personal bubble", "s", Constants.AquaWardLife, 0.5f, 20f, 0.1f, "PROTOTYPE. Ends at this or when the shield breaks.");
        Add("aqua.ward_shield", "Aqua", "Personal bubble HP", "", Constants.AquaWardShield, 1f, 200f, 1f, "PROTOTYPE temporary shield.");
        Add("aqua.ward_heal", "Aqua", "Personal bubble heal", "/s", Constants.AquaWardHeal, 0f, 40f, 0.5f, "PROTOTYPE.");
        Add("aqua.dome_radius", "Aqua", "Dome radius", "m", Constants.AquaDomeRadius, 2f, 20f, 0.5f, "PROTOTYPE.");
        Add("aqua.dome_active", "Aqua", "Dome dissolve start", "s", Constants.AquaDomeActive, 0.5f, 20f, 0.1f, "PROTOTYPE. Visual only. Effects are still on.");
        Add("aqua.dome_effects", "Aqua", "Dome effects", "s", Constants.AquaDomeEffects, 0.5f, 20f, 0.1f, "PROTOTYPE. Block, heal, thermal clear, and ally-shield block.");
        Add("aqua.dome_gone", "Aqua", "Dome gone", "s", Constants.AquaDomeGone, 0.5f, 24f, 0.1f, "PROTOTYPE. The dissolve finishes.");
        Add("aqua.dome_heal", "Aqua", "Dome heal", "/s", Constants.AquaDomeHeal, 0f, 40f, 0.5f, "PROTOTYPE. Everyone inside.");
        Add("aqua.wall_distance", "Aqua", "Water wall distance", "m", Constants.AquaWallDistance, 1f, 12f, 0.1f, "PROTOTYPE. Ahead of the aim, then stationary.");
        Add("aqua.wall_width", "Aqua", "Water wall width", "m", Constants.AquaWallWidth, 1f, 12f, 0.1f, "PROTOTYPE.");
        Add("aqua.wall_height", "Aqua", "Water wall height", "m", Constants.AquaWallHeight, 1f, 6f, 0.1f, "PROTOTYPE.");
        Add("aqua.wall_life", "Aqua", "Water wall lifetime", "s", Constants.AquaWallLife, 0.2f, 30f, 0.1f, "PROTOTYPE.");
        Add("aqua.wall_durability", "Aqua", "Water wall durability", "", Constants.AquaWallDurability, 1f, 400f, 1f, "PROTOTYPE. A crossing hit spends this and does not leak.");
        Add("aqua.bubble_durability", "Aqua", "Embodiment bubble durability", "", Constants.AquaBubbleDurability, 1f, 400f, 1f, "PROTOTYPE. Lasts with the embodiment timer.");
        Add("hoarfrost.burst_radius", "Hoarfrost", "Dual light frost radius", "m", Constants.HoarfrostBurstRadius, 1f, 12f, 0.1f, "NEW provisional own dual. Not the pair mist.");
        Add("hoarfrost.deep_radius", "Hoarfrost", "Frost mist radius", "m", Constants.HoarfrostDeepRadius, 1f, 16f, 0.1f, "PROTOTYPE. Cloud size. Not the 100 m aim.");
        Add("hoarfrost.heavy_range", "Hoarfrost", "Dual heavy aim", "m", Constants.HoarfrostHeavyRange, 10f, 200f, 1f, "PROTOTYPE. How far the heavy dual can strike before the cloud. Single-hand range is unchanged.");
        Add("hoarfrost.mist_fade", "Hoarfrost", "Mist fade start", "s", Constants.HoarfrostMistFade, 0.5f, 12f, 0.1f, "PROTOTYPE. Opacity starts falling and the cloud sinks. Effects are still on.");
        Add("hoarfrost.mist_life", "Hoarfrost", "Mist effect life", "s", Constants.HoarfrostMistLife, 0.5f, 16f, 0.1f, "PROTOTYPE. Sight, chill, and stun extension stop.");
        Add("hoarfrost.mist_gone", "Hoarfrost", "Mist removed", "s", Constants.HoarfrostMistGone, 1f, 20f, 0.1f, "PROTOTYPE. Visuals finish and the cloud is removed.");
        Add("hoarfrost.mist_fade_alpha", "Hoarfrost", "Mist fade floor", "", Constants.HoarfrostMistFadeAlpha, 0.05f, 1f, 0.05f, "PROTOTYPE. Opacity the fade eases toward.");
        Add("hoarfrost.mist_stun", "Hoarfrost", "Mist burst stun", "s", Constants.HoarfrostMistStun, 0.2f, 8f, 0.1f, "PROTOTYPE. Does not count down while the NPC stays inside.");
        Add("hoarfrost.mist_sink", "Hoarfrost", "Mist sink", "m", Constants.HoarfrostMistSink, 0f, 8f, 0.1f, "PROTOTYPE. Drop while fading.");
        Add("volt.arc_speed", "Volt", "Arc flash speed", "m/s", Constants.VoltArcSpeed, 10f, 160f, 1f, "PROTOTYPE.");
        Add("volt.splash_charge", "Volt", "Arc flash splash at", "", Constants.VoltSplashCharge, 0.5f, 1f, 0.01f, "PROTOTYPE. Fraction of the single bar.");
        Add("volt.splash_radius", "Volt", "Arc flash splash radius", "m", Constants.VoltSplashRadius, 0.2f, 8f, 0.1f, "PROTOTYPE.");
        Add("volt.splash_damage", "Volt", "Arc flash splash damage", "", Constants.VoltSplashDamage, 0f, 40f, 1f, "PROTOTYPE.");
        Add("volt.wet_bonus", "Volt", "Wet shock multiplier", "x", Constants.VoltWetBonus, 1f, 4f, 0.05f, "PROTOTYPE. Extra shock on a wet target.");
        Add("volt.conduct_min", "Materials", "Conduct above", "", Constants.VoltConductMin, 0f, 1f, 0.05f, "PROTOTYPE. Materials under this do not pass Volt onward.");
        Add("volt.conduct_radius", "Materials", "Conduct radius", "m", Constants.VoltConductRadius, 0.2f, 6f, 0.1f, "PROTOTYPE. One hop to a body this close to the struck material.");
        Add("mat.wet.elec", "Materials", "Wet conductivity", "", Constants.VoltWetConduct, 0f, 1f, 0.05f, "PROTOTYPE. Wet raises a material to at least this.");
        Add("volt.lightning_seconds", "Volt", "Force lightning cap", "s", Constants.VoltLightningSeconds, 0.5f, 12f, 0.1f, "PROTOTYPE.");
        Add("volt.lightning_range", "Volt", "Force lightning range", "m", Constants.VoltLightningRange, 1f, 24f, 0.5f, "PROTOTYPE.");
        Add("volt.lightning_damage", "Volt", "Force lightning tick", "", Constants.VoltLightningDamage, 0f, 40f, 0.5f, "PROTOTYPE.");
        Add("volt.lightning_tick", "Volt", "Force lightning interval", "s", Constants.VoltLightningTick, 0.05f, 1f, 0.05f, "PROTOTYPE.");
        Add("volt.lightning_pool", "Volt", "Force lightning pool", "%/s", Constants.VoltLightningPool, 0f, 40f, 0.5f, "PROTOTYPE. Percent of the Ramiris pool spent per second.");
        Add("volt.lightning_chain", "Volt", "Force lightning chain", "m", Constants.VoltLightningChain, 0.5f, 12f, 0.1f, "PROTOTYPE. One jump to a nearby target.");
        Add("volt.gaze_pull", "Volt", "Magnet pull after", "s", Constants.VoltGazePull, 0.1f, 6f, 0.1f, "PROTOTYPE. Faint pull while looking.");
        Add("volt.gaze_capture", "Volt", "Magnet capture after", "s", Constants.VoltGazeCapture, 0.2f, 8f, 0.1f, "PROTOTYPE. Stored over the shoulder.");
        Add("volt.pull_speed", "Volt", "Magnet pull speed", "m/s", Constants.VoltPullSpeed, 0.2f, 20f, 0.1f, "PROTOTYPE.");
        Add("volt.hold_gap", "Volt", "Magnet hold gap", "m", Constants.VoltHoldGap, 0.05f, 1f, 0.05f, "PROTOTYPE. Stand-off past the capsule and the piece.");
        Add("volt.capture_life", "Volt", "Stored metal lifetime", "s", Constants.VoltCaptureLife, 1f, 60f, 0.5f, "PROTOTYPE. Drops if it is not fired.");
        Add("volt.capture_max", "Volt", "Stored metal cap", "", Constants.VoltCaptureMax, 1f, 6f, 1f, "PROTOTYPE. Pieces compressed into the rail ball.");
        Add("volt.detector_range", "Volt", "Metal detector range", "m", Constants.VoltDetectorRange, 2f, 40f, 0.5f, "PROTOTYPE. Rumble and the HUD rise when closer.");
        Add("volt.rail_damage", "Volt", "Rail damage per piece", "", Constants.VoltRailDamage, 0f, 80f, 1f, "PROTOTYPE. Multiplied by the piece count. Pierce equals the count.");
        Add("volt.rail_speed", "Volt", "Rail speed", "m/s", Constants.VoltRailSpeed, 20f, 200f, 1f, "PROTOTYPE.");
        Add("volt.rail_range", "Volt", "Rail range", "m", Constants.VoltRailRange, 4f, 80f, 1f, "PROTOTYPE.");
        Add("volt.embody_melee", "Volt", "Embodiment melee taken", "x", Constants.VoltEmbodyMelee, 0.1f, 1f, 0.05f, "PROTOTYPE. Fraction of a melee hit that still lands.");
        Add("volt.embody_radius", "Volt", "Embodiment projectile stop", "m", Constants.VoltEmbodyRadius, 0.5f, 8f, 0.1f, "PROTOTYPE. Incoming projectiles halt inside this.");
        Add("thrum.pulse_radius", "Thrum", "Dual light pulse radius", "m", Constants.ThrumPulseRadius, 1f, 16f, 0.1f, "NEW provisional own dual. Not the Draw pair collapse.");
        Add("thrum.pulse_push", "Thrum", "Dual light pulse push", "", Constants.ThrumPulsePush, 0f, 40f, 0.5f, "NEW provisional.");
        Add("thrum.shock_radius", "Thrum", "Dual heavy shock radius", "m", Constants.ThrumShockRadius, 1f, 20f, 0.1f, "NEW provisional.");
        Add("thrum.shock_push", "Thrum", "Dual heavy shock push", "", Constants.ThrumShockPush, 0f, 60f, 0.5f, "NEW provisional.");
        Add("thrum.shock_damage", "Thrum", "Dual heavy shock damage", "", Constants.ThrumShockDamage, 0f, 80f, 1f, "NEW provisional.");
    }

    static void RegisterV74()
    {
        Add("crystal.ramiris_max", "Shared", "Max Ramiris pool", "", Constants.RamirisMaxCapacity, 50f, 8000f, 50f, "PROTOTYPE ceiling. Equipped Max crystal sets the Ramiris pool to this.");
        Add("crystal.ramiris_child", "Shared", "Child Ramiris pool", "", Constants.RamirisChildCapacity, 10f, 500f, 5f, "PROTOTYPE stand-in. Low pool for tuning a child's abilities later. Not child mode.");
        Add("ramiris.regen_percent", "Shared", "Ramiris regen", "%/s", Constants.RamirisRegenPercent, 0f, 20f, 0.5f, "PROTOTYPE. Percent of the current pool per second. 4% at a pool of 100 is the old 4/s.");
        Add("ramiris.magazine_refill_percent", "Shared", "Magazine pool refill", "%", Constants.RamirisMagazineRefillPercent, 0f, 100f, 5f, "PROTOTYPE. Spare magazine restores this percent of the pool while a Ramiris crystal is equipped.");
        Add("pool.req.ice_frost", "Pool", "Frost required pool", "", 0f, 0f, 300f, 5f, "PROTOTYPE. 0 = any Ramiris pool can cast it.");
        Add("pool.req.fire_ignite", "Pool", "Ignite required pool", "", Constants.PoolReqIgnite, 0f, 300f, 5f, "PROTOTYPE. A smaller pool refuses Pyre.");
        Add("pool.req.elec_shock", "Pool", "Shock required pool", "", 0f, 0f, 300f, 5f, "PROTOTYPE.");
        Add("pool.req.light_mend", "Pool", "Mend required pool", "", 0f, 0f, 300f, 5f, "PROTOTYPE.");
        Add("pool.req.grav_well", "Pool", "Well required pool", "", Constants.PoolReqWell, 0f, 300f, 5f, "PROTOTYPE. Heavier. The Max crystal still meets it.");
        Add("pool.req.res_repel", "Pool", "Repel required pool", "", Constants.PoolReqRepel, 0f, 300f, 5f, "PROTOTYPE.");
        Add("pool.req.aqua_douse", "Pool", "Douse required pool", "", 0f, 0f, 300f, 5f, "PROTOTYPE.");
        Add("heal.commit_seconds", "Heal", "Bandage commit", "s", Constants.HealCommitSeconds, 0.1f, 3f, 0.05f, "PROTOTYPE. Applied once at the end.");
        Add("heal.commit_amount", "Heal", "Bandage amount", "", Constants.HealCommitAmount, 1f, 100f, 1f, "PROTOTYPE. Not a full heal.");
        Add("yard.warn_damage", "AI", "Guard warn at", "", Constants.YardWarnDamage, 1f, 40f, 1f, "PROTOTYPE. Below a serious hit.");
        Add("yard.serious_damage", "AI", "Guard fights at", "", Constants.YardSeriousDamage, 1f, 80f, 1f, "PROTOTYPE. Immediate hostility.");
        Add("yard.sight", "AI", "Yard sight", "m", Constants.YardSight, 2f, 20f, 0.5f, "PROTOTYPE.");
        Add("yard.leash", "AI", "Yard leash", "m", Constants.YardLeash, 3f, 30f, 0.5f, "PROTOTYPE.");
        Add("yard.forget", "AI", "Guard calm delay", "s", Constants.YardForget, 0.2f, 10f, 0.1f, "PROTOTYPE. Drops to warned, not to a stranger.");
        Add("yard.careful_windup", "AI", "Careful windup", "s", Constants.CarefulWindup, 0.1f, 2f, 0.05f, "PROTOTYPE.");
        Add("yard.careful_recover", "AI", "Careful recovery", "s", Constants.CarefulRecover, 0.2f, 3f, 0.05f, "PROTOTYPE opening.");
        Add("yard.fragile_windup", "AI", "Fragile windup", "s", Constants.FragileWindup, 0.05f, 1.5f, 0.05f, "PROTOTYPE.");
        Add("yard.fragile_recover", "AI", "Fragile recovery", "s", Constants.FragileRecover, 0.2f, 3f, 0.05f, "PROTOTYPE.");
        Add("yard.reach", "AI", "Yard reach", "m", Constants.YardReach, 0.5f, 4f, 0.1f, "PROTOTYPE.");
        Add("yard.damage", "AI", "Yard strike", "", Constants.YardDamage, 1f, 40f, 1f, "PROTOTYPE.");
        Add("yard.guard_mult", "AI", "Careful guard taken", "x", Constants.YardGuardMult, 0.05f, 1f, 0.05f, "PROTOTYPE.");
        Add("feel.gap", "Feel", "Sprint jump gap", "m", Constants.FeelGap, 1f, 8f, 0.5f, "PROTOTYPE [GUESS].");
        Add("feel.rail", "Feel", "Vault rail", "m", Constants.FeelRail, 0.5f, 2f, 0.5f, "PROTOTYPE [GUESS]. Waist.");
        Add("feel.ledge", "Feel", "Mantle ledge", "m", Constants.FeelLedge, 0.5f, 2f, 0.5f, "PROTOTYPE [GUESS]. Chest.");
        Add("feel.beam", "Feel", "Duck beam", "m", Constants.FeelBeam, 1f, 1.8f, 0.1f, "PROTOTYPE [GUESS]. Underside.");
        Add("feel.wall_ledge", "Feel", "Wall-run shelf", "m", Constants.FeelWallLedge, 1f, 2.5f, 0.5f, "PROTOTYPE [GUESS].");
        Add("feel.drop", "Feel", "Dummy pit drop", "m", Constants.FeelDrop, 1f, 6f, 0.5f, "PROTOTYPE [GUESS].");
    }

    static void RegisterCrouchSneak()
    {
        Add("stealth.crouch_visibility", "Stealth", "Crouch visibility", "x", Constants.CrouchVisibility, 0.05f, 1f, 0.05f, "PROTOTYPE. Sight range and rate. Reversed by Oriid direct, Nov 14, 2026.");
        Add("stealth.crouch_noise", "Stealth", "Crouch noise", "m", Constants.CrouchNoise, 0f, 16f, 0.1f, "PROTOTYPE. Quieter than the 4.5 m walk. Reversed by Oriid direct, Nov 14, 2026.");
        Add("stealth.prone_visibility", "Stealth", "Prone visibility", "x", Constants.ProneVisibility, 0.05f, 1f, 0.05f, "PROTOTYPE. Sight range and rate.");
        Add("stealth.prone_noise", "Stealth", "Prone noise", "m", Constants.ProneNoise, 0f, 8f, 0.1f, "PROTOTYPE.");
        Add("move.prone_height", "Movement", "Prone height", "m", Constants.ProneHeight, 0.3f, 1.2f, 0.05f, "PROTOTYPE.");
        Add("move.prone_speed_factor", "Movement", "Prone speed", "x walk", Constants.ProneSpeedFactor, 0.05f, 1f, 0.05f, "PROTOTYPE.");
    }
}
