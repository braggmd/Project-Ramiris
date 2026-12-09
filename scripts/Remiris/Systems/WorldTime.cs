using System;
using System.Collections.Generic;
using System.Linq;
using Remiris.Core;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Systems;

/// <summary>
/// Day-night, weather and director runtime hooks (systems thread 12/02, DRAFT). One place that turns the city clock and
/// the weather into the systems' daily and hourly calls, so each system stays pure:
///  * every clock advance (one line in CityClock.Advance calls <see cref="Advanced"/>): Manhunt minutes for the law,
///    a weather change event, and each dawn passed (05:00) runs once even across a long rest or skip (at most 7 days caught up);
///  * each dawn: <see cref="RaidCycle.Dawn"/> (tonight's raid nights kept in ws.time.raids_tonight), <see cref="LawDriver.Dawn"/>
///    (the dead walk again and remember), then <see cref="DawnPassed"/>. Virtues hooks its own dawn already;
///  * <see cref="Ecology"/> fills an <see cref="EcologySpawner.Context"/> with the part of day, weather, act and ending;
///  * <see cref="Street"/> gives the street director and crowds a mood: how full the streets are and whether a nudge fits.
/// Off until the campaign sets <see cref="Enabled"/>, so scenes and tests that move the clock are untouched.
/// </summary>
public static class WorldTime
{
    public const int DawnHour = 5, MaxCatchUpDays = 7;
    public static bool Enabled;
    public static event Action<int, List<string>, List<string>> DawnPassed;   // (day, raid nights tonight, the dead who came back)
    public static event Action<WeatherKind, WeatherKind> WeatherChanged;     // (was, now)

    /// <summary>The day whose dawn has most recently passed (day 1 before 05:00 counts as day 0).</summary>
    public static int DawnDayAt(int minutes) => (minutes - DawnHour * 60) < 0 ? 0 : (minutes - DawnHour * 60) / 1440 + 1;

    /// <summary>CityClock.Advance calls this after every move of the clock.</summary>
    public static void Advanced(int minutes)
    {
        if (!Enabled || minutes <= 0) return;
        LawDriver.Minutes(minutes);
        int seen = WorldState.GetInt("time.dawn_day", -1), now = DawnDayAt(CityClock.Minutes);
        if (seen < 0) WorldState.Set("time.dawn_day", now);
        else for (int d = Math.Max(seen + 1, now - MaxCatchUpDays + 1); d <= now; d++) Dawn(d);
        var w = Weather.Now; string was = WorldState.Get("time.weather");
        if (was != w.ToString())
        {
            WorldState.Set("time.weather", w.ToString());
            if (was.Length > 0 && Enum.TryParse<WeatherKind>(was, out var old)) WeatherChanged?.Invoke(old, w);
        }
    }

    /// <summary>One dawn. Safe to call twice for a day: the second call does nothing.</summary>
    public static void Dawn(int day)
    {
        if (WorldState.GetInt("time.dawn_day", -1) >= day) return;
        WorldState.Set("time.dawn_day", day);
        int act = Math.Clamp(WorldState.GetInt("act", 1), 1, 5);
        var raids = RaidCycle.Dawn(act, day);
        WorldState.Set("time.raids_tonight", string.Join(",", raids));
        var back = LawDriver.Dawn(day);
        DawnPassed?.Invoke(day, raids, back);
    }

    public static string[] RaidsTonight => WorldState.Get("time.raids_tonight").Split(',', StringSplitOptions.RemoveEmptyEntries);

    public static string PartWord(DayPart p) => p switch { DayPart.Dawn => "dawn", DayPart.Day => "day", DayPart.Dusk => "dusk", _ => "night" };
    public static string WeatherWord(WeatherKind w) => Weather.Word(w);
    public static string Ending => StoryFlags.All.Where(f => f.StartsWith(Campaign.FlagEnding)).Select(f => f[Campaign.FlagEnding.Length..]).FirstOrDefault() ?? "";

    /// <summary>The ecology spawner's view of now; the world fills region, alive, players, near tags and nearby raids.</summary>
    public static EcologySpawner.Context Ecology(string region, int alive, int players, string[] nearTags, bool raidNearby, bool cultSiteUncleared) => new()
    {
        Region = region,
        Part = PartWord(CityClock.Part),
        Weather = WeatherWord(Weather.Active ? Weather.Now : WeatherKind.Clear),
        Act = Math.Clamp(WorldState.GetInt("act", 1), 1, 5),
        Alive = alive,
        Players = players,
        NearTags = nearTags,
        RaidNearby = raidNearby,
        CultSiteUncleared = cultSiteUncleared,
        Ending = Ending,
    };


    // ------------------------------------------------------------------ self-test

    public static List<string> Validate()
    {
        var errs = new List<string>();
        var saved = StoryFlags.All.ToList();
        bool was = Enabled; var forced = Weather.Forced; var start = CityClock.StartOverride;
        int dawns = 0, lastDay = 0, weatherMoves = 0;
        Action<int, List<string>, List<string>> onDawn = (d, r, b) => { dawns++; lastDay = d; };
        Action<WeatherKind, WeatherKind> onWeather = (a, b) => weatherMoves++;
        DawnPassed += onDawn; WeatherChanged += onWeather;
        try
        {
            StoryFlags.ClearPrefix(WorldState.ValuePrefix + "time."); StoryFlags.ClearPrefix(WorldState.ValuePrefix + "law."); StoryFlags.ClearPrefix("law.");
            StoryFlags.ClearPrefix(WorldState.ValuePrefix + "settle."); StoryFlags.ClearPrefix(WorldState.ValuePrefix + "raid.");
            CityClock.Reset(); CityClock.StartOverride = 12 * 60; Weather.Forced = WeatherKind.Clear;
            if (DawnDayAt(4 * 60) != 0 || DawnDayAt(5 * 60) != 1 || DawnDayAt(1440 + 4 * 60) != 1 || DawnDayAt(1440 + 6 * 60) != 2) errs.Add("worldtime self-test: dawn days are off");
            Enabled = false; CityClock.Advance(1440);
            if (dawns != 0 || WorldState.Get("time.dawn_day").Length > 0) errs.Add("worldtime self-test: ran while off");
            Enabled = true;
            CityClock.Advance(10);                          // first sight: just records where it is
            if (dawns != 0 || WorldState.GetInt("time.dawn_day") != DawnDayAt(CityClock.Minutes)) errs.Add("worldtime self-test: the first tick ran a dawn");
            int day0 = WorldState.GetInt("time.dawn_day");
            LawDriver.Killed("tess", CityClock.Day, false);
            CityClock.SkipTo(6f);                           // past the next dawn
            if (dawns != 1 || lastDay != day0 + 1) errs.Add($"worldtime self-test: one dawn wanted, got {dawns} (day {lastDay})");
            if (!StoryFlags.Has("law.remember.tess")) errs.Add("worldtime self-test: the dead did not come back at dawn remembering");
            CityClock.Advance(60);
            if (dawns != 1) errs.Add("worldtime self-test: a dawn ran twice in a day");
            CityClock.Advance(1440 * 3);
            if (dawns != 4 || lastDay != day0 + 4) errs.Add($"worldtime self-test: a three-day rest ran {dawns - 1} dawns, wanted 3");
            CityClock.Advance(1440 * 20);
            if (dawns != 4 + MaxCatchUpDays) errs.Add("worldtime self-test: a long skip did not cap the catch-up at 7 dawns");
            Weather.Forced = WeatherKind.Rain; CityClock.Advance(1);
            if (weatherMoves != 1) errs.Add("worldtime self-test: a weather change was not reported once");
            // the law's Manhunt clock rides the city clock
            WorldState.Set("wanted", 4); WorldState.Set("law.manhunt_min", 0);
            CityClock.Advance(LawDriver.Level5AfterMinutes);
            if (LawDriver.Wanted != 5) errs.Add("worldtime self-test: three hours of Manhunt did not become a Bounty");
            // contexts
            var eco = Ecology("east_farms", 0, 1, Array.Empty<string>(), false, false);
            if (eco.Part != PartWord(CityClock.Part) || eco.Act < 1) errs.Add("worldtime self-test: the ecology context is not filled from the clock");
            var day = Remiris.AI.PacingDirector.Streets.Street(DayPart.Day, WeatherKind.Clear, 0, false); var stormNight = Remiris.AI.PacingDirector.Streets.Street(DayPart.Night, WeatherKind.Storm, 0, false);
            if (!day.Nudges || day.Crowd != 1f || stormNight.Nudges || stormNight.Crowd >= 0.1f || Remiris.AI.PacingDirector.Streets.Street(DayPart.Day, WeatherKind.Clear, 2, false).Nudges)
                errs.Add("worldtime self-test: street mood is off");
        }
        finally
        {
            DawnPassed -= onDawn; WeatherChanged -= onWeather;
            Enabled = was; Weather.Forced = forced; CityClock.StartOverride = start;
            StoryFlags.Load(saved);
        }
        return errs;
    }
}
