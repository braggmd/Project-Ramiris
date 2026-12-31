using Remiris.Tuning;

namespace Remiris.World;

/// <summary>World chemistry numbers. Every value is PROTOTYPE (a guess until playtested) and reads live F3 tuning under
/// "elem.*". Kept out of Constants.cs on purpose: the combat thread edits the end of that file at the same time.</summary>
public static class ElementTuning
{
    static float G(string k, float d) => LiveTuning.Get("elem." + k, d);

    public const float Cell = 1f;                                   // PROTOTYPE metres per grid cell
    public const float StepSeconds = 0.1f;                          // PROTOTYPE grid tick
    public static float FuelGrass => G("fuel_grass", 4f);           // PROTOTYPE seconds a grass cell burns
    public static float FuelBrush => G("fuel_brush", 6f);           // PROTOTYPE
    public static float FuelPlanks => G("fuel_planks", 14f);        // PROTOTYPE
    public static float FuelCloth => G("fuel_cloth", 3f);           // PROTOTYPE
    public static float SpreadHeat => G("spread_heat", 0.4f);      // PROTOTYPE heat per second a burning cell gives each neighbour (x catch)
    public static float DiagonalShare => G("spread_diag", 0.6f);    // PROTOTYPE diagonal neighbours get this share
    public static float CoolPerSec => G("cool", 0.08f);             // PROTOTYPE heat lost per second when nothing burns nearby
    public static float WetSeconds => G("wet_s", 20f);              // PROTOTYPE a doused cell stays wet this long
    public static float DryPerSecNearFire => G("dry_near_fire", 4f);// PROTOTYPE extra drying per second next to fire
    public static float IceSeconds => G("ice_s", 45f);              // PROTOTYPE frozen water stays ice this long
    public static float FuelSludge => G("fuel_sludge", 8f);         // PROTOTYPE sludge burns like brush, smoky
    public static float CleanPerCast => G("clean_cast", 0.55f);     // PROTOTYPE a tap of Aqua washes a cell about half clean
    public static float CleanSpread => G("clean_spread", 0.3f);     // PROTOTYPE each cell that runs clear loosens its neighbours this much
    public static float SludgeReturnSeconds => G("sludge_back_s", 30f); // PROTOTYPE burnt-off sludge seeps back this soon
    public static float IceLockSeconds => G("ice_lock_s", 6f);      // PROTOTYPE a body in water that freezes is held this long
    public static float ChargeSeconds => G("charge_s", 1.6f);       // PROTOTYPE electrified water / metal stays live
    public static int ChargeMaxCells => (int)G("charge_cells", 600f);   // PROTOTYPE cap on one flood fill
    public static float SteamSeconds => G("steam_s", 6f);           // PROTOTYPE
    public static float RegrowSeconds => G("regrow_s", 180f);       // PROTOTYPE ash grows back to grass
    public static int MaxBurning => (int)G("max_burning", 400f);     // PROTOTYPE most cells alight at once anywhere
    public static float FieldFireReach => G("field_fire_reach", 30f);   // PROTOTYPE an open-field fire burns out this far from where it started
    public static float EmberWind => G("ember_wind", 0.8f);         // PROTOTYPE wind (grid units) at which burning cells start throwing embers
    public static float EmberRate => G("ember_rate", 0.08f);        // PROTOTYPE embers per second per burning cell at EmberWind (scales with wind)
    public static float EmberMin => G("ember_min", 2f);             // PROTOTYPE metres an ember flies, least
    public static float EmberMax => G("ember_max", 6f);             // PROTOTYPE ... and most (in a strong wind)
    public static float ArcReach => G("arc_reach", 3f);             // PROTOTYPE a shock arcs to a wet or metal-clad body this close
    public static int ArcLinks => (int)G("arc_links", 5f);            // PROTOTYPE ... this many links at most
    public static float CrushDamage => G("crush_damage", 40f);      // PROTOTYPE damage a falling piece deals per unit of mass (m^3 x density)
    public static float UphillShare => G("uphill", 1.8f);           // PROTOTYPE fire spreads to a cell above it this much faster
    public static float DownhillShare => G("downhill", 0.6f);       // PROTOTYPE ... and to a cell below it this much slower
    public static float WarmReach => G("warm_reach", 1.6f);         // PROTOTYPE a body this close to fire dries, warms and thaws
    public static float BrigadeSeconds => G("brigade_s", 24f);     // PROTOTYPE s a building in the city burns before the fire carts put it out, over how good they are (CityWorks "fire_douse"; without any it burns down)
    public static float RainDouse => G("rain_douse", 0.35f);        // PROTOTYPE rain burns fuel down this much slower and stops spread into dry cells
    public static float ShockIgnite => G("shock_ignite", 0.8f);     // PROTOTYPE a shock this strong lights dry fuel (lightning)
    public static float HostTick => G("host_tick", 0.5f);           // PROTOTYPE how often the ground acts on bodies standing in it
    public static float IceAccelMult => G("ice_accel", 0.18f);      // PROTOTYPE ground grip on ice
    public static float UpdraftAccel => G("updraft", 22f);          // PROTOTYPE m/s^2 upward above a fire (for glides)
    public static float UpdraftHeight => G("updraft_h", 12f);       // PROTOTYPE

    // Structures
    public static float TimberBurnDps => G("timber_burn_dps", 9f);  // PROTOTYPE structure HP lost per second while burning
    public static float RopeBurnSeconds => G("rope_burn_s", 1.5f);  // PROTOTYPE
    public static float CrystalBlastRadius => G("crystal_blast_r", 4f);   // PROTOTYPE
    public static float CrystalBlastDamage => G("crystal_blast_dmg", 45f);  // PROTOTYPE to living bodies
    public static float CrystalChainDelay => G("crystal_chain_s", 0.25f);   // PROTOTYPE
    public static float BrittleSeconds => G("brittle_s", 8f);       // PROTOTYPE cold metal stays brittle
    public static int DebrisCap => (int)G("debris_cap", 48f);       // PROTOTYPE live falling chunks
    public static float DebrisLife => G("debris_life", 14f);        // PROTOTYPE
    public const uint DebrisLayer = 1u << 19;   // 12/31: loose bits lie on the ground and stand in nobody's way
    public static float StructureSpreadReach => G("struct_reach", 1.6f);   // PROTOTYPE burning structures light things this close

    // ---- heat and voltage (12/04, Oriid: fire colour by temperature, hot fires burn more, wet halves fire damage, Volt arcs change colour by level)
    public static float TempRelax => G("temp_relax", 0.25f);        // PROTOTYPE how fast a fire's temperature settles to its fuel's (per second)
    public static float WindTemp => G("wind_temp", 0.12f);          // PROTOTYPE extra temperature per unit of wind (a fanned fire burns hotter)
    public static float HotFire => G("hot_fire", 1f);               // PROTOTYPE from this temperature a fire melts snow and ice beside it and dries wet fuel fast
    public static float FlashDry => G("flash_dry", 2f);             // PROTOTYPE heat this strong boils wet fuel dry and lights it in one go (a lightning strike); a charged Pyre only dries it
    public static float WetFireScale => G("wet_fire_scale", 0.5f);  // PROTOTYPE fire damage on a wet or steaming target

    // ---- smoke and steam (12/04)
    public static float SmokePerCell => G("smoke_per_cell", 0.06f);   // PROTOTYPE smoke density each burning cell adds per second
    public static float SmokeMax => G("smoke_max", 2f);               // PROTOTYPE densest a cloud gets
    public static float SmokeDecayOutdoor => G("smoke_decay_out", 0.25f);  // PROTOTYPE per second, more in wind and rain
    public static float SmokeDecayIndoor => G("smoke_decay_in", 0.02f);    // PROTOTYPE per second: a room's smoke lingers
    public static float SmokeRoomRadius => G("smoke_room_r", 6f);     // PROTOTYPE how far indoor smoke spreads
    public static float SmokeBlock => G("smoke_block", 0.6f);         // PROTOTYPE how much a metre of density-1 smoke blocks sight
    public static int SmokeCap => (int)G("smoke_cap", 24f);           // PROTOTYPE clouds at once
    public static float ChokeDensity => G("choke_density", 0.6f);     // PROTOTYPE indoor smoke this thick at head height chokes
    public static float ChokeDps => G("choke_dps", 4f);               // PROTOTYPE damage per second while choking
    public static float SteamBurst => G("steam_burst", 1.2f);         // PROTOTYPE heat this strong on open water bursts into scalding steam
    public static float ScaldDamage => G("scald_damage", 8f);         // PROTOTYPE per unit of strength, to everyone in the burst

    // ---- hot metal (12/04)
    public static float MetalRedHot => G("metal_red_hot", 0.5f);      // PROTOTYPE iron this hot glows red, burns on touch, lights fuel on it
    public static float QuenchCrack => G("quench_crack", 0.45f);      // PROTOTYPE share of its HP red-hot iron loses when quenched (per unit of heat)
    public static float HotPlate => G("hot_plate", 0.6f);             // PROTOTYPE an iron floor cell this hot burns whoever stands on it

    // ---- storm warning (12/04)
    public static float HumReach => G("hum_reach", 4f);               // PROTOTYPE how far round a coming strike iron and water hum

    // ---- drought and dew (12/04)
    public static float DroughtPerDay => G("drought_per_day", 0.12f);   // PROTOTYPE each further day of a dry spell, fuel catches this much faster
    public static float DampCatch => G("damp_catch", 0.85f);          // PROTOTYPE fuel catches at this in a wet spell
    // ---- all seven powers in the world (12/04)
    public static float LightSear => G("light_sear", 1.2f);           // PROTOTYPE a Dawnlight this strong (charged) sears black sludge to mud for a while
    public static float SnuffTemp => G("snuff_temp", 1.0f);           // PROTOTYPE Shadow puts out flames cooler than this (orange); a yellow-white blaze shrugs it off
    public static float DarkSeconds => G("dark_s", 10f);              // PROTOTYPE a Shadow cast's pool of dark lasts this long (a full charge 1.5x)
    public static float LampReach => G("lamp_reach", 3f);             // PROTOTYPE Dawnlight relights and Shadow snuffs lamps this far beyond the cast's radius
    public static float RingReach => G("ring_reach", 18f);            // PROTOTYPE guards this close hear iron rung by Thrum
    public static float DewBurn => G("dew_burn", 1.2f);               // PROTOTYPE heat under this only dries the dew off (a quick Pyre); a charged one lights
    public static float DewSlow => G("dew_slow", 0.5f);               // PROTOTYPE full dew slows fire spread into dewy fuel by this share
    public static float DewBack => G("dew_back", 300f);               // PROTOTYPE seconds before dried-off dew settles again
}
