using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;
using Remiris.Systems;

namespace Remiris.Story;

/// <summary>
/// Companion field lines (story thread 12/04, data/text/companion_field.json) [DRAFT - Claude]: out of combat, a
/// companion says its line for a map region the first time it enters that region with the player (flag
/// companion.&lt;id&gt;.field.region.&lt;region&gt;), and its weather line at most once per weather change. Wade's lines are
/// gestures, shown in brackets. Uses the bark line, so it never talks over a bark.
/// </summary>
public static class CompanionField
{
    static Dictionary<string, Dictionary<string, string[]>> _lines;
    public static int Said { get; private set; }

    static void Ensure()
    {
        if (_lines != null) return;
        _lines = new();
        CombatBarks.Read("res://data/text/companion_field.json", r =>
        {
            if (!r.TryGetProperty("companions", out var cs)) return;
            foreach (var c in cs.EnumerateObject())
            {
                var set = new Dictionary<string, string[]>();
                foreach (var kind in new[] { "region", "weather", "place", "kind" })   // r7: place.<id> and kind.<place kind> lines (CompanionLife)
                    if (c.Value.TryGetProperty(kind, out var ls) && ls.ValueKind == JsonValueKind.Object)
                        foreach (var l in ls.EnumerateObject())
                            if (l.Value.ValueKind == JsonValueKind.String)
                            {
                                var t = l.Value.GetString();
                                if (c.Name == "wade" && !t.StartsWith("[")) t = "[" + t + "]";
                                set[kind + "." + l.Name] = new[] { t };
                            }
                _lines[c.Name] = set;
            }
        });
    }

    /// <summary>Tests: add a line.</summary>
    public static void AddLine(string who, string key, string text)
    {
        Ensure();
        if (!_lines.TryGetValue(who, out var set)) _lines[who] = set = new();
        set[key] = new[] { text };
    }

    public static bool Has(string who, string key) { Ensure(); return _lines.TryGetValue(who, out var s) && s.ContainsKey(key); }

    /// <summary>The weather thread's kind names onto the field file's ids (Blizzard → snow, Storm → storm, HeatWave → heat).</summary>
    public static string WeatherId(string kind)
    {
        if (string.IsNullOrEmpty(kind)) return "";
        var snake = string.Concat(kind.Select((ch, i) => i > 0 && char.IsUpper(ch) ? "_" + char.ToLowerInvariant(ch) : char.ToLowerInvariant(ch).ToString()));
        return snake switch
        {
            "blizzard" or "snowfall" or "snow_storm" => "snow",
            "heat_wave" or "heatwave" or "drought" => "heat",
            "gale" or "windy" or "high_wind" => "wind",
            "drizzle" or "downpour" or "showers" => "rain",
            "thunderstorm" or "thunder_storm" => "storm",
            "mist" => "fog",
            _ => snake,
        };
    }

    public static bool Say(string who, string key, Node3D over)
    {
        Ensure();
        if (!_lines.TryGetValue(who, out var set) || !set.ContainsKey(key)) return false;
        if (!CombatBarks.Say("field:" + who, set, key, over, 0f, true)) return false;
        Said++;
        return true;
    }
}

public partial class CompanionCombat
{
    float _fieldT;
    string _fieldRegion = "", _fieldWeather = "";

    /// <summary>Out of combat: region and weather lines from companion_field.json.</summary>
    void FieldTick(float d)
    {
        _fieldT -= d;
        if (_fieldT > 0f) return;
        _fieldT = 1f;
        if (WorldMap.PlayerAt() is not (float x, float z) at) return;
        var region = WorldMap.RegionAt(at.x, at.z)?.Id ?? "";
        if (region.Length > 0 && region != _fieldRegion)
        {
            _fieldRegion = region;
            string flag = $"companion.{Who}.field.region.{region}";
            if (!StoryFlags.Has(flag) && CompanionField.Say(Who, "region." + region, Me)) StoryFlags.Set(flag);
        }
        var weather = CompanionField.WeatherId(WorldMap.WeatherAt?.Invoke(at.x, at.z, 0f) ?? "");
        if (weather != _fieldWeather)
        {
            bool first = _fieldWeather.Length == 0 && weather.Length > 0 && _fieldRegion.Length == 0;
            _fieldWeather = weather;
            if (weather.Length > 0 && !first) CompanionField.Say(Who, "weather." + weather, Me);
        }
    }
}
