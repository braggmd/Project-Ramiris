using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Systems;

/// <summary>
/// [DRAFT - Claude] quests thread 12/04 (v10 silent content): written talks that had no way to play.
///
/// Quest talks. A quest's "talk" field is only checked, never played, so the 73 district and faction talks (story patch
/// 0010: qd_sq_*, qd_fac_*) were silent. data/world/talk_spots.json (tools/gen_talk_spots.py) gives each a speaker spot in
/// the world: a district of the city or a map place, with an offset. The overworld (Levels/RegionKit.PlaceTalkSpots) puts a
/// speaker there; walking up plays the talk when <see cref="Ready"/> holds (its own file-level need, the time of day, not
/// played yet). Talks of one quest share one speaker.
///
/// City works people. The clerk of works and the eight petitioners (<see cref="CityWorks.Spots"/>) stand in the city; their
/// talk is whatever <see cref="CityWorks.TalkOf"/> says now. While a level places them, CityWorks stops handing talks on
/// arrival (CityWorks.WalkUp), so a talk plays from the person and not out of the air.
///
/// Story road meetings. The 27 meetings in world_content.json are talks now (tools/gen_road_talks.py). The ride tick
/// (RoadWatch) offers one through <see cref="RoadMeeting"/> before it rolls a road event, on the same gap; when the
/// talk ends, the choice made (roadmeet.&lt;id&gt;.&lt;n&gt;) goes to WorldContent.Choose.
/// </summary>
public static class TalkSpots
{
    public const string DataPath = "res://data/world/talk_spots.json", RoadPrefix = "roadmeet.";
    public sealed record Entry(string Talk, string Group, string At, float Dx, float Dz, string Who, string When);
    public static readonly List<Entry> All = new();
    /// <summary>The time of day now (tests replace it).</summary>
    public static Func<float> Hour = () => CityClock.Hour;
    static bool _loaded, _installed;

    public static List<string> Load(string path = DataPath)
    {
        var errs = new List<string>();
        All.Clear(); _loaded = true;
        try
        {
            using var f = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
            if (f == null) { errs.Add("talk spots: no file at " + path); return errs; }
            using var doc = JsonDocument.Parse(f.GetAsText(), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            foreach (var s in doc.RootElement.GetProperty("spots").EnumerateArray())
                All.Add(new Entry(S(s, "talk"), S(s, "group"), S(s, "at"), s.GetProperty("dx").GetSingle(), s.GetProperty("dz").GetSingle(), S(s, "who"), S(s, "when")));
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException) { errs.Add("talk spots: " + ex.Message); }
        return errs;
    }

    static string S(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
    static void Ensure() { if (!_loaded) foreach (var e in Load()) GD.PushWarning("[talkspots] " + e); }
    public static IReadOnlyList<Entry> Entries() { Ensure(); return All; }

    /// <summary>Right time of day for a "when" word ("" any, "night", "dusk", "noon", "day").</summary>
    public static bool WhenOk(string when)
    {
        if (when.Length == 0) return true;
        float h = Hour();
        return when switch
        {
            "noon" => h >= 11f && h < 14f,
            _ => CityClock.PartAt(h).ToString().Equals(when, StringComparison.OrdinalIgnoreCase),
        };
    }

    /// <summary>The talk would play if the player walked up now: not played, its need holds, right time.</summary>
    public static bool Ready(Entry e) => !StoryFlags.Has("scene." + e.Talk) && WhenOk(e.When) && Dialogue.Playable(e.Talk);

    /// <summary>A place's point on the world map (district or map place), or null.</summary>
    public static (float x, float z)? PlaceAt(string at)
    {
        WorldMap.RegionById("lucendra");
        if (WorldMap.Districts.FirstOrDefault(d => d.Id == at) is { } d) return (d.X, d.Z);
        if (WorldMap.Places.FirstOrDefault(p => p.Id == at) is { } p) return (p.X, p.Z);
        return null;
    }

    /// <summary>Riding seconds from the nearest map place (a site): road meetings keep away from them.</summary>
    public static float RideSpeed = 10f;
    public static float SecondsFromSite(float x, float z)
    {
        WorldMap.RegionById("lucendra");
        float best = float.MaxValue;
        foreach (var p in WorldMap.Places) best = Math.Min(best, (p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z));
        return best == float.MaxValue ? 9999f : Mathf.Sqrt(best) / RideSpeed;
    }

    public static bool InCity(string at) { WorldMap.RegionById("lucendra"); return WorldMap.Districts.Any(d => d.Id == at); }

    // ---------------------------------------------------------------- road meetings
    /// <summary>The story road meeting for this ride tick, or "" (WorldContent.RoadPick's rules: region, part of day,
    /// weather, act, need, cooldown, the gap since the last road thing, away from sites). "city" meetings are for Lucendra.</summary>
    public static string RoadMeeting(string region, float sinceLast, float fromSite, int? day = null)
    {
        var c = new WorldContent.RoadContext(region == "lucendra" ? "city" : region, WorldTime.PartWord(CityClock.Part), WorldTime.WeatherWord(Weather.Now),
            Bounties.Act, day ?? CityClock.Day, sinceLast, fromSite);
        var pick = WorldContent.RoadPick(c);
        if (pick == null || !Dialogue.Playable(pick.Id)) return "";
        StoryFlags.ClearPrefix(RoadPrefix + pick.Id + ".");
        return pick.Id;
    }

    /// <summary>A road meeting's talk ended: its choice (the roadmeet flag the option set) goes to WorldContent.Choose. Returns the choice or -1.</summary>
    public static int RoadEnded(string id)
    {
        if (!id.StartsWith("rd_")) return -1;
        if (WorldContent.RoadEncounters.Count == 0) WorldContent.Load();
        if (!WorldContent.RoadEncounters.Any(r => r.Id == id)) return -1;
        string head = RoadPrefix + id + ".";
        var f = StoryFlags.All.FirstOrDefault(x => x.StartsWith(head));
        if (f == null || !int.TryParse(f[head.Length..], out int n)) return -1;
        WorldContent.Choose(id, n);
        StoryFlags.ClearPrefix(head);
        StoryFlags.Set(RoadPrefix + id + ".met");
        return n;
    }

    /// <summary>act4.districts_dark: the Act 4 return talks (nine qd_*_act4/_turn) and the world codex's Act 4 pages read it,
    /// and nothing set it. Act 4 is when the districts go dark, so it is set once the story reaches Act 4.</summary>
    public const string DarkFlag = "act4.districts_dark";
    public static bool SyncAct()
    {
        if (StoryFlags.Has(DarkFlag) || Bounties.Act < 4) return false;
        StoryFlags.Set(DarkFlag);
        return true;
    }

    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        Dialogue.Ended += id => RoadEnded(id);
        QuestCampaign.QuestChanged += _ => SyncAct();
        SaveV2.FlagsLoaded += () => SyncAct();
    }

    // ---------------------------------------------------------------- checks
    /// <summary>Every spot's talk is a clean dialogue file at a known place; every district and faction talk that no
    /// quest lists has a spot; every road meeting has its talk.</summary>
    public static List<string> Validate()
    {
        var errs = Load();
        var ids = Dialogue.Ids().ToHashSet();
        foreach (var e in All)
        {
            if (!ids.Contains(e.Talk)) errs.Add($"talk spots: {e.Talk} is not a dialogue file");
            if (PlaceAt(e.At) == null) errs.Add($"talk spots: {e.Talk} stands at \"{e.At}\", which is not a district or map place");
            if (e.When is not ("" or "night" or "dusk" or "dawn" or "day" or "noon")) errs.Add($"talk spots: {e.Talk} when \"{e.When}\"");
        }
        if (!QuestLog.Loaded) QuestLog.Load(new List<string>());
        var listed = QuestLog.All.Values.SelectMany(q => q.Talk).ToHashSet();
        var spotted = All.Select(e => e.Talk).ToHashSet();
        foreach (var id in ids.Where(i => (i.StartsWith("qd_sq_") || i.StartsWith("qd_fac_")) && !listed.Contains(i) && !spotted.Contains(i)))
            errs.Add($"talk spots: {id} is in no quest's talks and has no spot, so it never plays");
        WorldContent.Load();
        foreach (var r in WorldContent.RoadEncounters)
        {
            var d = Dialogue.Load(r.Id, new List<string>());
            if (d == null) { errs.Add($"road meetings: {r.Id} has no talk (tools/gen_road_talks.py)"); continue; }
            int opts = d.Nodes.Values.Sum(n => n.Options.Count);
            if (opts != r.Choices.Count) errs.Add($"road meetings: {r.Id} talk has {opts} choices, the meeting {r.Choices.Count}");
        }
        return errs;
    }
}
