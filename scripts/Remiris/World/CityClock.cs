using System;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.World;

public enum DayPart { Night, Dawn, Day, Dusk }
public enum WeatherKind { Clear, Rain, Fog, Storm, Snow, Blizzard, Heat, Mist, Flurry, HeavySnow, Sleet, Gale }   // v9 weather 12/04: appended only (saves keep the old numbers). Oriid 12/04: mist apart from fog, snow variants (flurry, snow, heavy snow, sleet, blizzard), wind (gale)

/// <summary>v9 (audit Phase D): the city's clock. Minutes since the campaign's first midnight, kept in the world state
/// so it rides in saves. It only moves when something ticks it (the campaign does, while the player roams).
/// All numbers PROTOTYPE [GUESS].</summary>
public static class CityClock
{
    const string Key = "clock.minutes";
    public static event Action<DayPart> PartChanged;
    /// <summary>--clock=HOUR: where a fresh clock starts (staging and screenshots).</summary>
    public static int? StartOverride;
    public static int Minutes => WorldState.GetInt(Key, StartOverride ?? Constants.ClockStartMinute);
    public static int Day => Minutes / 1440 + 1;
    public static float Hour => Minutes % 1440 / 60f;
    public static DayPart Part => PartAt(Hour);
    public static DayPart PartAt(float hour) => hour < 5f || hour >= 21f ? DayPart.Night : hour < 8f ? DayPart.Dawn : hour < 18f ? DayPart.Day : DayPart.Dusk;
    public static string Label => $"Day {Day}, {(int)Hour:00}:{Minutes % 60:00}";

    static float _carry;
    /// <summary>Advance by real seconds. Returns true when the whole minute changed.</summary>
    public static bool Tick(float seconds)
    {
        _carry += seconds * Constants.ClockMinutesPerSecond;
        int whole = (int)_carry;
        if (whole <= 0) return false;
        _carry -= whole;
        Advance(whole);
        return true;
    }

    public static void Advance(int minutes)
    {
        if (minutes <= 0) return;
        var before = Part;
        WorldState.Set(Key, Minutes + minutes);
        if (Part != before) PartChanged?.Invoke(Part);
        Remiris.Systems.WorldTime.Advanced(minutes);
    }

    /// <summary>Jump forward to the next time the clock reads this hour (rest, wait, tests).</summary>
    public static void SkipTo(float hour)
    {
        int target = (int)(hour * 60f), now = Minutes % 1440;
        Advance(target > now ? target - now : 1440 - now + target);
    }

    public static void Reset() { _carry = 0f; Remiris.Core.StoryFlags.ClearPrefix(WorldState.ValuePrefix + Key + "="); }
}

