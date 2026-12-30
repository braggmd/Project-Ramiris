namespace Remiris.City;

/// <summary>v9.0 M4 city life knobs (kept out of Shared/Constants.cs so the patches merge cleanly beside other threads' work).</summary>
public static class CityTuning
{
    // v9.0 M4 city life (City/). Data comes from data/world/*.json; these are the knobs the data does not set.
    public const float CityRegularsShare = 0.5f;      // PROTOTYPE [GUESS]. Share of a district's minimum regulars (data: 20) put in the street at once.
    public const int CityRegularsCap = 14;            // PROTOTYPE [GUESS]. Most regulars in one district scene.
    public const int CityPassersBase = 56;            // PROTOTYPE [GUESS]. Passers-by at density 1.0 in clear weather.
    public const int CityPassersMax = 112;            // PROTOTYPE [GUESS]. Hard cap (festival x2 fits). 12/30: 18 and 40 before; a person costs triangles now, never a draw.
    public const float CitySpawnGap = 0.6f;           // PROTOTYPE [GUESS]. Seconds between new passers-by stepping in.
    public const float CityWalkSpeed = 1.4f;          // PROTOTYPE [GUESS]. m/s.
    public const float CityRunMult = 2.6f;            // PROTOTYPE [GUESS]. Running from a scare, or a guard coming.
    public const float CityRingSpotRadius = 14f;      // PROTOTYPE [GUESS]. Districts without a scene: places sit on this ring.
    public const float CityAlarmReach = 60f;          // PROTOTYPE [GUESS]. Scares further than this from the district centre are not seen.
    // Performance budget v1 (systems thread): split and Steam Deck crowd cuts.
    public const float CitySplitCrowd = 0.6f;        // PC split screen: 60% of the solo crowd.
    public const float CityDeckCrowd = 0.6f;         // Deck preset, solo: 60%.
    public const float CityDeckSplitCrowd = 0.5f;    // Deck, split screen: 50%.
}
