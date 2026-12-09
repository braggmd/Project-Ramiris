using System;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.AI;

/// <summary>The one pacing director (v10 recentering). Before v10 four pieces each paced their own corner: the fight
/// director (EncounterDirector), the road and work-board director (DirectorRoad), the Ring's street moments
/// (StreetDirector, with its own wanted check) and the street mood in WorldTime. They are now the modes of this one class:
///   Fight    <see cref="Fight"/>: the ticket budget, Calm/Build/Peak/Lull/Breather/Relax, holding hostiles after a fight.
///   Road     <see cref="Road"/>: the road's quiet stretches between events and trouble left behind seeding dawn bounties.
///   Streets  <see cref="Streets"/>: how full the streets are and whether a street moment may be handed out now. The
///            StreetDirector node (the moment actor) and the city's EventDealer both ask <see cref="Streets.MayNudge"/>.
/// <see cref="Now"/> says which mode leads: a fight always does; otherwise the streets or the road, as the caller is.</summary>
public static partial class PacingDirector
{
    public enum Mode { Streets, Road, Fight }

    /// <summary>True while a fight is being paced (Build, Peak, Lull or Breather).</summary>
    public static bool InFight => Fight.Now is Fight.Phase.Build or Fight.Phase.Peak or Fight.Phase.Lull or Fight.Phase.Breather;

    /// <summary>The mode that leads now. <paramref name="onRoad"/>: the caller is out on a road, not inside the walls.</summary>
    public static Mode Now(bool onRoad = false) => InFight ? Mode.Fight : onRoad ? Mode.Road : Mode.Streets;

    /// <summary>Streets mode (was WorldTime.Street and StreetDirector's own wanted gate).</summary>
    public static class Streets
    {
        /// <summary>How the streets feel now: Crowd is the share of the day crowd out (night 0.25, dawn 0.5, day 1, dusk 0.8;
        /// rain x0.6, fog x0.8, storm x0.3); Nudges says whether the director may hand out a street moment (not while wanted,
        /// not in a storm, not deep night, not on a raid night with a raid live). All PROTOTYPE [GUESS].</summary>
        public readonly record struct Mood(string Part, string Weather, float Crowd, bool Nudges, string Why);

        public static Mood Street(DayPart part, WeatherKind weather, int wanted, bool raidLive)
        {
            float crowd = part switch { DayPart.Night => 0.25f, DayPart.Dawn => 0.5f, DayPart.Dusk => 0.8f, _ => 1f }
                * Remiris.World.Climate.Base(weather) switch { WeatherKind.Rain => 0.6f, WeatherKind.Fog => 0.8f, WeatherKind.Storm => 0.3f, WeatherKind.Snow => 0.7f, WeatherKind.Blizzard => 0.2f, WeatherKind.Heat => 0.7f, _ => 1f };
            string why = wanted > 0 ? "wanted" : weather is WeatherKind.Storm or WeatherKind.Blizzard or WeatherKind.HeavySnow or WeatherKind.Gale ? WorldTime.WeatherWord(weather) : part == DayPart.Night ? "deep night" : raidLive ? "a raid is on" : "";
            return new Mood(WorldTime.PartWord(part), WorldTime.WeatherWord(weather), crowd, why.Length == 0, why.Length == 0 ? "open" : why);
        }

        public static Mood Street() => Street(CityClock.Part, Weather.Active ? Weather.Now : WeatherKind.Clear, LawDriver.Wanted, false);

        /// <summary>The one gate for street moments (StreetDirector's unwritten nudges and EventDealer's written events):
        /// not during a fight or the quiet after it, and only when the street mood allows nudges (not wanted, no storm,
        /// not deep night, no live raid). <paramref name="why"/> says what held it.</summary>
        public static bool MayNudge(out string why)
        {
            if (InFight) { why = "a fight is on"; return false; }
            if (Fight.HoldHostiles) { why = "the quiet after a fight"; return false; }
            var m = Street();
            why = m.Why;
            return m.Nudges;
        }
    }
}
