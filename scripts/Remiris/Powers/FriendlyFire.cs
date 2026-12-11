using Remiris.Shared;
using Remiris.Tuning;
using Remiris.World;

namespace Remiris.Field;

/// <summary>
/// Playtest 12/10 (Oriid): powers hit allies too. Fire burns them, frost chills and freezes them, Volt stuns them,
/// so a big area cast near a companion is a real choice. Heals, shields and aim assist still only pick friends or foes as before.
/// Allies take <see cref="Constants.FriendlyFireScale"/> of the damage. Companions go down and get revived as usual.
/// </summary>
public static class FriendlyFire
{
    /// <summary>Off only for tests or a debug run that wants the old foes-only rule.</summary>
    public static bool On = true;

    public static float AllyScale => LiveTuning.Get("power.friendly_scale", Constants.FriendlyFireScale);

    /// <summary>True when a power may hurt or afflict this host. Null (no host) is a plain object: yes.</summary>
    public static bool Hurts(StatusHost h) => h == null || !h.IsAlly || On;

    /// <summary>Damage multiplier for this host: 1 for foes and objects, the ally scale for allies.</summary>
    public static float Scale(StatusHost h) => h != null && h.IsAlly ? AllyScale : 1f;
}
