using System;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Systems;

/// <summary>
/// 12/13 saves lane (Oriid's 12/13 notes: "the ability to pass time", only forward, no clock that fails you). DRAFT - Claude.
/// Wait a few hours, wait until a part of the day, or sleep until morning. The city clock moves forward and everything that
/// hangs off it runs as it would have: dawns (raids, the law's dawn, the dead walking back), the Guard's patrol shifts,
/// weather, NPC schedules, night-only doors and talks, and shop hours. Nothing in the story is lost by waiting: no quest,
/// talk or path closes on the clock.
/// Not while fighting, talking, in a cutscene, or with the Guard after you.
/// </summary>
public static class PassTime
{
    public static readonly (string Label, float Hour)[] Until = { ("dawn", 6f), ("midday", 12f), ("dusk", 18f), ("night", 22f) };
    public const float MorningHour = 7f;
    public static int Waits { get; private set; }
    public static int HoursPassed { get; private set; }
    public static string LastLine { get; private set; } = "";
    /// <summary>Time passed by the player's own hand: "wait" (Wait page hours or until an hour) or "sleep". Companions and
    /// the street answer it (AmbientLines "wait" rows; dialogue round 6, 12/13).</summary>
    public static event Action<string> Passed;
    /// <summary>The player who waits (set by whoever opens the Wait page); null in tests that only move the clock.</summary>
    public static Remiris.Player.PlayerController Who;

    /// <summary>"" when the player may wait here, else why not.</summary>
    public static string Why()
    {
        var c = Campaign.Instance;
        if (c != null && Godot.GodotObject.IsInstanceValid(c))
        {
            if (c.Fighting) return "Not in a fight.";
            if (c.Talking) return "Not in the middle of a conversation.";
        }
        if (Who != null && Godot.GodotObject.IsInstanceValid(Who))
        {
            if (Who.InCombat) return "Not in a fight.";
            if (Who.CutsceneLock) return "Not now.";
        }
        if (LawDriver.Wanted >= 2) return "Not with the Guard after you.";
        return "";
    }

    /// <summary>Wait a whole number of hours (1 to 24). "" when time passed, else why not.</summary>
    public static string Hours(int hours)
    {
        var why = Why();
        if (why != "") return why;
        hours = Math.Clamp(hours, 1, 24);
        Move(hours * 60);
        LastLine = hours == 1 ? "An hour passes." : $"{hours} hours pass.";
        Passed?.Invoke("wait");
        return "";
    }

    /// <summary>Wait until the clock next reads this hour (always forward, at most a day).</summary>
    public static string UntilHour(float hour)
    {
        var why = Why();
        if (why != "") return why;
        int now = CityClock.Minutes % 1440, target = (int)(hour * 60f) % 1440;
        int minutes = target > now ? target - now : 1440 - now + target;
        Move(minutes);
        LastLine = $"You wait until {Word(hour)}.";
        Passed?.Invoke("wait");
        return "";
    }

    /// <summary>Sleep until morning: the next 07:00, and the body is rested (full health).</summary>
    public static string Sleep()
    {
        var why = Why();
        if (why != "") return why;
        int now = CityClock.Minutes % 1440, target = (int)(MorningHour * 60f);
        int minutes = target > now ? target - now : 1440 - now + target;
        if (minutes < Constants.SleepMinMinutes) minutes += 1440;   // asleep at 6:50 means the next morning, not ten minutes
        Move(minutes);
        if (Who != null && Godot.GodotObject.IsInstanceValid(Who)) Who.Health.Heal(Who.Health.MaxHealth);
        StoryFlags.Set("time.slept");
        LastLine = "You sleep. Morning comes.";
        Passed?.Invoke("sleep");
        return "";
    }

    static void Move(int minutes)
    {
        bool was = WorldTime.Enabled;
        WorldTime.Enabled = true;   // the world's dawn, law and weather run for the hours skipped, wherever the player waits
        CityClock.Advance(minutes);
        WorldTime.Enabled = was;
        Waits++; HoursPassed += minutes / 60;
        if (Who != null && Godot.GodotObject.IsInstanceValid(Who)) Who.Health.Heal(Who.Health.MaxHealth * Math.Min(1f, minutes / 60f * Constants.WaitHealPerHour));
    }

    public static string Word(float hour) => hour switch { 6f => "dawn", 12f => "midday", 18f => "dusk", 22f => "night", _ => $"{(int)hour:00}:00" };

    /// <summary>Shops keep hours (Oriid's 12/13 notes: time changes what is open). Ordinary counters shut at night while the
    /// world clock runs; a fence keeps night hours.</summary>
    public static bool ShopShut(bool fence) => WorldTime.Enabled && !fence && CityClock.Part == DayPart.Night;
}
