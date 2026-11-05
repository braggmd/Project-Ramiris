namespace Remiris.Shared;

/// <summary>v6 feature switches (code stays in, behaviour off). One place.</summary>
public static class FeatureFlags
{
    /// <summary>Oriid WB-G4b (Nov 4): the overload seal (powers lock / dump when overused) is switched OFF for now - it is a
    /// failure state, and failure / backfire states are shelved until the powers work. The meter, HUD seal and dump code
    /// stay in behind this flag (off by default). The legacy test blocks turn it on to keep covering that code.</summary>
    public static bool OverloadSeal = false;
}

/// <summary>v6: save-backed story flags that gameplay reads directly.</summary>
public static class SaveFlags
{
    /// <summary>Cult path (NG+): powers awake before the Act I Awakening. Saved as "early_powers".</summary>
    public static bool EarlyPowers;
    public static void Reset() { EarlyPowers = false; }
}
