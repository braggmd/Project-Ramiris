using System.Collections.Generic;
using Godot;
using Remiris.Core;
using Remiris.World;

namespace Remiris.Story;

/// <summary>12/30: when the city's day, night and weather run in the campaign (World/CitySky.cs does the running).
/// They start when the city opens to the player: grown past the child's days, down in the open world. The Festival keeps
/// its cool blue moonlight (Oriid 12/16), the child's days keep the plaza's night look, and labyrinths, arenas and the
/// slice rooms (pocket places) keep their own light and stay dry.
/// Talks whose own words fix the hour ([DRAFT - Claude], minor calls) get that hour, and it holds until they are over.</summary>
public partial class Campaign
{
    /// <summary>Quest talk to the city hour its words fix. The clock moves on to it only if the city is in another part
    /// of the day, always forward.</summary>
    public static readonly Dictionary<string, float> StoryHours = new()
    {
        ["ch1_dream"] = 23f,               // "The night after the writ"
        ["ch2_safehouse"] = 8f,            // the morning after that dream
        ["a1_choke2_brin"] = 21.5f,        // the Second Cascade: "the night on the loading slip"
        ["a1_choke2_pell"] = 21.5f,
        ["a1_choke2_rook"] = 21.5f,
        ["a1_choke2_tovik"] = 21.5f,
        ["a1_choke2_none"] = 21.5f,
        ["a1_choke2_moment"] = 21.5f,
        ["ch2_after_cascade"] = 6f,        // "By dawn the grates are shut again"
        ["vf_oath"] = 0f,                  // "The great hall of the Old Castle at midnight"
        ["a2_winter_brin"] = 8f,           // "The roads shut this morning"
        ["a2_winter_pell"] = 8f,
        ["a2_winter_rook"] = 8f,
        ["a2_winter_tovik"] = 8f,
        ["a2_winter_none"] = 8f,
        ["a2_choke3_moment"] = 21.5f,      // the Spine gate: "You held a gate tonight"
        ["ch3_after_spine"] = 22f,
    };

    string _hourTalk = "";
    /// <summary>The story has set the hour and its talk is not over yet: the clock waits.</summary>
    public bool StoryHourHeld => _hourTalk != "" && !StoryFlags.Has("scene." + _hourTalk);

    /// <summary>The hour a talk fixes in this run, or null.</summary>
    public static float? StoryHourOf(string talk)
        => talk == "ch2_job_inside" ? (StoryFlags.Has("ch2.job.night") ? 22f : (float?)null)   // the way in the player chose
         : StoryHours.TryGetValue(talk, out var h) ? h : null;

    /// <summary>Set before the walk to a talk (the player walks there in its light) and again as it starts (a Wait on the way).</summary>
    internal void KeepStoryHour(string talk)
    {
        if (!Remiris.Levels.WorldHome.Open || StoryFlags.Has("scene." + talk) || StoryHourOf(talk) is not float hour) { if (_hourTalk != talk) _hourTalk = ""; return; }
        _hourTalk = talk;
        var part = CityClock.PartAt(hour);
        if (CityClock.Part == part) return;
        CityClock.SkipTo(hour);
        GD.Print($"[sky] {talk} moves the clock to {CityClock.Label}");
        Ui?.Subtitle(part == DayPart.Night ? StoryDraft.HourNight : StoryDraft.HourMorning);
    }

    /// <summary>The player is out in the city this frame, on a route where the city is theirs (Chapters 1 to 3).</summary>
    bool CityIsOut => Remiris.Levels.WorldHome.Open && !Remiris.Levels.WorldHome.Away && FestivalLevel == null && !_kid.ChildMode
                      && !(LockdownDay1.Instance is { } l && IsInstanceValid(l));

    void SkyTick(float d)
    {
        // without the open world (tests, --no-world) and from Chapter 4 on, the chapters set the sky as they always did
        if (!Remiris.Levels.WorldHome.Open || _root == null || _kid == null || !IsInstanceValid(_kid)
            || RunRoute is not (Act1Route or Act2Route or Act3Route or SliceRingRoute or SliceNextRoute)) return;
        CitySky.Step(_root, _kid, CityIsOut, Fighting || Talking || _kid.CutsceneLock || StoryHourHeld, d);
    }
}
